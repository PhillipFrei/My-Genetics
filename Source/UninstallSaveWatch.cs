using System;
using System.IO;
using System.Security.Cryptography;
using HarmonyLib;
using Verse;
namespace MHGenetics;

// Observe the existing native SaveGame path, never replace or initiate it.
// SaveGame catches some native failures, so a valid file audit is mandatory.
public static class UninstallSaveWatch {
 public static readonly UninstallFlow Flow=new();
 public static bool Ready {get;private set;}
 public static bool Install(Harmony harmony){
  try{
   var method=AccessTools.Method(typeof(GameDataSaveLoader),"SaveGame",new[]{typeof(string)});
   if(method==null)throw new MissingMethodException("GameDataSaveLoader.SaveGame(string)");
   harmony.Patch(method,prefix:new HarmonyMethod(typeof(UninstallSaveWatch),nameof(BeforeSave)),
    finalizer:new HarmonyMethod(typeof(UninstallSaveWatch),nameof(AfterSave)));
   Ready=true;return true;
  }catch(Exception e){Ready=false;Log.Warning("[MH Genetics] Guided save tracking unavailable: "+e.Message);return false;}
 }
 static void BeforeSave(string fileName,out UninstallFlow.Attempt __state){
  __state=null;
  try{
   if(!Ready||!Flow.ArmedFor(Current.Game)||!HistoryStore.OmitOnSave||CompatibilityMonitor.Loading)return;
   if(string.IsNullOrEmpty(fileName)||fileName.StartsWith(GameDataSaveLoader.AutosavePrefix,StringComparison.OrdinalIgnoreCase))return;
   var path=Path.GetFullPath(GenFilePaths.FilePathForSavedGame(fileName));
   __state=Flow.Begin(Current.Game,path,File.Exists(path),HistoryStore.OmitOnSave,true);
  }catch(Exception e){Log.Warning("[MH Genetics] Could not track new save: "+e.Message);}
 }
 static Exception AfterSave(Exception __exception,UninstallFlow.Attempt __state){
  if(__state==null)return __exception;
  SaveStamp stamp=null;bool success=false;
  try{
   if(__exception==null&&HistoryStore.OmitOnSave&&Flow.ArmedFor(Current.Game)&&Flow.CanFinish(__state)){
    var file=new FileInfo(__state.Path);
    using var stream=file.Open(FileMode.Open,FileAccess.Read,FileShare.Read);
    stamp=Fingerprint(file,stream);
    success=true;
   }
  }catch(Exception e){Log.Warning("[MH Genetics] New save could not be verified: "+e.Message);}
  finally{Flow.Finish(__state,stamp,success);}
  return __exception;
 }
 public static SaveStamp Fingerprint(FileInfo file,FileStream stream){
  file.Refresh();
  var len=file.Length;var write=file.LastWriteTimeUtc.Ticks;
  if(stream.Length!=len)throw new IOException("Save length changed");
  stream.Position=0;var hash=Convert.ToHexString(SHA256.HashData(stream));stream.Position=0;
  file.Refresh();
  if(file.Length!=len||file.LastWriteTimeUtc.Ticks!=write)throw new IOException("Save changed during fingerprint");
  return new SaveStamp(file.FullName,len,write,hash);
 }
}
