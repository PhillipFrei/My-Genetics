using System;
using System.Linq;
using System.Reflection;
using Verse;
using MHGenetics;
class CheckDefinitions {
 static void Main(){
  var vanilla=new GeneDef{defName="Robust",geneClass=typeof(Gene)};
  var modGene=new GeneDef{defName="OrdinaryGene",geneClass=typeof(OrdinaryGene)};
  var old=new GeneDef{defName="MH_RandomPawnGenes_3to5",geneClass=typeof(Gene)};
  var proxy=new GeneDef{defName="ThirdPartyRandomizer",geneClass=typeof(HALI_RandomGenetics.ProxyGene)};
  var extension=new GeneDef{defName="ExtendedRandomizer",geneClass=typeof(Gene),modExtensions=new(){new HALI_RandomGenetics.ProxyExtension()}};
  if(!GeneEligibility.IsAllowed(vanilla)||!GeneEligibility.IsAllowed(modGene)||GeneEligibility.IsAllowed(old)||GeneEligibility.IsAllowed(proxy)||GeneEligibility.IsAllowed(extension))throw new Exception("GeneDef classification");
  var p=Transfer.Decode("{\"name\":\"Imported\",\"items\":[{\"id\":\"Robust\"},{\"id\":\"MH_RandomPawnGenes_3to5\"}]}");
  var defs=new[]{vanilla,old,modGene,proxy,extension}.ToDictionary(g=>g.defName);
  var permitted=defs.Values.Where(GeneEligibility.IsAllowed).Select(g=>g.defName).ToHashSet();
  if(p.items.Count!=2||p.items.Count(i=>permitted.Contains(i.id))!=1)throw new Exception("Preserve imported configuration, reject proxy");
  var refs=typeof(GeneEligibility).Assembly.GetReferencedAssemblies().Select(a=>a.Name).ToArray();
  if(refs.Any(x=>x.Contains("RandomGenetics",StringComparison.OrdinalIgnoreCase)||x=="RSGDef"))throw new Exception("Unexpected framework reference");
  Console.WriteLine("OK GeneDef classification, import, independent assembly references");
 }
 class OrdinaryGene:Gene{}
}
namespace HALI_RandomGenetics {
 class ProxyGene:Gene{}
 class ProxyExtension:DefModExtension{}
}
