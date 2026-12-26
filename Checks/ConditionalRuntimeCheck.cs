using System;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using RimWorld;
using Verse;
using MHGenetics;
class ConditionalRuntimeCheck {
 static void Check(bool b,string m){if(!b)throw new Exception(m);}
 static void Main(string[] args){
  var owner=(ModContentPack)RuntimeHelpers.GetUninitializedObject(typeof(ModContentPack));
  var all=ConditionalCatalog.GeneIds.Select(id=>new GeneDef{defName=id,modContentPack=owner,geneClass=typeof(Gene)}).ToArray();
  all[0].exclusionTags=new(){ConditionalCatalog.CelestialTag};all[1].exclusionTags=new(){ConditionalCatalog.CelestialTag};
  var manifest=(DefinitionDeclaration[])typeof(OwnDefinitionCatalog).GetField("manifest",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
  Check(manifest.Length==96&&manifest.Select(x=>x.Key.DefName).Distinct().Count()==96&&manifest.Count(x=>x.Route==CleanupRoute.GeneTracker)==87,"87 explicit GeneTracker routes + 9 effect routes");
  var registry=OwnDefinitionCatalog.FromDefinitions(owner,all,manifest.Where(d=>all.Any(g=>g.defName==d.Key.DefName)));
  Check(registry.DiscoveredCount==5&&registry.UnclassifiedCount==0&&registry.MissingCount==0,"Five native definitions/cleanup");
  for(int i=0;i<all.Length;i++){
   var g=all[i];var gene=(Gene)RuntimeHelpers.GetUninitializedObject(typeof(Gene));gene.def=g;
   Check(GeneEligibility.IsAllowed(g,new CatalogActivation(true),owner,registry)&&!GeneEligibility.IsAllowed(g,new CatalogActivation(false),owner,registry)&&NativeCleanup.SimplePawnGene(gene),"Catalog/cleanup "+g.defName);
   for(int j=0;j<all.Length;j++)if(i!=j)Check(g.ConflictsWith(all[j])==(i<2&&j<2),"Native conflict");
  }
  var hooks=((ValueTuple<MethodBase,string,string>[])typeof(ConditionalEffects).GetMethod("Targets",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,null));
  Check(hooks.Length==9&&hooks.All(x=>x.Item1!=null)&&hooks.Select(x=>x.Item1).Distinct().Count()==9,"All 9 target methods");
  var returnTypes=new[]{typeof(float),typeof(int),typeof(bool),typeof(bool),typeof(void),typeof(void),typeof(Gene),typeof(void),typeof(QualityCategory)};
  for(int i=0;i<hooks.Length;i++)Check(((MethodInfo)hooks[i].Item1).ReturnType==returnTypes[i],"Exact return type "+hooks[i].Item1);
  Check(AccessTools.Field(typeof(Projectile),"launcher")?.FieldType==typeof(Thing),"Native projectile launcher field");
  foreach(var t in new[]{typeof(Pawn_EquipmentTracker),typeof(Pawn_ApparelTracker),typeof(Pawn_GeneTracker)})Check(AccessTools.Field(t,"pawn")?.FieldType==typeof(Pawn),"Native pawn tracker field "+t);
  Check(AccessTools.Method(typeof(Pawn_EquipmentTracker),"TryTransferEquipmentToContainer",new[]{typeof(ThingWithComps),typeof(ThingOwner)})?.ReturnType==typeof(bool),"Native preserve equipment route");
  Check(AccessTools.Method(typeof(Pawn_ApparelTracker),"TryDrop",new[]{typeof(Apparel),typeof(Apparel).MakeByRefType(),typeof(IntVec3),typeof(bool)})?.ReturnType==typeof(bool),"Native preserve apparel route");
  if(args.Contains("--signatures-only")){Console.WriteLine("OK AP17.3a native signatures and manifest (no live Harmony test)");return;}
  var h=new Harmony("mh.ap173.nativecheck");
  Check((bool)typeof(ConditionalEffects).GetMethod("Install",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{h}),"Native conditional hooks registrable");
  foreach(var hook in hooks){Check(Harmony.GetPatchInfo(hook.Item1).Owners.Contains(h.Id),"Hook registered "+hook.Item1);h.Unpatch(hook.Item1,HarmonyPatchType.All,h.Id);}
  Console.WriteLine("OK AP17.3a native hook registration");
 }
}
