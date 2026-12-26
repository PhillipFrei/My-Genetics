using System;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Xml.Linq;
using MHGenetics;
internal static class ConditionalCatalogCheck {
 static void Check(bool b,string msg){if(!b)throw new Exception(msg);}
 static bool Near(float x,float y)=>Math.Abs(x-y)<0.00001f;
 [ModuleInitializer]
 public static void Verify(){
  var path=AppContext.BaseDirectory;while(path!=null&&!Directory.Exists(Path.Combine(path,"MH_Pawn_Genetics")))path=Directory.GetParent(path)?.FullName;
  Check(path!=null,"Missing mod folder");var root=Path.Combine(path,"MH_Pawn_Genetics","1.7");
  var genes=XDocument.Load(Path.Combine(root,"Defs","GeneDefs","MH_ConditionalGenes.xml")).Root.Elements("GeneDef").ToDictionary(e=>(string)e.Element("defName"));
  var de=XDocument.Load(Path.Combine(root,"Languages","German","DefInjected","GeneDef","MH_ConditionalGenes.xml")).Root;
  Check(genes.Count==5&&genes.Keys.ToHashSet().SetEquals(ConditionalCatalog.GeneIds),"Five exact conditional identities");
  foreach(var pair in genes){
   var g=pair.Value;Check(g.Element("geneClass")==null&&g.Element("modExtensions")==null&&g.Element("prerequisite")==null&&!(bool)g.Element("canGenerateInGeneSet")&&(float)g.Element("selectionWeight")==0,"Native opt-in gene "+pair.Key);
   Check(de.Element(pair.Key+".label")!=null&&de.Element(pair.Key+".description")!=null&&File.Exists(Path.Combine(root,"Textures",(string)g.Element("iconPath")+".png")),"Presentation "+pair.Key);
   var tags=g.Element("exclusionTags")?.Elements().Select(e=>e.Value).ToArray()??Array.Empty<string>();
   Check(tags.SequenceEqual(pair.Key==ConditionalCatalog.Sun||pair.Key==ConditionalCatalog.Moon?new[]{ConditionalCatalog.CelestialTag}:Array.Empty<string>()),"Conflict scope "+pair.Key);
  }
  var armor=genes[ConditionalCatalog.Apparel].Element("statOffsets").Elements().ToArray();
  Check(armor.Select(x=>x.Name.LocalName).ToHashSet().SetEquals(new[]{"ArmorRating_Sharp","ArmorRating_Blunt","ArmorRating_Heat"})&&armor.All(x=>Near((float)x,ConditionalCatalog.BodyArmor)),"Natural armor");
  var weapon=genes[ConditionalCatalog.Weapon].Element("statFactors");
  Check(Near((float)weapon.Element("MeleeDamageFactor"),ConditionalCatalog.WeaponDamage)&&Near((float)weapon.Element("MeleeCooldownFactor"),ConditionalCatalog.WeaponCooldown),"Weaponless stats");
  Check((int)genes[ConditionalCatalog.Weapon].Element("biostatMet")==4&&(int)genes[ConditionalCatalog.Apparel].Element("biostatMet")==6,"Reference equipment metabolism");
  for(int h=0;h<24;h++){
   bool day=h>=6&&h<18;float t=h/24f;
   Check(Near(ConditionalCatalog.CelestialFactor(true,false,t),day?1.5f:.75f)&&Near(ConditionalCatalog.CelestialFactor(false,true,t),day?.75f:1.5f),"Hour "+h);
  }
  Check(Near(ConditionalCatalog.CelestialFactor(true,false,null),1)&&Near(ConditionalCatalog.CelestialFactor(true,true,.5f),1)&&Near(ConditionalCatalog.CelestialFactor(false,true,float.NaN),1),"No invalid world effects");
  Check(Near(ConditionalCatalog.PainFactor(true,0),1)&&Near(ConditionalCatalog.PainFactor(true,.5f),1.5f)&&Near(ConditionalCatalog.PainFactor(true,1),2)&&Near(ConditionalCatalog.PainFactor(false,1),1),"Pain curve");
  float f=ConditionalCatalog.Performance(true,false,.5f,true,.5f);Check(Near(f,2.25f),"Multiplicative pain and sun");
  foreach(var stat in ConditionalCatalog.PerformanceStats)Check(Near(ConditionalCatalog.ScaleStat(2,stat,f),ConditionalCatalog.IsCooldown(stat)?2/f:2*f),"Stat "+stat);
  Check(Near(ConditionalCatalog.ScaleStat(2,"ToxicResistance",f),2)&&Near(ConditionalCatalog.ScaleStat(0,"MoveSpeed",f),0),"No unrelated effect and no resurrection");
  Check(ConditionalCatalog.ScaleProjectile(10,1.5f)==15&&ConditionalCatalog.ScaleProjectile(10,.75f)==8&&ConditionalCatalog.ScaleProjectile(0,3)==0&&ConditionalCatalog.ScaleProjectile(int.MaxValue,3)==int.MaxValue,"Projectile rounding and limits");
  Check(ConditionalCatalog.QualityLevel(2,1.5f)==3&&ConditionalCatalog.QualityLevel(2,.75f)==1&&ConditionalCatalog.QualityLevel(5,3)==6&&ConditionalCatalog.QualityLevel(0,.75f)==0&&ConditionalCatalog.QualityLevel(2,1.25f)==2,"Native quality rank boundaries");
  for(int mask=0;mask<16;mask++){
   bool a=(mask&1)>0,w=(mask&2)>0,ap=(mask&4)>0,we=(mask&8)>0;
   Check(ConditionalCatalog.BlocksEquipment(a,w,ap,we)==(a&&ap||w&&we),"Restrictions "+mask);
  }
  var keys=genes.Keys.Select(id=>new DefinitionKey("Verse.GeneDef",id)).ToArray();
  var registry=new DefinitionRegistry(keys,keys.Select(k=>new DefinitionDeclaration(k,CleanupRoute.GeneTracker)));
  var save=new XDocument(new XElement("savegame",new XElement("game",new XElement("pawn",new XElement("genes",new XElement("endogenes",keys.Select(k=>new XElement("li",new XElement("def",k.DefName)))))))));
  using var stream=new MemoryStream(System.Text.Encoding.UTF8.GetBytes(save.ToString()));
  Check(UninstallAudit.Scan(stream,registry).DefinitionReferences==5,"Own gene save audit");
  Console.WriteLine("OK AP17.3a time/pain factors, gear restrictions, native XML, ownership and cleanup");
 }
}
