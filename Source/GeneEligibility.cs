using System.Linq;
using Verse;
namespace MHGenetics;
public static class GeneEligibility {
 public static bool IsAllowed(GeneDef g)=>
  g!=null&&GenePolicy.IsAllowed(g.defName,g.modContentPack?.PackageId,g.geneClass)&&
  (g.modExtensions==null||!g.modExtensions.Any(e=>e!=null&&GenePolicy.IsDistributionType(e.GetType())));
}
