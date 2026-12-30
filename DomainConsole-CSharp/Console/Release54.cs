using System.Windows;
using DomainConsole.Shared;
namespace DomainConsole;
public partial class MainWindow {
 void Disconnect54_Click(object sender,RoutedEventArgs e){
  var row=Current();TransportBudget41.CancelEndpoint54(ConnectionStore.Capture(new TargetRecord{Host=row.Host}));var profile=ConnectionStore.Profiles.GetValueOrDefault(row.Host)??new();
  profile.Disconnected54=true;profile.Generation54=DateTime.UtcNow.Ticks;profile.Address="";ConnectionStore.Profiles[row.Host]=profile;ConnectionStore.Save();
  liveConnections.Remove(row.Host);liveReports.Remove(row.Host);clientConnections.Remove(row.Host);QueueWrite236("client-connections.json",clientConnections);
  Event31(row.Host,"manual-disconnect54",profile.Generation54.ToString(),"Подключение отключено вручную","Info","Новые обращения остановлены; переданные клиенту задания продолжают работу. Для проверки результата переподключитесь по IP.");
  RefreshOutcomes();ShowCurrent();
 }
 async void DiagnoseReport54_Click(object sender,RoutedEventArgs e)=>await Guard(async()=>{using var click610=PollingControl43.Manual56("control");var row=Current();await ReadDelayedQueue54(row.Host);await FetchWsusReport(row);Notify("Диагностика очереди и чтение WSUS завершены; результаты доступны в критерии отчёта. Очередь не очищалась.");});
 static bool MatchesInstallHistory54(ClientUpdateHistory entry,UpdateAttempt54 intent,string jobId,DateTimeOffset now)=>Guid.TryParse(jobId,out _)&&entry.Id.Equals(intent.Id,StringComparison.OrdinalIgnoreCase)&&entry.Revision==intent.Revision&&entry.Operation==1&&entry.Initiator54.Contains(jobId,StringComparison.OrdinalIgnoreCase)&&DateTimeOffset.TryParse(entry.Date,out var at)&&DateTimeOffset.TryParse(intent.Started54,out var start)&&at>=start.AddSeconds(-1)&&at<=now.AddMinutes(1);
 readonly HashSet<string> recoveredHistory54=new();
 async Task RecoverInstallHistory54(TargetRecord endpoint,RemoteJob? job,PollResult data){
  if(job==null||data.State==null||!InactiveEvidence(data)||data.State.UpdateIntents54.Count==0)return;
  var missing=data.State.UpdateIntents54.Where(i=>i.Phase54=="Install"&&!data.Updates.Any(u=>u.Id==i.Id&&u.Revision==i.Revision&&u.ResultCode.HasValue)).ToList();
  if(missing.Count==0||!recoveredHistory54.Add(job.Id+"|"+endpoint.Host))return;
  try{
   var raw=await remote.FailureHistory(endpoint,missing.Select(i=>new WsusFailedUpdate{Id=i.Id,Revision=i.Revision}).ToList());
   if(!CurrentEndpoint(endpoint)||PollingControl43.Token.IsCancellationRequested)return;
   var history=System.Text.Json.JsonSerializer.Deserialize<FailureHistoryReply>(raw,Store.Options)??new();
   foreach(var intent in missing){
    var matches=history.History.Where(h=>MatchesInstallHistory54(h,intent,job.Id,DateTimeOffset.UtcNow)).ToList();
    if(matches.Count!=1)continue;var found=matches[0];
    data.Updates.Add(new(){Id=intent.Id,Revision=intent.Revision,Title=intent.Title,Started54=intent.Started54,Ended54=found.Date,ResultCode=found.ResultCode,HResult=found.HResult,Evidence54="Windows Update history / "+found.Initiator54});
    Event31(endpoint.Host,"install-history54",job.Id+"|"+intent.Id+"|"+intent.Revision+"|"+found.Date,"Восстановлен результат установки из истории Windows Update",found.ResultCode==2?"Success":"Warning",intent.Title+" · "+WsusFailurePresentation.HistoryText(found)+". Совпали UpdateID, ревизия, время и ID задания в инициаторе.",scope:job.Id);
   }
  }catch(Exception ex){Event31(endpoint.Host,"install-history-unavailable54",job.Id,"История установки не прочитана","Warning",ex.Message+". Результат не подменён; повторная установка не запускалась.",scope:job.Id);}
 }
 static void MergeUpdateHistory54(RemoteJob? job,string host,PollResult data){
  var target=job?.Targets.FirstOrDefault(t=>t.Host.Equals(host,StringComparison.OrdinalIgnoreCase));if(target==null)return;
  foreach(var update in data.Updates.Where(u=>u.ResultCode.HasValue||u.Download.HasValue||u.Skipped066.Length>0||u.Observation066.Length>0)){
   string key=update.Id+"|"+update.Revision+"|"+update.Title+"|"+update.Started54;
   var previous=target.UpdateHistory54.FindIndex(u=>u.Id+"|"+u.Revision+"|"+u.Title+"|"+u.Started54==key);
   if(previous<0)target.UpdateHistory54.Add(Store.Clone<UpdateAttempt54>(update));else if(!target.UpdateHistory54[previous].ResultCode.HasValue||update.ResultCode.HasValue)target.UpdateHistory54[previous]=Store.Clone<UpdateAttempt54>(update);
  }
  foreach(var update in target.UpdateHistory54){var index=data.Updates.FindIndex(u=>u.Id==update.Id&&u.Revision==update.Revision&&u.Title==update.Title&&u.Started54==update.Started54);var saved=System.Text.Json.JsonSerializer.Deserialize<UpdateOutcome>(System.Text.Json.JsonSerializer.Serialize(update,Store.Options),Store.Options)!;if(index<0)data.Updates.Add(saved);else if(update.ResultCode.HasValue&&!data.Updates[index].ResultCode.HasValue)data.Updates[index]=saved;}
 }
 ClientAssessment41 ApplySourceResult54(ComputerRow row,ClientAssessment41 current,bool active){
  if(active)return current;
  var latest=HostJobs39(row.Host).FirstOrDefault(x=>IsWsusJob(x.Job)&&CurrentIdentity(x.Target));var state=latest.Target?.State;
  if(state==null||!(state.ManagedSource54==false||latest.Job.UpdateSource54=="WindowsUpdate")||state.Status is not ("Completed" or "VerifiedAfterReboot"))return current;
  var step=state.Results.LastOrDefault(x=>x.Kind is "Updates" or "UpdateScan"&&x.ExitCode==0);
  if(step==null)return current;
  var reboot=RebootViewFor40(row);if(reboot.Required==true)return current;
  var boot=rebootSnapshots.GetValueOrDefault(row.Host)?.BootUtc??"";
  if(Criteria45.Newer(boot,step.Ended))return new("Unknown","Последний поиск выполнен до перезагрузки","Источник: Windows Update; результат "+Display36.Date(step.Ended)+" сохранён. Ожидается проверка после загрузки.");
  int count=state.UpdatesRemaining;string source=latest.Job.UpdateSource54=="WindowsUpdate"?"Windows Update":"текущие политики клиента (без WSUS)";
  var result=new ClientAssessment41(count==0?"Success":"Needed",count==0?"Проверено · необходимых обновлений нет":"К установке по поиску клиента: "+count,"Источник: "+source+" · "+Display36.Date(step.Ended)+". Данные WSUS относятся к отдельному источнику.");
  if(criteria45.TryGetValue(row.Host,out var criteria)){
   criteria[0]=new("updates","Обновления · "+source+" · осталось: "+count,count==0?"Success":"Info",count==0?"Success":"Info",new(){new("Успешный поиск клиента: "+Display36.Date(step.Ended),"Success","Success"),new("Установлено в этом запуске: "+state.InstalledCount38,"Info","Info")});
   criteria[1]=criteria[1] with{Text="Отчёт WSUS · отдельный источник",Checks=new(criteria[1].Checks){new("Этот отчёт не подтверждает результат поиска Windows Update","Info","Info")}};
  }
  return result;
 }
 static bool UpdateRebootPending203(RemoteState? state)=>state!=null&&
  (state.RebootRequired||state.RebootEvidence?.Required==true||state.Status is "AwaitingReboot" or "RebootScheduled");
 static bool ReportDeferredForReboot203(RemoteState? state)=>state!=null&&
  (state.ReportDeferredForReboot203||UpdateRebootPending203(state)||state.Status is "VerifiedAfterReboot" or "RebootObserved");
 static bool RequiresPostInstallBoot203(RemoteState? state)=>state is {InstalledCount38:>0,ManagedSource54:not false}&&
  (state.ReportDeferredForReboot203||state.ReportRequested&&UpdateRebootPending203(state));
 bool RemoveDeferredReportWait203(string host,ReportWait30 wait)=>
  !wait.Stopped&&ReportDeferredForReboot203(ReportWaitTarget54(host,wait)?.State)&&reportWaiting.Remove(host);

 void ExpireReportWaits61(){
  bool changed=false;
  foreach(var pair in reportWaiting.ToArray()){
   var wait=pair.Value;
   if(RemoveDeferredReportWait203(pair.Key,wait)){changed=true;continue;}
   if(wait.Stopped||wait.TimeoutRecorded61||!ReportWaitExpired61(wait))continue;
   wait.TimeoutRecorded61=true;changed=true;
   Event31(pair.Key,"report-delay54",wait.Id,"Отчёт WSUS задерживается","Warning",ReportTimeout064(wait)+". Последний отчёт клиента: "+ReportPresentation35.Date(reportCache.GetValueOrDefault(pair.Key)?.Report.LastReportedUtc??"")+". Результат клиентской операции сохранён. Сервер: "+wait.Server54,scope:wait.Id);
  }
  if(changed)QueueWrite236("report-waits.json",reportWaiting);
 }
 TargetRecord? ReportWaitTarget54(string host,ReportWait30 wait)=>History.FirstOrDefault(j=>j.Id==wait.Id)?.Targets.FirstOrDefault(t=>t.Host.Equals(host,StringComparison.OrdinalIgnoreCase));
 ReportWait30? CurrentReportWait61(string host){
  if(!reportWaiting.TryGetValue(host,out var wait)||wait.Stopped||(wait.Server54.Length>0&&!wait.Server54.Equals(OverviewServer,StringComparison.OrdinalIgnoreCase)))return null;
  var target=ReportWaitTarget54(host,wait);
  return target!=null&&(ReportDeferredForReboot203(target.State)||!CurrentIdentity(target)||!CurrentEndpoint(target))?null:wait;
 }
 bool CanStopReportWait(string host)=>CurrentReportWait61(host) is { } wait&&!ReportWaitExpired61(wait);
 static bool ReportWaitExpired61(ReportWait30 wait)=>wait.Delayed54||DateTimeOffset.UtcNow>=wait.Until;
 static string ReportTimeout064(ReportWait30 wait){
  int minutes=wait.Requested54!=default&&wait.Until>wait.Requested54?(int)Math.Ceiling((wait.Until-wait.Requested54).TotalMinutes):Limits234.Get("report");
  return "Свежий отчёт WSUS не получен за "+minutes+(minutes==10?" минут":" мин");
 }
 static ReportWait30 NewReportWait54(string id,string stamp,string server=""){var now=DateTimeOffset.UtcNow;var requested=DateTimeOffset.TryParse(stamp,out var at)&&at.Year>2000&&at<=now.AddMinutes(1)?at:now;return new(){Id=id,Server54=server,Requested54=requested,Until=requested+Limits234.Minutes("report"),Next=now+Limits234.Seconds("reportPoll")};}
 bool RegisterReportWait54(string host,string id,string requestedUtc){
  var wait=NewReportWait54(id,requestedUtc,OverviewServer);
  reportWaiting[host]=wait;
  Event31(host,"report-request54",id,"Запрошен отчёт WSUS","Info","Срок подтверждения отчёта: "+Display36.Date(wait.Until.ToString("o"))+".",scope:id);
  bool confirmed=ConfirmCachedReport54(host);
  QueueWrite236("report-waits.json",reportWaiting);
  return confirmed;
 }
 bool ReconcileSavedReportWaits54(){
  bool changed=false;
  foreach(var pair in reportWaiting.ToArray())
   changed|=RemoveDeferredReportWait203(pair.Key,pair.Value)||ConfirmCachedReport54(pair.Key);
  if(changed)QueueWrite236("report-waits.json",reportWaiting);
  return changed;
 }
 bool ConfirmCachedReport54(string host){
  return reportCache.TryGetValue(host,out var cached)&&cached.Found&&!cached.LookupMissing53&&cached.LookupError53.Length==0&&CacheMatches(cached)&&
   DateTimeOffset.TryParse(cached.Report.LastReportedUtc,out var incoming)&&incoming.Year>2000&&incoming<=DateTimeOffset.UtcNow.AddMinutes(1)&&
   DateTimeOffset.TryParse(cached.ReceivedUtc,out var observed)&&CompleteReportWait54(host,cached.Report,cached.Server,incoming,observed);
 }
 bool CompleteReportWait54(string host,WsusReport report,string server,DateTimeOffset incoming,DateTimeOffset observed){
  if(!reportWaiting.TryGetValue(host,out var pending)||pending.Stopped||
     (pending.Server54.Length>0&&!pending.Server54.Equals(server,StringComparison.OrdinalIgnoreCase)))return false;
  var target=ReportWaitTarget54(host,pending);
  if(target!=null&&(ReportDeferredForReboot203(target.State)||!CurrentIdentity(target)||!CurrentEndpoint(target)))return false;
  var scope=History.FirstOrDefault(job=>job.Id==pending.Id)?.InstallScope209;
  if(scope is {RequestReport215:true}&&(!Guid.TryParse(scope.ClientId,out var expected)||
     !FreshScenarioReport217(report,target?.State,expected,observed)))return false;
  var requested=pending.Requested54==default?pending.Until.AddMinutes(-15):pending.Requested54;
  if(incoming<requested&&!ConfirmsEmptySearch54(target?.State,report,incoming))return false;
  if(observed>=pending.Until)
   Event31(host,"report-late61",pending.Id+"|"+report.LastReportedUtc,"Получен отчёт WSUS после срока ожидания","Info","Время отчёта: "+Display36.Date(report.LastReportedUtc)+". Итог сверки — в текущем статусе; прежнее ожидание завершено.",scope:pending.Id);
  reportWaiting.Remove(host);
  return true;
 }
 static bool ConfirmsEmptySearch54(RemoteState? state,WsusReport report,DateTimeOffset incoming){
  // WSUS can receive a report during the search, before the agent asks for
  // another one. A completed search with no candidates can agree with that
  // report; an earlier report cannot confirm an installation.
  if(state is not {Status:"Completed",ManagedSource54:true,UpdatesRemaining:0,InstalledCount38:0}||
     report is not {NeededCount:0,FailedCount:0,ApprovedUnknownCount:0,RequiredComplete:true,RequiredError:"",LastSyncResult:"Succeeded"})return false;
  var search=state.Results.LastOrDefault(step=>step.Kind is "UpdateScan" or "Updates");
  return search is {ExitCode:0,UpdatesFound50:0}&&DateTimeOffset.TryParse(search.Started,out var started)&&
   started.Year>2000&&incoming>=started;
 }
 string SelectedUpdateSource54()=>UpdateSource54.SelectedIndex switch{1=>"WSUS",2=>"WindowsUpdate",_=>"Policy"};
 void CollectorDetails54_Click(object sender,RoutedEventArgs e){CollectorNotice43.Visibility=Visibility.Visible;((System.Windows.Controls.Expander)CollectorNotice43.Child).IsExpanded=true;CollectorPopup54.IsOpen=!CollectorPopup54.IsOpen;}
 void RecordReportReceipt54(string host,WsusReport report,string server){
  var previous=reportCache.GetValueOrDefault(host);
  bool valid=DateTimeOffset.TryParse(report.LastReportedUtc,out var incoming)&&incoming.Year>2000&&incoming<=DateTimeOffset.UtcNow.AddMinutes(1);
  bool newer=valid&&(previous==null||previous.Server!=server||!DateTimeOffset.TryParse(previous.Report.LastReportedUtc,out var old)||incoming>old);
  if(newer)Event31(host,"report-received54",server+"|"+report.LastReportedUtc,"Получен новый отчёт WSUS","Info","Обнаружен консолью сейчас; время отчёта на сервере: "+Display36.Date(report.LastReportedUtc)+". К установке по отчёту: "+report.NeededCount+"; ошибок: "+report.FailedCount+". Сопоставление с результатом клиента — в текущем статусе.",scope:server);
  if(valid&&CompleteReportWait54(host,report,server,incoming,DateTimeOffset.UtcNow))QueueWrite236("report-waits.json",reportWaiting);
  if(newer)CheckRegistrationOnReport157(host,server,report);
 }
 async Task ReadDelayedQueue54(string host){
  var row=Computers.FirstOrDefault(r=>r.Host.Equals(host,StringComparison.OrdinalIgnoreCase));if(row==null)return;
  var target=ConnectionStore.Capture(row.Target);var server=OverviewServer;var generation=PollingControl43.Token;ClientReportProbe probe;
  try{probe=await remote.ReadReportQueue(target);}catch(Exception ex){probe=new(){CollectedUtc=DateTimeOffset.UtcNow.ToString("o"),QueueError=ex.Message};}
  if(generation.IsCancellationRequested||TransportBudget41.Paused||!CurrentEndpoint(target)||server!=OverviewServer)return;
  RememberQueue52(target,reportCache.GetValueOrDefault(host)?.Report??new(),probe);RefreshOutcomes();
 }
}
