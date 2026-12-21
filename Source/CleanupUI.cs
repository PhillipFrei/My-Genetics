using System;
using System.Linq;
using Verse;
using UnityEngine;
namespace MHGenetics;
public partial class Entry {
 CleanupPlan cleanupPreview;
 Game cleanupGame;
 string cleanupStatus;
 bool cleanupFailed;
 int cleanupLoadGeneration=-1;
 bool CleanupReady=>backupConfirmed&&!cleanupFailed&&cleanupLoadGeneration==CompatibilityMonitor.LoadGeneration&&ReferenceEquals(cleanupGame,Current.Game)&&cfg.uninstallPrepared&&HistoryStore.Ready&&CompatibilityMonitor.Ready&&!CompatibilityMonitor.Loading&&Current.ProgramState==ProgramState.Playing&&Current.Game!=null;
 CleanupPlan BuildCleanup()=>NativeCleanup.Build(Current.Game,OwnDefinitionCatalog.CurrentPack,OwnDefinitionCatalog.Current);
 void ClearCleanupPreview(){cleanupPreview=null;if(!cleanupFailed)cleanupStatus=null;}
 void DrawCleanupOptions(Listing_Standard l){
  l.Gap();
  l.Label(T("2. Eigene Inhalte analysieren und bereinigen","2. Analyze and clean up own content"));
  l.Label(T("Beendet unterstützte eigene Fähigkeiten und temporäre Effekte vor der Genbereinigung. Original- und Fremdinhalte sowie unbekannte Spezialeffekte werden nicht gezielt entfernt.",
            "Stops supported own abilities and temporary effects before gene cleanup. Vanilla, external and unknown special effects are not targeted."));
  if(cleanupStatus!=null)l.Label(cleanupStatus);
  if(cleanupFailed){
   l.Label(T("Bereinigung abgebrochen. Nicht speichern; unveränderten Sicherungsstand erneut laden.","Cleanup aborted. Do not save; reload an unchanged backup."));
   return;
  }
  if(!CleanupReady){
   l.Label(T("Spielstand laden, Sicherung erstellen und Deinstallation vorbereiten.","Load a save, make a backup and prepare uninstall."));return;
  }
  if(l.ButtonText(T("Bereinigung analysieren (nur Vorschau)","Analyze cleanup (preview only)"))){
   InvalidateRemovalEvidence();cleanupPreview=BuildCleanup();cleanupStatus=null;
  }
  var preview=cleanupPreview;
  if(preview==null)return;
  l.Label(T("Bereinigbare Einträge: ","Eligible entries: ")+preview.Count+
   T(" · Gruppen: "," · groups: ")+preview.Operations.Count+T(" · Blockaden: "," · blockers: ")+preview.Blockers.Count);
  if(preview.Operations.Count>0||preview.Blockers.Count>0){
   if(l.ButtonText(T("Vorschau und Blockaden ansehen","View preview and blockers")))
    Find.WindowStack.Add(new CleanupDetails(preview));
  }
  if(preview.Blockers.Count>0){
   l.Label(T("Keine Änderungen möglich, solange blockierte Inhalte vorhanden sind.","No changes permitted while blockers remain."));return;
  }
  if(!preview.CanApply){l.Label(T("Keine bereinigbaren eigenen Einträge gefunden. Dateiprüfung bleibt erforderlich.","No eligible own entries found. File audit is still required."));return;}
  if(l.ButtonText(T("Eigene Gene und Effekte bereinigen …","Clean up own genes and effects …"))){
   Game game=Current.Game;int generation=CompatibilityMonitor.LoadGeneration;
   AskRemoval(T("Unveränderte Sicherung vorhanden? "+preview.Count+" eigene Aufträge, Fähigkeiten, Effekte oder Gene werden beendet/entfernt. Native Folgewirkungen sind möglich. Fremdinhalte werden nicht gezielt entfernt. Keine automatische Speicherung oder Rückgängig-Funktion. Fortfahren?",
                "Unchanged backup available? "+preview.Count+" own jobs, abilities, effects or genes will be stopped/removed. Native side effects are possible. External content is not targeted. No automatic save or undo. Continue?"),()=>{
    if(!CleanupReady||!ReferenceEquals(Current.Game,game)||generation!=CompatibilityMonitor.LoadGeneration){
     ClearCleanupPreview();cleanupStatus=T("Spielzustand geändert. Neue Vorschau erforderlich.","Game state changed. New preview required.");return;
    }
    InvalidateRemovalEvidence();
    var fresh=BuildCleanup();
    if(!preview.Matches(fresh)){
     cleanupPreview=fresh;cleanupStatus=T("Vorschau inzwischen geändert. Bitte erneut prüfen.","Preview has changed. Review it again.");return;
    }
    try{
     int removed=preview.Apply(fresh);
     cleanupPreview=BuildCleanup();
     cleanupStatus=T("Entfernte Einträge: ","Removed entries: ")+removed+
      T(". Neue Datei manuell speichern und prüfen; keine Deinstallationsfreigabe durch diesen Schritt.",". Save a new file manually and audit it; this step does not certify removal.");
    }catch(Exception e){
     InvalidateRemovalEvidence();cleanupFailed=true;cleanupPreview=null;
     cleanupStatus=T("Fehler bei der Bereinigung. Möglicherweise teilweise ausgeführt. Details im Player.log.","Cleanup failed and may be partial. See Player.log.");
     Log.Error("[MH Genetics] Cleanup stopped; reload backup without saving. "+e);
    }
   });
  }
 }
 sealed class CleanupDetails:Window {
  readonly string[] all;
  string[] visible;
  Vector2 scroll;string query="";
  public override Vector2 InitialSize=>new Vector2(940,690);
  public CleanupDetails(CleanupPlan plan){
   all=plan.Blockers.Select(b=>T("BLOCKIERT: ","BLOCKED: ")+b).Concat(plan.Operations.Select(o=>o.Label+" × "+o.Count+"\n"+o.RemovedNames)).ToArray();
   visible=all;doCloseX=true;doCloseButton=true;absorbInputAroundWindow=true;
  }
  public override void DoWindowContents(Rect rect){
   Widgets.Label(new Rect(0,0,rect.width,30),T("Bereinigungsvorschau · keine Änderung","Cleanup preview · no changes"));
   Widgets.Label(new Rect(0,38,86,30),T("Suche","Search"));
   var q=Widgets.TextField(new Rect(90,35,rect.width-90,32),query);
   if(q!=query){query=q;scroll=Vector2.zero;visible=all.Where(x=>x.Contains(query,StringComparison.OrdinalIgnoreCase)).ToArray();}
   Widgets.Label(new Rect(0,72,rect.width,28),visible.Length+T(" Gruppen / Blockaden"," groups / blockers"));
   float w=rect.width-20,h=Math.Max(30,rect.height-158),row=57;
   Widgets.BeginScrollView(new Rect(0,105,rect.width,h),ref scroll,new Rect(0,0,w,visible.Length*row));
   try{
    for(int i=Math.Max(0,(int)(scroll.y/row));i<Math.Min(visible.Length,(int)((scroll.y+h)/row)+2);i++){
     float y=i*row;var r=new Rect(0,y,w,row-2);if(i%2==0)Widgets.DrawLightHighlight(r);
     var parts=visible[i].Split('\n',2);
     Widgets.Label(new Rect(4,y,w-8,26),parts[0].Truncate(w-10));
     if(parts.Length>1)Widgets.Label(new Rect(4,y+27,w-8,26),parts[1].Truncate(w-10));
     TooltipHandler.TipRegion(r,visible[i]);
    }
   }finally{Widgets.EndScrollView();}
  }
 }
}
