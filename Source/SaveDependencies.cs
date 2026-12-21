using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Xml;
namespace MHGenetics;

public enum DependencySource { Definition, CustomClass, ObjectReference }
public enum DependencyContext { Unknown, Endogene, Xenogene, GeneSet, Genepack, Xenogerm, EmbryoOrPregnancy, CustomXenogerm, CustomXenotype, Xenotype, Ability, HealthEffect, Thing, PawnKind, Job, WorldObject, ThingFilter, HistoryComponent }
public enum DependencyArea { Other, Map, WorldPawnAlive, WorldPawnMothballed, WorldPawnDead, Corpse, WorldObject, Quest }
public sealed record DependencyFinding(DependencySource Source,DependencyContext Context,DependencyArea Area,string Identifier,int Count,string ExamplePath);
public sealed class DependencyInventory {
 public IReadOnlyList<DependencyFinding> Findings {get;}
 internal DependencyInventory(IEnumerable<DependencyFinding> findings)=>Findings=Array.AsReadOnly(findings
  .OrderBy(f=>f.Source).ThenBy(f=>f.Context).ThenBy(f=>f.Area).ThenBy(f=>f.Identifier,StringComparer.Ordinal).ToArray());
 public int Total=>Findings.Sum(f=>f.Count);
 public int Count(DependencySource source)=>Findings.Where(f=>f.Source==source).Sum(f=>f.Count);
 public int Unclassified=>Findings.Where(f=>f.Context==DependencyContext.Unknown).Sum(f=>f.Count);
}
public static class SaveDependencies {
 // Only native field shapes verified for RW 1.7. An unfamiliar or ambiguous
 // exact name remains a finding with Unknown context, never a cleanup instruction.
 static bool Tail(XmlNode n,params string[] innermostFirst){
  foreach(string name in innermostFirst){
   if(n==null||n.Name!=name)return false;
   n=n.ParentNode;
  }
  return true;
 }
 static bool Has(XmlNode n,string name){
  for(;n!=null;n=n.ParentNode)if(n.Name==name)return true;
  return false;
 }
 static DependencyArea Area(XmlNode n){
  for(XmlNode a=n;a!=null&&a.NodeType==XmlNodeType.Element;a=a.ParentNode){
   var cls=a.Attributes?["Class"]?.Value?.Split(',')[0].Trim();
   if(cls=="Corpse"||cls=="Verse.Corpse")return DependencyArea.Corpse;
  }
  if(Has(n,"worldPawns")){
   if(Has(n,"pawnsDead"))return DependencyArea.WorldPawnDead;
   if(Has(n,"pawnsMothballed"))return DependencyArea.WorldPawnMothballed;
   if(Has(n,"pawnsAlive"))return DependencyArea.WorldPawnAlive;
  }
  if(Has(n,"questManager"))return DependencyArea.Quest;
  if(Has(n,"maps"))return DependencyArea.Map;
  if(Has(n,"worldObjects"))return DependencyArea.WorldObject;
  return DependencyArea.Other;
 }
 static DependencyContext Shape(XmlNode n){
  if(Tail(n,"def","li","endogenes","genes"))return DependencyContext.Endogene;
  if(Tail(n,"def","li","xenogenes","genes"))return DependencyContext.Xenogene;
  if(Tail(n,"li","genes","geneSet")){
   // Native GeneSet serialization is shared by containers and pregnancy.
   return ScalarValue(n.ParentNode?.ParentNode?.ParentNode?["def"]) switch{
    "Genepack"=>DependencyContext.Genepack,
    "Xenogerm"=>DependencyContext.Xenogerm,
    "HumanEmbryo" or "Pregnant"=>DependencyContext.EmbryoOrPregnancy,
    _=>DependencyContext.GeneSet
   };
  }
  if(Tail(n,"li","genes","li","genesets","li","customXenogerms","customXenogermDatabase"))return DependencyContext.CustomXenogerm;
  if(Tail(n,"li","genes","li","customXenotypes")||Tail(n,"li","genes","customXenotype"))return DependencyContext.CustomXenotype;
  if(Tail(n,"xenotype","genes"))return DependencyContext.Xenotype;
  if(Tail(n,"def","li","abilities"))return DependencyContext.Ability;
  if(Tail(n,"def","li","hediffs","hediffSet"))return DependencyContext.HealthEffect;
  if(Tail(n,"def","curJob","jobs")||Tail(n,"def","job","li","jobs","jobQueue")||
     Tail(n,"def","li","jobs","jobQueue"))return DependencyContext.Job;
  if(Tail(n,"def","li","worldObjects","worldObjects"))return DependencyContext.WorldObject;
  if(Tail(n,"li","allowedDefs","filter"))return DependencyContext.ThingFilter;
  if(n.Name=="kindDef"&&n.ParentNode?["id"]!=null&&n.ParentNode["def"]!=null)return DependencyContext.PawnKind;
  if(n.Name=="def"&&n.ParentNode?["id"]!=null)return DependencyContext.Thing;
  return DependencyContext.Unknown;
 }
 static string ExpectedType(DependencyContext context)=>context switch{
  DependencyContext.Endogene or DependencyContext.Xenogene or DependencyContext.GeneSet or DependencyContext.Genepack or DependencyContext.Xenogerm or DependencyContext.EmbryoOrPregnancy or DependencyContext.CustomXenogerm or DependencyContext.CustomXenotype=>"Verse.GeneDef",
  DependencyContext.Xenotype=>"RimWorld.XenotypeDef",
  DependencyContext.Ability=>"RimWorld.AbilityDef",
  DependencyContext.HealthEffect=>"Verse.HediffDef",
  DependencyContext.Thing or DependencyContext.ThingFilter=>"Verse.ThingDef",
  DependencyContext.PawnKind=>"Verse.PawnKindDef",
  DependencyContext.Job=>"Verse.JobDef",
  DependencyContext.WorldObject=>"RimWorld.WorldObjectDef",
  _=>null
 };
 static string Path(XmlNode n,string attribute=null){
  var names=new Stack<string>();
  for(;n!=null&&n.NodeType==XmlNodeType.Element;n=n.ParentNode)names.Push(n.Name);
  return "/"+string.Join("/",names)+(attribute==null?"":"/@"+attribute);
 }
 // Iterative traversal avoids recursion in deeply nested mod save data.
 static IEnumerable<XmlNode> Elements(XmlNode root){
  for(XmlNode n=root;n!=null;){
   if(n.NodeType==XmlNodeType.Element)yield return n;
   if(n.FirstChild!=null){n=n.FirstChild;continue;}
   while(n!=root&&n.NextSibling==null)n=n.ParentNode;
   if(n==root)yield break;
   n=n.NextSibling;
  }
 }
 static bool Scalar(XmlNode n){
  for(XmlNode c=n.FirstChild;c!=null;c=c.NextSibling)if(c.NodeType==XmlNodeType.Element)return false;
  return true;
 }
 static string ScalarValue(XmlNode n)=>n==null||!Scalar(n)?null:n.InnerText.Trim();
 static string ObjectId(XmlNode owner,DependencyContext context){
  if(owner==null)return null;
  if(context==DependencyContext.Thing||context==DependencyContext.PawnKind){
   var id=ScalarValue(owner["id"]);
   return string.IsNullOrEmpty(id)?"": "Thing_"+id;
  }
  (string field,string prefix)=context switch{
   DependencyContext.Endogene or DependencyContext.Xenogene=>("loadID","Gene_"),
   DependencyContext.Ability=>("Id","Ability_"),
   DependencyContext.HealthEffect=>("loadID","Hediff_"),
   DependencyContext.Job=>("loadID","Job_"),
   DependencyContext.WorldObject=>("ID","WorldObject_"),
   _=>(null,null)
  };
  if(field==null)return null;
  var raw=ScalarValue(owner[field]);
  return int.TryParse(raw,NumberStyles.None,CultureInfo.InvariantCulture,out int idNumber)?prefix+idNumber.ToString(CultureInfo.InvariantCulture):null;
 }
 static bool MentionsOwnGenericArgument(string value){
  if(string.IsNullOrEmpty(value)||!value.Contains('['))return false;
  // Scribe emits generic Type.ToString(); an outer foreign generic may
  // still depend on a mode-owned argument. Count it as unknown, not as an
  // owned object. Own runtime types must use the MHGenetics namespace.
  int i=0;
  while((i=value.IndexOf("MHGenetics.",i,StringComparison.OrdinalIgnoreCase))>=0){
   int previous=i-1;
   while(previous>=0&&char.IsWhiteSpace(value[previous]))previous--;
   if(previous>=0&&(value[previous]=='['||value[previous]==','))return true;
   i+="MHGenetics.".Length;
  }
  return false;
 }
 public static DependencyInventory Scan(XmlNode game,DefinitionRegistry registry){
  if(game==null)throw new ArgumentNullException(nameof(game));
  var types=(registry?.Entries??Array.Empty<RegisteredDefinition>()).GroupBy(e=>e.Key.DefName,StringComparer.Ordinal)
   .ToDictionary(g=>g.Key,g=>g.Select(e=>e.Key.TypeName).ToHashSet(StringComparer.Ordinal),StringComparer.Ordinal);
  var found=new Dictionary<(DependencySource,DependencyContext,DependencyArea,string),(int Count,string Path)>();
  var ids=new Dictionary<string,DependencyContext>(StringComparer.Ordinal);
  void Add(DependencySource source,DependencyContext context,XmlNode node,string value,string attr=null){
   var key=(source,context,Area(node),value);
   if(found.TryGetValue(key,out var old))found[key]=(old.Count+1,old.Path);
   else found.Add(key,(1,Path(node,attr)));
  }
  void RegisterId(XmlNode node,DependencyContext context){
   var id=ObjectId(node,context);
   if(string.IsNullOrEmpty(id))return;
   if(ids.TryGetValue(id,out var prior)&&prior!=context)ids[id]=DependencyContext.Unknown;
   else ids.TryAdd(id,context);
  }
  foreach(XmlNode n in Elements(game)){
   var cls=n.Attributes?["Class"]?.Value;
   bool ownClass=UninstallAudit.IsOwnClass(cls);
   if(ownClass||MentionsOwnGenericArgument(cls)){
    var def=n["def"];
    var context=!ownClass||def==null?DependencyContext.Unknown:Shape(def);
    if(Tail(n,"li","components","game")&&cls.Split(',')[0].Trim()==HistoryCodec.LegacyClass)
     context=DependencyContext.HistoryComponent;
    Add(DependencySource.CustomClass,context,n,cls.Trim(),"Class");
    // A mod-owned class may hold persistent state even with an external def.
    if(ownClass)RegisterId(n,context);
   }
   if(types.Count==0)continue;
   foreach(XmlAttribute a in n.Attributes){
    var value=a.Value.Trim();
    if(a.Name!="Class"&&types.ContainsKey(value))Add(DependencySource.Definition,DependencyContext.Unknown,n,value,a.Name);
   }
   if(!Scalar(n))continue;
   var text=n.InnerText.Trim();
   if(!types.TryGetValue(text,out var knownTypes))continue;
   var shape=Shape(n);
   var contextOfDef=knownTypes.Contains(ExpectedType(shape)??"")?shape:DependencyContext.Unknown;
   Add(DependencySource.Definition,contextOfDef,n,text);
   RegisterId(n.ParentNode,contextOfDef);
  }
  if(ids.Count>0){
   // A second pass also finds refs serialized earlier than the defining object.
   foreach(XmlNode n in Elements(game)){
    foreach(XmlAttribute a in n.Attributes)
     if(a.Name!="Class"&&ids.TryGetValue(a.Value.Trim(),out var attrContext))
      Add(DependencySource.ObjectReference,attrContext,n,a.Value.Trim(),a.Name);
    if(Scalar(n)){
     var value=n.InnerText.Trim();
     if(ids.TryGetValue(value,out var context))
      Add(DependencySource.ObjectReference,context,n,value);
    }
   }
  }
  return new DependencyInventory(found.Select(p=>new DependencyFinding(p.Key.Item1,p.Key.Item2,p.Key.Item3,p.Key.Item4,p.Value.Count,p.Value.Path)));
 }
}
