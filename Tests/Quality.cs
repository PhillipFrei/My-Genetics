using System;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using MHGenetics;
internal static class Quality {
 [ModuleInitializer]
 internal static void Run(){
  var chain=Engine.OrderFixed(new Choice[]{new("c"),new("b"),new("a")},id=>id=="c"?"b":id=="b"?"a":null);
  if(string.Join("",chain.Select(g=>g.Id))!="abc")throw new Exception("Prerequisite order");
  if(Engine.OrderFixed(new Choice[]{new("a"),new("b")},id=>id=="a"?"b":"a").Count()!=2)throw new Exception("Cycle");
  for(int size=1;size<=32;size++){
   var pool=Enumerable.Range(1,size).Select(i=>new Choice(i.ToString(),i)).ToArray();
   var expected=pool.SelectMany(g=>Enumerable.Repeat(g.Id,g.Weight)).ToArray();
   for(int i=0;i<expected.Length;i++){
    string result=null;
    Engine.Apply(Array.Empty<Choice>(),pool,1,1,n=>i,id=>{result=id;return true;});
    if(result!=expected[i])throw new Exception("Incorrect weight");
   }
  }
  var seen=new HashSet<string>();
  var random=new Random(19);
  Engine.Apply(new[]{new Choice("skip",1,0)},Enumerable.Range(0,20000).Select(i=>new Choice(i.ToString(),i%100+1)).Append(new Choice("skip")),1,1,random.Next,id=>{
   if(id=="skip"||!seen.Add(id))throw new Exception("Double attempt");
   return false;
  });
  if(seen.Count!=20000)throw new Exception("Incomplete draw");
  Console.WriteLine("OK prerequisite order, cycles, weights, 20000 rejected candidates");
 }
}
