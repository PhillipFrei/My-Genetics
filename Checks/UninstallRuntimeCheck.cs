using System;
using System.IO;
using System.Runtime.CompilerServices;
using System.Xml;
using MHGenetics;
using Verse;
class UninstallRuntimeCheck{
 static void Check(bool v,string label){if(!v)throw new Exception(label);}
 static Game NewGame()=>(Game)RuntimeHelpers.GetUninitializedObject(typeof(Game));
 static UninstallReport Save(Game g,string path){
  Scribe.saver.InitSaving(path,"savegame");
  Scribe.EnterNode("game");
  // Native Scribe also writes a normal gene def; removal mode must not touch it.
  string gene="Robust";
  Scribe_Values.Look(ref gene,"testGeneDef");
  HistoryStore.Expose(g);
  Scribe.ExitNode();Scribe.saver.FinalizeSaving();
  var doc=new XmlDocument();doc.Load(path);
  Check(doc.SelectSingleNode("/savegame/game/testGeneDef").InnerText=="Robust","Unrelated data unchanged");
  using var input=File.OpenRead(path);
  return UninstallAudit.Scan(input,new DefinitionRegistry(Array.Empty<DefinitionKey>(),Array.Empty<DefinitionDeclaration>()));
 }
 static void Main(string[] args){
  var g=NewGame();var separate=NewGame();
  var original=HistoryStore.For(g);original.Record("P/r","one");
  HistoryStore.For(separate).Record("Other/r","two");
  HistoryStore.OmitOnSave=false;
  Check(!Save(g,"uninstall-state-before.rws").Clean,"Normal save contains history");
  HistoryStore.OmitOnSave=true;
  Check(Save(g,"uninstall-state-prepared.rws").Clean,"Prepared save omits history entirely");
  Check(ReferenceEquals(HistoryStore.For(g),original)&&original.done.Contains("P/r")&&original.log.Count==1,"History retained in memory");
  Check(!HistoryStore.For(separate).Eligible("Other/r",false),"Separate history unaffected");
  HistoryStore.OmitOnSave=false;
  Check(!Save(g,"uninstall-state-cancelled.rws").Clean,"Cancelled save reinstates retained history");
  var restored=NewGame();
  Scribe.loader.InitLoading("uninstall-state-prepared.rws");Scribe.EnterNode("game");HistoryStore.Expose(restored);Scribe.ExitNode();Scribe.loader.ForceStop();
  Check(HistoryStore.For(restored).done.Count==0&&HistoryStore.For(restored).log.Count==0,"Prepared save restores empty history");
  HistoryStore.Reset(g);
  Check(HistoryStore.For(g).done.Count==0&&HistoryStore.For(g).log.Count==0,"Reset current game");
  Check(HistoryStore.For(separate).done.Contains("Other/r"),"Reset does not affect separate saves");
  Check(Save(g,"uninstall-state-reset.rws").Clean,"Reset history omitted");
  var config=new Options{uninstallPrepared=true,enabled=false};
  Scribe.saver.InitSaving("uninstall-options.xml","ModSettings");
  config.ExposeData();Scribe.saver.FinalizeSaving();
  var configXml=new XmlDocument();configXml.Load("uninstall-options.xml");
  Check(configXml.SelectSingleNode("/ModSettings/uninstallPrepared")?.InnerText.Equals("True",StringComparison.OrdinalIgnoreCase)==true,
        "Prepared mode written through actual Options Scribe");
  Console.WriteLine("OK native RimWorld Scribe: normal/prepared/cancelled saves, no unrelated-data changes, reset and loading");
  foreach(string path in args){
   using var input=File.OpenRead(path);var report=UninstallAudit.Scan(input,new DefinitionRegistry(Array.Empty<DefinitionKey>(),Array.Empty<DefinitionDeclaration>()));
   Console.WriteLine(Path.GetFileName(path)+": "+report);
  }
 }
}
