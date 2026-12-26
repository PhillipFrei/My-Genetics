using System;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Xml.Linq;
using MHGenetics;
internal static class PowerCatalogCheck {
 static void Check(bool b,string msg){if(!b)throw new Exception(msg);}
 [ModuleInitializer]
 public static void Verify(){
  var path=AppContext.BaseDirectory;while(path!=null&&!Directory.Exists(Path.Combine(path,"MH_Pawn_Genetics")))path=Directory.GetParent(path)?.FullName;
  Check(path!=null,"Missing mod");var root=Path.Combine(path,"MH_Pawn_Genetics","1.7");
  var genes=XDocument.Load(Path.Combine(root,"Defs/GeneDefs/MH_PowerGenes.xml")).Root.Elements("GeneDef").ToDictionary(e=>(string)e.Element("defName"));
  var ab=XDocument.Load(Path.Combine(root,"Defs/AbilityDefs/MH_PowerAbilities.xml")).Root.Elements("AbilityDef").ToDictionary(e=>(string)e.Element("defName"));
  var h=XDocument.Load(Path.Combine(root,"Defs/HediffDefs/MH_PowerHediffs.xml")).Root.Elements("HediffDef").Single();
  var de=XDocument.Load(Path.Combine(root,"Languages/German/DefInjected/GeneDef/MH_PowerGenes.xml")).Root;
  Check(genes.Keys.ToHashSet().SetEquals(PowerCatalog.GeneIds)&&ab.Keys.ToHashSet().SetEquals(PowerCatalog.AbilityIds),"Exact stable IDs");
  var met=new[]{-1,-2,-1,-1,-3,-3,-5,-7};
  for(int i=0;i<met.Length;i++){
   var g=genes[PowerCatalog.GeneIds[i]]; var id=PowerCatalog.GeneIds[i];
   Check((int)g.Element("biostatMet")==met[i]&&g.Element("geneClass")==null&&g.Element("modExtensions")==null&&!(bool)g.Element("canGenerateInGeneSet")&&(float)g.Element("selectionWeight")==0,"Native opt-in cost "+id);
   Check((string)g.Element("abilities")?.Element("li")==PowerCatalog.AbilityFor(id),"Native grant "+id);
   Check(de.Element(id+".label")!=null&&de.Element(id+".description")!=null&&File.Exists(Path.Combine(root,"Textures",(string)g.Element("iconPath")+".png")),"Presentation "+id);
  }
  Check((string)genes[PowerCatalog.Teleport].Element("prerequisite")==PowerCatalog.Blink&&genes.Where(p=>p.Key==PowerCatalog.Gate||p.Key==PowerCatalog.Rift).All(p=>(string)p.Value.Element("prerequisite")==PowerCatalog.Blink)&&genes.Where(p=>p.Key!=PowerCatalog.Teleport&&p.Key!=PowerCatalog.Gate&&p.Key!=PowerCatalog.Rift).All(p=>p.Value.Element("prerequisite")==null),"No archetypes; only Blink prerequisite");
  Check((float)genes[PowerCatalog.Flight].Element("statFactors").Element("MoveSpeed")==1.5f,"Local flight speed");
  Check((int)ab[PowerCatalog.StunAbility].Element("statBases").Element("Ability_Duration")==10&&(int)ab[PowerCatalog.StunAbility].Element("cooldownTicksRange")==2500,"10 seconds, game hour");
  Check((int)ab[PowerCatalog.AttractionAbility].Element("statBases").Element("Ability_Duration")==15&&(int)ab[PowerCatalog.AttractionAbility].Element("statBases").Element("Ability_EffectRadius")==10,"Attraction duration and radius");
  Check((string)ab[PowerCatalog.BlinkAbility].Element("comps").Element("li").Element("randomRange")=="20~30"&&(int)ab[PowerCatalog.TeleportAbility].Element("comps").Element("li").Element("range")==50,"Original local ranges");
  Check((string)h.Element("defName")==PowerCatalog.DodgeHediff&&(string)h.Element("hediffClass")=="HediffWithComps"&&(int)h.Element("comps").Element("li").Element("disappearsAfterTicks")==2500&&(bool)h.Element("comps").Element("li").Element("leaveFreshWounds"),"Native timed effect");
  Check((float)h.Element("stages").Element("li").Element("statFactors").Element("MeleeDodgeChance")==2&&(string)h.Element("stages").Element("li").Element("statFactorEffectMultiplier")=="PawnBeauty","Beauty multiplier");
  Check(ab.Values.All(a=>a.Element("abilityClass")==null&&a.Element("modExtensions")==null&&!(bool)a.Element("aiCanUse")),"Native ability class; AI disabled until live testing");
  Check(ab.Where(p=>!PowerCatalog.IsWorldAbility(p.Key)).All(p=>p.Value.Element("targetWorldCell")==null&&p.Value.Element("comps").Elements().Count()==1&&(string)p.Value.Element("jobDef")=="CastAbilityOnThing"),"Local native components and Core job");
  Check(ab.Where(p=>PowerCatalog.IsWorldAbility(p.Key)).All(p=>(bool)p.Value.Element("targetWorldCell")&&(bool)p.Value.Element("showGizmoOnWorldView")&&p.Value.Element("comps")==null&&p.Value.Element("jobDef")==null&&p.Value.Element("confirmationDialogText")!=null),"Comp-free, confirmed native world target");
  foreach(string id in PowerCatalog.WorldGeneIds){
   var d=ab[PowerCatalog.AbilityFor(id)];
   Check((int)d.Element("cooldownTicksRange")==PowerCatalog.WorldCooldown(id),"World cooldown "+id);
   if(id!=PowerCatalog.Flight)Check((int)d.Element("statBases").Element("Ability_EffectRadius")==PowerCatalog.GroupRadius(id),"Group radius "+id);
  }
  // Every relevant branch, especially the off-map caravan member that the
  // native Spawned-dependent player-control property rejects.
  for(int m=0;m<256;m++){
   bool alive=(m&1)!=0,conscious=(m&2)!=0,colonist=(m&4)!=0,mental=(m&8)!=0,owner=(m&16)!=0,spawned=(m&32)!=0,mapControlled=(m&64)!=0,caravanMember=(m&128)!=0;
   Check(PowerCatalog.WorldCasterAllowed(alive,conscious,colonist,mental,owner,spawned,mapControlled,caravanMember)==
      (alive&&conscious&&colonist&&!mental&&owner&&(spawned?mapControlled:caravanMember)),"World caster map/caravan eligibility "+m);
  }
  Check(PowerCatalog.WorldCasterAllowed(true,true,true,false,true,false,false,true),"An off-map player caravan owner must be eligible");
  Check(!PowerCatalog.WorldCasterAllowed(true,true,true,false,false,false,false,true),"Non-owner must not create invalid caravan");
  Check(PowerCatalog.GroupRadius(PowerCatalog.Gate)==10&&PowerCatalog.GroupRadius(PowerCatalog.Rift)==200,"Original radii");
  Check((float)ab[PowerCatalog.GateAbility].Element("verbProperties").Element("warmupTime")==2&&(float)ab[PowerCatalog.RiftAbility].Element("verbProperties").Element("warmupTime")==5,"Original warmup");
  Check(PowerCatalog.FlightInRange(20,5)&&!PowerCatalog.FlightInRange(20.1f,5)&&!PowerCatalog.FlightInRange(0,5)&&!PowerCatalog.FlightInRange(1,0)&&!PowerCatalog.FlightInRange(float.NaN,5)&&!PowerCatalog.FlightInRange(1,float.PositiveInfinity),"Flight range boundary and invalid values");
  Check(PowerCatalog.GroupEligible(true,true,false,false,false,6,8,10)&&!PowerCatalog.GroupEligible(true,true,false,false,false,10,1,10)&&PowerCatalog.GroupEligible(true,true,false,false,false,200,0,200),"Euclidean group radius");
  Check(PowerCatalog.GroupEligible(true,true,true,true,true,0,0,10)&&!PowerCatalog.GroupEligible(true,true,true,false,true,0,0,10)&&!PowerCatalog.GroupEligible(true,true,true,true,false,0,0,10)&&!PowerCatalog.GroupEligible(false,true,false,true,true,0,0,10),"Animal, biome, death filters");
  for(int mask=0;mask<32;mask++){
   bool alive=(mask&1)>0,spawned=(mask&2)>0,animal=(mask&4)>0,same=(mask&8)>0,mech=(mask&16)>0;
   Check(PowerCatalog.TargetAllowed(alive,spawned,animal,same,mech)==(alive&&spawned&&!mech&&(!animal||same)),"Teleport filter "+mask);
  }
  var declarations=genes.Keys.Select(id=>new DefinitionDeclaration(new DefinitionKey("Verse.GeneDef",id),CleanupRoute.GeneTracker))
   .Concat(ab.Keys.Select(id=>new DefinitionDeclaration(new DefinitionKey("RimWorld.AbilityDef",id),CleanupRoute.AbilityTracker)))
   .Append(new DefinitionDeclaration(new DefinitionKey("Verse.HediffDef",PowerCatalog.DodgeHediff),CleanupRoute.HealthTracker)).ToArray();
  var reg=new DefinitionRegistry(declarations.Select(d=>d.Key),declarations);
  var xml="<savegame><game><pawn><genes><endogenes><li><def>"+PowerCatalog.Dodge+"</def></li></endogenes></genes><abilities><li><def>"+PowerCatalog.DodgeAbility+"</def><Id>123</Id></li></abilities><health><hediffSet><hediffs><li><def>"+PowerCatalog.DodgeHediff+"</def><loadID>4</loadID></li></hediffs></hediffSet></health><jobs><curJob><ability>Ability_123</ability></curJob></jobs></pawn></game></savegame>";
  using var stream=new MemoryStream(System.Text.Encoding.UTF8.GetBytes(xml));
  var audit=UninstallAudit.Scan(stream,reg);
  Check(audit.DefinitionReferences==3,"Audit all persistent definition classes");
  var transit="<savegame><game><world><worldObjects><worldObjects><li Class='RimWorld.Planet.TravellingTransporters'><def>TravellingTransporters</def><arrivalAction Class='RimWorld.Planet.TransportersArrivalAction_FormCaravan'/><pods><li><innerContainer><innerList><li Class='Pawn'><def>Human</def><genes><endogenes><li><def>"+PowerCatalog.Flight+"</def></li></endogenes></genes><abilities><li><def>"+PowerCatalog.FlightAbility+"</def><Id>123</Id></li></abilities></li></innerList></innerContainer></li></pods></li></worldObjects></worldObjects></world></game></savegame>";
  using var ts=new MemoryStream(System.Text.Encoding.UTF8.GetBytes(transit));
  Check(UninstallAudit.Scan(ts,reg).DefinitionReferences==2,"Only own gene and native ability in vanilla transit; no owned world object");
  var refTransit="<savegame><game><world><worldPawns><pawnsAlive><li Class='Pawn'><def>Human</def><id>Human_42</id><genes><endogenes><li><def>"+PowerCatalog.Flight+"</def></li></endogenes></genes><abilities><li><def>"+PowerCatalog.FlightAbility+"</def><Id>123</Id></li></abilities></li></pawnsAlive></worldPawns><worldObjects><worldObjects><li Class='RimWorld.Planet.TravellingTransporters'><def>TravellingTransporters</def><arrivalAction Class='RimWorld.Planet.TransportersArrivalAction_FormCaravan'/><pods><li><savePawnsWithReferenceMode>True</savePawnsWithReferenceMode><tmpSavedPawns><li>Thing_Human_42</li></tmpSavedPawns><innerContainer/></li></pods></li></worldObjects></worldObjects></world></game></savegame>";
  var doc=new System.Xml.XmlDocument();doc.LoadXml(refTransit);
  var refAudit=SaveDependencies.Scan(doc.DocumentElement["game"],reg);
  Check(refAudit.Findings.Count(f=>f.Source==DependencySource.Definition&&f.Area==DependencyArea.WorldPawnAlive)==2,"Reference-mode world pawn and ability remain visible to dependency scan");
  using var rs=new MemoryStream(System.Text.Encoding.UTF8.GetBytes(refTransit));
  Check(UninstallAudit.Scan(rs,reg).DefinitionReferences==2,"No extra mod transit definition in reference-mode save");
  Console.WriteLine("OK AP17.4c-reviewed eight genes, five local + three world native abilities, range, target filters, transit and save audit");
 }
}
