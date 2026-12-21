using System;
using System.Runtime.CompilerServices;
using MHGenetics;
internal static class UninstallFlowCheck {
 static void Check(bool v,string label){if(!v)throw new Exception(label);}
 [ModuleInitializer]
 internal static void Verify(){
  var f=new UninstallFlow();var g=new object();var other=new object();
  var path="/save/new.rws";var stamp=new SaveStamp(path,100,1234,"valid");
  Check(f.Begin(g,path,false,true,true)==null,"Unarmed save rejected");
  f.Arm(g);
  Check(f.Begin(other,path,false,true,true)==null,"Different game rejected");
  Check(f.Begin(g,path,true,true,true)==null,"Existing filename rejected");
  Check(f.Begin(g,path,false,false,true)==null,"Not prepared rejected");
  Check(f.Begin(g,path,false,true,false)==null,"Autosave rejected");
  var attempt=f.Begin(g,path,false,true,true);
  Check(attempt!=null&&f.Begin(g,path,false,true,true)==null,"Reentrant save rejected");
  f.MarkOmitted(other);
  Check(!f.CanFinish(attempt),"Wrong game cannot attest history");
  f.Finish(attempt,stamp,true);Check(f.Candidate==null,"Missing history marker rejected");
  attempt=f.Begin(g,path,false,true,true);f.MarkOmitted(g);
  f.Finish(attempt,stamp,false);Check(f.Candidate==null,"Failed save rejected");
  attempt=f.Begin(g,path,false,true,true);f.MarkOmitted(g);
  f.Finish(attempt,stamp with {Path="/save/other.rws"},true);Check(f.Candidate==null,"Wrong path rejected");
  attempt=f.Begin(g,path,false,true,true);f.MarkOmitted(g);
  Check(f.CanFinish(attempt),"Native marker enables evidence");
  f.Finish(attempt,stamp,true);
  Check(f.Matches(g,stamp)&&!f.Matches(other,stamp)&&!f.Matches(g,stamp with {Sha256="changed"}),"Exact file and game only");
  Check(!f.Matches(g,stamp with {LastWriteUtcTicks=9999}),"Different file date rejected");
  Check(f.Begin(g,path,true,true,true)==null&&f.Candidate==null,"Overwrite invalidates prior audit");
  attempt=f.Begin(g,path,false,true,true);f.MarkOmitted(g);
  f.Reset();f.Finish(attempt,stamp,true);
  Check(f.Candidate==null&&!f.ArmedFor(g),"Session reset invalidates in-flight save");
  f.Arm(g);attempt=f.Begin(g,path,false,true,true);f.MarkOmitted(g);f.Finish(attempt,stamp,true);
  f.Arm(other);Check(f.Candidate==null&&!f.Matches(g,stamp),"Game change clears evidence");
  Console.WriteLine("OK guided uninstall: new save only, same game, history omission evidence, hash/stamp match, failed/overwritten/reset saves rejected");
 }
}
