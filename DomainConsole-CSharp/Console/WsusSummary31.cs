using System.Windows.Media;
namespace DomainConsole;
public sealed partial class RemoteService {
 public const string RequiredUpdatesScript31="""
$dcBatch061=$false
$dcUpdates061=@{}
$dcLinks061=@{}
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
  $names=@();$nameErrors=@()
  foreach($info in @($needed|Select-Object -First 200)){
   try{
    $key061=[string]$info.UpdateId
    if(!$dcUpdates061.ContainsKey($key061)){
     $update=$info.GetUpdate()
     if($dcUpdates061.Count -lt 512){$dcUpdates061[$key061]=$update}
    }else{$update=$dcUpdates061[$key061]}
    $revision061=$key061+':'+$update.Id.RevisionNumber
    if($update.IsSuperseded -and $dcBatch061 -and !$dcLinks061.ContainsKey($revision061) -and $dcLinks061.Count -lt 32){
     $dcLinks061[$revision061]=@()
     try{
      $dcLinks061[$revision061]=@($(foreach($next061 in $update.GetRelatedUpdates([Microsoft.UpdateServices.Administration.UpdateRelationship]::UpdatesThatSupersedeThisUpdate)){
       $kb061=($next061.KnowledgebaseArticles -join ', KB')
       if($kb061){$kb061='KB'+$kb061+' '}
       $kb061+$next061.Title+' · '+$next061.Id.UpdateId+' · рев. '+$next061.Id.RevisionNumber
      })|Select-Object -First 8)
     }catch{}
    }
    $content062=''
    try{$content062=[string]$update.State}catch{}
    $names+=@{Content062=$content062;Replacements061=@($dcLinks061[$revision061]|Where-Object {$_});Id=[string]$info.UpdateId;Revision=[int]$update.Id.RevisionNumber;Title=[string]$update.Title;Superseded54=[bool]$update.IsSuperseded;PriorRevision210=[bool]$update.HasStaleUpdateApprovals;Publication54=[string]$update.PublicationState;KB=($update.KnowledgebaseArticles -join ', ');State=[string]$info.UpdateInstallationState}}
   catch{$nameErrors+=$_.Exception.Message}
  }
  $result.RequiredUpdates=@($names);$result.RequiredListComplete=($names.Count -eq $needed.Count)
  if($nameErrors.Count){$result.RequiredListError='Часть названий недоступна: '+$nameErrors[0]}
  if($needed.Count -gt 200){$result.RequiredListError='Показаны первые 200 обновлений'}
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
  if(row!=null&&EffectiveUpdateViewFor210(row,cached,now) is { } effective)
   return Theme.Tone(effective.Offers.Count==0?(cached.Report.NeededCount>0?"Warning":"Success"):"Info");
  var report=cached.Report;
  if(!report.NeededCount.HasValue||ReportPresentation35.Tone(report.LastReportedUtc,now,ReportPresentation35.FreshHours)!="Success")
   return Theme.Brush("TextMuted");
  if(row!=null&&NeedsOfferReview210(row,report))return Theme.Tone("Info");
  return Theme.Tone(!report.RequiredComplete?"Warning":report.NeededCount>0?"Info":"Success");
 }
}
