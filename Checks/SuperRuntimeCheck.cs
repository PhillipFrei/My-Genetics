using System;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using RimWorld;
using Verse;
using MHGenetics;
class SuperRuntimeCheck {
 static void Check(bool ok,string msg){if(!ok)throw new Exception(msg);}
 static void Main(){
  var owner=(ModContentPack)RuntimeHelpers.GetUninitializedObject(typeof(ModContentPack));
  var all=SuperCatalog.GeneIds.Select(id=>new GeneDef{defName=id,modContentPack=owner,geneClass=typeof(Gene)}).ToArray();
  for(int i=0;i<8;i++){all[2*i].exclusionTags=new(){"MH_SuperFamily_"+SuperCatalog.Families[i]};all[2*i+1].exclusionTags=new(){"MH_SuperFamily_"+SuperCatalog.Families[i]};}
  var manifest=(DefinitionDeclaration[])typeof(OwnDefinitionCatalog).GetField("manifest",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
  var registry=OwnDefinitionCatalog.FromDefinitions(owner,all,manifest.Where(d=>all.Any(g=>g.defName==d.Key.DefName)));
  Check(registry.DiscoveredCount==22&&registry.UnclassifiedCount==0&&registry.MissingCount==0,"All native super/reserve declarations");
  for(int i=0;i<all.Length;i++){
   var g=all[i];var gene=(Gene)RuntimeHelpers.GetUninitializedObject(typeof(Gene));gene.def=g;
   Check(GeneEligibility.IsAllowed(g,new CatalogActivation(true),owner,registry)&&!GeneEligibility.IsAllowed(g,new CatalogActivation(false),owner,registry)&&NativeCleanup.SimplePawnGene(gene),"Catalog/cleanup "+g.defName);
   for(int j=0;j<all.Length;j++)if(i!=j)Check(g.ConflictsWith(all[j])==(i<16&&j<16&&i/2==j/2),"Native conflict "+g.defName+" / "+all[j].defName);
  }
  var h=new Harmony("mh.ap171.nativecheck");
  Check((bool)typeof(SuperEffects).GetMethod("Install",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{h}),"Native clotting, fertility and stun hooks registrable");
  foreach(var target in new[]{AccessTools.Method(typeof(Pawn_GeneTracker),"GeneTrackerTickInterval",new[]{typeof(int)}),AccessTools.Method(typeof(StatPart_FertilityByGenderAge),"AgeFactor",new[]{typeof(Pawn)}),AccessTools.Method(typeof(StunHandler),"StunFor",new[]{typeof(int),typeof(Thing),typeof(bool),typeof(bool),typeof(bool)})}){
   Check(Harmony.GetPatchInfo(target).Owners.Contains(h.Id),"Hook registered "+target);
   h.Unpatch(target,HarmonyPatchType.All,h.Id);
  }
  Console.WriteLine("OK AP17.1 native: 22 declarations, conflict pairs, native simple cleanup and three hooks");
 }
}
