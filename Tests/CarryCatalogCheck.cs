using System;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Xml.Linq;
using MHGenetics;
internal static class CarryCatalogCheck {
 static void Check(bool b,string msg){if(!b)throw new Exception(msg);}
 static string Root(){
  foreach(var start in new[]{Directory.GetCurrentDirectory(),AppContext.BaseDirectory})
   for(var d=new DirectoryInfo(start);d!=null;d=d.Parent)
    if(File.Exists(Path.Combine(d.FullName,"MH_Pawn_Genetics","LoadFolders.xml")))return d.FullName;
  throw new Exception("Mod root not found");
 }
 [ModuleInitializer]
 internal static void Verify(){
  var mod=Path.Combine(Root(),"MH_Pawn_Genetics","1.7");
  var defs=XDocument.Load(Path.Combine(mod,"Defs","GeneDefs","MH_CarryGenes.xml")).Root.Elements("GeneDef").ToDictionary(e=>(string)e.Element("defName"));
  var de=XDocument.Load(Path.Combine(mod,"Languages","German","DefInjected","GeneDef","MH_CarryGenes.xml")).Root;
  Check(defs.Count==3&&defs.Keys.ToHashSet().SetEquals(CarryCatalog.GeneIds)&&!CombatCatalog.GeneIds.Any(CarryCatalog.Contains)&&!BodyCatalog.GeneIds.Any(CarryCatalog.Contains),"Exactly three uniquely identified carry tiers");
  for(int i=1;i<=3;i++){
   var id=CarryCatalog.GeneIds[i-1];var g=defs[id];
   Check((string)g.Element("displayCategory")=="Movement"&&g.Element("exclusionTags").Elements().Select(x=>x.Value).SequenceEqual(new[]{CarryCatalog.ExclusionTag}),"Carry-only exclusion group");
   Check((int)g.Element("biostatCpx")==i&&(int)g.Element("biostatMet")==-2*i&&(int)g.Element("biostatArc")==0&&!(bool)g.Element("canGenerateInGeneSet")&&(float)g.Element("selectionWeight")==0,"Provisional costs and no uncontrolled generation");
   Check(g.Element("geneClass")==null&&g.Element("modExtensions")==null&&g.Element("abilities")==null&&g.Element("bodyType")==null&&g.Element("statFactors")==null,"Native stat-only gene, no body conflict or persistent custom effect");
   Check(g.Element("statOffsets").Elements().Count()==1&&(float)g.Element("statOffsets").Element("CarryingCapacity")==125*i&&CarryCatalog.Bonus(i)==125*i,"Exact map and caravan bonus");
   Check(!string.IsNullOrWhiteSpace((string)de.Element(id+".label"))&&!string.IsNullOrWhiteSpace((string)de.Element(id+".description")),"German text "+id);
   Check(File.ReadAllBytes(Path.Combine(mod,"Textures",(string)g.Element("iconPath")+".png")).Take(8).SequenceEqual(new byte[]{137,80,78,71,13,10,26,10}),"Carry PNG");
  }
  Check(CarryCatalog.ActiveTier(true,true,true)==3&&CarryCatalog.ActiveTier(true,true,false)==2&&CarryCatalog.ActiveTier(true,false,false)==1&&CarryCatalog.ActiveTier(false,false,false)==0,"Only one tier, deterministic defensive selection");
  Check(CarryCatalog.Capacity(35,false,false,0)==35&&CarryCatalog.Capacity(35,false,false,1)==160&&CarryCatalog.Capacity(35,false,false,2)==285&&CarryCatalog.Capacity(35,false,false,3)==410,"All independent caravan tiers");
  Check(CarryCatalog.Capacity(35,true,false,3)==470&&CarryCatalog.Capacity(35,false,true,3)==440&&CarryCatalog.Capacity(35,true,false,0)==95&&CarryCatalog.Capacity(35,false,true,0)==65,"Body bonus stacks once with carry tier, existing body bonuses unchanged");
  Check(CarryCatalog.Capacity(0,true,false,3)==0&&CarryCatalog.Capacity(0,false,true,3)==0&&CarryCatalog.Capacity(35,true,true,3)==470,"Do not grant noncarriers capacity; defensive exclusive bodies");
  var keys=CarryCatalog.GeneIds.Select(id=>new DefinitionKey("Verse.GeneDef",id)).ToArray();
  var registry=new DefinitionRegistry(keys,keys.Select(k=>new DefinitionDeclaration(k,CleanupRoute.GeneTracker)));
  var save=new XDocument(new XElement("savegame",new XElement("game",new XElement("pawn",new XElement("genes",new XElement("endogenes",keys.Select(k=>new XElement("li",new XElement("def",k.DefName)))))))));
  using var stream=new MemoryStream(System.Text.Encoding.UTF8.GetBytes(save.ToString()));var audit=UninstallAudit.Scan(stream,registry);
  Check(!audit.Clean&&audit.DefinitionReferences==3,"All carry IDs visible to uninstall audit");
  Console.WriteLine("OK AP16 three exclusive carry tiers, exact offsets and costs, translations, PNGs, combined body and carry math, save audit");
 }
}
