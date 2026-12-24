using System;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
class BladePatcher {
 static void Main(string[] args) {
  var resolver=new DefaultAssemblyResolver(); resolver.AddSearchDirectory(System.IO.Path.GetDirectoryName(args[0])); resolver.AddSearchDirectory(System.IO.Path.GetDirectoryName(args[1]));
  var game=AssemblyDefinition.ReadAssembly(args[0],new ReaderParameters{AssemblyResolver=resolver}); var runtime=AssemblyDefinition.ReadAssembly(args[1]);
  var hooks=runtime.MainModule.GetType("BladeTrainer.Hooks");
  var tick=game.MainModule.ImportReference(hooks.Methods.Single(x=>x.Name=="Tick"));
  var before=game.MainModule.ImportReference(hooks.Methods.Single(x=>x.Name=="BeforeDamage"));
  var mgr=game.MainModule.GetType("TeamSuneat.CharacterManager"); var update=mgr.Methods.Single(x=>x.Name=="FixedUpdate" && x.Parameters.Count==0); var il=update.Body.GetILProcessor(); il.InsertBefore(update.Body.Instructions[0],il.Create(OpCodes.Call,tick));
  var hp=game.MainModule.GetType("TeamSuneat.Health"); var method=hp.Methods.Single(x=>x.Name=="Damaged"&&x.Parameters.Count==1); var p=method.Body.GetILProcessor(); var first=method.Body.Instructions[0];
  p.InsertBefore(first,p.Create(OpCodes.Ldarg_0));p.InsertBefore(first,p.Create(OpCodes.Ldarg_1));p.InsertBefore(first,p.Create(OpCodes.Ldind_Ref));p.InsertBefore(first,p.Create(OpCodes.Call,before));p.InsertBefore(first,p.Create(OpCodes.Brfalse,first));p.InsertBefore(first,p.Create(OpCodes.Ret));
  game.Write(args[2]); Console.WriteLine("Patched update and health damage methods");
 }
}
