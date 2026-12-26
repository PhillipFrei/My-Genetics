using System;
using System.Linq;
using Verse;
using UnityEngine;
namespace MHGenetics;
public partial class Entry {
 Vector2 compatibilityScroll;
 float generalContentHeight=1550;
 GeneticHistory reportHistory;
 CompatibilityMonitor.LiveReport liveReport;
 bool scanFailed;
 void General(float w,float h){
  var history=HistoryStore.For(Current.Game);
  if(!ReferenceEquals(history,reportHistory)){
   reportHistory=history;liveReport=null;scanFailed=false;
  }
  float height=Math.Max(30,h-46);
  float contentHeight=Math.Max(height,generalContentHeight);
  Widgets.BeginScrollView(new Rect(0,46,w,height),ref compatibilityScroll,new Rect(0,0,w-22,contentHeight));
  try{
   var l=new Listing_Standard();l.Begin(new Rect(0,0,w-22,contentHeight));
   l.Label("MH Pawn Genetics 0.10.0 · "+allowed.Count+T(" verteilbare Gene"," distributable genes"));
   l.CheckboxLabeled(T("Verteilung protokollieren","Log distribution"),ref cfg.debug);
   l.Label(!HistoryStore.Ready||history?.LoadFailed==true?
     T("Historienfehler: Genverteilung pausiert.","History error: gene distribution paused."):
     T("Historie: einfache Spielstanddaten ohne eigene Spielkomponente.","History: plain save data without a custom game component."));
   l.Gap();
   l.Label(T("MH Genetics Expansion – eigener Genkatalog","MH Genetics Expansion – own gene catalog"));
   l.CheckboxLabeled(T("Eigenen Genkatalog aktivieren (nach Neustart)","Enable own gene catalog (after restart)"),ref cfg.catalogEnabled);
   var activation=GeneEligibility.Activation;
   l.Label(T("Aktuelle Sitzung: ","Current session: ")+(activation.Active?T("aktiv","active"):T("inaktiv","inactive")));
   if(activation.RestartRequired(cfg.catalogEnabled))l.Label(T("Änderung wird nach einem vollständigen RimWorld-Neustart wirksam.","Change takes effect after a full RimWorld restart."));
   l.Label(T("Beim Abschalten bleiben vorhandene Gene und ihre Wirkung erhalten. Neue MH-Verteilung eigener Gene wird gesperrt.","Turning off retains existing genes and their effects. New MH distribution of own genes is blocked."));
   if(OwnDefinitionCatalog.Current==null)l.Label(T("Genregistrierung nicht verfügbar: eigene Gene gesperrt.","Gene registry unavailable: own genes blocked."));
   else {
    var count=CombatCatalog.GeneIds.Count(id=>allowed.Contains(id));
    l.Label(T("Kampfgene zur MH-Verteilung verfügbar: ","Combat genes available for MH distribution: ")+count+" / "+CombatCatalog.GeneIds.Count);
    var bodyCount=BodyCatalog.GeneIds.Count(id=>allowed.Contains(id));
    l.Label(T("Körpergene zur MH-Verteilung verfügbar: ","Body genes available for MH distribution: ")+bodyCount+" / "+BodyCatalog.GeneIds.Count);
    l.Label(T("Körpereffekte: ","Body effects: ")+(BodyEffects.Ready?BodyEffects.Mode:T("nicht verfügbar (Player.log prüfen)","unavailable (check Player.log)")));
    var carryCount=CarryCatalog.GeneIds.Count(id=>allowed.Contains(id));
    l.Label(T("Tragkraftgene zur MH-Verteilung verfügbar: ","Carry genes available for MH distribution: ")+carryCount+" / "+CarryCatalog.GeneIds.Count);
    l.Label(T("Karawanentragkraft: ","Caravan capacity: ")+(CaravanEffects.Ready?CaravanEffects.Mode:T("nicht verfügbar (Player.log prüfen)","unavailable (check Player.log)")));
    if(OwnDefinitionCatalog.Current.MissingCount>0)l.Label(T("Warnung: eigene Definitionen fehlen. Player.log prüfen.","Warning: missing own definitions. Check Player.log."));
   }
   l.Gap();
   RemovalOptions(l,history);
   l.Gap();
   l.Label(T("Kompatibilität und Mod-Wechsel","Compatibility and switching mods"));
   l.Label("MH Random Pawn Genetics · "+(legacy?T("aktiv","active"):T("inaktiv","inactive")));
   l.Label("Random Genetics Framework · "+(framework?T("aktiv","active"):T("inaktiv","inactive")));
   if(legacy)
    l.Label(T("Automatik pausiert, solange der alte MH-Mod aktiv ist. Nach dem Wechsel gelten deine bisherigen Regeln.",
              "Automatic distribution is paused while the old MH mod is active. Your existing rules apply after switching."));
   else if(!CompatibilityMonitor.Ready)
    l.Label(T("Automatik pausiert: Ladeschutz fehlt.","Automatic distribution paused: load guard unavailable."));
   else
    l.Label(T("Automatische Verteilung nur an neu erzeugte Pawns. Vorhandene Pawns werden beim Laden nicht verändert.",
              "Automatic distribution only applies to newly generated pawns. Existing pawns are not changed upon loading."));
   if(!legacy&&framework)
    l.Label(T("Das Framework darf für andere Mods aktiv bleiben.","The framework may stay active for other mods."));
   var saved=CompatibilityMonitor.SavedResult(Current.Game);
   if(CompatibilityMonitor.SavedScanFailed(Current.Game))
    l.Label(T("Prüfung beim Laden fehlgeschlagen. Spielstand sichern und Log prüfen.","Save compatibility scan failed. Back up the save and check the log."));
   else if(saved!=null){
    l.Label(T("Geladene Spielstanddatei · alte Gen-Referenzen: ","Loaded save file · legacy gene references: ")+saved.LegacyDefReferences+
      T(" · Framework-Klassen: "," · framework classes: ")+saved.FrameworkClassReferences);
    if(saved.HasLegacy)
     l.Label(T("Warnung: alte Gen-Referenzen gefunden. Vor dem Entfernen des alten Mods einen Sicherungsstand behalten. Es wurde nichts bereinigt.",
               "Warning: legacy gene references found. Keep a backup before removing the old mod. No cleanup was attempted."));
    if(saved.FrameworkClassReferences>0&&!framework)
     l.Label(T("Warnung: Framework-Klassen im Save, Framework ist inaktiv.","Warning: framework classes in save while framework is inactive."));
   }
   if(Current.ProgramState==ProgramState.Playing&&Current.Game!=null){
    if(l.ButtonText(T("Vorhandene Pawns auf Platzhalter prüfen","Scan existing pawns for placeholders"))){
     try{liveReport=CompatibilityMonitor.ScanLive();scanFailed=false;}
     catch(Exception e){liveReport=null;scanFailed=true;Log.Warning("[MH Genetics] Live compatibility scan failed: "+e.Message);}
    }
    if(scanFailed)l.Label(T("Prüfung fehlgeschlagen. Details im Player.log.","Scan failed. See Player.log."));
    if(liveReport!=null){
     l.Label(T("Geprüfte Pawns: ","Pawns inspected: ")+liveReport.Inspected+
      T(" · alte MH-Platzhalter: "," · legacy MH placeholders: ")+liveReport.LegacyPawns+
      T(" · weitere Platzhalter: "," · other placeholders: ")+liveReport.FrameworkPawns);
     if(liveReport.LegacyPawns+liveReport.FrameworkPawns>0){
      l.Label(T("Betroffene Pawns werden bei jeder Verteilung übersprungen (auch manuell).","Affected pawns are skipped by all distribution, including manual edits."));
      foreach(string name in liveReport.Examples)l.Label(name);
     }
    }
   }else l.Label(T("Für die Pawn-Prüfung einen Spielstand laden.","Load a save to scan existing pawns."));
   generalContentHeight=Math.Max(height,l.CurHeight+20);
   l.End();
  }finally{Widgets.EndScrollView();}
 }
}
