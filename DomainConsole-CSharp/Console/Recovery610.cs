using DomainConsole.Shared;
using System.Windows;

namespace DomainConsole;
public partial class MainWindow {
 bool RecoveryWaiting610(ComputerRow row,string endpoint,Guid id,long bytes,DateTimeOffset at){
  if(!bitsAutoRequests187.TryGetValue(row.Host,out var prior)||prior.Id!=id||prior.Bytes!=bytes||prior.Endpoint!=endpoint)return false;
  if(at-prior.Sent<TimeSpan.FromMinutes(prior.Count==0?2:15))return true;
  if(prior.Count<2)return false;
  if(!prior.Final&&ScheduleRepair610(row,true)!=null){
   bitsAutoRequests187[row.Host]=prior with {Final=true,Sent=at};SaveBits069();
  }
  return true;
 }
 RemoteJob? ScheduleRepair610(ComputerRow row,bool bitsOnly){
  var host=row.Host;
  if(!downloadSettings231.RepairServices610||!AutoInstallAllowed209()||stopping259.ContainsKey(host)||
     ForeignControl37(host)||ManualPreparationPending(host)||scenarios215.GetValueOrDefault(host)?.Paused==true||
     HostJobs39(host).Any(x=>ActiveTarget(x.Target)&&(x.Job.Manual56||x.Job.Recovery610)))return null;
  var t=ConnectionStore.Capture(row.Target);
  if(t.AdDisabled||!CurrentEndpoint(t)||!CurrentIdentity(t))return null;
  t=Store.Clone(t);t.State=null;t.Status="Queued";t.Output="";
  var name=bitsOnly?"Авто · восстановление службы BITS":"Авто · восстановление служб Windows Update";
  var job=new RemoteJob{Name=name,OutputChannel="Commands",Recovery610=true,IndependentControl=true,
   AutoInstall54=false,AutoReboot=false,Targets=new(){t},Steps=new(){new(){Name=name,Kind="ServiceRepair066",TouchesUpdates=true,
    Code=bitsOnly?RestartServicesScript(new[]{"BITS"},false):AutomaticRestartScript217()}}};
  History.Insert(0,job);queue.Enqueue((job,t));Save();
  Event31(host,"repair610",job.Id,name,"Info","Причина подтверждена · приоритетное восстановление",scope:job.Id);
  return job;
 }

 internal static bool Due610(DateTimeOffset now,DateTimeOffset last,bool visible,bool known)=>
  (visible||known)&&(last==default||now-last>=TimeSpan.FromSeconds(visible?30:60));

 bool Visible610(ComputerRow row)=>IsCurrent(row)&&MainTabs.SelectedItem==WsusTab&&BackgroundGroup.IsExpanded&&BackgroundGroup.IsVisible;
 bool Watching610(ComputerRow row){
  if(backgroundUpdates.TryGetValue(row.Host,out var last)&&last.Downloads.Any(d=>ObservedTransfer219(d)||d.State=="Suspended"))return true;
  if(observedBits219.TryGetValue(row.Host,out var saved)&&saved.Scope==ScenarioScope215(row)&&
     (last==null||last.Limitation.Length>0||last.Downloads.Count>0))return true;
  return HostJobs39(row.Host).Any(x=>x.Target.Status=="Running"&&x.Target.State is {} s&&
    (s.WaitPhase207==UpdateWaitPhase.Download||s.Stage.Contains("Скачив",StringComparison.OrdinalIgnoreCase)));
 }
 async Task WatchTransfers610(){
  if(closing||TransportBudget41.Paused||Environment.GetEnvironmentVariable("DOMAINCONSOLE_UI_SMOKE")=="1")return;
  var now=DateTimeOffset.UtcNow;
  var jobs=new List<Task>();
  foreach(var row in Computers.OrderByDescending(Visible610).ThenBy(r=>backgroundReads.GetValueOrDefault(r.Host))){
   if(!Limits234.Free("bits",bits234.Count))break;
   var host=row.Host;
   if(row.Target.AdDisabled||LostObservation51(host)||backgroundReading.ContainsKey(host)||bitsPending187.Contains(host)||
      stopping259.ContainsKey(host)||ManualPreparationPending(host)||Returning062(host))continue;
   bool visible=Visible610(row);
   if(!visible&&(!AutoInstallAllowed209()||!downloadSettings231.AutomaticRecovery))continue;
   var last=LastActivityRead221(host);
   if(backgroundReads.GetValueOrDefault(host)>last)last=backgroundReads[host];
   if(!Due610(now,last,visible,visible||Watching610(row)))continue;
   var target=ConnectionStore.Capture(row.Target);
   if(!CurrentIdentity(target)||!CurrentEndpoint(target)||!ConnectionStore.CanConnect(target)||!ActivityDue255(host,target))continue;
   if(!bits234.Add(host))continue;
   jobs.Add(ReadTransfer610(row,target,PollingControl43.Token));
  }
  await Task.WhenAll(jobs);
 }
 async Task ReadTransfer610(ComputerRow row,TargetRecord target,CancellationToken cancel){
  var host=row.Host;
  backgroundReading[host]=target;backgroundReads[host]=DateTimeOffset.UtcNow;
  bool Valid()=>!closing&&!cancel.IsCancellationRequested&&!TransportBudget41.Paused&&CurrentIdentity(target)&&CurrentEndpoint(target);
  try{
   var live=await remote.ObserveActivity255(target,cancel,"BITS · наблюдение");
   if(!Valid())return;
   AcceptActivity221(row,target,live);
   if(IsCurrent(row))UpdateWsusStage();
  }catch(OperationCanceledException) when(!Valid()){}
   catch(Exception ex) when(!App.IsRenderFailure(ex)){if(Valid())ReadFailed34(host,"фоновая активность",ex);}
  finally{backgroundReading.Remove(host);bits234.Remove(host);}
 }
 void BackgroundOpened610(object sender,RoutedEventArgs e){
  if(IsLoaded&&ReferenceEquals(sender,e.OriginalSource))_=Guard(WatchTransfers610);
 }
}

public sealed partial class RemoteService {
 internal async Task<string> CommandBits610(TargetRecord target,string script){
  using var manual=PollingControl43.Manual56("control");
  if(Local(target))RequireLocalAdmin();
  using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(60));
  return await PowerShellBridge.Execute(Invoke(target,"& {\n"+script+"\n}|Out-String -Width 280"),timeout.Token);
 }
}
