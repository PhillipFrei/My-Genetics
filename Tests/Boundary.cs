using System;
using System.Runtime.CompilerServices;
using MHGenetics;

internal static class Boundary {
 [ModuleInitializer]
 internal static void Verify(){
  var pool=new[]{new Choice("a",2),new Choice("b",1)};
  Engine.Apply(Array.Empty<Choice>(),pool,0,0,n=>0,id=>throw new Exception("Unexpected draw"));
  for(int i=0;i<3;i++){
   string selected=null;
   Engine.Apply(Array.Empty<Choice>(),pool,1,1,n=>n==1?0:i,id=>{selected=id;return true;});
   if(selected!=(i<2?"a":"b")) throw new Exception("Incorrect weight");
  }
 }
}
