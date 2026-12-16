using DomainConsole.Shared;

namespace DomainConsole;

public enum ScenarioStep215 { ServerReport, ClientState, EffectiveOffers, SearchAndReport }

public sealed class ClientScenario215 {
 public string Scope {get;set;}="";
 public string Kind {get;set;}="";
 public int Step {get;set;}
 public int Attempts {get;set;}
 public int Operations {get;set;}
 public DateTimeOffset Started {get;set;}
 public DateTimeOffset Next {get;set;}
 public string Detail {get;set;}="";
 public string JobId {get;set;}="";
 public DateTimeOffset StepStarted {get;set;}
 public bool RetrySearch {get;set;}
 public bool Paused {get;set;}
 public bool Finished {get;set;}
}

public partial class MainWindow {
 const string ScenarioFile215="wsus-scenarios.json";
 static readonly TimeSpan[] ScenarioRetries215={TimeSpan.FromMinutes(2),TimeSpan.FromMinutes(5),TimeSpan.FromMinutes(15)};
 static readonly TimeSpan ScenarioLimit215=TimeSpan.FromHours(1);
 const int ScenarioOperationLimit215=12;
 readonly Dictionary<string,ClientScenario215> scenarios215=new(
  Store.Read(ScenarioFile215,new Dictionary<string,ClientScenario215>()),StringComparer.OrdinalIgnoreCase);
 bool scenarioReading215;
 DateTimeOffset nextScenario215;
 string activeScenarioHost215="";
 sealed record ScenarioRule215(string Name,string Explanation,params ScenarioStep215[] Steps);
 sealed record ScenarioResult215(bool Advance,string Detail="",RemoteJob? Job=null,bool Stop=false);

 static ScenarioRule215 ScenarioRuleFor215(string kind)=>kind switch{
  "Compare" or "Discrepancy"=>new("Сверка обновлений","Сравниваем назначения WSUS и предложения Windows. Поиск только читает список и запрашивает отчёт.",
   ScenarioStep215.ServerReport,ScenarioStep215.ClientState,ScenarioStep215.EffectiveOffers,ScenarioStep215.ServerReport),
  "Stale" or "WsusIncomplete" or "NoWsus" or "ReportPending"=>new("Обновление отчётности",
   "Перечитываем WSUS, проверяем клиент и запрашиваем отчёт по подтверждённому источнику.",
   ScenarioStep215.ServerReport,ScenarioStep215.ClientState,ScenarioStep215.SearchAndReport,ScenarioStep215.ServerReport),
  "SyncError"=>new("Повтор поиска Windows","Проверяем связь и назначенный WSUS. Поиск повторяется после завершения прежней операции.",
   ScenarioStep215.ServerReport,ScenarioStep215.ClientState,ScenarioStep215.SearchAndReport,ScenarioStep215.ServerReport),
  "Error" or "Warning"=>new("Уточнение ошибки","Сверяем свежий отчёт и состояние клиента. Повтор установки определяется причиной и действующим планом.",
   ScenarioStep215.ServerReport,ScenarioStep215.ClientState),
  "Unreachable" or "Unknown"=>new("Проверка доступности","Проверяем соединение, флаги и состояние клиента в пределах лимита.",
   ScenarioStep215.ClientState,ScenarioStep215.ServerReport),
  "Reboot"=>new("Контроль перезагрузки","Читаем флаги Windows. После разрешённой перезагрузки продолжает штатный контроль.",
   ScenarioStep215.ClientState),
  "IdentityConflict"=>new("Проверка идентичности WSUS","Читаем ID клиента и отчёт сервера. Подтверждённое переназначение продолжает существующая перерегистрация.",
   ScenarioStep215.ClientState,ScenarioStep215.ServerReport),
  "Access"=>new("Требуется доступ WinRM","Уточните подключение и учётную запись в карточке клиента."),
  "Needed"=>new("Ожидание установки","Продолжение определяют расписание Windows и действующий режим автоустановки."),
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
  scenarios215.GetValueOrDefault(row.Host)?.Paused==true||HasUnresolvedOffers215(row,cache,now);

 string ScenarioKind215(ComputerRow row,DateTimeOffset now){
  if(row.Target.AdDisabled)return "AdDisabled";
  if(IdentityConflict58(row.Host))return "IdentityConflict";
  var kind=row.Outcome;
  if(kind is "Reboot" or "Working" or "Error" or "SyncError" or "Warning" or "Access")return kind;
  if(CurrentReportWait61(row.Host) is {} wait)return ReportWaitExpired61(wait)?"Stale":"ReportPending";
  if(kind is "Success" or "WsusHealthy")return kind;
  if(kind is ("Needed" or "WsusIncomplete" or "Discrepancy" or "ReportPending")&&
     HasUnresolvedOffers215(row,reportCache.GetValueOrDefault(row.Host),now))return "Compare";
  if(LinkKind(row.Host)=="Access")return "Access";
  if(kind=="Unknown"&&LinkKind(row.Host)=="Unreachable")return "Unreachable";
  return kind;
 }

 string ScenarioScope215(ComputerRow row){
  var target=ConnectionStore.Capture(row.Target);
  return OverviewServer+"|"+activeWsus.Ssl+"|"+Identity40.EndpointKey(target)+"|"+target.ConnectionGeneration54+"|"+target.ConnectionIdentity;
 }
 void SaveScenarios215()=>Store.Write(ScenarioFile215,scenarios215);
 static bool ScenarioExpired215(ClientScenario215 run,DateTimeOffset now)=>
  run.Operations>=ScenarioOperationLimit215||now-run.Started>=ScenarioLimit215;
 static DateTimeOffset? RetryAt215(int attempt,DateTimeOffset now)=>
  attempt>=1&&attempt<=ScenarioRetries215.Length?now+ScenarioRetries215[attempt-1]:null;

 void CompleteScenario215(ComputerRow row,ClientScenario215 run,string detail,bool success){
  run.Finished=true;run.JobId="";run.StepStarted=default;run.RetrySearch=false;run.Detail=detail;
  SaveScenarios215();
  Event31(row.Host,"scenario215",run.Kind+"|"+run.Started.ToString("o"),
   success?"Сценарий завершён":"Сценарий требует внимания",success?"Success":"Warning",detail);
 }

 async Task AdvanceScenarios215(ComputerRow? preferred=null){
  var now=DateTimeOffset.UtcNow;
  if(scenarioReading215||!AutoInstallAllowed209()||preferred==null&&now<nextScenario215)return;
  nextScenario215=now.AddSeconds(5);
  ComputerRow? row=null;
  string kind="";
  var beforeIndex=refreshJobs39;refreshJobs39??=IndexJobs39(History);
  try{
   var candidates=preferred!=null?Computers.Where(row=>ReferenceEquals(row,preferred)):
    Computers.OrderBy(row=>IsCurrent(row)?0:1).ThenBy(row=>scenarios215.GetValueOrDefault(row.Host)?.Next??DateTimeOffset.MinValue);
   foreach(var candidate in candidates){
    if(candidate.Target.AdDisabled||ConnectionStore.Disconnected54(candidate.Host))continue;
    var run=scenarios215.GetValueOrDefault(candidate.Host);
    if(run?.Paused==true)continue;
    if(run!=null&&run.Scope!=ScenarioScope215(candidate)){scenarios215.Remove(candidate.Host);SaveScenarios215();run=null;}
    var status=ScenarioKind215(candidate,now);
    if(run!=null&&run.JobId.Length==0&&run.StepStarted!=default){
     var savedJob=HostJobs39(candidate.Host).FirstOrDefault(entry=>entry.Job.InstallScope209 is {RequestReport215:true} scope&&
      scope.ReportServer==OverviewServer+"|"+activeWsus.Ssl&&CurrentEndpoint(entry.Target)&&CurrentIdentity(entry.Target)&&
      DateTimeOffset.TryParse(entry.Job.Created,out var created)&&created>=run.StepStarted).Job;
     if(savedJob!=null){run.JobId=savedJob.Id;SaveScenarios215();}
    }
    if(run!=null&&run.JobId.Length>0){
     var (job,observed)=HostJobs39(candidate.Host).FirstOrDefault(x=>x.Job.Id==run.JobId);
     if(observed==null){CompleteScenario215(candidate,run,"Сохранённое задание не найдено. Проверьте историю клиента.",false);continue;}
     if(ActiveTarget(observed))continue;
     RestoreScenarioReportWait215(candidate,job,observed);
     var pending=CurrentReportWait61(candidate.Host);
     if(pending?.Id==run.JobId&&!ReportWaitExpired61(pending))continue;
     status=ScenarioKind215(candidate,now);
     run.JobId="";run.StepStarted=default;
     if(observed.Status is "Completed" or "VerifiedAfterReboot"){
      run.Step++;run.Attempts=0;run.RetrySearch=false;run.Next=now;
     }else if(observed.Status=="Cancelled"){
      run.Paused=true;run.Detail="Контрольный поиск остановлен";SaveScenarios215();continue;
     }else{
      run.RetrySearch=CanRepeatSearch215(observed);
      DelayScenario215(candidate,run,now,observed.State?.Error??ComputerRow.StatusText(observed.Status));
     }
     SaveScenarios215();
    }
    if(run!=null&&status is ("WsusHealthy" or "Success")&&(!run.Finished||run.Kind!=status)){
     run.Kind=status;CompleteScenario215(candidate,run,"Готовность подтверждена свежими данными",true);continue;
    }
    if(run is {RetrySearch:true}&&status is ("Error" or "SyncError" or "Warning" or "Stale"))status=run.Kind;
    if(CurrentReportWait61(candidate.Host) is {} wait&&!ReportWaitExpired61(wait))continue;
    if(HostJobs39(candidate.Host).Any(x=>IsWsusJob(x.Job)&&ActiveTarget(x.Target)))continue;
    if(status=="Reboot"&&RebootViewFor40(candidate).Fresh)continue;
    if(status is ("Unknown" or "Unreachable")&&run==null&&!reportCache.ContainsKey(candidate.Host)&&
       !clientConnections.ContainsKey(candidate.Host))continue;
    if(ScenarioRuleFor215(status).Steps.Length==0)continue;
    if(run!=null&&ScenarioExpired215(run,now)&&run.Kind is not ("Success" or "WsusHealthy")){
     if(!run.Finished)CompleteScenario215(candidate,run,"Исчерпан общий срок или количество действий. Последний результат: "+run.Detail,false);
     continue;
    }
    if(run!=null&&run.Kind==status&&(run.Finished||run.Next>now))continue;
    row=candidate;kind=status;break;
   }
  }finally{refreshJobs39=beforeIndex;}
  if(row==null)return;
  await AdvanceClientScenario215(row,kind,now);
 }

 async Task AdvanceClientScenario215(ComputerRow row,string kind,DateTimeOffset now){
  var run=scenarios215.GetValueOrDefault(row.Host);
  if(run==null||run is {Finished:true,Kind:"Success" or "WsusHealthy"}){
   run=new(){Scope=ScenarioScope215(row),Started=now};
   scenarios215[row.Host]=run;
  }
  var rule=ScenarioRuleFor215(kind);
  if(run.Kind!=kind){
   run.Kind=kind;run.Step=0;run.Attempts=0;run.Finished=false;run.RetrySearch=false;run.StepStarted=default;
   Event31(row.Host,"scenario215",kind+"|"+run.Started.ToString("o"),"Авто · "+rule.Name,"Info",rule.Explanation);
  }
  if(run.Step>=rule.Steps.Length){
   CompleteScenario215(row,run,"Проверки завершены. Состояние клиента: "+row.OutcomeHint.Split('\n')[0],false);return;
  }
  var step=rule.Steps[run.Step];
  run.Operations++;run.StepStarted=DateTimeOffset.UtcNow;run.Detail=ScenarioStepName215(step)+" · выполняется";
  run.Next=now+ScenarioRetries215[0];SaveScenarios215();
  scenarioReading215=true;activeScenarioHost215=row.Host;
  var generation=PollingControl43.Token;
  bool Current()=>AutoInstallAllowed209()&&!run.Paused&&!generation.IsCancellationRequested&&Computers.Contains(row)&&
   !row.Target.AdDisabled&&!ConnectionStore.Disconnected54(row.Host)&&
   ScenarioScope215(row)==run.Scope&&ReferenceEquals(run,scenarios215.GetValueOrDefault(row.Host));
  void Progress(string message){if(Current()){run.Detail=message;PaintScenario215(row);}}
  PaintScenario215(row);
  try{
   var result=await PerformScenarioStep215(row,step,Current,Progress,generation);
   if(result.Job!=null&&Current()){
    run.JobId=result.Job.Id;run.Detail=result.Detail;SaveScenarios215();
    await SendQueue();
    return;
   }
   if(!Current())return;
   run.StepStarted=default;
   if(result.Stop){CompleteScenario215(row,run,result.Detail,false);return;}
   if(result.Advance){run.Step++;run.Attempts=0;run.Detail=result.Detail;run.Next=DateTimeOffset.UtcNow;}
   else DelayScenario215(row,run,DateTimeOffset.UtcNow,result.Detail);
   SaveScenarios215();
  }catch(Exception ex) when(!App.IsRenderFailure(ex)){
   if(Current()&&run.JobId.Length==0){
    run.StepStarted=default;
    DelayScenario215(row,run,DateTimeOffset.UtcNow,ShortConnectionError(ex.Message));SaveScenarios215();
   }
  }finally{
   activeScenarioHost215="";scenarioReading215=false;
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

 void DelayScenario215(ComputerRow row,ClientScenario215 run,DateTimeOffset now,string detail){
  run.Attempts++;run.Detail=detail.Length==0?"Текущий результат не подтверждён":detail;
  if(RetryAt215(run.Attempts,now) is not {} retry){
   CompleteScenario215(row,run,"Попытки исчерпаны. "+run.Detail,false);return;
  }
  run.Next=retry<run.Started+ScenarioLimit215?retry:run.Started+ScenarioLimit215;
 }

 async Task<ScenarioResult215> PerformScenarioStep215(ComputerRow row,ScenarioStep215 step,Func<bool> current,
  Action<string> progress,CancellationToken token){
  if(step==ScenarioStep215.ServerReport){
   var read=await FetchWsusReport(row,scenarioRead215:true);
   return new(read.Success,read.Text);
  }
  if(step==ScenarioStep215.ClientState){
   if(LostObservation51(row.Host)&&!await CheckConnectionObserved47(row))
    return new(false,"Связь с клиентом не подтверждена");
   if(!current())return new(false);
   var observation=await ReadClientStatus(row,token);
   if(observation?.Required==null||!observation.ControlRead37)
    return new(false,readOutcome45.GetValueOrDefault(row.Host,"Состояние клиента прочитано не полностью"));
   return new(true,observation.Required==true?"Подтверждена необходимость перезагрузки":"Получены флаги и состояние клиента");
  }
  if(step==ScenarioStep215.EffectiveOffers&&reportCache.TryGetValue(row.Host,out var cache)&&
     CanReviewInstall209(row,cache,DateTimeOffset.UtcNow)){
   string detail="Сверка отложена: выполняется другое задание или получены новые данные";
   var job=await ReviewInstallation209(row,cache,DateTimeOffset.UtcNow,message=>{detail=message;progress(message);},current);
   return new(job!=null||EffectiveUpdateViewFor210(row,cache,DateTimeOffset.UtcNow)!=null,detail,job);
  }
  return await SearchAndReport215(row,current,progress,token);
 }

 async Task<ScenarioResult215> SearchAndReport215(ComputerRow row,Func<bool> current,Action<string> progress,CancellationToken token){
  if(HoldsInstall209(row))return new(false,"Поиск ждёт завершения обслуживания или перезагрузки");
  var now=DateTimeOffset.UtcNow;
  var snapshot=rebootSnapshots.GetValueOrDefault(row.Host);
  if(!FreshPolicy209(snapshot,now)||snapshot?.Identity58?.Fresh(now)!=true)
   snapshot=await ReadClientStatus(row,token);
  if(!current())return new(false);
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
  if(!current()||HoldsInstall209(row))return new(false,"Следующий поиск отложен");
  if(History.Any(j=>j.InstallScope209!=null&&j.Targets.Any(ActiveTarget)))return new(false,"Другой автоматический поиск уже выполняется");
  var target=ConnectionStore.Capture(row.Target);
  var activity=await remote.LiveUpdates(target);
  if(!current()||HoldsInstall209(row))return new(false,"Следующий поиск отложен");
  if(!FreshActivity(activity)||activity.Limitation.Length>0||activity.Busy||activity.Jobs.Count>0||activity.InstallationEvidence.Length>0)
   return new(false,"Windows занята или готовность установщика не подтверждена");
  target.Status="Queued";target.State=null!;target.Output="";
  const string name="Авто · поиск и запрос отчёта WSUS";
  var job=new RemoteJob{Name=name,OutputChannel="WSUS",UpdateSource54="WSUS",ExclusiveMaintenance=true,
   SearchTimeoutMinutes37=Math.Clamp(Store.Read("search-minutes37.json",20),1,30),
   Targets=new(){target},Steps=new(){new(){Name=name,Kind="UpdateScan"}},
   InstallScope209=new(){RequestReport215=true,ReportServer=OverviewServer+"|"+activeWsus.Ssl,Server=identity.Server,
    StatusServer=identity.StatusServer,ClientId=identity.SusClientId,PolicyKey=policy.Key,
    ExpiresUtc=DateTimeOffset.UtcNow.AddMinutes(40).ToString("o"),InstallKeys210=new()}};
  History.Insert(0,job);queue.Enqueue((job,target));Save();
  Event31(row.Host,"scenario-search215",job.Id,"Запланирован контрольный поиск WSUS","Info",name,scope:job.Id);
  return new(true,"Поиск Windows и запрос отчёта",job);
 }
}
