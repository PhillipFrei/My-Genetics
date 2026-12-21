using System;
using System.IO;
using System.Text;
using System.Runtime.CompilerServices;
using System.Xml;
using MHGenetics;
internal static class UninstallAuditChecks{
 static void Check(bool v,string label){if(!v)throw new Exception(label);}
 static UninstallReport Scan(string xml){
  using var stream=new MemoryStream(Encoding.UTF8.GetBytes(xml));
  var result=UninstallAudit.Scan(stream,new DefinitionRegistry(Array.Empty<DefinitionKey>(),Array.Empty<DefinitionDeclaration>()));
  Check(stream.CanRead,"Input stays open");return result;
 }
 [ModuleInitializer]
 internal static void Verify(){
  var prefix="<savegame><meta><modIds><li>mh.pawngenetics</li></modIds></meta><game>";
  var pawn="<pawn><genes><endogenes><li Class='OtherMod.Gene'><def>Robust</def></li></endogenes></genes></pawn>";
  var clean=Scan(prefix+pawn+"</game></savegame>");
  Check(clean.Clean&&clean.HeaderEntries==1&&!clean.Legacy.HasLegacy,"Header and other gene do not prevent clean result");
  var dirty=Scan(prefix+pawn+"<components><li Class='MHGenetics.GeneticHistory'/><li Class='Other.Space.Type, MH_Pawn_Genetics, Version=0.4.2.0'/></components><mhPawnGeneticsHistoryV1>data</mhPawnGeneticsHistoryV1></game></savegame>");
  Check(!dirty.Clean&&dirty.CustomClasses==2&&dirty.HistoryFields==1,"Detect current history and both class formats");
  var legacy=Scan(prefix+"<pawn><genes><endogenes><li Class='HALI_RandomGenetics.Gene'><def>MH_RandomPawnGenes_3to5</def></li></endogenes></genes></pawn></game></savegame>");
  Check(legacy.Clean&&legacy.Legacy.HasLegacy&&legacy.Legacy.FrameworkClassReferences==1,"Keep old mod risks separate");
  try{Scan("<savegame/>");throw new Exception("Invalid save accepted");}catch(FormatException){}
  try{Scan("<!DOCTYPE savegame [<!ENTITY x SYSTEM 'file:///nonexistent'>]><savegame><game>&x;</game></savegame>");throw new Exception("DTD accepted");}catch(XmlException){}
  Console.WriteLine("OK uninstall audit: classes, history, header separation, legacy, invalid XML and DTD rejection");
 }
}
