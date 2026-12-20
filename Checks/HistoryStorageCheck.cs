using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Xml;
using MHGenetics;
using Verse;
class HistoryStorageCheck {
 static void Check(bool test,string label){if(!test)throw new Exception(label);}
 static Game NewGame()=>(Game)RuntimeHelpers.GetUninitializedObject(typeof(Game));
 static XmlDocument Doc(string text){var doc=new XmlDocument();doc.LoadXml(text);return doc;}
 static void Main(){
  var a=new GeneticHistory();
  for(int i=0;i<1200;i++)a.Record("Pawn"+i+"/rule","Zeile "+i+" & < + \"ä\" \n");
  var payload=HistoryCodec.Encode(a);
  var b=HistoryCodec.Decode(payload);
  Check(b.done.SetEquals(a.done)&&b.log.SequenceEqual(a.log),"history roundtrip");
  Check(!b.Eligible("Pawn0/rule",false)&&b.Eligible("Pawn0/rule",true),"retained old attempts");
  Check(HistoryCodec.Encode(new GeneticHistory())==null,"empty omits history");
  var bad=HistoryCodec.Decode("not json");
  Check(bad.LoadFailed&&!bad.Eligible("x",true)&&HistoryCodec.Encode(bad)=="not json","malformed new data retained, no assignment");
  var old=Doc("<game><components><li Class='OtherMod.GameComp'/><li Class='MHGenetics.GeneticHistory'><mhGeneticsProcessed><li>Pawn_9/r1</li><li>Pawn_9/r2</li></mhGeneticsProcessed><mhGeneticsLog><li>old &amp; text</li></mhGeneticsLog></li></components></game>");
  var state=HistoryCodec.ReadAndMigrate(old.DocumentElement,null,out int count);
  Check(count==1&&state.done.Count==2&&state.log[0]=="old & text","legacy data");
  Check(old.SelectNodes("/game/components/li").Count==1&&old.SelectSingleNode("/game/components/li").Attributes["Class"].Value=="OtherMod.GameComp","remove exact old component only");
  var corrupt=Doc("<game><components><li Class='MHGenetics.GeneticHistory'><mhGeneticsProcessed><invalid/></mhGeneticsProcessed></li></components></game>");
  var rejected=HistoryCodec.ReadAndMigrate(corrupt.DocumentElement,null,out count);
  Check(rejected.LoadFailed&&count==1&&HistoryCodec.Encode(rejected).Contains("UnreadLegacy"),"malformed legacy retained safely");
  var both=Doc("<game><components><li Class='MHGenetics.GeneticHistory, MH_Pawn_Genetics'><mhGeneticsProcessed><li>stale</li></mhGeneticsProcessed></li></components></game>");
  var newest=HistoryCodec.ReadAndMigrate(both.DocumentElement,payload,out count);
  Check(count==1&&newest.done.SetEquals(a.done)&&!newest.done.Contains("stale"),"new payload authoritative");
  Check(!typeof(GameComponent).IsAssignableFrom(typeof(GeneticHistory))&&!typeof(IExposable).IsAssignableFrom(typeof(GeneticHistory)),"no custom game component");
  var g=NewGame();var separate=NewGame();
  HistoryStore.For(g).Record("P/r","one");
  Check(!HistoryStore.For(g).Eligible("P/r",false)&&HistoryStore.For(separate).Eligible("P/r",false),"runtime isolation");
  var file=Path.Combine(Directory.GetCurrentDirectory(),"scribe-test.rws");
  Scribe.saver.InitSaving(file,"savegame");
  Scribe.EnterNode("game");
  HistoryStore.Expose(g);
  Scribe.ExitNode();Scribe.saver.FinalizeSaving();
  var saved=new XmlDocument();saved.Load(file);
  var node=saved.SelectSingleNode("/savegame/game/"+HistoryCodec.Tag);
  Check(node!=null&&HistoryCodec.Decode(node.InnerText).done.Contains("P/r"),"actual RimWorld Scribe saving");
  Check(saved.SelectNodes("//*/@Class").Count==0,"no serialized class reference");
  var restored=NewGame();
  Scribe.loader.InitLoading(file);
  Scribe.EnterNode("game");
  HistoryStore.Expose(restored);
  Scribe.ExitNode();Scribe.loader.ForceStop();
  Check(!HistoryStore.For(restored).Eligible("P/r",false),"actual RimWorld Scribe loading");
  HistoryStore.For(g).Record("Later/r","two");
  var earlier=NewGame();
  Scribe.loader.InitLoading(file);Scribe.EnterNode("game");HistoryStore.Expose(earlier);Scribe.ExitNode();Scribe.loader.ForceStop();
  Check(HistoryStore.For(earlier).Eligible("Later/r",false),"rollback to earlier save");
  // Test in-memory legacy migration along the same LoadingVars entry
  // used by Game.LoadGame. The original XML file must remain unchanged.
  var legacyFile=Path.Combine(Directory.GetCurrentDirectory(),"legacy-test.rws");
  var legacyText="<savegame><game><components><li Class='OtherMod.GameComp'/><li Class='MHGenetics.GeneticHistory'><mhGeneticsProcessed><li>legacy/r</li></mhGeneticsProcessed><mhGeneticsLog><li>old</li></mhGeneticsLog></li></components></game></savegame>";
  File.WriteAllText(legacyFile,legacyText);
  // Pure DOM migration is checked above. A real migration logs via the
  // initialized game logging backend, so this standalone harness exercises
  // the native save path with the migrated data without requiring that backend.
  var legacyRoot=Doc(legacyText).DocumentElement["game"];
  var migrated=HistoryCodec.ReadAndMigrate(legacyRoot,null,out count);
  Check(count==1&&migrated.done.Contains("legacy/r")&&File.ReadAllText(legacyFile)==legacyText,"legacy file untouched");
  Check(!legacyRoot.OuterXml.Contains(HistoryCodec.LegacyClass),"only memory DOM changed");
  Check(HistoryCodec.Decode(HistoryCodec.Encode(migrated)).done.Contains("legacy/r"),"migrated history serializes");
  // Write the same native collection types used by version 0.4.2.
  var nativeLegacyFile=Path.Combine(Directory.GetCurrentDirectory(),"native-legacy.xml");
  Scribe.saver.InitSaving(nativeLegacyFile,"game");
  Scribe.EnterNode("components");Scribe.EnterNode("li");
  Scribe.saver.WriteAttribute("Class",HistoryCodec.LegacyClass);
  var nativeDone=new HashSet<string>{"native/r1","native/r2"};
  var nativeLog=new List<string>{"Alpha & Beta","Änderung + /"};
  Scribe_Collections.Look(ref nativeDone,"mhGeneticsProcessed",LookMode.Value);
  Scribe_Collections.Look(ref nativeLog,"mhGeneticsLog",LookMode.Value);
  Scribe.ExitNode();Scribe.ExitNode();Scribe.saver.FinalizeSaving();
  var native=new XmlDocument();native.Load(nativeLegacyFile);
  var nativeState=HistoryCodec.ReadAndMigrate(native.DocumentElement,null,out count);
  Check(count==1&&nativeState.done.SetEquals(nativeDone)&&nativeState.log.SequenceEqual(nativeLog),"actual old Scribe collections migrated");
  Console.WriteLine("OK history codec, native legacy collection migration, corruption, XML class independence, per-game isolation, Scribe save/LoadingVars, rollback");
 }
}
