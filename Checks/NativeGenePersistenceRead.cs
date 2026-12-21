using System;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using RimWorld;
using Verse;
class NativeGenePersistenceRead {
 static void Check(bool v,string label){if(!v)throw new Exception(label);}
 static void Main(string[] args){
  Check(args.Length==1,"Prepared fixture required");
  Check(!File.Exists(Path.Combine(AppContext.BaseDirectory,"MH_Pawn_Genetics.dll")),"MH assembly must be absent");
  // Native definitions with representative names, not an initialized game database.
  foreach(var name in new[]{"Robust","DarkVision","MoveSpeed_Quick"}){
   var d=(GeneDef)RuntimeHelpers.GetUninitializedObject(typeof(GeneDef));d.defName=name;d.geneClass=typeof(Gene);
   DefDatabase<GeneDef>.Add(d);
  }
  var tracker=new Pawn_GeneTracker();
  Scribe.loader.InitLoading(args[0]);Scribe.EnterNode("game");Scribe.EnterNode("genes");tracker.ExposeData();
  Scribe.ExitNode();Scribe.ExitNode();Scribe.loader.ForceStop();
  Check(tracker.Endogenes.Select(g=>g.def.defName).SequenceEqual(new[]{"Robust","DarkVision"}),"Native endogenes preserved");
  Check(tracker.Xenogenes.Select(g=>g.def.defName).SequenceEqual(new[]{"MoveSpeed_Quick"}),"Native xenogenes preserved");
  Check(tracker.Endogenes.Select(g=>g.loadID).SequenceEqual(new[]{101,102})&&tracker.Xenogenes.Single().loadID==103,"Native IDs preserved");
  Check(!AppDomain.CurrentDomain.GetAssemblies().Any(a=>a.GetName().Name=="MH_Pawn_Genetics"),"MH assembly not loaded");
  Console.WriteLine("OK native LoadingVars: 2 endogenes and 1 xenogene with unchanged IDs, in process without MH assembly");
 }
}
