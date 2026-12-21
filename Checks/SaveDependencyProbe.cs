using System;
using System.IO;
using System.Linq;
using MHGenetics;
// Read-only diagnostic of a real save with explicit fixture definitions.
// The caller chooses test names; this never declares them owned in the game.
class SaveDependencyProbe{
 static void Main(string[] args){
  if(args.Length<1)throw new ArgumentException("Usage: path.rws [TypeName:defName ...]");
  var keys=args.Skip(1).Select(a=>{
   int split=a.IndexOf(':');
   if(split<=0||split==a.Length-1)throw new ArgumentException("Expected fullTypeName:defName");
   return new DefinitionKey(a[..split],a[(split+1)..]);
  });
  var registry=new DefinitionRegistry(keys,Array.Empty<DefinitionDeclaration>());
  using var input=File.OpenRead(args[0]);
  var r=UninstallAudit.Scan(input,registry);
  Console.WriteLine("Read-only fixture audit: "+r.Dependencies.Total+" matches; own classes="+r.CustomClasses+"; known IDs="+r.DefinitionReferences+"; object refs="+r.Dependencies.Count(DependencySource.ObjectReference)+"; unclassified="+r.Dependencies.Unclassified);
  foreach(var f in r.Dependencies.Findings.Where(f=>f.Context==DependencyContext.Unknown).Take(20))Console.WriteLine("Unclassified: "+f.Identifier+" x"+f.Count+" "+f.ExamplePath);
  foreach(var g in r.Dependencies.Findings.GroupBy(f=>(f.Source,f.Context,f.Area)))Console.WriteLine(g.Key+": "+g.Sum(f=>f.Count));
 }
}
