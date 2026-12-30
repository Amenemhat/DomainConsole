using System.Windows;
using System.Windows.Threading;
using DomainConsole.Shared;

namespace DomainConsole;

public partial class MainWindow {
 readonly Dictionary<string,string> waitingInstall234=new(StringComparer.OrdinalIgnoreCase);
 readonly HashSet<string> steps234=new(StringComparer.OrdinalIgnoreCase);
 readonly HashSet<string> reviews234=new(StringComparer.OrdinalIgnoreCase);
 readonly HashSet<string> bits234=new(StringComparer.OrdinalIgnoreCase);
 readonly HashSet<string> immediate234=new(StringComparer.OrdinalIgnoreCase);
 readonly Dictionary<string,int> repairs234=new(StringComparer.OrdinalIgnoreCase);
 readonly HashSet<string> plans234=new(StringComparer.OrdinalIgnoreCase);
 readonly HashSet<string> repairReports234=new(StringComparer.OrdinalIgnoreCase);
 readonly HashSet<string> boots234=new(StringComparer.OrdinalIgnoreCase);
 readonly HashSet<string> links234=new(StringComparer.OrdinalIgnoreCase);
 readonly HashSet<string> waitingReports234=new(StringComparer.OrdinalIgnoreCase);
 bool waking234,dispatching234;
 DateTimeOffset lastDispatch234;
 static bool UsesSearch234(TargetRecord target,bool fresh){
  if(target.Status is "Sending" or "Submitted" or "Queued")return true;
  if(target.Status!="Running"||!fresh||target.State is not {} state)return false;
  return state.StopStatus!="Unconfirmed230"&&!state.SearchCompleted217&&
   !DownloadOwnsScenarioSlot223(target,fresh)&&state.WaitPhase207!=UpdateWaitPhase.Install&&
   !state.Stage.StartsWith("Установка",StringComparison.Ordinal);
 }
 IEnumerable<(RemoteJob Job,TargetRecord Target)> Active234(){
  var now=DateTimeOffset.UtcNow;
  foreach(var job in History){
   if(job.InstallScope209==null||job.Manual56||ObservationExpired51(job.Created,now))continue;
   foreach(var target in job.Targets){
    if(!ActiveTarget(target)||target.Status=="SubmissionUnknown"||target.Status=="Queued"&&(target.RetryDelivery249!=default||HoldForHeaderReboot(job,target)||ManualPreparationPending(target.Host))||
     LostObservation51(target.Host)||ObservationStopped51(new(target,job.Id))||
     target.State?.StopStatus=="Unconfirmed230")continue;
    if(target.Status is "Submitted" or "Sending"&&DateTimeOffset.TryParse(job.Created,out var at)&&now-at>Limits234.Seconds("send")+Limits234.Seconds("admission"))continue;
    yield return (job,target);
   }
  }
 }
 int Used234(string lane)=>Active234().Count(entry=>{
  var (job,t)=entry;
  bool fresh=StatusReceiptFresh(t);
  bool starting=t.Status is "Sending" or "Submitted" or "Queued";
  return lane switch{
   "search"=>job.Steps.Any(s=>s.Kind is "UpdateScan" or "Updates")&&UsesSearch234(t,fresh),
   "download"=>starting&&(job.InstallScope209.DownloadKeys223?.Count>0||job.InstallScope209.InstallKeys210?.Count>0)||
    fresh&&t.Status=="Running"&&(t.State?.WaitPhase207==UpdateWaitPhase.Download||t.State?.ManagedBits187?.State=="Transferring"||t.State?.Stage.StartsWith("Скачивание · ")==true),
   "install"=>job.Steps.Any(s=>s.Kind=="Updates")&&fresh&&t.Status=="Running"&&
    (t.State?.WaitPhase207==UpdateWaitPhase.Install||t.State?.Stage.StartsWith("Установка",StringComparison.Ordinal)==true),
   _=>false
  };
 });
 bool Free234(string lane)=>PollingControl43.IsManual56||Limits234.Free(lane,Used234(lane));
 string Usage234(string key)=>key switch{
  "plans"=>plans234.Count.ToString(),"repairReports"=>repairReports234.Count.ToString(),
  "boots"=>boots234.Count.ToString(),"links"=>links234.Count.ToString(),
  "steps"=>steps234.Count.ToString(),"review"=>reviews234.Count.ToString(),"bits"=>bits234.Count.ToString(),
  "install" or "download" or "search"=>Used234(key).ToString(),_=>Capacity234.Usage(key)
 };
 void Wake234(){
  if(waking234||closing||!rebootTimer.IsEnabled)return;
  waking234=true;
  // Do not carry a manual access scope into unrelated background dispatch.
  using(ExecutionContext.SuppressFlow())
   Dispatcher.BeginInvoke(DispatcherPriority.Background,new Action(()=>{
    waking234=false;
    if(!closing&&rebootTimer.IsEnabled){Dispatch234();_=Guard(()=>SendQueue());}
   }));
 }
 void Dispatch234(){
  if(dispatching234||closing||TransportBudget41.Paused||App.RecoveryPending57)return;
  if(fixture236){RefreshActivity();RefreshAttentionButton();return;}
  dispatching234=true;
  var previousIndex=refreshJobs39;var previousHours=ReportPresentation35.RefreshHours40;
  try{
   refreshJobs39??=IndexJobs39(History);
   ReportPresentation35.RefreshHours40=ReportPresentation35.FreshHours;
   var now=DateTimeOffset.UtcNow;
   if(now-lastDispatch234>=TimeSpan.FromSeconds(1)){
    lastDispatch234=now;ReturnDue259(now);
    _=Guard(()=>MonitorReboots());_=Guard(()=>AdvanceReportRecovery());_=Guard(()=>AdvanceMaintenance());
    _=Guard(AdvanceObservedBits219);_=Guard(PollBackgroundLinks31);_=Guard(PollUnplannedReboots203);
   }
   if(!AutoInstallAllowed209())return;
   _=Guard(()=>AdvanceScenarios215());
   _=Guard(AdvanceInstallWaiting209);
  }finally{refreshJobs39=previousIndex;ReportPresentation35.RefreshHours40=previousHours;dispatching234=false;}
 }
 void ResourceReleased234(){
  foreach(var pair in waitingInstall234.ToArray()){
   if(!Limits234.Free(pair.Value,Used234(pair.Value)))continue;
   waitingInstall234.Remove(pair.Key);
   nextInstallRead209.Remove(pair.Key);
  }
  foreach(var run in scenarios215.Values.Where(r=>r.WaitingLane234.Length>0&&!r.Paused&&!r.Finished)){
   if(Limits234.Free(run.WaitingLane234,Used234(run.WaitingLane234)))run.Next=DateTimeOffset.UtcNow;
  }
  Wake234();
 }
 async Task<bool> RepairIfNeeded234(ComputerRow row){
  var target=ConnectionStore.Capture(row.Target);
  var wait=RemoteService.SnapshotWait42(target);
  if(LostObservation51(row.Host))return false;
  if(wait==null){repairs234.Remove(row.Host);return true;}
  if(wait.Kind is "RepairPending610" or "RepairFailed"){
   if(wait.Next>DateTimeOffset.UtcNow)return false;
  }else if(!RecoverableCollector53(wait))return true;
  if(repairs234.GetValueOrDefault(row.Host)>=Limits234.Get("repairs")||!repairingCollectors47.Add(row.Host))return false;
  try{
   using var priority=PollingControl43.Manual56("control");
   try{await remote.RepairCollector47(target);}
   catch(PollWait42){return false;}
   catch(Exception ex) when(ex is not OperationCanceledException){
    if(ex.InnerException is not PollWait42&&ex is not PollWait42)repairs234[row.Host]=repairs234.GetValueOrDefault(row.Host)+1;
    return false;
   }
   if(!CurrentEndpoint(target)||!CurrentIdentity(target))return false;
   AllowStatusRetry53(row.Host);repairs234.Remove(row.Host);return true;
  }finally{repairingCollectors47.Remove(row.Host);}
 }
}
