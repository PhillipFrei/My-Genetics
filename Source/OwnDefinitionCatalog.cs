using System;
using System.Collections.Generic;
using System.Linq;
using Verse;
using RimWorld;
namespace MHGenetics;
public static class OwnDefinitionCatalog {
 // AP14–17.3: explicit native catalog genes; retain identities for save auditing.
 // Each future definition must add a type + stable defName + required route
 // here, including hidden companion defs. Never declare a vanilla/mod def.
 // Keep retired IDs in the manifest until their migration is supported.
 static readonly DefinitionDeclaration[] manifest=CombatCatalog.GeneIds.Concat(BodyCatalog.GeneIds).Concat(CarryCatalog.GeneIds).Concat(SuperCatalog.GeneIds).Concat(DamageCatalog.GeneIds).Concat(ConditionalCatalog.GeneIds).Concat(GroupCatalog.GeneIds).Concat(PowerCatalog.GeneIds).Select(id=>
  new DefinitionDeclaration(new DefinitionKey(typeof(GeneDef).FullName,id),CleanupRoute.GeneTracker))
  .Concat(PowerCatalog.AbilityIds.Select(id=>new DefinitionDeclaration(new DefinitionKey(typeof(AbilityDef).FullName,id),CleanupRoute.AbilityTracker)))
  .Append(new DefinitionDeclaration(new DefinitionKey(typeof(HediffDef).FullName,PowerCatalog.DodgeHediff),CleanupRoute.HealthTracker)).ToArray();
 public const string PackageId="mh.pawngenetics";
 public static DefinitionRegistry Current {get;private set;}
 public static ModContentPack CurrentPack {get;private set;}
 public static bool IsOwned(Def def,ModContentPack pack)=>
  def!=null&&pack!=null&&ReferenceEquals(def.modContentPack,pack);
 // Only explicitly declared, present definitions owned by our *actual* pack
 // qualify. A matching prefix, package ID or an absent declaration is not enough.
 public static bool IsRegisteredGene(GeneDef gene,ModContentPack pack,DefinitionRegistry registry)=>
  IsOwned(gene,pack)&&registry!=null&&registry.ContainsDiscovered(new DefinitionKey(gene.GetType().FullName,gene.defName),CleanupRoute.GeneTracker);
 public static DefinitionRegistry FromDefinitions(ModContentPack pack,IEnumerable<Def> definitions,IEnumerable<DefinitionDeclaration> declarations){
  if(pack==null)throw new ArgumentNullException(nameof(pack));
  return new DefinitionRegistry(definitions.Where(d=>IsOwned(d,pack))
   .Select(d=>new DefinitionKey(d.GetType().FullName,d.defName)),declarations);
 }
 public static void Initialize(ModContentPack pack){
  Current=null;CurrentPack=null;
  try{
   if(!string.Equals(pack?.PackageIdPlayerFacing,PackageId,StringComparison.OrdinalIgnoreCase))
    throw new InvalidOperationException("Unexpected content pack for MH Pawn Genetics");
   // At the end of long events, the native Def databases are available.
   // Include the pack's own source Defs as well, conservatively retaining
   // IDs which may have been produced/overridden during loading.
   var all=pack.AllDefs.Concat(GenDefDatabase.AllDefTypesWithDatabases()
    .SelectMany(t=>GenDefDatabase.GetAllDefsInDatabaseForDef(t)));
   Current=FromDefinitions(pack,all,manifest);
   CurrentPack=pack;
   Log.Message("[MH Genetics] Definition registry: "+Current.DiscoveredCount+
    " owned definitions, "+Current.UnclassifiedCount+" unclassified, "+Current.MissingCount+" declared but absent.");
   if(Current.UnclassifiedCount>0)
    Log.Warning("[MH Genetics] Own definitions require cleanup classification. Full uninstall cleanup is not implemented.");
  }catch(Exception e){
   Current=null;CurrentPack=null;
   Log.Error("[MH Genetics] Definition registry unavailable; uninstall audit cannot establish absence of own references. "+e);
  }
 }
}
