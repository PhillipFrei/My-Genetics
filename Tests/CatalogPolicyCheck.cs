using System;
using System.Runtime.CompilerServices;
using MHGenetics;
internal static class CatalogPolicyCheck {
 static void Check(bool condition,string label){if(!condition)throw new Exception(label);}
 [ModuleInitializer]
 internal static void Verify(){
  var off=new CatalogActivation(false);
  var on=new CatalogActivation(true);
  Check(!off.Active&&off.RestartRequired(true)&&!off.RestartRequired(false),"Requested enable leaves session disabled");
  Check(on.Active&&on.RestartRequired(false)&&!on.RestartRequired(true),"Requested disable leaves session enabled");
  var own=new DefinitionKey("Verse.GeneDef","MH_TestGene");
  var absent=new DefinitionKey("Verse.GeneDef","MH_Absent");
  var unclassified=new DefinitionKey("Verse.GeneDef","MH_NotDeclared");
  var wrongRoute=new DefinitionKey("Verse.GeneDef","MH_WrongRoute");
  var registry=new DefinitionRegistry(new[]{own,unclassified,wrongRoute},new[]{
   new DefinitionDeclaration(own,CleanupRoute.GeneTracker),new DefinitionDeclaration(absent,CleanupRoute.GeneTracker),
   new DefinitionDeclaration(wrongRoute,CleanupRoute.HealthTracker)});
  Check(registry.ContainsDiscovered(own,CleanupRoute.GeneTracker),"Explicit native gene route");
  Check(!registry.ContainsDiscovered(absent,CleanupRoute.GeneTracker)&&!registry.ContainsDiscovered(unclassified,CleanupRoute.GeneTracker)&&!registry.ContainsDiscovered(wrongRoute,CleanupRoute.GeneTracker),"Reject missing, undeclared and wrong-route own defs");
  Check(!registry.ContainsDiscovered(new DefinitionKey("Verse.HediffDef",own.DefName),CleanupRoute.GeneTracker),"Reject wrong type");
  Check(GenePolicy.IsOwnPackage("MH.PawnGenetics")&&!GenePolicy.IsOwnPackage("MH.RandomPawnGenetics"),"Distinguish own and legacy package");
  Console.WriteLine("OK optional catalog activation snapshot, restart detection and exact classified registration");
 }
}
