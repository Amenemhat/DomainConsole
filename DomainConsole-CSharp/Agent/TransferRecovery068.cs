using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using DomainConsole.Shared;

namespace DomainConsole.Agent {
 internal static partial class Program {
  // A checkpoint is local to one update revision. Neither heartbeat nor a
  // pre-existing partial download counts as progress in the current attempt.
  sealed class Checkpoint068 {
   string key,attempt;int attempts610;TimeSpan retry610;
   TimeSpan first,last;
   public bool Exhausted=>attempts610>=2&&attempt==key;
   public void Receipt(int count){
    if(count==0)attempts610=Math.Max(0,attempts610-1);
    else attempts610=Math.Max(count,attempts610);
   }
   public bool Due(ManagedBitsTransfer t,TimeSpan now,TimeSpan stall,TimeSpan gap){
    if(t==null||!t.SystemOwned||t.Bytes<0||t.Total<=t.Bytes||
       (t.State!="Queued"&&t.State!="Transferring"&&t.State!="TransientError")){
     key=null;return false;
    }
    string next=t.UpdateId+"|"+t.Revision+"|"+t.Id+"|"+t.Url+"|"+t.LocalName+"|"+t.Total+"|"+t.Bytes;
    bool again=key==next&&now>last&&now-last<=gap;
    last=now;
    bool immediate=t.State=="TransientError"&&t.Error611=="0x80200010"&&attempt!=next&&
      (key==null||again);
    if(!again){key=next;first=now;if(!immediate)return false;}
    if(!immediate&&now-first<stall||attempt==key&&(attempts610>=2||now<retry610))return false;
    if(attempt!=key)attempts610=0;
    attempts610++;retry610=now+stall;
    attempt=key;return true;
   }
  }
  static Watch068 download068;
  sealed class Watch068 {
   readonly string source,id,prefix;
   readonly int rev;
   readonly HashSet<string> urls;
   readonly Stopwatch clock=Stopwatch.StartNew();
   readonly Checkpoint068 checkpoint=new Checkpoint068();
   readonly TimeSpan stall=TimeSpan.FromMinutes(Math.Max(5,Math.Min(180,Job.RecoverMinutes068)));
   TimeSpan lastRead,quiet;
   long high=-1;
   bool attempted;int misses;
   string lastId;
   long lastBits=-1;
   public bool Moved {get;private set;}
   public Watch068(string server,string update,int revision,string name,HashSet<string> files){
    source=server;id=update;rev=revision;prefix=name;urls=files;
   }
   public void Progress(long bytes,bool valid){
    Moved=false;
    if(!valid){quiet=clock.Elapsed;checkpoint.Due(null,quiet,stall,stall);return;}
    if(bytes!=high){misses=0;high=bytes;quiet=clock.Elapsed;attempted=false;return;}
    // No additional client connections. Only inspect the local queue when
    // normal WUA progress has stopped, never on each progress callback.
    var now=clock.Elapsed;
    if(now-quiet<TimeSpan.FromTicks(stall.Ticks/2)||now-lastRead<TimeSpan.FromTicks(stall.Ticks/2))return;
    if(misses>=3&&now-lastRead<stall)return;
    lastRead=now;
    var list=ReadUpdateTransfers(prefix);
    var matches=list?.Where(t=>HasObservedUrl(t,urls)).ToArray();
    var match=Leader611(matches,urls,source);
    if(lastId!=null&&matches!=null&&!matches.Any(x=>x.Id==lastId)&&match!=null&&match.Bytes<lastBits)match=null;
    State.LocalRecovery068=match!=null;
    if(match==null||attempted)misses++;
    if(match==null&&matches!=null&&matches.Length>1&&misses==1){
     State.RecoveryDetail068="Несколько передач одного пакета. Восстановление отложено до однозначного совпадения.";
     Log(State.RecoveryDetail068);State.ActivityMessage=State.RecoveryDetail068;
    }
    if(match!=null&&lastId!=match.Id){attempted=false;misses=0;}
    if(match!=null){
     if(match.Id==lastId&&match.Bytes>lastBits){
      misses=0;attempted=false;Moved=true;
      State.LastMovementUtc=DateTime.UtcNow.ToString("o");
     }
     lastId=match.Id;lastBits=match.Bytes;
    }
    Sample(Proof068(match,id,rev,source),stall+TimeSpan.FromSeconds(30));
   }
   public void Sample(ManagedBitsTransfer proof,TimeSpan gap){
    State.LocalRecovery068=proof!=null&&!checkpoint.Exhausted;
    if(proof!=null)State.LastTransfer068=proof;
    if(!checkpoint.Due(proof,clock.Elapsed,stall,gap)||Cancelled())return;
    attempted=true;
    State.ManagedBits187=proof;
    Save();
    try{
     var input=Json.Serialize(new {proof.Id,proof.State,Received=proof.Bytes,proof.Total,RemoteName=proof.Url,
      proof.LocalName,proof.ModifiedUtc,proof.PolicySource,Job.Foreground611,Job.LowerDuplicate611,Automatic=true,Network611=proof.State=="TransientError"&&proof.Error611=="0x80200010",Local068=true,Proof=proof,Operation=Job.Id});
     string script;
     using(var reader=new StreamReader(typeof(Program).Assembly.GetManifestResourceStream("Bits060.ps1")))script=reader.ReadToEnd();
     var json=Probe066(Readiness231.SidScript+Readiness231.ServicingScript+"\n"+script.Replace("@@REQUEST@@","'"+input.Replace("'","''")+"'"),12);
     var result=Json.Deserialize<Dictionary<string,object>>(json);
     checkpoint.Receipt(Convert.ToInt32(result["Attempt"]));
     if(checkpoint.Exhausted)State.LocalRecovery068=false;
     State.RecoveryDetail068=Convert.ToString(result["Message"]);
    }catch(OperationCanceledException){throw;}
    catch(Exception e){checkpoint.Receipt(0);State.RecoveryDetail068="Исход возобновления не подтверждён · "+e.GetBaseException().Message;}
    Log("BITS · "+proof.Id+" · "+proof.Bytes+" · "+State.RecoveryDetail068);
    State.ActivityMessage=State.RecoveryDetail068;Save();
   }
  }
  static ManagedBitsTransfer Proof068(ExistingUpdateTransfer t,string id,int revision,string source){
   if(t==null||!t.SystemOwned||t.Files!=1||t.Urls?.Length!=1||string.IsNullOrEmpty(t.LocalName))return null;
   return new ManagedBitsTransfer{Id=t.Id,Error611=t.Error611,UpdateId=id,Revision=revision,Url=t.Urls[0],ObservedUtc=DateTime.UtcNow.ToString("o"),
    State=t.State,Bytes=t.Bytes,Total=t.Total,LocalName=t.LocalName,ModifiedUtc=t.ModifiedUtc,SystemOwned=true,PolicySource=source};
  }
  static Watch068 WatchTransfer068(object candidate,string id,int rev,string source,string prefix){
   if(fixtureCom54!=null||Job.RecoverMinutes068<=0||State.ManagedSource54!=true||string.IsNullOrEmpty(source))return null;
   var urls=new HashSet<string>(StringComparer.Ordinal);
   if(!AddDownloadUrls((dynamic)candidate,urls,0)||urls.Count!=1)return null;
   return new Watch068(source,id,rev,prefix,urls);
  }
  static void CheckRecovery068(){
   var sample=new ManagedBitsTransfer{SystemOwned=true,Id="a",State="Queued",Bytes=50,Total=100};
   var c=new Checkpoint068();
   bool Due(int n)=>c.Due(sample,TimeSpan.FromMinutes(n),TimeSpan.FromMinutes(5),TimeSpan.FromMinutes(3));
   if(Due(0)||Due(2)||!Due(5)||Due(7))throw new Exception("Recovery deduplication");
   sample.State="Transferring";sample.Bytes++;
   if(Due(8)||Due(12)||Due(14))throw new Exception("Recovery gap or movement");
   sample.Id="b";
   if(Due(17)||Due(19)||!Due(22))throw new Exception("Changed transfer");
   c.Receipt(0);
   if(Due(24)||!Due(27)||Due(29)||!Due(32)||Due(34)||Due(37))throw new Exception("Skipped recovery consumed budget or retry overflow");
   sample.State="Suspended";
   if(Due(23))throw new Exception("Operator pause");
   c=new Checkpoint068();
   sample.State="TransientError";sample.Error611="0x80200010";
   if(!Due(0)||Due(1))throw new Exception("Network recovery delay or duplicate");
   sample.Bytes++;sample.Error611="0x80070003";
   if(Due(2))throw new Exception("Missing path triggered immediate reconnect");
   c=new Checkpoint068();sample.State="Queued";
   for(int i=0;i<30;i++){
    if(i%2==0){sample.Bytes+=449000;sample.Total=1016126916;sample.State="Transferring";}
    else sample.State="Queued";
    if(Due(i*2))throw new Exception("Recovered a progressing job");
   }
   if(Due(60)||!Due(62))throw new Exception("Missed prolonged BITS stall");
   var urls=new HashSet<string>{"http://wsus.invalid/Content/file.cab"};
   ExistingUpdateTransfer Make(long bytes,string rank)=>new ExistingUpdateTransfer{SystemOwned=true,Id=Guid.NewGuid().ToString(),
    Files=1,Urls=urls.ToArray(),LocalName="file.cab",Bytes=bytes,Total=1016126916,State="Queued",Priority=rank};
   var a=Make(920871766,"Foreground");var b=Make(86951571,"High");
   ExistingUpdateTransfer Pick()=>Leader611(new[]{b,a},urls,"http://wsus.invalid");
   if(Pick()!=a)throw new Exception("Unambiguous primary missed");
   b.State="Transferring";if(Pick()!=null)throw new Exception("Active competitor changed");
   b.State="Queued";b.Bytes=a.Bytes;if(Pick()!=null)throw new Exception("Arbitrary tie break");
   Console.WriteLine("PASS 611 network, duplicate selection, rotation and sustained stall");
   Console.WriteLine("PASS 068 queued, stalled, moving, gaps, changed GUID and manual pause");
  }
 }
}
