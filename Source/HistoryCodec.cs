using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Xml;
namespace MHGenetics;
public static class HistoryCodec {
 public const string Tag="mhPawnGeneticsHistoryV1";
 public const string LegacyClass="MHGenetics.GeneticHistory";
 public const int Limit=1000;
 sealed class Data {
  public int Version {get;set;}
  public string[] Processed {get;set;}
  public string[] Recent {get;set;}
 }
 public static string Encode(GeneticHistory h){
  if(h.LoadFailed)return h.UnreadPayload;
  if(h.done.Count==0&&h.log.Count==0)return null;
  return JsonSerializer.Serialize(new Data{
   Version=1,Processed=h.done.OrderBy(x=>x,StringComparer.Ordinal).ToArray(),
   Recent=h.log.TakeLast(Limit).ToArray()
  });
 }
 static GeneticHistory Failed(string payload)=>new(){LoadFailed=true,UnreadPayload=payload};
 public static GeneticHistory Decode(string payload){
  if(payload==null)return new();
  try{
   var d=JsonSerializer.Deserialize<Data>(payload);
   if(d==null||d.Version!=1||d.Processed==null||d.Recent==null||
      d.Processed.Any(string.IsNullOrEmpty)||d.Recent.Any(s=>s==null))return Failed(payload);
   return new GeneticHistory{
    done=new HashSet<string>(d.Processed,StringComparer.Ordinal),
    log=d.Recent.TakeLast(Limit).ToList()
   };
  }catch(JsonException){return Failed(payload);}
 }
 static bool Legacy(XmlNode node){
  var value=node.Attributes?["Class"]?.Value;
  return value!=null&&value.Split(',')[0].Trim()==LegacyClass;
 }
 static IEnumerable<string> LegacyList(XmlNode parent,string name){
  var list=parent[name];
  if(list==null||string.Equals(list.Attributes?["IsNull"]?.Value,"True",StringComparison.OrdinalIgnoreCase))yield break;
  foreach(XmlNode child in list.ChildNodes){
   if(child.NodeType!=XmlNodeType.Element)continue;
   if(child.Name!="li"||child.ChildNodes.Cast<XmlNode>().Any(n=>n.NodeType==XmlNodeType.Element))
    throw new FormatException("Unexpected legacy history list");
   yield return child.InnerText;
  }
 }
 // This mutates only the XML DOM already loaded into memory, before vanilla
 // Scribe attempts to construct the now-removed GameComponent.
 public static GeneticHistory ReadAndMigrate(XmlNode gameNode,string payload,out int migrated){
  migrated=0;
  if(gameNode==null)return Failed("{\"Version\":0,\"Error\":\"Missing game XML node\"}");
  var legacy=gameNode.SelectNodes("components/li").Cast<XmlNode>().Where(Legacy).ToArray();
  GeneticHistory h;
  if(payload!=null)h=Decode(payload); // current format is authoritative
  else{
   h=new GeneticHistory();
   try{
    foreach(var node in legacy){
     foreach(var key in LegacyList(node,"mhGeneticsProcessed")){
      if(string.IsNullOrEmpty(key))throw new FormatException("Empty history key");
      h.done.Add(key);
     }
     h.log.AddRange(LegacyList(node,"mhGeneticsLog"));
    }
    if(h.log.Count>Limit)h.log.RemoveRange(0,h.log.Count-Limit);
   }catch(FormatException){
    // Retain unread legacy payload as plain JSON for recovery, never as an XML
    // component. Prevent automatic and manual redistribution for this save.
    h=Failed(JsonSerializer.Serialize(new{Version=0,UnreadLegacy=legacy.Select(n=>n.InnerXml).ToArray()}));
   }
  }
  foreach(var node in legacy){node.ParentNode.RemoveChild(node);migrated++;}
  return h;
 }
}
