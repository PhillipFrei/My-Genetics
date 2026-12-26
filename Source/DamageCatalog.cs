using System;
using System.Collections.Generic;
using System.Linq;
namespace MHGenetics;
// Native damage factors, plus poison exposure and native stun duration rules.
// Indices are stable catalog identities; do not reorder the three variants.
public static class DamageCatalog {
 public const int Resistant=0,Immune=1,Weak=2;
 public static IReadOnlyList<string> Families {get;}=Array.AsReadOnly(new[]{"Fire","Cold","Blast","Toxin","Acid","EMP","Beam","Physical"});
 public static IReadOnlyList<string> Variants {get;}=Array.AsReadOnly(new[]{"Resistance","Immunity","Weakness"});
 public static IReadOnlyList<float> Multipliers {get;}=Array.AsReadOnly(new[]{0.5f,0f,4f});
 public static IReadOnlyList<string> ToxinIds {get;}=Array.AsReadOnly(Variants.Select(v=>Id("Toxin",v)).ToArray());
 public static IReadOnlyList<string> StunIds {get;}=Array.AsReadOnly(Enumerable.Range(1,3).Select(i=>"MH_Stun_Resistance_"+i).ToArray());
 public static IReadOnlyList<string> GeneIds {get;}=Array.AsReadOnly(Families.SelectMany(f=>Variants.Select(v=>Id(f,v))).Concat(StunIds).ToArray());
 public static string Id(string family,string variant)=>"MH_Damage_"+family+"_"+variant;
 public static bool IsToxin(string id)=>ToxinIds.Contains(id);
 public static bool IsStun(string id)=>StunIds.Contains(id);
 public static float Multiplier(int variant)=>variant>=0&&variant<Multipliers.Count?Multipliers[variant]:1f;
 // If another mod forces contradictory active genes, immunity wins, then resistance.
 public static int ActiveVariant(bool resist,bool immune,bool weak)=>immune?Immune:resist?Resistant:weak?Weak:-1;
 public static float ToxicResistance(float original,int variant){
  if(variant<0)return original;
  if(variant==Immune)return 1f;
  return 1f-Multiplier(variant)*Math.Max(0f,1f-original);
 }
 public static int ActiveStunTier(bool one,bool two,bool three)=>three?3:two?2:one?1:0;
 public static double StunFactor(int tier)=>tier switch{1=>0.5,2=>0.2,3=>0.1,_=>1.0};
 // Multiply all independent factors before rounding once. Positive native
 // durations remain at least one tick; no tier is complete immunity.
 public static int StunTicks(int ticks,bool durability,bool intelligence,int tier){
  if(ticks<=0)return ticks;
  return Math.Max(1,(int)Math.Ceiling(ticks*(durability?0.5:1)*(intelligence?0.5:1)*StunFactor(tier)));
 }
}
