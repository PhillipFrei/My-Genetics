using System;
using System.Collections.Generic;
using System.Linq;
using Verse;
using RimWorld;
namespace MHGenetics;
public static class NativeCleanup {
 static bool Owned(Def d,ModContentPack pack)=>OwnDefinitionCatalog.IsOwned(d,pack);
 public static bool Declared(Def d,ModContentPack pack,DefinitionRegistry registry,CleanupRoute route)=>
  d!=null&&Owned(d,pack)&&registry!=null&&registry.Entries.Any(e=>e.Discovered&&e.Route==route&&e.Key.TypeName==d.GetType().FullName&&e.Key.DefName==d.defName);
 public static bool DeclaredGene(GeneDef d,ModContentPack pack,DefinitionRegistry registry)=>Declared(d,pack,registry,CleanupRoute.GeneTracker);
 public static bool SimplePawnGene(Gene g)=>SimplePawnGene(g,null);
 static bool SimplePawnGene(Gene g,Func<AbilityDef,bool> permitted)=>g!=null&&g.GetType()==typeof(Gene)&&g.def!=null&&g.def.GetType()==typeof(GeneDef)&&g.def.geneClass==typeof(Gene)&&
  (g.def.modExtensions==null||g.def.modExtensions.Count==0)&&(g.def.abilities==null||g.def.abilities.Count==0||permitted!=null&&g.def.abilities.All(permitted))&&
  (g.def.forcedTraits==null||g.def.forcedTraits.Count==0)&&(g.def.suppressedTraits==null||g.def.suppressedTraits.Count==0)&&g.def.passionMod==null;
 // The native 'Debug_RemoveGene' is the public single-gene removal method
 // in 1.7. Its IL removes the list item and calls DirtyCache (name/overrides).
 public static void RemoveFromSet(GeneSet set,GeneDef def)=>set.Debug_RemoveGene(def);
 public static CleanupPlan Build(Game game,ModContentPack pack,DefinitionRegistry registry){
  var ops=new List<CleanupOperation>();var blocks=new List<string>();
  if(game==null||pack==null||registry==null)return new(ops,new[]{"Game or definition registry unavailable"});
  if(registry.Entries.Count==0)return new(ops,blocks);
  bool Mine(Def d)=>Owned(d,pack);
  void Block(string label,Def d){if(Mine(d))blocks.Add(label+": "+d.defName+" (handler pending)");}
  void Group<T>(object target,string label,T[] before,Func<T,GeneDef> def,Func<T,bool> safe,Func<T[]> read,Action<T> remove,bool preserveNonEmpty) where T:class{
   if(before.Any(v=>v==null||def(v)==null)){blocks.Add(label+": invalid/null gene entry");return;}
   var items=before.Select(v=>{
    var d=def(v);bool own=Mine(d);
    return new CleanupItem(d.defName,own,!own||DeclaredGene(d,pack,registry)&&safe(v),d.prerequisite?.defName,"missing route or unsupported native cleanup");
   }).ToArray();
   var choice=CleanupPolicy.Select(items,preserveNonEmpty);
   foreach(string b in choice.Blockers)blocks.Add(label+": "+b);
   if(choice.Remove.Count>0)ops.Add(new CleanupOperation(target,label,before.Cast<object>().ToArray(),choice.Remove.ToArray(),()=>read().Cast<object>().ToArray(),v=>remove((T)v),choice.Remove.Select(i=>items[i].Id)));
  }
  var seenSets=new HashSet<GeneSet>(ReferenceEqualityComparer.Instance);
  void Set(GeneSet s,string label,bool safeHolder){
   if(s==null)return;
   var before=s.GenesListForReading.ToArray();
   if(!safeHolder&&before.Any(Mine))blocks.Add(label+": unsupported holder");
   if(!seenSets.Add(s))return;
   Group(s,label,before,d=>d,d=>safeHolder,()=>s.GenesListForReading.ToArray(),d=>RemoveFromSet(s,d),true);
  }
  try{
   if(registry.UnclassifiedCount>0)blocks.Add("Own definitions without cleanup route: "+registry.UnclassifiedCount);
   // Def dependencies in an external mod may remain even if no pawn uses it.
   foreach(var d in DefDatabase<GeneDef>.AllDefs)
    if(!Mine(d)&&Mine(d.prerequisite))blocks.Add("External definition "+d.defName+" requires "+d.prerequisite.defName);
   // A native RemoveGene also removes its granted abilities by def. Do not
   // remove an independently supplied foreign/shared ability or grant source.
   if(DefDatabase<AbilityDef>.AllDefs.Any(Mine)){
    foreach(var d in DefDatabase<GeneDef>.AllDefs)
     if(!Mine(d)&&d.abilities!=null&&d.abilities.Any(Mine))blocks.Add("External gene grants own ability: "+d.defName);
    foreach(var d in DefDatabase<HediffDef>.AllDefs)
     if(!Mine(d)&&NativeEffectCleanup.GrantsOwnedAbility(d,Mine))blocks.Add("External health condition grants own ability: "+d.defName);
   }
   var things=new HashSet<Thing>(ReferenceEqualityComparer.Instance);
   var pawns=new HashSet<Pawn>(PawnsFinder.AllMapsWorldAndTemporary_AliveOrDead.Where(p=>p!=null),ReferenceEqualityComparer.Instance);
   var held=new List<Thing>();
   void Holder(IThingHolder h){
    if(h==null)return;
    ThingOwnerUtility.GetAllThingsRecursively(h,held,true,null);
    foreach(var t in held)if(t!=null)things.Add(t);
   }
   foreach(var map in game.Maps){
    ThingOwnerUtility.GetAllThingsRecursively<Thing>(map,ThingRequest.ForGroup(ThingRequestGroup.Everything),held,true,null,true);
    foreach(var t in held)if(t!=null)things.Add(t);
   }
   foreach(var w in Find.WorldObjects.AllWorldObjects){
    Block("World object",w.def);
    if(w is IThingHolder holder)Holder(holder);
   }
   if((object)Find.CurrentGravship is IThingHolder gravship)Holder(gravship);
   foreach(var quest in Find.QuestManager.QuestsListForReading)
    foreach(var part in quest.PartsListForReading)if(part is IThingHolder h)Holder(h);
   foreach(var p in pawns.ToArray())Holder(p);
   foreach(var p in things.OfType<Pawn>())pawns.Add(p);
   foreach(var p in pawns){
    string label="Pawn "+p.GetUniqueLoadID();
    if(p.Destroyed)continue;
    Block(label,p.def);Block(label,p.kindDef);
    if(p.genes!=null){
     var tracker=p.genes;
     Block(label+" xenotype",tracker.Xenotype);
     Group(tracker,label,tracker.GenesListForReading.ToArray(),g=>g.def,g=>SimplePawnGene(g,d=>!p.Dead&&Declared(d,pack,registry,CleanupRoute.AbilityTracker)&&NativeEffectCleanup.SimpleAbilityDef(d)),()=>tracker.GenesListForReading.ToArray(),g=>tracker.RemoveGene(g),false);
    }
    NativeEffectCleanup.Collect(p,label,pack,registry,ops,blocks);
    if(p.health?.hediffSet?.hediffs!=null)foreach(var h in p.health.hediffSet.hediffs){
     if(h is HediffWithParents pregnancy)Set(pregnancy.geneSet,label+" pregnancy",h.GetType().Assembly==typeof(HediffWithParents).Assembly);
    }
   }
   foreach(var t in things){
    if(t.Destroyed)continue;
    Block("Thing "+t.GetUniqueLoadID(),t.def);
    if(t is GeneSetHolderBase holder)Set(holder.GeneSet,"Gene holder "+t.GetUniqueLoadID(),t.GetType().Assembly==typeof(GeneSetHolderBase).Assembly);
   }
   if(game.customXenogermDatabase!=null)
    foreach(var x in game.customXenogermDatabase.CustomXenogermsForReading){
     Block("Custom xenogerm icon",x.iconDef);
     if(x.genesets!=null)foreach(var s in x.genesets)Set(s,"Custom xenogerm "+x.name,true);
    }
   if(game.customXenotypeDatabase?.customXenotypes!=null)
    foreach(var x in game.customXenotypeDatabase.customXenotypes.Distinct(ReferenceEqualityComparer.Instance).Cast<CustomXenotype>()){
     Block("Custom xenotype icon",x.iconDef);
     if(x.genes!=null)Group(x,"Custom xenotype "+x.name,x.genes.ToArray(),d=>d,d=>true,()=>x.genes.ToArray(),d=>x.genes.Remove(d),true);
    }
  }catch(Exception e){blocks.Add("Live scan failed: "+e.Message);}
  return new CleanupPlan(ops,blocks);
 }
}
