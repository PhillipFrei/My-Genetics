using System;
using System.Collections.Generic;
namespace MHGenetics;
// Native GeneDef identities and fallback values; no persistent custom classes.
public static class BodyCatalog {
 public const string Huge="MH_Body_Huge",Slender="MH_Body_Slender";
 public const float CosmeticOffset=0.6f,NativeVisualScale=1.6f,CaravanBonus=30f,RangedDodgeOffset=-0.25f;
 public static IReadOnlyList<string> GeneIds {get;}=Array.AsReadOnly(new[]{Huge,Slender});
 public static bool Contains(string id)=>id==Huge||id==Slender;
 public static float Carry(float original,bool huge)=>huge&&original>0?original+CaravanBonus:original;
 public static float Intercept(float chance,bool huge)=>huge?chance*(1-RangedDodgeOffset):chance;
}
