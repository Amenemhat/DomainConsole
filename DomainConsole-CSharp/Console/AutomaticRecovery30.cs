using DomainConsole.Shared;
using System.Text.Json;
namespace DomainConsole;
public sealed class ReportRecovery30 {public int VerificationAttempts52 {get;set;}
 public TargetRecord Target {get;set;}=new();public string TriggerId {get;set;}="";public string JobId {get;set;}="";public string PolicySource {get;set;}="";public string ReportingSource {get;set;}="";public string Server {get;set;}="";public string ReportUtc {get;set;}="";public string CreatedUtc {get;set;}=DateTime.UtcNow.ToString("o");public string Phase {get;set;}="Ожидается восстановление отчётности";public string Detail {get;set;}="";public bool Done {get;set;}public DateTimeOffset Next {get;set;}
}
public static class ReportRecoveryPolicy30 {
 public static bool Backlog(ClientReportProbe client,int hours,DateTimeOffset now){
  if(client.QueueError.Length>0||!DateTimeOffset.TryParse(client.CollectedUtc,out var collected)||collected>now.AddMinutes(5)||now-collected>TimeSpan.FromMinutes(5)||client.UseWUServer!=1)return false;
  if(!Uri.TryCreate(client.WUServer,UriKind.Absolute,out var source)||source.Scheme is not ("http" or "https")||!Uri.TryCreate(client.WUStatusServer,UriKind.Absolute,out var reporting)||reporting.Scheme is not ("http" or "https"))return false;
  if(client.Queues.Count!=2||!client.Queues.Select(q=>q.Name).ToHashSet(StringComparer.OrdinalIgnoreCase).SetEquals(new[]{"EventCache","EventCache.v2"})||client.Queues.Any(q=>q.Files<0||q.Bytes<0))return false;
  return client.Queues.Any(q=>q.Files>0&&DateTimeOffset.TryParse(q.OldestUtc,out var at)&&at.Year>2000&&at<=now&&now-at>=TimeSpan.FromHours(hours));
 }
 public static bool Recommended(ClientReportProbe client,WsusReport report,int hours,DateTimeOffset now)=>DateTimeOffset.TryParse(report.LastReportedUtc,out var last)&&last.Year>2000&&last<=now&&now-last>=TimeSpan.FromHours(hours)&&Backlog(client,hours,now);
 public static bool NewEpisode(ReportRecovery30? prior,string reportUtc,DateTimeOffset now)=>prior==null||prior.Done&&DateTimeOffset.TryParse(prior.CreatedUtc,out var created)&&now-created>=Limits234.Hours("reportEpisode")&&DateTimeOffset.TryParse(reportUtc,out var report)&&report>created;
}
public partial class MainWindow {
 readonly Dictionary<string,ReportRecovery30> reportRecoveries=new(Store.Read("automatic-report-recovery.json",new Dictionary<string,ReportRecovery30>()),StringComparer.OrdinalIgnoreCase);

 bool AutomaticReportRecoveryEnabled=>Store.Read("automatic-report-recovery-enabled.json",true);
 void SaveReportRecoveries()=>QueueWrite236("automatic-report-recovery.json",reportRecoveries);
 RemoteJob? RecoveryTrigger(ComputerRow row)=>History.FirstOrDefault(j=>IsWsusJob(j)&&j.Targets.Any(t=>t.Host.Equals(row.Host,StringComparison.OrdinalIgnoreCase)));
 bool CanTriggerReportRecovery(RemoteJob? job,string host){var target=job?.Targets.FirstOrDefault(t=>t.Host.Equals(host,StringComparison.OrdinalIgnoreCase));return job!=null&&job.ExpectedRegistrationId157==Guid.Empty&&job.Steps.Any(s=>s.Kind is "Updates" or "UpdateScan")&&!job.Steps.Any(s=>s.Kind is "CacheCleanup" or "ReportRecovery")&&!reportRecoveries.Values.Any(p=>p.JobId==job.Id)&&target!=null&&(TerminalSuccess(target)||target.Status is "Failed" or "CompletedWithErrors")&&target.State?.ReportRequested==true&&!ReportDeferredForReboot203(target.State)&&target.State.Ended.Length>0&&CurrentIdentity(target)&&CurrentEndpoint(target);}
 void ScheduleReportRecovery(ComputerRow row,WsusReport report,ClientReportProbe client){
  if(Returning062(row.Host)||BlockReplay062(row.Host,"recovery")||Held259(row.Host)||!AutomaticReportRecoveryEnabled||row.Target.AdDisabled||!ReportRecoveryPolicy30.Recommended(client,report,ReportAgeHours(),DateTimeOffset.UtcNow))return;
  var trigger=RecoveryTrigger(row);if(!CanTriggerReportRecovery(trigger,row.Host))return;
  if(!ReportRecoveryPolicy30.NewEpisode(reportRecoveries.GetValueOrDefault(row.Host),report.LastReportedUtc,DateTimeOffset.UtcNow))return;
  var captured=ConnectionStore.Capture(row.Target);captured.State=null;captured.Output="";captured.Status="Queued";reportRecoveries[row.Host]=new(){Target=captured,TriggerId=trigger!.Id,ReportUtc=report.LastReportedUtc,Server=OverviewServer,PolicySource=client.WUServer,ReportingSource=client.WUStatusServer,Next=reportWaiting.TryGetValue(row.Host,out var waiting)?waiting.Until:DateTimeOffset.UtcNow,Detail="Ожидание свежего отчёта WSUS перед повторной диагностикой и возможной очисткой."};SaveReportRecoveries();
 }
 async Task AdvanceReportRecovery(Func<TargetRecord,Task<WsusReport>>? reportProbe=null,Func<TargetRecord,Task<ClientReportProbe>>? queueProbe=null,Func<TargetRecord,Task<LiveUpdateActivity>>? activityProbe=null,bool dispatch=true){
 if(App.RecoveryPending57)return;
  if(TransportBudget41.Paused||closing)return;var generation47=PollingControl43.Token;var ssl47=activeWsus.Ssl;var serverTarget47=ConnectionStore.Capture(new TargetRecord{Host=activeWsus.Host.Trim()});
  reportProbe??=async _=>{var settings=ReadWsus();return JsonSerializer.Deserialize<WsusReport>(await remote.Wsus(settings.Host,settings.Port,settings.Ssl,ConnectionStore.WsusName(_.Host)),Store.Options)??throw new Exception("Пустой отчёт WSUS");};queueProbe??=remote.ReadReportQueue;activityProbe??=remote.LiveUpdates;
  if(!reportRecoveries.Any(e=>!e.Value.Done&&e.Value.Next<=DateTimeOffset.UtcNow&&!repairReports234.Contains(e.Key)))return;
  try{await Task.WhenAll(reportRecoveries.Where(e=>!e.Value.Done&&e.Value.Next<=DateTimeOffset.UtcNow).OrderBy(e=>e.Value.Next).Where(e=>!repairReports234.Contains(e.Key)).Take(Math.Max(0,Limits234.Batch("repairReports",reportRecoveries.Count)-repairReports234.Count)).ToArray().Select(async entry=>{
   if(!repairReports234.Add(entry.Key))return;
   try{
   var host=entry.Key;var p=entry.Value;bool Current47()=>!p.Done&&!Returning062(host)&&!Held259(host)&&!LostObservation51(host)&&!closing&&!TransportBudget41.Paused&&!generation47.IsCancellationRequested&&(AutomaticReportRecoveryEnabled||p.JobId.Length>0)&&CurrentEndpoint(p.Target)&&CurrentIdentity(p.Target)&&p.Server==OverviewServer&&ssl47==activeWsus.Ssl&&CurrentEndpoint(serverTarget47)&&reportRecoveries.TryGetValue(host,out var current47)&&ReferenceEquals(current47,p)&&!p.Done;p.Next=DateTimeOffset.UtcNow+Limits234.Seconds("retry");
   if(!DateTimeOffset.TryParse(p.CreatedUtc,out var created)||DateTimeOffset.UtcNow-created>Limits234.Hours("reportHours")){p.Done=true;p.Phase="Требуется действие";p.Detail="Срок наблюдения за отчётностью истёк. Переданное задание не прерывалось.";return;}
   if(p.JobId.Length==0&&Computers.FirstOrDefault(r=>r.Host==host) is {} row613&&Ready613(row613)){p.Done=true;p.Phase=ReadyReason613;return;}
   var existing=History.FirstOrDefault(j=>j.Id==p.JobId);
   if(existing==null&&p.JobId.Length>0){p.Done=true;p.Phase="Требуется действие";p.Detail="Запрос отсутствует в истории. Повторная отправка исключена.";return;}
   if(existing!=null){var result=existing.Targets.FirstOrDefault(t=>t.Host.Equals(host,StringComparison.OrdinalIgnoreCase));if(result!=null&&ActiveTarget(result)){p.Phase="Восстановление отчётности выполняется";return;}if(result!=null&&TerminalSuccess(result)){
    if(!Current47())return;
    try{var server=await reportProbe(p.Target);if(!Current47())return;
     if(DateTimeOffset.TryParse(server.LastReportedUtc,out var arrival066)&&arrival066<=DateTimeOffset.UtcNow&&arrival066>DateTimeOffset.UtcNow.AddHours(-ReportAgeHours())){
      p.Done=true;p.Phase="Отчёт получен";p.Detail=Criteria45.Newer(server.LastReportedUtc,result.State?.Started??p.CreatedUtc)?"Запрос подтверждён сервером":"Получен актуальный отчёт, составленный до запроса";return;
     }
     var verified=await queueProbe(p.Target);if(!Current47())return;RememberQueue52(p.Target,server,verified);if(!CompleteQueue52(verified))throw new InvalidOperationException("Очередь прочитана не полностью");p.Done=true;p.Phase=Criteria45.Newer(server.LastReportedUtc,result.State?.Started??p.CreatedUtc)?"Свежий отчёт получен":"Очередь проверена; ожидается новый отчёт";p.Detail=QueueHint52(verified)+". Запрос отчёта выполнен; сервер подтверждает получение отдельно.";}
    catch(Exception ex){if(!Current47())return;p.VerificationAttempts52++;p.Done=p.VerificationAttempts52>=3;p.Phase=p.Done?"Требуется действие":"Проверка очереди после восстановления";p.Detail="Результат перепроверки не получен: "+ShortConnectionError(ex.Message)+". Очистка повторно не запускается.";}
   }else{p.Done=true;p.Phase="Требуется действие";p.Detail="Автоматический повтор не выполняется. Проверьте результат задания восстановления.";}return;}
   if(!AutomaticReportRecoveryEnabled){p.Done=true;p.Phase="Автоматическое восстановление отключено";return;}
   var row=Computers.FirstOrDefault(r=>r.Host.Equals(host,StringComparison.OrdinalIgnoreCase));var trigger=History.FirstOrDefault(j=>j.Id==p.TriggerId);
   if(ReportDeferredForReboot203(trigger?.Targets.FirstOrDefault(t=>t.Host.Equals(host,StringComparison.OrdinalIgnoreCase))?.State)){
    p.Done=true;p.Phase="Проверка отчётности отложена до контрольного поиска";p.Detail="Исходное задание требует перезагрузки.";return;
   }
   if(!CanTriggerReportRecovery(trigger,host)){p.Done=true;p.Phase="Требуется действие";p.Detail="Исходное задание больше не подтверждает разрешённую цель; запрос отчёта отменён.";return;}if(row==null||row.Target.AdDisabled||!CurrentEndpoint(p.Target)||!CurrentIdentity(p.Target)||p.Server!=OverviewServer){p.Done=true;p.Phase="Требуется действие";p.Detail="Изменились цель, её доступность в AD или настройки WSUS; запрос отчёта отменён.";return;}

   if(History.Any(j=>IsWsusJob(j)&&j.Targets.Any(t=>t.Host.Equals(host,StringComparison.OrdinalIgnoreCase)&&ActiveTarget(t)))){p.Detail="Ожидается завершение других заданий WSUS; установка не прерывается.";return;}
   if(LostObservation51(host)){p.Detail="Связь потеряна; диагностика отчётности отложена до проверки доступности.";return;}
   if(!Current47()||RebootReason(row).Length>0||HeaderRebootJob(row)!=null){p.Detail="Диагностика отложена до готовности клиента";return;}
   try{
    var report=await reportProbe(p.Target);if(!Current47())return;
    if(DateTimeOffset.TryParse(report.LastReportedUtc,out var recent066)&&recent066<=DateTimeOffset.UtcNow&&recent066>DateTimeOffset.UtcNow.AddHours(-ReportAgeHours())){
     p.Done=true;p.Phase="Отчёт получен";p.Detail="Диагностика очереди больше не требуется";return;
    }
    var client=await queueProbe(p.Target);if(!Current47())return;RememberQueue52(p.Target,report,client);if(!ReportRecoveryPolicy30.Recommended(client,report,ReportAgeHours(),DateTimeOffset.UtcNow)){p.Done=true;p.Phase=client.QueueError.Length>0?"Требуется действие":"Автоматическая очистка не запущена";p.Detail="Повторная проверка не подтвердила старый отчёт и накопившуюся старую очередь одновременно. Данные клиента не изменялись.";return;}
    if(!client.WUServer.TrimEnd('/').Equals(p.PolicySource.TrimEnd('/'),StringComparison.OrdinalIgnoreCase)||!client.WUStatusServer.TrimEnd('/').Equals(p.ReportingSource.TrimEnd('/'),StringComparison.OrdinalIgnoreCase)){p.Done=true;p.Phase="Требуется действие";p.Detail="Политика источника или адрес отчётности изменились; запрос отчёта отменён.";return;}
    if(RebootReason(row).Length>0||HeaderRebootJob(row)!=null){p.Detail="Сначала требуется запланированная/подтверждённая перезагрузка; очередь пока не изменяется.";return;}
    var live=await activityProbe(p.Target);if(!Current47())return;var admission=Admission231.Check(Action231.Search,live,DateTimeOffset.UtcNow);
    if(admission.Decision==Decision231.Deny){p.Done=true;p.Phase="Требуется действие";p.Detail=admission.Reason;return;}
    if(!admission.Allowed){p.Next=DateTimeOffset.UtcNow+Limits234.Seconds("installerPoll");p.Detail=admission.Reason+" · проверка "+ScenarioTime215(p.Next);return;}
    if(TransportBudget41.Paused||closing||!AutomaticReportRecoveryEnabled||!CurrentEndpoint(p.Target)||!CurrentIdentity(p.Target)||p.Server!=OverviewServer||History.Any(j=>IsWsusJob(j)&&j.Targets.Any(t=>t.Host.Equals(host,StringComparison.OrdinalIgnoreCase)&&ActiveTarget(t))))return;
    QueueReportRecovery(p);
   }catch(Exception ex){if(!Current47())return;p.Detail="Повторная диагностика пока недоступна: "+ShortConnectionError(ex.Message)+". Очистка не запускалась.";}
   }finally{
   repairReports234.Remove(entry.Key);
   if(dispatch&&!closing&&!TransportBudget41.Paused&&queue.Count>0)await SendQueue();
  }
 }));}finally{SaveReportRecoveries();RefreshAttentionButton();if(ComputerGrid.SelectedItem is ComputerRow r&&reportRecoveries.ContainsKey(r.Host))ShowCurrent();if(dispatch)await SendQueue();}
 }
 void QueueReportRecovery(ReportRecovery30 p){if(p.JobId.Length==0){p.JobId=Guid.NewGuid().ToString();SaveReportRecoveries();}var job=History.FirstOrDefault(j=>j.Id==p.JobId);
  if(job==null){var target=Store.Clone(p.Target);target.Status="Queued";target.State=null;target.Output="";job=new(){Id=p.JobId,Recovery610=true,Name="Автоматическое восстановление отчётности",OutputChannel="WSUS",ExclusiveMaintenance=true,ContinueOnError=false,Targets=new(){target},ExpectedRegistrationServer157=p.PolicySource,ExpectedRegistrationStatusServer157=p.ReportingSource,
    Steps=new(){new(){Name="Запрос отчёта WSUS без поиска",Kind="ReportOnly066"}}};History.Insert(0,job);Save();}
  p.Phase="Восстановление отчётности поставлено в очередь";p.Detail="Один запрос отчёта без очистки очереди, поиска и установки.";SaveReportRecoveries();foreach(var target in job.Targets.Where(t=>t.Host.Equals(p.Target.Host,StringComparison.OrdinalIgnoreCase)&&t.Status=="Queued"&&t.State==null))if(!queue.Any(q=>q.Job.Id==job.Id&&q.Target.Host==target.Host))queue.Enqueue((job,target));
 }
 public static string AutomaticQueueRecoveryCode(int hours,string source="",string reporting="")=>"$ErrorActionPreference='Stop';$ProgressPreference='SilentlyContinue';$dcQueue=& {\n"+RemoteService.ReportQueueScript+"\n};$dcQueue=$dcQueue|ConvertFrom-Json -ErrorAction Stop;if($dcQueue.QueueError -or @($dcQueue.Queues).Count -ne 2){throw 'Повторная проверка очереди неполная; запрос отчёта отменён.'};if($dcQueue.UseWUServer -ne 1){throw 'Политика WSUS больше не включена; запрос отчёта отменён.'};"+(source.Length>0?"if(([string]$dcQueue.WUServer).TrimEnd('/') -ine "+PowerShellBridge.Literal(source.TrimEnd('/'))+"){throw 'Источник WSUS изменился; очистка отменена.'};":"")+(reporting.Length>0?"if(([string]$dcQueue.WUStatusServer).TrimEnd('/') -ine "+PowerShellBridge.Literal(reporting.TrimEnd('/'))+"){throw 'Адрес отчётности изменился; очистка отменена.'};":"")+"$dcOld=@($dcQueue.Queues|Where-Object {$_.Files -gt 0 -and $_.OldestUtc -and ([DateTime]::UtcNow-([DateTime]$_.OldestUtc).ToUniversalTime()).TotalHours -ge "+Math.Clamp(hours,1,720)+"});if(!$dcOld.Count){'Старая очередь больше не подтверждается; очистка пропущена.';exit 0};"+CacheScripts.Build("Queue",false,false);
 void RestoreReportRecoveryQueues(){if(!AutomaticReportRecoveryEnabled)CancelUnsentReportRecoveries();foreach(var p in reportRecoveries.Values.Where(p=>!p.Done&&p.JobId.Length>0)){var job=History.FirstOrDefault(j=>j.Id==p.JobId);if(job==null)continue;foreach(var t in job.Targets.Where(t=>t.Host.Equals(p.Target.Host,StringComparison.OrdinalIgnoreCase)&&t.Status=="Queued"&&t.State==null))if(!queue.Any(q=>q.Job.Id==job.Id&&q.Target.Host==t.Host))queue.Enqueue((job,t));}}
 void CancelUnsentReportRecoveries(string? host=null){foreach(var p in reportRecoveries.Values.Where(p=>!p.Done&&(host==null||p.Target.Host.Equals(host,StringComparison.OrdinalIgnoreCase)))){var job=History.FirstOrDefault(j=>j.Id==p.JobId);if(job==null){p.Done=true;p.Phase="Автоматическое восстановление отключено";continue;}var targets=job.Targets.Where(t=>t.Host.Equals(p.Target.Host,StringComparison.OrdinalIgnoreCase)&&t.Status=="Queued"&&t.State==null).ToList();foreach(var t in targets){t.Status="Cancelled";t.State=new(){Status="Cancelled",Ended=DateTime.UtcNow.ToString("o")};}if(targets.Count>0){var keep=queue.Where(q=>q.Job.Id!=job.Id).ToList();queue.Clear();foreach(var q in keep)queue.Enqueue(q);p.Done=true;p.Phase="Автоматическое восстановление отменено до отправки";}}Save();SaveReportRecoveries();RefreshAttentionButton();}
 static string ReportRecoveryText(ReportRecovery30? recovery,string jobId,bool showOtherRecovery){
  if(recovery==null||recovery.Done&&recovery.Phase is ("Автоматическая очистка не запущена" or
     "Автоматическое восстановление отключено" or "Проверка отчётности отложена до контрольного поиска"))return "";
  bool sameJob=jobId.Length>0&&(jobId==recovery.TriggerId||jobId==recovery.JobId);
  if(!sameJob&&(!showOtherRecovery||recovery.Done))return "";
  return "\n\n## Автоматическое восстановление отчётности\n"+recovery.Phase+
   (recovery.Detail.Length>0?"\n"+recovery.Detail:"");
 }
}

