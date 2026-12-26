using System;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Xml.Linq;
using MHGenetics;
internal static class GroupCatalogCheck {
 static void Check(bool b,string m){if(!b)throw new Exception(m);}
 static bool Near(float a,float b)=>Math.Abs(a-b)<0.00001f;
 [ModuleInitializer]
 public static void Verify(){
  var path=AppContext.BaseDirectory;while(path!=null&&!Directory.Exists(Path.Combine(path,"MH_Pawn_Genetics")))path=Directory.GetParent(path)?.FullName;
  Check(path!=null,"Missing mod");var root=Path.Combine(path,"MH_Pawn_Genetics","1.7");
  var genes=XDocument.Load(Path.Combine(root,"Defs","GeneDefs","MH_GroupGenes.xml")).Root.Elements("GeneDef").ToDictionary(e=>(string)e.Element("defName"));
  var de=XDocument.Load(Path.Combine(root,"Languages","German","DefInjected","GeneDef","MH_GroupGenes.xml")).Root;
  Check(genes.Count==2&&genes.Keys.ToHashSet().SetEquals(GroupCatalog.GeneIds),"2 exact group IDs");
  foreach(var pair in genes){
   var g=pair.Value;Check(g.Element("geneClass")==null&&g.Element("modExtensions")==null&&g.Element("prerequisite")==null&&g.Element("exclusionTags")==null&&g.Element("statFactors")==null&&!(bool)g.Element("canGenerateInGeneSet")&&(float)g.Element("selectionWeight")==0,"Native opt-in, no extra state "+pair.Key);
   Check(de.Element(pair.Key+".label")!=null&&de.Element(pair.Key+".description")!=null&&File.Exists(Path.Combine(root,"Textures",(string)g.Element("iconPath")+".png")),"Presentation");
   Check((int)g.Element("biostatMet")==0,"Reference metabolism");
  }
  Check((int)genes[GroupCatalog.Worker].Element("biostatCpx")==1&&(int)genes[GroupCatalog.Worker].Element("biostatArc")==0,"Worker costs");
  Check((int)genes[GroupCatalog.Eviscerator].Element("biostatCpx")==4&&(int)genes[GroupCatalog.Eviscerator].Element("biostatArc")==2,"Eviscerator costs");
  for(int n=-1;n<=10;n++){
   Check(Near(GroupCatalog.WorkerFactor(n),n<=0?.8f:1f+.1f*Math.Min(n,3)),"Worker "+n);
   Check(Near(GroupCatalog.EvisceratorFactor(n,false),1+.1f*Math.Clamp(n,0,5))&&Near(GroupCatalog.EvisceratorFactor(n,true),1-.1f*Math.Clamp(n,0,5)),"Eviscerator "+n);
  }
  Check(GroupCatalog.InsideRadius(14,0,15)&&!GroupCatalog.InsideRadius(15,0,15)&&GroupCatalog.InsideRadius(10,10,15)&&!GroupCatalog.InsideRadius(11,11,15),"Worker strict radius");
  Check(GroupCatalog.InsideRadius(4,2,4.9f)&&!GroupCatalog.InsideRadius(4,3,4.9f)&&!GroupCatalog.InsideRadius(5,0,4.9f),"Enemy strict radius");
  for(int mask=0;mask<32;mask++){
   bool same=(mask&1)>0,human=(mask&2)>0,dead=(mask&4)>0,self=(mask&8)>0,spawned=(mask&16)>0;
   Check(GroupCatalog.AllyEligible(same,human,dead,self,spawned)==(same&&human&&!dead&&!self&&spawned),"Ally filters "+mask);
   Check(GroupCatalog.EnemyEligible(same,dead,self,spawned)==(same&&!dead&&!self&&spawned),"Enemy filters "+mask);
  }
  Check(GroupCatalog.Fresh(100,159,1,1,true,true,true,true)&&!GroupCatalog.Fresh(100,160,1,1,true,true,true,true)&&!GroupCatalog.Fresh(100,99,1,1,true,true,true,true)&&!GroupCatalog.Fresh(100,101,1,2,true,true,true,true)&&!GroupCatalog.Fresh(100,101,1,1,true,false,true,true),"Cache boundary, map change, reset, gene change");
  Check(Near(GroupCatalog.Factor("WorkSpeedGlobal",true,true,3,5,true),1.3f)&&Near(GroupCatalog.Factor("MeleeHitChance",true,true,3,5,true),1.5f)&&Near(GroupCatalog.Factor("MeleeCooldownFactor",true,true,3,5,true),.5f),"Two independent group mechanics");
  Check(Near(GroupCatalog.Factor("WorkSpeedGlobal",true,true,0,5,false),1)&&Near(GroupCatalog.Factor("MoveSpeed",true,true,3,5,true),1)&&Near(GroupCatalog.Factor("MeleeHitChance",true,false,3,5,true),1),"No unrelated, inactive, offmap effect");
  var keys=genes.Keys.Select(id=>new DefinitionKey("Verse.GeneDef",id)).ToArray();
  var registry=new DefinitionRegistry(keys,keys.Select(k=>new DefinitionDeclaration(k,CleanupRoute.GeneTracker)));
  var save=new XDocument(new XElement("savegame",new XElement("game",new XElement("pawn",new XElement("genes",new XElement("endogenes",keys.Select(k=>new XElement("li",new XElement("def",k.DefName)))))))));
  using var stream=new MemoryStream(System.Text.Encoding.UTF8.GetBytes(save.ToString()));
  Check(UninstallAudit.Scan(stream,registry).DefinitionReferences==2,"Group save audit");
  Console.WriteLine("OK AP17.3b 2 native groups, exact stages, radius, candidate filtering, runtime cache policy, cleanup");
 }
}
