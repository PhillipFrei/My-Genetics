using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using MHGenetics;
using Verse;
class HookInstallCheck {
 static void Check(bool v,string label){if(!v)throw new Exception(label);}
 static void Main(){
  var harmony=new Harmony("mh.ap1211.test");
  Check(HistoryStore.Install(harmony),"Native history patch installed");
  Check(CompatibilityMonitor.Install(harmony),"Native load guard installed");
  Check(UninstallSaveWatch.Install(harmony),"Native save watch installed");
  var expose=Harmony.GetPatchInfo(AccessTools.Method(typeof(Game),"ExposeSmallComponents",Type.EmptyTypes));
  var load=Harmony.GetPatchInfo(AccessTools.Method(typeof(Game),"LoadGame",Type.EmptyTypes));
  var generate=AccessTools.Method(typeof(PawnGenerator),"GenerateGenes");
  var after=AccessTools.Method(typeof(Entry),"After");
  Check(generate!=null&&after!=null,"Native generator and mod postfix found");
  harmony.Patch(generate,postfix:new HarmonyMethod(after));
  var generation=Harmony.GetPatchInfo(generate);
  Check(generation.Postfixes.Any(p=>p.owner==harmony.Id&&p.PatchMethod==after),"Pawn generation postfix registered");
  var save=Harmony.GetPatchInfo(AccessTools.Method(typeof(GameDataSaveLoader),"SaveGame",new[]{typeof(string)}));
  Check(expose.Prefixes.Any(p=>p.owner==harmony.Id&&p.PatchMethod.DeclaringType==typeof(HistoryStore)),"History prefix registered");
  Check(load.Prefixes.Any(p=>p.owner==harmony.Id)&&load.Finalizers.Any(p=>p.owner==harmony.Id),"Load guard registered");
  Check(save.Prefixes.Any(p=>p.owner==harmony.Id)&&save.Finalizers.Any(p=>p.owner==harmony.Id),"Save watch registered");
  Console.WriteLine("OK Harmony patches registered against local actual RimWorld methods (not invoked inside live world)");
 }
}
