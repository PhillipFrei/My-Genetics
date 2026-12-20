using System;
using System.Runtime.CompilerServices;
using MHGenetics;
internal static class PolicyChecks {
 [ModuleInitializer]
 internal static void Verify(){
  void Expect(bool allowed,string id,string owner,Type type){
   if(GenePolicy.IsAllowed(id,owner,type)!=allowed)throw new Exception("Gene policy failed: "+id+" / "+owner+" / "+type);
  }
  Expect(true,"Robust","ludeon.rimworld.biotech",typeof(object));
  Expect(true,"DG_SuperRobust","distraction.genes",typeof(OrdinaryGene));
  Expect(true,"ThirdPartyGene","third.party",null);
  Expect(false,"MH_RandomPawnGenes_3to5","third.party",typeof(object));
  Expect(false,"mh_randompawngenes_3TO5","third.party",typeof(object));
  Expect(false,"Any","MH.PawnGenetics",typeof(object));
  Expect(false,"Any","MH.RandomPawnGenetics",typeof(object));
  Expect(false,"Any","Halicade.RandomGeneticsFW",typeof(object));
  Expect(false,"CustomRandomizer","third.party",typeof(HALI_RandomGenetics.ApplyRandomGenes));
  Expect(false,"DerivedRandomizer","third.party",typeof(DerivedRandomizer));
  Expect(false,"",null,null);
  Console.WriteLine("OK independent gene policy, legacy and derived randomizers");
 }
 class OrdinaryGene{}
 class DerivedRandomizer:HALI_RandomGenetics.ApplyRandomGenes{}
}
namespace HALI_RandomGenetics { public class ApplyRandomGenes{} }
