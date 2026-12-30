using System.Windows.Media;
namespace DomainConsole;
public sealed partial class RemoteService {
 public const string RequiredUpdatesScript31=AssignedRevision210+"\n"+"""
$dcBatch061=$false
$dcUpdates061=@{}
$dcLinks061=@{}
$known611=@{}
function Read-RequiredUpdates31($target){
 $result=@{NeededCount=$null;ApprovedUnknownCount=0;ApprovedDownloadedCount=0;ApprovedFailedCount=0;RequiredComplete=$false;RequiredError='';RequiredUpdates=@();RequiredListComplete=$false;RequiredListError=''}
 try {
  $scope=New-Object Microsoft.UpdateServices.Administration.UpdateScope
  $scope.ApprovedStates=[Microsoft.UpdateServices.Administration.ApprovedStates]::LatestRevisionApproved -bor [Microsoft.UpdateServices.Administration.ApprovedStates]::HasStaleUpdateApprovals
  $scope.UpdateApprovalActions=[Microsoft.UpdateServices.Administration.UpdateApprovalActions]::Install
  $scope.IncludedInstallationStates=[Microsoft.UpdateServices.Administration.UpdateInstallationStates]::NotInstalled -bor [Microsoft.UpdateServices.Administration.UpdateInstallationStates]::Downloaded -bor [Microsoft.UpdateServices.Administration.UpdateInstallationStates]::Failed -bor [Microsoft.UpdateServices.Administration.UpdateInstallationStates]::Unknown
  $infos=@($target.GetUpdateInstallationInfoPerUpdate($scope)|Where-Object {[string]$_.UpdateApprovalAction -eq 'Install'}|Group-Object {[string]$_.UpdateId}|ForEach-Object {$_.Group[0]})
  $result.ApprovedUnknownCount=@($infos|Where-Object {[string]$_.UpdateInstallationState -eq 'Unknown'}).Count
  $needed=@($infos|Where-Object {[string]$_.UpdateInstallationState -in @('NotInstalled','Downloaded','Failed')})
  $result.NeededCount=$needed.Count;$result.ApprovedDownloadedCount=@($needed|Where-Object {[string]$_.UpdateInstallationState -eq 'Downloaded'}).Count
  $result.ApprovedFailedCount=@($needed|Where-Object {[string]$_.UpdateInstallationState -eq 'Failed'}).Count
  $result.RequiredComplete=$result.ApprovedUnknownCount -eq 0
  $assignedIds210=@{}
  foreach($item210 in $infos){$assignedIds210[[string]$item210.UpdateId]=$true}
  $names=@();$nameErrors=@()
  foreach($info in $needed){
   try{
    $key061=[string]$info.UpdateId
    if($known611.ContainsKey($key061)){
     $names+=@{Id=$key061;State=[string]$info.UpdateInstallationState;Reference611=$true}
     continue
    }
    if(!$dcUpdates061.ContainsKey($key061)){
     $update=$info.GetUpdate()
     if($dcUpdates061.Count -lt 512){$dcUpdates061[$key061]=$update}
    }else{$update=$dcUpdates061[$key061]}
    $latest210=$update
    $update=Get-AssignedRevision210 $info $latest210
    $withdrawn611=$update.IsDeclined -or [string]$update.PublicationState -eq 'Expired'
    $prior210=$update.Id.RevisionNumber -ne $latest210.Id.RevisionNumber
    $revision061=$key061+':'+$update.Id.RevisionNumber
    if($update.IsSuperseded -and !$dcLinks061.ContainsKey($revision061)){
     try{
      $links611=@(foreach($next in $update.GetRelatedUpdates([Microsoft.UpdateServices.Administration.UpdateRelationship]::UpdatesThatSupersedeThisUpdate)){
       @{Id=[string]$next.Id.UpdateId;Revision=[int]$next.Id.RevisionNumber;Title=$next.Title;Content=[string]$next.State;Publication=[string]$next.PublicationState;Declined=[bool]$next.IsDeclined}
      })
      $dcLinks061[$revision061]=@{Items=$links611;Error=''}
     }catch{$dcLinks061[$revision061]=@{Items=@();Error=$_.Exception.Message}}
    }
    $links210=@($dcLinks061[$revision061].Items|Where-Object {$_})
    $content062=''
    try{$content062=[string]$update.State}catch{}
    $names+=@{Content062=$content062;Links611=$links210;LinkError611=[string]$dcLinks061[$revision061].Error;Withdrawn611=[bool]$withdrawn611;Shared611=(!$latest210.HasStaleUpdateApprovals);Id=[string]$info.UpdateId;Revision=[int]$update.Id.RevisionNumber;Title=[string]$update.Title;Superseded54=[bool]$update.IsSuperseded;PriorRevision210=$prior210;AssignedRevision210=$true;Publication54=[string]$update.PublicationState;KB=($update.KnowledgebaseArticles -join ', ');State=[string]$info.UpdateInstallationState}}
   catch{$nameErrors+=$_.Exception.Message}
  }
  $result.RequiredUpdates=@($names);$result.RequiredListComplete=($names.Count -eq $needed.Count)
  if($nameErrors.Count){$result.RequiredListError='Часть названий недоступна: '+$nameErrors[0]}

 }catch{$result.RequiredError=$_.Exception.Message}
 return $result
}
""";
}
public partial class MainWindow {
 void AddClientSearch31(string host,WsusReport report){report.ClientSearchCount31=null;report.ClientSearchUtc31="";var job=History.FirstOrDefault(j=>IsWsusJob(j)&&j.Targets.Any(t=>t.Host.Equals(host,StringComparison.OrdinalIgnoreCase)));var target=job?.Targets.First(t=>t.Host.Equals(host,StringComparison.OrdinalIgnoreCase));if(target?.State==null||job==null||!CurrentIdentity(target))return;var step=target.State.Results.LastOrDefault(r=>r.Kind=="UpdateScan"&&r.ExitCode==0);if(step==null||!DateTimeOffset.TryParse(step.Ended,out var ended))return;if(DateTimeOffset.TryParse(report.LastReportedUtc,out var serverAt)&&serverAt>=ended)return;report.ClientSearchCount31=target.State.UpdatesRemaining;report.ClientSearchUtc31=step.Ended;}
 string UpdateCountText31(string host){
  if(!reportCache.TryGetValue(host,out var cached)||!cached.Found||!CacheMatches(cached))return "К установке: —";
  var report=cached.Report;var row=Computers.FirstOrDefault(x=>x.Host.Equals(host,StringComparison.OrdinalIgnoreCase));
  var now=DateTimeOffset.UtcNow;
  string kind=row==null?"":AssessClient41(row).Kind;
  if(row!=null&&PlanView612(row,cached) is {} plan)return "К установке: "+plan.Offers.Count;
  if(WaitingForContent210(cached,now))return "К установке: 0";
  if(kind=="Discrepancy"&&report.NeededCount>0)return "WSUS: "+report.NeededCount+" · расхождение";
  if(kind=="ReportPending"&&report.NeededCount.HasValue)return "WSUS: "+report.NeededCount+" · прежний отчёт";
  if(row!=null&&EffectiveUpdateViewFor210(row,cached,now) is { } effective)return "К установке: "+effective.Offers.Count;
  if(!report.NeededCount.HasValue)return "К установке: —";
  if(ReportPresentation35.Tone(report.LastReportedUtc,now,ReportPresentation35.FreshHours)!="Success")
   return "К установке: ? · в прежнем отчёте: "+report.NeededCount;
  if(row!=null&&NeedsOfferReview210(row,report))return "WSUS: "+report.NeededCount+" · сверка";
  return "К установке: "+(report.RequiredComplete?"":"≥ ")+report.NeededCount;
 }
 Brush UpdateCountBrush31(string host){
  if(!reportCache.TryGetValue(host,out var cached)||!CacheMatches(cached))return Theme.Brush("TextMuted");
  var row=Computers.FirstOrDefault(x=>x.Host.Equals(host,StringComparison.OrdinalIgnoreCase));
  var now=DateTimeOffset.UtcNow;
  if(row!=null&&PlanView612(row,cached) is {} plan)return Theme.Tone(plan.Offers.Count==0?"Success":"Info");
  if(row!=null&&EffectiveUpdateViewFor210(row,cached,now) is { } effective)
   return Theme.Tone(effective.Offers.Count==0?(cached.Report.NeededCount>0?"Warning":"Success"):"Info");
  var report=cached.Report;
  if(!report.NeededCount.HasValue||ReportPresentation35.Tone(report.LastReportedUtc,now,ReportPresentation35.FreshHours)!="Success")
   return Theme.Brush("TextMuted");
  if(row!=null&&NeedsOfferReview210(row,report))return Theme.Tone("Info");
  return Theme.Tone(!report.RequiredComplete?"Warning":report.NeededCount>0?"Info":"Success");
 }
}
