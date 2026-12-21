using System;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Xml;
using MHGenetics;
internal static class SaveDependenciesChecks{
 static void Check(bool v,string label){if(!v)throw new Exception(label);}
 static DefinitionRegistry Registry(params (string Type,string Name)[] values)=>new DefinitionRegistry(
  values.Select(v=>new DefinitionKey(v.Type,v.Name)),Array.Empty<DefinitionDeclaration>());
 [ModuleInitializer]
 internal static void Verify(){
  var registry=Registry(("Verse.GeneDef","Test_Gene"),("RimWorld.AbilityDef","Test_Ability"),("Verse.HediffDef","Test_Hediff"),
    ("Verse.ThingDef","Test_Summon"),("Verse.PawnKindDef","Test_PawnKind"),("Verse.JobDef","Test_Job"),
    ("RimWorld.XenotypeDef","Test_Xeno"),("RimWorld.WorldObjectDef","Test_World"));
  // Object references are deliberately before the owning object.
  var xml="""
  <savegame><meta><modIds><li>mh.pawngenetics</li></modIds></meta><game>
    <references><a>Gene_10</a><b>Ability_20</b><c>Hediff_30</c><d>Thing_Test_Summon40</d>
      <e>Job_50</e><f>WorldObject_60</f><g>Gene_999</g><h target="Gene_11"/><i>Thing_Pawn70</i><j>Gene_99</j></references>
    <maps><li><things>
      <thing><def>Test_Summon</def><id>Test_Summon40</id></thing>
      <thing><def>Human</def><kindDef>Test_PawnKind</kindDef><id>Pawn70</id>
        <genes><endogenes><li><def>Test_Gene</def><loadID>10</loadID></li>
            <li Class="MHGenetics.TestExternalGene"><def>OtherGene</def><loadID>99</loadID></li></endogenes>
          <xenogenes><li><def>Test_Gene</def><loadID>11</loadID></li></xenogenes><xenotype>Test_Xeno</xenotype></genes>
        <abilities><abilities><li><def>Test_Ability</def><Id>20</Id></li></abilities></abilities>
        <healthTracker><hediffSet><hediffs><li><def>Test_Hediff</def><loadID>30</loadID></li></hediffs></hediffSet></healthTracker>
        <jobs><curJob><def>Test_Job</def><loadID>50</loadID></curJob><jobQueue><jobs><li><job><def>Test_Job</def><loadID>51</loadID></job></li></jobs></jobQueue></jobs>
      </thing>
      <thing><def>Genepack</def><geneSet><genes><li>Test_Gene</li></genes></geneSet></thing>
      <thing><def>Xenogerm</def><geneSet><genes><li>Test_Gene</li></genes></geneSet></thing>
      <thing><def>HumanEmbryo</def><geneSet><genes><li>Test_Gene</li></genes></geneSet></thing>
      <thing><healthTracker><hediffSet><hediffs><li><def>Pregnant</def><geneSet><genes><li>Test_Gene</li></genes></geneSet></li></hediffs></hediffSet></healthTracker></thing>
      <thing Class="Corpse"><innerContainer><innerList><li><genes><endogenes><li><def>Test_Gene</def><loadID>15</loadID></li></endogenes></genes></li></innerList></innerContainer></thing>
    </things></li></maps>
    <world><worldPawns>
      <pawnsAlive><li><genes><endogenes><li><def>Test_Gene</def><loadID>12</loadID></li></endogenes></genes></li></pawnsAlive>
      <pawnsMothballed><li><genes><endogenes><li><def>Test_Gene</def><loadID>13</loadID></li></endogenes></genes></li></pawnsMothballed>
      <pawnsDead><li><genes><xenogenes><li><def>Test_Gene</def><loadID>14</loadID></li></xenogenes></genes></li></pawnsDead>
    </worldPawns><worldObjects><worldObjects><li><def>Test_World</def><ID>60</ID></li></worldObjects></worldObjects></world>
    <questManager><quests><li><parts><li><items><li><geneSet><genes><li>Test_Gene</li></genes></geneSet></li></items></li></parts></li></quests></questManager>
    <customXenotypes><li><genes><li>Test_Gene</li></genes></li></customXenotypes>
    <customXenogermDatabase><customXenogerms><li><genesets><li><genes><li>Test_Gene</li></genes></li></genesets></li></customXenogerms></customXenogermDatabase>
    <components><li Class="MHGenetics.GeneticHistory"/><li Class="OtherMod.Holder`1[MHGenetics.CustomState]"/></components>
    <exotic><text>Test_Gene</text><value def="Test_Ability"/><gene><def>Test_Ability</def><loadID>99</loadID></gene></exotic>
    <filters><filter><allowedDefs><li>Test_Summon</li></allowedDefs></filter></filters>
    <unrelated Class="Test_World"/>
    <other>Test_Gene_suffix</other><note>Test_Gene is merely mentioned here</note>
   </game></savegame>
  """;
  var doc=new XmlDocument();doc.LoadXml(xml);string before=doc.OuterXml;
  var inv=SaveDependencies.Scan(doc.DocumentElement["game"],registry);
  Check(doc.OuterXml==before,"Analysis is read-only");
  int N(DependencySource source,DependencyContext context,DependencyArea? area=null)=>inv.Findings.Where(f=>f.Source==source&&f.Context==context&&(area==null||f.Area==area)).Sum(f=>f.Count);
  const DependencySource D=DependencySource.Definition,O=DependencySource.ObjectReference,C=DependencySource.CustomClass;
  Check(N(D,DependencyContext.Endogene)==4&&N(D,DependencyContext.Xenogene)==2,"Endogenes and xenogenes distinguished");
  Check(N(D,DependencyContext.Endogene,DependencyArea.Map)==1&&N(D,DependencyContext.Endogene,DependencyArea.WorldPawnAlive)==1&&N(D,DependencyContext.Endogene,DependencyArea.WorldPawnMothballed)==1&&N(D,DependencyContext.Xenogene,DependencyArea.WorldPawnDead)==1&&N(D,DependencyContext.Endogene,DependencyArea.Corpse)==1,"All pawn containers including mothballed/dead/corpse");
  Check(N(D,DependencyContext.Genepack)==1&&N(D,DependencyContext.Xenogerm)==1&&N(D,DependencyContext.EmbryoOrPregnancy)==2&&N(D,DependencyContext.GeneSet)==1&&N(D,DependencyContext.GeneSet,DependencyArea.Quest)==1&&N(D,DependencyContext.CustomXenotype)==1&&N(D,DependencyContext.CustomXenogerm)==1&&N(D,DependencyContext.Xenotype)==1,"Gene sets, quest-held and custom xenotypes");
  Check(N(D,DependencyContext.Ability)==1&&N(D,DependencyContext.HealthEffect)==1&&N(D,DependencyContext.Job)==2,"Ability, health and queued job");
  Check(N(D,DependencyContext.Thing)==1&&N(D,DependencyContext.PawnKind)==1&&N(D,DependencyContext.WorldObject)==1&&N(D,DependencyContext.ThingFilter)==1,"Thing, pawn kind, filter and world object");
  Check(N(D,DependencyContext.Unknown)==3,"Unknown attributes and incompatible context/type retained");
  Check(N(C,DependencyContext.HistoryComponent)==1&&N(C,DependencyContext.Endogene)==1&&N(C,DependencyContext.Unknown)==1,"Class dependencies including generic arguments independent of definitions");
  Check(inv.Count(O)==9&&N(O,DependencyContext.Endogene)==2&&N(O,DependencyContext.Xenogene)==1,"Native ID refs including attributes, forward refs and own-class external gene; unrelated ID not counted");
  Check(inv.Findings.All(f=>f.ExamplePath.StartsWith("/savegame/game/")),"Saved example path");
  using var input=new MemoryStream(Encoding.UTF8.GetBytes(xml));
  var report=UninstallAudit.Scan(input,registry);
  Check(!report.Clean&&report.CustomClasses==3&&report.Dependencies.Count(O)==9&&report.DefinitionReferences==inv.Count(D)&&report.HeaderEntries==1,"Integrated audit counts");
  Console.WriteLine("OK contextual save dependency analysis: all supported native shapes, unclassified/mismatched refs, exact object IDs, class refs and read-only input");
 }
}
