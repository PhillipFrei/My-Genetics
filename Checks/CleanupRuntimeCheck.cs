using System;
using System.Linq;
using System.Runtime.CompilerServices;
using MHGenetics;
using Verse;
using RimWorld;
class CleanupRuntimeCheck{
 static void Check(bool v,string label){if(!v)throw new Exception(label);}
 static ModContentPack Pack()=>(ModContentPack)RuntimeHelpers.GetUninitializedObject(typeof(ModContentPack));
 static GeneDef Def(string id,ModContentPack pack){
  var d=(GeneDef)RuntimeHelpers.GetUninitializedObject(typeof(GeneDef));d.defName=id;d.modContentPack=pack;d.geneClass=typeof(Gene);return d;
 }
 static void Main(){
  var own=Pack();var other=Pack();
  var a=Def("Own_A",own);var b=Def("Own_B",own);var external=Def("Own_LooksExternal",other);var unknown=Def("Own_Unknown",own);
  var manifest=new[]{new DefinitionDeclaration(new DefinitionKey(typeof(GeneDef).FullName,a.defName),CleanupRoute.GeneTracker),
   new DefinitionDeclaration(new DefinitionKey(typeof(GeneDef).FullName,b.defName),CleanupRoute.GeneTracker)};
  var registry=OwnDefinitionCatalog.FromDefinitions(own,new Def[]{a,b,external,unknown},manifest);
  Check(NativeCleanup.DeclaredGene(a,own,registry)&&!NativeCleanup.DeclaredGene(unknown,own,registry)&&!NativeCleanup.DeclaredGene(external,own,registry),"Actual native ownership and explicit route");
  var gene=(Gene)RuntimeHelpers.GetUninitializedObject(typeof(Gene));gene.def=a;
  Check(NativeCleanup.SimplePawnGene(gene),"Native plain gene permitted");
  a.abilities=new System.Collections.Generic.List<AbilityDef>{(AbilityDef)RuntimeHelpers.GetUninitializedObject(typeof(AbilityDef))};
  Check(!NativeCleanup.SimplePawnGene(gene),"Gene-granted ability deferred");a.abilities=null;
  var set=new GeneSet();set.AddGene(a);set.AddGene(external);set.AddGene(b);
  var before=set.GenesListForReading.Cast<object>().ToArray();
  var op=new CleanupOperation(set,"native GeneSet",before,new[]{0,2},()=>set.GenesListForReading.Cast<object>().ToArray(),v=>NativeCleanup.RemoveFromSet(set,(GeneDef)v));
  var plan=new CleanupPlan(new[]{op},Array.Empty<string>());
  Check(plan.Apply(plan)==2&&set.GenesListForReading.Count==1&&ReferenceEquals(set.GenesListForReading[0],external),"Actual native GeneSet removal preserves external def");
  var empty=new DefinitionRegistry(Array.Empty<DefinitionKey>(),Array.Empty<DefinitionDeclaration>());
  var game=(Game)RuntimeHelpers.GetUninitializedObject(typeof(Game));
  Check(NativeCleanup.Build(game,own,empty).Count==0&&!NativeCleanup.Build(game,own,empty).CanApply,"Current distributor with no own defs has no mutation");
  Console.WriteLine("OK actual RimWorld GeneDef/Gene/GeneSet: native ownership, effect guard and native single-gene removal");
 }
}
