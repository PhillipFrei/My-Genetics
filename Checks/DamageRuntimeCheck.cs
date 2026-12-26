using System;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using RimWorld;
using Verse;
using MHGenetics;
class DamageRuntimeCheck {
 static void Check(bool ok,string msg){if(!ok)throw new Exception(msg);}
 static int TokenOffset(MethodBase method,MethodBase target){
  var token=BitConverter.GetBytes(target.MetadataToken);var bytes=method.GetMethodBody()?.GetILAsByteArray();
  if(bytes==null||method.Module!=target.Module)return -1;
  for(int i=1;i<=bytes.Length-4;i++)if((bytes[i-1]==0x28||bytes[i-1]==0x6f)&&bytes.AsSpan(i,4).SequenceEqual(token))return i-1;
  return -1;
 }
 static void Main(string[] args){
  var owner=(ModContentPack)RuntimeHelpers.GetUninitializedObject(typeof(ModContentPack));
  var all=DamageCatalog.GeneIds.Select(id=>new GeneDef{defName=id,modContentPack=owner,geneClass=typeof(Gene)}).ToArray();
  for(int i=0;i<all.Length;i++)all[i].exclusionTags=new(){i<24?"MH_DamageFamily_"+DamageCatalog.Families[i/3]:"MH_Stun_Resistance"};
  var manifest=(DefinitionDeclaration[])typeof(OwnDefinitionCatalog).GetField("manifest",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
  Check(manifest.Length==96&&manifest.Select(d=>d.Key.DefName).Distinct().Count()==96&&manifest.Count(x=>x.Route==CleanupRoute.GeneTracker)==87,"Complete manifest: 96");
  var registry=OwnDefinitionCatalog.FromDefinitions(owner,all,manifest.Where(d=>all.Any(g=>g.defName==d.Key.DefName)));
  Check(registry.DiscoveredCount==27&&registry.UnclassifiedCount==0&&registry.MissingCount==0,"All native damage/stun declarations");
  for(int i=0;i<all.Length;i++){
   var g=all[i];var gene=(Gene)RuntimeHelpers.GetUninitializedObject(typeof(Gene));gene.def=g;
   Check(GeneEligibility.IsAllowed(g,new CatalogActivation(true),owner,registry)&&!GeneEligibility.IsAllowed(g,new CatalogActivation(false),owner,registry)&&NativeCleanup.SimplePawnGene(gene),"Catalog/cleanup "+g.defName);
   for(int j=0;j<all.Length;j++)if(i!=j)Check(g.ConflictsWith(all[j])==(i/3==j/3),"Native conflict "+g.defName+" / "+all[j].defName);
   // No accidental exclusions of already present MH Super/Unsuper families.
   foreach(var id in SuperCatalog.GeneIds){
    var other=new GeneDef{defName=id,exclusionTags=new(){"MH_SuperFamily_"+id.Split('_').Last()}};
    Check(!g.ConflictsWith(other)&&!other.ConflictsWith(g),"Independent Super family "+g.defName);
   }
  }
  var statTarget=AccessTools.Method(typeof(StatExtension),"GetStatValue",new[]{typeof(Thing),typeof(StatDef),typeof(bool),typeof(int)});
  var gasTarget=AccessTools.Method(typeof(GasUtility),"IsAffectedByExposure",new[]{typeof(Pawn)});
  var stunTarget=AccessTools.Method(typeof(StunHandler),"StunFor",new[]{typeof(int),typeof(Thing),typeof(bool),typeof(bool),typeof(bool)});
  Check(statTarget?.ReturnType==typeof(float)&&gasTarget?.ReturnType==typeof(bool)&&stunTarget?.ReturnType==typeof(void),"Native target signatures");
  // The actual native Pawn.PreApplyDamage method passes the damage factor to
  // DamageInfo.SetAmount before the health tracker notifies StunHandler.
  var pre=AccessTools.Method(typeof(Pawn),"PreApplyDamage",new[]{typeof(DamageInfo).MakeByRefType(),typeof(bool).MakeByRefType()});
  var factor=AccessTools.Method(typeof(Pawn_GeneTracker),"FactorForDamage",new[]{typeof(DamageInfo)});
  var healthPre=AccessTools.Method(typeof(Pawn_HealthTracker),"PreApplyDamage",new[]{typeof(DamageInfo),typeof(bool).MakeByRefType()});
  var notify=AccessTools.Method(typeof(StunHandler),"Notify_DamageApplied",new[]{typeof(DamageInfo)});
  Check(pre!=null&&factor!=null&&healthPre!=null&&notify!=null&&TokenOffset(pre,factor)>=0&&TokenOffset(pre,healthPre)>TokenOffset(pre,factor)&&TokenOffset(healthPre,notify)>=0,"EMP native damage factor precedes stun");
  if(args.Contains("--signatures-only")){
   Console.WriteLine("OK AP17.2 native definitions, conflicts, cleanup and target signatures/EMP call order (no live Harmony detours in this mode)");return;
  }
  var h=new Harmony("mh.ap172.nativecheck");
  Check((bool)typeof(DamageEffects).GetMethod("Install",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{h}),"Native toxin and gas hooks registrable");
  foreach(var target in new[]{AccessTools.Method(typeof(StatExtension),"GetStatValue",new[]{typeof(Thing),typeof(StatDef),typeof(bool),typeof(int)}),AccessTools.Method(typeof(GasUtility),"IsAffectedByExposure",new[]{typeof(Pawn)})}){
   Check(Harmony.GetPatchInfo(target).Owners.Contains(h.Id),"Hook registered "+target);
   h.Unpatch(target,HarmonyPatchType.All,h.Id);
  }
  Check((bool)typeof(SuperEffects).GetMethod("Install",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{h}),"Existing native stun hook still registrable");
  var stun=AccessTools.Method(typeof(StunHandler),"StunFor",new[]{typeof(int),typeof(Thing),typeof(bool),typeof(bool),typeof(bool)});
  Check(Harmony.GetPatchInfo(stun).Prefixes.Count(p=>p.owner==h.Id)==1,"Single shared native stun prefix");
  foreach(var target in new[]{stun,AccessTools.Method(typeof(Pawn_GeneTracker),"GeneTrackerTickInterval",new[]{typeof(int)}),AccessTools.Method(typeof(StatPart_FertilityByGenderAge),"AgeFactor",new[]{typeof(Pawn)})})h.Unpatch(target,HarmonyPatchType.All,h.Id);
  Console.WriteLine("OK AP17.2 native: 96 manifest, 27 definitions/conflict pairs, native cleanup, two toxin hooks and one shared stun prefix");
 }
}
