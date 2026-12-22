using System;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Xml.Linq;
using HarmonyLib;
using RimWorld;
using Verse;
using UnityEngine;
using MHGenetics;
class BodyRuntimeCheck {
 static void Check(bool b,string label){if(!b)throw new Exception(label);}
 static GeneDef Gene(string id,ModContentPack pack,GeneticBodyType type)=>new GeneDef{defName=id,modContentPack=pack,geneClass=typeof(Gene),bodyType=type,exclusionTags=new(){"BodyType"}};
 static void Main(string[] args){
  var owner=(ModContentPack)RuntimeHelpers.GetUninitializedObject(typeof(ModContentPack));
  var huge=Gene(BodyCatalog.Huge,owner,GeneticBodyType.Hulk);var slender=Gene(BodyCatalog.Slender,owner,GeneticBodyType.Thin);var vanilla=Gene("Body_Fat",null,GeneticBodyType.Fat);
  var reg=OwnDefinitionCatalog.FromDefinitions(owner,new Def[]{huge,slender,vanilla},BodyCatalog.GeneIds.Select(x=>new DefinitionDeclaration(new DefinitionKey(typeof(GeneDef).FullName,x),CleanupRoute.GeneTracker)));
  Check(reg.DiscoveredCount==2&&reg.MissingCount==0&&reg.UnclassifiedCount==0,"Body identity cleanup registration");
  Check(huge.ConflictsWith(slender)&&slender.ConflictsWith(vanilla)&&vanilla.ConflictsWith(huge),"Actual native BodyType conflict across own and vanilla");
  foreach(var g in new[]{huge,slender}){
   var instance=(Gene)RuntimeHelpers.GetUninitializedObject(typeof(Gene));instance.def=g;
   Check(GeneEligibility.IsAllowed(g,new CatalogActivation(true),owner,reg)&&!GeneEligibility.IsAllowed(g,new CatalogActivation(false),owner,reg)&&NativeCleanup.SimplePawnGene(instance),"Native catalog and cleanup eligibility for "+g.defName);
  }
  // VEF integration uses ordinary native StatDefs and must preserve existing offsets.
  var map=new StatDef{defName="CarryingCapacity"};var a=new StatDef{defName="VEF_CosmeticBodySize_Offset"};var b=new StatDef{defName="VEF_MassCarryCapacity"};var c=new StatDef{defName="VEF_RangedDodgeChance"};
  huge.statOffsets=new(){new StatModifier{stat=map,value=60}};slender.statOffsets=new(){new StatModifier{stat=map,value=30}};
  var configure=typeof(BodyEffects).GetMethod("ConfigureVef",BindingFlags.Static|BindingFlags.NonPublic);
  for(int i=0;i<2;i++)configure.Invoke(null,new object[]{huge,slender,a,b,c});
  Check(huge.statOffsets.Count==4&&slender.statOffsets.Count==4&&huge.statOffsets.Single(s=>s.stat==a).value==0.6f&&huge.statOffsets.Single(s=>s.stat==b).value==60f&&huge.statOffsets.Single(s=>s.stat==c).value==-0.25f&&slender.statOffsets.Single(s=>s.stat==a).value==0.6f&&slender.statOffsets.Single(s=>s.stat==b).value==30f&&slender.statOffsets.Single(s=>s.stat==c).value==0.25f&&huge.statOffsets.Single(s=>s.stat==map).value==60f&&slender.statOffsets.Single(s=>s.stat==map).value==30f,"Idempotent VEF stat bridging, existing map bonus preserved");
  var bad=Gene(BodyCatalog.Huge,owner,GeneticBodyType.Hulk);bad.statOffsets=new(){new StatModifier{stat=b,value=99}};var other=Gene(BodyCatalog.Slender,owner,GeneticBodyType.Thin);
  try{configure.Invoke(null,new object[]{bad,other,a,b,c});throw new Exception("Foreign stat was overwritten");}catch(TargetInvocationException ex){Check(ex.InnerException is InvalidOperationException&&bad.statOffsets.Count==1&&other.statOffsets==null,"Conflicting bridge fails without partial additions");}
  // Register against actual game methods, ensuring the strict interception IL
  // patterns each match once. This does not start the renderer or play a map.
  var harmony=new Harmony("mh.ap15.nativecheck");var install=typeof(BodyEffects).GetMethod("InstallNative",BindingFlags.Static|BindingFlags.NonPublic);
  Check((bool)install.Invoke(null,new object[]{harmony}),"Native body hook registration succeeded");
  foreach(var target in new[]{AccessTools.Method(typeof(PawnRenderer),"ParallelGetPreRenderResults"),AccessTools.Method(typeof(PawnRenderer),"GetDrawParms"),AccessTools.Method(typeof(MassUtility),"Capacity"),AccessTools.Method(typeof(Projectile),"CheckForFreeIntercept"),AccessTools.Method(typeof(Projectile),"ImpactSomething")})
   Check(Harmony.GetPatchInfo(target).Owners.Contains(harmony.Id),"Expected body hook: "+target);
  var hungerHarmony=new Harmony("mh.ap15b.hungercheck");var hungerInstall=typeof(BodyEffects).GetMethod("InstallHunger",BindingFlags.Static|BindingFlags.NonPublic);
  Check((bool)hungerInstall.Invoke(null,new object[]{hungerHarmony}),"Shared native hunger hook installation succeeded");
  var food=AccessTools.Method(typeof(Need_Food),"FoodFallPerTickAssumingCategory",new[]{typeof(HungerCategory),typeof(bool)});
  Check(Harmony.GetPatchInfo(food).Postfixes.Any(p=>p.owner==hungerHarmony.Id),"Verified actual food fall hook");
  Console.WriteLine("OK AP15.1 native BodyType conflicts, VEF offsets +60/+30 and dodge -/+0.25, two projectile interception paths, direct-hit dodge path, universal food fall hook");
 }
}
