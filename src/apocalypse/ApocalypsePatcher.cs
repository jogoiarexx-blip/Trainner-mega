using System;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
class ApocalypsePatcher {
 static void Main(string[] args){
  var resolver=new DefaultAssemblyResolver();resolver.AddSearchDirectory(System.IO.Path.GetDirectoryName(args[0]));resolver.AddSearchDirectory(System.IO.Path.GetDirectoryName(args[1]));
  var game=AssemblyDefinition.ReadAssembly(args[0],new ReaderParameters{AssemblyResolver=resolver});var runtime=AssemblyDefinition.ReadAssembly(args[1]);var hooks=runtime.MainModule.GetType("ApocalypseTrainerRuntime");
  var tick=game.MainModule.ImportReference(hooks.Methods.Single(m=>m.Name=="Tick"));var protect=game.MainModule.ImportReference(hooks.Methods.Single(m=>m.Name=="Protect"));
  var type=game.MainModule.GetType("PlayerStats");var update=type.Methods.Single(m=>m.Name=="Update"&&m.Parameters.Count==0);var il=update.Body.GetILProcessor();var first=update.Body.Instructions[0];il.InsertBefore(first,il.Create(OpCodes.Ldarg_0));il.InsertBefore(first,il.Create(OpCodes.Call,tick));
  var setter=type.Methods.Single(m=>m.Name=="set_currLife"&&m.Parameters.Count==1);var p=setter.Body.GetILProcessor();first=setter.Body.Instructions[0];p.InsertBefore(first,p.Create(OpCodes.Ldarg_0));p.InsertBefore(first,p.Create(OpCodes.Ldarg_1));p.InsertBefore(first,p.Create(OpCodes.Call,protect));p.InsertBefore(first,p.Create(OpCodes.Starg_S,setter.Parameters[0]));
  game.Write(args[2]);Console.WriteLine("Patched player update and life setter");
 }
}
