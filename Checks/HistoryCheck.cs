using System;
using MHGenetics;
class CheckHistory {
 static void Main(){
  var a=new GeneticHistory(null);var b=new GeneticHistory(null);
  var rule=new Rule();var key="pawn1/"+rule.uid;
  if(!a.Eligible(key,false))throw new Exception();
  a.Record(key,"initial");rule.name="new";
  if(a.Eligible("pawn1/"+rule.uid,false)||!a.Eligible(key,true)||!b.Eligible(key,false)||!a.Eligible("pawn2/"+rule.uid,false)||!a.Eligible("pawn1/"+new Rule().uid,false))throw new Exception();
  for(int i=0;i<1100;i++)a.Record("key"+i,i.ToString());
  if(a.log.Count!=1000||a.log[0]!="100"||a.Eligible(key,false)||a.done.Count!=1101)throw new Exception();
  Console.WriteLine("OK history isolation, rename, repeat, retention");
 }
}
