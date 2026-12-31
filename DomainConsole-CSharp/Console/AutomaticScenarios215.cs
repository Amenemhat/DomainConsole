using DomainConsole.Shared;

namespace DomainConsole;

public enum ScenarioStep215 { ServerReport, ClientState, EffectiveOffers, SearchAndReport }

public sealed class ClientScenario215 {
 public string Scope {get;set;}="";
 public string Kind {get;set;}="";
 public string PendingJob237 {get;set;}="";
 public string WaitingLane234 {get;set;}="";
 public DateTimeOffset WaitingSince234 {get;set;}
 public int Step {get;set;}
 public int Stagnant060 {get;set;}
 public string Evidence060 {get;set;}="";
 public DateTimeOffset FirstDue060 {get;set;}
 public int Attempts {get;set;}
 public int Operations {get;set;}
 public DateTimeOffset Started {get;set;}
 public DateTimeOffset Next {get;set;}
 public string Detail {get;set;}="";
 public string JobId {get;set;}="";
 public DateTimeOffset StepStarted {get;set;}
 public bool RetrySearch {get;set;}
 public int Exhaustions {get;set;}
 public DateTimeOffset RetrySeriesAt {get;set;}
 public bool Paused {get;set;}
 public bool Finished {get;set;}
 public int LocalFailures217 {get;set;}
 public bool Restarted217 {get;set;}
 public bool ReportOnly217 {get;set;}
 public string SearchJob217 {get;set;}="";
 public bool Resolved217 {get;set;}
 public DateTimeOffset Completed217 {get;set;}
 public bool Extended223 {get;set;}
 public DateTimeOffset RetrySince223 {get;set;}
 public bool RetriedTimeout225 {get;set;}
 // Detach the stopped step so its late continuation fails the reference check.
 public ClientScenario215 AfterStop259(){
  var saved=(ClientScenario215)MemberwiseClone();
  saved.JobId="";saved.StepStarted=default;saved.WaitingSince234=default;saved.WaitingLane234="";
  if(!saved.Finished){
   saved.Step=0;saved.Next=default;saved.RetrySearch=false;
   saved.Detail="После остановки нужна повторная оценка";
  }
  return saved;
 }
 public string CompletedReport225 {get;set;}="";
}

public partial class MainWindow {
 const string ScenarioFile215="wsus-scenarios.json";
 static TimeSpan ScenarioLimit215=>Limits234.Hours("recovery");
 readonly Dictionary<string,ClientScenario215> scenarios215=new(
  Store.Read(ScenarioFile215,new Dictionary<string,ClientScenario215>()),StringComparer.OrdinalIgnoreCase);
 sealed record ScenarioRule215(string Name,string Explanation,params ScenarioStep215[] Steps);
 sealed record ScenarioResult215(bool Advance,string Detail="",RemoteJob? Job=null,bool Stop=false,DateTimeOffset? DeferredUntil=null);

 static ScenarioRule215 ScenarioRuleFor215(string kind)=>kind switch{
  "Compare" or "Discrepancy"=>new("Сверка обновлений","Сравниваем назначения WSUS и предложения Windows. Поиск только читает список и запрашивает отчёт.",
   ScenarioStep215.ServerReport,ScenarioStep215.ClientState,ScenarioStep215.EffectiveOffers,ScenarioStep215.ServerReport),
  "Stale" or "WsusIncomplete" or "NoWsus" or "ReportPending"=>new("Обновление отчётности",
   "Перечитываем WSUS, проверяем клиент и запрашиваем отчёт по подтверждённому источнику.",
   ScenarioStep215.ServerReport,ScenarioStep215.ClientState,ScenarioStep215.SearchAndReport,ScenarioStep215.ServerReport),
  "SyncError" or "Error" or "Warning" or "Unknown"=>new("Повтор проверки обновлений","Проверяем текущую активность, запускаем штатный поиск и подтверждаем результат по свежему отчёту WSUS.",
   ScenarioStep215.SearchAndReport,ScenarioStep215.ServerReport),
  "Unreachable"=>new("Проверка доступности","Подтверждаем связь, перечитываем отчёт и сверяем результат поиска.",
   ScenarioStep215.ClientState,ScenarioStep215.ServerReport,ScenarioStep215.SearchAndReport,ScenarioStep215.ServerReport),
  "Reboot"=>new("Контроль перезагрузки","Читаем флаги Windows. После разрешённой перезагрузки продолжает штатный контроль.",
   ScenarioStep215.ClientState),
  "IdentityConflict"=>new("Проверка идентичности WSUS","Читаем ID клиента и отчёт сервера. Подтверждённое переназначение продолжает существующая перерегистрация.",
   ScenarioStep215.ClientState,ScenarioStep215.ServerReport),
  "Access"=>new("Требуется доступ WinRM","Уточните подключение и учётную запись в карточке клиента."),
  "Needed"=>new("Подготовка к установке","Проверяем предложения Windows и применяем расписание клиента.",
   ScenarioStep215.EffectiveOffers,ScenarioStep215.ServerReport),
  "Working" or "Download" or "Install"=>new("Наблюдение за операцией","Сценарий использует прогресс уже работающего задания или установщика."),
  "AdDisabled"=>new("Компьютер отключён в AD","Автоматические действия приостановлены."),
  _=>new("Состояние подтверждено","Дополнительные проверки не требуются.")
 };

 static string ScenarioStepName215(ScenarioStep215 step)=>step switch{
  ScenarioStep215.ServerReport=>"Чтение отчёта WSUS",
  ScenarioStep215.ClientState=>"Связь, политика и флаги клиента",
  ScenarioStep215.EffectiveOffers=>"Сверка одобрений и поиск Windows",
  _=>"Поиск Windows и запрос отчёта"
 };
 bool HasUnresolvedOffers215(ComputerRow row,CachedWsusReport? cache,DateTimeOffset now)=>
  cache is {Found:true}&&CacheMatches(cache)&&NeedsOfferReview210(row,cache.Report)&&EffectiveUpdateViewFor210(row,cache,now)==null;
 bool ScenarioGovernsInstall215(ComputerRow row,CachedWsusReport cache,DateTimeOffset now)=>
  scenarios215.GetValueOrDefault(row.Host)?.Paused==true||
   !(cache.Report.ApprovedFailedCount>0&&Independent066(cache.Report))&&HasUnresolvedOffers215(row,cache,now);

 string ScenarioKind215(ComputerRow row,DateTimeOffset now){
  if(row.Target.AdDisabled)return "AdDisabled";
  if(IdentityConflict58(row.Host))return "IdentityConflict";
  var kind=row.Outcome;
  if(kind is "Reboot" or "Working" or "Access")return kind;
  if(CurrentReportWait61(row.Host) is {} awaiting066&&!ReportWaitExpired61(awaiting066))return "ReportPending";
  if(kind is "Error" or "SyncError" or "Warning")return kind;
  if(CurrentReportWait61(row.Host) is {} wait)return ReportWaitExpired61(wait)?"Stale":"ReportPending";
  if(kind is "Success" or "WsusHealthy")return kind;
  if(kind is ("Needed" or "WsusIncomplete" or "Discrepancy" or "ReportPending")&&
     HasUnresolvedOffers215(row,reportCache.GetValueOrDefault(row.Host),now))return "Compare";
  if(LinkKind(row.Host)=="Access")return "Access";
  if(kind=="Unknown"&&LinkKind(row.Host)=="Unreachable")return "Unreachable";
  return kind;
 }

 string ScenarioScope215(ComputerRow row)=>
  OverviewServer+"|"+activeWsus.Ssl+"|"+Identity40.EndpointKey(row.Target);
 void SaveScenarios215()=>QueueWrite236(ScenarioFile215,scenarios215);
 static bool ScenarioExpired215(ClientScenario215 run,DateTimeOffset now)=>
  run.FirstDue060!=default&&now>=run.FirstDue060+ScenarioLimit215||(run.WaitingLane234.Length==0||run.WaitingSince234==default?now:run.WaitingSince234)>=run.Started+ScenarioLimit215;
 static DateTimeOffset RetryAt223(DateTimeOffset first,DateTimeOffset now,DateTimeOffset deadline,int spreadSeconds){
  // Use scheduled wall-clock slots. Skip missed slots after sleep or restart.
  foreach(int minute in new[]{Limits234.Get("first"),Limits234.Get("second"),Limits234.Get("third")}){
   var due=first.AddMinutes(minute).AddSeconds(spreadSeconds);
   if(due>now)return due<deadline?due:deadline;
  }
  var origin=first.AddSeconds(spreadSeconds);
  var late=now>=origin.AddDays(1);
  var interval=Limits234.Minutes(late?"late":"hourly");
  if(late)origin=origin.AddDays(1);
  var next=origin+interval*(Math.Floor((now-origin)/interval)+1);
  if(!late&&next>origin.AddDays(1))next=origin.AddDays(1);
  return next<deadline?next:deadline;
 }
 static int ScenarioSpread223(string host)=>(int)(host.ToUpperInvariant().Aggregate(17,(h,c)=>unchecked(h*31+c))&0x7fffffff)%Math.Max(1,Limits234.Get("spread"));
 static void DeferScenario223(ClientScenario215 run,DateTimeOffset now,DateTimeOffset next,string reason){
  if(run.WaitingLane234.Length>0&&run.WaitingSince234==default)run.WaitingSince234=now;
  if(next<=now)next=now.AddSeconds(Math.Max(1,Limits234.Get("busy")));
  run.Next=next;
  run.Detail=reason;
 }
 static bool ScenarioDidWork223(TargetRecord target)=>
  target.State is {Deferred52:false} state&&(state.UpdateOperationStarted||
   state.Results.Any(result=>result.Kind==RestartStep217||result.Kind==ReportStep217||
    state.SchemaVersion<28&&result.Kind=="UpdateScan"));
 static bool ScenarioWasDeferred223(TargetRecord target)=>target.Status=="LaunchRejected"||
  target.State is {Deferred52:true}||target.Status=="InterventionRequired"&&
  target.State?.Error.StartsWith("Задание не отправлено за ",StringComparison.Ordinal)==true;

 static bool RepeatBitsObservation223(TargetRecord target)=>
  target.Status=="InterventionRequired"&&target.State is {ManagedSource54:true,UpdateOperationStarted:true,RebootRequired:false} state&&
  DateTimeOffset.TryParse(state.Ended,out _)&&state.RebootEvidence?.Required!=true&&state.ServiceRecoveryError47.Length==0&&
  state.RestoreStatus is not ("Pending" or "InterventionRequired")&&
  state.StopStatus is ("" or "ObserverClosed237")&&
  (state.ObserverClosed066&&state.StopStatus=="ObserverClosed237"||
   state.Results.LastOrDefault() is {Kind:"UpdateScan" or "Updates",ExitCode:not 0} step&&
   step.Error.StartsWith("Ожидание передачи BITS завершено.",StringComparison.Ordinal)||
   state.StopStatus=="ObserverClosed237"&&state.Error.StartsWith("Ожидание передачи BITS завершено.",StringComparison.Ordinal));

 static bool ReopenBitsScenario223(ClientScenario215 run,TargetRecord target,DateTimeOffset now){
  if(!run.Finished||run.Resolved217||run.Paused||
     !run.Detail.StartsWith("Завершение прежней операции не подтверждено",StringComparison.Ordinal)||
     !RepeatBitsObservation223(target)||!DateTimeOffset.TryParse(target.State?.Ended,out var ended)||
     (run.PendingJob237.Length>0?target.State!.Id!=run.PendingJob237:ended>run.Completed217))return false;
  if(ScenarioExpired215(run,now)){run.FirstDue060=run.Started=now;run.RetrySince223=default;}
  run.PendingJob237="";run.Completed217=default;run.Finished=false;run.Step=0;run.Next=now;
  run.RetrySearch=false;run.ReportOnly217=true;run.SearchJob217=target.State!.Id;
  run.Detail="Наблюдение BITS завершено · сверяем отчёт WSUS";
  return true;
 }

 static bool DownloadOwnsScenarioSlot223(TargetRecord target,bool fresh)=>fresh&&target.Status=="Running"&&
  target.State is {ManagedSource54:true,UpdateOperationStarted:true} state&&
  (state.WaitPhase207==UpdateWaitPhase.Download||state.Stage.StartsWith("Скачивание · ",StringComparison.Ordinal)||
   state.ManagedBits187?.State=="Transferring");

 static bool HasScenarioSearchSlot223(IEnumerable<(TargetRecord Target,bool Fresh)> active){
  return Limits234.Free("search",active.Count(x=>UsesSearch234(x.Target,x.Fresh)));
 }
 bool HasScenarioSearchSlot223()=>Free234("search");

 static void UpgradeScenario223(ClientScenario215 run,DateTimeOffset now){
  if(run.Extended223)return;
  run.Extended223=true;
  if(run.Finished&&!run.Resolved217&&
     (run.Detail.StartsWith("Попытки исчерпаны.",StringComparison.Ordinal)||
      run.Detail.StartsWith("Исчерпан общий срок",StringComparison.Ordinal))){
   run.Started=now;run.Finished=false;run.Attempts=0;run.Operations=0;
  }
  if(!run.Finished&&run.JobId.Length==0){run.Step=0;run.Next=now;}
 }

 static void ScheduleSeries(ClientScenario215 run,DateTimeOffset now,string host){
  if(run.RetrySeriesAt!=default)return;
  run.Exhaustions=Math.Min(10000,run.Exhaustions+1);
  run.RetrySeriesAt=now+Limits234.Hours(run.Exhaustions==1?"series1":run.Exhaustions==2?"series2":"series3")
   +TimeSpan.FromSeconds(ScenarioSpread223(host));
 }
 static ClientScenario215 NextSeries(ClientScenario215 old,DateTimeOffset now)=>new(){
  Scope=old.Scope,Started=now,Next=now,Extended223=true,Exhaustions=old.Exhaustions,
  Restarted217=old.Restarted217,ReportOnly217=old.ReportOnly217,SearchJob217=old.ReportOnly217?old.SearchJob217:""
 };
 void CompleteScenario215(ComputerRow row,ClientScenario215 run,string detail,bool success){
  run.Finished=true;run.Resolved217=success;run.Completed217=DateTimeOffset.UtcNow;
  if(success){run.Stagnant060=0;run.Exhaustions=0;run.RetrySeriesAt=default;run.ReportOnly217=false;}
  else if(detail.StartsWith("Истёк срок сценария",StringComparison.Ordinal)&&run.PendingJob237.Length==0)
   ScheduleSeries(run,run.Completed217,row.Host);
  run.JobId="";run.StepStarted=default;run.RetrySearch=false;run.Detail=detail;
  run.CompletedReport225=ScenarioReportKey225(row);
  SaveScenarios215();
  Event31(row.Host,"scenario215",run.Kind+"|"+run.Started.ToString("o"),
   success?"Сценарий завершён":"Сценарий требует внимания",success?"Success":"Warning",detail);
 }

 bool SettleObservation069(ComputerRow row,ClientScenario215? run){
  if(run is not {Paused:false,JobId:"",PendingJob237:""}||run.Finished&&run.Resolved217||
     run.Scope!=ScenarioScope215(row)||row.Working||Held259(row.Host)||Returning062(row.Host)||BlockReplay062(row.Host)||
     AssessClientCore41(row) is not {Kind:"WsusHealthy",Title:Healthy069})return false;
  run.Kind="WsusHealthy";
  CompleteScenario215(row,run,Healthy069+" · повторный поиск не требуется",true);
  return true;
 }
 async Task AdvanceScenarios215(ComputerRow? preferred=null){
  var now=DateTimeOffset.UtcNow;
  if(preferred==null&&!AutoInstallAllowed209())return;
  var batch=new List<(ComputerRow Row,string Kind)>();
  var available=preferred!=null?1:Math.Max(0,Limits234.Batch("steps",Computers.Count)-steps234.Count);
  if(available==0)return;
  var beforeIndex=refreshJobs39;refreshJobs39??=IndexJobs39(History);
  bool upgraded=false;
  try{
   var candidates=preferred!=null?Computers.Where(row=>ReferenceEquals(row,preferred)):
    Computers.OrderBy(row=>scenarios215.GetValueOrDefault(row.Host) is {WaitingLane234.Length:>0} waiting&&waiting.Next<=now?0:1)
      .ThenBy(row=>scenarios215.GetValueOrDefault(row.Host) is {WaitingLane234.Length:>0} run?run.WaitingSince234:scenarios215.GetValueOrDefault(row.Host)?.Next??DateTimeOffset.MinValue);
   foreach(var candidate in candidates){
    if(LostObservation51(candidate.Host)||immediate234.Contains(candidate.Host)||steps234.Contains(candidate.Host)||reviews234.Contains(candidate.Host)||bits234.Contains(candidate.Host)||candidate.Target.AdDisabled||ConnectionStore.Disconnected54(candidate.Host))continue;
    var run=scenarios215.GetValueOrDefault(candidate.Host);
    if(Held259(candidate.Host)||Returning062(candidate.Host)||BlockReplay062(candidate.Host))continue;
    if(run is {Paused:true} && IsLegacyStop259(run)){
     run.Paused=false;scenarios215[candidate.Host]=run.AfterStop259();Hold259(candidate.Host,now);upgraded=true;continue;
    }
    if(run?.Paused==true)continue;
    if(preferred==null&&string.IsNullOrEmpty(run?.JobId)&&Green613(candidate.Outcome)){
     if(run is {Finished:false}&&run.StepStarted==default)CompleteScenario215(candidate,run,ReadyReason613,true);
     continue;
    }
    if(run!=null&&run.FirstDue060==default){run.FirstDue060=run.Started==default?now:run.Started;upgraded=true;}
    if(run is {Extended223:false}){UpgradeScenario223(run,now);upgraded=true;}
    if(run!=null&&run.Scope!=ScenarioScope215(candidate)){scenarios215.Remove(candidate.Host);upgraded=true;run=null;}
    if(SettleObservation069(candidate,run))continue;
    if(run is {Finished:true,Resolved217:false}){
     if(run.RetrySeriesAt==default&&run.PendingJob237.Length==0&&
        (run.Detail.StartsWith("Истёк срок сценария",StringComparison.Ordinal)||run.Detail.StartsWith("Попытки исчерпаны",StringComparison.Ordinal))){
      ScheduleSeries(run,run.Completed217==default?now:run.Completed217,candidate.Host);upgraded=true;
     }
     if(run.RetrySeriesAt!=default?now>=run.RetrySeriesAt||ChangedEvidence060(candidate,run):NeedsNewRun217(candidate,run)){
      if(HostJobs39(candidate.Host).Any(x=>IsWsusJob(x.Job)&&ActiveTarget(x.Target)))continue;
      if(run.PendingJob237.Length>0&&HostJobs39(candidate.Host).FirstOrDefault(x=>x.Job.Id==run.PendingJob237).Target?.State is not {Ended.Length:>0}){
       run.Detail="Итог прежнего задания не найден. Повторная отправка отключена.";
       run.RetrySeriesAt=default;run.PendingJob237="";run.Resolved217=true;upgraded=true;continue;
      }
      var previous=run;
      scenarios215[candidate.Host]=run=NextSeries(previous,now);upgraded=true;
      Event31(candidate.Host,"series259",now.ToString("o"),"Повторная оценка сценария","Info",
       "Предыдущая серия · попыток "+previous.Attempts+" · "+previous.Detail);
     }
    }
    var status=ScenarioKind215(candidate,now);
    if(run is {Finished:true,Resolved217:false}&&
       run.Detail.StartsWith("Завершение прежней операции не подтверждено",StringComparison.Ordinal)&&
       HostJobs39(candidate.Host).FirstOrDefault(entry=>IsWsusJob(entry.Job)&&entry.Target.Status!="LaunchRejected"&&(run.PendingJob237.Length==0||entry.Job.Id==run.PendingJob237)&&CurrentEndpoint(entry.Target)&&CurrentIdentity(entry.Target)).Target is {} last&&
       ReopenBitsScenario223(run,last,now))upgraded=true;
    if(run!=null&&run.JobId.Length==0&&run.StepStarted!=default){
     var savedJob=HostJobs39(candidate.Host).FirstOrDefault(entry=>entry.Job.InstallScope209 is {RequestReport215:true} scope&&
      scope.ReportServer==OverviewServer+"|"+activeWsus.Ssl&&CurrentEndpoint(entry.Target)&&CurrentIdentity(entry.Target)&&
      DateTimeOffset.TryParse(entry.Job.Created,out var created)&&created>=run.StepStarted).Job;
     if(savedJob!=null){run.JobId=savedJob.Id;SaveScenarios215();}
    }
    if(run!=null&&run.JobId.Length>0){
     var (job,observed)=HostJobs39(candidate.Host).FirstOrDefault(x=>x.Job.Id==run.JobId);
     if(observed==null){CompleteScenario215(candidate,run,"Сохранённое задание не найдено. Проверьте историю клиента.",false);continue;}
     if(ActiveTarget(observed)){
      if(ScenarioExpired215(run,now)){run.PendingJob237=run.JobId;ScheduleSeries(run,now,candidate.Host);CompleteScenario215(candidate,run,"Срок наблюдения истёк · проверьте результат задания",false);}
      continue;
     }
     if(reportWaiting.GetValueOrDefault(candidate.Host) is {} stopped&&stopped.Id==job.Id&&stopped.Stopped||
        observed.Status=="Cancelled"){
      Hold259(candidate.Host,now);scenarios215[candidate.Host]=run.AfterStop259();
      SaveScenarios215();continue;
     }
     RestoreScenarioReportWait215(candidate,job,observed);
     var pending=CurrentReportWait61(candidate.Host);
     if(pending!=null&&!ReportWaitExpired61(pending))continue;
     status=ScenarioKind215(candidate,now);
     run.JobId="";run.StepStarted=default;
     if(observed.State?.RefreshScope234==true){
      run.Kind="Needed";run.Step=0;run.Next=now;run.RetrySearch=false;run.ReportOnly217=false;
      run.Detail="Обновляем назначения WSUS перед продолжением";SaveScenarios215();continue;
     }
     if(ScenarioWasDeferred223(observed)){
      if(ScenarioExpired215(run,now)){ScheduleSeries(run,now,candidate.Host);CompleteScenario215(candidate,run,"Требуется действие · не удалось получить допуск за срок сценария",false);continue;}
      run.RetrySearch=true;
      DeferScenario223(run,now,now+Limits234.Seconds("retry"),ScenarioJobError217(observed));
      SaveScenarios215();continue;
     }
     if(job.Recovery610&&job.Steps.Any(s=>s.Kind=="ServiceRepair066")){
      run.Restarted217=true;
      if(observed.Status!="Completed"){CompleteScenario215(candidate,run,"Результат восстановления · "+ScenarioJobError217(observed),false);continue;}
      run.RetrySearch=true;run.Next=now;run.Detail="Службы восстановлены · продолжение проверки";SaveScenarios215();continue;
     }
     run.Restarted217|=observed.State?.Results.Any(step=>step.Kind==RestartStep217)==true;
     if(ScenarioDidWork223(observed))run.Operations++;
     if(observed.State is {} result&&CompletedScenarioSearch217(result))run.SearchJob217=job.Id;
     if(ScenarioReportConfirmed217(candidate,job,observed,now)&&run.SearchJob217.Length>0){
      var search=HostJobs39(candidate.Host).FirstOrDefault(entry=>entry.Job.Id==run.SearchJob217).Target?.State;
      var report=reportCache[candidate.Host].Report;
      bool consistent=report.RequiredComplete&&report.RequiredError.Length==0&&report.LastSyncResult=="Succeeded"&&
       report.ApprovedFailedCount==0&&report.NeededCount!=null&&
       (search?.UpdatesRemaining==report.NeededCount||
        EffectiveUpdateViewFor210(candidate,reportCache[candidate.Host],now) is {Offers.Count:>0});
      if(consistent&&status is ("WsusHealthy" or "Success" or "Needed")){
       run.Kind=status;
       if(status=="Needed"&&UpdateClocks613(candidate,now))QueueWrite236(InstallWatchFile209,installWatches209);
       CompleteScenario215(candidate,run,status=="Needed"?InstallWaitText209(candidate,reportCache[candidate.Host],RebootViewFor40(candidate),now):
        "Готовность подтверждена свежим отчётом",true);
       continue;
      }
      run.ReportOnly217=false;
      run.Step++;
      run.RetrySearch=true;
      run.Next=now;
     }else if(observed.State is {} terminal&&ReportDeferredForReboot203(terminal)){
      run.ReportOnly217=false;
      run.Next=now;
     }else if(run.SearchJob217.Length>0&&observed.State?.ReportRequested==true){
      run.ReportOnly217=true;run.RetrySearch=true;
      DeferScenario223(run,now,now+Limits234.Seconds("reportPoll"),"Поиск завершён · ожидается свежий отчёт WSUS");
     }else if(job.Steps.Any(step=>step.Kind==RestartStep217)&&
              observed.State?.Results.Any(step=>step.Kind==RestartStep217&&step.ExitCode!=0)!=false){
      CompleteScenario215(candidate,run,"Групповой перезапуск не подтверждён · "+ScenarioJobError217(observed),false);
      continue;
     }else if(RepeatBitsObservation223(observed)){
      run.RetrySearch=false;run.ReportOnly217=false;
      ScheduleSeries(run,now,candidate.Host);
      CompleteScenario215(candidate,run,"Наблюдение BITS завершено · ожидаем новые данные WSUS без повторного поиска",false);
      continue;
     }else if(observed.Status=="InterventionRequired"||observed.State is {Ended.Length:0}){
      run.PendingJob237=job.Id;
      CompleteScenario215(candidate,run,"Завершение прежней операции не подтверждено · "+ScenarioJobError217(observed),false);
      continue;
     }else if(CanRepeatSearch215(observed)&&!run.RetriedTimeout225){
      run.RetriedTimeout225=true;run.ReportOnly217=false;run.RetrySearch=true;
      var steps=ScenarioRuleFor215(run.Kind).Steps;
      run.Step=Math.Max(0,Array.FindIndex(steps,step=>step is ScenarioStep215.SearchAndReport or ScenarioStep215.EffectiveOffers));
      run.Next=now;run.Attempts++;
      run.Detail="Срок поиска истёк · штатная проверка в очереди";
     }else{
      if(LocalSearchFailure217(observed))run.LocalFailures217++;
      run.RetrySearch=true;
      DelayScenario215(candidate,run,now,ScenarioJobError217(observed));
     }
     SaveScenarios215();
    }
    if(run is {ReportOnly217:false}&&status is ("WsusHealthy" or "Success")&&(!run.Finished||run.Kind!=status)){
     run.Kind=status;CompleteScenario215(candidate,run,"Готовность подтверждена свежими данными",true);continue;
    }
    if(status is ("Needed" or "Compare" or "Discrepancy")&&WaitingForContent210(reportCache.GetValueOrDefault(candidate.Host),now))continue;
    if(run is {RetrySearch:true}&&status is ("Error" or "SyncError" or "Warning" or "Stale" or "Compare" or "Discrepancy" or "Needed"))
     status=run.Kind;
    if(run is {Finished:true,Resolved217:false}&&run.RetrySeriesAt>now)continue;
    if(run!=null&&ScenarioExpired215(run,now)&&run.Kind is not ("Success" or "WsusHealthy")){
     if(!run.Finished)CompleteScenario215(candidate,run,"Истёк срок сценария · "+run.Detail,false);
     continue;
    }
    if(CurrentReportWait61(candidate.Host) is {} wait&&!ReportWaitExpired61(wait))continue;
    if(HostJobs39(candidate.Host).Any(x=>IsWsusJob(x.Job)&&ActiveTarget(x.Target)))continue;
    if(status=="Reboot")continue; // Dedicated boot observation uses the regular client snapshot.
    if(preferred==null&&status=="Needed"&&reportCache.TryGetValue(candidate.Host,out var waiting613)&&
       rebootSnapshots.TryGetValue(candidate.Host,out var snap613)&&Deadlines613(candidate,waiting613,snap613,now).Count>0)continue;
    if(status=="Needed"&&run is not {RetrySearch:true}&&
       (!reportCache.TryGetValue(candidate.Host,out var needed)||!CanReviewInstall209(candidate,needed,now)||
        EffectiveUpdateViewFor210(candidate,needed,now)!=null))continue;
    if(status is ("Unknown" or "Unreachable")&&run==null&&!reportCache.ContainsKey(candidate.Host)&&
       !clientConnections.ContainsKey(candidate.Host))continue;
    if(ScenarioRuleFor215(status).Steps.Length==0)continue;
    if(run!=null&&(run.Next>now&&!run.Finished||run.Kind==status&&run.Finished))continue;
    batch.Add((candidate,status));if(batch.Count>=available)break;
   }
  }finally{
   refreshJobs39=beforeIndex;
   if(upgraded)SaveScenarios215();
  }
  await Task.WhenAll(batch.Select(pair=>AdvanceClientScenario215(pair.Row,pair.Kind,now)));
 }

 async Task AdvanceClientScenario215(ComputerRow row,string kind,DateTimeOffset now){
  var run=scenarios215.GetValueOrDefault(row.Host);
  if(run==null||run is {Finished:true,Resolved217:true}&&run.Kind!=kind){
   run=new(){Scope=ScenarioScope215(row),Started=now,Extended223=true};
   scenarios215[row.Host]=run;
  }
  var rule=ScenarioRuleFor215(kind);
  if(run.FirstDue060==default)run.FirstDue060=run.Started==default?now:run.Started;
  if(run.Kind!=kind){
   bool sameReport=run.Kind is ("Stale" or "WsusIncomplete" or "NoWsus" or "ReportPending")&&
    kind is ("Stale" or "WsusIncomplete" or "NoWsus" or "ReportPending")&&!run.Finished;
   run.Kind=kind;if(!sameReport)run.Step=0;run.Finished=false;run.RetrySearch=false;run.StepStarted=default;
   if(!sameReport)Event31(row.Host,"scenario215",kind+"|"+run.Started.ToString("o"),"Авто · оценка сценария","Info",rule.Name+" · решение о запуске ещё не принято");
  }
  if(run.Step>=rule.Steps.Length){
   // A completed pass is not step one. Only the missing evidence may be retried.
   var cached=reportCache.GetValueOrDefault(row.Host);
   var detail=Remaining060(row,run,cached,now);
   if(run.Kind=="Needed"&&cached!=null&&!HasUnresolvedOffers215(row,cached,now)){
    CompleteScenario215(row,run,detail,true);return;
   }
   FinishPass060(row,run,now,detail);return;
  }
  if(!immediate234.Contains(row.Host)&&kind is ("Compare" or "Discrepancy" or "Needed" or "WsusIncomplete" or "ReportPending" or "Stale" or "Error")&&
     reportCache.TryGetValue(row.Host,out var seen061)&&(ReuseEmpty062(row,seen061,now)||seen061.Report.NeededCount>0&&EffectiveUpdateViewFor210(row,seen061,now) is {Offers.Count:0})){
   ScheduleSeries(run,now,row.Host);
   CompleteScenario215(row,run,(ReuseEmpty062(row,seen061,now)?ComparedText061(seen061.Report):"Нет совпадений для установки")+" · повтор поиска не требуется",false);return;
  }
  var step=rule.Steps[run.Step];
  run.StepStarted=DateTimeOffset.UtcNow;run.Detail=ScenarioStepName215(step)+" · выполняется";
  SaveScenarios215();
  if(!steps234.Add(row.Host))return;
  bool manual=immediate234.Contains(row.Host);
  if(run.WaitingLane234.Length>0&&run.WaitingSince234!=default){
   var elapsed=DateTimeOffset.UtcNow-run.WaitingSince234;
   if(elapsed>TimeSpan.Zero){run.Started+=elapsed;if(run.RetrySince223!=default)run.RetrySince223+=elapsed;}
  }
  run.WaitingSince234=default;run.WaitingLane234="";
  var generation=PollingControl43.Token;
  bool Current()=>(manual?!closing:AutoInstallAllowed209())&&(manual||!run.Paused)&&!generation.IsCancellationRequested&&Computers.Contains(row)&&
   (manual||!Green613(row.Outcome)&&!ManualPreparationPending(row.Host)&&!Held259(row.Host))&&
   !row.Target.AdDisabled&&!ConnectionStore.Disconnected54(row.Host)&&
   ScenarioScope215(row)==run.Scope&&ReferenceEquals(run,scenarios215.GetValueOrDefault(row.Host));
  void Progress(string message){if(Current()){run.Detail=message;PaintScenario215(row);}}
  try{
   PaintScenario215(row);
   if(!manual&&!run.ReportOnly217&&step!=ScenarioStep215.ServerReport&&Current()&&UnchangedFailure067(row)){
    ScheduleSeries(run,DateTimeOffset.UtcNow,row.Host);
    CompleteScenario215(row,run,"Состав обновлений прежний · ошибка скачивания BITS · поиск не повторяется",false);return;
   }
   if(!manual&&!run.ReportOnly217&&step!=ScenarioStep215.ServerReport&&Current()&&ReusableScan066(row,DateTimeOffset.UtcNow) is {} recent066){
    run.SearchJob217=recent066;run.RetrySearch=false;run.ReportOnly217=false;
    ScheduleSeries(run,DateTimeOffset.UtcNow,row.Host);
    CompleteScenario215(row,run,"Использован завершённый поиск · новых назначений нет · повтор не требуется",false);
    return;
   }
   if(step!=ScenarioStep215.ServerReport&&!run.ReportOnly217&&!manual&&!await RepairIfNeeded234(row)){
    var repairWait=RemoteService.SnapshotWait42(ConnectionStore.Capture(row.Target));
    if(repairWait?.Kind=="RepairPending610"||repairWait?.Kind=="RepairFailed"&&repairs234.GetValueOrDefault(row.Host)<Limits234.Get("repairs")){
     run.Next=repairWait.Next;run.Detail=repairWait.Message;SaveScenarios215();return;
    }
    if(repairingCollectors47.Contains(row.Host)||LostObservation51(row.Host)){
     run.Next=DateTimeOffset.UtcNow+Limits234.Seconds("retry");run.Detail="Ожидается результат восстановления или возврат связи";SaveScenarios215();return;
    }
    CompleteScenario215(row,run,"Попытки автоматического восстановления сборщика исчерпаны · доступно ручное восстановление",false);return;
   }
   if(!Current())return;
   if(!manual&&SettleObservation069(row,run))return;
   var result=await PerformScenarioStep215(row,run,step,Current,Progress,generation);
   if(result.Job!=null&&Current()){
    if(manual){result.Job.Immediate234=true;result.Job.Manual56=true;}
    run.JobId=result.Job.Id;run.Detail=result.Detail;
    SaveScenarios215();
    await SendQueue(manual?result.Job.Id:"");
    return;
   }
   if(!Current()||run.Finished||LostObservation51(row.Host))return;
   run.StepStarted=default;
   if(result.Stop){CompleteScenario215(row,run,result.Detail,false);return;}
   if(result.DeferredUntil is {} until)DeferScenario223(run,DateTimeOffset.UtcNow,until,result.Detail);
   else{
    run.Operations++;
    if(result.Advance){run.Step++;run.Detail=result.Detail;run.Next=DateTimeOffset.UtcNow;}
    else DelayScenario215(row,run,DateTimeOffset.UtcNow,result.Detail);
   }
   SaveScenarios215();
  }catch(Exception ex) when(!App.IsRenderFailure(ex)){
   if(Current()&&run.JobId.Length==0){
    run.StepStarted=default;
    var at=DateTimeOffset.UtcNow;
    if(ex is PollWait42 wait&&TransientScenarioWait223(wait))DeferScenario223(run,at,wait.Next,wait.Message);
    else{run.Operations++;DelayScenario215(row,run,at,ShortConnectionError(ex.Message));}
    SaveScenarios215();
   }
  }finally{
   steps234.Remove(row.Host);
   Wake234();
   RefreshOutcomes();if(IsCurrent(row))ShowCurrent();PaintScenario215(row);
  }
 }

 void RestoreScenarioReportWait215(ComputerRow row,RemoteJob job,TargetRecord target){
  if(job.InstallScope209 is not {RequestReport215:true} scope||
     scope.ReportServer!=OverviewServer+"|"+activeWsus.Ssl||
     !CurrentEndpoint(target)||!CurrentIdentity(target)||
     target.State is not {} state||!ShouldWaitReport(state,job)||
     !NeedsScenarioReportWait215(job.Id,state.ReportRequestedUtc54,reportWaiting.GetValueOrDefault(row.Host),OverviewServer)||
     !wsusChecked.Add(job.Id+row.Host))return;

  // The outcome and report wait are stored in separate files. Reconcile
  // a completed job even if the console stopped between those writes.
  RegisterReportWait54(row.Host,job.Id,state.ReportRequestedUtc54);
  RefreshOutcomes();
 }

 static bool NeedsScenarioReportWait215(string jobId,string timestamp,ReportWait30? stored,string server){
  if(!DateTimeOffset.TryParse(timestamp,out var requested)||requested.Year<=2000)return false;
  if(stored==null||stored.Server54.Length>0&&!stored.Server54.Equals(server,StringComparison.OrdinalIgnoreCase))return true;
  return stored.Id!=jobId&&stored.Requested54<requested;
 }

 static bool CanRepeatSearch215(TargetRecord target){
  if(target.Status is not ("Failed" or "CompletedWithErrors")||target.State is not {} state||
     state.Ended.Length==0)return false;
  return state.Error.Contains("Завершение операции WUA подтверждено",StringComparison.Ordinal)||
   state.Error.Contains("Превышен общий срок поиска; ",StringComparison.Ordinal);
 }

 static bool TransientScenarioWait223(PollWait42 wait)=>wait.Kind is "Busy" or "ManualBusy" or "Repairing" or "Cooldown";
 void DelayScenario215(ComputerRow row,ClientScenario215 run,DateTimeOffset now,string detail,bool countFailure=true){
  if(countFailure)run.Attempts++;
  if(countFailure&&CountPass060(run,ScenarioReportKey225(row),Limits234.Get("noProgress060"))){
   ScheduleSeries(run,now,row.Host);
   CompleteScenario215(row,run,"Повторы приостановлены · "+detail,false);return;
  }
  run.Detail=detail.Length==0?"Текущий результат не подтверждён":detail;
  if(run.RetrySince223==default)run.RetrySince223=now;
  run.Next=RetryAt223(run.RetrySince223,now,run.Started+ScenarioLimit215,ScenarioSpread223(row.Host));
 }

 async Task<ScenarioResult215> PerformScenarioStep215(ComputerRow row,ClientScenario215 run,ScenarioStep215 step,Func<bool> current,
  Action<string> progress,CancellationToken token){
  if(step==ScenarioStep215.ServerReport){
   var read=await FetchWsusReport(row,scenarioRead215:true);
   return new(read.Success,read.Text,DeferredUntil:read.DeferredUntil);
  }
  if(step==ScenarioStep215.ClientState){
   if(LostObservation51(row.Host)&&(!PollingControl43.IsManual56||!await CheckConnectionObserved47(row)))
    return new(false,"Связь с клиентом не подтверждена");
   if(!current())return new(false);
   var observation=await ReadClientStatus(row,token,force:immediate234.Contains(row.Host));
   if(observation==null&&RemoteService.SnapshotWait42(ConnectionStore.Capture(row.Target)) is {} wait&&TransientScenarioWait223(wait))
    return new(false,wait.Message,DeferredUntil:wait.Next);
   if(observation?.Required==null||!observation.ControlRead37)
    return new(false,readOutcome45.GetValueOrDefault(row.Host,"Состояние клиента прочитано не полностью"));
   return new(true,observation.Required==true?"Подтверждена необходимость перезагрузки":"Получены флаги и состояние клиента");
  }
  if(step is ScenarioStep215.SearchAndReport or ScenarioStep215.EffectiveOffers){
   if(!immediate234.Contains(row.Host)&&!run.ReportOnly217&&ReusableScan066(row,DateTimeOffset.UtcNow) is {} prior066){
    run.SearchJob217=prior066;run.RetrySearch=false;run.ReportOnly217=true;
    return new(true,"Поиск уже завершён · сверяем полученный отчёт WSUS");
   }
   if(run.SearchJob217.Length==0&&CurrentReportWait61(row.Host) is {} delayed&&ReportWaitExpired61(delayed)&&
      ReportWaitTarget54(row.Host,delayed)?.State is {} previous&&CompletedScenarioSearch217(previous)){
    run.SearchJob217=delayed.Id;
    run.ReportOnly217=true;SaveScenarios215();
   }
   if(run.ReportOnly217){
    var read=await FetchWsusReport(row,scenarioRead215:true);
    if(!current())return new(false);
    if(HostJobs39(row.Host).FirstOrDefault(entry=>entry.Job.Id==run.SearchJob217) is var (sourceJob,sourceTarget)&&
       sourceTarget!=null&&ScenarioReportConfirmed217(row,sourceJob,sourceTarget,DateTimeOffset.UtcNow)&&
       ScenarioKind215(row,DateTimeOffset.UtcNow) is ("Success" or "WsusHealthy" or "Needed")){
     run.Kind=ScenarioKind215(row,DateTimeOffset.UtcNow);
     CompleteScenario215(row,run,run.Kind=="Needed"?"Свежий отчёт согласован · ожидается установка по политике":
      "Готовность подтверждена свежим отчётом",true);
     return new(false);
    }
    if(!read.Success)return new(false,read.Text,DeferredUntil:read.DeferredUntil);
    if(!immediate234.Contains(row.Host)){
     FinishPass060(row,run,DateTimeOffset.UtcNow,Remaining060(row,run,reportCache.GetValueOrDefault(row.Host),DateTimeOffset.UtcNow));
     return new(false,run.Detail,DeferredUntil:run.Next);
    }
   }
   if(run.ReportOnly217||run.RetriedTimeout225&&run.RetrySearch||ShouldRestart217(run,downloadSettings231.RepairServices610))
    return await SearchAndReport215(row,run,current,progress,token);
  }
  if(step==ScenarioStep215.EffectiveOffers&&reportCache.TryGetValue(row.Host,out var cache)&&
     CanReviewInstall209(row,cache,DateTimeOffset.UtcNow)){
   string detail="Сверка отложена: выполняется другое задание или получены новые данные";
   var job=await ReviewInstallation209(row,cache,DateTimeOffset.UtcNow,true,message=>{detail=message;progress(message);},current);
   if(job!=null||EffectiveUpdateViewFor210(row,cache,DateTimeOffset.UtcNow)!=null)return new(true,detail,job);
   if(!current())return new(false);
   if(run.WaitingLane234.Length>0)return new(false,detail,DeferredUntil:DateTimeOffset.UtcNow+Limits234.Seconds("retry"));
   return new(false,detail);
  }
  if(step==ScenarioStep215.EffectiveOffers)
   return new(false,"Для сверки нужен актуальный отчёт WSUS и подтверждённое назначение");
  return await SearchAndReport215(row,run,current,progress,token);
 }

 async Task<ScenarioResult215> SearchAndReport215(ComputerRow row,ClientScenario215 run,Func<bool> current,Action<string> progress,CancellationToken token){
  bool reportOnly=run.ReportOnly217;
  ScenarioResult215 Wait(string reason,string lane=""){
   run.WaitingLane234=lane;
   return new(false,reason,DeferredUntil:DateTimeOffset.UtcNow+Limits234.Seconds("retry"));
  }
  if(ShouldRestart217(run,downloadSettings231.RepairServices610)&&!immediate234.Contains(row.Host)){
   if(!current()||ForeignControl37(row.Host)||ManualPreparationPending(row.Host))return Wait("Проверяется управление клиентом");
   var repair=ScheduleRepair610(row,false);
   if(repair==null)return Wait("Восстановление служб уже запущено");
   run.Restarted217=true;
   return new(true,repair.Name,repair);
  }
  if(HoldsInstall209(row))return Wait("Поиск ждёт завершения обслуживания или перезагрузки");
  if(!reportOnly&&!HasScenarioSearchSlot223())return Wait("Поиск Windows Update · заняты все места","search");
  var now=DateTimeOffset.UtcNow;
  var snapshot=rebootSnapshots.GetValueOrDefault(row.Host);
  if(!FreshPolicy209(snapshot,now)||snapshot?.Identity58?.Fresh(now)!=true)
   snapshot=await ReadClientStatus(row,token);
  if(!current())return new(false);
  if(snapshot==null&&RemoteService.SnapshotWait42(ConnectionStore.Capture(row.Target)) is {} wait&&TransientScenarioWait223(wait))
   return new(false,wait.Message,DeferredUntil:wait.Next);
  if(snapshot?.Required==true)return Wait("Windows ожидает перезагрузку");
  if(snapshot?.UpdatePolicy209 is not {} policy||snapshot.Required!=false||!snapshot.ControlRead37||!FreshPolicy209(snapshot,DateTimeOffset.UtcNow))
   return new(false,"Политика, флаги или занятость клиента пока не подтверждены");
  var identity=snapshot.Identity58;
  if(identity==null||!identity.Fresh(DateTimeOffset.UtcNow)||!IdentityPolicy58.Usable(identity)||
     !Guid.TryParse(identity.SusClientId,out var id)||id==Guid.Empty)
   return new(false,"У клиента пока не подтверждена регистрация в WSUS");
  var settings=ReadWsus();
  progress("Проверяем источник клиента перед поиском");
  if(!await IsClientWsus209(identity.Server,settings,token)||!await IsClientWsus209(identity.StatusServer,settings,token))
   return new(false,"Источник клиента отличается от выбранного WSUS",Stop:true);
  if(!current()||HoldsInstall209(row))return Wait("Следующий поиск отложен до завершения другой операции клиента");
  if(!reportOnly&&!HasScenarioSearchSlot223())return Wait("Поиск Windows Update · заняты все места","search");
  var target=ConnectionStore.Capture(row.Target);
  if(!reportOnly&&ActivityDue255(row.Host,target)&&ActivityReadDue221(LastActivityRead221(row.Host),DateTimeOffset.UtcNow)){
   progress("Проверяем текущую загрузку и установщик Windows Update");
   try{
    var snapshotActivity=await remote.ObserveActivity255(target,token,"Сценарий WSUS");
    if(current())AcceptActivity221(row,target,snapshotActivity);
   }catch(Exception ex) when(!App.IsRenderFailure(ex)&&!token.IsCancellationRequested){
    // The native job has its own installer admission check.
   }
  }
  if(!current()||HoldsInstall209(row))return Wait("Следующий поиск отложен до завершения другой операции клиента");
  var activity=AssessClient41(row).Activity221;
  if(!reportOnly&&activity?.Busy==true&&activity.Glyph!="Working"&&
     !(backgroundUpdates.TryGetValue(row.Host,out var sample066)&&FreshActivity(sample066)&&
       sample066.Downloads.Count>0&&!sample066.InstallerBusy&&!sample066.ServicingActive231&&sample066.Jobs.Count==0))return Wait(activity.Title);
  if(!reportOnly&&backgroundUpdates.TryGetValue(row.Host,out var probe231)&&FreshActivity(probe231)&&
     (probe231.ServicingActive231||probe231.Jobs.Count>0))
   return Wait(probe231.ServicingActive231?"CBS выполняет обслуживание Windows":"Выполняется другое задание Windows Update");
  if(!current()||HoldsInstall209(row))return Wait("Следующий поиск отложен до завершения другой операции клиента");
  if(!reportOnly&&!HasScenarioSearchSlot223())return Wait("Поиск Windows Update · заняты все места","search");
  if(!immediate234.Contains(row.Host)&&(Returning062(row.Host)||BlockReplay062(row.Host,reportOnly?"report":"updates")||ManualPreparationPending(row.Host)||
     HostJobs39(row.Host).Any(x=>ActiveTarget(x.Target))))return Wait("Ручная операция или проверка уже обрабатывается");
  target.Status="Queued";target.State=null!;target.Output="";
  string name=reportOnly?"Авто · повтор запроса отчёта WSUS":
   "Авто · проверка обновлений и запрос отчёта WSUS";
  var steps=new List<CommandStep>();
  steps.Add(new(){Name=reportOnly?"Повтор запроса отчёта WSUS":"Поиск Windows и запрос отчёта WSUS",
   Kind=reportOnly?ReportStep217:"UpdateScan"});
  var job=new RemoteJob{Name=name,OutputChannel="WSUS",UpdateSource54="WSUS",ExclusiveMaintenance=true,WaitForInstaller208=!reportOnly,
   SearchTimeoutMinutes37=Math.Clamp(Store.Read("search-minutes37.json",20),1,120),
   StallMinutes=Store.Read("stall-minutes.json",10),
   Targets=new(){target},Steps=steps,
   InstallScope209=new(){RequestReport215=true,ReportServer=OverviewServer+"|"+activeWsus.Ssl,Server=identity.Server,
    StatusServer=identity.StatusServer,ClientId=identity.SusClientId,PolicyKey=policy.Key,
    ReportKey210=reportCache.TryGetValue(row.Host,out var source066)&&CacheMatches(source066)?ApprovalReportKey210(source066):"",
    ReviewKey066=source066!=null&&CacheMatches(source066)?ReviewKey066(source066.Report):"",
    ExpiresUtc=(DateTimeOffset.UtcNow+Limits234.Minutes("scopeSearch")).ToString("o"),InstallKeys210=new()}};
  History.Insert(0,job);queue.Enqueue((job,target));Save();
  Event31(row.Host,"scenario-search215",job.Id,"Запланирован контрольный поиск WSUS","Info",name,scope:job.Id);
  return new(true,name,job);
 }


}
