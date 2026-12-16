using DomainConsole.Shared;

namespace DomainConsole;

public partial class MainWindow {
 const string RegistrationSearchName157="Перерегистрация WSUS · поиск и запрос отчёта";

 internal static bool IdentityObservationOpen157(IdentityRepairAttempt58 attempt,DateTimeOffset now){
  if(attempt.JobId.Length==0||attempt.Phase=="Подтверждено"||attempt.ReportSearchStopped157)return false;
  if(attempt.ReportSearchJobId157.Length>0)
   return DateTimeOffset.TryParse(attempt.ReportSearchUntilUtc157,out var searchUntil)&&now<searchUntil;
  return DateTimeOffset.TryParse(attempt.DeadlineUtc,out var until)&&now<until.AddMinutes(10);
 }

 internal static bool RegistrationNeedsSearch157(IdentityRepairAttempt58 attempt,TargetRecord? reset,DateTimeOffset now){
  if(!IdentityObservationOpen157(attempt,now)||attempt.ReportSearchJobId157.Length>0||
     reset?.State is not {Ended.Length:>0} state||ActiveTarget(reset)||IdentityRepairNotStarted(reset))return false;
  if(state.Status=="Failed")
   return state.Error.StartsWith("После сброса ID управляемый поиск не завершён",StringComparison.Ordinal)||
    state.Results.Any(step=>step.Error.StartsWith("После сброса ID управляемый поиск не завершён",StringComparison.Ordinal));
  return state.Status=="Completed"&&DateTimeOffset.TryParse(attempt.DeadlineUtc,out var until)&&now>=until;
 }

 bool CanStartRegistrationSearch157(IdentityRepairAttempt58 attempt,TargetRecord? reset,ClientIdentity58 observed,DateTimeOffset now)=>
  RegistrationNeedsSearch157(attempt,reset,now)&&CurrentEndpoint(reset!)&&CurrentIdentity(reset!)&&
  observed.Fresh(now)&&IdentityPolicy58.Usable(observed)&&MatchesRepairScope58(attempt,observed)&&
  Guid.TryParse(attempt.NewId,out var expected)&&expected==Guid.Parse(observed.SusClientId)&&
  IdentityPolicy58.IndependentNewId(identities58.Values,observed,now)&&!compromisedIds58.Contains(observed.Key)&&
  !identityChecks58.Contains(attempt.Host)&&!registrationReportsInFlight157.Contains(attempt.Host)&&
  !HostJobs39(attempt.Host).Any(pair=>ActiveTarget(pair.Target))&&
  SameServer(observed.Source,ReadWsus())&&(!TransportBudget41.Paused||attempt.Manual);

 internal static RemoteJob BuildRegistrationSearch157(ClientIdentity58 observed,int timeoutMinutes,bool manual)=>new(){
  Name=RegistrationSearchName157,OutputChannel="WSUS",UpdateSource54="WSUS",Manual56=manual,AutomaticChild31=true,
  SearchTimeoutMinutes37=Math.Clamp(timeoutMinutes,1,120),
  ExpectedRegistrationId157=Guid.Parse(observed.SusClientId),ExpectedRegistrationServer157=observed.Server,
  ExpectedRegistrationStatusServer157=observed.StatusServer,
  Steps=new(){new(){Kind="UpdateScan",Name="WSUS · проверка и запрос отчёта"}}
 };

 async Task StartRegistrationSearch157(IdentityRepairAttempt58 attempt,ComputerRow row,TargetRecord target,ClientIdentity58 observed){
  var job=BuildRegistrationSearch157(observed,Store.Read("search-minutes37.json",20),attempt.Manual);
  attempt.ReportSearchJobId157=job.Id;
  attempt.ReportSearchUntilUtc157=DateTimeOffset.UtcNow.AddMinutes(2*job.SearchTimeoutMinutes37+20).ToString("o");
  attempt.Phase="Новый ID прочитан · контрольный поиск WSUS поставлен в очередь";
  Store.Write("identity-repairs58.json",identityRepairs58);
  Event31(row.Host,"identity-search157",job.Id,"Контрольный поиск WSUS после смены ID","Info",
   "Поиск обновлений и запрос отчёта с новым ID. При подтверждённом тайм-ауте поиск повторяется один раз.",scope:attempt.JobId);
  var frozen=new ComputerRow(target);
  await CompletePreparedSubmission47(job,new(){row},new(){frozen},()=>Task.FromResult((Accepted:true,Force:false,Wait:false)),false);
  await SendQueue(attempt.Manual?job.Id:"");
 }

 async Task RestoreRegistrationSearchQueue157(IdentityRepairAttempt58 attempt,TargetRecord search){
  if(!IdentityObservationOpen157(attempt,DateTimeOffset.UtcNow)||!CurrentEndpoint(search)||!CurrentIdentity(search)||
     queue.Any(item=>item.Job.Id==attempt.ReportSearchJobId157&&item.Target.Host.Equals(search.Host,StringComparison.OrdinalIgnoreCase)))return;
  var job=History.FirstOrDefault(j=>j.Id==attempt.ReportSearchJobId157);
  if(job==null||job.ExpectedRegistrationId157==Guid.Empty)return;
  confirmedJobs.Add(job.Id+search.Host);
  queue.Enqueue((job,search));
  await SendQueue(attempt.Manual?job.Id:"");
 }

 void ObserveRegistrationSearchResult157(IdentityRepairAttempt58 attempt,TargetRecord search){
  if(attempt.Phase=="Подтверждено"||attempt.ReportSearchStopped157)return;
  var state=search.State;
  var phase=state is {ReportRequested:true}&&!ReportDeferredForReboot203(state)?
   "Запрошен отчёт WSUS по новому ID":search.Status=="Cancelled"?
   "Контрольный поиск остановлен · новый ID сохранён":
   "Контрольный поиск завершён без запроса отчёта · новый ID сохранён"+
    (string.IsNullOrWhiteSpace(state?.Error)?"":" · "+ConnectionBrief31(state.Error));
  if(attempt.Phase==phase)return;
  attempt.Phase=phase;
  attempt.At=DateTimeOffset.UtcNow.ToString("o");
  if(DateTimeOffset.TryParse(state?.Ended,out var ended)&&DateTimeOffset.TryParse(attempt.ReportSearchUntilUtc157,out var until)&&
     ended.AddMinutes(10)<until)attempt.ReportSearchUntilUtc157=ended.AddMinutes(10).ToString("o");
  Store.Write("identity-repairs58.json",identityRepairs58);
 }

 readonly HashSet<string> registrationReportsInFlight157=new(StringComparer.OrdinalIgnoreCase);
 void CheckRegistrationOnReport157(string host,string server,WsusReport report){
  if(server==OverviewServer)
   _=ConfirmRegistrationFromReport157(host,report.FullDomainName,report.LastReportedUtc,PollingControl43.Token);
 }

 async Task ConfirmRegistrationFromReport157(string host,string name,string report,CancellationToken token,
  Func<WsusSettings,string,CancellationToken,Task<IdentityServerReply58>>? readServer=null){
  if(closing||App.RecoveryPending57||token.IsCancellationRequested||!identities58.TryGetValue(host,out var identity)||
     !RegistrationReportCandidate157(host,identity,name,report)||!registrationReportsInFlight157.Add(host))return;
  try{
   if(!identity.Fresh(DateTimeOffset.UtcNow)){
    var row=Computers.FirstOrDefault(r=>r.Host.Equals(host,StringComparison.OrdinalIgnoreCase));
    if(row==null||row.Target.AdDisabled||!ConnectionStore.CanConnect(row.Target))return;
    var server=OverviewServer;
    var target=ConnectionStore.Capture(row.Target);
    var observed=await remote.ReadIdentity(target,token);
    await ResolveIdentitySource(observed,ReadWsus(),new(StringComparer.OrdinalIgnoreCase),token);
    if(closing||token.IsCancellationRequested||server!=OverviewServer||!CurrentEndpoint(target)||!CurrentIdentity(target)||
       !observed.SusClientId.Equals(identity.SusClientId,StringComparison.OrdinalIgnoreCase))return;
    ObserveIdentity58(host,observed,false);
   }
   await VerifyIdentityRegistration58(host,requested:true,cancellation:token,readServer:readServer);
  }catch(OperationCanceledException) when(token.IsCancellationRequested||PollingControl43.BackgroundPaused56){}
  catch(Exception ex){if(!closing)Event31(host,"identity-check58",ConnectionBrief31(ex.Message),"Проверка регистрации WSUS отложена","Warning",ConnectionBrief31(ex.Message));}
  finally{registrationReportsInFlight157.Remove(host);}
 }

 bool RegistrationReportCandidate157(string host,ClientIdentity58 identity,string serverName,string reportedUtc){
  if(!identity.Name.TrimEnd('.').Equals(serverName.TrimEnd('.'),StringComparison.OrdinalIgnoreCase)||
     !DateTimeOffset.TryParse(reportedUtc,out var report)||report>DateTimeOffset.UtcNow.AddMinutes(1))return false;
  return identityRepairs58.Values.Any(a=>a.JobId.Length>0&&a.Host.Equals(host,StringComparison.OrdinalIgnoreCase)&&
   a.Phase!="Подтверждено"&&a.NewId.Length>0&&a.NewId.Equals(identity.SusClientId,StringComparison.OrdinalIgnoreCase)&&
   MatchesRepairScope58(a,identity)&&DateTimeOffset.TryParse(a.StartedUtc,out var started)&&report>=started);
 }

 async Task CheckRegistrationsInSnapshot157(WsusServerSnapshot58 snapshot,CancellationToken token){
  foreach(var host in identityRepairs58.Values.Where(a=>a.Phase!="Подтверждено").Select(a=>a.Host).Distinct(StringComparer.OrdinalIgnoreCase).ToList()){
   token.ThrowIfCancellationRequested();
   if(!identities58.TryGetValue(host,out var identity))continue;
   var record=snapshot.Find(identity.Name).FirstOrDefault(r=>r.Id.Equals(identity.SusClientId,StringComparison.OrdinalIgnoreCase));
   if(record?.Summary!=null)
    await ConfirmRegistrationFromReport157(host,record.Name,record.Summary.LastReportedUtc,token);
  }
 }
}
