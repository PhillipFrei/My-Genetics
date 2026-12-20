using System;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Xml;
using MHGenetics;
internal static class HistoryCodecChecks {
 static void Check(bool value,string label){if(!value)throw new Exception(label);}
 static XmlDocument Doc(string text){var doc=new XmlDocument();doc.LoadXml(text);return doc;}
 [ModuleInitializer]
 internal static void Verify(){
  var original=new GeneticHistory();
  for(int i=0;i<1200;i++)original.Record("P"+i+"/rule","Änderung & + < \" "+i);
  string json=HistoryCodec.Encode(original);
  var restored=HistoryCodec.Decode(json);
  Check(restored.done.SetEquals(original.done)&&restored.log.SequenceEqual(original.log)&&restored.log.Count==1000,"Roundtrip");
  Check(!restored.Eligible("P0/rule",false)&&restored.Eligible("P0/rule",true),"Older processed key");
  original.Record("later/rule","new");
  Check(HistoryCodec.Decode(json).Eligible("later/rule",false),"Return to earlier snapshot");
  var malformed=HistoryCodec.Decode("bad JSON");
  Check(malformed.LoadFailed&&!malformed.Eligible("p/r",true)&&HistoryCodec.Encode(malformed)=="bad JSON","Preserve invalid data");
  Check(HistoryCodec.Decode("{\"Processed\":[],\"Recent\":[]}").LoadFailed,"Missing version");
  Check(HistoryCodec.Encode(new GeneticHistory())==null,"Omit empty data");
  var legacy=Doc("<game><components><li Class='Other.Comp'/><li Class='MHGenetics.GeneticHistory'><mhGeneticsProcessed><li>P/r</li></mhGeneticsProcessed><mhGeneticsLog><li>abc &amp; def</li></mhGeneticsLog></li></components></game>");
  var upgraded=HistoryCodec.ReadAndMigrate(legacy.DocumentElement,null,out var migrated);
  Check(migrated==1&&upgraded.done.SetEquals(new[]{"P/r"})&&upgraded.log.Single()=="abc & def","Legacy migration");
  Check(legacy.SelectNodes("/game/components/li").Count==1&&legacy.SelectSingleNode("/game/components/li").Attributes["Class"].Value=="Other.Comp","Only remove obsolete component");
  var both=Doc("<game><components><li Class='MHGenetics.GeneticHistory, MH_Pawn_Genetics'><mhGeneticsProcessed><li>stale</li></mhGeneticsProcessed></li></components></game>");
  var current=HistoryCodec.ReadAndMigrate(both.DocumentElement,json,out migrated);
  Check(migrated==1&&current.done.SetEquals(restored.done),"Prefer current data");
  var broken=Doc("<game><components><li Class='MHGenetics.GeneticHistory'><mhGeneticsProcessed><bad/></mhGeneticsProcessed></li></components></game>");
  var bad=HistoryCodec.ReadAndMigrate(broken.DocumentElement,null,out migrated);
  Check(bad.LoadFailed&&migrated==1&&HistoryCodec.Encode(bad).Contains("UnreadLegacy"),"Malformed legacy retained as data");
  Console.WriteLine("OK class-independent history, migration, corrupted payloads and rollback");
 }
}
