using System;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Xml.Linq;
using MHGenetics;
internal static class SuperCatalogCheck {
 static void Check(bool ok,string msg){if(!ok)throw new Exception(msg);}
 [ModuleInitializer]
 public static void Verify(){
  var path=AppContext.BaseDirectory;
  while(path!=null&&!Directory.Exists(Path.Combine(path,"MH_Pawn_Genetics")))path=Directory.GetParent(path)?.FullName;
  Check(path!=null,"Missing mod folder");
  var root=Path.Combine(path,"MH_Pawn_Genetics","1.7");
  var genes=XDocument.Load(Path.Combine(root,"Defs","GeneDefs","MH_SuperGenes.xml")).Root.Elements("GeneDef").ToDictionary(e=>(string)e.Element("defName"));
  var de=XDocument.Load(Path.Combine(root,"Languages","German","DefInjected","GeneDef","MH_SuperGenes.xml")).Root;
  Check(genes.Count==22&&genes.Keys.ToHashSet().SetEquals(SuperCatalog.GeneIds)&&de.Elements().Count()==44,"22 own genes and translations");
  int[] met={-6,-5,-2,-4,-4,-4,-5,-4};
  for(int i=0;i<8;i++){
   var f=SuperCatalog.Families[i];var s=genes["MH_Super_"+f];var u=genes["MH_Unsuper_"+f];
   Check((int)s.Element("biostatMet")==met[i]&&(int)u.Element("biostatMet")==6,"Family costs "+f);
   var tag="MH_SuperFamily_"+f;
   Check(s.Element("exclusionTags").Elements().Any(x=>x.Value==tag)&&u.Element("exclusionTags").Elements().Single().Value==tag,"Family exclusion "+f);
   Check(genes.Values.Except(new[]{s,u}).All(x=>x.Element("exclusionTags")?.Elements().Any(t=>t.Value==tag)!=true),"Cross-family combination "+f);
  }
  for(int i=0;i<6;i++){
   var g=genes[SuperCatalog.ReserveIds[i]];
   Check((int)g.Element("biostatMet")==SuperCatalog.ReserveValues[i]&&(int)g.Element("biostatCpx")==Math.Min(SuperCatalog.ReserveValues[i],25)&&(int)g.Element("biostatArc")==(i==5?5:0)&&g.Element("exclusionTags")==null,"Reserve stack "+i);
  }
  foreach(var pair in genes){
   var g=pair.Value;Check(g.Element("geneClass")==null&&g.Element("prerequisite")==null&&g.Element("modExtensions")==null&&!(bool)g.Element("canGenerateInGeneSet")&&(float)g.Element("selectionWeight")==0,"Native opt-in gene "+pair.Key);
   Check(de.Element(pair.Key+".label")!=null&&de.Element(pair.Key+".description")!=null&&File.Exists(Path.Combine(root,"Textures",(string)g.Element("iconPath")+".png")),"Presentation "+pair.Key);
  }
  Check((float)genes[SuperCatalog.Strength].Element("statFactors").Element("MeleeDamageFactor")==7&&(float)genes[SuperCatalog.Strength].Element("statFactors").Element("CarryingCapacity")==20,"Original strength stats");
  Check(SuperCatalog.CaravanCapacity(100,true,false)==2000&&SuperCatalog.CaravanCapacity(100,false,true)==75&&SuperCatalog.CaravanCapacity(10,false,true)==0&&SuperCatalog.CaravanCapacity(0,true,false)==0,"Caravan fallback");
  Check(SuperCatalog.FertilityAgeFactor(14)==0&&SuperCatalog.FertilityAgeFactor(17)==.5f&&SuperCatalog.FertilityAgeFactor(20)==1&&SuperCatalog.FertilityAgeFactor(80)==1,"Fertility age curve");
  Check(SuperCatalog.StunTicks(600,true,true)==150&&SuperCatalog.StunTicks(600,true,false)==300&&SuperCatalog.StunTicks(600,false,false)==600&&SuperCatalog.StunTicks(1,true,true)==1,"Native stun duration math");
  Console.WriteLine("OK AP17.1: 16 Super/Unsuper, 6 reserve genes, conflict groups, costs, native identities, translations and fallback functions");
 }
}
