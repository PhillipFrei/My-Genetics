using System;
using System.Collections.Generic;
using System.Linq;
using Verse;
namespace MHGenetics;
public class Item:IExposable {
 public string id;
 public int weight=1,chance=100;
 public bool fixedGene;
 public void ExposeData(){
  Scribe_Values.Look(ref id,"id");
  Scribe_Values.Look(ref weight,"weight",1);
  Scribe_Values.Look(ref chance,"chance",100);
  Scribe_Values.Look(ref fixedGene,"fixedGene");
  weight=Math.Clamp(weight,1,100); chance=Math.Clamp(chance,0,100);
 }
 public Choice Choice()=>new(id,weight,chance);
 public Item Copy()=>(Item)MemberwiseClone();
}
public class Pool:IExposable {
 public string name="Pool";
 public List<Item> items=new();
 public Pool Copy()=>new(){name=name+" +",items=items.Select(i=>i.Copy()).ToList()};
 public void ExposeData(){
  Scribe_Values.Look(ref name,"name","Pool");
  Scribe_Collections.Look(ref items,"items",LookMode.Deep);
  if(Scribe.mode==LoadSaveMode.PostLoadInit)
   items=(items??new()).Where(i=>!string.IsNullOrEmpty(i?.id)).DistinctBy(i=>i.id).ToList();
 }
}
