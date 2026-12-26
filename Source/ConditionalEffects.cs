using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;
namespace MHGenetics;
// No custom Gene classes, hediffs, persistent data, or foreign def edits.
public static class ConditionalEffects {
 static GeneDef sun,moon,pain,apparelless,weaponless;
 static readonly HashSet<StatDef> stats=new();
 public static bool Ready {get;private set;}
 static bool Active(Pawn p,GeneDef d)=>Ready&&d!=null&&p?.genes!=null&&p.genes.HasActiveGene(d);
 public static void Initialize(ModContentPack pack){
  Ready=false;stats.Clear();
  GeneDef Own(string id){var d=DefDatabase<GeneDef>.GetNamedSilentFail(id);return OwnDefinitionCatalog.IsRegisteredGene(d,pack,OwnDefinitionCatalog.Current)?d:null;}
  sun=Own(ConditionalCatalog.Sun);moon=Own(ConditionalCatalog.Moon);pain=Own(ConditionalCatalog.Pain);apparelless=Own(ConditionalCatalog.Apparel);weaponless=Own(ConditionalCatalog.Weapon);
  if(new[]{sun,moon,pain,apparelless,weaponless}.Any(x=>x==null))return;
  foreach(var id in ConditionalCatalog.PerformanceStats){
   var d=DefDatabase<StatDef>.GetNamedSilentFail(id);if(d==null){Log.Error("[MH Genetics] Missing conditional stat "+id);return;}stats.Add(d);
  }
  Ready=Install(new Harmony("mh.pawngenetics.conditional"));
 }
 // A map's local solar day is the condition, not artificial light or roof.
 // World pawns without a valid local map have neutral celestial effects.
 static float Factor(Pawn p){
  bool s=Active(p,sun),m=Active(p,moon),a=Active(p,pain);
  if(!s&&!m&&!a)return 1f;
  float? day=(s||m)&&p.MapHeld!=null&&Find.TickManager!=null?GenLocalDate.DayPercent(p.MapHeld):null;
  return ConditionalCatalog.Performance(s,m,day,a,a?p.health?.hediffSet?.PainTotal??0f:0f);
 }
 static bool Block(Pawn p,Thing t)=>t?.def!=null&&ConditionalCatalog.BlocksEquipment(Active(p,apparelless),Active(p,weaponless),t.def.IsApparel,t.def.IsWeapon);
 static void Stat(Thing __0,StatDef __1,ref float __result){
  if(!Ready||__0 is not Pawn p||!stats.Contains(__1))return;
  __result=ConditionalCatalog.ScaleStat(__result,__1.defName,Factor(p));
 }
 // Damage evaluated at native impact time, including ordinary explosive projectiles.
 static void ProjectileDamage(Thing ___launcher,ref int __result){if(Ready&&___launcher is Pawn p)__result=ConditionalCatalog.ScaleProjectile(__result,Factor(p));}
 static void Quality(Pawn __0,ref QualityCategory __result){if(Ready) __result=(QualityCategory)ConditionalCatalog.QualityLevel((int)__result,Factor(__0));}
 static void CanEquip(Thing __0,Pawn __1,ref string __2,ref bool __result){
  if(__result&&Block(__1,__0)){__result=false;__2="MHG_RestrictedEquipment".Translate();}
 }
 static void CanWear(Pawn __0,ref bool __result){if(__result&&Active(__0,apparelless))__result=false;}
 // Preserve items instead of silently consuming them if an equip caller already
 // detached one from the map/owner. If we cannot store it, let native handling
 // proceed and retry the removal through its native tracker on a later tick.
 static bool RejectIncoming(Pawn p,Thing item){
  if(Scribe.mode!=LoadSaveMode.Inactive||!Block(p,item))return false;
  if(item.Spawned||item.holdingOwner!=null)return true;
  try{
   if(p.inventory?.innerContainer?.TryAdd(item,true)==true)return true;
   if(p.Spawned&&GenPlace.TryPlaceThing(item,p.Position,p.Map,ThingPlaceMode.Near,out _))return true;
  }catch(Exception e){Log.WarningOnce("[MH Genetics] Unable to safely redirect equipment: "+e.Message,173101);}
  return false;
 }
 static bool AddEquipment(Pawn ___pawn,ThingWithComps __0)=>!RejectIncoming(___pawn,__0);
 static bool Wear(Pawn ___pawn,Apparel __0)=>!RejectIncoming(___pawn,__0);
 static void GeneChanged(Pawn ___pawn)=>Enforce(___pawn);
 static void Tick(Pawn ___pawn,int __0){
  if(Ready&&___pawn!=null&&___pawn.IsHashIntervalTick(120,__0))Enforce(___pawn);
 }
 // Map: drop with native ownership notifications. Off-map: transfer without
 // creating/destroying objects. Failure leaves the existing item in place.
 internal static void Enforce(Pawn p){
  if(!Ready||p==null||p.Dead||p.Destroyed||Scribe.mode!=LoadSaveMode.Inactive)return;
  bool a=Active(p,apparelless),w=Active(p,weaponless);
  if(!a&&!w)return;
  try{
   if(a&&p.apparel!=null)foreach(var x in p.apparel.WornApparel.ToArray()){
    if(p.Spawned&&p.apparel.TryDrop(x,out _,p.Position,true))continue;
    if(p.inventory?.innerContainer!=null)x.holdingOwner?.TryTransferToContainer(x,p.inventory.innerContainer,true);
   }
   if(w&&p.equipment!=null)foreach(var x in p.equipment.AllEquipmentListForReading.Where(x=>x.def.IsWeapon).ToArray()){
    if(p.Spawned&&p.equipment.TryDropEquipment(x,out _,p.Position,true))continue;
    if(p.inventory?.innerContainer!=null)p.equipment.TryTransferEquipmentToContainer(x,p.inventory.innerContainer);
   }
  }catch(Exception e){Log.WarningOnce("[MH Genetics] Restricted gear could not be safely moved; will retry: "+e.Message,173102);}
 }
 internal static (MethodBase Target,string Prefix,string Postfix)[] Targets()=>new[]{
  ((MethodBase)AccessTools.Method(typeof(StatExtension),"GetStatValue",new[]{typeof(Thing),typeof(StatDef),typeof(bool),typeof(int)}),(string)null,nameof(Stat)),
  ((MethodBase)AccessTools.PropertyGetter(typeof(Projectile),"DamageAmount"),null,nameof(ProjectileDamage)),
  ((MethodBase)AccessTools.Method(typeof(EquipmentUtility),"CanEquip",new[]{typeof(Thing),typeof(Pawn),typeof(string).MakeByRefType(),typeof(bool)}),null,nameof(CanEquip)),
  ((MethodBase)AccessTools.Method(typeof(ApparelProperties),"PawnCanWear",new[]{typeof(Pawn),typeof(bool)}),null,nameof(CanWear)),
  ((MethodBase)AccessTools.Method(typeof(Pawn_EquipmentTracker),"AddEquipment",new[]{typeof(ThingWithComps)}),nameof(AddEquipment),null),
  ((MethodBase)AccessTools.Method(typeof(Pawn_ApparelTracker),"Wear",new[]{typeof(Apparel),typeof(bool),typeof(bool)}),nameof(Wear),null),
  ((MethodBase)AccessTools.Method(typeof(Pawn_GeneTracker),"AddGene",new[]{typeof(GeneDef),typeof(bool)}),null,nameof(GeneChanged)),
  ((MethodBase)AccessTools.Method(typeof(Pawn_GeneTracker),"GeneTrackerTickInterval",new[]{typeof(int)}),null,nameof(Tick)),
  ((MethodBase)AccessTools.Method(typeof(QualityUtility),"GenerateQualityCreatedByPawn",new[]{typeof(Pawn),typeof(SkillDef),typeof(bool)}),null,nameof(Quality))
 };
 internal static bool Install(Harmony h){
  var hooks=Targets();
  HarmonyMethod Patch(string n)=>n==null?null:new HarmonyMethod(typeof(ConditionalEffects),n){priority=Priority.Last};
  try{
   if(hooks.Any(x=>x.Target==null))throw new InvalidOperationException("Native conditional/equipment targets missing");
   foreach(var x in hooks)h.Patch(x.Target,Patch(x.Prefix),Patch(x.Postfix));
   Log.Message("[MH Genetics] Conditional performance and gear restrictions ready.");return true;
  }catch(Exception e){
   foreach(var x in hooks.Where(x=>x.Target!=null))try{h.Unpatch(x.Target,HarmonyPatchType.All,h.Id);}catch(Exception cleanup){Log.Warning("[MH Genetics] Failed to undo conditional hook; effects remain disabled: "+cleanup.Message);}
   Log.Error("[MH Genetics] Conditional effects unavailable; new distribution blocked. "+e);return false;
  }
 }
}
