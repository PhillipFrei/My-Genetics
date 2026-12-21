using System;
using System.Linq;
using Verse;
using UnityEngine;
namespace MHGenetics;
public partial class Entry {
 static string ContextText(DependencyContext c)=>c switch{
  DependencyContext.Endogene=>T("Endogene","Endogenes"),
  DependencyContext.Xenogene=>T("Xenogene","Xenogenes"),
  DependencyContext.GeneSet=>T("Andere Gensets","Other gene sets"),
  DependencyContext.Genepack=>T("Genpakete","Genepacks"),
  DependencyContext.Xenogerm=>T("Xenokeime","Xenogerms"),
  DependencyContext.EmbryoOrPregnancy=>T("Embryonen / Schwangerschaften","Embryos / pregnancies"),
  DependencyContext.CustomXenogerm=>T("Xenokeim-Vorlagen","Custom xenogerm templates"),
  DependencyContext.CustomXenotype=>T("Eigene Xenotypvorlagen","Custom xenotype templates"),
  DependencyContext.Xenotype=>T("Xenotyp-Referenzen","Xenotype references"),
  DependencyContext.Ability=>T("Fähigkeiten","Abilities"),
  DependencyContext.HealthEffect=>T("Gesundheitseffekte","Health effects"),
  DependencyContext.Thing=>T("Dinge / Einheiten","Things / entities"),
  DependencyContext.PawnKind=>"PawnKind",
  DependencyContext.Job=>T("Aufträge / Aktivitäten","Jobs / activities"),
  DependencyContext.WorldObject=>T("Weltobjekte","World objects"),
  DependencyContext.ThingFilter=>T("Gegenstandsfilter","Thing filters"),
  DependencyContext.HistoryComponent=>T("Alte Historienkomponente","Old history component"),
  _=>T("Unklare Referenzen","Unclassified references")
 };
 static string AreaText(DependencyArea a)=>a switch{
  DependencyArea.Map=>T("Karten","Maps"),
  DependencyArea.WorldPawnAlive=>T("Lebende Welt-Pawns","Living world pawns"),
  DependencyArea.WorldPawnMothballed=>T("Zwischengespeicherte Welt-Pawns","Mothballed world pawns"),
  DependencyArea.WorldPawnDead=>T("Tote Welt-Pawns","Dead world pawns"),
  DependencyArea.Corpse=>T("Leichen / enthaltene Pawns","Corpses / contained pawns"),
  DependencyArea.WorldObject=>T("Weltobjekte","World objects"),
  DependencyArea.Quest=>T("Quests","Quests"),
  _=>T("Andere Spielstanddaten","Other save data")
 };
 static string SourceText(DependencySource source)=>source switch{
  DependencySource.Definition=>T("Definition","Definition"),
  DependencySource.CustomClass=>T("Klasse","Class"),
  _=>T("Objekt-ID-Verweis","Object ID reference")
 };
 void DrawDependencies(Listing_Standard l,DependencyInventory inventory){
  l.Label(T("Objekt-ID-Verweise: ","Object ID references: ")+inventory.Count(DependencySource.ObjectReference)+
   T(" · Unklar: "," · Unclassified: ")+inventory.Unclassified);
  if(inventory.Total==0)return;
  foreach(var group in inventory.Findings.GroupBy(f=>f.Context).OrderBy(g=>g.Key))
   l.Label(ContextText(group.Key)+": "+group.Sum(f=>f.Count));
  l.Label(T("Speicherorte: ","Locations: ")+string.Join(" · ",inventory.Findings.GroupBy(f=>f.Area).OrderBy(g=>g.Key).Select(g=>AreaText(g.Key)+": "+g.Sum(f=>f.Count))));
  if(inventory.Unclassified>0)l.Label(T("Unklare Treffer müssen vor einer Bereinigung separat geprüft werden.","Unclassified matches must be reviewed separately before cleanup."));
  if(l.ButtonText(T("Alle erkannten Abhängigkeiten ansehen","View all detected dependencies")))
   Find.WindowStack.Add(new DependencyDetails(inventory));
 }
 sealed class DependencyDetails:Window {
  readonly DependencyFinding[] all;
  DependencyFinding[] visible;
  string search="";
  Vector2 scroll;
  public override Vector2 InitialSize=>new Vector2(940,690);
  public DependencyDetails(DependencyInventory inventory){
   all=inventory.Findings.ToArray();visible=all;
   doCloseX=true;doCloseButton=true;absorbInputAroundWindow=true;
  }
  static string Description(DependencyFinding f)=>SourceText(f.Source)+" · "+ContextText(f.Context)+" · "+AreaText(f.Area);
  public override void DoWindowContents(Rect rect){
   Widgets.Label(new Rect(0,0,rect.width,30),T("Abhängigkeiten der ausgewählten Spielstanddatei","Dependencies in selected save file"));
   Widgets.Label(new Rect(0,38,86,30),T("Suche","Search"));
   var q=Widgets.TextField(new Rect(90,35,rect.width-90,32),search);
   if(q!=search){
    search=q;scroll=Vector2.zero;
    visible=all.Where(f=>(f.Identifier+" "+Description(f)+" "+f.ExamplePath).Contains(q,StringComparison.OrdinalIgnoreCase)).ToArray();
   }
   Widgets.Label(new Rect(0,72,rect.width,28),visible.Length+T(" Gruppen · "," groups · ")+visible.Sum(f=>f.Count)+T(" Treffer (Prüfung, keine Bereinigung)"," matches (analysis, not cleanup)"));
   float w=rect.width-20,h=Math.Max(30,rect.height-158),row=70;
   Widgets.BeginScrollView(new Rect(0,105,rect.width,h),ref scroll,new Rect(0,0,w,visible.Length*row));
   try{
    for(int i=Math.Max(0,(int)(scroll.y/row));i<Math.Min(visible.Length,(int)((scroll.y+h)/row)+2);i++){
     var f=visible[i];float y=i*row;var r=new Rect(0,y,w,row-2);
     if(i%2==0)Widgets.DrawLightHighlight(r);
     Widgets.Label(new Rect(4,y,w-8,25),(f.Identifier+" × "+f.Count).Truncate(w-10));
     Widgets.Label(new Rect(4,y+24,w-8,23),Description(f).Truncate(w-10));
     Widgets.Label(new Rect(4,y+46,w-8,23),f.ExamplePath.Truncate(w-10));
     TooltipHandler.TipRegion(r,f.Identifier+" × "+f.Count+"\n"+Description(f)+"\n"+f.ExamplePath);
    }
   }finally{Widgets.EndScrollView();}
  }
 }
}
