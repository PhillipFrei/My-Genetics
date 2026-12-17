using System;
using System.Collections.Generic;
using System.Linq;
namespace MHGenetics;
public record Choice(string Id,int Weight=1,int Chance=100);
public static class Engine {
 public static void Apply(IEnumerable<Choice> fixedGenes,IEnumerable<Choice> pool,int min,int max,Func<int,int> roll,Func<string,bool> add) {
  foreach(var g in fixedGenes.DistinctBy(x=>x.Id))
   if(g.Chance>=100 || roll(100)<g.Chance) add(g.Id);
  var list=pool.Where(x=>x.Weight>0).DistinctBy(x=>x.Id).ToList();
  int left=min+roll(max-min+1);
  while(left>0 && list.Count>0){
   int r=roll(list.Sum(x=>x.Weight));
   var pick=list.First(x=>(r-=x.Weight)<0);
   list.Remove(pick);
   if((pick.Chance>=100 || roll(100)<pick.Chance) && add(pick.Id)) left--;
  }
 }
}
