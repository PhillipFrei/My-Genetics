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
 public int min=3,max=5;
 public override void ExposeData(){
  Scribe_Values.Look(ref enabled,"enabled"); Scribe_Values.Look(ref limit,"limit");
  Scribe_Values.Look(ref robust,"robust"); Scribe_Values.Look(ref debug,"debug");
  Scribe_Values.Look(ref min,"min",3); Scribe_Values.Look(ref max,"max",5);
 }
}
public class Entry:Mod {
 static Options cfg;
 static Dictionary<string,GeneDef> catalog;
 static readonly Choice[] pool={new("WoundHealing_Fast",2),new("Immunity_Strong"),new("MoveSpeed_Quick"),new("Learning_Fast"),new("Mood_Optimist"),new("DarkVision"),new("StrongStomach"),new("Beauty_Pretty",1,50)};
 public Entry(ModContentPack pack):base(pack){
  cfg=GetSettings<Options>();
  new Harmony("mh.pawngenetics").Patch(AccessTools.Method(typeof(PawnGenerator),"GenerateGenes"),postfix:new HarmonyMethod(typeof(Entry),nameof(After)));
  LongEventHandler.ExecuteWhenFinished(()=>{catalog=DefDatabase<GeneDef>.AllDefs.ToDictionary(g=>g.defName);Log.Message("[MH Genetics] Gene: "+catalog.Count);});
 }
 public override string SettingsCategory()=>"MH Pawn Genetics";
 public override void DoSettingsWindowContents(Rect inRect){
  var l=new Listing_Standard(); l.Begin(inRect);
  l.Label("Prototyp 0.1.0 · Genkatalog: "+catalog?.Count);
  l.CheckboxLabeled("Neue menschliche Pawns automatisch bearbeiten",ref cfg.enabled);
  l.CheckboxLabeled("Robust zusätzlich fest zuweisen",ref cfg.robust);
  l.CheckboxLabeled("Metabolische Effizienz auf mindestens −5 prüfen",ref cfg.limit);
  l.CheckboxLabeled("Verteilung protokollieren",ref cfg.debug);
  l.Label("Zufällige Endogene · Minimum "+cfg.min);
  cfg.min=(int)Math.Round(l.Slider(cfg.min,0,pool.Length));
  l.Label("Maximum "+cfg.max);
  cfg.max=Math.Max(cfg.min,(int)Math.Round(l.Slider(cfg.max,0,pool.Length)));
  l.Label("Testpool: "+string.Join(", ",pool.Select(x=>catalog?.GetValueOrDefault(x.Id)?.label??x.Id)));
  l.End();
 }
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
   Engine.Apply(cfg.robust?new[]{new Choice("Robust")}:Array.Empty<Choice>(),pool,cfg.min,cfg.max,n=>Rand.Range(0,n),Add);
   if(cfg.debug)Log.Message("[MH Genetics] "+pawn.GetUniqueLoadID()+" +"+(t.Endogenes.Count-before));
  }catch(Exception e){Log.ErrorOnce("[MH Genetics] "+e,18351179);}
 }
}
