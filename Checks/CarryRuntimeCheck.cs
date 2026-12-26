using System;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using RimWorld;
using Verse;
using MHGenetics;
class CarryRuntimeCheck {
 static void Check(bool b,string msg){if(!b)throw new Exception(msg);}
 static GeneDef Gene(string id,ModContentPack owner,string tag)=>new GeneDef{defName=id,modContentPack=owner,geneClass=typeof(Gene),exclusionTags=new(){tag}};
 static void Main(){
  var owner=(ModContentPack)RuntimeHelpers.GetUninitializedObject(typeof(ModContentPack));
  var huge=Gene(BodyCatalog.Huge,owner,"BodyType");var slender=Gene(BodyCatalog.Slender,owner,"BodyType");
  var tiers=CarryCatalog.GeneIds.Select(x=>Gene(x,owner,CarryCatalog.ExclusionTag)).ToArray();
  var all=new[]{huge,slender}.Concat(tiers).ToArray();
  var manifest=(DefinitionDeclaration[])typeof(OwnDefinitionCatalog).GetField("manifest",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
  Check(manifest.Length==96&&manifest.Select(x=>x.Key.DefName).Distinct().Count()==96&&manifest.Count(x=>x.Route==CleanupRoute.GeneTracker)==87,"Actual explicit owned manifest: 87 genes and 9 effects");
  var registry=OwnDefinitionCatalog.FromDefinitions(owner,all,manifest.Where(d=>all.Any(g=>g.defName==d.Key.DefName)));
  Check(registry.DiscoveredCount==5&&registry.MissingCount==0&&registry.UnclassifiedCount==0,"Native ownership, actual manifest and cleanup route");
  foreach(var g in tiers){
   var active=(Gene)RuntimeHelpers.GetUninitializedObject(typeof(Gene));active.def=g;
   Check(GeneEligibility.IsAllowed(g,new CatalogActivation(true),owner,registry)&&!GeneEligibility.IsAllowed(g,new CatalogActivation(false),owner,registry)&&NativeCleanup.SimplePawnGene(active),"Native carry gate and cleanup "+g.defName);
   foreach(var other in tiers.Where(x=>x!=g))Check(g.ConflictsWith(other)&&other.ConflictsWith(g),"Real native tier conflict");
   Check(!g.ConflictsWith(huge)&&!g.ConflictsWith(slender)&&!huge.ConflictsWith(g)&&!slender.ConflictsWith(g),"Carry and body native combination");
  }
  // Shared VEF bridge acts on five native GeneDefs, with no second caravan offset from body bridge.
  var map=new StatDef{defName="CarryingCapacity"};var vef=new StatDef{defName="VEF_MassCarryCapacity"};var size=new StatDef{defName="VEF_CosmeticBodySize_Offset"};var dodge=new StatDef{defName="VEF_RangedDodgeChance"};
  huge.statOffsets=new(){new StatModifier{stat=map,value=60}};slender.statOffsets=new(){new StatModifier{stat=map,value=30}};
  for(int i=0;i<tiers.Length;i++)tiers[i].statOffsets=new(){new StatModifier{stat=map,value=125*(i+1)}};
  var configure=typeof(CaravanEffects).GetMethod("ConfigureVef",BindingFlags.Static|BindingFlags.NonPublic);
  var body=typeof(BodyEffects).GetMethod("ConfigureVef",BindingFlags.Static|BindingFlags.NonPublic);
  for(int i=0;i<2;i++){configure.Invoke(null,new object[]{huge,slender,tiers,vef});body.Invoke(null,new object[]{huge,slender,size,dodge});}
  float[] expected={60,30,125,250,375};
  for(int i=0;i<all.Length;i++)Check(all[i].statOffsets.Single(x=>x.stat==map).value==expected[i]&&all[i].statOffsets.Single(x=>x.stat==vef).value==expected[i]&&all[i].statOffsets.Count==(i<2?4:2),"No duplicated VEF or native map offsets: "+all[i].defName);
  var bad=tiers.Select(g=>Gene(g.defName,owner,CarryCatalog.ExclusionTag)).ToArray();bad[1].statOffsets=new(){new StatModifier{stat=vef,value=999}};
  var h=Gene(BodyCatalog.Huge,owner,"BodyType");var s=Gene(BodyCatalog.Slender,owner,"BodyType");
  try{configure.Invoke(null,new object[]{h,s,bad,vef});throw new Exception("Foreign stat was overwritten");}catch(TargetInvocationException ex){Check(ex.InnerException is InvalidOperationException&&h.statOffsets==null&&s.statOffsets==null&&bad[0].statOffsets==null&&bad[1].statOffsets.Count==1&&bad[2].statOffsets==null,"Atomic validation on VEF conflict");}
  var harmony=new Harmony("mh.ap16.caravancheck");var bodyHarmony=new Harmony("mh.ap16.bodycheck");
  Check((bool)typeof(CaravanEffects).GetMethod("InstallNative",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{harmony}),"Shared native caravan hook");
  Check((bool)typeof(BodyEffects).GetMethod("InstallNative",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{bodyHarmony}),"Body non-caravan hooks");
  var info=Harmony.GetPatchInfo(AccessTools.Method(typeof(MassUtility),"Capacity"));
  Check(info.Postfixes.Count(p=>p.owner==harmony.Id)==1&&!info.Owners.Contains(bodyHarmony.Id),"Exactly one native MH caravan hook for both families");
  Console.WriteLine("OK AP16 actual native conflicts, explicit manifest, cleanup, VEF bridge exactly once for five genes, one real shared MassUtility hook");
 }
}
