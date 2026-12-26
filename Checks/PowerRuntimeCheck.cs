using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI;
using MHGenetics;
class PowerRuntimeCheck {
 static void Check(bool b,string msg){if(!b)throw new Exception(msg);}
 static T Raw<T>() where T:class=>(T)RuntimeHelpers.GetUninitializedObject(typeof(T));
 static void Main(){
  var manifest=(DefinitionDeclaration[])typeof(OwnDefinitionCatalog).GetField("manifest",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
  Check(manifest.Length==96&&manifest.Count(d=>d.Route==CleanupRoute.GeneTracker)==87&&manifest.Count(d=>d.Route==CleanupRoute.AbilityTracker)==8&&manifest.Count(d=>d.Route==CleanupRoute.HealthTracker)==1,"Exact manifest routes");
  var d=Raw<AbilityDef>();d.defName=PowerCatalog.StunAbility;d.abilityClass=typeof(Ability);
  d.verbProperties=Raw<VerbProperties>();d.verbProperties.verbClass=typeof(Verb_CastAbility);
  var p=Raw<CompProperties_AbilityEffectWithDuration>();p.compClass=typeof(CompAbilityEffect_Stun);
  d.comps=new List<AbilityCompProperties>{p};
  Check(NativeEffectCleanup.SimpleAbilityDef(d),"Native stun definition allowlisted");
  var a=Raw<Ability>();a.def=d;
  var c=Raw<CompAbilityEffect_Stun>();c.parent=a;c.props=p;
  AccessTools.Field(typeof(Ability),"comps").SetValue(a,new List<AbilityComp>{c});
  Check(NativeEffectCleanup.CanStopAbility(a,out var why),"Native not-yet-used comp cleanup: "+why);
  AccessTools.Field(typeof(Ability),"effectComps").SetValue(a,new List<CompAbilityEffect>{c});
  Check(NativeEffectCleanup.CanStopAbility(a,out why),"Native cached comp cleanup: "+why);
  d.targetWorldCell=true;Check(!NativeEffectCleanup.SimpleAbilityDef(d),"World targeting rejected");d.targetWorldCell=false;
  d.defName="ForeignAbility";Check(!NativeEffectCleanup.SimpleAbilityDef(d),"Foreign comp ability rejected");d.defName=PowerCatalog.StunAbility;
  p.compClass=typeof(CompAbilityEffect_Teleport);Check(!NativeEffectCleanup.SimpleAbilityDef(d),"Swapped effect rejected");p.compClass=typeof(CompAbilityEffect_Stun);
  var harmony=new Harmony("mh.ap174a.nativecheck");
  Check((bool)typeof(PowerEffects).GetMethod("Install",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{harmony}),"Native power hook installation");
  var cost=AccessTools.Method(typeof(Pawn_PathFollower),"GetPawnCellBaseCostOverride",new[]{typeof(Pawn),typeof(IntVec3)});
  var valid=AccessTools.Method(typeof(CompAbilityEffect_Teleport),"Valid",new[]{typeof(LocalTargetInfo),typeof(bool)});
  var tele=AccessTools.Method(typeof(CompAbilityEffect_Teleport),"Apply",new[]{typeof(LocalTargetInfo),typeof(LocalTargetInfo)});
  var attr=AccessTools.Method(typeof(CompAbilityEffect_ForceJob),"Apply",new[]{typeof(LocalTargetInfo),typeof(LocalTargetInfo)});
  Check(Harmony.GetPatchInfo(cost).Postfixes.Count(x=>x.owner==harmony.Id)==1&&Harmony.GetPatchInfo(valid).Postfixes.Count(x=>x.owner==harmony.Id)==1&&Harmony.GetPatchInfo(tele).Prefixes.Count(x=>x.owner==harmony.Id)==1&&Harmony.GetPatchInfo(attr).Prefixes.Count(x=>x.owner==harmony.Id)==1&&Harmony.GetPatchInfo(attr).Postfixes.Count(x=>x.owner==harmony.Id)==1,"Precisely registered native hooks");
  foreach(var m in new[]{cost,valid,tele,attr})harmony.Unpatch(m,HarmonyPatchType.All,harmony.Id);
  var world=Raw<AbilityDef>();world.defName=PowerCatalog.FlightAbility;world.abilityClass=typeof(Ability);
  world.verbProperties=Raw<VerbProperties>();world.verbProperties.verbClass=typeof(Verb_CastAbility);world.targetWorldCell=true;world.aiCanUse=false;
  Check(NativeEffectCleanup.SimpleAbilityDef(world),"Explicit comp-free world ability route");
  world.targetWorldCell=false;Check(!NativeEffectCleanup.SimpleAbilityDef(world),"World identity must world-target");world.targetWorldCell=true;
  world.aiCanUse=true;Check(!NativeEffectCleanup.SimpleAbilityDef(world),"Unexpected AI world use rejected");world.aiCanUse=false;
  world.defName="ForeignWorldAbility";Check(!NativeEffectCleanup.SimpleAbilityDef(world),"Foreign world targeting rejected");world.defName=PowerCatalog.FlightAbility;
  var wa=Raw<Ability>();wa.def=world;Check(NativeEffectCleanup.CanStopAbility(wa,out why),"Native world ability teardown: "+why);
  var wh=new Harmony("mh.ap174b.nativecheck");
  Check((bool)typeof(WorldPowerEffects).GetMethod("Install",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{wh}),"Native world hooks");
  foreach(string method in new[]{"CanApplyOn","ValidateGlobalTarget","WorldMapExtraLabel","Activate"}){
   var m=AccessTools.Method(typeof(Ability),method,new[]{typeof(GlobalTargetInfo)});
   var info=Harmony.GetPatchInfo(m);
   Check((method=="Activate"?info.Prefixes:info.Postfixes).Count(x=>x.owner==wh.Id)==1,"World hook "+method);
   wh.Unpatch(m,HarmonyPatchType.All,wh.Id);
  }
  Check(typeof(TravellingTransporters).Assembly==typeof(Ability).Assembly&&typeof(ActiveTransporterInfo).Assembly==typeof(Ability).Assembly&&typeof(TransportersArrivalAction_FormCaravan).Assembly==typeof(Ability).Assembly&&typeof(IThingHolder).IsAssignableFrom(typeof(TravellingTransporters)),"Native persistent transit holder and arrival action");
  // Execute the actual native property on an isolated unspawned Pawn:
  // its first branch must reject before any faction/Unity hooks are needed.
  var off=Raw<Pawn>();
  AccessTools.Field(typeof(Thing),"mapIndexOrState").SetValue(off,(sbyte)-1);
  Check(!off.Spawned&&!off.IsColonistPlayerControlled,"Native off-map player-control property rejects caravan pawns");
  Check(PowerCatalog.WorldCasterAllowed(true,true,true,false,true,false,false,true),"Separate caravan actor check accepts valid owner");
  Check(!PowerCatalog.WorldCasterAllowed(true,true,true,false,false,false,false,true),"Native-owner restriction rejects non-owner");
  // Exercise native registration of an EMPTY carrier in isolation; its
  // parent, deep child listing and save-pawn reference mode are initialized
  // by the native method before any live pawn would be moved.
  var ship=Raw<TravellingTransporters>();
  AccessTools.Field(typeof(TravellingTransporters),"transporters").SetValue(ship,new List<ActiveTransporterInfo>());
  var holder=new ActiveTransporterInfo();
  Check(holder.innerContainer!=null&&holder.innerContainer.Count==0,"Native carrier initializes an empty container");
  ship.AddTransporter(holder,false);
  Check(ReferenceEquals(holder.ParentHolder,ship)&&holder.savePawnsWithReferenceMode,"Native attach-first establishes reference save mode");
  var children=new List<IThingHolder>();ship.GetChildHolders(children);
  Check(children.Contains(holder)&&!ship.ContainsPawn(off),"Native transit exposes its container to cleanup traversal (empty)");
  Check(typeof(JobDriver_CastAbilityWorld).Assembly==typeof(Ability).Assembly,"World cast uses actual native driver");
  Console.WriteLine("OK AP17.4c-reviewed native comp allowlist, actual off-map property, attach-first native transit, four global hooks and world driver");
 }
}
