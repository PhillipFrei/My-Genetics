using System;
using System.Collections.Generic;
namespace MHGenetics;
// Three mutually exclusive native genes. Highest tier wins defensively if a
// foreign mod violates the native exclusivity rule.
public static class CarryCatalog {
 public const string Tier1="MH_Carry_Capacity_1",Tier2="MH_Carry_Capacity_2",Tier3="MH_Carry_Capacity_3";
 public const string ExclusionTag="MH_Carry_Capacity";
 public static IReadOnlyList<string> GeneIds {get;}=Array.AsReadOnly(new[]{Tier1,Tier2,Tier3});
 public static bool Contains(string id)=>id==Tier1||id==Tier2||id==Tier3;
 public static int ActiveTier(bool one,bool two,bool three)=>three?3:two?2:one?1:0;
 public static float Bonus(int tier)=>tier switch{1=>125f,2=>250f,3=>375f,_=>0f};
 public static float CombinedBonus(bool huge,bool slender,int tier)=>BodyCatalog.CaravanBonus(huge,slender)+Bonus(tier);
 public static float Capacity(float original,bool huge,bool slender,int tier)=>original>0?original+CombinedBonus(huge,slender,tier):original;
}
