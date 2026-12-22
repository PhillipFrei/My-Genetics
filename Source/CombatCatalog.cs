using System;
using System.Collections.Generic;
namespace MHGenetics;
// Stable, explicitly owned identities. Never rename shipped DefNames.
public static class CombatCatalog {
 public static IReadOnlyList<string> GeneIds {get;}=Array.AsReadOnly(new[]{
  "MH_Combat_MeleeDamage_1",
  "MH_Combat_MeleeDamage_2",
  "MH_Combat_MeleeDamage_3",
  "MH_Combat_MeleeSpeed_1",
  "MH_Combat_MeleeSpeed_2",
  "MH_Combat_MeleeSpeed_3",
  "MH_Combat_MeleeAccuracy_1",
  "MH_Combat_MeleeAccuracy_2",
  "MH_Combat_MeleeAccuracy_3",
  "MH_Combat_RangedAccuracy_1",
  "MH_Combat_RangedAccuracy_2",
  "MH_Combat_RangedAccuracy_3",
  "MH_Combat_RangedSpeed_1",
  "MH_Combat_RangedSpeed_2",
  "MH_Combat_RangedSpeed_3",
  "MH_Combat_AimSpeed_1",
  "MH_Combat_AimSpeed_2",
  "MH_Combat_AimSpeed_3"
 });
}
