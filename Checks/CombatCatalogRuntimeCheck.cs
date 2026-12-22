using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using System.Runtime.CompilerServices;
using MHGenetics;
using Verse;
using RimWorld;
class CombatCatalogRuntimeCheck {
 static void Check(bool b,string msg){if(!b)throw new Exception(msg);}
 static void Main(string[] args){
  var xml=XDocument.Load(args[0]);
  var own=(ModContentPack)RuntimeHelpers.GetUninitializedObject(typeof(ModContentPack));
  var defs=xml.Root.Elements("GeneDef").Select(x=>new GeneDef{
   defName=(string)x.Element("defName"),modContentPack=own,
   geneClass=typeof(Gene),exclusionTags=x.Element("exclusionTags").Elements("li").Select(e=>e.Value).ToList(),
   biostatMet=(int)x.Element("biostatMet"),selectionWeight=(float)x.Element("selectionWeight"),canGenerateInGeneSet=(bool)x.Element("canGenerateInGeneSet")
  }).ToArray();
  var registry=OwnDefinitionCatalog.FromDefinitions(own,defs,CombatCatalog.GeneIds.Select(id=>new DefinitionDeclaration(new DefinitionKey(typeof(GeneDef).FullName,id),CleanupRoute.GeneTracker)));
  Check(registry.DiscoveredCount==18&&registry.UnclassifiedCount==0&&registry.MissingCount==0,"All native gene definitions classified");
  var on=new CatalogActivation(true);var off=new CatalogActivation(false);
  foreach(var gene in defs){
   Check(GeneEligibility.IsAllowed(gene,on,own,registry)&&!GeneEligibility.IsAllowed(gene,off,own,registry),"Activation gate: "+gene.defName);
   var instance=(Gene)RuntimeHelpers.GetUninitializedObject(typeof(Gene));instance.def=gene;
   Check(NativeCleanup.SimplePawnGene(instance),"Native stat-only cleanup route: "+gene.defName);
   foreach(var other in defs.Where(x=>!ReferenceEquals(x,gene))){
    bool same=gene.exclusionTags.Single()==other.exclusionTags.Single();
    Check(gene.ConflictsWith(other)==same&&other.ConflictsWith(gene)==same,"Native conflicts: "+gene.defName+" / "+other.defName);
   }
  }
  Console.WriteLine("OK native RimWorld combat gene conflicts, activation and classified stat-only cleanup");
 }
}
