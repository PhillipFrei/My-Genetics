using System;
using System.Linq;
using System.Collections.Generic;
using Verse;
using UnityEngine;
namespace MHGenetics;
public partial class Entry {
 readonly HashSet<Pawn> selected=new();
 List<Plan> preview;
 Rule specific;
 GeneDef directGene;
 bool again,world,showLog;
 string filter="",result="",geneQuery="";
 Vector2 pos;
 GeneticHistory session;
 List<Pawn> roster;
 void ResetManual(){
  selected.Clear();preview=null;roster=null;session=null;specific=null;directGene=null;
  again=world=showLog=false;filter=result=geneQuery="";pos=Vector2.zero;
 }
 static IEnumerable<Pawn> Candidates(bool includeWorld){
  IEnumerable<Pawn> all=Find.Maps.SelectMany(m=>m.mapPawns.AllPawns);
  if(includeWorld)all=all.Concat(Find.WorldPawns.AllPawnsAlive);
  return all.Where(p=>p!=null&&!p.Destroyed&&!p.Dead&&p.genes!=null&&p.RaceProps.Humanlike).Distinct();
 }
 static string Title(Pawn p)=>p.LabelShortCap+" · "+p.genes.XenotypeLabel+" · "+(p.Faction?.Name??"—")+" · "+p.kindDef.defName;
 void Lines(float w,float y,float h,int n,Action<int,Rect> draw){
  float height=Math.Max(30,h-y-4);
  Widgets.BeginScrollView(new Rect(0,y,w,height),ref pos,new Rect(0,0,w-22,n*36));
  try{
   for(int i=Math.Max(0,(int)(pos.y/36));i<Math.Min(n,(int)((pos.y+height)/36)+2);i++){
    var r=new Rect(0,i*36,w-24,34);
    if(i%2==0)Widgets.DrawLightHighlight(r);
    draw(i,r);
   }
  }finally{Widgets.EndScrollView();}
 }
 void Manual(float w,float h){
  if(cfg.uninstallPrepared){
   Widgets.Label(new Rect(0,50,w,90),T("Deinstallation vorbereitet. Manuelle Verteilung pausiert. Unter Allgemein aufheben.","Uninstall prepared. Manual distribution paused. Cancel under General."));return;
  }
  if(Current.ProgramState!=ProgramState.Playing||HistoryStore.For(Current.Game) is not GeneticHistory history){
   Widgets.Label(new Rect(0,50,w,60),T("Bitte einen Spielstand laden.","Load a game first."));return;
  }
  if(!HistoryStore.Ready||history.LoadFailed){
   Widgets.Label(new Rect(0,50,w,90),T("Verteilung pausiert: Historie konnte nicht sicher geladen werden.","Distribution paused: history could not be loaded safely."));return;
  }
  if(session!=history){ResetManual();session=history;}
  float q=w/4;
  if(showLog){
   if(Button(0,42,q,T("Zurück","Back"))){showLog=false;pos=Vector2.zero;return;}
   Widgets.Label(new Rect(q+10,45,w-q-10,32),T("Verlauf · A automatisch / M manuell · letzte 1000","History · A automatic / M manual · last 1000"));
   Lines(w,84,h,history.log.Count,(i,r)=>{
    var line=history.log[history.log.Count-i-1];
    Widgets.Label(r,line.Truncate(r.width));TooltipHandler.TipRegion(r,line);
   });return;
  }
  if(preview!=null){
   if(Button(0,42,q,T("Zurück","Back"))){preview=null;pos=Vector2.zero;return;}
   int count=preview.SelectMany(p=>p.Steps).Sum(s=>s.Changes.Count);
   Widgets.Label(new Rect(q+6,44,2*q-12,32),T("Vorschau · ","Preview · ")+count+T(" Endogene"," endogenes"));
   if(preview.Any(p=>p.Steps.Count>0)&&Button(3*q,42,q,count>0?T("Anwenden","Apply"):T("Verbuchen","Record"))){
    int done=0,skip=0;
    var eligible=Candidates(world).ToHashSet();
    foreach(var plan in preview){
     try{
      int applied=eligible.Contains(plan.Pawn)?Commit(plan,history,true):-1;
      if(applied<0)skip++;else done+=applied;
     }catch(Exception e){skip++;Log.Error("[MH Genetics] "+e);}
    }
    result=T("Hinzugefügt ","Added ")+done+"/"+count+T(" · Übersprungen/Fehler "," · Skipped/errors ")+skip;
    preview=null;again=false;selected.Clear();roster=null;pos=Vector2.zero;return;
   }
   var details=preview.SelectMany(p=>p.Steps.SelectMany(s=>s.Changes.Select(c=>p.Pawn.LabelShortCap+" · "+s.Name+" · "+
    string.Join(" ",c.Remove.Select(a=>"−"+a.def.label))+" +"+c.Add.label)).DefaultIfEmpty(p.Pawn.LabelShortCap+" · "+(p.Pending?T("Platzhaltergen vorhanden – übersprungen","Pending distributor gene – skipped"):p.Steps.Count==0?T("Keine passende neue Regel","No new matching rule"):T("Keine Änderung · Versuch wird verbucht","No change · attempt will be recorded")))).ToList();
   Lines(w,84,h,details.Count,(i,r)=>{Widgets.Label(r,details[i].Truncate(r.width));TooltipHandler.TipRegion(r,details[i]);});
   return;
  }
  if(Button(0,42,2*q-4,directGene!=null?" + "+directGene.label:specific?.name??T("Alle aktiven Regeln","All enabled rules"))){
   var active=cfg.rules.Where(r=>r.on).ToList();
   Menu(active.Select(a=>a.name).Prepend(T("Alle aktiven Regeln","All enabled rules")),i=>{specific=i==0?null:active[i-1];directGene=null;});
  }
  if(Button(2*q,42,q-4,T("Einzelgen","Single gene"))){
   var genes=catalog.Values.Where(g=>IsAllowed(g)&&((g.label??"").Contains(geneQuery,StringComparison.OrdinalIgnoreCase)||g.defName.Contains(geneQuery,StringComparison.OrdinalIgnoreCase))).OrderBy(g=>g.label).ToList();
   if(genes.Count==0)result=T("Kein Treffer","No match");
   else Menu(genes.Select(g=>g.label+" · "+g.defName),i=>{directGene=genes[i];specific=null;});
  }
  if(Button(3*q,42,q,T("Verlauf","History"))){showLog=true;pos=Vector2.zero;return;}
  Widgets.Label(new Rect(0,82,q,30),T("Gensuche","Gene search"));
  geneQuery=Widgets.TextField(new Rect(q,80,w-q,30),geneQuery);
  Widgets.Label(new Rect(0,119,q,30),T("Pawn-Filter","Pawn filter"));
  var f=Widgets.TextField(new Rect(q,117,w-q,30),filter);
  if(f!=filter){filter=f;pos=Vector2.zero;selected.Clear();}
  bool lastWorld=world;
  Widgets.CheckboxLabeled(new Rect(0,153,2*q-6,32),T("Welt-Pawns einbeziehen","Include world pawns"),ref world);
  Widgets.CheckboxLabeled(new Rect(2*q,153,2*q,32),T("Erneut anwenden","Allow repeat"),ref again);
  if(lastWorld!=world){selected.Clear();roster=null;pos=Vector2.zero;}
  roster??=Candidates(world).OrderByDescending(p=>p.IsColonist).ThenBy(p=>p.LabelShort).ToList();
  var visible=roster.Where(p=>string.IsNullOrEmpty(filter)||Title(p).Contains(filter,StringComparison.OrdinalIgnoreCase)).ToList();
  if(Button(0,192,q-3,T("Alle","All")+" ("+visible.Count+")"))selected.UnionWith(visible);
  if(Button(q,192,q-3,T("Keine","None")))selected.Clear();
  if(Button(2*q,192,2*q,T("Vorschau","Preview")+" ("+selected.Count+")")&&selected.Count>0){
   var rng=new System.Random();
   var rules=directGene!=null?new[]{new Rule{uid="gene-"+directGene.defName,name=directGene.label}}:specific!=null?new[]{specific}:cfg.rules.ToArray();
   preview=visible.Where(selected.Contains).Select(p=>Prepare(p,history,rules,again,directGene,rng.Next)).ToList();
   pos=Vector2.zero;return;
  }
  Widgets.Label(new Rect(0,227,w,31),result==""?T("Filter nach Name, Xenotyp, Fraktion oder PawnKind","Filter by name, xenotype, faction or PawnKind"):result);
  Lines(w,260,h,visible.Count,(i,r)=>{
   var p=visible[i];bool check=selected.Contains(p);var title=Title(p);
   Widgets.CheckboxLabeled(r,title.Truncate(r.width-38),ref check);TooltipHandler.TipRegion(r,title+" · "+p.GetUniqueLoadID());
   if(check)selected.Add(p);else selected.Remove(p);
  });
 }
}
