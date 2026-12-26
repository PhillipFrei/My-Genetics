using System;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using RimWorld;
using Verse;
using MHGenetics;
class GroupRuntimeCheck {
 static void Check(bool b,string msg){if(!b)throw new Exception(msg);}
 static void Main(){
  var owner=(ModContentPack)RuntimeHelpers.GetUninitializedObject(typeof(ModContentPack));
  var all=GroupCatalog.GeneIds.Select(id=>new GeneDef{defName=id,modContentPack=owner,geneClass=typeof(Gene)}).ToArray();
  var manifest=(DefinitionDeclaration[])typeof(OwnDefinitionCatalog).GetField("manifest",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
  Check(manifest.Length==96&&manifest.Select(x=>x.Key.DefName).Distinct().Count()==96&&manifest.Count(x=>x.Route==CleanupRoute.GeneTracker)==87,"87 explicit GeneTracker routes + 9 effect routes");
  var registry=OwnDefinitionCatalog.FromDefinitions(owner,all,manifest.Where(d=>all.Any(g=>g.defName==d.Key.DefName)));
  Check(registry.DiscoveredCount==2&&registry.UnclassifiedCount==0&&registry.MissingCount==0,"Two native group definitions");
  foreach(var g in all){
   var gene=(Gene)RuntimeHelpers.GetUninitializedObject(typeof(Gene));gene.def=g;
   Check(GeneEligibility.IsAllowed(g,new CatalogActivation(true),owner,registry)&&!GeneEligibility.IsAllowed(g,new CatalogActivation(false),owner,registry)&&NativeCleanup.SimplePawnGene(gene),"Native cleanup and catalog "+g.defName);
  }
  Check(!all[0].ConflictsWith(all[1])&&!all[1].ConflictsWith(all[0]),"Groups combinable");
  var target=(MethodInfo)typeof(GroupEffects).GetMethod("Target",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,null);
  Check(target==AccessTools.Method(typeof(StatWorker),"GetValueUnfinalized",new[]{typeof(StatRequest),typeof(bool)})&&target.ReturnType==typeof(float),"Native calculation target");
  Check(AccessTools.Field(typeof(StatWorker),"stat")?.FieldType==typeof(StatDef),"Native stat field");
  Check(AccessTools.Method(typeof(StatWorker),"FinalizeValue",new[]{typeof(StatRequest),typeof(float).MakeByRefType(),typeof(bool)})!=null,"Native finalization after unfinalized calculation");
  var h=new Harmony("mh.ap173b.nativecheck");
  Check((bool)typeof(GroupEffects).GetMethod("Install",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{h}),"Native group hook installation");
  Check(Harmony.GetPatchInfo(target).Postfixes.Count(x=>x.owner==h.Id)==1,"Exactly one group calculation hook");
  h.Unpatch(target,HarmonyPatchType.All,h.Id);
  Console.WriteLine("OK AP17.3b native registry, conflicts, cleanup, pre-finalization hook registered");
 }
}
