using System.Text.Json;
using DomainConsole.Shared;
namespace DomainConsole;
public sealed class IdentityServerReply58 {
 public List<string> Names {get;set;}=new();
 public string LookupError {get;set;}="";
 public string Id {get;set;}="";
 public string Name {get;set;}="";
 public string ReportedUtc {get;set;}="";
 public List<string> Groups {get;set;}=new();
 public string GroupError {get;set;}="";
}
public partial class MainWindow {
 readonly HashSet<string> identityChecks58=new(StringComparer.OrdinalIgnoreCase);
 bool observingIdentityRepairs157;
 async Task ObserveIdentityRepairs157(){
  if(observingIdentityRepairs157||closing||App.RecoveryPending57)return;
  observingIdentityRepairs157=true;
  try{
   while(!closing&&!App.RecoveryPending57){
    var now=DateTimeOffset.UtcNow;
    var pending=identityRepairs58.Values.Where(a=>IdentityObservationOpen157(a,now)&&!RecordIdentityReadinessFailure(a)).ToList();
    if(pending.Count==0)break;
    var checkedSources=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
    foreach(var attempt in pending){
     if(closing||App.RecoveryPending57)break;
     if(!attempt.Manual&&TransportBudget41.Paused)continue;
     using var manual=attempt.Manual?PollingControl43.Manual56("identity"):null;
     var submitted=IdentityRepairTarget(attempt);
     if(submitted?.Status is "Queued" or "Sending"||surveyRun!=null||identityChecks58.Contains(attempt.Host))continue;
     var row=Computers.FirstOrDefault(r=>r.Host.Equals(attempt.Host,StringComparison.OrdinalIgnoreCase));
     if(row==null||row.Target.AdDisabled||!ConnectionStore.CanConnect(row.Target))continue;
     if(DateTimeOffset.TryParse(attempt.LastClientReadUtc,out var previous)&&now-previous<TimeSpan.FromMinutes(1))continue;
     var target=ConnectionStore.Capture(row.Target);
     attempt.LastClientReadUtc=DateTimeOffset.UtcNow.ToString("o");
     Store.Write("identity-repairs58.json",identityRepairs58);
     bool Current()=>!closing&&!App.RecoveryPending57&&identityRepairs58.Values.Contains(attempt)&&
      CurrentEndpoint(target)&&CurrentIdentity(target)&&!row.Target.AdDisabled;
     try{
      var search=IdentityRepairTarget(attempt,attempt.ReportSearchJobId157);
      if(search is {Status:"Queued",State:null}&&Current()){
       await RestoreRegistrationSearchQueue157(attempt,search);
       continue;
      }
      if(search?.Status=="Sending")continue;
      var active=search??submitted;
      if(active is {Status:"Submitted" or "SubmissionUnknown" or "Running"}&&CurrentEndpoint(active)&&CurrentIdentity(active))
       await Poll(new ComputerRow(active,search==null?attempt.JobId:attempt.ReportSearchJobId157));
      if(!Current()||RecordIdentityReadinessFailure(attempt))continue;
      // Waiting for the existing executor is cheaper than probing the client during its search.
      if(active!=null&&ActiveTarget(active))continue;
      if(search!=null)ObserveRegistrationSearchResult157(attempt,search);
      var observed=await remote.ReadIdentity(target,PollingControl43.Token);
      await ResolveIdentitySource(observed,ReadWsus(),checkedSources,PollingControl43.Token);
      if(!Current())continue;
      ObserveIdentity58(row.Host,observed,false);
      await VerifyIdentityRegistration58(row.Host,requested:search!=null);
      if(Current()&&CanStartRegistrationSearch157(attempt,submitted,observed,DateTimeOffset.UtcNow))
       await StartRegistrationSearch157(attempt,row,target,observed);
     }catch(OperationCanceledException) when(PollingControl43.BackgroundPaused56||PollingControl43.Cancelled){}
     catch(Exception ex){if(!closing)Event31(row.Host,"identity-registration-read58",attempt.JobId,"Проверка регистрации ожидает связи","Warning",ConnectionBrief31(ex.Message),scope:attempt.JobId);}
     refreshSurvey?.Invoke();
    }
    await Task.Delay(TimeSpan.FromSeconds(30));
   }
  }finally{observingIdentityRepairs157=false;if(!closing){ExpireIdentityRepairs58();refreshSurvey?.Invoke();}}
 }
 TargetRecord? IdentityRepairTarget(IdentityRepairAttempt58 attempt)=>IdentityRepairTarget(attempt,attempt.JobId);
 TargetRecord? IdentityRepairTarget(IdentityRepairAttempt58 attempt,string jobId)=>jobId.Length==0?null:
  History.FirstOrDefault(j=>j.Id==jobId)?.Targets.FirstOrDefault(t=>t.Host.Equals(attempt.Host,StringComparison.OrdinalIgnoreCase));
 bool RecordIdentityReadinessFailure(IdentityRepairAttempt58 attempt){
  if(attempt.NewId.Length>0)return false;
  if(attempt.Phase.StartsWith("Перерегистрация не начата",StringComparison.Ordinal))return true;
  var target=IdentityRepairTarget(attempt);
  if(target==null||!IdentityRepairNotStarted(target))return false;
  var error=target.State?.Error??"";
  if(error.StartsWith(IdentityNotStarted,StringComparison.Ordinal))error=error[IdentityNotStarted.Length..];
  attempt.Phase="Перерегистрация не начата · "+(error.Length>0?error:ComputerRow.StatusText(target.Status));
  attempt.At=DateTimeOffset.UtcNow.ToString("o");
  Store.Write("identity-repairs58.json",identityRepairs58);return true;
 }
 void ExpireIdentityRepairs58(){
  bool changed=false;var now=DateTimeOffset.UtcNow;
  foreach(var attempt in identityRepairs58.Values.Where(a=>a.JobId.Length>0&&a.Phase!="Подтверждено")){
   if(RecordIdentityReadinessFailure(attempt))continue;
   if(attempt.ReportSearchJobId157.Length>0){
    if(IdentityObservationOpen157(attempt,now)||attempt.ReportSearchStopped157||
       attempt.Phase.StartsWith("Контрольный поиск завершён без запроса",StringComparison.Ordinal)||
       attempt.Phase.StartsWith("Контрольный поиск остановлен",StringComparison.Ordinal))continue;
    var search=IdentityRepairTarget(attempt,attempt.ReportSearchJobId157);
    string phase=search==null||ActiveTarget(search)?
     "Истёк срок наблюдения за контрольным поиском · новый ID сохранён":
     "Свежий отчёт WSUS пока не подтверждён · новый ID сохранён";
    if(attempt.Phase!=phase){
     attempt.Phase=phase;attempt.At=now.ToString("o");changed=true;
     Event31(attempt.Host,"identity-delay58",attempt.ReportSearchJobId157,"Проверка перерегистрации WSUS","Warning",phase,scope:attempt.JobId);
    }
    continue;
   }
   var target=IdentityRepairTarget(attempt);
   if(target?.Status=="Queued")continue;
   if(attempt.StartedUtc.Length==0&&DateTimeOffset.TryParse(attempt.At,out _)){attempt.StartedUtc=attempt.At;changed=true;}
   if(attempt.DeadlineUtc.Length==0&&DateTimeOffset.TryParse(attempt.StartedUtc,out var start)){attempt.DeadlineUtc=start.AddMinutes(10).ToString("o");changed=true;}
   var localFailure=attempt.NewId.Length==0?IdentityRepairFailure(target):"";
   if(localFailure.Length==0&&(!DateTimeOffset.TryParse(attempt.DeadlineUtc,out var deadline)||now<deadline))continue;
   var expired=localFailure.Length>0?localFailure:ExpiredIdentityRepairPhase(attempt,target);
   if(attempt.Phase!=expired){
    attempt.Phase=expired;attempt.At=now.ToString("o");changed=true;
    Event31(attempt.Host,"identity-delay58",attempt.JobId,"Проверка перерегистрации WSUS","Warning",attempt.Phase,scope:attempt.JobId);
   }
  }
  if(changed)Store.Write("identity-repairs58.json",identityRepairs58);
 }
 static string IdentityRepairFailure(TargetRecord? target)=>target?.State is {Status:"Failed" or "InterventionRequired",Ended.Length:>0} failure
  ?"Перерегистрация завершилась с ошибкой · "+(failure.Error.Length>0?failure.Error:ComputerRow.StatusText(target.Status)):"";
 static string ExpiredIdentityRepairPhase(IdentityRepairAttempt58 attempt,TargetRecord? target){
  if(attempt.NewId.Length>0)return "Регистрация задерживается: новый ID прочитан, свежая запись или отчёт WSUS не подтверждены за 10 минут";
  if(target==null)return "Регистрация задерживается: новый ID не подтверждён за 10 минут";
  var localFailure=IdentityRepairFailure(target);
  if(localFailure.Length>0)return localFailure;
  if(target.State is {Status:"Running"})return "Клиент выполняет перерегистрацию · новый ID не подтверждён за 10 минут";
  if(target.State is {Status:"Completed" or "AwaitingReboot"})return "Клиент завершил команду · новый ID не подтверждён за 10 минут";
  return "Результат задания не подтверждён за 10 минут · новый ID не прочитан";
 }
 static bool SameServer(string policy,WsusSettings settings){
  if(!Uri.TryCreate(policy,UriKind.Absolute,out var client)||string.IsNullOrWhiteSpace(settings.Host))return false;
  return client.Scheme==(settings.Ssl?"https":"http")&&client.Port==settings.Port&&client.Host.TrimEnd('.').Equals(settings.Host.Trim().TrimEnd('.'),StringComparison.OrdinalIgnoreCase);
 }
 static bool MatchesRepairScope58(IdentityRepairAttempt58 attempt,ClientIdentity58 identity){
  if(!Guid.TryParse(attempt.OldId,out var oldId)||oldId==Guid.Empty)return false;
  string Prefix(string source)=>(Uri.TryCreate(source,UriKind.Absolute,out var uri)?uri.AbsoluteUri:source).TrimEnd('/')+"|"+oldId.ToString("D")+"|";
  if(!attempt.Key.StartsWith(Prefix(identity.Source),StringComparison.OrdinalIgnoreCase)&&
     !attempt.Key.StartsWith(Prefix(identity.Server),StringComparison.OrdinalIgnoreCase))return false;
  var device=attempt.Key[(attempt.Key.LastIndexOf('|')+1)..].Split(':');
  if(!Guid.TryParse(device[0],out var savedMachine)||!Guid.TryParse(identity.Machine,out var machine)||savedMachine!=machine)return false;
  return device.Length==1||device[1]=="ad"||Guid.TryParse(device[1],out var savedInstallation)&&savedInstallation==IdentityPolicy58.Installation(identity);
 }
 bool CompleteIdentityRegistration58(IdentityRepairAttempt58 attempt,ClientIdentity58 identity,IdentityServerReply58 reply){
  var now=DateTimeOffset.UtcNow;
  if(!SameServer(identity.Source,ReadWsus())||!MatchesRepairScope58(attempt,identity)||
     !IdentityPolicy58.IndependentNewId(identities58.Values,identity,now)||compromisedIds58.Contains(identity.Key)||
     !IdentityPolicy58.RegistrationConfirmed(identity,attempt.OldId,attempt.StartedUtc,reply.Id,reply.Name,reply.ReportedUtc,now))return false;
  // A bulk overview contains no group data. Read the exact target before reporting registration.
  if(reply.Groups.Count==0&&reply.GroupError.Length==0)return false;
  var expected=identity.TargetGroup.Split(';',StringSplitOptions.TrimEntries|StringSplitOptions.RemoveEmptyEntries);
  attempt.GroupNote=reply.GroupError.Length>0?"Не удалось прочитать группы WSUS: "+reply.GroupError:
   identity.TargetGroupEnabled!=1?"Проверьте серверное назначение групп у администратора WSUS.":
   expected.Any(g=>!reply.Groups.Contains(g,StringComparer.OrdinalIgnoreCase))?"Новая запись зарегистрирована. Требуется проверить назначение группы "+identity.TargetGroup:"";
  attempt.NewId=identity.SusClientId;attempt.Groups=reply.Groups;attempt.Phase="Подтверждено";attempt.At=DateTimeOffset.UtcNow.ToString("o");
  attempt.ConfirmedReportUtc=reply.ReportedUtc;
  Event31(attempt.Host,"identity-confirmed58",attempt.NewId,"Новая регистрация и отчёт WSUS подтверждены","Success","Прежний ID: "+attempt.OldId+"; новый ID: "+attempt.NewId+"; имя: "+identity.Name+"; отчёт: "+Display36.Date(reply.ReportedUtc)+". Группы: "+(reply.Groups.Count>0?string.Join(", ",reply.Groups):"не прочитаны")+(reply.GroupError.Length>0?". "+reply.GroupError:""),scope:attempt.JobId);
  if(attempt.GroupNote.Length>0)Event31(attempt.Host,"identity-group58",attempt.NewId,"Проверить группы новой записи WSUS","Warning",attempt.GroupNote,scope:attempt.JobId);
  return true;
 }
 List<IdentityRepairAttempt58> RepairGroupFor(string host){
  var latest=identityRepairs58.Values.Where(a=>a.Host.Equals(host,StringComparison.OrdinalIgnoreCase)).OrderByDescending(a=>a.At).FirstOrDefault();
  if(latest==null)return new();
  int split=latest.Key.LastIndexOf('|');if(split<0)return new(){latest};
  string prefix=latest.Key[..(split+1)];
  return identityRepairs58.Values.Where(a=>a.Key.StartsWith(prefix,StringComparison.OrdinalIgnoreCase)).ToList();
 }
 async Task VerifyIdentityRegistration58(string host,bool requested=false,CancellationToken cancellation=default,
  Func<WsusSettings,string,CancellationToken,Task<IdentityServerReply58>>? readServer=null,IdentityServerReply58? existingReply=null){
  if(closing||App.RecoveryPending57||PollingControl43.BackgroundPaused56||!identities58.TryGetValue(host,out var current)||
     !current.Fresh(DateTimeOffset.UtcNow)||!IdentityPolicy58.Usable(current)||
     !Guid.TryParse(current.SusClientId,out var currentId)||!identityChecks58.Add(host))return;
  try{
   ExpireIdentityRepairs58();var now=DateTimeOffset.UtcNow;
   var attempts=identityRepairs58.Values.Where(a=>a.Host.Equals(host,StringComparison.OrdinalIgnoreCase)&&
    a.Phase!="Подтверждено"&&MatchesRepairScope58(a,current)&&Guid.Parse(a.OldId)!=currentId&&
    (a.NewId.Length==0||Guid.TryParse(a.NewId,out var savedId)&&savedId==currentId)&&
    DateTimeOffset.TryParse(a.StartedUtc.Length>0?a.StartedUtc:a.At,out var began)&&began<=now&&
    (requested||IdentityObservationOpen157(a,now)&&
      (!DateTimeOffset.TryParse(a.LastCheckUtc,out var last)||now-last>=TimeSpan.FromMinutes(1)))).ToList();
   if(attempts.Count==0)return;
   var settings=ReadWsus();
   if(!SameServer(current.Source,settings))return;
   var identity=Store.Clone(current);var source=OverviewServer;var ssl=activeWsus.Ssl;using var linked=CancellationTokenSource.CreateLinkedTokenSource(cancellation,PollingControl43.Token);var generation=linked.Token;var endpoint=ConnectionStore.Capture(new TargetRecord{Host=settings.Host});
   bool Current()=>!closing&&!generation.IsCancellationRequested&&!PollingControl43.BackgroundPaused56&&source==OverviewServer&&ssl==activeWsus.Ssl&&CurrentEndpoint(endpoint)&&identities58.TryGetValue(host,out var observed)&&observed.Fresh(DateTimeOffset.UtcNow)&&observed.SusClientId==identity.SusClientId&&observed.Machine==identity.Machine&&observed.Name==identity.Name&&observed.Key==identity.Key;
   bool confirmed=false;
   foreach(var attempt in attempts){
    if(attempt.StartedUtc.Length==0)attempt.StartedUtc=attempt.At;
    attempt.NewId=identity.SusClientId;attempt.LastCheckUtc=now.ToString("o");
    if(attempt.ReportSearchJobId157.Length==0)attempt.Phase="Новый ID прочитан; проверяются запись и отчёт WSUS";
   }
   Store.Write("identity-repairs58.json",identityRepairs58);
   try{
    var reply=existingReply??await (readServer??remote.ReadIdentityRegistration58)(settings,identity.SusClientId,generation);
    if(!Current())return;
    foreach(var attempt in attempts){if(!identityRepairs58.Values.Contains(attempt)||attempt.Phase=="Подтверждено")continue;attempt.Groups=reply.Groups;
    if(CompleteIdentityRegistration58(attempt,identity,reply))confirmed=true;
    else if(attempt.ReportSearchJobId157.Length==0){attempt.Phase="Новый ID прочитан; имя записи или свежий отчёт пока не подтверждены";attempt.At=DateTimeOffset.UtcNow.ToString("o");}}
   }catch(OperationCanceledException){}catch(Exception ex){if(Current())foreach(var attempt in attempts.Where(a=>identityRepairs58.Values.Contains(a)&&a.Phase!="Подтверждено"&&a.ReportSearchJobId157.Length==0)){attempt.Phase="Подтверждение WSUS не получено: "+ConnectionBrief31(ex.Message);attempt.At=DateTimeOffset.UtcNow.ToString("o");}}
   Store.Write("identity-repairs58.json",identityRepairs58);ExpireIdentityRepairs58();
   if(confirmed){RefreshOutcomes();if(CurrentHost(host))RefreshIdentity58(host);refreshSurvey?.Invoke();}
  }catch(Exception ex){Event31(host,"identity-check58",ConnectionBrief31(ex.Message),"Проверка регистрации WSUS отложена","Warning",ConnectionBrief31(ex.Message));}
  finally{identityChecks58.Remove(host);}
 }
}
public sealed partial class RemoteService {
 public Task<IdentityServerReply58> ReadIdentityRegistration58(WsusSettings settings,string id,CancellationToken token)=>FindIdentityRecords(settings,id,"",token);
 public async Task<IdentityServerReply58> FindIdentityRecords(WsusSettings settings,string id,string name,CancellationToken token){
  using var read=PollingControl43.Read();using var timeout=CancellationTokenSource.CreateLinkedTokenSource(token);timeout.CancelAfter(TimeSpan.FromSeconds(60));
  var script="$port="+settings.Port+";$ssl="+(settings.Ssl?"$true":"$false")+";$lookupName58="+PowerShellBridge.Literal(name)+";$identityId58="+PowerShellBridge.Literal(id)+";"+IdentityServerScript58;
  return JsonSerializer.Deserialize<IdentityServerReply58>(await PowerShellBridge.Execute(Invoke(settings.Host,script),timeout.Token),Store.Options)??throw new Exception("Пустое подтверждение WSUS");
 }
 public const string IdentityServerScript58="""
$ErrorActionPreference='Stop'
[void][Reflection.Assembly]::LoadWithPartialName('Microsoft.UpdateServices.Administration')
$s=[Microsoft.UpdateServices.Administration.AdminProxy]::GetUpdateServer($env:COMPUTERNAME,$ssl,$port)
$names58=@();$lookupError58=''
if($lookupName58){
 try{$names58=@($s.SearchComputerTargets($lookupName58)|Where-Object {$_.FullDomainName.TrimEnd('.') -eq $lookupName58.TrimEnd('.')}|ForEach-Object {$_.FullDomainName})}
 catch{$lookupError58=$_.Exception.Message}
}
$reply58=@{Id='';Name='';ReportedUtc='';Groups=@();GroupError='';Names=@($names58);LookupError=$lookupError58}
try{$target58=$s.GetComputerTarget([string]$identityId58)}catch{if(!$lookupName58){throw};$reply58.LookupError=$_.Exception.Message;$target58=$null}
if($target58){
 $reply58.Id=[string]$target58.Id;$reply58.Name=[string]$target58.FullDomainName
 $reply58.ReportedUtc=$target58.LastReportedStatusTime.ToUniversalTime().ToString('o')
 try{$reply58.Groups=@($target58.GetComputerTargetGroups()|ForEach-Object {[string]$_.Name})}catch{$reply58.GroupError=$_.Exception.Message}
}
$reply58|ConvertTo-Json -Depth 4 -Compress
""";
}
