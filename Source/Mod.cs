using System;
using System.Linq;
using System.Collections.Generic;
using HarmonyLib;
using Verse;
using RimWorld;
using UnityEngine;
namespace MHGenetics;
public class Options:ModSettings {
 public bool enabled,limit,robust,debug;
 public List<Pool> pools;
 public int active;
 public int min=3,max=5;
 public override void ExposeData(){
  Scribe_Values.Look(ref enabled,"enabled"); Scribe_Values.Look(ref limit,"limit");
  Scribe_Values.Look(ref robust,"robust"); Scribe_Values.Look(ref debug,"debug");
  Scribe_Collections.Look(ref pools,"pools",LookMode.Deep);
  Scribe_Values.Look(ref active,"active");
  Scribe_Values.Look(ref min,"min",3); Scribe_Values.Look(ref max,"max",5);
 }
}
public partial class Entry:Mod {
 static Options cfg;
 static Dictionary<string,GeneDef> catalog;
 static readonly Choice[] pool={new("WoundHealing_Fast",2),new("Immunity_Strong"),new("MoveSpeed_Quick"),new("Learning_Fast"),new("Mood_Optimist"),new("DarkVision"),new("StrongStomach"),new("Beauty_Pretty",1,50)};
 public Entry(ModContentPack pack):base(pack){
  cfg=GetSettings<Options>();
  if(cfg.pools==null||cfg.pools.Count==0){
   var initial=new Pool{name="Standard",items=pool.Select(c=>new Item{id=c.Id,weight=c.Weight,chance=c.Chance}).ToList()};
   if(cfg.robust)initial.items.Add(new Item{id="Robust",fixedGene=true});
   cfg.pools=new(){initial};
  }
  cfg.active=Math.Clamp(cfg.active,0,cfg.pools.Count-1);
  edit=cfg.active;
  new Harmony("mh.pawngenetics").Patch(AccessTools.Method(typeof(PawnGenerator),"GenerateGenes"),postfix:new HarmonyMethod(typeof(Entry),nameof(After)));
  LongEventHandler.ExecuteWhenFinished(()=>{catalog=DefDatabase<GeneDef>.AllDefs.ToDictionary(g=>g.defName);Log.Message("[MH Genetics] Gene: "+catalog.Count);});
 }
 public override string SettingsCategory()=>"MH Pawn Genetics";
 static void After(Pawn pawn){
  if(cfg?.enabled!=true || catalog==null || pawn?.genes==null || !pawn.RaceProps.Humanlike)return;
  var t=pawn.genes;
  bool Add(string id){
   if(!catalog.TryGetValue(id,out var g)||t.GenesListForReading.Any(a=>a.def==g)||g.prerequisite!=null&&!t.HasActiveGene(g.prerequisite))return false;
   if(t.GenesListForReading.Any(a=>a.def.ConflictsWith(g)||g.ConflictsWith(a.def)))return false;
   if(cfg.limit && t.GenesListForReading.Where(a=>a.Active).Sum(a=>a.def.biostatMet)+g.biostatMet < -5)return false;
   t.AddGene(g,false);
   return t.Endogenes.Any(a=>a.def==g);
  }
  try{
   int before=t.Endogenes.Count;
   var entries=cfg.pools[cfg.active].items;
   Engine.Apply(entries.Where(i=>i.fixedGene).Select(i=>i.Choice()),
    entries.Where(i=>!i.fixedGene&&catalog.ContainsKey(i.id)).Select(i=>i.Choice()),cfg.min,cfg.max,n=>Rand.Range(0,n),Add);
   if(cfg.debug)Log.Message("[MH Genetics] "+pawn.GetUniqueLoadID()+" +"+(t.Endogenes.Count-before));
  }catch(Exception e){Log.ErrorOnce("[MH Genetics] "+e,18351179);}
 }
}
