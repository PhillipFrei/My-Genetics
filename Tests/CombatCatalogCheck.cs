using System;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Xml.Linq;
using MHGenetics;
internal static class CombatCatalogCheck {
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
  var xml=XDocument.Load(Path.Combine(mod,"Defs","GeneDefs","MH_CombatGenes.xml"));
  var de=XDocument.Load(Path.Combine(mod,"Languages","German","DefInjected","GeneDef","MH_CombatGenes.xml"));
  var defs=xml.Root.Elements("GeneDef").ToDictionary(e=>(string)e.Element("defName"));
  Check(xml.Root.Name=="Defs"&&xml.Root.Elements().Count()==18&&defs.Count==18&&CombatCatalog.GeneIds.Count==18&&defs.Keys.ToHashSet().SetEquals(CombatCatalog.GeneIds),"18 distinct, explicitly registered gene definitions");
  var expected=new[]{
   (Key:"MeleeDamage", Stat:"MeleeDamageFactor", Factor:true, Values:new double[]{2,3,5}, Met:new int[]{-4,-6,-8}),
   (Key:"MeleeSpeed", Stat:"MeleeCooldownFactor", Factor:true, Values:new double[]{0.75,0.5,0.2}, Met:new int[]{-2,-3,-5}),
   (Key:"MeleeAccuracy", Stat:"MeleeHitChance", Factor:false, Values:new double[]{4,8,20}, Met:new int[]{-2,-4,-6}),
   (Key:"RangedAccuracy", Stat:"ShootingAccuracyPawn", Factor:false, Values:new double[]{5,10,25}, Met:new int[]{-2,-4,-6}),
   (Key:"RangedSpeed", Stat:"RangedCooldownFactor", Factor:true, Values:new double[]{0.75,0.5,0.2}, Met:new int[]{-2,-4,-6}),
   (Key:"AimSpeed", Stat:"AimingDelayFactor", Factor:true, Values:new double[]{0.75,0.5,0.2}, Met:new int[]{-2,-4,-6})
  };
  string[] allowed={"defName","label","description","iconPath","displayCategory","displayOrderInCategory","biostatCpx","biostatMet","biostatArc","selectionWeight","canGenerateInGeneSet","exclusionTags","statFactors","statOffsets"};
  var tags=new System.Collections.Generic.HashSet<string>();
  foreach(var family in expected){
   var tag="MH_Combat_"+family.Key;
   Check(tags.Add(tag),"Distinct family tag");
   for(int i=1;i<=3;i++){
    var id=tag+"_"+i;
    var def=defs[id];
    Check(def.Elements().All(x=>allowed.Contains(x.Name.LocalName))&&def.Elements().Select(x=>x.Name).Distinct().Count()==def.Elements().Count(),id+": only native stat/metadata fields");
    Check(def.Element("exclusionTags").Elements("li").Select(x=>x.Value).SequenceEqual(new[]{tag}),id+": exact same-family exclusion");
    var stat=def.Element(family.Factor?"statFactors":"statOffsets");
    Check(stat!=null&&stat.Elements().Count()==1&&stat.Element(family.Stat)!=null&&Math.Abs(double.Parse(stat.Element(family.Stat).Value,CultureInfo.InvariantCulture)-family.Values[i-1])<1e-6,id+": exact stat, value and stat type");
    Check(def.Element(family.Factor?"statOffsets":"statFactors")==null,id+": no additional stat");
    Check((int)def.Element("biostatCpx")==i&&(int)def.Element("biostatMet")==family.Met[i-1]&&(int)def.Element("biostatArc")==0,id+": costs");
    Check((float)def.Element("selectionWeight")==0&&!(bool)def.Element("canGenerateInGeneSet"),id+": never enter uncontrolled native random gene sets");
    Check((string)def.Element("displayCategory")=="Violence"&&def.Element("label").Value.Length>0&&def.Element("description").Value.Length>0,id+": valid presentation");
    Check(!string.IsNullOrWhiteSpace((string)de.Root.Element(id+".label"))&&!string.IsNullOrWhiteSpace((string)de.Root.Element(id+".description")),id+": German translation");
    var icon=Path.Combine(mod,"Textures",def.Element("iconPath").Value+".png");
    var bytes=File.ReadAllBytes(icon);
    Check(bytes.Take(8).SequenceEqual(new byte[]{137,80,78,71,13,10,26,10}),id+": standalone PNG asset");
   }
  }
  Check(de.Root.Elements().Count()==36,"Complete translation pairs");
  // The disabled catalog retains its identities for the uninstall audit.
  var keys=CombatCatalog.GeneIds.Select(id=>new DefinitionKey("Verse.GeneDef",id)).ToArray();
  var registry=new DefinitionRegistry(keys,keys.Select(k=>new DefinitionDeclaration(k,CleanupRoute.GeneTracker)));
  var save=new XDocument(new XElement("savegame",new XElement("game",new XElement("pawn",new XElement("genes",new XElement("endogenes",keys.Select(k=>new XElement("li",new XElement("def",k.DefName)))))))));
  using var stream=new MemoryStream(System.Text.Encoding.UTF8.GetBytes(save.ToString()));
  var audit=UninstallAudit.Scan(stream,registry);
  Check(!audit.Clean&&audit.RegistryReady&&audit.DefinitionReferences==18,"All combat genes remain visible to the uninstall audit when distribution is off");
  Console.WriteLine("OK AP14: all 18 native combat genes, exact values, costs, nonrandom flags, conflict tags, registration, translations and PNG assets");
 }
}
