using System;
using MHGenetics;
class Check {
 static void Main(){
 var p=Transfer.Preset();
 p.items[0].fixedGene=true;p.items[1].chance=34;p.items[2].weight=77;
 var q=Transfer.Decode(Transfer.Encode(p));
 if(q.items.Count!=59||!q.items[0].fixedGene||q.items[1].chance!=34||q.items[2].weight!=77)throw new Exception();
 foreach(var bad in new[]{"{}","{\"items\":[{\"id\":\"x\",\"chance\":101}]}","{\"items\":[{\"id\":\"x\"},{\"id\":\"x\"}]}"}){
  try{Transfer.Decode(bad);throw new Exception();}catch(FormatException){}
 }
 var r=new Rule{xeno="X",faction="F",kind="K"};
 if(!r.Matches("X","K","F")||r.Matches("X","K",null)||r.Matches("X","Z","F")||r.Matches("Y","K","F"))throw new Exception();
 r.on=false;if(r.Matches("X","K","F"))throw new Exception();
 Console.WriteLine("OK preset, JSON roundtrip, rejection, filters");
 }
}
