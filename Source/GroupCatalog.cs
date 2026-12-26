using System;
using System.Collections.Generic;
namespace MHGenetics;
// AP17.3b: gameplay arithmetic from the installed UIG 1.7 stages.
// IDs and implementation are ours; no VEF/EBSG types or serialized hediffs.
public static class GroupCatalog {
 public const string Worker="MH_Group_Worker",Eviscerator="MH_Group_Eviscerator";
 public const string OriginalWorker="UI_Group_Worker",OriginalEviscerator="UI_Eviscerator";
 public const string OriginalPackage="DombieTheZombie.Xenotypes.UIG";
 public const int WorkerCap=3,EvisceratorCap=5,RefreshTicks=60;
 public const float WorkerRadius=15f,EvisceratorRadius=4.9f;
 public static IReadOnlyList<string> GeneIds {get;}=Array.AsReadOnly(new[]{Worker,Eviscerator});
 public static IReadOnlyList<string> StatIds {get;}=Array.AsReadOnly(new[]{"WorkSpeedGlobal","MeleeHitChance","MeleeDodgeChance","MeleeCooldownFactor","AimingDelayFactor"});
 public static bool Contains(string id)=>id==Worker||id==Eviscerator;
 public static float WorkerFactor(int allies)=>allies<=0?.8f:1f+.1f*Math.Min(allies,WorkerCap);
 public static float EvisceratorFactor(int enemies,bool cooldown)=>1f+(cooldown?-.1f:.1f)*Math.Clamp(enemies,0,EvisceratorCap);
 public static bool AllyEligible(bool sameFaction,bool humanlike,bool dead,bool self,bool spawned)=>spawned&&!dead&&!self&&sameFaction&&humanlike;
 public static bool EnemyEligible(bool hostileToCarrier,bool dead,bool self,bool spawned)=>spawned&&!dead&&!self&&hostileToCarrier;
 // The framework uses distance strictly below the configured radius.
 public static bool InsideRadius(int dx,int dz,float radius)=>(double)dx*dx+(double)dz*dz<(double)radius*radius;
 public static bool Fresh(int sampledTick,int now,int sampledMap,int currentMap,bool sampledWorker,bool sampledEnemy,bool worker,bool enemy)=>
  sampledMap==currentMap&&sampledWorker==worker&&sampledEnemy==enemy&&now>=sampledTick&&(long)now-sampledTick<RefreshTicks;
 public static float Factor(string stat,bool worker,bool enemy,int allies,int enemies,bool onMap){
  if(!onMap)return 1f;
  return stat switch {
   "WorkSpeedGlobal" when worker=>WorkerFactor(allies),
   "MeleeHitChance" or "MeleeDodgeChance" when enemy=>EvisceratorFactor(enemies,false),
   "MeleeCooldownFactor" or "AimingDelayFactor" when enemy=>EvisceratorFactor(enemies,true),
   _=>1f
  };
 }
}
