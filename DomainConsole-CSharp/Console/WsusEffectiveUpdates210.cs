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
  var json=await PowerShellBridge.Execute(Invoke(settings.Host,script),timeout.Token);
  var approved=JsonSerializer.Deserialize<List<InstalledUpdate45>>(json,Store.Options)
   ??throw new InvalidOperationException("WSUS не вернул действующие назначения клиента.");
  if(approved.Any(update=>WsusInstallScope209.UpdateKey(update.Id,update.Revision).Length==0))
   throw new InvalidOperationException("WSUS вернул назначение без корректного идентификатора или ревизии.");
  return approved;
 }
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
$approved=@(foreach($entry in $entries){
 $update=$entry.GetUpdate()
 $revisions=@($update)
 if($update.HasStaleUpdateApprovals){
  $effectiveGroup=$entry.GetUpdateApprovalTargetGroup()
  if($null -eq $effectiveGroup){throw 'WSUS не вернул группу действующего одобрения.'}
  $revisions=@($update.GetRelatedUpdates([Microsoft.UpdateServices.Administration.UpdateRelationship]::AllRevisionsOfThisUpdate))+@($update)
  $revisions=@($revisions|Where-Object {
   $revision=$_
   @($revision.GetUpdateApprovals($effectiveGroup)|Where-Object {
    [string]$_.Action -eq 'Install' -and $_.UpdateId.RevisionNumber -eq $revision.Id.RevisionNumber
   }).Count -gt 0
  })
 }
 foreach($revision in $revisions){
  if(!$revision.IsDeclined -and [string]$revision.PublicationState -eq 'Published'){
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

 static string ApprovalReportKey210(CachedWsusReport cache)=>cache.Server+"|"+cache.Report.ComputerTargetId209+
  "|"+cache.Report.NeededCount+"|"+cache.Report.ApprovedUnknownCount+"|"+cache.Report.ApprovedFailedCount+"|"+
  string.Join(",",cache.Report.RequiredUpdates.Select(u=>WsusInstallScope209.UpdateKey(u.Id,u.Revision)+":"+u.Superseded54+":"+u.PriorRevision210+":"+u.Publication54)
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
  return new(offers.Count==0?"Поиск Windows · необходимых обновлений нет":"Доступно к установке: "+offers.Count,offers);
 }

 bool NeedsOfferReview210(ComputerRow row,WsusReport report)=>ReviewReason060(row,report).Length!=0;
 string ReviewReason060(ComputerRow row,WsusReport report){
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
  if(effective!=null)
   return new(effective.Offers.Count==0?"WsusHealthy":"Needed",effective.Caption,
    "Действующее одобрение WSUS и текущая применимость учитываются для этого клиента.");
  if(assessment.Kind=="Discrepancy"||review&&assessment.Kind is ("Needed" or "WsusIncomplete" or "ReportPending"))
   return new("Needed","Уточняется список обновлений клиента","Консоль сверяет действующие назначения WSUS с результатом поиска Windows.");
  return assessment;
 }
}
