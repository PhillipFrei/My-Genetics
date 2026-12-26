using System.Linq;
using Verse;
namespace MHGenetics;
public static class GeneEligibility {
 // Set once by Entry when the startup registry is ready. Off is the safe default.
 public static CatalogActivation Activation {get;internal set;}=new(false);
 public static bool IsAllowed(GeneDef g)=>IsAllowed(g,Activation,OwnDefinitionCatalog.CurrentPack,OwnDefinitionCatalog.Current)&&
  (!OwnDefinitionCatalog.IsOwned(g,OwnDefinitionCatalog.CurrentPack)||((!BodyCatalog.Contains(g.defName)||BodyEffects.Ready)&&(!(CarryCatalog.Contains(g.defName)||SuperCatalog.NeedsCaravan(g.defName))||CaravanEffects.Ready)&&((g.defName!=SuperCatalog.Healing&&g.defName!=SuperCatalog.Durability&&g.defName!=SuperCatalog.Intelligence)||SuperEffects.Ready)&&(!DamageCatalog.IsToxin(g.defName)||DamageEffects.Ready)&&(!DamageCatalog.IsStun(g.defName)||SuperEffects.StunReady)&&(!ConditionalCatalog.Contains(g.defName)||ConditionalEffects.Ready)&&(!GroupCatalog.Contains(g.defName)||GroupEffects.Ready)&&(!PowerCatalog.Contains(g.defName)||PowerEffects.Ready)&&(!PowerCatalog.IsWorldGene(g.defName)||WorldPowerEffects.Ready)));
 public static bool IsAllowed(GeneDef g,CatalogActivation activation,ModContentPack ownPack,DefinitionRegistry registry){
  if(g==null||string.IsNullOrWhiteSpace(g.defName)||GenePolicy.IsLegacyPlaceholder(g.defName))return false;
  if(OwnDefinitionCatalog.IsOwned(g,ownPack)||GenePolicy.IsOwnPackage(g.modContentPack?.PackageIdPlayerFacing)){
   // AP13 only permits ordinary native Gene instances, no custom extensions.
   // Later custom effects need explicit, separately verified cleanup support.
   return activation?.Active==true&&OwnDefinitionCatalog.IsRegisteredGene(g,ownPack,registry)&&
    g.geneClass==typeof(Gene)&&(g.modExtensions==null||g.modExtensions.Count==0);
  }
  return GenePolicy.IsAllowed(g.defName,g.modContentPack?.PackageId,g.geneClass)&&
   (g.modExtensions==null||!g.modExtensions.Any(e=>e!=null&&GenePolicy.IsDistributionType(e.GetType())));
 }
}
