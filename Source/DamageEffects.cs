using System;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;
namespace MHGenetics;
// Toxin is a separate axis from the impact of a poisoned weapon. Native gas,
// pollution and additional ToxicBuildup from damage all read ToxicResistance.
// Apply exactly once at the final native Thing-stat retrieval, after other
// equipment / gene factors and native caches, without editing any foreign def.
public static class DamageEffects {
 static GeneDef[] toxin=Array.Empty<GeneDef>();
 static StatDef toxicStat;
 public static bool Ready {get;private set;}
 static bool Active(Pawn p,GeneDef d)=>d!=null&&p?.genes!=null&&p.genes.HasActiveGene(d);
 static int ToxinVariant(Pawn p)=>Ready&&toxin.Length==3?DamageCatalog.ActiveVariant(Active(p,toxin[0]),Active(p,toxin[1]),Active(p,toxin[2])):-1;
 public static void Initialize(ModContentPack pack){
  Ready=false;
  toxin=DamageCatalog.ToxinIds.Select(id=>DefDatabase<GeneDef>.GetNamedSilentFail(id)).ToArray();
  if(toxin.Any(d=>!OwnDefinitionCatalog.IsRegisteredGene(d,pack,OwnDefinitionCatalog.Current)))return;
  toxicStat=DefDatabase<StatDef>.GetNamedSilentFail("ToxicResistance");
  if(toxicStat==null)return;
  Ready=Install(new Harmony("mh.pawngenetics.toxic"));
 }
 internal static bool Install(Harmony h){
  var stat=AccessTools.Method(typeof(StatExtension),"GetStatValue",new[]{typeof(Thing),typeof(StatDef),typeof(bool),typeof(int)});
  var gas=AccessTools.Method(typeof(GasUtility),"IsAffectedByExposure",new[]{typeof(Pawn)});
  try{
   if(stat==null||gas==null||stat.ReturnType!=typeof(float)||gas.ReturnType!=typeof(bool))throw new InvalidOperationException("Native poison/gas targets missing");
   h.Patch(stat,postfix:new HarmonyMethod(typeof(DamageEffects),nameof(ScaleResistance)){priority=Priority.Last});
   h.Patch(gas,postfix:new HarmonyMethod(typeof(DamageEffects),nameof(GasExposure)){priority=Priority.Last});
   Log.Message("[MH Genetics] Native poison and gas-exposure hooks ready.");return true;
  }catch(Exception e){
   foreach(var target in new[]{stat,gas}.Where(x=>x!=null))try{h.Unpatch(target,HarmonyPatchType.All,h.Id);}catch(Exception cleanup){Log.Warning("[MH Genetics] Failed to undo toxin hook; effects remain disabled: "+cleanup.Message);}
   Log.Error("[MH Genetics] Toxin effects unavailable; new toxin gene distribution blocked. "+e);return false;
  }
 }
 static void ScaleResistance(Thing __0,StatDef __1,ref float __result){
  if(!Ready||!ReferenceEquals(__1,toxicStat)||__0 is not Pawn p)return;
  int variant=ToxinVariant(p);if(variant>=0)__result=DamageCatalog.ToxicResistance(__result,variant);
 }
 static void GasExposure(Pawn __0,ref bool __result){
  if(__result&&ToxinVariant(__0)==DamageCatalog.Immune)__result=false;
 }
}
