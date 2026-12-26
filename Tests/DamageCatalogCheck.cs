using System;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Xml.Linq;
using MHGenetics;
internal static class DamageCatalogCheck {
 static void Check(bool ok,string msg){if(!ok)throw new Exception(msg);}
 static bool Near(float x,float y)=>Math.Abs(x-y)<0.00001f;
 [ModuleInitializer]
 public static void Verify(){
  var path=AppContext.BaseDirectory;
  while(path!=null&&!Directory.Exists(Path.Combine(path,"MH_Pawn_Genetics")))path=Directory.GetParent(path)?.FullName;
  Check(path!=null,"Missing mod folder");
  var root=Path.Combine(path,"MH_Pawn_Genetics","1.7");
  var genes=XDocument.Load(Path.Combine(root,"Defs","GeneDefs","MH_DamageGenes.xml")).Root.Elements("GeneDef").ToDictionary(e=>(string)e.Element("defName"));
  var de=XDocument.Load(Path.Combine(root,"Languages","German","DefInjected","GeneDef","MH_DamageGenes.xml")).Root;
  Check(genes.Count==27&&genes.Keys.ToHashSet().SetEquals(DamageCatalog.GeneIds),"27 exact damage/stun identities");
  var targets=new[]{new[]{"Flame","Burn"},new[]{"Frostbite"},new[]{"Bomb","BombSuper"},Array.Empty<string>(),new[]{"AcidBurn"},new[]{"EMP"},new[]{"Beam"},new[]{"Cut","Blunt","Crush","Stab","Scratch","Bite","Bullet","Arrow","ArrowHighVelocity","RangedStab","ScratchToxic","ToxicBite","BulletToxic"}};
  for(int i=0;i<8;i++)for(int j=0;j<3;j++){
   var f=DamageCatalog.Families[i];var id=DamageCatalog.Id(f,DamageCatalog.Variants[j]);var g=genes[id];
   Check((int)g.Element("biostatMet")==(f=="Beam"&&j==1?-1:new[]{-1,-2,2}[j]),"Costs "+id);
   Check(g.Element("exclusionTags").Elements().Single().Value=="MH_DamageFamily_"+f,"Family "+id);
   var factors=g.Element("damageFactors")?.Elements().ToArray()??Array.Empty<XElement>();
   Check(factors.Select(e=>e.Name.LocalName).ToHashSet().SetEquals(targets[i])&&factors.All(e=>Near((float)e,DamageCatalog.Multiplier(j))),"Exact native targets "+id);
   if(f=="Fire")Check(Near((float)g.Element("statFactors").Element("Flammability"),DamageCatalog.Multiplier(j)),"Flammability");
   else Check(g.Element("statFactors")==null,"No extra/duplicate stat factors "+id);
  }
  for(int i=0;i<3;i++){var g=genes[DamageCatalog.StunIds[i]];Check((int)g.Element("biostatMet")==-i-1&&g.Element("damageFactors")==null&&g.Element("exclusionTags").Elements().Single().Value=="MH_Stun_Resistance","Stun rank "+i);}
  foreach(var pair in genes){
   var g=pair.Value;Check(g.Element("geneClass")==null&&g.Element("prerequisite")==null&&g.Element("modExtensions")==null&&!(bool)g.Element("canGenerateInGeneSet")&&(float)g.Element("selectionWeight")==0,"Native opt-in gene "+pair.Key);
   Check(de.Element(pair.Key+".label")!=null&&de.Element(pair.Key+".description")!=null&&File.Exists(Path.Combine(root,"Textures",(string)g.Element("iconPath")+".png")),"Presentation "+pair.Key);
  }
  Check(Near(DamageCatalog.ToxicResistance(0,0),.5f)&&Near(DamageCatalog.ToxicResistance(.5f,0),.75f)&&Near(DamageCatalog.ToxicResistance(.5f,1),1f)&&Near(DamageCatalog.ToxicResistance(.5f,2),-1f)&&Near(DamageCatalog.ToxicResistance(1,2),1f)&&Near(DamageCatalog.ToxicResistance(.2f,-1),.2f),"Poison factors preserve independent defenses");
  Check(DamageCatalog.ActiveVariant(true,true,true)==DamageCatalog.Immune&&DamageCatalog.ActiveStunTier(true,true,true)==3,"Defensive selection");
  for(int i=0;i<=3;i++){
   Check(DamageCatalog.StunTicks(600,false,false,i)==new[]{600,300,120,60}[i],"Stage "+i);
   Check(DamageCatalog.StunTicks(600,true,true,i)==new[]{150,75,30,15}[i],"Stage with super genes "+i);
   Check(DamageCatalog.StunTicks(1,true,true,i)==1&&DamageCatalog.StunTicks(0,true,true,i)==0,"Nonzero duration "+i);
  }
  var keys=genes.Keys.Select(id=>new DefinitionKey("Verse.GeneDef",id)).ToArray();
  var registry=new DefinitionRegistry(keys,keys.Select(k=>new DefinitionDeclaration(k,CleanupRoute.GeneTracker)));
  var save=new XDocument(new XElement("savegame",new XElement("game",new XElement("pawn",new XElement("genes",new XElement("endogenes",keys.Select(k=>new XElement("li",new XElement("def",k.DefName)))))))));
  using var stream=new MemoryStream(System.Text.Encoding.UTF8.GetBytes(save.ToString()));
  Check(UninstallAudit.Scan(stream,registry).DefinitionReferences==27,"Own gene save audit");
  Console.WriteLine("OK AP17.2: 24 damage genes + 3 stun stages, precise native damage types, independent toxin/stun math and cleanup");
 }
}
