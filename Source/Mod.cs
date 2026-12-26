using System;
using System.Linq;
using System.Collections.Generic;
using HarmonyLib;
using Verse;
using RimWorld;
using UnityEngine;
namespace MHGenetics;
public class Options:ModSettings {
 public bool enabled,limit,robust,debug,uninstallPrepared,catalogEnabled;
 public List<Pool> pools;
 public List<Rule> rules;
 public int active;
 public int min=3,max=5;
 public override void ExposeData(){
  Scribe_Values.Look(ref uninstallPrepared,"uninstallPrepared");
  Scribe_Values.Look(ref catalogEnabled,"catalogEnabled",false);
  Scribe_Values.Look(ref enabled,"enabled"); Scribe_Values.Look(ref limit,"limit");
  Scribe_Values.Look(ref robust,"robust"); Scribe_Values.Look(ref debug,"debug");
  Scribe_Collections.Look(ref pools,"pools",LookMode.Deep);
  Scribe_Collections.Look(ref rules,"rules",LookMode.Deep);
  Scribe_Values.Look(ref active,"active");
  Scribe_Values.Look(ref min,"min",3); Scribe_Values.Look(ref max,"max",5);
 }
}
public partial class Entry:Mod {
 static bool legacy,framework;
 static Options cfg;
 static Dictionary<string,GeneDef> catalog;
 static HashSet<string> allowed;
 static bool IsAllowed(GeneDef gene)=>gene!=null&&allowed!=null&&allowed.Contains(gene.defName);
 static bool TryAllowed(string id,out GeneDef gene){
  gene=null;
  return id!=null&&allowed!=null&&allowed.Contains(id)&&catalog.TryGetValue(id,out gene);
 }
 static readonly Choice[] pool={new("WoundHealing_Fast",2),new("Immunity_Strong"),new("MoveSpeed_Quick"),new("Learning_Fast"),new("Mood_Optimist"),new("DarkVision"),new("StrongStomach"),new("Beauty_Pretty",1,50)};
 public Entry(ModContentPack pack):base(pack){
  legacy=ModsConfig.IsActive(CompatibilityPolicy.LegacyPackage);
  framework=ModsConfig.IsActive(CompatibilityPolicy.FrameworkPackage);
  if(legacy)Log.Warning("[MH Genetics] MH Random Pawn Genetics active. Automatic distribution paused.");
  cfg=GetSettings<Options>();
  GeneEligibility.Activation=new CatalogActivation(cfg.catalogEnabled);
  HistoryStore.OmitOnSave=cfg.uninstallPrepared;
  if(cfg.uninstallPrepared)cfg.enabled=false;
  if(cfg.pools==null||cfg.pools.Count==0){
   var initial=new Pool{name="Standard",items=pool.Select(c=>new Item{id=c.Id,weight=c.Weight,chance=c.Chance}).ToList()};
   if(cfg.robust)initial.items.Add(new Item{id="Robust",fixedGene=true});
   cfg.pools=new(){initial};
  }
  cfg.active=Math.Clamp(cfg.active,0,cfg.pools.Count-1);
  if(cfg.rules==null||cfg.rules.Count==0)cfg.rules=new(){new Rule{uid="default-v1",pool=cfg.active,min=cfg.min,max=cfg.max,limit=cfg.limit}};
  foreach(var rule in cfg.rules)if(rule.pool<0||rule.pool>=cfg.pools.Count){rule.pool=0;rule.on=false;}
  for(int i=0;i<cfg.rules.Count;i++)
   if(string.IsNullOrEmpty(cfg.rules[i].uid))cfg.rules[i].uid="legacy-"+i;
  edit=cfg.rules[0].pool;
  var harmony=new Harmony("mh.pawngenetics");
  if(HistoryStore.Install(harmony)&&CompatibilityMonitor.Install(harmony))
   harmony.Patch(AccessTools.Method(typeof(PawnGenerator),"GenerateGenes"),postfix:new HarmonyMethod(typeof(Entry),nameof(After)));
  UninstallSaveWatch.Install(harmony);
  LongEventHandler.ExecuteWhenFinished(()=>{
   OwnDefinitionCatalog.Initialize(pack);
   CaravanEffects.Initialize(pack);
   BodyEffects.Initialize(pack);
   SuperEffects.Initialize(pack);
   DamageEffects.Initialize(pack);
   ConditionalEffects.Initialize(pack);
   GroupEffects.Initialize(pack);
   PowerEffects.Initialize(pack);
   WorldPowerEffects.Initialize(pack);
   catalog=DefDatabase<GeneDef>.AllDefs.ToDictionary(g=>g.defName);
   allowed=catalog.Values.Where(GeneEligibility.IsAllowed).Select(g=>g.defName).ToHashSet();
   Log.Message("[MH Genetics] Optional catalog: "+(GeneEligibility.Activation.Active?"active":"inactive")+"; native definitions retained for save compatibility.");
   Log.Message("[MH Genetics] Genes: "+allowed.Count+" eligible, "+(catalog.Count-allowed.Count)+" excluded distributor definitions.");
  });
 }
 public override string SettingsCategory()=>"MH Pawn Genetics";
 static void After(Pawn pawn){
  if(cfg==null||cfg.uninstallPrepared||!HistoryStore.Ready||!CompatibilityMonitor.Ready||catalog==null||allowed==null||pawn?.genes==null||!pawn.RaceProps.Humanlike||
     !CompatibilityPolicy.AutoAllowed(legacy,cfg?.enabled==true,CompatibilityMonitor.Loading,PawnGenerator.IsBeingGenerated(pawn)))return;
  try{
   var history=HistoryStore.For(Current.Game);
   if(history==null||history.LoadFailed)return;
   if(CompatibilityMonitor.HasPending(pawn)){
    Log.WarningOnce("[MH Genetics] Skipping a pawn with a pending distributor gene. See Mod options / General.",18351180);
    return;
   }
   var plan=Prepare(pawn,history,cfg.rules,false,null,n=>Rand.Range(0,n));
   Commit(plan,history,false);
  }catch(Exception e){Log.ErrorOnce("[MH Genetics] "+e,18351179);}
 }
}
