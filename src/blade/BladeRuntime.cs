using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Threading;

namespace BladeTrainer {
 public static class Hooks {
  static volatile bool health, damage;
  static bool started;
  static readonly object gate=new object();
  static readonly Queue<Request> queue=new Queue<Request>();
  sealed class Request { public string Command; public string Result; public bool Cancelled; public bool Started; public ManualResetEvent Done=new ManualResetEvent(false); }
  static Assembly Game { get { return Assembly.Load("Assembly-CSharp"); } }
  static object F(object o,string name) { if(o==null)return null; var t=o as Type ?? o.GetType(); for(;t!=null;t=t.BaseType) { var f=t.GetField(name,BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Instance|BindingFlags.DeclaredOnly); if(f!=null)return f.GetValue(o is Type?null:o); } return null; }
  static object Player() { return F(Game.GetType("TeamSuneat.CharacterManager"),"<playerCharacter>k__BackingField"); }
  public static bool BeforeDamage(object h,object hit) {
   try { var p=Player(); if(p==null||h==null||hit==null)return false; var owner=F(h,"Owner");
    if(health && Object.ReferenceEquals(owner,p))return true;
    if(damage && !Object.ReferenceEquals(owner,p) && Object.ReferenceEquals(F(hit,"_attacker"),p)) {
     var t=hit.GetType(); var get=t.GetProperty("ResultDamage"); var set=t.GetMethod("SetResultDamage",new[]{typeof(int)});
     if(get!=null&&set!=null) { int n=(int)get.GetValue(hit,null); if(n>0)set.Invoke(hit,new object[]{(int)Math.Min((long)n*10,2000000000L)}); }
    }
   }catch{} return false;
  }
  public static void Tick() {
   if(!started){ started=true; var t=new Thread(Server);t.IsBackground=true;t.Start(); }
   Request r=null; lock(gate){if(queue.Count>0){r=queue.Dequeue();if(r.Cancelled)r=null;else r.Started=true;}} if(r==null)return;
   try { if(Player()==null) throw new Exception("Entre em uma fase primeiro.");
    if(r.Command=="health"){health=!health;r.Result="ok:"+health.ToString().ToLowerInvariant();}
    else if(r.Command=="damage"){damage=!damage;r.Result="ok:"+damage.ToString().ToLowerInvariant();}
    else if(r.Command=="money") { object dm=F(Game.GetType("TeamSuneat.GameApp"),"<dataManager>k__BackingField"); var currency=F(F(dm,"Data"),"currency"); if(currency==null)throw new Exception("Dinheiro indisponível."); var n=Game.GetType("TeamSuneat.CurrencyNames"); var add=currency.GetType().GetMethod("Add",new[]{n,typeof(int)}); if(add==null)throw new Exception("Método de dinheiro indisponível."); add.Invoke(currency,new[]{Enum.Parse(n,"Gem"),(object)1000}); r.Result="ok:1000"; }
    else throw new Exception("Comando inválido.");
   }catch(Exception e){r.Result="error:"+(e.InnerException??e).Message;} finally{r.Done.Set();}
  }
  static void Server() { try { var listener=new TcpListener(IPAddress.Loopback,28620);listener.Start();while(true){try{using(var c=listener.AcceptTcpClient()){c.ReceiveTimeout=3000;c.SendTimeout=5000;using(var s=c.GetStream())using(var rd=new StreamReader(s))using(var wr=new StreamWriter(s)){wr.AutoFlush=true;string cmd=rd.ReadLine(); if(cmd=="status"){wr.WriteLine("ok:"+health+":"+damage);continue;} if(cmd!="health"&&cmd!="damage"&&cmd!="money"){wr.WriteLine("error:Comando inválido.");continue;}var r=new Request{Command=cmd};lock(gate){queue.Enqueue(r);}if(r.Done.WaitOne(3000))wr.WriteLine(r.Result);else{bool started;lock(gate){started=r.Started;if(!started)r.Cancelled=true;}wr.WriteLine(started?"pending:Confirme o resultado no jogo.":"error:Jogo pausado ou sem fase ativa.");}}}}catch{}}}catch{} }
 }
}
