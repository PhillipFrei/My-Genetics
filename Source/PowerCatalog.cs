using System;
using System.Collections.Generic;
using System.Linq;

namespace MHGenetics;
// AP17.4a: stand-alone, map-local super abilities. Stable IDs are distinct
// from the reference mod, and all saved objects use native game classes.
public static class PowerCatalog {
 public const string Stun="MH_Power_Stun",Attraction="MH_Power_Attraction",Dodge="MH_Power_Dodge",Blink="MH_Power_Blink",Teleport="MH_Power_Teleport",Flight="MH_Power_Flight",Gate="MH_Power_Gate",Rift="MH_Power_Rift";
 public const string StunAbility="MH_Ability_Stun",AttractionAbility="MH_Ability_Attraction",DodgeAbility="MH_Ability_Dodge",BlinkAbility="MH_Ability_Blink",TeleportAbility="MH_Ability_Teleport",GateAbility="MH_Ability_Gate",RiftAbility="MH_Ability_Rift",FlightAbility="MH_Ability_WorldFlight";
 public const string DodgeHediff="MH_Effect_Dodge";
 public static IReadOnlyList<string> GeneIds {get;}=Array.AsReadOnly(new[]{Stun,Attraction,Dodge,Blink,Teleport,Flight,Gate,Rift});
 public static IReadOnlyList<string> AbilityIds {get;}=Array.AsReadOnly(new[]{StunAbility,AttractionAbility,DodgeAbility,BlinkAbility,TeleportAbility,GateAbility,RiftAbility,FlightAbility});
 public static IReadOnlyList<string> WorldGeneIds {get;}=Array.AsReadOnly(new[]{Gate,Rift,Flight});
 public static IReadOnlyList<string> WorldAbilityIds {get;}=Array.AsReadOnly(new[]{GateAbility,RiftAbility,FlightAbility});
 public static bool IsWorldGene(string id)=>WorldGeneIds.Contains(id);
 public static bool IsWorldAbility(string id)=>WorldAbilityIds.Contains(id);
 // Native IsColonistPlayerControlled explicitly requires Spawned; it
 // cannot describe a colonist in a caravan. A caravan caster must be a
 // valid native owner, not a prisoner, slave or member of a different owner.
 public static bool WorldCasterAllowed(bool living,bool conscious,bool playerColonist,bool inMentalState,bool caravanOwner,bool spawned,bool mapControlled,bool playerCaravanMember)=>
  living&&conscious&&playerColonist&&!inMentalState&&caravanOwner&&(spawned?mapControlled:playerCaravanMember);
 public static int GroupRadius(string id)=>id==Gate?10:id==Rift?200:0;
 public static int WorldCooldown(string id)=>id==Rift?10000:1250;
 public static bool FlightInRange(float distance,float speed)=>float.IsFinite(distance)&&float.IsFinite(speed)&&distance>0&&speed>0&&distance<=4f*speed;
 public static bool GroupEligible(bool alive,bool spawned,bool animal,bool sameFaction,bool animalsSafe,int dx,int dz,int radius)=>
  alive&&spawned&&(!animal||sameFaction&&animalsSafe)&&(double)dx*dx+(double)dz*dz<=(double)radius*radius;
 public const int StunSeconds=10,StunCooldown=2500,AttractionSeconds=15,AttractionRadius=10,DodgeSeconds=42,BlinkMin=20,BlinkMax=30,TeleportRange=50;
 public static bool Contains(string id)=>GeneIds.Contains(id);
 public static bool TargetAllowed(bool alive,bool spawned,bool animal,bool sameFaction,bool mech)=>alive&&spawned&&!mech&&(!animal||sameFaction);
 public static string AbilityFor(string gene)=>gene switch{Stun=>StunAbility,Attraction=>AttractionAbility,Dodge=>DodgeAbility,Blink=>BlinkAbility,Teleport=>TeleportAbility,Gate=>GateAbility,Rift=>RiftAbility,Flight=>FlightAbility,_=>null};
}
