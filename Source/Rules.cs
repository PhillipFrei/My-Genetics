using System;
using System.Linq;
using Verse;
using RimWorld;
using UnityEngine;
namespace MHGenetics;
public class Rule:IExposable {
 public string uid=Guid.NewGuid().ToString("N");
 public string name="Standard",xeno="",kind="",faction="";
 public int pool,min=3,max=5,chance=100,mode;
 public bool on=true,limit,replace;
 public void ExposeData(){
  Scribe_Values.Look(ref uid,"uid","");
  Scribe_Values.Look(ref name,"name","Standard");Scribe_Values.Look(ref on,"on",true);
  Scribe_Values.Look(ref pool,"pool");Scribe_Values.Look(ref min,"min",3);Scribe_Values.Look(ref max,"max",5);
  Scribe_Values.Look(ref chance,"chance",100);Scribe_Values.Look(ref mode,"mode");
  Scribe_Values.Look(ref limit,"limit");Scribe_Values.Look(ref replace,"replace");
  Scribe_Values.Look(ref xeno,"xeno","");Scribe_Values.Look(ref kind,"kind","");Scribe_Values.Look(ref faction,"faction","");
 }
 public bool Matches(string x,string k,string f)=>on&&(xeno==""||xeno==x)&&(kind==""||kind==k)&&(faction==""||faction==f);
}
public partial class Entry {
 int current;
 Vector2 ruleScroll;
 bool deleteRule;
 void Pick<D>(Action<string> set) where D:Def{
  var defs=DefDatabase<D>.AllDefs.OrderBy(d=>d.label??d.defName).ToList();
  Menu(defs.Select(d=>(d.label??d.defName)+" · "+d.defName).Prepend(T("Alle","All")),i=>set(i==0?"":defs[i-1].defName));
 }
 void Rules(float w,float h){
  var list=cfg.rules;var r=list[current];float q=w/6;
  if(cfg.uninstallPrepared)Widgets.Label(new Rect(0,40,w,34),T("Deinstallation vorbereitet. Automatik gesperrt.","Uninstall prepared. Automatic distribution locked."));
  else if(legacy)Widgets.Label(new Rect(0,40,w,34),T("Automatik pausiert. MH Random Pawn Genetics deaktivieren.","Automatic mode paused. Disable MH Random Pawn Genetics."));
  else if(!CompatibilityMonitor.Ready)Widgets.Label(new Rect(0,40,w,34),T("Automatik pausiert: Ladeschutz fehlt.","Automatic distribution paused: load guard unavailable."));
  else Widgets.CheckboxLabeled(new Rect(0,40,w,30),T("Automatische Verteilung für neue menschliche Pawns","Automatic distribution for new humanlike pawns"),ref cfg.enabled);
  if(Button(0,78,2*q-4,(current+1)+" · "+r.name+" ▾"))
   Menu(list.Select((a,i)=>(i+1)+" · "+a.name+(a.on?"":" (—)")),i=>{current=i;deleteRule=false;});
  if(Button(2*q,78,q-4,T("Neu","New"))){current=list.Count;list.Add(new Rule{name=T("Regel ","Rule ")+(current+1),on=false,pool=edit});deleteRule=false;return;}
  if(Button(3*q,78,q-4,"↑")&&current>0){list.RemoveAt(current);list.Insert(--current,r);return;}
  if(Button(4*q,78,q-4,"↓")&&current<list.Count-1){list.RemoveAt(current);list.Insert(++current,r);return;}
  if(list.Count>1&&Button(5*q,78,q,deleteRule?T("Sicher?","Sure?"):T("Löschen","Delete"))){
   if(deleteRule){list.RemoveAt(current);current=0;deleteRule=false;return;}deleteRule=true;
  }
  var rect=new Rect(0,116,w,Math.Max(30,h-118));w-=22;
  Widgets.BeginScrollView(rect,ref ruleScroll,new Rect(0,0,w,530));
  try{
   r.name=Widgets.TextField(new Rect(0,0,w*.6f,30),r.name);
   Widgets.CheckboxLabeled(new Rect(w*.62f,0,w*.38f,30),T("Regel aktiv","Rule enabled"),ref r.on);
   if(Button(0,38,w,"Pool · "+cfg.pools[r.pool].name))Menu(cfg.pools.Select(p=>p.name),i=>r.pool=i);
   var all=T("Alle","All");
   if(Button(0,76,w,T("Xenotyp · ","Xenotype · ")+(r.xeno==""?all:r.xeno)))Pick<XenotypeDef>(v=>r.xeno=v);
   if(Button(0,114,w,T("Fraktion · ","Faction · ")+(r.faction==""?all:r.faction)))Pick<FactionDef>(v=>r.faction=v);
   if(Button(0,152,w,"PawnKind · "+(r.kind==""?all:r.kind)))Pick<PawnKindDef>(v=>r.kind=v);
   string[] modes={T("Kombiniert","Combined"),T("Nur Zufallsgene","Random only"),T("Nur feste Gene","Fixed only")};
   if(Button(0,190,w,modes[r.mode]))Menu(modes,i=>r.mode=i);
   int Slider(float y,string title,int v,int cap){
    Widgets.Label(new Rect(0,y,w*.43f,32),title+" "+v);
    return Mathf.RoundToInt(Widgets.HorizontalSlider(new Rect(w*.44f,y+4,w*.55f,26),v,0,cap,true,null,null,null,1));
   }
   r.chance=Slider(234,T("Chance pro Pawn (%)","Chance per pawn (%)"),r.chance,100);
   if(r.mode!=2){
    int cap=Math.Max(10,Math.Max(r.max,cfg.pools[r.pool].items.Count));
    r.min=Slider(270,"Minimum",r.min,cap);
    r.max=Math.Max(r.min,Slider(306,"Maximum",r.max,cap));
   }
   Widgets.CheckboxLabeled(new Rect(0,340,w,32),T("Metabolische Effizienz mindestens −5","Require metabolic efficiency ≥ −5"),ref r.limit);
   Widgets.CheckboxLabeled(new Rect(0,378,w,32),T("Konkurrierende ursprüngliche Endogene ersetzen","Replace conflicting original endogenes"),ref r.replace);
   Widgets.Label(new Rect(0,420,w,104),T("Alle passenden Regeln laufen von oben nach unten. Frühere Zuweisungen und Xenogene bleiben geschützt. Minimum und Maximum zählen nur Zufallsgene.","Matching rules run top to bottom. Earlier assignments and xenogenes are protected. Min and max only count random genes."));
  }finally{Widgets.EndScrollView();}
 }
}
