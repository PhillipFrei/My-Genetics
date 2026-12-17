using System;
using System.Linq;
using System.Collections.Generic;
using Verse;
using UnityEngine;
namespace MHGenetics;
public partial class Entry {
 List<GeneDef> rows;
 (int,string,string,string,bool,int) last;
 public override void WriteSettings(){
  for(int i=0;i<cfg.pools.Count;i++)
   if(string.IsNullOrWhiteSpace(cfg.pools[i].name))cfg.pools[i].name="Pool "+(i+1);
  base.WriteSettings();
 }
 int tab,edit;
 bool only,confirm;
 string query="",mod="",category="";
 Vector2 scroll;
 static bool DE=>LanguageDatabase.activeLanguage?.folderName?.StartsWith("German")==true;
 static string T(string de,string en)=>DE?de:en;
 static string Origin(GeneDef g)=>g.modContentPack?.Name??"—";
 static string Category(GeneDef g)=>g.displayCategory?.label??"—";
 static bool Button(float x,float y,float w,string s)=>Widgets.ButtonText(new Rect(x,y,w,30),s);
 void SelectPool(int i){rows=null;edit=i;confirm=false;scroll=Vector2.zero;query=mod=category="";only=false;}
 void Menu(IEnumerable<string> names,Action<int> choose){
  Find.WindowStack.Add(new FloatMenu(names.Select((n,i)=>new FloatMenuOption(n,()=>choose(i))).ToList()));
 }
 public override void DoSettingsWindowContents(Rect area){
  if(catalog==null){Widgets.Label(area,T("Lade Gene…","Loading genes…"));return;}
  Widgets.BeginGroup(area);
  try{
   float w=area.width;
   string[] labels={T("Regeln","Rules"),T("Genpools","Gene pools"),"Pawns",T("Allgemein","General")};
   for(int i=0;i<4;i++){
    var r=new Rect(i*w/4,0,w/4-3,32);
    if(Widgets.ButtonText(r,labels[i])){tab=i;confirm=false;}
    if(tab==i)Widgets.DrawHighlight(r);
   }
   if(tab==1){Editor(w,area.height);return;}
   var l=new Listing_Standard();l.Begin(new Rect(0,46,w,area.height-46));
   if(tab==0){
    l.CheckboxLabeled(T("Neue menschliche Pawns automatisch bearbeiten","Apply to newly generated humanlike pawns"),ref cfg.enabled);
    if(l.ButtonText(T("Aktiver Pool · ","Active pool · ")+cfg.pools[cfg.active].name))
     Menu(cfg.pools.Select(p=>p.name),i=>cfg.active=i);
    l.Label(T("Zufällige Endogene · Minimum ","Random endogenes · Minimum ")+cfg.min);
    int cap=Math.Max(10,Math.Max(cfg.max,cfg.pools[cfg.active].items.Count));
    cfg.min=Mathf.RoundToInt(l.Slider(cfg.min,0,cap));
    l.Label("Maximum "+cfg.max);
    cfg.max=Math.Max(cfg.min,Mathf.RoundToInt(l.Slider(cfg.max,0,cap)));
    l.Label(T("Feste Gene zählen zusätzlich. Konflikte und fehlende Voraussetzungen können die Anzahl reduzieren.","Fixed genes are additional. Conflicts and missing prerequisites may reduce the count."));
   }else if(tab==2)l.Label(T("Die manuelle Bearbeitung vorhandener Pawns folgt in AP 09.","Manual editing of existing pawns is planned for AP 09."));
   else{
    l.Label("MH Pawn Genetics 0.2.0 · "+catalog.Count+T(" geladene Gene"," loaded genes"));
    l.CheckboxLabeled(T("Metabolische Effizienz von mindestens −5 verlangen","Require metabolic efficiency of at least −5"),ref cfg.limit);
    l.CheckboxLabeled(T("Verteilung protokollieren","Log distribution"),ref cfg.debug);
   }
   l.End();
  }finally{Widgets.EndGroup();}
 }
 void Editor(float w,float h){
  var pools=cfg.pools;var p=pools[edit];float q=w/5;
  if(Button(0,40,q*2-4,p.name+" ▾"))Menu(pools.Select(a=>a.name),SelectPool);
  if(Button(q*2,40,q-4,T("Neu","New"))){pools.Add(new Pool{name="Pool "+(pools.Count+1)});SelectPool(pools.Count-1);return;}
  if(Button(q*3,40,q-4,T("Kopieren","Copy"))){pools.Add(p.Copy());SelectPool(pools.Count-1);return;}
  if(pools.Count>1&&Button(q*4,40,q,confirm?T("Wirklich?","Confirm?"):T("Löschen","Delete"))){
   if(!confirm)confirm=true;
   else{
    if(edit==cfg.active){cfg.enabled=false;cfg.active=0;}
    else if(edit<cfg.active)cfg.active--;
    pools.RemoveAt(edit);SelectPool(cfg.active);return;
   }
  }
  p.name=Widgets.TextField(new Rect(0,76,3*q-4,30),p.name);
  if(Button(3*q,76,2*q,edit==cfg.active?T("Aktiver Pool","Active pool"):T("Als aktiv wählen","Set active")))cfg.active=edit;
  Widgets.Label(new Rect(0,116,58,28),T("Suche","Search"));
  var search=Widgets.TextField(new Rect(58,114,2*q-62,30),query);
  if(search!=query){query=search;scroll.y=0;}
  TooltipHandler.TipRegion(new Rect(0,114,2*q-4,30),T("Suche nach Name oder defName","Search by name or defName"));
  if(Button(2*q,114,q-4,mod==""?"Mods ▾":mod))Filter(Origin,v=>mod=v);
  if(Button(3*q,114,q-4,category==""?T("Kategorie","Category"):category))Filter(Category,v=>category=v);
  if(Button(4*q,114,q,only?T("Alle","Show all"):T("Im Pool ","Selected ")+p.items.Count)){only=!only;scroll.y=0;}
  var selected=p.items.ToDictionary(i=>i.id);
  var key=(edit,query,mod,category,only,only?p.items.Count:0);
  if(rows==null||key!=last){
   last=key;
   rows=catalog.Values.Where(g=>(!only||selected.ContainsKey(g.defName))&&(mod==""||Origin(g)==mod)&&(category==""||Category(g)==category)
   &&((g.label??"").Contains(query,StringComparison.OrdinalIgnoreCase)||g.defName.Contains(query,StringComparison.OrdinalIgnoreCase)))
   .OrderBy(g=>g.label).ToList();
  }
  float width=w-20,x=width*.43f,b=width*.15f,c=(width-x-b)/2;
  Widgets.Label(new Rect(0,151,x,30),T("Gene","Genes")+" · "+rows.Count);
  Widgets.Label(new Rect(x,151,b,30),T("Fest","Fixed"));
  Widgets.Label(new Rect(x+b,151,c,30),T("Gewicht","Weight"));
  Widgets.Label(new Rect(x+b+c,151,c,30),T("Chance %","Chance %"));
  float height=Math.Max(30,h-185);
  Widgets.BeginScrollView(new Rect(0,182,w,height),ref scroll,new Rect(0,0,width,rows.Count*44));
  try{
   for(int k=Math.Max(0,(int)(scroll.y/44));k<Math.Min(rows.Count,(int)((scroll.y+height)/44)+2);k++){
    var g=rows[k];float y=k*44;
    if(k%2==0)Widgets.DrawLightHighlight(new Rect(0,y,width,43));
    var r=new Rect(0,y,x-4,43);
    selected.TryGetValue(g.defName,out var item);
    bool on=item!=null;
    Widgets.Checkbox(2,y+9,ref on);
    if(g.Icon!=null)Widgets.DrawTextureFitted(new Rect(32,y+5,32,32),g.Icon,1);
    Widgets.Label(new Rect(68,y+1,x-74,41),g.label??g.defName);
    TooltipHandler.TipRegion(r,g.defName+" · "+Origin(g)+" · "+Category(g)+"\n"+g.description);
    if(on&&item==null){item=new Item{id=g.defName};p.items.Add(item);}
    if(!on){if(item!=null)p.items.Remove(item);continue;}
    Widgets.Checkbox(x,y+9,ref item.fixedGene);
    if(!item.fixedGene)item.weight=Adjust(x+b,y,c,item.weight,1);
    item.chance=Adjust(x+b+c,y,c,item.chance,0);
   }
  }finally{Widgets.EndScrollView();}
 }
 void Filter(Func<GeneDef,string> key,Action<string> set){
  var names=catalog.Values.Select(key).Distinct().OrderBy(v=>v).ToList();
  Menu(names.Prepend(T("Alle","All")),i=>{set(i==0?"":names[i-1]);scroll.y=0;});
 }
 static int Adjust(float x,float y,float w,int value,int min){
  return Mathf.RoundToInt(Widgets.HorizontalSlider(new Rect(x,y+3,w-7,37),value,min,100,true,value.ToString(),null,null,1));
 }
}
