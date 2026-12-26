using System;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;
namespace MHGenetics;
// Native Gene instances; no extra per-pawn save data. Own effects are gated on
// active gene identity, not catalog toggle, so old saves keep their effects.
public static class SuperEffects {
 static GeneDef healing,durability,intelligence;
 public static bool Ready {get;private set;}
 static bool Active(Pawn p,GeneDef d)=>Ready&&d!=null&&p?.genes!=null&&p.genes.HasActiveGene(d);
 public static void Initialize(ModContentPack pack){
  Ready=false;
  GeneDef FindOwn(string id){var d=DefDatabase<GeneDef>.GetNamedSilentFail(id);return OwnDefinitionCatalog.IsRegisteredGene(d,pack,OwnDefinitionCatalog.Current)?d:null;}
  healing=FindOwn(SuperCatalog.Healing);durability=FindOwn(SuperCatalog.Durability);intelligence=FindOwn(SuperCatalog.Intelligence);
  if(healing==null||durability==null||intelligence==null)return;
  Ready=Install(new Harmony("mh.pawngenetics.superhealing"));
 }
 internal static bool Install(Harmony h){
  var tick=AccessTools.Method(typeof(Pawn_GeneTracker),"GeneTrackerTickInterval",new[]{typeof(int)});
  var age=AccessTools.Method(typeof(StatPart_FertilityByGenderAge),"AgeFactor",new[]{typeof(Pawn)});
  var stun=AccessTools.Method(typeof(StunHandler),"StunFor",new[]{typeof(int),typeof(Thing),typeof(bool),typeof(bool),typeof(bool)});
  try{
   if(stun==null||stun.ReturnType!=typeof(void)||tick==null||age==null||tick.ReturnType!=typeof(void)||age.ReturnType!=typeof(float))throw new InvalidOperationException("Native healing/fertility targets missing");
   h.Patch(tick,postfix:new HarmonyMethod(typeof(SuperEffects),nameof(Clot)));
   h.Patch(age,postfix:new HarmonyMethod(typeof(SuperEffects),nameof(Fertility)));
   h.Patch(stun,prefix:new HarmonyMethod(typeof(SuperEffects),nameof(Stun)));
   Log.Message("[MH Genetics] Super Healing: clotting, fertility age and native stun hooks ready.");return true;
  }catch(Exception e){
   if(tick!=null)h.Unpatch(tick,HarmonyPatchType.All,h.Id);
   if(age!=null)h.Unpatch(age,HarmonyPatchType.All,h.Id);
   if(stun!=null)h.Unpatch(stun,HarmonyPatchType.All,h.Id);
   Log.Error("[MH Genetics] Super Healing special effects unavailable; new distribution blocked. "+e);return false;
  }
 }
 static void Clot(Pawn ___pawn,int __0){
  if(!Active(___pawn,healing)||___pawn.Dead||!___pawn.IsHashIntervalTick(60,__0))return;
  var wounds=___pawn.health?.hediffSet?.hediffs;
  if(wounds==null)return;
  // Only present, bleeding, currently tendable injuries. No foreign hediff
  // removal, resurrection, new hediff or regeneration of lost parts.
  foreach(var wound in wounds.OfType<Hediff_Injury>().Where(x=>x.Bleeding&&x.TendableNow(false)).ToArray())
   wound.Tended(Rand.Range(0.8f,0.99f),0.99f,1);
 }
 // Native replacement for the reference mod's proprietary stun duration stat.
 // No SHG stat modifier is also applied, to avoid double duration reduction.
 static void Stun(Thing ___parent,ref int __0){if(___parent is Pawn p)__0=SuperCatalog.StunTicks(__0,Active(p,durability),Active(p,intelligence));}
 static void Fertility(Pawn __0,ref float __result){
  if(Active(__0,healing))__result=SuperCatalog.FertilityAgeFactor(__0.ageTracker.AgeBiologicalYearsFloat);
 }
}
