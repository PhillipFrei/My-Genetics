using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using MHGenetics;
internal static class CleanupPolicyChecks{
 static void Check(bool v,string label){if(!v)throw new Exception(label);}
 static CleanupItem Own(string id,string prereq=null,bool allowed=true)=>new(id,true,allowed,prereq,"unsupported");
 static CleanupItem Foreign(string id,string prereq=null)=>new(id,false,false,prereq,"foreign");
 static void Reject(Action a){try{a();}catch(InvalidOperationException){return;}throw new Exception("Invalid apply accepted");}
 [ModuleInitializer]
 internal static void Verify(){
  var sel=CleanupPolicy.Select(new[]{Own("base"),Foreign("vanilla"),Own("child","base"),Foreign("other")},true);
  Check(sel.Blockers.Count==0&&sel.Remove.SequenceEqual(new[]{2,0}),"Own only, dependency order");
  Check(CleanupPolicy.Select(new[]{Own("base"),Foreign("dependent","base")},false).Blockers.Count>0,"Foreign prerequisite blocks");
  Check(CleanupPolicy.Select(new[]{Own("one",allowed:false),Foreign("other")},false).Remove.Count==0,"Unknown handler blocks");
  Check(CleanupPolicy.Select(new[]{Own("one")},true).Blockers.Count>0,"No empty holder");
  Check(CleanupPolicy.Select(new[]{Own("one")},false).Remove.Count==1,"Pawn may become gene-free");
  Check(CleanupPolicy.Select(new[]{Own("a","b"),Own("b","a")},false).Blockers.Count>0,"Dependency cycle blocks");
  Check(CleanupPolicy.Select(new[]{Foreign("a"),Foreign("b")},true).Remove.Count==0,"Foreign-only no op");
  var a=new object();var b=new object();var c=new object();var list=new List<object>{a,b,c};var target=new object();
  CleanupOperation Op()=>new(target,"test",list.ToArray(),new[]{0,2},()=>list.ToArray(),x=>list.Remove(x));
  var p=new CleanupPlan(new[]{Op()},Array.Empty<string>());
  var fresh=new CleanupPlan(new[]{Op()},Array.Empty<string>());
  Check(list.Count==3&&p.Matches(fresh),"Preview no mutation");
  Check(!new CleanupPlan(new[]{Op(),Op()},Array.Empty<string>()).CanApply,"Duplicate target blocked");
  Check(p.Apply(fresh)==2&&list.Count==1&&ReferenceEquals(list[0],b),"Only exact selected entries removed");
  list=new List<object>{a,b,c};p=new CleanupPlan(new[]{Op()},Array.Empty<string>());list.Insert(0,new object());
  fresh=new CleanupPlan(new[]{Op()},Array.Empty<string>());
  Reject(()=>p.Apply(fresh));Check(list.Count==4,"Stale preview no changes");
  list=new List<object>{a,b,c};p=new CleanupPlan(new[]{Op()},new[]{"block"});
  Reject(()=>p.Apply(new CleanupPlan(new[]{Op()},Array.Empty<string>())));Check(list.Count==3,"Blocker no changes");
  var list2=new List<object>{a,b,c};var first=new CleanupOperation(list,"fails",list.ToArray(),new[]{0},()=>list.ToArray(),x=>{list.Remove(x);throw new InvalidOperationException("native callback failed");});
  var second=new CleanupOperation(list2,"later",list2.ToArray(),new[]{0},()=>list2.ToArray(),x=>list2.Remove(x));
  p=new CleanupPlan(new[]{first,second},Array.Empty<string>());
  Reject(()=>p.Apply(p));Check(list.Count==2&&list2.Count==3,"Failure stops subsequent operations (not rollback)");
  var phases=new List<CleanupPhase>();
  CleanupOperation PhaseOp(CleanupPhase phase){
   var entries=new List<object>{new object()};
   return new CleanupOperation(entries,phase.ToString(),entries.ToArray(),new[]{0},
    ()=>entries.ToArray(),x=>{phases.Add(phase);entries.Remove(x);},phase:phase);
  }
  var ordered=Enum.GetValues<CleanupPhase>().Reverse().Select(PhaseOp).ToArray();
  var phased=new CleanupPlan(ordered,Array.Empty<string>());
  Check(phased.Operations.Select(o=>o.Phase).SequenceEqual(Enum.GetValues<CleanupPhase>()),"Effect cleanup phase order");
  Check(phased.Apply(phased)==ordered.Length&&phases.SequenceEqual(Enum.GetValues<CleanupPhase>()),"Queued/current activity before ability, health and static removal");
  var snap=new List<object>{new object()};
  CleanupOperation Snap(CleanupPhase phase)=>new(snap,"phase snapshot",snap.ToArray(),new[]{0},()=>snap.ToArray(),x=>snap.Remove(x),phase:phase);
  var abilityPlan=new CleanupPlan(new[]{Snap(CleanupPhase.Ability)},Array.Empty<string>());
  var badPhase=new CleanupPlan(new[]{Snap(CleanupPhase.StaticContent)},Array.Empty<string>());
  Reject(()=>abilityPlan.Apply(badPhase));Check(snap.Count==1,"Changed phase invalidates preview");
  Console.WriteLine("OK static cleanup safety: own only, prerequisite order, external dependencies, empty/cyclic blocked, stale preview, exact survivors and stop on failure");
 }
}
