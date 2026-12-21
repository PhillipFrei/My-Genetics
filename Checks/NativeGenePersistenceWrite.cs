using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Xml;
using MHGenetics;
using RimWorld;
using Verse;
class NativeGenePersistenceWrite {
 static T Raw<T>() where T:class=>(T)RuntimeHelpers.GetUninitializedObject(typeof(T));
 static Gene NewGene(string name,int id){
  var d=Raw<GeneDef>();d.defName=name;d.geneClass=typeof(Gene);
  var gene=Raw<Gene>();gene.def=d;gene.loadID=id;return gene;
 }
 static void SetGenes(Pawn_GeneTracker tracker,string field,params Gene[] genes)=>
  typeof(Pawn_GeneTracker).GetField(field,BindingFlags.Instance|BindingFlags.NonPublic).SetValue(tracker,new List<Gene>(genes));
 static void Write(Game game,Pawn_GeneTracker tracker,string path,bool prepared){
  HistoryStore.OmitOnSave=prepared;
  Scribe.saver.InitSaving(path,"savegame");Scribe.EnterNode("game");
  Scribe.EnterNode("genes");tracker.ExposeData();Scribe.ExitNode();
  HistoryStore.Expose(game);
  Scribe.ExitNode();Scribe.saver.FinalizeSaving();
 }
 static void Main(string[] args){
  if(args.Length!=1)throw new Exception("Test output directory required");
  var game=Raw<Game>();HistoryStore.For(game).Record("Pawn_1/rule","retained");
  var tracker=new Pawn_GeneTracker();
  SetGenes(tracker,"endogenes",NewGene("Robust",101),NewGene("DarkVision",102));
  SetGenes(tracker,"xenogenes",NewGene("MoveSpeed_Quick",103));
  Write(game,tracker,Path.Combine(args[0],"normal.rws"),false);
  Write(game,tracker,Path.Combine(args[0],"prepared.rws"),true);
  var before=new XmlDocument();before.Load(Path.Combine(args[0],"normal.rws"));
  var after=new XmlDocument();after.Load(Path.Combine(args[0],"prepared.rws"));
  if(before.SelectSingleNode("/savegame/game/genes").OuterXml!=after.SelectSingleNode("/savegame/game/genes").OuterXml)
   throw new Exception("Native gene tracker XML changed after preparation");
  using(var original=File.OpenRead(Path.Combine(args[0],"normal.rws")))
   if(UninstallAudit.Scan(original,new DefinitionRegistry(Array.Empty<DefinitionKey>(),Array.Empty<DefinitionDeclaration>())).Clean)
    throw new Exception("Normal save unexpectedly lacks history");
  using var f=File.OpenRead(Path.Combine(args[0],"prepared.rws"));
  var report=UninstallAudit.Scan(f,new DefinitionRegistry(Array.Empty<DefinitionKey>(),Array.Empty<DefinitionDeclaration>()));
  if(!report.Clean)throw new Exception("Prepared native serialized fixture still depends on MH");
  Console.WriteLine("OK native Pawn_GeneTracker writes 2 endogenes, 1 xenogene; prepared save omits MH history");
 }
}
