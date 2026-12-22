using System;
using System.Collections.Generic;
namespace MHGenetics;
// Native GeneDef identities and fallback values; no persistent custom classes.
public static class BodyCatalog {
 public const string Huge="MH_Body_Huge",Slender="MH_Body_Slender";
 public const float CosmeticOffset=0.6f,NativeVisualScale=1.6f,HugeCaravanBonus=60f,SlenderCaravanBonus=30f,HugeRangedDodgeOffset=-0.25f,SlenderRangedDodgeOffset=0.25f,SlenderFoodFallFactor=0.2f;
 public static IReadOnlyList<string> GeneIds {get;}=Array.AsReadOnly(new[]{Huge,Slender});
 public static bool Contains(string id)=>id==Huge||id==Slender;
 public static float CaravanBonus(bool huge,bool slender)=>huge?HugeCaravanBonus:slender?SlenderCaravanBonus:0f;
 public static float Carry(float original,bool huge,bool slender)=>original>0?original+CaravanBonus(huge,slender):original;
 public static float RangedDodge(bool huge,bool slender)=>huge?HugeRangedDodgeOffset:slender?SlenderRangedDodgeOffset:0f;
 public static float Intercept(float chance,bool huge,bool slender)=>chance*(1-RangedDodge(huge,slender));
 public static float DirectDodgeChance(bool huge,bool slender)=>Math.Max(0,RangedDodge(huge,slender));
 public static float FoodFall(float original,bool slender)=>slender&&original>0?original*SlenderFoodFallFactor:original;
}
