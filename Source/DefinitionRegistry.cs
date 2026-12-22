using System;
using System.Collections.Generic;
using System.Linq;
namespace MHGenetics;

// A declaration documents the REQUIRED cleanup route, not a working handler.
// Unspecified denotes a new definition which still requires classification.
public enum CleanupRoute {
 Unspecified, GeneTracker, AbilityTracker, HealthTracker, ThingOrPawn,
 JobOrActivity, WorldOrMapState, NonPersistent
}
public sealed record DefinitionKey(string TypeName,string DefName);
public sealed record DefinitionDeclaration(DefinitionKey Key,CleanupRoute Route);
public sealed record RegisteredDefinition(DefinitionKey Key,CleanupRoute Route,bool Discovered);
public sealed class DefinitionRegistry {
 readonly HashSet<string> names;
 readonly Dictionary<DefinitionKey,CleanupRoute> discoveredRoutes;
 public IReadOnlyList<RegisteredDefinition> Entries {get;}
 public int DiscoveredCount {get;}
 public int UnclassifiedCount {get;}
 public int MissingCount {get;}
 public int KnownNameCount=>names.Count;
 public bool ContainsName(string name)=>name!=null&&names.Contains(name);
 public bool ContainsDiscovered(DefinitionKey key,CleanupRoute route)=>key!=null&&route!=CleanupRoute.Unspecified&&discoveredRoutes.TryGetValue(key,out var found)&&found==route;
 static void Validate(DefinitionKey key){
  if(key==null||string.IsNullOrWhiteSpace(key.TypeName)||string.IsNullOrWhiteSpace(key.DefName))
   throw new ArgumentException("Definition type and defName are required");
 }
 public DefinitionRegistry(IEnumerable<DefinitionKey> discovered,IEnumerable<DefinitionDeclaration> declared){
  var actual=new HashSet<DefinitionKey>();
  foreach(var k in discovered){Validate(k);actual.Add(k);}
  var manifest=new Dictionary<DefinitionKey,CleanupRoute>();
  foreach(var d in declared){
   if(d==null)throw new ArgumentException("Null definition declaration");
   Validate(d.Key);
   if(d.Route==CleanupRoute.Unspecified||!Enum.IsDefined(d.Route))
    throw new ArgumentException("A declaration needs an explicit cleanup route: "+d.Key);
   if(!manifest.TryAdd(d.Key,d.Route))
    throw new ArgumentException("Duplicate definition declaration: "+d.Key);
  }
  var all=actual.Concat(manifest.Keys).Distinct().OrderBy(k=>k.TypeName,StringComparer.Ordinal).ThenBy(k=>k.DefName,StringComparer.Ordinal);
  var entries=all.Select(k=>new RegisteredDefinition(k,manifest.GetValueOrDefault(k,CleanupRoute.Unspecified),actual.Contains(k))).ToArray();
  Entries=Array.AsReadOnly(entries);
  discoveredRoutes=entries.Where(e=>e.Discovered).ToDictionary(e=>e.Key,e=>e.Route);
  DiscoveredCount=entries.Count(e=>e.Discovered);
  UnclassifiedCount=entries.Count(e=>e.Route==CleanupRoute.Unspecified);
  MissingCount=entries.Count(e=>!e.Discovered);
  // Declared but absent definitions are still known for conservative save checks.
  names=entries.Select(e=>e.Key.DefName).ToHashSet(StringComparer.Ordinal);
 }
}
