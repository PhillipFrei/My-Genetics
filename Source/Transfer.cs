using System;
using System.Linq;
using System.IO;
using System.Text.Json;
using Verse;
using UnityEngine;
namespace MHGenetics;
public static class Transfer {
 static readonly JsonSerializerOptions format=new(){IncludeFields=true,WriteIndented=true};
 public static string Encode(Pool p)=>JsonSerializer.Serialize(p,format);
 public static Pool Decode(string s){
  if(string.IsNullOrWhiteSpace(s)||s.Length>4000000)throw new FormatException();
  using var doc=JsonDocument.Parse(s);
  if(!doc.RootElement.TryGetProperty("items",out _))throw new FormatException();
  var p=JsonSerializer.Deserialize<Pool>(s,format);
  if(string.IsNullOrWhiteSpace(p.name)||p.name.Length>200||p.name.Any(char.IsControl)||p.items==null||p.items.Count>20000||
    p.items.Any(i=>string.IsNullOrWhiteSpace(i?.id)||i.id.Length>512||i.id.Any(char.IsControl)||i.weight<1||i.weight>100||i.chance<0||i.chance>100)||
    p.items.Select(i=>i.id).Distinct().Count()!=p.items.Count)throw new FormatException();
  return p;
 }
 public static Pool Preset()=>new(){name="MH 59",items="Robust WoundHealing_Fast Immunity_Strong MoveSpeed_Quick MoveSpeed_VeryQuick Learning_Fast Mood_Optimist Superclotting DarkVision StrongStomach RobustDigestion TotalHealing KindInstinct Beauty_Pretty Beauty_Beautiful MinTemp_SmallDecrease MinTemp_LargeDecrease MaxTemp_SmallIncrease MaxTemp_LargeIncrease Mood_Sanguine WoundHealing_SuperFast Immunity_SuperStrong DG_MeleeSpeedGood DG_MeleeSpeedFast DG_MeleeChanceGood DG_MeleeChanceGreat DG_RangedAccuracyGood DG_RangedAccuracyGreat DG_RangedCooldownGood DG_RangedCooldownGreat DG_AimDelayGood DG_AimDelayGreat DG_PainThresholdHigh DG_PainThresholdVeryHigh DG_ProductivityGreat DG_VeryRobust DG_SuperRobust DG_SuperMeleeDamage DG_UltraImmunity Turn_Gene_LatentPsychic Turn_Gene_Duelist Turn_Gene_VariablePhenotype UI_Eviscerator UI_Lethal_Strikes UI_Group_Worker UI_Vivid_Memories UI_Trigger_Happy UI_Long_Lived UI_Water_Powered UI_Retract UI_Defensive_Stance UI_Hair_Trigger UI_Leap UI_Camouflage UI_Beckoning_Call UI_Keen_Reflexes UI_Foresight UI_CQC_Fighter KryptonianGene".Split(' ').Select(id=>new Item{id=id}).ToList()};
}
public partial class Entry {
 string status="";
 static string Folder=>Path.Combine(GenFilePaths.ConfigFolderPath,"MH_Pawn_Genetics");
 void Safe(Action a){
  try{a();}catch(Exception e){status=T("Fehler beim Datenaustausch · ","Transfer failed · ")+e.GetType().Name;}
 }
 void Import(Pool p){
  string stem=p.name;
  for(int n=2;cfg.pools.Any(x=>x.name==p.name);n++)p.name=stem+" ("+n+")";
  cfg.pools.Add(p);SelectPool(cfg.pools.Count-1);
  status=T("Importiert · ","Imported · ")+p.name;
 }
 void Exchange(Pool p){
  Menu(new[]{T("Vorlage MH 59 hinzufügen","Add MH 59 preset"),T("Aus Zwischenablage importieren","Paste from clipboard"),T("In Zwischenablage kopieren","Copy to clipboard"),T("JSON-Datei importieren","Import JSON file"),T("JSON-Datei exportieren","Export JSON file")},i=>Safe(()=>{
   if(i==0){Import(Transfer.Preset());return;}
   if(i==1){Import(Transfer.Decode(GUIUtility.systemCopyBuffer));return;}
   if(i==2){GUIUtility.systemCopyBuffer=Transfer.Encode(p);status=T("Kopiert","Copied");return;}
   Directory.CreateDirectory(Folder);
   if(i==3){
    var paths=Directory.GetFiles(Folder,"*.json").OrderByDescending(File.GetLastWriteTimeUtc).ToArray();
    if(paths.Length==0){status=T("Keine Dateien · ","No files · ")+Folder;return;}
    Menu(paths.Select(f=>Path.GetFileName(f)),j=>Safe(()=>{
     var f=new FileInfo(paths[j]);
     if(f.Length>4000000||f.LinkTarget!=null)throw new FormatException();
     Import(Transfer.Decode(File.ReadAllText(f.FullName)));
    }));return;
   }
   var file=Path.Combine(Folder,"MH-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+".json");
   using(var writer=new StreamWriter(new FileStream(file,FileMode.CreateNew)))writer.Write(Transfer.Encode(p));
   status=file;
  }));
 }
}
