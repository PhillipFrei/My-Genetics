using System;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using RimWorld;
using Verse;
namespace MHGenetics;
// Refresh at most once per 60 ticks per carrier. Weak-key cache contains
// only numbers, no map/pawn references, never participates in Scribe.
public static class GroupEffects {
 sealed class Entry {
  public volatile Sample Current;
 }
 sealed record Sample(int Tick,int MapId,bool Worker,bool Enemy,int Allies,int Enemies);
 static ConditionalWeakTable<Pawn,Entry> cache=new();
 static GeneDef worker,eviscerator,originalWorker,originalEviscerator;
 static StatDef workSpeed;
 static readonly HashSet<StatDef> enemyStats=new();
 public static bool Ready {get;private set;}
 static bool Active(Pawn p,GeneDef d)=>d!=null&&p?.genes!=null&&p.genes.HasActiveGene(d);
 public static void Initialize(ModContentPack pack){
  Ready=false;cache=new();enemyStats.Clear();
  GeneDef Own(string id){
   var d=DefDatabase<GeneDef>.GetNamedSilentFail(id);
   return OwnDefinitionCatalog.IsRegisteredGene(d,pack,OwnDefinitionCatalog.Current)?d:null;
  }
  GeneDef Original(string id){
   var d=DefDatabase<GeneDef>.GetNamedSilentFail(id);
   return string.Equals(d?.modContentPack?.PackageIdPlayerFacing,GroupCatalog.OriginalPackage,StringComparison.OrdinalIgnoreCase)?d:null;
  }
  worker=Own(GroupCatalog.Worker);eviscerator=Own(GroupCatalog.Eviscerator);
  originalWorker=Original(GroupCatalog.OriginalWorker);originalEviscerator=Original(GroupCatalog.OriginalEviscerator);
  workSpeed=DefDatabase<StatDef>.GetNamedSilentFail("WorkSpeedGlobal");
  foreach(var id in GroupCatalog.StatIds.Where(x=>x!="WorkSpeedGlobal")){
   var d=DefDatabase<StatDef>.GetNamedSilentFail(id);
   if(d==null){Log.Error("[MH Genetics] Missing group stat "+id);return;}enemyStats.Add(d);
  }
  if(worker==null||eviscerator==null||workSpeed==null)return;
  Ready=Install(new Harmony("mh.pawngenetics.groups"));
 }
 // Refresh main-thread only. Off-thread stat reads use an already computed
 // sample, never enumerate a map's mutable pawn list.
 static Sample Read(Pawn p,bool w,bool e){
  if(!p.Spawned||p.Dead||p.Destroyed||Scribe.mode!=LoadSaveMode.Inactive)return null;
  var map=p.Map;var ticker=Find.TickManager;
  if(map==null||ticker==null)return null;
  var now=ticker.TicksGame;var mapId=map.uniqueID;
  if(!UnityData.IsInMainThread){
   if(cache.TryGetValue(p,out var prior)){
    var v=prior.Current;
    if(v!=null&&GroupCatalog.Fresh(v.Tick,now,v.MapId,mapId,v.Worker,v.Enemy,w,e))return v;
   }
   return null;
  }
  var slot=cache.GetValue(p,static _=>new Entry());var old=slot.Current;
  if(old!=null&&GroupCatalog.Fresh(old.Tick,now,old.MapId,mapId,old.Worker,old.Enemy,w,e))return old;
  int allies=0,enemies=0;
  var pos=p.Position;
  // Only actual spawned nearby pawns: held or world pawns are not visible
  // neighbours. Downed living pawns still qualify; no line-of-sight test.
  var pawns=map.mapPawns.AllPawnsSpawned;
  for(int i=0;i<pawns.Count;i++){
   var other=pawns[i];if(other==null||ReferenceEquals(other,p)||!other.Spawned||other.Dead||other.Destroyed)continue;
   var d=other.Position-pos;
   if(w&&allies<GroupCatalog.WorkerCap&&GroupCatalog.InsideRadius(d.x,d.z,GroupCatalog.WorkerRadius)&&
      GroupCatalog.AllyEligible(ReferenceEquals(other.Faction,p.Faction),other.RaceProps.Humanlike,false,false,true))allies++;
   if(e&&enemies<GroupCatalog.EvisceratorCap&&GroupCatalog.InsideRadius(d.x,d.z,GroupCatalog.EvisceratorRadius)&&
      GroupCatalog.EnemyEligible(other.HostileTo(p),false,false,true))enemies++;
   if((!w||allies>=GroupCatalog.WorkerCap)&&(!e||enemies>=GroupCatalog.EvisceratorCap))break;
  }
  return slot.Current=new Sample(now,mapId,w,e,allies,enemies);
 }
 // Scale the unfinalized native pawn stat, before normal postprocess/clamps.
 // This also affects native stat card reads. Existing conditional performance
 // is applied later by its separate StatExtension hook, without duplication.
 static void Scale(StatDef ___stat,StatRequest __0,ref float __result){
  if(!Ready||___stat==null||__0.Thing is not Pawn p)return;
  bool work=ReferenceEquals(___stat,workSpeed),combat=enemyStats.Contains(___stat);
  if(!work&&!combat)return;
  bool w=Active(p,worker)&&!Active(p,originalWorker);
  bool e=Active(p,eviscerator)&&!Active(p,originalEviscerator);
  if((!work||!w)&&(!combat||!e))return;
  var v=Read(p,w,e);
  if(v!=null)__result*=GroupCatalog.Factor(___stat.defName,w,e,v.Allies,v.Enemies,true);
 }
 internal static MethodInfo Target()=>AccessTools.Method(typeof(StatWorker),"GetValueUnfinalized",new[]{typeof(StatRequest),typeof(bool)});
 internal static bool Install(Harmony h){
  var target=Target();
  try{
   if(target==null||target.ReturnType!=typeof(float)||AccessTools.Field(typeof(StatWorker),"stat")?.FieldType!=typeof(StatDef))
    throw new InvalidOperationException("Native unfinalized pawn stat target missing");
   h.Patch(target,postfix:new HarmonyMethod(typeof(GroupEffects),nameof(Scale)){priority=Priority.Last});
   Log.Message("[MH Genetics] Group worker and eviscerator native stat hook ready.");return true;
  }catch(Exception e){
   if(target!=null)try{h.Unpatch(target,HarmonyPatchType.All,h.Id);}catch(Exception cleanup){Log.Warning("[MH Genetics] Failed to undo group hook; effects remain disabled: "+cleanup.Message);}
   Log.Error("[MH Genetics] Group effects unavailable; new group gene distribution blocked. "+e);return false;
  }
 }
}
