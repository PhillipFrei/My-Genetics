using System;
using System.Collections.Generic;
namespace MHGenetics;
// Runtime-only state. No inherited GameComponent or IExposable type.
public sealed class GeneticHistory {
 public HashSet<string> done=new(StringComparer.Ordinal);
 public List<string> log=new();
 public bool LoadFailed {get;internal set;}
 internal string UnreadPayload;
 public bool Eligible(string key,bool repeat)=>!LoadFailed&&(repeat||!done.Contains(key));
 public void Record(string key,string line){
  if(LoadFailed)return;
  done.Add(key);
  log.Add(line);
  if(log.Count>1000)log.RemoveRange(0,log.Count-1000);
 }
}
