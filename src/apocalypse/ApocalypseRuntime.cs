using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;

public static class ApocalypseTrainerRuntime {
 static volatile bool health,damage,special; static bool started; static readonly object gate=new object();
 static readonly Queue<Request> requests=new Queue<Request>();
 static readonly Dictionary<PlayerStats,float> savedDamage=new Dictionary<PlayerStats,float>();
 sealed class Request { public string name,result; public bool started,cancelled; public ManualResetEvent done=new ManualResetEvent(false); }
 static bool Local(PlayerStats p) { if(p==null || p.group!=0)return false; var input=p.GetComponent<InputPlayer>(); return input!=null && input.owner; }
 public static int Protect(PlayerStats p,int next){ try {if(health&&Local(p)&&next<p.currLife)return p.currLife;}catch{}return next; }
 public static void Tick(PlayerStats p){
  try {
   if(!Local(p))return;
   if(!started){started=true;var t=new Thread(Server);t.IsBackground=true;t.Start();}
   Request r=null;lock(gate){if(requests.Count>0){r=requests.Dequeue();if(r.cancelled)r=null;else r.started=true;}}
   if(r!=null){try { if(r.name=="health"){health=!health;r.result="ok:"+health.ToString().ToLowerInvariant();}else if(r.name=="damage"){damage=!damage;r.result="ok:"+damage.ToString().ToLowerInvariant();}else if(r.name=="money"){p.currentMoney=(int)Math.Min((long)p.currentMoney+1000,2000000000L);r.result="ok:"+p.currentMoney;}else if(r.name=="special"){special=!special;r.result="ok:"+special.ToString().ToLowerInvariant();}else if(r.name=="level"){int[] caps=(int[])typeof(PlayerStats).GetField("levelCap",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Public).GetValue(p);if(caps==null||caps.Length<2)throw new Exception("Níveis indisponíveis");if(p.ignoreXp)throw new Exception("O personagem não está recebendo experiência");int limit=caps.Length-1;int loops=0;while(p.currLevel<limit&&loops++<limit){int before=p.currLevel;p.AddToXp((float)Math.Max(1,p.MaxXp-p.currXp+1),true);if(p.currLevel<=before)throw new Exception("O nível não avançou");}r.result="ok:"+p.currLevel;}else throw new Exception("Comando inválido");}catch(Exception e){r.result="error:"+e.Message;}finally{r.done.Set();}}
   if(special && p.MaxSpecial>0)p.currSpecial=p.MaxSpecial;
   float original; if(damage){if(!savedDamage.ContainsKey(p))savedDamage[p]=p.AdditionalDamage;p.AdditionalDamage=100f;}else if(savedDamage.TryGetValue(p,out original)){if(p.AdditionalDamage==100f)p.AdditionalDamage=original;savedDamage.Remove(p);}
  }catch{}
 }
 static void Server(){try{var listener=new TcpListener(IPAddress.Loopback,28621);listener.Start();while(true){try{using(var c=listener.AcceptTcpClient()){c.ReceiveTimeout=3000;c.SendTimeout=5000;using(var s=c.GetStream())using(var rd=new StreamReader(s))using(var wr=new StreamWriter(s)){wr.AutoFlush=true;var cmd=rd.ReadLine();if(cmd=="status"){wr.WriteLine("ok:"+health+":"+damage+":"+special);continue;}if(cmd!="health"&&cmd!="damage"&&cmd!="money"&&cmd!="special"&&cmd!="level"){wr.WriteLine("error:Comando inválido");continue;}var r=new Request();r.name=cmd;lock(gate){requests.Enqueue(r);}if(r.done.WaitOne(3000,false))wr.WriteLine(r.result);else{bool running;lock(gate){running=r.started;if(!running)r.cancelled=true;}wr.WriteLine(running?"pending:Confira no jogo":"error:Jogo pausado ou personagem indisponível");}}}}catch{}}}catch{}}
}
