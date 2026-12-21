using System;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Verse;
namespace MHGenetics;
public static class HistoryStore {
 static readonly ConditionalWeakTable<Game,GeneticHistory> histories=new();
 public static bool Ready {get;private set;}
 public static bool OmitOnSave {get;set;}
 public static void Reset(Game game){
  if(game!=null)histories.Remove(game);
 }
 public static GeneticHistory For(Game game)=>game==null?null:histories.GetValue(game,_=>new GeneticHistory());
 public static bool Install(Harmony harmony){
  try{
   // Verified in 1.7.5041: the Game.ExposeData save path AND Game.LoadGame
   // call this method at the game XML root. ExposeData alone cannot load.
   var method=AccessTools.Method(typeof(Game),"ExposeSmallComponents",Type.EmptyTypes);
   if(method==null)throw new MissingMethodException("Game.ExposeSmallComponents()");
   harmony.Patch(method,prefix:new HarmonyMethod(typeof(HistoryStore),nameof(BeforeExpose)));
   Ready=true;return true;
  }catch(Exception e){
   Ready=false;
   Log.Error("[MH Genetics] History hook unavailable; distribution disabled. "+e);
   return false;
  }
 }
 static void BeforeExpose(Game __instance)=>Expose(__instance);
 public static void Expose(Game game){
  if(Scribe.mode==LoadSaveMode.LoadingVars){
   var root=Scribe.loader.curXmlParent;
   CompatibilityMonitor.ReadSave(game,root);
   // The field is plain text written by Scribe. Read from the current XML
   // element to avoid cross-reference or parser registration during migration.
   string payload=root?[HistoryCodec.Tag]?.InnerText;
   var state=HistoryCodec.ReadAndMigrate(root,payload,out int migrated);
   histories.Remove(game);histories.Add(game,state);
   if(migrated>0)Log.Message("[MH Genetics] Migrated "+migrated+" legacy history component(s) to plain save data.");
   if(state.LoadFailed)Log.Warning("[MH Genetics] History could not be decoded. Data retained; distribution disabled for this save.");
  }else if(Scribe.mode==LoadSaveMode.Saving){
   string payload=OmitOnSave?null:HistoryCodec.Encode(For(game));
   Scribe_Values.Look(ref payload,HistoryCodec.Tag,null);
   if(OmitOnSave)UninstallSaveWatch.Flow.MarkOmitted(game);
  }
 }
}
