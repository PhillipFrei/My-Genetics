using System;
using System.Collections.Generic;
using System.Linq;
namespace MHGenetics;
public record Choice(string Id,int Weight=1,int Chance=100);
public static class Engine {
 // Topologically order only prerequisites explicitly selected as fixed entries.
 public static IEnumerable<Choice> OrderFixed(IEnumerable<Choice> entries,Func<string,string> prerequisite){
  var map=entries.DistinctBy(x=>x.Id).ToDictionary(x=>x.Id);
  var seen=new HashSet<string>();
  var chain=new Stack<Choice>();
  foreach(var entry in map.Values){
   var node=entry;
   while(node!=null&&seen.Add(node.Id)){
    chain.Push(node);
    string id=prerequisite(node.Id);
    node=id==null?null:map.GetValueOrDefault(id);
   }
   while(chain.Count>0)yield return chain.Pop();
  }
 }
 public static void Apply(IEnumerable<Choice> fixedGenes,IEnumerable<Choice> pool,int min,int max,Func<int,int> roll,Func<string,bool> add) {
  var fixedIds=new HashSet<string>();
  foreach(var g in fixedGenes)
   if(fixedIds.Add(g.Id)&&g.Chance>0&&(g.Chance>=100||roll(100)<g.Chance))add(g.Id);
  min=Math.Clamp(min,0,20000);
  max=Math.Clamp(max,min,20000);
  int left=min==max?min:min+roll(max-min+1);
  if(left==0)return;
  var list=pool.Where(x=>x.Weight>0&&x.Chance>0&&!fixedIds.Contains(x.Id)).DistinctBy(x=>x.Id).ToArray();
  if(list.Length==0)return;
  // A sum tree removes each draw in logarithmic time, even if every gene conflicts.
  int start=1;
  while(start<list.Length)start*=2;
  var sums=new int[start*2];
  for(int i=0;i<list.Length;i++)sums[start+i]=list[i].Weight;
  for(int i=start-1;i>0;i--)sums[i]=checked(sums[2*i]+sums[2*i+1]);
  while(left>0&&sums[1]>0){
   int r=roll(sums[1]),k=1;
   while(k<start){
    k*=2;
    if(r>=sums[k]){r-=sums[k];k++;}
   }
   var pick=list[k-start];
   for(;k>0;k/=2)sums[k]-=pick.Weight;
   if((pick.Chance>=100||roll(100)<pick.Chance)&&add(pick.Id))left--;
  }
 }
}
