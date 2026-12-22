using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Text;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
namespace MHGenetics;
// Native fallback only without VEF. With VEF, use its own stat-backed effects,
// never both paths. No persistent patches, tracking component or custom genes.
public static class BodyEffects {
 const string VefPackage="oskarpotocki.vanillafactionsexpanded.core";
 static GeneDef huge,slender;
 static volatile bool ready;
 public static bool Ready=>ready;
 public static string Mode {get;private set;}="unavailable";
 static readonly HashSet<MethodBase> matched=new();
 static bool Active(Pawn p,GeneDef d)=>d!=null&&p?.genes!=null&&p.genes.HasActiveGene(d);
 static bool IsHuge(Pawn p)=>Active(p,huge);
 static bool IsSlender(Pawn p)=>!IsHuge(p)&&Active(p,slender);
 static bool IsShaped(Pawn p)=>IsHuge(p)||IsSlender(p);
 static GeneDef OwnGene(string id,ModContentPack pack){
  var g=DefDatabase<GeneDef>.GetNamedSilentFail(id);
  return OwnDefinitionCatalog.IsRegisteredGene(g,pack,OwnDefinitionCatalog.Current)?g:null;
 }
 public static void Initialize(ModContentPack pack){
  ready=false;Mode="unavailable";huge=OwnGene(BodyCatalog.Huge,pack);slender=OwnGene(BodyCatalog.Slender,pack);
  if(huge==null||slender==null){Log.Warning("[MH Genetics] Body catalog definitions unavailable; body genes blocked.");return;}
  try{
   if(!InstallHunger(new Harmony("mh.pawngenetics.hunger")))throw new InvalidOperationException("Food fall hook unavailable");
   if(ModsConfig.IsActive(VefPackage)){
    var size=DefDatabase<StatDef>.GetNamedSilentFail("VEF_CosmeticBodySize_Offset");
    var carry=DefDatabase<StatDef>.GetNamedSilentFail("VEF_MassCarryCapacity");
    var dodge=DefDatabase<StatDef>.GetNamedSilentFail("VEF_RangedDodgeChance");
    if(size==null||carry==null||dodge==null)throw new InvalidOperationException("VEF active, but expected stat definitions missing");
    ConfigureVef(huge,slender,size,carry,dodge);Mode="VEF";ready=true;
   }else{
    if(!InstallNative(new Harmony("mh.pawngenetics.body")))throw new InvalidOperationException("Native body hooks unavailable");
    Mode="native";ready=true;
   }
   Log.Message("[MH Genetics] Body gene effects: "+Mode+"; normal bodies unaffected.");
  }catch(Exception e){ready=false;Mode="unavailable";Log.Error("[MH Genetics] Body effects not ready; new body gene distribution is blocked. "+e);}
 }
 // Edit only the two own defs, only at startup before pawns are loaded. Preserve
 // third-party modifications: conflict instead of replacing existing values.
 internal static void ConfigureVef(GeneDef h,GeneDef s,StatDef size,StatDef carry,StatDef dodge){
  var requested=new[]{(Gene:h,Stat:size,Value:BodyCatalog.CosmeticOffset),(Gene:s,Stat:size,Value:BodyCatalog.CosmeticOffset),(Gene:h,Stat:carry,Value:BodyCatalog.HugeCaravanBonus),(Gene:s,Stat:carry,Value:BodyCatalog.SlenderCaravanBonus),(Gene:h,Stat:dodge,Value:BodyCatalog.HugeRangedDodgeOffset),(Gene:s,Stat:dodge,Value:BodyCatalog.SlenderRangedDodgeOffset)};
  foreach(var x in requested){
   var found=x.Gene.statOffsets?.Where(v=>v.stat==x.Stat).ToArray()??Array.Empty<StatModifier>();
   if(found.Length>1||found.Length==1&&Math.Abs(found[0].value-x.Value)>0.0001f)throw new InvalidOperationException("Conflicting existing body stat "+x.Stat.defName);
  }
  foreach(var x in requested){
   x.Gene.statOffsets??=new();
   if(!x.Gene.statOffsets.Any(v=>v.stat==x.Stat))x.Gene.statOffsets.Add(new StatModifier{stat=x.Stat,value=x.Value});
  }
 }
 // This native method also supplies FoodFallPerTick and NeedInterval, so
 // patch it once in BOTH modes, rather than altering metabolism costs.
 internal static bool InstallHunger(Harmony h){
  var method=AccessTools.Method(typeof(Need_Food),"FoodFallPerTickAssumingCategory",new[]{typeof(HungerCategory),typeof(bool)});
  if(method==null||method.ReturnType!=typeof(float))return false;
  try{h.Patch(method,postfix:new HarmonyMethod(typeof(BodyEffects),nameof(ReduceFoodFall)){priority=Priority.Last});return true;}
  catch(Exception e){h.Unpatch(method,HarmonyPatchType.All,h.Id);Log.Error("[MH Genetics] Food fall hook installation failed: "+e);return false;}
 }
 static void ReduceFoodFall(Pawn ___pawn,ref float __result){__result=BodyCatalog.FoodFall(__result,IsSlender(___pawn));}
 internal static bool InstallNative(Harmony h){
  matched.Clear();
  var hooks=new[]{
   (Target:AccessTools.Method(typeof(PawnRenderer),"ParallelGetPreRenderResults"),Prefix:nameof(DisableCache),Postfix:(string)null,Transpiler:(string)null),
   (Target:AccessTools.Method(typeof(PawnRenderer),"GetDrawParms"),Prefix:(string)null,Postfix:nameof(ScaleMap),Transpiler:(string)null),
   (Target:AccessTools.Method(typeof(MassUtility),nameof(MassUtility.Capacity),new[]{typeof(Pawn),typeof(StringBuilder)}),Prefix:(string)null,Postfix:nameof(AddCaravanCapacity),Transpiler:(string)null),
   (Target:AccessTools.Method(typeof(Projectile),"CheckForFreeIntercept"),Prefix:(string)null,Postfix:(string)null,Transpiler:nameof(InterceptTranspiler)),
   (Target:AccessTools.Method(typeof(Projectile),"ImpactSomething"),Prefix:(string)null,Postfix:(string)null,Transpiler:nameof(InterceptTranspiler))
  };
  HarmonyMethod Patch(string name)=>name==null?null:new HarmonyMethod(typeof(BodyEffects),name);
  try{
   if(hooks.Any(x=>x.Target==null))return false;
   foreach(var x in hooks)h.Patch(x.Target,Patch(x.Prefix),Patch(x.Postfix),Patch(x.Transpiler));
   if(matched.Count!=2)throw new InvalidOperationException("Expected two native projectile interception paths");
   return true;
  }catch(Exception e){
   foreach(var x in hooks.Where(x=>x.Target!=null))h.Unpatch(x.Target,HarmonyPatchType.All,h.Id);
   Log.Error("[MH Genetics] Native body hook installation failed: "+e);return false;
  }
 }
 // Map rendering: bypass atlas caching for the two active genes, then scale
 // the parent X/Z transform instead of individual child textures. Apparel,
 // head, hair and other render-tree children inherit the same transform.
 static void DisableCache(Pawn ___pawn,ref bool disableCache){if(Ready&&IsShaped(___pawn))disableCache=true;}
 static void ScaleMap(ref PawnDrawParms __result){
  if(Ready&&!__result.Portrait&&!__result.Cache&&!__result.Statue&&IsShaped(__result.pawn))
   __result.matrix=__result.matrix*Matrix4x4.Scale(new Vector3(BodyCatalog.NativeVisualScale,1f,BodyCatalog.NativeVisualScale));
 }
 static void AddCaravanCapacity(Pawn p,StringBuilder explanation,ref float __result){
  if(!Ready||__result<=0)return;
  bool h=IsHuge(p),s=IsSlender(p);
  var bonus=BodyCatalog.CaravanBonus(h,s);if(bonus<=0)return;
  __result=BodyCatalog.Carry(__result,h,s);
  if(explanation!=null)explanation.AppendLine().Append("  ").Append((h?huge:slender).LabelCap.ToString()).Append(": +").Append(bonus.ToString("0")).Append(" kg");
 }
 // Negative dodge increases stray interception. Positive dodge reduces stray
 // interception and also evades otherwise direct hits. Match the native body-size
 // probability computation exactly; retain posture, friendly-fire, distance
 // and all later checks. If another transpiler changes it, refuse to guess.
 static bool LoadLocal(CodeInstruction c)=>c.opcode==OpCodes.Ldloc||c.opcode==OpCodes.Ldloc_S||c.opcode==OpCodes.Ldloc_0||c.opcode==OpCodes.Ldloc_1||c.opcode==OpCodes.Ldloc_2||c.opcode==OpCodes.Ldloc_3;
 static bool Float(CodeInstruction c,float value)=>c.opcode==OpCodes.Ldc_R4&&c.operand is float v&&Math.Abs(v-value)<0.000001f;
 internal static IEnumerable<CodeInstruction> InterceptTranspiler(IEnumerable<CodeInstruction> instructions,MethodBase original){
  var code=instructions.ToList();var candidates=new List<int>();
  var size=AccessTools.PropertyGetter(typeof(Pawn),nameof(Pawn.BodySize));
  var clamp=AccessTools.Method(typeof(Mathf),nameof(Mathf.Clamp),new[]{typeof(float),typeof(float),typeof(float)});
  for(int i=1;i+4<code.Count;i++)
   if(LoadLocal(code[i-1])&&code[i].Calls(size)&&Float(code[i+1],0.1f)&&Float(code[i+2],2f)&&code[i+3].Calls(clamp)&&code[i+4].opcode==OpCodes.Mul)candidates.Add(i);
  // Direct hit branch: usedTarget.Thing, false, Impact(Thing,bool).
  // Adjust only that exact target; a dodge still calls Impact(null,false),
  // preserving projectile termination and any normal explosion behavior.
  bool direct=original.Name=="ImpactSomething";var targets=new List<int>();
  if(direct){
   var thing=AccessTools.PropertyGetter(typeof(LocalTargetInfo),nameof(LocalTargetInfo.Thing));
   var impact=AccessTools.Method(typeof(Projectile),"Impact",new[]{typeof(Thing),typeof(bool)});
   for(int i=0;i+2<code.Count;i++)if(code[i].Calls(thing)&&code[i+1].opcode==OpCodes.Ldc_I4_0&&code[i+2].Calls(impact))targets.Add(i+1);
  }
  if(candidates.Count!=1||direct&&targets.Count!=1){matched.Remove(original);ready=false;Log.Warning("[MH Genetics] Unexpected projectile IL; body distribution blocked: "+original);return code;}
  int x=candidates[0];var additions=new List<(int Index,CodeInstruction[] Instructions)>{
   (x+5,new[]{new CodeInstruction(code[x-1].opcode,code[x-1].operand),new CodeInstruction(OpCodes.Call,AccessTools.Method(typeof(BodyEffects),nameof(AdjustIntercept)))})};
  if(direct)additions.Add((targets[0],new[]{new CodeInstruction(OpCodes.Call,AccessTools.Method(typeof(BodyEffects),nameof(AdjustDirectTarget)))}));
  // Insert from high to low indices to preserve the other verified location.
  foreach(var a in additions.OrderByDescending(a=>a.Index))code.InsertRange(a.Index,a.Instructions);
  matched.Add(original);return code;
 }
 static float AdjustIntercept(float chance,Pawn p)=>BodyCatalog.Intercept(chance,Ready&&IsHuge(p),Ready&&IsSlender(p));
 static Thing AdjustDirectTarget(Thing target){
  if(Ready&&target is Pawn pawn&&IsSlender(pawn)&&Rand.Chance(BodyCatalog.DirectDodgeChance(false,true)))return null;
  return target;
 }
}
