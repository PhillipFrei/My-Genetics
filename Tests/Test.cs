using System;
using System.Collections.Generic;
using MHGenetics;
for(int seed=0;seed<10000;seed++){
 var r=new Random(seed);
 var result=new HashSet<string>();
 Engine.Apply(new[]{new Choice("fixed")},new Choice[]{new("bad"),new("a"),new("a"),new("b",2),new("c"),new("d"),new("e"),new("never",1,0)},3,5,r.Next,id=>id!="bad"&&result.Add(id));
 if(result.Count<4||result.Count>6||!result.Contains("fixed")||result.Contains("never"))throw new Exception();
}
Console.WriteLine("10000 OK");
