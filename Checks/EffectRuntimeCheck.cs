using System;
using System.Collections;
using System.Reflection;
using System.Runtime.CompilerServices;
using MHGenetics;
using RimWorld;
using Verse;
class EffectRuntimeCheck {
 static void Check(bool v,string label){if(!v)throw new Exception(label);}
 static T Raw<T>() where T:class=>(T)RuntimeHelpers.GetUninitializedObject(typeof(T));
 static FieldInfo Field(object o,string name){
  for(var t=o.GetType();t!=null;t=t.BaseType){
   var f=t.GetField(name,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly);
   if(f!=null)return f;
  }
  throw new MissingFieldException(name);
 }
 static void Set(object o,string name,object value)=>Field(o,name).SetValue(o,value);
 static void SetList(object o,string name,params object[] entries){
  var field=Field(o,name);
  var list=(IList)Activator.CreateInstance(field.FieldType);
  foreach(var entry in entries)list.Add(entry);
  field.SetValue(o,list);
 }
 static void Main(){
  var pack=Raw<ModContentPack>();var external=Raw<ModContentPack>();
  var def=Raw<AbilityDef>();def.defName="MH_TestAbility";def.modContentPack=pack;
  Set(def,"abilityClass",typeof(Ability));
  var verb=Raw<VerbProperties>();
  Set(verb,"verbClass",typeof(Verb_CastAbility));
  Set(def,"verbProperties",verb);
  var registry=OwnDefinitionCatalog.FromDefinitions(pack,new Def[]{def},
   new[]{new DefinitionDeclaration(new DefinitionKey(typeof(AbilityDef).FullName,def.defName),CleanupRoute.AbilityTracker)});
  Check(NativeCleanup.Declared(def,pack,registry,CleanupRoute.AbilityTracker),"Declared native ability route");
  Check(!NativeCleanup.Declared(def,external,registry,CleanupRoute.AbilityTracker),"Foreign pack rejected");
  Check(!NativeCleanup.Declared(def,pack,registry,CleanupRoute.HealthTracker),"Wrong route rejected");
  Check(NativeEffectCleanup.SimpleAbilityDef(def),"Plain native cast ability definition");
  var ability=Raw<Ability>();Set(ability,"def",def);
  Check(NativeEffectCleanup.CanStopAbility(ability,out var why),"Native idle resources: "+why);
  Set(verb,"verbClass",typeof(Verb));
  Check(!NativeEffectCleanup.CanStopAbility(ability,out _),"Unsupported cast type rejected");
  Set(verb,"verbClass",typeof(Verb_CastAbility));
  var hediffDef=Raw<HediffDef>();hediffDef.defName="MH_TestTimedHediff";hediffDef.modContentPack=pack;
  Set(hediffDef,"hediffClass",typeof(HediffWithComps));
  var hediff=Raw<HediffWithComps>();Set(hediff,"def",hediffDef);
  var props=Raw<HediffCompProperties_Disappears>();Set(props,"leaveFreshWounds",true);
  var comp=Raw<HediffComp_Disappears>();Set(comp,"props",props);
  SetList(hediffDef,"comps",props);SetList(hediff,"comps",comp);
  Check(NativeEffectCleanup.SimpleTimedHediff(hediff,out why),"Native timed hediff layout: "+why);
  Set(props,"leaveFreshWounds",false);
  Check(!NativeEffectCleanup.SimpleTimedHediff(hediff,out _),"Removal with unsupported wound callback rejected");
  Set(props,"leaveFreshWounds",true);Set(hediffDef,"preventsDeath",true);
  Check(!NativeEffectCleanup.SimpleTimedHediff(hediff,out _),"Life-support condition rejected");
  Console.WriteLine("OK native route, ability and countdown layouts; live game cleanup still requires in-game tests");
 }
}
