using System.Text.Json;
using System.Windows;
using DomainConsole.Shared;
namespace DomainConsole;

public sealed record Settlement237(string Kind,string Message,int Wait=0,string PreviousPlan="",bool Empty=false);
public sealed partial class RemoteService {
 internal static string SettlementBody061()=>Readiness231.SidScript+Resource42("settle237.ps1");
 public static string SettlementScript237(string id,bool manual){
  if(!Guid.TryParseExact(id,"D",out _))throw new ArgumentException("Некорректный ID");
  return "$id="+PowerShellBridge.Literal(id)+";$owner="+PowerShellBridge.Literal(ConsoleId37)+
   ";$grace="+Limits234.Get("stopGrace")+";$manualRepair="+(manual?"$true":"$false")+";\n"+SettlementBody061();
 }
 public async Task<Settlement237> Settle237(TargetRecord target,string id,bool manual=false,bool keepPlan=false){
  using var lane=PollingControl43.Manual56("control");
  using var timeout=new CancellationTokenSource(Limits234.Seconds("controlTime"));
  string json=await PowerShellBridge.Execute(Invoke(ConnectionStore.Capture(target),(keepPlan?"$keep068=$true;":"")+SettlementScript237(id,manual)),timeout.Token);
  return JsonSerializer.Deserialize<Settlement237>(json,Store.Options)??throw new InvalidOperationException("Сверка не подтверждена");
 }
}
public partial class MainWindow {
 readonly Dictionary<string,Task<Settlement237>> settling237=new();
 readonly Dictionary<string,DateTimeOffset> nextSettle237=new();
 readonly Dictionary<string,DateTimeOffset> terminalSince240=new();
 static bool ObserverTimeout237(RemoteState? s)=>s is {Status:"InterventionRequired",Ended.Length:0,HasUpdateSteps:true}&&
  s.Error.StartsWith("Ожидание передачи BITS завершено",StringComparison.Ordinal)&&s.Stage.Contains("BITS",StringComparison.Ordinal);
 static bool PendingExit240(RemoteState? s)=>s is {Ended.Length:0,Status:"InterventionRequired" or "Failed" or "CompletedWithErrors" or "Cancelled" or "Completed"};
 bool FollowTerminal240(RemoteJob job,TargetRecord target){
  if(!PendingExit240(target.State)&&target.State?.DiagnosticStatus is not ("Running" or "Pending" or "LegacyRunning"))return false;
  var key=StopKey195(job.Id,target.Host);
  if(!terminalSince240.TryGetValue(key,out var start))terminalSince240[key]=start=DateTimeOffset.UtcNow;
  return DateTimeOffset.UtcNow-start<Limits234.Minutes("exitWatch");
 }
 async Task<Settlement237> Reconcile237(TargetRecord target,string id,bool manual=false){
  var key=StopKey195(id,target.Host);
  if(settling237.TryGetValue(key,out var pending))return await pending;
  if(closing||!CurrentEndpoint(target)||!CurrentIdentity(target)||target.AdDisabled||ConnectionStore.Disconnected54(target.Host))
   return new("Held","Цель изменилась или отключена");
  var original068=maintenancePlans.GetValueOrDefault(target.Host);
  var task=remote.Settle237(target,id,manual,original068 is {Done:false,RecoveryCheck47:false});settling237[key]=task;
  try{
   var result=await task;
   if(!CurrentEndpoint(target)||!CurrentIdentity(target))return new("Held","Подключение изменилось");
   if(result.Kind=="Released"){
    nextSettle237.Remove(key);
    if(original068==maintenancePlans.GetValueOrDefault(target.Host))PlanReceipt068(target.Host,id,result.PreviousPlan,result.Empty);
   }else nextSettle237[key]=DateTimeOffset.UtcNow.AddSeconds(result.Wait>0?result.Wait:Math.Max(10,Limits234.Get("retry")));
   Event31(target.Host,"settlement237",id+result.Kind,result.Message,result.Kind=="Released"?"Info":"Warning",scope:id);
   return result;
  }finally{settling237.Remove(key);}
 }
 async Task WatchTimeout237(TargetRecord target,string id,PollResult data){
  if(!ObserverTimeout237(data.State)||closing||TransportBudget41.Paused||App.RecoveryPending57||!AutoServiceEnabled)return;
  var key=StopKey195(id,target.Host);
  if(nextSettle237.GetValueOrDefault(key)>DateTimeOffset.UtcNow)return;
  try{
   var result=await Reconcile237(target,id);
   if(result.Kind=="Released"&&CurrentEndpoint(target)&&CurrentIdentity(target)){
    var settled=await remote.Poll(target,id,false);
    if(settled.State is {Ended.Length:>0}){
     data.State=settled.State;data.AgentAlive=settled.AgentAlive;data.TaskState=settled.TaskState;
    }
   }
  }catch(Exception ex){
   nextSettle237[key]=DateTimeOffset.UtcNow.AddSeconds(Math.Max(10,Limits234.Get("retry")));
   Event31(target.Host,"settlement237",id+ex.Message,"Сверка завершения отложена","Warning",ex.Message,scope:id);
  }
 }
 async Task Deliver237(TargetRecord target,RemoteJob job){
  job=RemoteService.ClientJob(target,job);
  job.Foreground611=downloadSettings231.Foreground611;
  job.LowerDuplicate611=downloadSettings231.LowerDuplicate611;
  job.RecoverMinutes068=AutoInstallAllowed209()&&downloadSettings231.AutomaticRecovery&&scenarios215.GetValueOrDefault(target.Host)?.Paused!=true?Math.Clamp(downloadSettings231.NoMovementMinutes,5,180):0;
  if(job.Steps.Any(s=>s.Kind is "UpdateScan" or "Updates")&&job.UpdateSource54!="WindowsUpdate"){
   job=RemoteService.ClientJob(target,job);
   job.Catalog612=Assignments612(target,job.Id);
   job.Review064=ActionScope064(target,job.InstallScope209);
  }
  try{await remote.Deploy(target,job);}
  catch(Exception ex) when(job.Manual56&&job.OutputChannel=="WSUS"&&job.Steps.Count==1&&
     job.Steps[0].Kind=="UpdateScan"&&ex.Message.Contains("DC_ADMISSION38|",StringComparison.Ordinal)){
   var rejected=ParseAdmission38(ex.Message);
   if(rejected.ReasonCode!="active_plan"||!Guid.TryParseExact(rejected.ActiveJobId,"D",out _)||rejected.ActiveJobId==job.Id)throw;
   // Exactly one replay, only for a proven admission rejection, never an unknown delivery.
   var key=StopKey195(job.Id,target.Host);
   var reply=await Reconcile237(target,rejected.ActiveJobId);
   if(reply.Kind=="Stopping"&&reply.Wait>0){
    Notify(target.Host+" · "+reply.Message);
    for(int elapsed=0;elapsed<reply.Wait;elapsed++){
     await Task.Delay(1000);
     if(closing||target.Status!="Sending"||stoppingJobs.Contains(key)||cancelDuring237.Contains(key))
      throw new OperationCanceledException("Повтор отменён");
    }
    reply=await Reconcile237(target,rejected.ActiveJobId);
   }
   if(reply.Kind is not ("Released" or "Gone")||target.Status!="Sending"||closing||
    stoppingJobs.Contains(key)||cancelDuring237.Contains(key)||!CurrentEndpoint(target)||!CurrentIdentity(target))throw;
   await remote.Deploy(target,job);
  }
 }
 readonly HashSet<string> cancelDuring237=new();
}
