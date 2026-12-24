using System;
using System.Diagnostics;
using System.IO;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;

namespace SfbTrainerHost {
 internal static class BladeTrainer {
  const string Root=@"C:\Program Files (x86)\Steam\steamapps\common\Blade Assault\BladeAssault_Data\Managed";
  const string Expected="F44A633AE351056E698966C2F554FF15E76B1B862600E156FC3121012651548F";
  static string Target {get{return Path.Combine(Root,"Assembly-CSharp.dll");}}
  static string Backup {get{return Path.Combine(Root,"MegaTrainer-Blade-original.dll.bak");}}
  static string Record {get{return Path.Combine(Root,"MegaTrainer-Blade-sha256.txt");}}
  static string Bridge {get{return Path.Combine(Root,"BladeRuntime.dll");}}
  static string Bundle {get{return Path.Combine(Program.ProjectDir,"dist","blade");}}
  static string Hash(string path){using(var s=File.OpenRead(path))using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(s)).Replace("-","");}
  static void Closed(){if(Process.GetProcessesByName("BladeAssault").Length!=0)throw new Exception("Feche o Blade Assault antes de instalar ou restaurar.");}
  public static string Install(){
   Closed(); if(!File.Exists(Target))throw new Exception("Blade Assault não encontrado neste caminho.");
   if(File.Exists(Backup)||File.Exists(Record)||File.Exists(Bridge))throw new Exception("Já existe uma instalação ou backup. Use Restaurar primeiro.");
   if(Hash(Target)!=Expected)throw new Exception("Versão do Blade Assault diferente da versão testada.");
   string temp=Path.Combine(Root,".mega-blade-"+Guid.NewGuid().ToString("N")+".tmp"); bool copied=false,replaced=false;
   try {
    var p=new ProcessStartInfo(Path.Combine(Bundle,"BladePatcher.exe"),"\""+Target+"\" \""+Path.Combine(Bundle,"BladeRuntime.dll")+"\" \""+temp+"\"");p.UseShellExecute=false;p.CreateNoWindow=true;
    using(var run=Process.Start(p)){if(!run.WaitForExit(30000)){run.Kill();run.WaitForExit();throw new Exception("A preparação demorou demais.");}if(run.ExitCode!=0)throw new Exception("Falha ao preparar os controles.");}
    if(!File.Exists(temp)||Hash(temp)==Expected)throw new Exception("A alteração não foi gerada.");
    string patchHash=Hash(temp);Closed();File.Copy(Path.Combine(Bundle,"BladeRuntime.dll"),Bridge,false);copied=true;File.Replace(temp,Target,Backup);replaced=true;File.WriteAllText(Record,patchHash);
    return "Controles instalados. Abra o jogo e entre em uma fase.";
   } catch { if(replaced && File.Exists(Backup))File.Replace(Backup,Target,null);if(copied && File.Exists(Bridge))File.Delete(Bridge);throw; }
   finally{if(File.Exists(temp))File.Delete(temp);}
  }
  public static string Restore(){Closed();if(!File.Exists(Backup)||!File.Exists(Record))throw new Exception("Backup dos controles não encontrado.");if(Hash(Backup)!=Expected||Hash(Target)!=File.ReadAllText(Record).Trim())throw new Exception("Os arquivos mudaram; restauração automática bloqueada.");File.Replace(Backup,Target,null);File.Delete(Record);if(File.Exists(Bridge)&&Hash(Bridge)==Hash(Path.Combine(Bundle,"BladeRuntime.dll")))File.Delete(Bridge);return "Versão anterior restaurada.";}
  public static string Command(string cmd){if(cmd!="health"&&cmd!="damage"&&cmd!="money")throw new Exception("Comando inválido.");if(Process.GetProcessesByName("BladeAssault").Length!=1)throw new Exception("Abra o Blade Assault e entre em uma fase.");try{using(var c=new TcpClient()){c.ReceiveTimeout=5000;c.SendTimeout=5000;c.Connect("127.0.0.1",28620);using(var stream=c.GetStream())using(var w=new StreamWriter(stream, new UTF8Encoding(false))){w.AutoFlush=true;w.WriteLine(cmd);string reply=new StreamReader(stream).ReadLine();if(reply!=null&&reply.StartsWith("ok:"))return reply.Substring(3);if(reply!=null&&reply.StartsWith("pending:"))throw new Exception("Resultado pendente: confira no jogo antes de tentar de novo.");throw new Exception(reply!=null&&reply.StartsWith("error:")?reply.Substring(6):"Sem resposta do jogo.");}}}catch(SocketException){throw new Exception("Controles não conectados. Instale-os com o jogo fechado e entre em uma fase.");}}
 }
}
