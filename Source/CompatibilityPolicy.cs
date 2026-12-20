using System;
using System.Xml;
namespace MHGenetics;
public sealed record SaveCompatibility(int LegacyDefReferences,int LegacyPawnGenes,int FrameworkClassReferences){
 public bool HasLegacy=>LegacyDefReferences>0||LegacyPawnGenes>0;
}
public static class CompatibilityPolicy {
 public const string LegacyPackage="mh.randompawngenetics";
 public const string FrameworkPackage="halicade.randomgeneticsfw";
 public static bool AutoAllowed(bool legacyActive,bool enabled,bool loading,bool newPawn)=>
  !legacyActive&&enabled&&!loading&&newPawn;
 public static bool IsFrameworkClass(string value){
  if(string.IsNullOrEmpty(value))return false;
  var type=value.Split(',')[0].Trim();
  return type.StartsWith("HALI_RandomGenetics.",StringComparison.OrdinalIgnoreCase);
 }
 public static SaveCompatibility ScanSave(XmlNode gameRoot){
  if(gameRoot==null)throw new ArgumentNullException(nameof(gameRoot));
  // A value reference is not necessarily a Pawn gene (e.g. a custom
  // xenotype or a genepack), so keep this count distinct from pawn genes.
  var refs=gameRoot.SelectNodes(".//def[text()='MH_RandomPawnGenes_3to5'] | .//li[text()='MH_RandomPawnGenes_3to5']");
  int legacyPawns=0,framework=0;
  foreach(XmlNode node in gameRoot.SelectNodes(".//endogenes/li | .//xenogenes/li")){
   if(GenePolicy.IsLegacyPlaceholder(node["def"]?.InnerText))legacyPawns++;
   if(IsFrameworkClass(node.Attributes?["Class"]?.Value))framework++;
  }
  return new SaveCompatibility(refs.Count,legacyPawns,framework);
 }
}
