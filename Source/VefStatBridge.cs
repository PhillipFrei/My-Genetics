using System;
using System.Linq;
using RimWorld;
using Verse;
namespace MHGenetics;
// Startup-only modifications of owned GeneDefs. Validate all requests before
// adding any. Never overwrite another mod's stat or add the same offset twice.
internal static class VefStatBridge {
 internal static void Apply(params (GeneDef Gene,StatDef Stat,float Value)[] requested){
  foreach(var x in requested){
   if(x.Gene==null||x.Stat==null)throw new InvalidOperationException("Missing optional VEF definition");
   var found=x.Gene.statOffsets?.Where(v=>v.stat==x.Stat).ToArray()??Array.Empty<StatModifier>();
   if(found.Length>1||found.Length==1&&Math.Abs(found[0].value-x.Value)>0.0001f)throw new InvalidOperationException("Conflicting existing gene stat "+x.Gene.defName+" / "+x.Stat.defName);
  }
  foreach(var x in requested){
   x.Gene.statOffsets??=new();
   if(!x.Gene.statOffsets.Any(v=>v.stat==x.Stat))x.Gene.statOffsets.Add(new StatModifier{stat=x.Stat,value=x.Value});
  }
 }
}
