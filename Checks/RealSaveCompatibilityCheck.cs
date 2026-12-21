using System;
using System.IO;
using System.Security.Cryptography;
using System.Xml;
using System.Linq;
using MHGenetics;
// AP12.11 diagnostic specifically for 0.4.10 (empty own-def manifest).
// Do not use this empty fixture registry to certify a later expanded catalog.
class RealSaveCompatibilityCheck {
 static string Hash(string path){using var stream=File.OpenRead(path);return Convert.ToHexString(SHA256.HashData(stream));}
 static void Main(string[] args){
  if(args.Length==0)throw new ArgumentException("Supply read-only save paths");
  var registry=new DefinitionRegistry(Array.Empty<DefinitionKey>(),Array.Empty<DefinitionDeclaration>());
  bool failed=false;
  Console.WriteLine("File\tEndogenes\tXenogenes\tMH header\tMH classes\tMH history\tMH deps\tLegacy header\tLegacy refs\tLegacy pawn genes\tFramework header\tFramework classes\tUnchanged");
  foreach(string path in args){
   try{
    string before=Hash(path);var info=new FileInfo(path);var write=info.LastWriteTimeUtc;var length=info.Length;
    UninstallReport report;using(var input=File.OpenRead(path))report=UninstallAudit.Scan(input,registry);
    var doc=new XmlDocument{XmlResolver=null};
    using(var reader=XmlReader.Create(path,new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null}))doc.Load(reader);
    var game=doc.DocumentElement["game"];
    var ids=doc.SelectNodes("/savegame/meta/modIds/li").Cast<XmlNode>().Select(n=>n.InnerText.Trim()).ToHashSet(StringComparer.OrdinalIgnoreCase);
    info.Refresh();bool unchanged=info.Length==length&&info.LastWriteTimeUtc==write&&before==Hash(path);
    Console.WriteLine(string.Join("\t",Path.GetFileName(path),game.SelectNodes(".//endogenes/li[def]").Count,game.SelectNodes(".//xenogenes/li[def]").Count,
     report.HeaderEntries,report.CustomClasses,report.HistoryFields,report.DefinitionReferences+report.Dependencies.Count(DependencySource.ObjectReference),
     ids.Contains(CompatibilityPolicy.LegacyPackage),report.Legacy.LegacyDefReferences,report.Legacy.LegacyPawnGenes,
     ids.Contains(CompatibilityPolicy.FrameworkPackage),report.Legacy.FrameworkClassReferences,unchanged));
    if(!unchanged)failed=true;
   }catch(Exception e){Console.Error.WriteLine(Path.GetFileName(path)+": "+e.Message);failed=true;}
  }
  if(failed)Environment.ExitCode=1;
 }
}
