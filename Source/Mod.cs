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
 public List<Rule> rules;
 public int active;
 public int min=3,max=5;
 public override void ExposeData(){
  Scribe_Values.Look(ref enabled,"enabled"); Scribe_Values.Look(ref limit,"limit");
  Scribe_Values.Look(ref robust,"robust"); Scribe_Values.Look(ref debug,"debug");
  Scribe_Collections.Look(ref pools,"pools",LookMode.Deep);
  Scribe_Collections.Look(ref rules,"rules",LookMode.Deep);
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
  if(cfg.rules==null||cfg.rules.Count==0)cfg.rules=new(){new Rule{pool=cfg.active,min=cfg.min,max=cfg.max,limit=cfg.limit}};
  foreach(var rule in cfg.rules)if(rule.pool<0||rule.pool>=cfg.pools.Count){rule.pool=0;rule.on=false;}
  edit=cfg.rules[0].pool;
  new Harmony("mh.pawngenetics").Patch(AccessTools.Method(typeof(PawnGenerator),"GenerateGenes"),postfix:new HarmonyMethod(typeof(Entry),nameof(After)));
  LongEventHandler.ExecuteWhenFinished(()=>{catalog=DefDatabase<GeneDef>.AllDefs.ToDictionary(g=>g.defName);Log.Message("[MH Genetics] Gene: "+catalog.Count);});
 }
 public override string SettingsCategory()=>"MH Pawn Genetics";
 static void After(Pawn pawn){
  if(cfg?.enabled!=true || catalog==null || pawn?.genes==null || !pawn.RaceProps.Humanlike)return;
  var t=pawn.genes;
  var assigned=new HashSet<GeneDef>();
  foreach(var rule in cfg.rules){
   if(!rule.Matches(t.Xenotype?.defName,pawn.kindDef?.defName,pawn.Faction?.def?.defName)||
      rule.chance<=0||(rule.chance<100&&Rand.Range(0,100)>=rule.chance))continue;
   bool Add(string id){
    if(!catalog.TryGetValue(id,out var g))return false;
    if(t.GenesListForReading.Any(a=>a.def==g)){assigned.Add(g);return false;}
    if(g.prerequisite!=null&&!t.HasActiveGene(g.prerequisite))return false;
    var conflicts=t.GenesListForReading.Where(a=>a.def.ConflictsWith(g)||g.ConflictsWith(a.def)).ToList();
    if(conflicts.Any(a=>!rule.replace||assigned.Contains(a.def)||!t.Endogenes.Contains(a)||g.prerequisite==a.def||
       t.GenesListForReading.Any(other=>other.def.prerequisite==a.def)))return false;
    if(rule.limit&&t.GenesListForReading.Where(a=>a.Active&&!conflicts.Contains(a)).Sum(a=>a.def.biostatMet)+g.biostatMet < -5)return false;
    try{
     foreach(var a in conflicts)t.RemoveGene(a);
     t.AddGene(g,false);
     if(!t.Endogenes.Any(a=>a.def==g))return false;
     assigned.Add(g);return true;
    }finally{
     if(!t.Endogenes.Any(a=>a.def==g))
      foreach(var a in conflicts)if(!t.Endogenes.Any(b=>b.def==a.def))t.AddGene(a.def,false);
    }
   }
   try{
    var entries=cfg.pools[rule.pool].items;
    Engine.Apply(entries.Where(i=>rule.mode!=1&&i.fixedGene).Select(i=>i.Choice()),
     entries.Where(i=>rule.mode!=2&&!i.fixedGene&&catalog.ContainsKey(i.id)).Select(i=>i.Choice()),
     rule.min,rule.max,n=>Rand.Range(0,n),Add);
    if(cfg.debug)Log.Message("[MH Genetics] "+pawn.GetUniqueLoadID()+" · "+rule.name+" · "+t.Endogenes.Count);
   }catch(Exception e){Log.ErrorOnce("[MH Genetics] "+e,18351179);}
  }
 }
}
