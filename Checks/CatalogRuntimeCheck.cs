using System;
using System.Runtime.CompilerServices;
using MHGenetics;
using Verse;
class CatalogRuntimeCheck {
 static void Check(bool b,string label){if(!b)throw new Exception(label);}
 static ModContentPack Pack()=>(ModContentPack)RuntimeHelpers.GetUninitializedObject(typeof(ModContentPack));
 static GeneDef GeneDef(string id,ModContentPack pack)=>new GeneDef{defName=id,modContentPack=pack,geneClass=typeof(Gene)};
 static void Main(){
  var own=Pack();var external=Pack();
  var approved=GeneDef("MH_TestRegistered",own);
  var custom=GeneDef("MH_TestCustom",own);custom.geneClass=typeof(CustomGene);
  var extended=GeneDef("MH_TestExtended",own);extended.modExtensions=new(){new CustomExtension()};
  var absent=GeneDef("MH_TestAbsent",own);
  var unknown=GeneDef("MH_TestUnknown",own);
  var legacy=GeneDef("MH_RandomPawnGenes_3to5",own);
  var normal=GeneDef("Robust",null);
  var spoof=GeneDef(approved.defName,external);
  DefinitionDeclaration Decl(GeneDef g)=>new(new DefinitionKey(g.GetType().FullName,g.defName),CleanupRoute.GeneTracker);
  var registry=OwnDefinitionCatalog.FromDefinitions(own,new Def[]{approved,custom,extended,unknown,legacy,normal,spoof},
   new[]{Decl(approved),Decl(custom),Decl(extended),Decl(absent),Decl(legacy)});
  var on=new CatalogActivation(true);var off=new CatalogActivation(false);
  bool Allowed(GeneDef g,CatalogActivation a)=>GeneEligibility.IsAllowed(g,a,own,registry);
  Check(!Allowed(approved,off)&&Allowed(approved,on),"Registered native gene obeys activation");
  Check(!Allowed(custom,on)&&!Allowed(extended,on)&&!Allowed(absent,on)&&!Allowed(unknown,on)&&!Allowed(legacy,on),"Disallow own custom code, extension, missing, undeclared and legacy");
  Check(Allowed(normal,on)&&Allowed(normal,off),"Ordinary genes independent of optional catalog");
  Check(!OwnDefinitionCatalog.IsRegisteredGene(spoof,own,registry),"Foreign name collision cannot register as own");
  Check(!GeneEligibility.IsAllowed(approved,on,own,null),"Registry failure blocks own gene");
  Check(ReferenceEquals(approved.modContentPack,own)&&approved.geneClass==typeof(Gene)&&registry.ContainsName(approved.defName),"Switch does not remove definition or mutate native class or owner");
  Console.WriteLine("OK native own gene catalog gate, registered/unknown/custom/extension/legacy, foreign and disabled, no definition mutation");
 }
 class CustomGene:Gene{}
 class CustomExtension:DefModExtension{}
}
