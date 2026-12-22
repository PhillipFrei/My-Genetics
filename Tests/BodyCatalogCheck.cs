using System;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Xml.Linq;
using MHGenetics;
internal static class BodyCatalogCheck {
 static void Check(bool b,string msg){if(!b)throw new Exception(msg);}
 static string Root(){
  foreach(var start in new[]{Directory.GetCurrentDirectory(),AppContext.BaseDirectory})
   for(var d=new DirectoryInfo(start);d!=null;d=d.Parent)
    if(File.Exists(Path.Combine(d.FullName,"MH_Pawn_Genetics","LoadFolders.xml")))return d.FullName;
  throw new Exception("Mod root not found");
 }
 [ModuleInitializer]
 internal static void Verify(){
  string mod=Path.Combine(Root(),"MH_Pawn_Genetics","1.7");
  var defs=XDocument.Load(Path.Combine(mod,"Defs","GeneDefs","MH_BodyGenes.xml")).Root.Elements("GeneDef").ToDictionary(e=>(string)e.Element("defName"));
  var de=XDocument.Load(Path.Combine(mod,"Languages","German","DefInjected","GeneDef","MH_BodyGenes.xml")).Root;
  Check(defs.Count==2&&defs.Keys.ToHashSet().SetEquals(BodyCatalog.GeneIds)&&!CombatCatalog.GeneIds.Any(BodyCatalog.Contains),"Body IDs exact and distinct");
  foreach(var id in BodyCatalog.GeneIds){
   var g=defs[id];
   Check((string)g.Element("bodyType")== (id==BodyCatalog.Huge?"Hulk":"Thin"),"Native body type "+id);
   Check((string)g.Element("endogeneCategory")=="BodyType"&&(string)g.Element("displayCategory")=="Cosmetic_Body"&&g.Element("exclusionTags").Elements().Select(x=>x.Value).SequenceEqual(new[]{"BodyType"}),"Native body exclusion and category");
   Check((int)g.Element("biostatCpx")==0&&(int)g.Element("biostatMet")==0&&(int)g.Element("biostatArc")==0&&!(bool)g.Element("canGenerateInGeneSet")&&(float)g.Element("selectionWeight")==0&&!(bool)g.Element("randomChosen"),"Body cost and generation flags");
   Check(g.Element("geneClass")==null&&g.Element("modExtensions")==null&&g.Element("abilities")==null,"Native class, no external persistent effects");
   Check(!string.IsNullOrWhiteSpace((string)de.Element(id+".label"))&&!string.IsNullOrWhiteSpace((string)de.Element(id+".description")),"Body translation");
   var bytes=File.ReadAllBytes(Path.Combine(mod,"Textures",(string)g.Element("iconPath")+".png"));
   Check(bytes.Take(8).SequenceEqual(new byte[]{137,80,78,71,13,10,26,10}),"Body PNG");
  }
  var h=defs[BodyCatalog.Huge];var s=defs[BodyCatalog.Slender];var factors=h.Element("statFactors").Elements().ToDictionary(x=>x.Name.LocalName,x=>(float)x);
  Check(factors.Count==5&&factors["Mass"]==3&&factors["MeleeDamageFactor"]==1.5f&&factors["MeleeDodgeChance"]==0.75f&&factors["IncomingDamageFactor"]==0.5f&&factors["MaxNutrition"]==2,"Huge native factors");
  Check(h.Element("statOffsets").Elements().Count()==1&&(float)h.Element("statOffsets").Element("CarryingCapacity")==60&&s.Element("statFactors").Elements().Count()==1&&(float)s.Element("statFactors").Element("MeleeDodgeChance")==1.5f&&s.Element("statOffsets").Elements().Count()==1&&(float)s.Element("statOffsets").Element("CarryingCapacity")==30,"Map carry and melee dodge, no mandatory VEF references");
  Check(BodyCatalog.NativeVisualScale==1.6f&&BodyCatalog.CosmeticOffset==0.6f&&BodyCatalog.Carry(35,true,false)==95&&BodyCatalog.Carry(35,false,true)==65&&BodyCatalog.Carry(0,true,false)==0&&BodyCatalog.Carry(35,false,false)==35&&BodyCatalog.Carry(35,true,true)==95,"Native visual and carry math");
  Check(BodyCatalog.Intercept(0.4f,true,false)==0.5f&&Math.Abs(BodyCatalog.Intercept(0.4f,false,true)-0.3f)<1e-6&&BodyCatalog.Intercept(0,false,true)==0&&BodyCatalog.Intercept(0.4f,false,false)==0.4f,"Native interception multiplier preserves neutral/zero chance");
  Check(BodyCatalog.DirectDodgeChance(false,true)==0.25f&&BodyCatalog.DirectDodgeChance(true,false)==0&&BodyCatalog.DirectDodgeChance(false,false)==0,"Slender direct projectile dodge chance");
  Check(Math.Abs(BodyCatalog.FoodFall(0.001f,true)-0.0002f)<1e-8&&BodyCatalog.FoodFall(0.001f,false)==0.001f&&BodyCatalog.FoodFall(0,true)==0,"Slender food fall factor, neutral pawn unchanged");
  var keys=BodyCatalog.GeneIds.Select(id=>new DefinitionKey("Verse.GeneDef",id)).ToArray();
  var registry=new DefinitionRegistry(keys,keys.Select(k=>new DefinitionDeclaration(k,CleanupRoute.GeneTracker)));
  var save=new XDocument(new XElement("savegame",new XElement("game",new XElement("pawn",new XElement("genes",new XElement("endogenes",keys.Select(k=>new XElement("li",new XElement("def",k.DefName)))))))));
  using var stream=new MemoryStream(System.Text.Encoding.UTF8.GetBytes(save.ToString()));
  var audit=UninstallAudit.Scan(stream,registry);Check(!audit.Clean&&audit.DefinitionReferences==2,"Own body genes remain in deinstall audit");
  Console.WriteLine("OK AP15 body definitions, native shape conflicts, exact stats, nonrandom flags, localization, icons, fallback math and save audit");
 }
}
