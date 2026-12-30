using System.Text.Json;
using DomainConsole.Shared;

namespace DomainConsole;

public sealed partial class RemoteService {
 public async Task<List<InstalledUpdate45>> ReadEffectiveUpdates210(WsusSettings settings,Guid targetId,CancellationToken token){
  using var read=PollingControl43.Read();
  using var timeout=CancellationTokenSource.CreateLinkedTokenSource(token);
  timeout.CancelAfter(TimeSpan.FromSeconds(45));
  string script="$targetId="+PowerShellBridge.Literal(targetId.ToString("D"))+
   ";$port="+settings.Port+";$ssl="+(settings.Ssl?"$true":"$false")+";"+EffectiveUpdatesScript210;
  var json=await PowerShellBridge.Execute("# DC-REPORT252\n"+Invoke(settings.Host,script),timeout.Token);
  var approved=JsonSerializer.Deserialize<List<InstalledUpdate45>>(json,Store.Options)
   ??throw new InvalidOperationException("WSUS не вернул действующие назначения клиента.");
  if(approved.Any(update=>WsusInstallScope209.UpdateKey(update.Id,update.Revision).Length==0))
   throw new InvalidOperationException("WSUS вернул назначение без корректного идентификатора или ревизии.");
  return approved;
 }
 // The same UpdateID can be approved at different revisions for different groups.
 // Cache only the resolution for this effective group within one WSUS request.
 const string AssignedRevision210="""
$assigned210=@{}
function Get-AssignedRevision210($entry,$update){
 if(!$update.HasStaleUpdateApprovals){return $update}
 $group210=$entry.GetUpdateApprovalTargetGroup()
 if($null -eq $group210){throw 'WSUS не вернул группу действующего одобрения.'}
 $key210=[string]$update.Id.UpdateId+':'+$update.Id.RevisionNumber+':'+$group210.Id
 if($assigned210.ContainsKey($key210)){return $assigned210[$key210]}
 $versions210=@($update.GetRelatedUpdates([Microsoft.UpdateServices.Administration.UpdateRelationship]::AllRevisionsOfThisUpdate))+@($update)
 $matched210=@($versions210|Sort-Object {$_.Id.RevisionNumber} -Unique|Where-Object {
  $candidate210=$_
  @($candidate210.GetUpdateApprovals($group210)|Where-Object {
   [string]$_.Action -eq 'Install' -and $_.UpdateId.RevisionNumber -eq $candidate210.Id.RevisionNumber
  }).Count -gt 0
 })
 if($matched210.Count -ne 1){throw 'Не определена единственная одобренная ревизия WSUS для группы.'}
 if($assigned210.Count -lt 512){$assigned210[$key210]=$matched210[0]}
 return $matched210[0]
}
""";
 internal const string EffectiveUpdatesScript210="""
$ErrorActionPreference='Stop'
[void][Reflection.Assembly]::LoadWithPartialName('Microsoft.UpdateServices.Administration')
$wsus=[Microsoft.UpdateServices.Administration.AdminProxy]::GetUpdateServer($env:COMPUTERNAME,$ssl,$port)
$target=$wsus.GetComputerTarget([string]$targetId)
$scope=New-Object Microsoft.UpdateServices.Administration.UpdateScope
$scope.ApprovedStates=[Microsoft.UpdateServices.Administration.ApprovedStates]::LatestRevisionApproved -bor [Microsoft.UpdateServices.Administration.ApprovedStates]::HasStaleUpdateApprovals
$scope.UpdateApprovalActions=[Microsoft.UpdateServices.Administration.UpdateApprovalActions]::Install
$scope.IncludedInstallationStates=[Microsoft.UpdateServices.Administration.UpdateInstallationStates]::Unknown -bor [Microsoft.UpdateServices.Administration.UpdateInstallationStates]::NotInstalled -bor [Microsoft.UpdateServices.Administration.UpdateInstallationStates]::Downloaded -bor [Microsoft.UpdateServices.Administration.UpdateInstallationStates]::Failed
$entries=@($target.GetUpdateInstallationInfoPerUpdate($scope)|Where-Object {[string]$_.UpdateApprovalAction -eq 'Install'})
if($entries.Count -gt 500){throw 'WSUS вернул больше 500 действующих назначений для одного клиента; проверка прервана.'}

"""+AssignedRevision210+"\n"+"""
$approved=@(foreach($entry in $entries){
 $update=$entry.GetUpdate()
 $revisions=@(Get-AssignedRevision210 $entry $update)
 foreach($revision in $revisions){
  if(!$revision.IsDeclined -and [string]$revision.PublicationState -eq 'Published' -and
     ($revision.State -eq 'Ready' -or $entry.UpdateInstallationState -eq 'Downloaded')){
   @{Id=[string]$revision.Id.UpdateId;Revision=[int]$revision.Id.RevisionNumber;Title=$revision.Title}
  }
 }
})
ConvertTo-Json -InputObject $approved -Depth 4 -Compress
""";
}

public partial class MainWindow {
 sealed record EffectiveUpdateView210(string Caption,IReadOnlyList<InstalledUpdate45> Offers);
 readonly Dictionary<string,(DateTimeOffset At,string Key)> noApprovals210=new(StringComparer.OrdinalIgnoreCase);
 static readonly TimeSpan ApprovalEvidenceAge210=TimeSpan.FromHours(4);

 static string ApprovalItemKey210(WsusRequiredUpdate37 u,string? content=null)=>
  WsusInstallScope209.UpdateKey(u.Id,u.Revision)+":"+u.Superseded54+":"+u.PriorRevision210+":"+u.Publication54+
  ":"+u.State+":"+(content??u.Content062)+":"+u.AssignedRevision210;
 static string ApprovalReportKey210(CachedWsusReport cache)=>cache.Server+"|"+cache.Report.ComputerTargetId209+
  "|"+cache.Report.NeededCount+"|"+cache.Report.ApprovedUnknownCount+"|"+cache.Report.ApprovedFailedCount+"|"+
  string.Join(",",(cache.Report.Raw611??cache.Report.RequiredUpdates).Select(u=>ApprovalItemKey210(u))
   .OrderBy(key=>key,StringComparer.OrdinalIgnoreCase));

 static bool ApprovalEvidenceFresh210(string at,DateTimeOffset now)=>DateTimeOffset.TryParse(at,out var observed)&&
  observed<=now&&now-observed<ApprovalEvidenceAge210;

 EffectiveUpdateView210? EffectiveUpdateViewFor210(ComputerRow row,CachedWsusReport? cache,DateTimeOffset now){
  if(cache is not {Found:true}||!CacheMatches(cache)||cache.LookupError53.Length>0||!FreshInstallReport209(cache.Report,now)||
     cache.Report.ComputerTargetId209.Length==0)return null;
  var key=ApprovalReportKey210(cache);
  if(noApprovals210.TryGetValue(row.Host,out var approval)&&approval.Key==key&&approval.At<=now&&now-approval.At<ApprovalEvidenceAge210)
   return new("По назначениям WSUS необходимых обновлений нет",Array.Empty<InstalledUpdate45>());
  var entry=HostJobs39(row.Host).FirstOrDefault(x=>IsWsusJob(x.Job)&&x.Target.Status!="LaunchRejected"&&
   CurrentIdentity(x.Target)&&CurrentEndpoint(x.Target));
  if(entry.Target?.Status is not ("Completed" or "VerifiedAfterReboot")||entry.Job.InstallScope209 is not { } scope||
     scope.ReportServer!=OverviewServer+"|"+activeWsus.Ssl||scope.ReportKey210!=key||
     !Guid.TryParse(scope.ClientId,out var client)||!Guid.TryParse(cache.Report.ComputerTargetId209,out var current)||client!=current||
     entry.Target.State is not {OfferedUpdates210:{ } offers} state||!ApprovalEvidenceFresh210(state.Ended,now)||
     Criteria45.Newer(rebootSnapshots.GetValueOrDefault(row.Host)?.BootUtc??"",state.Ended))return null;
  return new(offers.Count==0&&cache.Report.NeededCount>0?Conflict062(cache.Report,state):offers.Count==0?"Поиск Windows · необходимых обновлений нет":"Доступно к установке: "+offers.Count,offers);
 }

 bool SearchCompatible061(string host,RemoteState state){
  if(state.UpdateSource54=="WindowsUpdate")return state.Selection061==2;
  if(state.UpdateSource54=="Policy"&&state.ManagedSource54==false)
   return state.Selection061==0&&rebootSnapshots.GetValueOrDefault(host)?.Identity58?.UseWUServer==0;
  if(state.ManagedSource54!=true||state.Selection061 is not (0 or 1)||state.Server061.Length==0)return false;
  var identity=rebootSnapshots.GetValueOrDefault(host)?.Identity58;
  return identity!=null&&identity.UseWUServer==1&&WsusInstallScope209.SameUri(state.Server061,identity.Server)&&
   (SameServer(state.Server061,activeWsus)||SameServer(identity.Source,activeWsus)||
    verifiedAliases209.TryGetValue(OverviewServer+"|"+activeWsus.Ssl+"|"+identity.Server,out var alias)&&
    ApprovalEvidenceFresh210(alias.At.ToString("o"),DateTimeOffset.UtcNow)&&DateTimeOffset.UtcNow-alias.At<TimeSpan.FromHours(1)&&
    Guid.TryParse(alias.ServerId,out var confirmed)&&confirmed!=Guid.Empty);
 }
 static bool IdentityMatches061(WsusReport report,RebootSnapshot snapshot)=>snapshot.Identity58 is {} identity&&
  Guid.TryParse(identity.SusClientId,out var client)&&client!=Guid.Empty&&
  Guid.TryParse(report.ComputerTargetId209,out var current)&&current==client&&
  (string.IsNullOrWhiteSpace(identity.Name)||string.IsNullOrWhiteSpace(report.FullDomainName)||
   identity.Name.TrimEnd('.').Equals(report.FullDomainName.TrimEnd('.'),StringComparison.OrdinalIgnoreCase));
 static string Binding061(CachedWsusReport cache,RebootSnapshot snapshot,RemoteState state){
  var identity=snapshot.Identity58;
  string value=string.Join("|",ApprovalReportKey210(cache),cache.Ssl242,snapshot.BootUtc,identity?.Machine,identity?.SusClientId,
   identity?.Server,identity?.StatusServer,identity?.TargetGroup,identity?.UseWUServer,snapshot.UpdatePolicy209?.Key,
   state.UpdateSource54,state.Selection061,state.Scoped061,state.Server061,state.SearchEnd061,state.InstalledCount38);
  return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(value)));
 }
 // Bind once, on receipt. Rereading/reordering the same report cannot move an old search to a new approval set.
 void LinkSearch061(string host,CachedWsusReport? old,CachedWsusReport cache){
  if(old!=null){cache.Job061=old.Job061;cache.Comparison061=old.Comparison061;}
  if(cache.Report.NeededCount is not >0||!cache.Report.RequiredComplete||!cache.Report.RequiredListComplete||
     !DateTimeOffset.TryParse(cache.Report.LastReportedUtc,out var at))return;
  var pair=HostJobs39(host).FirstOrDefault(x=>IsWsusJob(x.Job)&&x.Target.Status!="LaunchRejected");
  if(pair.Target?.Status!="Completed"||pair.Job.Id==cache.Job061||!CurrentEndpoint(pair.Target)||!CurrentIdentity(pair.Target)||
     pair.Target.State is not {SearchCompleted217:true,Raw061:0,InstalledCount38:0,ManagedSource54:true} state||
     !rebootSnapshots.TryGetValue(host,out var snapshot)||!IdentityMatches061(cache.Report,snapshot)||!SearchCompatible061(host,state)||
     !DateTimeOffset.TryParse(snapshot.BootUtc,out var boot)||!DateTimeOffset.TryParse(state.Started,out var start)||start<boot||
     !DateTimeOffset.TryParse(state.SearchEnd061,out var end)||end<start||at<start||
     !state.Results.Any(s=>s.Kind is ("Updates" or "UpdateScan")&&s.ExitCode==0&&s.Ended.Length>0)||
     state.Scoped061&&pair.Job.InstallScope209?.ReportKey210!=ApprovalReportKey210(cache))return;
  cache.Job061=pair.Job.Id;cache.Comparison061=Binding061(cache,snapshot,state);
 }
 bool Compared061(ComputerRow row,CachedWsusReport? cache,DateTimeOffset now){
  if(cache==null||cache.Job061.Length==0||!cache.Found||!CacheMatches(cache)||cache.LookupError53.Length>0||
     !FreshInstallReport209(cache.Report,now)||cache.Report.LastSyncResult!="Succeeded"||cache.Report.FailedCount>0||
     !cache.Report.RequiredComplete||!cache.Report.RequiredListComplete||cache.Report.NeededCount is not >0||
     !rebootSnapshots.TryGetValue(row.Host,out var snapshot)||!IdentityMatches061(cache.Report,snapshot))return false;
  var pair=HostJobs39(row.Host).FirstOrDefault(x=>IsWsusJob(x.Job)&&x.Target.Status!="LaunchRejected");
  return pair.Target?.Status=="Completed"&&pair.Job.Id==cache.Job061&&CurrentEndpoint(pair.Target)&&CurrentIdentity(pair.Target)&&
   pair.Target.State is {Raw061:0,SearchCompleted217:true,InstalledCount38:0} state&&ApprovalEvidenceFresh210(state.Ended,now)&&
   SearchCompatible061(row.Host,state)&&Binding061(cache,snapshot,state)==cache.Comparison061;
 }
 static string Conflict062(WsusReport report,RemoteState? state)=>"WSUS требует "+report.NeededCount+
  (state?.Raw061==0?" · Windows предложила 0":" · в области задания 0")+
  (state?.RevisionMismatch062>0?" · отличается ревизия":state?.OutsideIds062>0?" · другой UpdateID":" · причина расхождения пока не установлена");
 // A recent successful search can suppress a duplicate without asserting agreement or approving an install.
 bool ReuseEmpty062(ComputerRow row,CachedWsusReport? cache,DateTimeOffset now){
  if(cache!=null&&SavedActions064(row) is {EmptyOffers064:true,Raw061:0})return true;
  if(Compared061(row,cache,now))return true;
  if(cache is not {Found:true}||!CacheMatches(cache)||cache.Report.NeededCount is not >0||
     !rebootSnapshots.TryGetValue(row.Host,out var snap)||!IdentityMatches061(cache.Report,snap))return false;
  var pair=HostJobs39(row.Host).FirstOrDefault(x=>IsWsusJob(x.Job)&&x.Target.Status!="LaunchRejected");
  if(pair.Target?.Status!="Completed"||!CurrentEndpoint(pair.Target)||!CurrentIdentity(pair.Target)||
     pair.Target.State is not {Raw061:0,SearchCompleted217:true,ManagedSource54:true,InstalledCount38:0} s||
     !DateTimeOffset.TryParse(s.SearchEnd061,out var end)||end>now||now-end>TimeSpan.FromMinutes(15)||
     !DateTimeOffset.TryParse(s.Started,out var start)||!DateTimeOffset.TryParse(snap.BootUtc,out var boot)||start<boot||
     s.Selection061 is not (0 or 1)||!WsusInstallScope209.SameUri(s.Server061,snap.Identity58!.Server))return false;
  if(cache.Job061==pair.Job.Id&&!string.IsNullOrEmpty(cache.Comparison061)&&cache.Comparison061!=Binding061(cache,snap,s))return false;
  return !s.Scoped061||pair.Job.InstallScope209?.ReportKey210==ApprovalReportKey210(cache);
 }
 static string ComparedText061(WsusReport report)=>$"WSUS требует {report.NeededCount} · Windows предложила 0 · установка не выполнялась";
 static string Counts061(RemoteState state){
  string Val(int? n)=>n?.ToString()??"нет данных";
  string source=state.Selection061 switch {0=>"по политике (конечный источник не подтверждён)",1=>"управляемый сервер WSUS",2=>"Windows Update",_=>"нет данных"};
  if(!state.Raw061.HasValue)return "Подробности отбора WUA не записаны этой версией агента.";
  return "WUA · "+Display36.Date(state.SearchEnd061)+" · "+source+" · выбран режим "+state.UpdateSource54+
   (state.Server061.Length>0?" · WSUS политики "+state.Server061:"")+"\nПредложено Windows "+Val(state.Raw061)+
   " · в области задания "+Val(state.Matched061)+" · за её пределами "+Val(state.Raw061-state.Matched061)+
   " · разрешено заданием к установке "+Val(state.Allowed061)+" · установлено "+state.InstalledCount38+
   (state.Scoped061?" · отбор по одобренным UpdateID и ревизиям":" · без отбора по списку задания")+
   (state.SearchMode062 switch{
    "Scan"=>" · только проверка, установка не запрашивалась",
    "Download"=>" · только скачивание",
    "Install"=>state.Matched061>state.Allowed061?" · установка ограничена заданием":" · режим установки",
    _=>" · режим установки не записан"})+
   (state.RevisionMismatch062>0?" · отличается ревизия "+state.RevisionMismatch062:"")+
   (state.OutsideIds062>0?" · другой UpdateID "+state.OutsideIds062:"")+
   (state.Excluded062 is {Count:>0}?"\nПримеры исключений · "+string.Join(" / ",state.Excluded062.Take(8)):"");
 }
 bool NeedsOfferReview210(ComputerRow row,WsusReport report)=>ReviewReason060(row,report).Length!=0;
 string ReviewReason060(ComputerRow row,WsusReport report){
  if(OnlyServerWait210(report))return "";
  string reason=PackageReason060(report);
  if(reason.Length>0)return reason;
  var entry=HostJobs39(row.Host).FirstOrDefault(candidate=>IsWsusJob(candidate.Job)&&
   CurrentIdentity(candidate.Target)&&CurrentEndpoint(candidate.Target)&&candidate.Job.UpdateSource54!="WindowsUpdate"&&
   candidate.Target.Status=="Completed"&&candidate.Target.State is {ManagedSource54:true});
  return entry.Target?.State is { } local&&local.UpdatesRemaining!=report.NeededCount&&
   ApprovalEvidenceFresh210(local.Ended,DateTimeOffset.UtcNow)?$"Windows предлагает {local.UpdatesRemaining}, WSUS требует {report.NeededCount}":"";
 }

 static ClientAssessment41 ApplyOfferAssessment210(ClientAssessment41 assessment,EffectiveUpdateView210? effective,bool review=false){
  if(assessment.Kind is not ("Needed" or "Discrepancy" or "WsusHealthy" or "Success" or "WsusIncomplete" or "ReportPending"))
   return assessment;
  if(effective is {Offers.Count:0}&&assessment.Kind is ("Discrepancy" or "ReportPending" or "Needed" or "WsusIncomplete"))
   return new(assessment.Kind=="ReportPending"?"ReportPending":"Discrepancy","WSUS и Windows · совпадений для установки нет","Причина расхождения пока не установлена. Проверьте назначение и действие WUA.");
  if(effective!=null)
   return new(effective.Offers.Count==0?"WsusHealthy":"Needed",effective.Caption,
    "Действующее одобрение WSUS и текущая применимость учитываются для этого клиента.");
  if(assessment.Kind=="Discrepancy"||review&&assessment.Kind is ("Needed" or "WsusIncomplete" or "ReportPending"))
   return new("Needed","Уточняется список обновлений клиента","Консоль сверяет действующие назначения WSUS с результатом поиска Windows.");
  return assessment;
 }
}
