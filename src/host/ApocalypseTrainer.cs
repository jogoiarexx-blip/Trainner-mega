using System;
using System.Diagnostics;
using System.IO;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;

namespace SfbTrainerHost {
 internal static class ApocalypseTrainer {
  const string Root=@"D:\SteamLibrary\steamapps\common\Apocalypse\Apocalypse_Data\Managed";
  const string Expected="D61106238CE9C6D14E88647DA9912FA9505E54B86CC8D4A4734FDDF562CCCB3C";
  static string Target {get{return Path.Combine(Root,"Assembly-CSharp.dll");}}
  static string Backup {get{return Path.Combine(Root,"MegaTrainer-Apocalypse-original.dll.bak");}}
  static string Record {get{return Path.Combine(Root,"MegaTrainer-Apocalypse-sha256.txt");}}
  static string Bridge {get{return Path.Combine(Root,"ApocalypseRuntime.dll");}}
  static string Bundle {get{return Path.Combine(Program.ProjectDir,"dist","apocalypse");}}
  static string Hash(string path){using(var s=File.OpenRead(path))using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(s)).Replace("-","");}
  static void Closed(){if(Process.GetProcessesByName("Apocalypse").Length!=0)throw new Exception("Feche o Apocalypse antes de instalar ou restaurar.");}
  public static string Install(){
   Closed(); if(!File.Exists(Target))throw new Exception("Apocalypse não encontrado neste caminho.");
   if(File.Exists(Backup)&&File.Exists(Record)&&File.Exists(Bridge)){
    if(Hash(Backup)!=Expected||Hash(Target)!=File.ReadAllText(Record).Trim())throw new Exception("Arquivos alterados; atualização bloqueada.");
    string current=Hash(Bridge), fresh=Hash(Path.Combine(Bundle,"ApocalypseRuntime.dll"));
    if(current==fresh)return "Controles já estão atualizados.";
    if(current!="635EAF73400E65A101CBAC3AF1C9BC15F2A3EFCCB0A79EF5EFFBCDC7A96FCECA")throw new Exception("Versão anterior dos controles desconhecida.");
    string old=Path.Combine(Root,"MegaTrainer-Apocalypse-runtime-old.dll.bak"),tmp=Path.Combine(Root,".mega-apoc-"+Guid.NewGuid().ToString("N")+".tmp");
    if(File.Exists(old))throw new Exception("Já existe um backup da atualização.");
    try {File.Copy(Path.Combine(Bundle,"ApocalypseRuntime.dll"),tmp,false);Closed();File.Replace(tmp,Bridge,old);}finally{if(File.Exists(tmp))File.Delete(tmp);}
    return "Controles atualizados. Abra o jogo e entre em uma fase.";
   }
   if(File.Exists(Backup)||File.Exists(Record)||File.Exists(Bridge))throw new Exception("Já existe uma instalação ou backup incompleto. Restauração automática bloqueada.");
   if(Hash(Target)!=Expected)throw new Exception("Versão do Apocalypse diferente da versão testada.");
   string temp=Path.Combine(Root,".mega-blade-"+Guid.NewGuid().ToString("N")+".tmp"); bool copied=false,replaced=false;
   try {
    var p=new ProcessStartInfo(Path.Combine(Bundle,"ApocalypsePatcher.exe"),"\""+Target+"\" \""+Path.Combine(Bundle,"ApocalypseRuntime.dll")+"\" \""+temp+"\"");p.UseShellExecute=false;p.CreateNoWindow=true;
    using(var run=Process.Start(p)){if(!run.WaitForExit(30000)){run.Kill();run.WaitForExit();throw new Exception("A preparação demorou demais.");}if(run.ExitCode!=0)throw new Exception("Falha ao preparar os controles.");}
    if(!File.Exists(temp)||Hash(temp)==Expected)throw new Exception("A alteração não foi gerada.");
    string patchHash=Hash(temp);Closed();File.Copy(Path.Combine(Bundle,"ApocalypseRuntime.dll"),Bridge,false);copied=true;File.Replace(temp,Target,Backup);replaced=true;File.WriteAllText(Record,patchHash);
    return "Controles instalados. Abra o jogo e entre em uma fase.";
   } catch { if(replaced && File.Exists(Backup))File.Replace(Backup,Target,null);if(copied && File.Exists(Bridge))File.Delete(Bridge);throw; }
   finally{if(File.Exists(temp))File.Delete(temp);}
  }
  public static string Restore(){Closed();if(!File.Exists(Backup)||!File.Exists(Record))throw new Exception("Backup dos controles não encontrado.");if(Hash(Backup)!=Expected||Hash(Target)!=File.ReadAllText(Record).Trim())throw new Exception("Os arquivos mudaram; restauração automática bloqueada.");File.Replace(Backup,Target,null);File.Delete(Record);if(File.Exists(Bridge)&&Hash(Bridge)==Hash(Path.Combine(Bundle,"ApocalypseRuntime.dll")))File.Delete(Bridge);return "Versão anterior restaurada.";}
  public static string Command(string cmd){if(cmd!="health"&&cmd!="damage"&&cmd!="money"&&cmd!="special"&&cmd!="level")throw new Exception("Comando inválido.");if(Process.GetProcessesByName("Apocalypse").Length!=1)throw new Exception("Abra o Apocalypse e entre em uma fase.");try{using(var c=new TcpClient()){c.ReceiveTimeout=5000;c.SendTimeout=5000;c.Connect("127.0.0.1",28621);using(var stream=c.GetStream())using(var w=new StreamWriter(stream, new UTF8Encoding(false))){w.AutoFlush=true;w.WriteLine(cmd);string reply=new StreamReader(stream).ReadLine();if(reply!=null&&reply.StartsWith("ok:"))return reply.Substring(3);if(reply!=null&&reply.StartsWith("pending:"))throw new Exception("Resultado pendente: confira no jogo antes de tentar de novo.");throw new Exception(reply!=null&&reply.StartsWith("error:")?reply.Substring(6):"Sem resposta do jogo.");}}}catch(SocketException){throw new Exception("Controles não conectados. Instale-os com o jogo fechado e entre em uma fase.");}}
 }
}
