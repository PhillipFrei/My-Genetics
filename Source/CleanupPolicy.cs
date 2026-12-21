using System;
using System.Collections.Generic;
using System.Linq;
namespace MHGenetics;

public sealed record CleanupItem(string Id,bool Owned,bool Permitted,string Prerequisite,string Reason);
public sealed record CleanupSelection(IReadOnlyList<int> Remove,IReadOnlyList<string> Blockers);
public static class CleanupPolicy {
 // Only confirmed, classified own entries. Empty holders, external dependency
 // loss, and dependency cycles are intentionally not resolved automatically.
 public static CleanupSelection Select(IReadOnlyList<CleanupItem> items,bool preserveNonEmpty){
  var owned=Enumerable.Range(0,items.Count).Where(i=>items[i].Owned).ToArray();
  var issues=new List<string>();
  if(owned.Length==0)return new(Array.Empty<int>(),Array.Empty<string>());
  var ids=owned.Select(i=>items[i].Id).ToHashSet(StringComparer.Ordinal);
  foreach(int i in owned)if(!items[i].Permitted)issues.Add(items[i].Id+": "+items[i].Reason);
  foreach(var item in items)if(!item.Owned&&item.Prerequisite!=null&&ids.Contains(item.Prerequisite))
   issues.Add(item.Id+": external prerequisite "+item.Prerequisite);
  if(preserveNonEmpty&&owned.Length==items.Count)issues.Add("Empty gene container/template would remain");
  var remaining=new HashSet<int>(owned);
  var order=new List<int>();
  while(remaining.Count>0){
   // Remove dependent genes before their prerequisites. Duplicates are
   // counted individually; self dependencies intentionally block.
   int next=owned.FirstOrDefault(i=>remaining.Contains(i)&&!remaining.Any(j=>items[j].Prerequisite==items[i].Id),-1);
   if(next<0){issues.Add("Cyclic own gene prerequisites");break;}
   order.Add(next);remaining.Remove(next);
  }
  return new(Array.AsReadOnly(issues.Count==0?order.ToArray():Array.Empty<int>()),Array.AsReadOnly(issues.Distinct().ToArray()));
 }
}
// Cancel queued and current activity before removing the source of an effect.
public enum CleanupPhase { QueuedActivity, CurrentActivity, Ability, TemporaryHealth, StaticContent }
public sealed class CleanupOperation {
 public object Target {get;}
 public string Label {get;}
 public int Count=>remove.Length;
 public CleanupPhase Phase {get;}
 public string RemovedNames {get;}
 readonly object[] before,remove,expected;
 readonly Func<object[]> read;
 readonly Action<object> delete;
 public CleanupOperation(object target,string label,object[] before,int[] indices,Func<object[]> read,Action<object> delete,IEnumerable<string> names=null,CleanupPhase phase=CleanupPhase.StaticContent){
  if(target==null||before==null||indices==null||read==null||delete==null||indices.Distinct().Count()!=indices.Length||indices.Any(i=>i<0||i>=before.Length))
   throw new ArgumentException("Invalid cleanup operation");
  Target=target;Label=label;Phase=phase;this.before=before.ToArray();this.read=read;this.delete=delete;
  remove=indices.Select(i=>before[i]).ToArray();
  RemovedNames=string.Join(", ",names??Array.Empty<string>());
  var set=indices.ToHashSet();
  expected=before.Where((_,i)=>!set.Contains(i)).ToArray();
 }
 static bool Same(object[] a,object[] b)=>a.Length==b.Length&&a.Zip(b,(x,y)=>ReferenceEquals(x,y)).All(v=>v);
 public bool Matches(CleanupOperation other)=>other!=null&&ReferenceEquals(Target,other.Target)&&Phase==other.Phase&&Same(before,other.before)&&Same(remove,other.remove);
 public bool StillValid()=>Same(before,read());
 public void Apply(){
  if(!StillValid())throw new InvalidOperationException("Cleanup target changed: "+Label);
  foreach(var value in remove)delete(value);
  if(!Same(expected,read()))throw new InvalidOperationException("Unexpected remaining entries: "+Label);
 }
}
public sealed class CleanupPlan {
 public IReadOnlyList<CleanupOperation> Operations {get;}
 public IReadOnlyList<string> Blockers {get;}
 public int Count=>Operations.Sum(o=>o.Count);
 public bool CanApply=>Blockers.Count==0&&Count>0;
 public CleanupPlan(IEnumerable<CleanupOperation> operations,IEnumerable<string> blockers){
  var list=operations.OrderBy(o=>o.Phase).ToArray();
  Operations=Array.AsReadOnly(list);
  var issues=blockers.ToList();
  if(list.Select(o=>o.Target).Distinct(ReferenceEqualityComparer.Instance).Count()!=list.Length)
   issues.Add("Duplicate cleanup target");
  Blockers=Array.AsReadOnly(issues.Distinct().ToArray());
 }
 public bool Matches(CleanupPlan other){
  if(other==null||!CanApply||!other.CanApply||Operations.Count!=other.Operations.Count)return false;
  var byTarget=other.Operations.ToDictionary(o=>o.Target,ReferenceEqualityComparer.Instance);
  return Operations.All(op=>byTarget.TryGetValue(op.Target,out var candidate)&&op.Matches(candidate));
 }
 // This is deliberately not a transaction: native callbacks can have side
 // effects. An exception stops all remaining operations and requires reload.
 public int Apply(CleanupPlan validated){
  if(!Matches(validated)||!validated.Operations.All(o=>o.StillValid()))throw new InvalidOperationException("Cleanup preview changed");
  int removed=0;
  foreach(var op in validated.Operations){op.Apply();removed+=op.Count;}
  return removed;
 }
}
