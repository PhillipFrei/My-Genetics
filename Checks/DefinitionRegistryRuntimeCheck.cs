using System;
using System.Linq;
using System.Runtime.CompilerServices;
using MHGenetics;
using Verse;
using RimWorld;
class DefinitionRegistryRuntimeCheck{
 static void Check(bool b,string label){if(!b)throw new Exception(label);}
 static ModContentPack Pack()=>(ModContentPack)RuntimeHelpers.GetUninitializedObject(typeof(ModContentPack));
 static T Create<T>(string id,ModContentPack pack) where T:Def{
  var d=(T)RuntimeHelpers.GetUninitializedObject(typeof(T));d.defName=id;d.modContentPack=pack;return d;
 }
 static void Main(){
  var own=Pack();var foreign=Pack();
  var gene=Create<GeneDef>("Test_OwnGene",own);
  var ability=Create<AbilityDef>("Test_OwnAbility",own);
  var hediff=Create<HediffDef>("Test_OwnHediff",own);
  var thing=Create<ThingDef>("Test_OwnSummon",own);
  var external=Create<GeneDef>("MH_LooksOwnButExternal",foreign);
  var vanilla=Create<GeneDef>("Robust",foreign);
  var unknown=Create<GeneDef>("MH_UnknownOrigin",null);
  var decl=new DefinitionDeclaration(new DefinitionKey(gene.GetType().FullName,gene.defName),CleanupRoute.GeneTracker);
  var registry=OwnDefinitionCatalog.FromDefinitions(own,new Def[]{gene,ability,hediff,thing,external,vanilla,unknown,gene,null},new[]{decl});
  Check(registry.DiscoveredCount==4&&registry.UnclassifiedCount==3&&registry.MissingCount==0,"Actual RimWorld GeneDef/AbilityDef/HediffDef/ThingDef ownership");
  Check(registry.ContainsName("Test_OwnGene")&&!registry.ContainsName("MH_LooksOwnButExternal")&&!registry.ContainsName("Robust")&&!registry.ContainsName("MH_UnknownOrigin"),"Reference identity independent of naming");
  Check(OwnDefinitionCatalog.IsOwned(gene,own)&&!OwnDefinitionCatalog.IsOwned(gene,foreign)&&!OwnDefinitionCatalog.IsOwned(unknown,null),"Native ownership");
  Check(registry.Entries.Single(e=>e.Key.DefName=="Test_OwnGene").Route==CleanupRoute.GeneTracker,"Native type key");
  Console.WriteLine("OK real RimWorld Def objects: genes, abilities, health effects, things, external and unowned definitions");
 }
}
