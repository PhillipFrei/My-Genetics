using System;
namespace MHGenetics;
// Keep the distribution add-on independent of the definitions and runtime
// classes of the old and new distributors. Ordinary third-party genes remain
// available, including those with their own permanent gene classes.
public static class GenePolicy {
 static bool Same(string a,string b)=>string.Equals(a,b,StringComparison.OrdinalIgnoreCase);
 public static bool IsLegacyPlaceholder(string id)=>Same(id,"MH_RandomPawnGenes_3to5");
 public static bool IsOwnPackage(string packageId)=>Same(packageId,"mh.pawngenetics");
 public static bool IsDistributionPackage(string packageId)=>
  IsOwnPackage(packageId)||Same(packageId,"mh.randompawngenetics")||
  Same(packageId,"halicade.randomgeneticsfw");
 public static bool IsDistributionType(Type type){
  for(var t=type;t!=null;t=t.BaseType){
   string name=t.Assembly.GetName().Name;
   if(Same(name,"MH_Pawn_Genetics")||Same(name,"HALI_RandomGenetics")||Same(name,"RSGDef"))return true;
   string ns=t.Namespace??"";
   if(Same(ns,"HALI_RandomGenetics")||ns.StartsWith("HALI_RandomGenetics.",StringComparison.OrdinalIgnoreCase))return true;
  }
  return false;
 }
 public static bool IsAllowed(string defName,string packageId,Type geneClass)=>
  !string.IsNullOrWhiteSpace(defName)&&!IsLegacyPlaceholder(defName)&&
  !IsDistributionPackage(packageId)&&!IsDistributionType(geneClass);
}
