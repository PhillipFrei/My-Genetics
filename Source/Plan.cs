using System;
using System.Collections.Generic;
using System.Linq;
using Verse;
using RimWorld;
namespace MHGenetics;
public partial class Entry {
 record Change(GeneDef Add,List<Gene> Remove);
 record Step(string Key,string Name,List<Change> Changes);
 record Plan(Pawn Pawn,string Snapshot,List<Step> Steps,bool Pending=false);
 static string Snapshot(Pawn p)=>string.Join("|",p.Faction?.GetUniqueLoadID(),p.kindDef?.defName,p.genes.Xenotype?.defName,
  string.Join(",",p.genes.GenesListForReading.Select(a=>a.GetUniqueLoadID()+":"+a.def.defName+":"+a.Active+":"+p.genes.Endogenes.Contains(a))));
 static Plan Prepare(Pawn p,GeneticHistory history,IEnumerable<Rule> rules,bool again,GeneDef direct,Func<int,int> roll){
  if(CompatibilityMonitor.HasPending(p))return new Plan(p,"",new(),true);
  var t=p.genes;
  var plan=new Plan(p,Snapshot(p),new());
  var old=t.GenesListForReading.ToList();
  var added=new HashSet<GeneDef>();
  var protect=new HashSet<GeneDef>();
  foreach(var r in rules){
   string key=p.GetUniqueLoadID()+"/"+r.uid;
   if(!r.Matches(t.Xenotype?.defName,p.kindDef?.defName,p.Faction?.def?.defName)||!history.Eligible(key,again))continue;
   var step=new Step(key,r.name,new());
   plan.Steps.Add(step);
   if(r.chance<=0||(r.chance<100&&roll(100)>=r.chance))continue;
   bool Add(string id){
    if(!TryAllowed(id,out var g))return false;
    if(old.Any(a=>a.def==g)){protect.Add(g);return false;}
    if(added.Contains(g)||added.Any(a=>a.ConflictsWith(g)||g.ConflictsWith(a)))return false;
    if(g.prerequisite!=null&&!added.Contains(g.prerequisite)&&!old.Any(a=>a.def==g.prerequisite&&a.Active))return false;
    var conflicts=old.Where(a=>a.def.ConflictsWith(g)||g.ConflictsWith(a.def)).ToList();
    if(conflicts.Any(a=>!IsAllowed(a.def)||!r.replace||protect.Contains(a.def)||!t.Endogenes.Contains(a)||g.prerequisite==a.def||
       added.Any(b=>b.prerequisite==a.def)||old.Any(b=>b.def.prerequisite==a.def)))return false;
    if(r.limit&&old.Where(a=>a.Active&&!conflicts.Contains(a)).Sum(a=>a.def.biostatMet)+added.Sum(a=>a.biostatMet)+g.biostatMet < -5)return false;
    foreach(var a in conflicts)old.Remove(a);
    added.Add(g);step.Changes.Add(new(g,conflicts));return true;
   }
   if(direct!=null){Add(direct.defName);continue;}
   var entries=cfg.pools[r.pool].items;
   Engine.Apply(Engine.OrderFixed(entries.Where(i=>r.mode!=1&&i.fixedGene&&allowed.Contains(i.id)).OrderByDescending(i=>SuperCatalog.IsReserve(i.id)).Select(i=>i.Choice()),id=>catalog.GetValueOrDefault(id)?.prerequisite?.defName),
    entries.Where(i=>r.mode!=2&&!i.fixedGene&&allowed.Contains(i.id)).Select(i=>i.Choice()),
    r.min,r.max,roll,Add);
  }
  return plan;
 }
 static int Commit(Plan plan,GeneticHistory history,bool manual){
  var p=plan.Pawn;
  if(cfg==null||cfg.uninstallPrepared||history.LoadFailed||plan.Pending||p.Destroyed||p.genes==null||CompatibilityMonitor.HasPending(p)||Snapshot(p)!=plan.Snapshot)return -1;
  var t=p.genes;int count=0;
  foreach(var s in plan.Steps){
   var actual=new List<string>();
   try{
    foreach(var c in s.Changes){
     var g=c.Add;
     if(!TryAllowed(g.defName,out var verified)||!ReferenceEquals(verified,g)||
        !GeneEligibility.IsAllowed(g)||t.GenesListForReading.Any(a=>a.def==g||(!c.Remove.Contains(a)&&(a.def.ConflictsWith(g)||g.ConflictsWith(a.def))))||
        c.Remove.Any(a=>!IsAllowed(a.def)||!t.Endogenes.Contains(a))||g.prerequisite!=null&&!t.HasActiveGene(g.prerequisite))continue;
     try{
      foreach(var a in c.Remove)t.RemoveGene(a);
      t.AddGene(g,false);
     }finally{
      if(t.Endogenes.Any(a=>a.def==g)){
       actual.AddRange(c.Remove.Select(a=>"-"+a.def.defName));
       actual.Add("+"+g.defName);count++;
      }else foreach(var a in c.Remove)if(!t.Endogenes.Any(b=>b.def==a.def))t.AddGene(a.def,false);
     }
    }
   }finally{
    string line=$"{Find.TickManager?.TicksGame} · {p.Name?.ToStringShort??p.GetUniqueLoadID()} ({p.GetUniqueLoadID()}) · {(manual?"M":"A")} · {s.Name} · "+(actual.Count==0?"—":string.Join(", ",actual));
    history.Record(s.Key,line);
    if(cfg.debug)Log.Message("[MH Genetics] "+line);
   }
  }
  return count;
 }
}
