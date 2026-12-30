using DomainConsole.Shared;
namespace DomainConsole;

public partial class MainWindow {
 static string PackageReason060(WsusReport report){
  if(report.ApprovedUnknownCount>0)return "Применимость неизвестна для "+report.ApprovedUnknownCount;
  foreach(var u in report.RequiredUpdates){
   string name=(string.IsNullOrEmpty(u.KB)?u.Id:u.KB)+" · рев. "+u.Revision;
   if(u.PriorRevision210&&!u.AssignedRevision210)return "Предыдущая ревизия · "+name;
   if(!string.IsNullOrEmpty(u.Publication54)&&u.Publication54!="Published")return "Публикация "+u.Publication54+" · "+name;
  }
  return "";
 }
 // The server can finish downloading approved content without a new client report.
 static bool PublishedContent210(CachedWsusReport cache,DateTimeOffset completed,string previous,string current){
  if(previous.Length==0||current.Length==0||previous==current||cache.LookupMissing53||cache.LookupError53.Length>0||
     !DateTimeOffset.TryParse(cache.ReceivedUtc,out var received)||received<=completed)return false;
  return cache.Report.RequiredComplete&&cache.Report.RequiredListComplete&&cache.Report.RequiredUpdates.Any(u=>
   u.State=="NotInstalled"&&u.Content062=="Ready"&&u.Publication54=="Published"&&u.AssignedRevision210&&
   previous.Contains(ApprovalItemKey210(u,"NotReady"),StringComparison.OrdinalIgnoreCase));
 }
 bool ChangedEvidence060(ComputerRow row,ClientScenario215 run){
  if(run.CompletedReport225.Length==0||!reportCache.TryGetValue(row.Host,out var cache)||!cache.Found||!CacheMatches(cache))return false;
  var key=ScenarioReportKey225(row);
  return key!=run.CompletedReport225&&(DateTimeOffset.TryParse(cache.Report.LastReportedUtc,out var at)&&at>run.Completed217||
   PublishedContent210(cache,run.Completed217,run.CompletedReport225,key));
 }
 static bool CountPass060(ClientScenario215 run,string key,int limit){
  if(run.Evidence060!=key){run.Stagnant060=0;run.Evidence060=key;}
  return ++run.Stagnant060>=limit;
 }
 void FinishPass060(ComputerRow row,ClientScenario215 run,DateTimeOffset now,string detail){
  string key=ScenarioReportKey225(row);
  bool stop=CountPass060(run,key,Limits234.Get("noProgress060"));
  // A repeated server view must never replay a completed client search.
  if(stop||run.Kind=="IdentityConflict"||ScenarioExpired215(run,now)){
   ScheduleSeries(run,now,row.Host);
   CompleteScenario215(row,run,detail+" · повторные действия приостановлены",false);
   return;
  }
  var steps=ScenarioRuleFor215(run.Kind).Steps;
  int server=Array.LastIndexOf(steps,ScenarioStep215.ServerReport);
  run.Step=run.ReportOnly217?Math.Max(0,Array.FindIndex(steps,s=>s is ScenarioStep215.SearchAndReport or ScenarioStep215.EffectiveOffers)):
    Math.Max(0,server);
  run.RetrySearch=false;
  DelayScenario215(row,run,now,detail,false);
  SaveScenarios215();
 }
 string Remaining060(ComputerRow row,ClientScenario215 run,CachedWsusReport? cache,DateTimeOffset now){
  if(run.Kind=="IdentityConflict")return "Конфликт ID WSUS · требуется проверка регистрации";
  if(cache==null||!CacheMatches(cache)||!cache.Found)return "Запись клиента в WSUS не подтверждена";
  var report=cache.Report;
  var reason=ReviewReason060(row,report);
  if(run.ReportOnly217)return "Поиск завершён · ожидается подтверждение отчёта WSUS";
  if(!report.RequiredComplete||report.RequiredError.Length>0)return "Неполный ответ WSUS · "+report.RequiredError;
  if(reason.Length>0&&EffectiveUpdateViewFor210(row,cache,now)==null)return "Сверка · "+reason;
  if(run.Kind=="Needed")return "Проверка завершена · установка по политике клиента";
  return "Проверки завершены · "+ScenarioRuleFor215(run.Kind).Name+" · итог требует сверки";
 }
 static string Result060(RemoteState? state,WsusReport? report){
  var step=state?.Results.LastOrDefault(s=>s.Kind is "UpdateScan" or "Updates");
  if(step==null||step.Ended.Length==0)return "";
  var count=step.UpdatesFound50?.ToString()??"нет данных";
  string installed=step.Kind=="UpdateScan"&&state!.InstalledCount38==0?"установка не выполнялась":"установлено "+state!.InstalledCount38;
  return (state.Raw061.HasValue?Counts061(state)+"\n":"")+"Найдено "+count+" · "+installed+" · по WSUS требуется "+(report?.NeededCount?.ToString()??"нет данных")+
   " · ошибок WSUS "+(report?.FailedCount.ToString()??"нет данных");
 }
 static void CheckScenarios060(){
  var mixed061=new WsusReport{NeededCount=11,RequiredComplete=true,RequiredListComplete=true};
  for(int n=0;n<11;n++)mixed061.RequiredUpdates.Add(new(){Id=Guid.NewGuid().ToString(),Revision=1,Title="Package "+n,
    Superseded54=n<9,Replacements061=n==0?new(){"KB100 · rev. 2","KB101 · rev. 3"}:new()});
  var text061=mixed061.Format("fixture.invalid","",reviewing:true);
  if(!text061.Contains("Без отметки о замене 2 · есть замена 9 · нет данных 0")||!text061.Contains("KB101")||
    !text061.Contains("Package 10"))throw new Exception("Mixed WSUS evidence lost");
  var cache061=new CachedWsusReport{Report=mixed061};
  var snap061=new RebootSnapshot{BootUtc="boot-A",UpdatePolicy209=new(){AUOptions=3}};
  var facts061=new RemoteState{Raw061=0,ManagedSource54=true,Selection061=1,Matched061=0,Allowed061=0};
  var key061=Binding061(cache061,snap061,facts061);
  for(int i=0;i<4;i++){mixed061.RequiredUpdates.Reverse();mixed061.LastReportedUtc=DateTime.UtcNow.AddMinutes(i).ToString("o");
   if(Binding061(cache061,snap061,facts061)!=key061)throw new Exception("Report time or order invalidated search");}
  mixed061.RequiredUpdates[0].Revision++;
  if(Binding061(cache061,snap061,facts061)==key061)throw new Exception("New revision ignored");
  mixed061.RequiredUpdates[0].Revision--;snap061.BootUtc="boot-B";
  if(Binding061(cache061,snap061,facts061)==key061)throw new Exception("Previous boot reused");
  foreach(string kind in "Compare Discrepancy Stale WsusIncomplete NoWsus ReportPending SyncError Error Warning Unknown Unreachable IdentityConflict Needed".Split(' ')){
   var steps=ScenarioRuleFor215(kind).Steps;
   if(steps.Length==0||steps.Last()!=ScenarioStep215.ServerReport)throw new Exception(kind+" has no final report step");
   var run=new ClientScenario215{Kind=kind};
   for(int i=1;i<=3;i++)if(CountPass060(run,"same",3)!=(i==3))throw new Exception("Unbounded pass "+kind);
   if(CountPass060(run,"new revision",3)||run.Stagnant060!=1)throw new Exception("Stale revision budget");
  }
  foreach(string kind in "Access AdDisabled Working Download Install WsusHealthy Success".Split(' '))
   if(ScenarioRuleFor215(kind).Steps.Length!=0)throw new Exception("Unexpected client action "+kind);
  if(ScenarioRuleFor215("Reboot").Steps.Single()!=ScenarioStep215.ClientState)throw new Exception("Reboot retried search");
  var report=new WsusReport{RequiredUpdates=new(){new(){KB="KB2267602",Revision=3,PriorRevision210=true}}};
  if(!PackageReason060(report).Contains("2267602"))throw new Exception("Missing supersedence reason");
  var start=DateTimeOffset.UtcNow;
  for(int i=0;i<401;i++){
   var run=new ClientScenario215{Started=start,FirstDue060=start,WaitingLane234="search",WaitingSince234=start};
   if(!ScenarioExpired215(run,start+ScenarioLimit215))throw new Exception("Resource wait never expired");
  }
 }
}
