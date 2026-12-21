using System;
using System.IO;
using System.Linq;
using Verse;
namespace MHGenetics;
public partial class Entry {
 UninstallReport removalReport;
 string removalFile,removalError;
 DateTime removalTime;
 void SetRemovalMode(bool prepared){
  cfg.uninstallPrepared=prepared;
  cfg.enabled=false;
  HistoryStore.OmitOnSave=prepared;
  removalReport=null;removalFile=null;removalError=null;
  ClearCleanupPreview();
  WriteSettings();
 }
 void AskRemoval(string message,Action confirm){
  Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(message,confirm,true));
 }
 void PickRemovalFile(){
  try{
   var files=GenFilePaths.AllSavedGameFiles.OrderByDescending(f=>f.LastWriteTimeUtc).ToArray();
   if(files.Length==0){removalReport=null;removalError=T("Keine Spielstände gefunden.","No saved games found.");return;}
   Menu(files.Select(f=>f.Name+" · "+f.LastWriteTime.ToString("g")),i=>AuditRemovalFile(files[i]));
  }catch(Exception e){removalReport=null;removalError=T("Dateiliste nicht lesbar.","Could not read save list.");Log.Warning("[MH Genetics] Save selection failed: "+e.Message);}
 }
 void AuditRemovalFile(FileInfo file){
  removalReport=null;removalError=null;removalFile=file.Name;
  try{
   file.Refresh();var before=file.LastWriteTimeUtc;var length=file.Length;
   using(var stream=file.Open(FileMode.Open,FileAccess.Read,FileShare.Read))
    removalReport=UninstallAudit.Scan(stream,OwnDefinitionCatalog.Current);
   file.Refresh();
   if(file.LastWriteTimeUtc!=before||file.Length!=length)throw new IOException("Save changed during scan");
   removalTime=before.ToLocalTime();
  }catch(Exception e){removalReport=null;removalError=T("Spielstandprüfung fehlgeschlagen. Details im Player.log.","Save check failed. See Player.log.");Log.Warning("[MH Genetics] Save removal audit failed: "+e.Message);}
 }
 void RemovalOptions(Listing_Standard l,GeneticHistory history){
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
   if(l.ButtonText(T("Vorbereitung aufheben","Cancel preparation")))
    AskRemoval(T("Vorbereitung aufheben? Die Automatik bleibt ausgeschaltet. Bereits ohne Historie gespeicherte Dateien werden nicht geändert.",
                 "Cancel preparation? Automatic distribution stays off. Saves already written without history are not changed."),()=>SetRemovalMode(false));
  }else if(l.ButtonText(T("Deinstallation vorbereiten","Prepare uninstall")))
   AskRemoval(T("Die Verteilung wird gesperrt. Alle ab jetzt gespeicherten Spielstände lassen die MH-Historie weg, solange dieser Modus aktiv ist. Gene, Pawns und bestehende Dateien bleiben unverändert. Fortfahren?",
                "Distribution will be locked. All saves written from now on omit MH history while this mode is active. Genes, pawns and existing files remain unchanged. Continue?"),()=>SetRemovalMode(true));
  if(Current.ProgramState==ProgramState.Playing&&Current.Game!=null&&history!=null){
   l.Label(T("Historie im laufenden Spiel · verarbeitete Regeln: ","History in current game · processed rules: ")+history.done.Count+T(" · Einträge: "," · entries: ")+history.log.Count);
   if(l.ButtonText(T("Historie dieses Spiels zurücksetzen","Reset current game's history"))){
    Game game=Current.Game;
    AskRemoval(T("Nur die Historie dieses Spiels leeren? Gene bleiben erhalten. Die Automatik wird ausgeschaltet; später können Regeln erneut auf Pawns angewandt werden. Nach dem Speichern ist die alte Historie nur aus einer Sicherung wiederherstellbar.",
                 "Clear only this game's history? Genes stay intact. Automatic distribution is switched off; rules may be applied again later. After saving, old history can only be recovered from a backup."),()=>{
     if(Current.Game!=game)return;
     HistoryStore.Reset(game);cfg.enabled=false;
     removalReport=null;removalError=null;removalFile=null;WriteSettings();
    });
   }
  }
  DrawCleanupOptions(l);
  l.Label(T("1. Sicherung behalten und vorbereiten. 2. Eigene Inhalte und Effekte analysieren und Bereinigung bestätigen. 3. Unter neuem Namen speichern und Datei prüfen. 4. Erst ohne verbleibende Referenzen Deinstallation testen.",
            "1. Keep a backup and prepare. 2. Analyze own contents and effects and confirm cleanup if needed. 3. Save under a new name and audit the file. 4. Test removal only when no references remain."));
  if(l.ButtonText(T("Gespeicherte Spielstanddatei prüfen","Check saved game file")))PickRemovalFile();
  if(removalError!=null)l.Label(removalError);
  if(removalReport is UninstallReport r){
   l.Label(removalFile+" · "+removalTime.ToString("g"));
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
