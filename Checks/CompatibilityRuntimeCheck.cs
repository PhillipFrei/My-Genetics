using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml;
using MHGenetics;
using Verse;
class CompatibilityRuntimeCheck {
 static void Check(bool value,string label){if(!value)throw new Exception(label);}
 static void Main(string[] args){
  var vanilla=new Gene{def=new GeneDef{defName="Robust",geneClass=typeof(Gene)}};
  var ordinary=new OrdinaryGene{def=new GeneDef{defName="OrdinaryModGene",geneClass=typeof(OrdinaryGene)}};
  var old=new Gene{def=new GeneDef{defName="MH_RandomPawnGenes_3to5",geneClass=typeof(Gene)}};
  var proxy=new HALI_RandomGenetics.ProxyGene{def=new GeneDef{defName="OtherRandomizer",geneClass=typeof(HALI_RandomGenetics.ProxyGene)}};
  Check(!CompatibilityMonitor.IsPending(vanilla)&&!CompatibilityMonitor.IsPending(ordinary),"Normal gene");
  Check(CompatibilityMonitor.IsPending(old)&&CompatibilityMonitor.IsPending(proxy),"Pending distributor genes");
  var monitor=typeof(CompatibilityMonitor);
  var begin=monitor.GetMethod("BeginLoad",BindingFlags.NonPublic|BindingFlags.Static);
  var end=monitor.GetMethod("EndLoad",BindingFlags.NonPublic|BindingFlags.Static);
  object[] state={false};
  begin.Invoke(null,state);
  Check((bool)state[0]&&CompatibilityMonitor.Loading,"Load active");
  var exception=new InvalidOperationException("test");
  Check(ReferenceEquals(end.Invoke(null,new object[]{exception,state[0]}),exception)&&!CompatibilityMonitor.Loading,"Exception finalizer releases guard without hiding exception");
  Check(typeof(Game).GetMethod("LoadGame",BindingFlags.Instance|BindingFlags.Public,Type.EmptyTypes)!=null&&
   typeof(PawnGenerator).GetMethod("IsBeingGenerated",BindingFlags.Public|BindingFlags.Static)!=null,"Actual 1.7 API");
  Console.WriteLine("OK actual Gene objects, load guard and 1.7 API");
  foreach(string file in args){
   var doc=new XmlDocument();doc.Load(file);var root=doc.DocumentElement["game"];
   var watch=Stopwatch.StartNew();var scan=CompatibilityPolicy.ScanSave(root);watch.Stop();
   Console.WriteLine(Path.GetFileName(file)+": "+scan.LegacyDefReferences+" legacy references, "+scan.FrameworkClassReferences+" framework classes, scan "+watch.ElapsedMilliseconds+"ms");
  }
 }
 class OrdinaryGene:Gene{}
}
namespace HALI_RandomGenetics {class ProxyGene:Gene{}}
