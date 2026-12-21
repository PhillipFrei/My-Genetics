using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Runtime.CompilerServices;
using MHGenetics;
internal static class DefinitionRegistryChecks{
 static void Check(bool v,string label){if(!v)throw new Exception(label);}
 static void Reject(Action action){try{action();}catch(ArgumentException){return;}throw new Exception("Invalid declaration accepted");}
 static UninstallReport Scan(string xml,DefinitionRegistry registry){
  using var stream=new MemoryStream(Encoding.UTF8.GetBytes(xml));
  var r=UninstallAudit.Scan(stream,registry);
  Check(stream.CanRead,"Input stays open");return r;
 }
 [ModuleInitializer]
 internal static void Verify(){
  var gene=new DefinitionKey("Verse.GeneDef","Test_OwnGene");
  var ability=new DefinitionKey("RimWorld.AbilityDef","Test_OwnAbility");
  var retired=new DefinitionKey("Verse.HediffDef","Test_OldHediff");
  var sameName=new DefinitionKey("Verse.HediffDef","Test_OwnGene");
  var registry=new DefinitionRegistry(new[]{gene,gene,ability,sameName},new[]{
   new DefinitionDeclaration(gene,CleanupRoute.GeneTracker),
   new DefinitionDeclaration(retired,CleanupRoute.HealthTracker)
  });
  Check(registry.DiscoveredCount==3&&registry.UnclassifiedCount==2&&registry.MissingCount==1&&registry.KnownNameCount==3,"Classify, deduplicate, keep historical ID");
  Check(registry.Entries.Single(e=>e.Key==gene).Route==CleanupRoute.GeneTracker,"Route assigned to exact type/name");
  Check(registry.Entries.Single(e=>e.Key==sameName).Route==CleanupRoute.Unspecified,"Same name on different type not automatically classified");
  Check(registry.ContainsName(retired.DefName)&&registry.ContainsName(gene.DefName)&&!registry.ContainsName("Test_OwnGene_extra")&&!registry.ContainsName("test_owngene"),"Exact stable definition IDs");
  Reject(()=>new DefinitionRegistry(new[]{gene},new[]{new DefinitionDeclaration(gene,CleanupRoute.Unspecified)}));
  Reject(()=>new DefinitionRegistry(new[]{gene},new[]{new DefinitionDeclaration(gene,CleanupRoute.GeneTracker),new DefinitionDeclaration(gene,CleanupRoute.HealthTracker)}));
  Reject(()=>new DefinitionRegistry(new[]{new DefinitionKey("", "invalid")},Array.Empty<DefinitionDeclaration>()));
  Reject(()=>new DefinitionRegistry(new[]{gene},new[]{new DefinitionDeclaration(gene,(CleanupRoute)99)}));
  string prefix="<savegame><meta><modIds><li>mh.pawngenetics</li></modIds></meta><game>";
  string postfix="</game></savegame>";
  var found=Scan(prefix+"<pawn><genes><endogenes><li><def>Test_OwnGene</def></li></endogenes></genes>"+
   "<abilities><li def='Test_OwnAbility'/></abilities><health><li>Test_OldHediff</li></health>"+
   "<note>Test_OwnGene_extra</note><def>Robust</def><text>mentions Test_OwnGene</text></pawn>"+postfix,registry);
  Check(found.RegistryReady&&!found.Clean&&found.DefinitionReferences==3&&found.MatchedDefinitions.Count==3,"Exact leaf/attribute references, retired IDs, no substring matches");
  var other=Scan(prefix+"<def>OtherGene</def><note>Test_OwnGene_extra</note>"+postfix,registry);
  Check(other.Clean&&other.DefinitionReferences==0&&other.HeaderEntries==1,"Unrelated definitions and header ignored");
  var unknown=Scan(prefix+postfix,null);
  Check(!unknown.Clean&&!unknown.RegistryReady,"No clean assertion when registry failed");
  Console.WriteLine("OK definition registry: stable typed IDs, duplicates, unknown routes, retired names, exact read-only audit, unavailable registry");
 }
}
