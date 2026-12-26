using System;
using System.Collections.Generic;
using System.Linq;
namespace MHGenetics;
// AP17.3 original design: time and pain factors do not require a hediff.
public static class ConditionalCatalog {
 public const string Sun="MH_Conditional_Sunbound",Moon="MH_Conditional_Moonbound",Pain="MH_Conditional_Painbound",Apparel="MH_Conditional_Apparelless",Weapon="MH_Conditional_Weaponless";
 public const string CelestialTag="MH_Conditional_Celestial";
 public static IReadOnlyList<string> GeneIds {get;}=Array.AsReadOnly(new[]{Sun,Moon,Pain,Apparel,Weapon});
 public static IReadOnlyList<string> PerformanceStats {get;}=Array.AsReadOnly(new[]{"MeleeDamageFactor","MeleeCooldownFactor","RangedCooldownFactor","AimingDelayFactor","MoveSpeed","InjuryHealingFactor","WorkSpeedGlobal"});
 public static bool Contains(string id)=>GeneIds.Contains(id);
 public static bool IsCooldown(string stat)=>stat=="MeleeCooldownFactor"||stat=="RangedCooldownFactor"||stat=="AimingDelayFactor";
 // Local day fraction. No day fraction available (e.g. unloaded world pawn): neutral.
 public static float CelestialFactor(bool sun,bool moon,float? fraction){
  if(!fraction.HasValue||!float.IsFinite(fraction.Value)||fraction.Value<0||fraction.Value>=1||sun==moon)return 1f;
  bool day=fraction.Value>=.25f&&fraction.Value<.75f;
  return day==sun?1.5f:.75f;
 }
 public static float PainFactor(bool active,float pain)=>active&&float.IsFinite(pain)?1+Math.Clamp(pain,0f,1f):1f;
 public static float Performance(bool sun,bool moon,float? fraction,bool pain,float painLevel)=>CelestialFactor(sun,moon,fraction)*PainFactor(pain,painLevel);
 public static float ScaleStat(float value,string stat,float factor)=>!PerformanceStats.Contains(stat)||factor<=0||factor==1||!float.IsFinite(value)||!float.IsFinite(factor)?value:IsCooldown(stat)?value/factor:value*factor;
 public static int ScaleProjectile(int damage,float factor)=>damage<=0||!float.IsFinite(factor)||factor<=0||factor==1?damage:(int)Math.Clamp(Math.Round(damage*(double)factor,MidpointRounding.AwayFromZero),1d,int.MaxValue);
 // One rank at 1.5x, two at 2.5x, one rank loss in the weak phase.
 public static int QualityLevel(int native,float factor)=>!float.IsFinite(factor)||factor==1?native:Math.Clamp(native+(factor>=2.5f?2:factor>=1.5f?1:factor<1f?-1:0),0,6);
 public static bool BlocksEquipment(bool apparelGene,bool weaponGene,bool isApparel,bool isWeapon)=>(apparelGene&&isApparel)||(weaponGene&&isWeapon);
 public const float WeaponDamage=3f,WeaponCooldown=.2f,BodyArmor=1f;
}
