using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace MHGenetics;

// The three world abilities deliberately have no ability comps, custom
// jobs, skyfallers, world objects, arrival actions or persistent mod classes.
// Only the registered native AbilityDefs enter these hooks. A successful
// cast creates/moves a vanilla caravan or a vanilla TravellingTransporters.
public static class WorldPowerEffects {
 static readonly Dictionary<AbilityDef,string> owned=new(ReferenceEqualityComparer.Instance);
 static readonly Dictionary<string,GeneDef> genes=new(StringComparer.Ordinal);
 public static bool Ready {get;private set;}
 public static void Initialize(ModContentPack pack){
  Ready=false;owned.Clear();genes.Clear();
  foreach(string id in PowerCatalog.WorldGeneIds){
   var g=DefDatabase<GeneDef>.GetNamedSilentFail(id);
   var a=DefDatabase<AbilityDef>.GetNamedSilentFail(PowerCatalog.AbilityFor(id));
   if(!OwnDefinitionCatalog.IsRegisteredGene(g,pack,OwnDefinitionCatalog.Current)||
      !NativeCleanup.Declared(a,pack,OwnDefinitionCatalog.Current,CleanupRoute.AbilityTracker)||
      !NativeEffectCleanup.SimpleAbilityDef(a)||g.abilities?.Count!=1||!ReferenceEquals(g.abilities[0],a)){
    Log.Warning("[MH Genetics] World power registry validation failed: "+id);owned.Clear();genes.Clear();return;
   }
   owned.Add(a,id);genes.Add(id,g);
  }
  Ready=Install(new Harmony("mh.pawngenetics.worldpowers"));
 }
 internal static bool Install(Harmony h){
  try{
   var t=new[]{typeof(GlobalTargetInfo)};
   var can=AccessTools.Method(typeof(Ability),"CanApplyOn",t);
   var valid=AccessTools.Method(typeof(Ability),"ValidateGlobalTarget",t);
   var activate=AccessTools.Method(typeof(Ability),"Activate",t);
   var label=AccessTools.Method(typeof(Ability),"WorldMapExtraLabel",t);
   if(can?.ReturnType!=typeof(bool)||valid?.ReturnType!=typeof(bool)||activate?.ReturnType!=typeof(bool)||label?.ReturnType!=typeof(TaggedString))
    throw new InvalidOperationException("Native global ability signatures changed");
   h.Patch(can,postfix:new HarmonyMethod(typeof(WorldPowerEffects),nameof(Valid)));
   h.Patch(valid,postfix:new HarmonyMethod(typeof(WorldPowerEffects),nameof(Valid)));
   h.Patch(activate,prefix:new HarmonyMethod(typeof(WorldPowerEffects),nameof(Activate)));
   h.Patch(label,postfix:new HarmonyMethod(typeof(WorldPowerEffects),nameof(Label)));
   return true;
  }catch(Exception e){h.UnpatchAll(h.Id);Log.Error("[MH Genetics] World power support unavailable: "+e);return false;}
 }
 static bool Own(Ability a,out string id){id=null;return a?.def!=null&&owned.TryGetValue(a.def,out id);}
 sealed record TravelPlan(string Gene,Pawn Caster,PlanetTile Origin,PlanetTile Destination,Map Map,Caravan Caravan,Pawn[] Travellers);
 // Targeting may run per frame. Never mutate anything or enumerate all
 // pawns in the expensive map-wide radius from the world targeter.
 static bool Target(Ability a,GlobalTargetInfo target,string id,out PlanetTile origin,out Map map,out Caravan caravan,out string why){
  try{return TargetCore(a,target,id,out origin,out map,out caravan,out why);}
  catch(Exception e){
   origin=PlanetTile.Invalid;map=null;caravan=null;why="MHG_WorldDestination".Translate();
   Log.WarningOnce("[MH Genetics] World destination validation failed safely: "+e.Message,174210);
   return false;
  }
 }
 static bool TargetCore(Ability a,GlobalTargetInfo target,string id,out PlanetTile origin,out Map map,out Caravan caravan,out string why){
  origin=PlanetTile.Invalid;map=null;caravan=null;why=null;
  var p=a?.pawn;
  if(!Ready||Scribe.mode!=LoadSaveMode.Inactive||p==null||p.Dead||p.Downed||p.Faction!=Faction.OfPlayer||
     !genes.TryGetValue(id,out var g)||p.genes?.HasActiveGene(g)!=true||a.OnCooldown||!a.CanCast){why="MHG_WorldCaster".Translate();return false;}
  bool spawned=p.Spawned;
  map=spawned?p.Map:null;caravan=spawned?null:p.GetCaravan();
  bool caravanMember=caravan!=null&&caravan.Spawned&&caravan.IsPlayerControlled&&caravan.ContainsPawn(p)&&caravan.Shuttle==null;
  if((spawned&&map==null)||(!spawned&&!caravanMember)){
   why="MHG_WorldSource".Translate();return false;
  }
  // Real RW1.7 Pawn.IsColonistPlayerControlled returns false as soon as
  // Spawned is false. Use it on the map only. Additionally require the
  // native caravan owner rule, including for a solo flight from the map.
  if(!PowerCatalog.WorldCasterAllowed(!p.Dead,!p.Downed,p.IsColonist,p.MentalStateDef!=null,
       CaravanUtility.IsOwner(p,Faction.OfPlayer),spawned,spawned&&p.IsColonistPlayerControlled,caravanMember)){
   why="MHG_WorldCaster".Translate();return false;
  }
  origin=map!=null?map.Tile:caravan.Tile;
  if(!target.IsValid){why="MHG_WorldDestination".Translate();return false;}
  var dst=target.Tile;
  if(!origin.Valid||!dst.Valid||origin==dst||origin.Layer!=dst.Layer||
     !origin.Layer.IsRootSurface||!origin.LayerDef.canFormCaravans||!dst.LayerDef.canFormCaravans||
     Find.World.Impassable(origin)||Find.World.Impassable(dst)){
   why="MHG_WorldDestination".Translate();return false;
  }
  if(id==PowerCatalog.Flight&&!PowerCatalog.FlightInRange(Find.WorldGrid.ApproxDistanceInTiles(origin,dst),p.GetStatValue(StatDefOf.MoveSpeed))){
   why="MHG_WorldRange".Translate();return false;
  }
  return true;
 }
 static void Valid(Ability __instance,GlobalTargetInfo __0,ref bool __result){
  if(__result&&Own(__instance,out string id))
   __result=Target(__instance,__0,id,out _,out _,out _,out _);
 }
 static void Label(Ability __instance,GlobalTargetInfo __0,ref TaggedString __result){
  if(Own(__instance,out string id)&&!Target(__instance,__0,id,out _,out _,out _,out string why)&&why!=null)__result=why;
 }
 static bool Plan(Ability a,GlobalTargetInfo target,string id,out TravelPlan plan,out string why){
  plan=null;
  if(!Target(a,target,id,out var origin,out var map,out var caravan,out why))return false;
  var p=a.pawn;var dst=target.Tile;
  Pawn[] pawns;
  if(caravan!=null)pawns=caravan.PawnsListForReading.ToArray();
  else if(id==PowerCatalog.Flight)pawns=new[]{p};
  else{
   int radius=PowerCatalog.GroupRadius(id);
   // Animals from home are only included if the destination naturally
   // supports animals or is another player home, as in the reference rules.
   var destMap=Find.Maps.FirstOrDefault(m=>m.Tile==dst&&m.IsPlayerHome);
   bool animalsOk=!map.IsPlayerHome||destMap!=null||dst.Tile.PrimaryBiome.AllWildAnimals.Any();
   pawns=map.mapPawns.AllPawnsSpawned.Where(x=>PowerCatalog.GroupEligible(!x.Dead,x.Spawned,x.RaceProps.Animal,x.Faction!=null&&x.Faction==p.Faction,animalsOk,
       x.Position.x-p.Position.x,x.Position.z-p.Position.z,radius)).ToArray();
  }
  if(pawns.Length==0||!pawns.Contains(p)||pawns.Distinct(ReferenceEqualityComparer.Instance).Count()!=pawns.Length||
     pawns.Any(x=>x==null||x.Dead||x.Destroyed||(map!=null&&(!x.Spawned||x.Map!=map||x.IsWorldPawn()))||
       (caravan!=null&&!ReferenceEquals(x.GetCaravan(),caravan)))){
   why="MHG_WorldRoster".Translate();return false;
  }
  // Existing caravan members must not be carrying a pawn/item inside yet
  // another unvalidated owner. Ordinary inventories are untouched.
  if(caravan!=null&&pawns.Any(x=>x.carryTracker?.CarriedThing!=null)){why="MHG_WorldCarrying".Translate();return false;}
  plan=new TravelPlan(id,p,origin,dst,map,caravan,pawns);
  return true;
 }
 // Pawn.ExitMap destroys ordinary carried things. Drop them explicitly on
 // the source map before the native exit. No equipment or inventory is
 // touched. A released pawn is considered again by group selection.
 static bool PrepareCarried(Ability a,GlobalTargetInfo target,string id,ref TravelPlan plan,out string why){
  why=null;
  if(plan.Map==null)return true;
  for(int attempt=0;attempt<8;attempt++){
   var carrying=plan.Travellers.Where(x=>x.carryTracker?.CarriedThing!=null).ToArray();
   if(carrying.Length==0)return true;
   foreach(var p in carrying){
    if(!p.Spawned||p.Map!=plan.Map||!p.carryTracker.TryDropCarriedThing(p.Position,ThingPlaceMode.Near,out _)||p.carryTracker.CarriedThing!=null){
     why="MHG_WorldCarrying".Translate();return false;
    }
   }
   if(!Plan(a,target,id,out plan,out why))return false;
  }
  why="MHG_WorldCarrying".Translate();return false;
 }
 static Caravan SourceCaravan(TravelPlan plan){
  if(plan.Caravan!=null)return plan.Caravan;
  // Same starting/direction tile: the native method forms the caravan
  // without starting a path, takes care of ExitMap, world pawn membership,
  // map notifications and held pawn bookkeeping.
  var caravan=CaravanExitMapUtility.ExitMapAndCreateCaravan(plan.Travellers,Faction.OfPlayer,plan.Origin,plan.Origin,PlanetTile.Invalid,false);
  if(caravan==null||!caravan.Spawned||!plan.Travellers.All(caravan.ContainsPawn))
   throw new InvalidOperationException("Native caravan transfer did not retain the complete roster; inspect the origin and caravan before retrying.");
  return caravan;
 }
 static void Warp(TravelPlan plan,Caravan caravan){
  caravan.Tile=plan.Destination;
  caravan.Notify_Teleported(); // native pather clears old route/arrival action
  // Use native map entrance only for a currently loaded player home.
  // Other settlements/sites/caravans are arrived at normally on world view.
  var home=Find.Maps.FirstOrDefault(m=>m.Tile==plan.Destination&&m.IsPlayerHome);
  if(home!=null)CaravanEnterMapUtility.Enter(caravan,home,CaravanEnterMode.Edge,CaravanDropInventoryMode.DoNotDrop,false);
 }
 static bool Fly(TravelPlan plan,Caravan caravan){
  // Attach the EMPTY native pod first. This establishes its real parent and
  // reference-mode save behavior before any pawn leaves the source owner.
  // Source members are already world pawns; never move them to an unowned
  // ThingOwner and only destroy a demonstrably empty source or transport.
  var ship=WorldObjectMaker.MakeWorldObject(WorldObjectDefOf.TravellingTransporters) as TravellingTransporters;
  if(ship==null)throw new InvalidOperationException("Native travelling transport definition unavailable");
  ship.Tile=caravan.Tile;
  ship.SetFaction(Faction.OfPlayer);
  ship.destinationTile=plan.Destination;
  ship.arrivalAction=new TransportersArrivalAction_FormCaravan();
  var contents=new ActiveTransporterInfo{leaveSlag=false};
  var source=caravan.GetDirectlyHeldThings();
  var roster=caravan.PawnsListForReading.OrderBy(p=>ReferenceEquals(p,plan.Caster)?1:0).ToArray();
  bool attached=false;
  try{
   if(roster.Length==0||!roster.All(p=>source.Contains(p)&&p.IsWorldPawn())||
      !roster.Any(p=>CaravanUtility.IsOwner(p,Faction.OfPlayer)))
    throw new InvalidOperationException("Native flight requires an intact world pawn roster and a caravan owner");
   Find.WorldObjects.Add(ship);
   ship.AddTransporter(contents,false);
   attached=true;
   // Native ThingOwner transfer keeps the same Pawn instance and inventory.
   // Do not merge stacks (pawns are individuals).
   foreach(Pawn p in roster){
    if(!source.TryTransferToContainer(p,contents.innerContainer,false)||!contents.innerContainer.Contains(p)||!ship.ContainsPawn(p))
     throw new InvalidOperationException("Native flight cargo transfer failed");
   }
   if(caravan.PawnsListForReading.Count!=0||source.Count!=0||
      roster.Any(p=>!contents.innerContainer.Contains(p)||!ship.ContainsPawn(p)||!p.IsWorldPawn()))
    throw new InvalidOperationException("Incomplete native flight roster");
   if(!caravan.Destroyed)caravan.Destroy();
   return true;
  }catch(Exception e){
   // The native holder remains attached during recovery. Set the destination
   // back to the departure tile BEFORE rollback (a remaining carrier can
   // resolve with native arrival instead of continuing on a failed journey).
   ship.destinationTile=plan.Origin;
   foreach(Pawn p in roster.OrderBy(p=>ReferenceEquals(p,plan.Caster)?0:1)){
    try{
     if(contents.innerContainer.Contains(p)){
      if(!contents.innerContainer.TryTransferToContainer(p,source,false)||!source.Contains(p))
       Log.Warning("[MH Genetics] Pawn remains protected in the native return carrier: "+p);
     }else if(!source.Contains(p)&&p.holdingOwner==null&&!p.Spawned&&!p.Destroyed){
      // A foreign exception may occur between native Remove and TryAdd.
      // Re-own only an actually ownerless, unspawned instance; never clone.
      if(!source.TryAdd(p,false)&&attached&&!contents.innerContainer.TryAdd(p,false))
       Log.Error("[MH Genetics] Could not restore ownerless world pawn: "+p);
     }
    }catch(Exception restoreError){
     Log.Error("[MH Genetics] Native flight rollback encountered an error for "+p+": "+restoreError);
    }
   }
   // A nonempty carrier is intentionally left to the native arrival action.
   // Its contents already have an actual world owner at this point.
   if(ship.Spawned&&!ship.Destroyed&&contents.innerContainer.Count==0){
    try{ship.Destroy();}catch(Exception destroyError){Log.Error("[MH Genetics] Empty flight carrier cleanup failed: "+destroyError);}
   }
   if(contents.innerContainer.Count>0&&source.Count>0&&caravan.Spawned&&!caravan.Destroyed){
    // Residual passengers may have no caravan owner after a partial rollback.
    // Return them to their original caravan rather than forming a new one.
    try{
     caravan.Notify_Teleported();
     ship.arrivalAction=new TransportersArrivalAction_GiveToCaravan(caravan);
    }catch(Exception returnError){Log.Error("[MH Genetics] Native return routing failed: "+returnError);}
   }
   if(contents.innerContainer.Count>0&&source.Count==0&&!caravan.Destroyed){
    try{caravan.Destroy();}catch(Exception destroyError){Log.Error("[MH Genetics] Empty flight source cleanup failed: "+destroyError);}
   }
   Log.Error("[MH Genetics] World flight stopped or partially transferred; inspect the native caravan and return transporter: "+e);
   return false;
  }
 }
 static bool Activate(Ability __instance,GlobalTargetInfo __0,ref bool __result){
  if(!Own(__instance,out string id))return true;
  __result=false;
  try{
   if(!Plan(__instance,__0,id,out var plan,out string why)||!PrepareCarried(__instance,__0,id,ref plan,out why)){
    Messages.Message(why??"MHG_WorldRoster".Translate(),MessageTypeDefOf.RejectInput,false);return false;
   }
   var caravan=SourceCaravan(plan);
   bool success;
   if(id==PowerCatalog.Flight)success=Fly(plan,caravan);
   else{Warp(plan,caravan);success=true;}
   if(success){
    __instance.StartCooldown(PowerCatalog.WorldCooldown(id));
    __result=true;
   }else Messages.Message("MHG_WorldInterrupted".Translate(),MessageTypeDefOf.RejectInput,false);
  }catch(Exception e){
   // Native calls can have side effects. Never destroy an occupied world
   // object, spawn a duplicate pawn, or claim success after an exception.
   Log.Error("[MH Genetics] World travel stopped; inspect origin/destination and the native caravan: "+e);
   Messages.Message("MHG_WorldInterrupted".Translate(),MessageTypeDefOf.RejectInput,false);
  }
  return false;
 }
}
