using System;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;
namespace MHGenetics;

// The effect comps are exact native types; only these narrow patches supply
// checks that are not exposed by vanilla XML and the passive terrain override.
public static class PowerEffects {
 static GeneDef flight;
 static AbilityDef teleport,attraction;
 public static bool Ready {get;private set;}
 public static void Initialize(ModContentPack pack){
  Ready=false;flight=DefDatabase<GeneDef>.GetNamedSilentFail(PowerCatalog.Flight);
  var registry=OwnDefinitionCatalog.Current;
  if(!OwnDefinitionCatalog.IsRegisteredGene(flight,pack,registry))return;
  foreach(string id in PowerCatalog.GeneIds){
   var g=DefDatabase<GeneDef>.GetNamedSilentFail(id);
   if(!OwnDefinitionCatalog.IsRegisteredGene(g,pack,registry))return;
   var ability=PowerCatalog.AbilityFor(id);
   if(ability==null){if(g.abilities!=null&&g.abilities.Count!=0)return;continue;}
   if(g.abilities?.Count!=1||g.abilities[0].defName!=ability||
      !NativeCleanup.Declared(g.abilities[0],pack,registry,CleanupRoute.AbilityTracker)||
      !NativeEffectCleanup.SimpleAbilityDef(g.abilities[0]))return;
  }
  teleport=DefDatabase<AbilityDef>.GetNamedSilentFail(PowerCatalog.TeleportAbility);
  attraction=DefDatabase<AbilityDef>.GetNamedSilentFail(PowerCatalog.AttractionAbility);
  var dodge=DefDatabase<HediffDef>.GetNamedSilentFail(PowerCatalog.DodgeHediff);
  if(!NativeCleanup.Declared(dodge,pack,registry,CleanupRoute.HealthTracker))return;
  Ready=Install(new Harmony("mh.pawngenetics.powers"));
 }
 internal static bool Install(Harmony h){
  try{
   var cost=AccessTools.Method(typeof(Pawn_PathFollower),"GetPawnCellBaseCostOverride",new[]{typeof(Pawn),typeof(IntVec3)});
   var valid=AccessTools.Method(typeof(CompAbilityEffect_Teleport),"Valid",new[]{typeof(LocalTargetInfo),typeof(bool)});
   var apply=AccessTools.Method(typeof(CompAbilityEffect_Teleport),"Apply",new[]{typeof(LocalTargetInfo),typeof(LocalTargetInfo)});
   var force=AccessTools.Method(typeof(CompAbilityEffect_ForceJob),"Apply",new[]{typeof(LocalTargetInfo),typeof(LocalTargetInfo)});
   if(cost?.ReturnType!=typeof(int?)||valid?.ReturnType!=typeof(bool)||apply?.ReturnType!=typeof(void)||force?.ReturnType!=typeof(void))
    throw new InvalidOperationException("Unexpected native power signatures");
   h.Patch(cost,postfix:new HarmonyMethod(typeof(PowerEffects),nameof(Terrain)));
   h.Patch(valid,postfix:new HarmonyMethod(typeof(PowerEffects),nameof(TeleportValid)));
   h.Patch(apply,prefix:new HarmonyMethod(typeof(PowerEffects),nameof(TeleportApply)));
   h.Patch(force,prefix:new HarmonyMethod(typeof(PowerEffects),nameof(Attract)),postfix:new HarmonyMethod(typeof(PowerEffects),nameof(AttractAfter)));
   return true;
  }catch(Exception e){h.UnpatchAll(h.Id);Log.Error("[MH Genetics] Local power support unavailable: "+e);return false;}
 }
 static void Terrain(Pawn __0,ref int? __result){
  if(Ready&&flight!=null&&__0?.genes?.HasActiveGene(flight)==true)__result=0;
 }
 static bool Target(Ability a,LocalTargetInfo t){
  var p=t.Pawn;var caster=a?.pawn;
  return p!=null&&caster!=null&&p.Map==caster.Map&&PowerCatalog.TargetAllowed(!p.Dead,p.Spawned,p.RaceProps.Animal,p.Faction==caster.Faction,p.RaceProps.IsMechanoid);
 }
 static bool OwnTeleport(Ability a)=>Ready&&teleport!=null&&ReferenceEquals(a?.def,teleport);
 static void TeleportValid(Ability ___parent,LocalTargetInfo __0,ref bool __result){
  if(__result&&OwnTeleport(___parent)&&!Target(___parent,__0))__result=false;
 }
 static bool TeleportApply(Ability ___parent,LocalTargetInfo __0)=>!OwnTeleport(___parent)||Target(___parent,__0);
 static bool OwnAttraction(Ability a)=>Ready&&attraction!=null&&ReferenceEquals(a?.def,attraction);
 // Native ForceJob uses a native job and contains no mod definition/class
 // reference in the job. Guard incapacitated targets; no persistent marker.
 static bool Attract(Ability ___parent,LocalTargetInfo __0,out Job __state){
  __state=null;
  if(!OwnAttraction(___parent))return true;
  var p=__0.Pawn;
  if(p==null||!p.Spawned||p.Dead||p.Downed||p.jobs==null)return false;
  __state=p.jobs.curJob;
  return true;
 }
 static void AttractAfter(Ability ___parent,LocalTargetInfo __0,Job __state){
  if(!OwnAttraction(___parent))return;
  var p=__0.Pawn;var j=p?.jobs?.curJob;
  if(p==null||p.Downed||p.Dead||j==null||ReferenceEquals(j,__state)||j.def!=JobDefOf.GotoMindControlled||j.expiryInterval<=0)return;
  j.expiryInterval=SuperEffects.ScaleStunDuration(p,j.expiryInterval);
 }
}
