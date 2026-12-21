using System;
using System.IO;
using System.Linq;
using Verse;
namespace MHGenetics;
public partial class Entry {
 UninstallReport removalReport;
 string removalFile,removalError;
 DateTime removalTime;
 bool backupConfirmed;
 SaveStamp removalStamp;
 void InvalidateRemovalEvidence(){
  UninstallSaveWatch.Flow.Reset();
  ClearRemovalAudit();
 }
 void ClearRemovalAudit(){
  removalReport=null;removalFile=null;removalError=null;removalStamp=null;
 }
 void SyncRemovalSession(){
  if(ReferenceEquals(cleanupGame,Current.Game)&&cleanupLoadGeneration==CompatibilityMonitor.LoadGeneration)return;
  cleanupGame=Current.Game;cleanupLoadGeneration=CompatibilityMonitor.LoadGeneration;
  cleanupFailed=false;backupConfirmed=false;ClearCleanupPreview();InvalidateRemovalEvidence();
 }
 bool LiveClean=>CleanupReady&&!cleanupFailed&&cleanupPreview!=null&&cleanupPreview.Count==0&&cleanupPreview.Blockers.Count==0;

 void SetRemovalMode(bool prepared){
  if(cleanupFailed)return;
  cfg.uninstallPrepared=prepared;
  cfg.enabled=false;
  HistoryStore.OmitOnSave=prepared;
  backupConfirmed=false;InvalidateRemovalEvidence();
  ClearCleanupPreview();
  WriteSettings();
 }
 void AskRemoval(string message,Action confirm){
  Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(message,confirm,true));
 }
 void PickRemovalFile(){
  try{
   var files=GenFilePaths.AllSavedGameFiles.OrderByDescending(f=>f.LastWriteTimeUtc).ToArray();
   if(files.Length==0){ClearRemovalAudit();removalError=T("Keine Spielstände gefunden.","No saved games found.");return;}
   Menu(files.Select(f=>f.Name+" · "+f.LastWriteTime.ToString("g")),i=>AuditRemovalFile(files[i]));
  }catch(Exception e){ClearRemovalAudit();removalError=T("Dateiliste nicht lesbar.","Could not read save list.");Log.Warning("[MH Genetics] Save selection failed: "+e.Message);}
 }
 void AuditRemovalFile(FileInfo file,SaveStamp expected=null){
  ClearRemovalAudit();removalFile=file.Name;
  try{
   file.Refresh();var before=file.LastWriteTimeUtc;var length=file.Length;
   using(var stream=file.Open(FileMode.Open,FileAccess.Read,FileShare.Read)){
    if(expected!=null){
     if(!LiveClean||!UninstallSaveWatch.Flow.Matches(Current.Game,expected)||
       UninstallSaveWatch.Fingerprint(file,stream)!=expected)
      throw new IOException("Guided save no longer matches the tracked file");
    }
    removalReport=UninstallAudit.Scan(stream,OwnDefinitionCatalog.Current);
    if(expected!=null&&UninstallSaveWatch.Fingerprint(file,stream)!=expected)
     throw new IOException("Guided save changed during audit");
   }
   file.Refresh();
   if(file.LastWriteTimeUtc!=before||file.Length!=length)throw new IOException("Save changed during scan");
   removalTime=before.ToLocalTime();removalStamp=expected;
  }catch(Exception e){removalReport=null;removalStamp=null;removalError=T("Spielstandprüfung fehlgeschlagen oder Datei geändert. Erneut unter neuem Namen speichern. Details im Player.log.","Save check failed or file changed. Save again under a new name. See Player.log.");Log.Warning("[MH Genetics] Save removal audit failed: "+e.Message);}
 }
 void DrawGuidedSave(Listing_Standard l){
  if(!LiveClean)return;
  l.Gap();
  l.Label(T("3. Neuen Spielstand speichern und prüfen","3. Save and audit a new game file"));
  if(Find.GameInfo?.permadeathMode==true){
   l.Label(T("Im Commitment-Modus keinen einzigen Spielstand überschreiben. Der geführte Ablauf benötigt eine neue separate Datei. Nur die Dateidiagnose ist verfügbar.","In commitment mode, do not overwrite the only save. The guided workflow requires a separate new file. Only file diagnostics are available."));return;
  }
  if(!UninstallSaveWatch.Ready){
   l.Label(T("Speicherverfolgung nicht verfügbar. Nur die separate Dateidiagnose ist möglich.","Save tracking unavailable. Only the separate file diagnostic is available."));return;
  }
  if(!UninstallSaveWatch.Flow.ArmedFor(Current.Game)){
   if(l.ButtonText(T("Neuen Sicherungsstand vorbereiten","Prepare new save file"))){
    // Re-scan immediately before arming, not just when the preview was made.
    InvalidateRemovalEvidence();cleanupPreview=BuildCleanup();
    if(LiveClean)UninstallSaveWatch.Flow.Arm(Current.Game);
    else cleanupStatus=T("Spielzustand geändert. Erneut prüfen und bereinigen.","Game state changed. Recheck and clean up.");
   }
   return;
  }
  l.Label(T("Mod-Optionen schließen, Spiel unter einem neuen Namen speichern (keine vorhandene Datei überschreiben), anschließend hierher zurückkehren.","Close Mod options, save the game under a new name (do not overwrite an existing file), then return here."));
  var candidate=UninstallSaveWatch.Flow.Candidate;
  if(candidate==null){
   l.Label(T("Noch kein neuer Spielstand dieses Spiels erkannt. Autosaves werden nicht berücksichtigt.","No new save of this game detected yet. Autosaves are not accepted."));return;
  }
  l.Label(T("Erkannte neue Datei: ","Tracked new file: ")+Path.GetFileName(candidate.Path));
  if(l.ButtonText(T("Erkannten Spielstand prüfen","Audit tracked save file")))
   AuditRemovalFile(new FileInfo(candidate.Path),candidate);
  if(removalStamp!=null&&UninstallSaveWatch.Flow.Matches(Current.Game,removalStamp)&&removalReport?.Clean==true&&TrackedMetadataUnchanged(removalStamp)){
   l.Label(T("4. Dateiprüfung bestanden – Deinstallation separat testen","4. File audit passed – test uninstall separately"));
   l.Label(T("Behalte die ursprüngliche Sicherung. Starte RimWorld mit deaktiviertem MH Pawn Genetics neu und lade ausschließlich den geprüften neuen Spielstand. Player.log kontrollieren. Erst nach erfolgreichem Ladetest ist die Deinstallation bestätigt.","Keep the original backup. Restart RimWorld with MH Pawn Genetics disabled and load only the audited new save. Check Player.log. Removal is confirmed only after a successful load test."));
  }
 }
 // Invalidate the displayed result if the tracked file was removed or
 // modified. SHA-256 is additionally checked around the explicit audit.
 bool TrackedMetadataUnchanged(SaveStamp stamp){
  try{
   var file=new FileInfo(stamp.Path);
   if(file.Exists&&file.Length==stamp.Length&&file.LastWriteTimeUtc.Ticks==stamp.LastWriteUtcTicks)return true;
  }catch(Exception){}
  ClearRemovalAudit();removalError=T("Geprüfte Datei wurde verändert oder entfernt. Neu speichern und prüfen.","Audited file was changed or removed. Save and audit again.");
  return false;
 }
 void RemovalOptions(Listing_Standard l,GeneticHistory history){
  SyncRemovalSession();
  if(removalStamp!=null&&!UninstallSaveWatch.Flow.Matches(Current.Game,removalStamp))ClearRemovalAudit();
  l.Label(T("Deinstallation","Uninstall"));
  l.Label(cfg.uninstallPrepared?
   T("Vorbereitet: automatische und manuelle Verteilung gesperrt. Neue Speicherstände enthalten keine MH-Historie.","Prepared: automatic and manual distribution locked. New saves omit MH history."):
   T("Vorbereitung stoppt die Genverteilung und lässt die Historie beim Speichern weg. Bereits vorhandene Gene werden nicht verändert.","Preparation stops gene distribution and omits history on saving. Existing genes are not changed."));
  var registry=OwnDefinitionCatalog.Current;
  if(registry==null)l.Label(T("Definitionsregister nicht verfügbar. Dateiprüfung kann keine Entwarnung geben.","Definition registry unavailable. File check cannot establish a clean result."));
  else{
   l.Label(T("Eigene Definitionen: ","Own definitions: ")+registry.DiscoveredCount+T(" · ohne Bereinigungsplan: "," · without cleanup route: ")+registry.UnclassifiedCount+T(" · deklariert, nicht gefunden: "," · declared, not found: ")+registry.MissingCount);
   if(registry.Entries.Count>0)
    l.Label(T("Genbereinigung und unterstützte native Effektbereinigung verfügbar. Spezialeffekte und weitere Objekttypen benötigen eigene Bereinigungsmechanismen.","Gene cleanup and supported native effect cleanup available. Special effects and other object types need separate handlers."));
  }
  if(!HistoryStore.Ready)l.Label(T("Historien-Hook fehlt. Deinstallation erst nach erfolgreicher Dateiprüfung versuchen.","History hook unavailable. Attempt removal only after a successful file check."));
  if(cfg.uninstallPrepared){
   if(!cleanupFailed&&l.ButtonText(T("Vorbereitung aufheben","Cancel preparation")))
    AskRemoval(T("Vorbereitung aufheben? Die Automatik bleibt ausgeschaltet. Bereits ohne Historie gespeicherte Dateien werden nicht geändert.",
                 "Cancel preparation? Automatic distribution stays off. Saves already written without history are not changed."),()=>SetRemovalMode(false));
  }else if(l.ButtonText(T("Deinstallation vorbereiten","Prepare uninstall")))
   AskRemoval(T("Die Verteilung wird gesperrt. Alle ab jetzt gespeicherten Spielstände lassen die MH-Historie weg, solange dieser Modus aktiv ist. Gene, Pawns und bestehende Dateien bleiben unverändert. Fortfahren?",
                "Distribution will be locked. All saves written from now on omit MH history while this mode is active. Genes, pawns and existing files remain unchanged. Continue?"),()=>SetRemovalMode(true));
  if(!cfg.uninstallPrepared&&Current.ProgramState==ProgramState.Playing&&Current.Game!=null&&history!=null){
   l.Label(T("Historie im laufenden Spiel · verarbeitete Regeln: ","History in current game · processed rules: ")+history.done.Count+T(" · Einträge: "," · entries: ")+history.log.Count);
   if(l.ButtonText(T("Historie dieses Spiels zurücksetzen","Reset current game's history"))){
    Game game=Current.Game;
    AskRemoval(T("Nur die Historie dieses Spiels leeren? Gene bleiben erhalten. Die Automatik wird ausgeschaltet; später können Regeln erneut auf Pawns angewandt werden. Nach dem Speichern ist die alte Historie nur aus einer Sicherung wiederherstellbar.",
                 "Clear only this game's history? Genes stay intact. Automatic distribution is switched off; rules may be applied again later. After saving, old history can only be recovered from a backup."),()=>{
     if(Current.Game!=game)return;
     HistoryStore.Reset(game);cfg.enabled=false;
     InvalidateRemovalEvidence();WriteSettings();
    });
   }
  }
  if(cfg.uninstallPrepared){
   l.Gap();
   if(cleanupFailed){
    l.Label(T("Bereinigung abgebrochen. Nicht speichern; unveränderten Sicherungsstand erneut laden.","Cleanup aborted. Do not save; reload an unchanged backup."));
   }else if(!backupConfirmed){
    l.Label(T("1. Unveränderten Sicherungsstand behalten","1. Keep an unchanged backup"));
    if(Current.ProgramState!=ProgramState.Playing||Current.Game==null||CompatibilityMonitor.Loading)
     l.Label(T("Zuerst den Spielstand laden.","Load the game first."));
    else if(l.ButtonText(T("Sicherung vorhanden – bestätigen","Confirm backup exists"))){
     var game=Current.Game;int generation=CompatibilityMonitor.LoadGeneration;
     AskRemoval(T("Unveränderte separate Sicherung dieses Spiels vorhanden? Die Mod erstellt und überprüft keine Sicherung selbst.","An unchanged separate backup of this game exists? The mod does not create or verify the backup."),()=>{
      if(cfg.uninstallPrepared&&ReferenceEquals(game,Current.Game)&&generation==CompatibilityMonitor.LoadGeneration&&!CompatibilityMonitor.Loading)backupConfirmed=true;
     });
    }
   }else{
    DrawCleanupOptions(l);
    DrawGuidedSave(l);
   }
  }
  l.Gap();
  l.Label(T("Separate Dateidiagnose (nur lesend)","Separate file diagnostic (read-only)"));
  if(l.ButtonText(T("Beliebige Spielstanddatei prüfen","Audit any saved game file")))PickRemovalFile();
  if(removalError!=null)l.Label(removalError);
  if(removalReport is UninstallReport r){
   l.Label(removalFile+" · "+removalTime.ToString("g"));
   if(removalStamp==null)l.Label(T("Dateidiagnose – nicht Teil des geführten Ablaufs.","File diagnostic – not part of the guided workflow."));
   l.Label(T("MH-Klassenverweise: ","MH class references: ")+r.CustomClasses+T(" · Historienfelder: "," · history fields: ")+r.HistoryFields);
   l.Label(T("Bekannte eigene Definitionsverweise: ","Known own definition references: ")+r.DefinitionReferences);
   if(r.MatchedDefinitions.Count>0)l.Label(string.Join(", ",r.MatchedDefinitions.Take(8))+(r.MatchedDefinitions.Count>8?" …":""));
   DrawDependencies(l,r.Dependencies);
   if(!r.RegistryReady)l.Label(T("Prüfung unvollständig: Definitionsregister fehlt.","Check incomplete: definition registry unavailable."));
   else l.Label(r.Clean?
    T("In den geprüften Feldern keine MH-Klassen, Historie oder bekannten Definitions-/Objektverweise gefunden. Kein vollständiger Ladetest.","No MH classes, history or known definition/object references found in checked fields. Not a full load test."):
    T("Noch MH-Daten vorhanden. Nicht deinstallieren, solange Verweise bestehen.","MH data still present. Do not uninstall while references remain."));
   if(r.HeaderEntries>0)l.Label(T("MH steht noch in der Modliste des Saves. Eine Modlistenwarnung beim Laden kann normal sein.","MH is still in the save's mod list. A mod list warning on loading can be normal."));
   if(r.Legacy.HasLegacy||r.Legacy.FrameworkClassReferences>0)
    l.Label(T("Weitere alte Verteiler-/Framework-Referenzen: ","Other legacy distributor/framework references: ")+r.Legacy.LegacyDefReferences+" / "+r.Legacy.FrameworkClassReferences+T(". Separat prüfen.",". Check separately."));
  }
  l.Label(T("Die Prüfung ist nur lesend und gilt für die gewählte Dateiversion. Nach erneutem Speichern erneut prüfen. Andere Mods, die die verteilten Gene definieren, installiert lassen. Sicherungsstand behalten.",
            "The check is read-only and applies to the selected file version. Recheck after saving again. Keep other mods that define distributed genes installed. Keep a backup."));
 }
}
