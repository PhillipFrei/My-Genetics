using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using RimWorld;
using Verse;
using Verse.AI;
using Verse.Sound;
namespace MHGenetics;

// The catalog starts empty. Opt-in routes are deliberately narrower than
// the set of possible game objects. Unknown classes, active custom callbacks
// and temporary abilities supplied by other trackers fail closed.
public static class NativeEffectCleanup {
 static bool Native(Type t)=>t!=null&&t.Assembly==typeof(Ability).Assembly;
 static bool Empty(object value)=>value==null||value is ICollection c&&c.Count==0;
 static FieldInfo Field(object o,string name){
  for(var t=o.GetType();t!=null;t=t.BaseType){
   var f=t.GetField(name,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly);
   if(f!=null)return f;
  }
  throw new MissingFieldException(o.GetType().FullName,name);
 }
 static object Read(object o,string name)=>Field(o,name).GetValue(o);
 static IList List(object o,string name){
  var value=Read(o,name);
  if(value==null)return null;
  return value as IList??throw new InvalidOperationException("Unexpected list layout: "+name);
 }
 static T Resource<T>(object o,string name) where T:class{
  var value=Read(o,name);
  return value==null?null:value as T??throw new InvalidOperationException("Unexpected resource layout: "+name);
 }
 static bool NativeCastVerb(Type t)=>Native(t)&&(t.Name=="Verb_CastAbility"||t.Name=="Verb_CastAbilityTouch");
 public static bool SimpleAbilityDef(AbilityDef d)=>d!=null&&d.GetType()==typeof(AbilityDef)&&
  d.abilityClass==typeof(Ability)&&SafeAbilityComps(d)&&Empty(d.modExtensions)&&
  d.verbProperties!=null&&NativeCastVerb(d.verbProperties.verbClass);
 // Only explicitly known AP17.4a native, non-world effect comps are supported.
 static bool SafeAbilityComps(AbilityDef d){
  if(Empty(d.comps))return PowerCatalog.IsWorldAbility(d.defName)?d.targetWorldCell&&!d.aiCanUse:!PowerCatalog.AbilityIds.Contains(d.defName)&&!d.targetWorldCell;
  if(d.comps.Count!=1||d.comps[0]==null||d.targetWorldCell)return false;
  var p=d.comps[0];
  return d.defName switch{
   PowerCatalog.StunAbility=>p.GetType()==typeof(CompProperties_AbilityEffectWithDuration)&&p.compClass==typeof(CompAbilityEffect_Stun),
   PowerCatalog.AttractionAbility=>p.GetType()==typeof(CompProperties_AbilityForceJob)&&p.compClass==typeof(CompAbilityEffect_ForceJob)&&((CompProperties_AbilityForceJob)p).jobDef==JobDefOf.GotoMindControlled,
   PowerCatalog.DodgeAbility=>p.GetType()==typeof(CompProperties_AbilityGiveHediff)&&p.compClass==typeof(CompAbilityEffect_GiveHediff)&&((CompProperties_AbilityGiveHediff)p).hediffDef?.defName==PowerCatalog.DodgeHediff,
   PowerCatalog.BlinkAbility or PowerCatalog.TeleportAbility=>p.GetType()==typeof(CompProperties_AbilityTeleport)&&p.compClass==typeof(CompAbilityEffect_Teleport),
   _=>false
  };
 }
 static bool SafeLiveComps(Ability a){
  var live=List(a,"comps");var cached=List(a,"effectComps");var declared=a.def.comps;
  if(Empty(declared))return Empty(live)&&Empty(cached);
  if(live==null||live.Count!=declared.Count)return false;
  for(int i=0;i<live.Count;i++){
   var c=live[i];if(c==null||c.GetType()!=declared[i].compClass||
      !ReferenceEquals(Read(c,"props"),declared[i])||!ReferenceEquals(Read(c,"parent"),a))return false;
  }
  // EffectComps is a lazy cache; a never-used ability may have no cache yet.
  return cached==null||cached.Count==live.Count&&Enumerable.Range(0,live.Count).All(i=>ReferenceEquals(cached[i],live[i]));
 }
 static bool NativeCastJob(Job j)=>j?.def!=null&&j.def.GetType()==typeof(JobDef)&&
  (j.def.abilityCasting||j.def==JobDefOf.CastAbilityOnThing||j.def==JobDefOf.CastAbilityOnWorldTile)&&Native(j.def.driverClass)&&
  (j.def.driverClass.Name=="JobDriver_CastAbility"||j.def.driverClass.Name=="JobDriver_CastAbilityGoTo"||
   j.def.driverClass.Name=="JobDriver_CastAbilityTouch"||j.def.driverClass.Name=="JobDriver_CastAbilityMelee"||
   j.def.driverClass.Name=="JobDriver_CastAbilityWorld"&&j.def==JobDefOf.CastAbilityOnWorldTile&&PowerCatalog.IsWorldAbility(j.ability?.def?.defName))&&
  Empty(j.def.modExtensions);
 public static bool GrantsOwnedAbility(HediffDef d,Func<Def,bool> own){
  var raw=Read(d,"abilities");if(raw==null)return false;
  if(raw is not IEnumerable list)throw new InvalidOperationException("Unexpected health ability list");
  foreach(object value in list){
   if(value is not AbilityDef a)throw new InvalidOperationException("Unexpected health ability entry");
   if(own(a))return true;
  }
  return false;
 }

 // The named private fields were inspected in the local 1.7 Assembly-CSharp.
 // Reflection is confined to these per-instance resources; a changed shape
 // rejects cleanup instead of guessing. Preview never clears resources or
 // constructs a new verb tracker.
 sealed class Resources {
  public readonly List<Verb> Verbs=new();
  public readonly HashSet<Effecter> Effecters=new(ReferenceEqualityComparer.Instance);
  public readonly List<IList> Maintained=new();
  public Effecter Warmup;
  public Mote Mote;
  public Sustainer Sound;
 }
 static void RecordEffecter(Resources result,Effecter e){
  if(e==null)return;
  if(e.GetType()!=typeof(Effecter))throw new InvalidOperationException("Custom effecter");
  var children=List(e,"children");
  if(children!=null)foreach(var child in children)
   if(child==null||!Native(child.GetType()))throw new InvalidOperationException("Custom effecter child");
  result.Effecters.Add(e);
 }
 static void Maintained(Resources result,object owner){
  var entries=List(owner,"maintainedEffecters");
  if(entries==null)return;
  foreach(var entry in entries){
   if(entry==null)throw new InvalidOperationException("Null maintained effecter");
   // Native maintained lists may use Tuple or ValueTuple. Both expose Item1.
   var type=entry.GetType();
   var property=type.GetProperty("Item1");
   var value=property!=null?property.GetValue(entry):type.GetField("Item1")?.GetValue(entry);
   if(value is not Effecter e)throw new InvalidOperationException("Unexpected maintained effecter layout");
   RecordEffecter(result,e);
  }
  result.Maintained.Add(entries);
 }
 static Stance_Warmup Warmup(Verb v){
  var property=v.GetType().GetProperty("WarmupStance",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);
  if(property==null)throw new InvalidOperationException("Warmup stance API unavailable");
  var stance=property.GetValue(v);
  if(stance==null)return null;
  if(stance.GetType()!=typeof(Stance_Warmup))throw new InvalidOperationException("Custom warmup stance");
  return (Stance_Warmup)stance;
 }
 static Resources Inspect(Ability a){
  if(a==null||a.GetType()!=typeof(Ability)||!SimpleAbilityDef(a.def))
   throw new InvalidOperationException("Unsupported ability class or definition");
  if(!SafeLiveComps(a)||!Empty(Read(a,"customWarmupMotes"))||!Empty(Read(a,"preCastActions")))
   throw new InvalidOperationException("Custom/pending ability callbacks or motes");
  var result=new Resources();
  var tracker=Read(a,"verbTracker");
  if(tracker!=null){
   if(tracker.GetType()!=typeof(VerbTracker))throw new InvalidOperationException("Custom verb tracker");
   var verbs=List(tracker,"verbs");
   if(verbs!=null)foreach(var entry in verbs){
    if(entry is not Verb v||!NativeCastVerb(v.GetType()))throw new InvalidOperationException("Unsupported live verb");
    // Verify the interrupt entry point before any mutation.
    Warmup(v);
    result.Verbs.Add(v);
    Maintained(result,v);
   }
  }
  result.Warmup=Resource<Effecter>(a,"warmupEffecter");
  RecordEffecter(result,result.Warmup);
  Maintained(result,a);
  result.Mote=Resource<Mote>(a,"warmupMote");
  if(result.Mote!=null&&!Native(result.Mote.GetType()))throw new InvalidOperationException("Custom warmup mote");
  result.Sound=Resource<Sustainer>(a,"soundCast");
  if(result.Sound!=null&&!Native(result.Sound.GetType()))throw new InvalidOperationException("Custom casting sound");
  return result;
 }
 public static bool CanStopAbility(Ability a,out string reason){
  try{Inspect(a);reason=null;return true;}
  catch(Exception e){reason=e.Message;return false;}
 }
 static void StopAbility(Pawn p,Ability a){
  // Casting jobs have already been cancelled. Recheck resources because
  // native job callbacks may have changed them during cancellation.
  var resources=Inspect(a);
  foreach(var verb in resources.Verbs){
   Warmup(verb)?.Interrupt();
   verb.Reset();
  }
  // Interrupt can clean stance effects itself. Inspect again to avoid
  // double-cleaning references that native callbacks removed.
  resources=Inspect(a);
  foreach(var e in resources.Effecters)e.Cleanup();
  foreach(var list in resources.Maintained)list.Clear();
  Field(a,"warmupEffecter").SetValue(a,null);
  if(resources.Mote!=null&&!resources.Mote.Destroyed)resources.Mote.Destroy(DestroyMode.Vanish);
  Field(a,"warmupMote").SetValue(a,null);
  resources.Sound?.End();
  Field(a,"soundCast").SetValue(a,null);
  p.abilities.RemoveAbility(a.def);
 }
 public static bool SimpleTimedHediff(Hediff h,out string reason){
  try{
   var d=h?.def;
   if(d==null||d.GetType()!=typeof(HediffDef)||d.hediffClass!=typeof(HediffWithComps)||h.GetType()!=typeof(HediffWithComps))
    throw new InvalidOperationException("Unsupported health condition class");
   // Only a native countdown comp, not injuries, pregnancy, implants,
   // life-support effects, chemical needs, or temporary ability providers.
   foreach(string flag in new[]{"countsAsAddedPartOrImplant","pregnant","preventsDeath"})
    if(Read(d,flag) is not bool b||b)throw new InvalidOperationException("Structural health effect: "+flag);
   foreach(string field in new[]{"spawnThingOnRemoved","injuryProps","addedPartProps","chemicalNeed","removeWithTags","abilities","modExtensions"})
    if(!Empty(Read(d,field)))throw new InvalidOperationException("Unsupported health effect: "+field);
   var props=List(d,"comps");var comps=List(h,"comps");
   if(props==null||props.Count!=1||props[0]?.GetType()!=typeof(HediffCompProperties_Disappears)||
      comps==null||comps.Count!=1||comps[0]?.GetType()!=typeof(HediffComp_Disappears)||
      !ReferenceEquals(Read(comps[0],"props"),props[0])||Read(props[0],"leaveFreshWounds") is not bool leave||!leave)
    throw new InvalidOperationException("Unsupported countdown or removal callback");
   reason=null;return true;
  }catch(Exception e){reason=e.Message;return false;}
 }

 public static void Collect(Pawn p,string label,ModContentPack pack,DefinitionRegistry registry,List<CleanupOperation> ops,List<string> blocks){
  bool Mine(Def d)=>OwnDefinitionCatalog.IsOwned(d,pack);
  bool Declared(Def d,CleanupRoute r)=>NativeCleanup.Declared(d,pack,registry,r);
  void Block(string category,Def d,string reason)=>blocks.Add(label+" "+category+": "+(d?.defName??"?")+" ("+reason+")");
  void Add<T>(object target,string title,T[] before,int[] selected,Func<T[]> read,Action<T> remove,Func<T,string> name,CleanupPhase phase) where T:class{
   if(selected.Length==0)return;
   ops.Add(new CleanupOperation(target,label+" "+title,before.Cast<object>().ToArray(),selected,
    ()=>read().Cast<object>().ToArray(),v=>remove((T)v),selected.Select(i=>name(before[i])),phase));
  }
  Ability[] Permanent()=>p.abilities?.abilities?.ToArray()??Array.Empty<Ability>();
  var direct=Permanent();var eligible=new HashSet<Ability>(ReferenceEqualityComparer.Instance);
  if(p.abilities!=null){
   foreach(var a in p.abilities.AllAbilitiesForReading)
    if(Mine(a?.def)&&!direct.Any(x=>ReferenceEquals(x,a)))
     Block("temporary ability",a.def,"source tracker requires a dedicated handler");
   foreach(var a in direct.Where(a=>Mine(a?.def))){
    if(p.Dead||!Declared(a.def,CleanupRoute.AbilityTracker)||direct.Count(x=>ReferenceEquals(x?.def,a.def))!=1)
     Block("ability",a.def,"dead pawn, duplicate definition, or missing route");
    else if(!CanStopAbility(a,out var reason))Block("ability",a.def,reason);
    else eligible.Add(a);
   }
  }
  bool IsTarget(Job j)=>j!=null&&(Mine(j.def)||Mine(j.ability?.def));
  bool PermittedJob(Job j){
   if(!IsTarget(j))return false;
   if(p.Dead||!NativeCastJob(j)||j.ability==null||!eligible.Contains(j.ability)||
     Mine(j.def)&&!Declared(j.def,CleanupRoute.JobOrActivity)){
    Block("casting job",Mine(j.def)?j.def:j.ability?.def,"unsupported job or ability source");return false;
   }
   return true;
  }
  if(p.jobs?.jobQueue!=null){
   Job[] Queue(){var result=new List<Job>();foreach(var q in p.jobs.jobQueue)result.Add(q?.job);return result.ToArray();}
   var jobs=Queue();
   // A queued job is cleaned through JobQueue, never by editing its list.
   var remove=Enumerable.Range(0,jobs.Length).Where(i=>PermittedJob(jobs[i])).ToArray();
   Add(p.jobs.jobQueue,"queued casting",jobs,remove,Queue,
    j=>p.jobs.jobQueue.RemoveAll(p,x=>ReferenceEquals(x,j)),j=>j.def.defName,CleanupPhase.QueuedActivity);
  }
  if(p.jobs!=null){
   Job[] Current()=>p.jobs.curJob==null?Array.Empty<Job>():new[]{p.jobs.curJob};
   var jobs=Current();
   Add(p.jobs,"current casting",jobs,Enumerable.Range(0,jobs.Length).Where(i=>PermittedJob(jobs[i])).ToArray(),Current,
    _=>p.jobs.EndCurrentJob(JobCondition.InterruptForced,false,false),j=>j.def.defName,CleanupPhase.CurrentActivity);
  }
  if(p.abilities!=null)Add(p.abilities,"abilities",direct,Enumerable.Range(0,direct.Length).Where(i=>eligible.Contains(direct[i])).ToArray(),
   Permanent,a=>StopAbility(p,a),a=>a.def.defName,CleanupPhase.Ability);
  if(p.health?.hediffSet?.hediffs!=null){
   Hediff[] Health()=>p.health.hediffSet.hediffs.ToArray();
   var conditions=Health();var selected=new List<int>();
   for(int i=0;i<conditions.Length;i++){
    var h=conditions[i];if(!Mine(h?.def))continue;
    if(p.Dead||!Declared(h.def,CleanupRoute.HealthTracker))Block("health effect",h.def,"dead pawn or missing route");
    else if(!SimpleTimedHediff(h,out var why))Block("health effect",h.def,why);
    else selected.Add(i);
   }
   Add(p.health,"temporary health effects",conditions,selected.ToArray(),Health,h=>{
    if(!SimpleTimedHediff(h,out var reason))throw new InvalidOperationException(reason);
    p.health.RemoveHediff(h);
   },h=>h.def.defName,CleanupPhase.TemporaryHealth);
  }
 }
}
