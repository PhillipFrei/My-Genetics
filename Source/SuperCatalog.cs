using System;
using System.Collections.Generic;
using System.Linq;
namespace MHGenetics;
public static class SuperCatalog {
 public const string Strength="MH_Super_Strength",Unstrength="MH_Unsuper_Strength",Healing="MH_Super_Healing",Durability="MH_Super_Durability",Intelligence="MH_Super_Intelligence";
 public static IReadOnlyList<string> Families {get;}=Array.AsReadOnly(new[]{"Strength","Speed","Perception","Persuasion","Precision","Intelligence","Healing","Durability"});
 public static IReadOnlyList<int> ReserveValues {get;}=Array.AsReadOnly(new[]{5,10,15,20,25,50});
 public static IReadOnlyList<string> ReserveIds {get;}=Array.AsReadOnly(Enumerable.Range(1,6).Select(i=>"MH_Metabolic_Reserve_"+i).ToArray());
 public static IReadOnlyList<string> GeneIds {get;}=Array.AsReadOnly(Families.SelectMany(f=>new[]{"MH_Super_"+f,"MH_Unsuper_"+f}).Concat(ReserveIds).ToArray());
 public static bool NeedsCaravan(string id)=>id==Strength||id==Unstrength;
 public static bool IsReserve(string id)=>ReserveIds.Contains(id);
 public static float CaravanCapacity(float value,bool super,bool unsuper)=>value<=0?0:Math.Max(0,super?value*20f:unsuper?value-25f:value);
 public static int StunTicks(int ticks,bool durability,bool intelligence)=>ticks<=0?ticks:Math.Max(1,(int)Math.Ceiling(ticks*(durability?.5:1)*(intelligence?.5:1)));
 public static float FertilityAgeFactor(float age)=>Math.Clamp((age-14f)/6f,0f,1f);
}
