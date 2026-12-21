using System;
using System.IO;
using System.Xml;
namespace MHGenetics;
public sealed record UninstallReport(int CustomClasses,int HistoryFields,int HeaderEntries,SaveCompatibility Legacy){
 public bool Clean=>CustomClasses==0&&HistoryFields==0;
}
public static class UninstallAudit {
 public static bool IsOwnClass(string value){
  if(string.IsNullOrWhiteSpace(value))return false;
  var parts=value.Split(',');
  if(parts[0].Trim().StartsWith("MHGenetics.",StringComparison.OrdinalIgnoreCase))return true;
  return parts.Length>1&&parts[1].Trim().Equals("MH_Pawn_Genetics",StringComparison.OrdinalIgnoreCase);
 }
 // Read-only, no XML external resource resolution or DTD processing.
 public static UninstallReport Scan(Stream input){
  var doc=new XmlDocument{XmlResolver=null};
  var settings=new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,CloseInput=false};
  using(var reader=XmlReader.Create(input,settings))doc.Load(reader);
  var root=doc.DocumentElement;
  var game=root?["game"];
  if(root?.Name!="savegame"||game==null)throw new FormatException("Not a RimWorld savegame");
  int own=0,header=0;
  foreach(XmlNode n in game.SelectNodes("descendant-or-self::*[@Class]"))
   if(IsOwnClass(n.Attributes["Class"].Value))own++;
  foreach(XmlNode n in root.SelectNodes("meta/modIds/li"))
   if(string.Equals(n.InnerText.Trim(),"mh.pawngenetics",StringComparison.OrdinalIgnoreCase))header++;
  return new UninstallReport(own,game.SelectNodes(".//"+HistoryCodec.Tag).Count,header,CompatibilityPolicy.ScanSave(game));
 }
}
