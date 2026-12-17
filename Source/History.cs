using System;
using System.Collections.Generic;
using System.Linq;
using Verse;
namespace MHGenetics;
public sealed class GeneticHistory:GameComponent {
 public GeneticHistory(Game game){}
 public HashSet<string> done=new();
 public List<string> log=new();
 public override void ExposeData(){
  Scribe_Collections.Look(ref done,"mhGeneticsProcessed",LookMode.Value);
  Scribe_Collections.Look(ref log,"mhGeneticsLog",LookMode.Value);
  if(Scribe.mode==LoadSaveMode.PostLoadInit){done??=new();log??=new();}
 }
 public bool Eligible(string key,bool repeat)=>repeat||!done.Contains(key);
 public void Record(string key,string line){
  done.Add(key);
  log.Add(line);
  if(log.Count>1000)log.RemoveRange(0,log.Count-1000);
 }
}
