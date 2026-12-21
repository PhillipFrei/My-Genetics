using System;
using System.Runtime.CompilerServices;
using System.Xml;
using MHGenetics;
internal static class CompatibilityChecks {
 static void Check(bool value,string label){if(!value)throw new Exception(label);}
 [ModuleInitializer]
 internal static void Verify(){
  Check(CompatibilityPolicy.AutoAllowed(false,true,false,true),"New pawn");
  Check(!CompatibilityPolicy.AutoAllowed(true,true,false,true),"Old mod pauses automation");
  Check(!CompatibilityPolicy.AutoAllowed(false,true,true,true),"No automatic changes during load");
  Check(!CompatibilityPolicy.AutoAllowed(false,true,false,false),"No distribution to reused pawns");
  Check(!CompatibilityPolicy.AutoAllowed(false,false,false,true),"Master switch");
  var doc=new XmlDocument();
  doc.LoadXml("<game><world><pawn><genes><endogenes><li Class='HALI_RandomGenetics.ApplyRandomGenes'><def>MH_RandomPawnGenes_3to5</def></li><li Class='Gene'><def>Robust</def></li></endogenes><xenogenes><li Class='HALI_RandomGenetics.ApplyRandomGenes, HALI_RandomGenetics'><def>OtherRandomizer</def></li></xenogenes></genes></pawn></world><customXenotypes><li><genes><li>MH_RandomPawnGenes_3to5</li></genes></li></customXenotypes></game>");
  var original=doc.OuterXml;
  var scan=CompatibilityPolicy.ScanSave(doc.DocumentElement);
  Check(scan.LegacyDefReferences==2&&scan.LegacyPawnGenes==1&&scan.FrameworkClassReferences==2&&scan.HasLegacy,"Categorize references");
  Check(doc.OuterXml==original,"Read-only scan");
  // AP12.11 fixture modeled on observed native genepack locations:
  // old randomizer refs in settlement trader stock and map storage,
  // not in a pawn's endogene or xenogene tracker.
  doc.LoadXml("<game><world><worldObjects><worldObjects><li Class='Settlement'><trader><stock><innerList><li Class='Genepack'><geneSet><genes><li>MH_RandomPawnGenes_3to5</li></genes></geneSet></li></innerList></stock></trader></li></worldObjects></worldObjects></world><maps><li><things><thing Class='Building'><innerContainer><innerList><li Class='Genepack'><geneSet><genes><li>MH_RandomPawnGenes_3to5</li></genes></geneSet></li></innerList></innerContainer></thing></things></li></maps></game>");
  scan=CompatibilityPolicy.ScanSave(doc.DocumentElement);
  Check(scan.LegacyDefReferences==2&&scan.LegacyPawnGenes==0&&scan.FrameworkClassReferences==0&&scan.HasLegacy,"Old references held in trader and stored genepacks must still warn");
  doc.LoadXml("<game><maps><li><pawn><genes><endogenes><li Class='Gene'><def>Robust</def></li></endogenes></genes></pawn></li></maps></game>");
  scan=CompatibilityPolicy.ScanSave(doc.DocumentElement);
  Check(!scan.HasLegacy&&scan.FrameworkClassReferences==0,"Ordinary genes untouched");
  Check(GenePolicy.IsLegacyPlaceholder("MH_RandomPawnGenes_3to5")&&!GenePolicy.IsLegacyPlaceholder("Robust"),"Precise legacy ID");
  Console.WriteLine("OK legacy mode, loading guard, reused pawns and read-only compatibility scan");
 }
}
