using System;
using System.Linq;
using System.Text;
using HarmonyLib;
using RimWorld;
using Verse;
namespace MHGenetics;
// One shared caravan transport provider for body and carry genes. VEF's
// own stat worker calls the original MassUtility.Capacity for the base; never
// also patch that method in VEF mode, otherwise the bonus would be counted twice.
public static class CaravanEffects {
 internal const string VefPackage="oskarpotocki.vanillafactionsexpanded.core";
 static GeneDef huge,slender,strength,unstrength;
 static GeneDef[] tiers=Array.Empty<GeneDef>();
 static volatile bool ready;
 public static bool Ready=>ready;
 public static string Mode {get;private set;}="unavailable";
 static bool Active(Pawn p,GeneDef d)=>d!=null&&p?.genes!=null&&p.genes.HasActiveGene(d);
 static GeneDef OwnGene(string id,ModContentPack pack){
  var g=DefDatabase<GeneDef>.GetNamedSilentFail(id);
  return OwnDefinitionCatalog.IsRegisteredGene(g,pack,OwnDefinitionCatalog.Current)?g:null;
 }
 public static void Initialize(ModContentPack pack){
  ready=false;Mode="unavailable";
  huge=OwnGene(BodyCatalog.Huge,pack);slender=OwnGene(BodyCatalog.Slender,pack);tiers=CarryCatalog.GeneIds.Select(id=>OwnGene(id,pack)).ToArray();
  strength=OwnGene(SuperCatalog.Strength,pack);unstrength=OwnGene(SuperCatalog.Unstrength,pack);
  if(huge==null||slender==null||strength==null||unstrength==null||tiers.Any(g=>g==null)){Log.Warning("[MH Genetics] Caravan gene definitions unavailable; body and carry distribution blocked.");return;}
  try{
   if(ModsConfig.IsActive(VefPackage)){
    var stat=DefDatabase<StatDef>.GetNamedSilentFail("VEF_MassCarryCapacity");
    if(stat==null)throw new InvalidOperationException("VEF active, but VEF_MassCarryCapacity is missing");
    ConfigureVef(huge,slender,tiers,stat);Mode="VEF";
   }else{
    if(!InstallNative(new Harmony("mh.pawngenetics.caravan")))throw new InvalidOperationException("Native caravan hook unavailable");
    Mode="native";
   }
   ready=true;Log.Message("[MH Genetics] Shared caravan capacity provider: "+Mode);
  }catch(Exception e){ready=false;Mode="unavailable";Log.Error("[MH Genetics] Caravan effects unavailable; new body and carry distribution blocked. "+e);}
 }
 internal static void ConfigureVef(GeneDef h,GeneDef s,GeneDef[] staged,StatDef stat){
  if(staged==null||staged.Length!=3)throw new InvalidOperationException("Exactly three carry tiers required");
  var list=new[]{(Gene:h,Stat:stat,Value:BodyCatalog.HugeCaravanBonus),(Gene:s,Stat:stat,Value:BodyCatalog.SlenderCaravanBonus)}
   .Concat(staged.Select((g,i)=>(Gene:g,Stat:stat,Value:CarryCatalog.Bonus(i+1)))).ToArray();
  VefStatBridge.Apply(list);
 }
 internal static bool InstallNative(Harmony h){
  var method=AccessTools.Method(typeof(MassUtility),nameof(MassUtility.Capacity),new[]{typeof(Pawn),typeof(StringBuilder)});
  if(method==null||method.ReturnType!=typeof(float))return false;
  try{h.Patch(method,postfix:new HarmonyMethod(typeof(CaravanEffects),nameof(AddCapacity)));return true;}
  catch(Exception e){h.Unpatch(method,HarmonyPatchType.All,h.Id);Log.Error("[MH Genetics] Native caravan capacity hook installation failed: "+e);return false;}
 }
 static void Append(StringBuilder explanation,GeneDef gene,float bonus){
  if(explanation!=null&&gene!=null&&bonus>0)explanation.AppendLine().Append("  ").Append(gene.LabelCap.ToString()).Append(": +").Append(bonus.ToString("0")).Append(" kg");
 }
 static void AddCapacity(Pawn p,StringBuilder explanation,ref float __result){
  if(!Ready||__result<=0)return; // do not make a normally non-carrying pawn carry
  bool h=Active(p,huge),s=!h&&Active(p,slender);
  int tier=CarryCatalog.ActiveTier(Active(p,tiers[0]),Active(p,tiers[1]),Active(p,tiers[2]));
  __result=CarryCatalog.Capacity(__result,h,s,tier);
  if(h||s)Append(explanation,h?huge:slender,BodyCatalog.CaravanBonus(h,s));
  if(tier>0)Append(explanation,tiers[tier-1],CarryCatalog.Bonus(tier));
  bool strong=Active(p,strength),weak=!strong&&Active(p,unstrength);
  __result=SuperCatalog.CaravanCapacity(__result,strong,weak);
  if(explanation!=null&&(strong||weak))explanation.AppendLine().Append(strong?"  Super strength: ×20":"  Unsuper strength: -25 kg");
 }
}
