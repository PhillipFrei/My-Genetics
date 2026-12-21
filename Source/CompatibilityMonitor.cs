using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Xml;
using HarmonyLib;
using RimWorld;
using Verse;
namespace MHGenetics;
public static class CompatibilityMonitor {
 sealed class Saved {
  public SaveCompatibility Result;
  public bool Failed;
 }
 static readonly ConditionalWeakTable<Game,Saved> scans=new();
 static int loading,loadGeneration;
 public static int LoadGeneration=>Volatile.Read(ref loadGeneration);
 public static bool Ready {get;private set;}
 public static bool Loading=>Volatile.Read(ref loading)>0||Scribe.mode!=LoadSaveMode.Inactive;
 public static bool Install(Harmony harmony){
  try{
   var method=AccessTools.Method(typeof(Game),"LoadGame",Type.EmptyTypes);
   if(method==null)throw new MissingMethodException("Game.LoadGame()");
   harmony.Patch(method,prefix:new HarmonyMethod(typeof(CompatibilityMonitor),nameof(BeginLoad)),
    finalizer:new HarmonyMethod(typeof(CompatibilityMonitor),nameof(EndLoad)));
   Ready=true;return true;
  }catch(Exception e){
   Ready=false;
   Log.Error("[MH Genetics] Load guard unavailable; automatic distribution paused. "+e);
   return false;
  }
 }
 static void BeginLoad(out bool __state){Interlocked.Increment(ref loading);Interlocked.Increment(ref loadGeneration);UninstallSaveWatch.Flow.Reset();__state=true;}
 static Exception EndLoad(Exception __exception,bool __state){
  if(__state)Interlocked.Decrement(ref loading);
  return __exception;
 }
 public static void ReadSave(Game game,XmlNode root){
  var state=new Saved();
  scans.Remove(game);scans.Add(game,state);
  try{
   state.Result=CompatibilityPolicy.ScanSave(root);
   if(state.Result.HasLegacy)
    Log.Warning("[MH Genetics] Loaded save contains legacy MH random-gene references: "+state.Result.LegacyDefReferences+
     " ("+state.Result.LegacyPawnGenes+" entries in pawn gene lists). No cleanup attempted. Check the original mod before removing it.");
   if(state.Result.FrameworkClassReferences>0){
    var msg="[MH Genetics] Framework class references in loaded pawn gene lists: "+state.Result.FrameworkClassReferences+". Pawns with pending randomizer genes will be skipped.";
    if(ModsConfig.IsActive(CompatibilityPolicy.FrameworkPackage))Log.Message(msg);else Log.Warning(msg);
   }
  }catch(Exception e){state.Failed=true;Log.Warning("[MH Genetics] Compatibility scan failed: "+e.Message);}
 }
 public static SaveCompatibility SavedResult(Game game)=>game!=null&&scans.TryGetValue(game,out var s)?s.Result:null;
 public static bool SavedScanFailed(Game game)=>game!=null&&scans.TryGetValue(game,out var s)&&s.Failed;
 public static bool IsPending(Gene g)=>g!=null&&
  (GenePolicy.IsLegacyPlaceholder(g.def?.defName)||GenePolicy.IsDistributionType(g.GetType())||
   GenePolicy.IsDistributionType(g.def?.geneClass));
 public static bool HasPending(Pawn p)=>p?.genes?.GenesListForReading?.Any(IsPending)==true;
 public sealed record LiveReport(int Inspected,int LegacyPawns,int FrameworkPawns,string[] Examples);
 public static LiveReport ScanLive(){
  var examples=new List<string>();int inspected=0,legacy=0,framework=0;
  foreach(var pawn in PawnsFinder.AllMapsWorldAndTemporary_AliveOrDead.Where(p=>p!=null&&!p.Destroyed&&p.genes!=null).Distinct()){
   inspected++;
   bool old=pawn.genes.GenesListForReading.Any(g=>GenePolicy.IsLegacyPlaceholder(g?.def?.defName));
   bool proxy=pawn.genes.GenesListForReading.Any(g=>IsPending(g)&&!GenePolicy.IsLegacyPlaceholder(g.def?.defName));
   if(old)legacy++;if(proxy)framework++;
   if((old||proxy)&&examples.Count<12)examples.Add(pawn.LabelShortCap+" · "+pawn.GetUniqueLoadID()+" · "+(old?"MH":"Framework"));
  }
  return new(inspected,legacy,framework,examples.ToArray());
 }
}
