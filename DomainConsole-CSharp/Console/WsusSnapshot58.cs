using System.Text.Json;
namespace DomainConsole;

// Server observations are deliberately separate from endpoint reachability and job results.
public sealed class WsusServerRecord58 {
 public string Id {get;set;}="";
 public string Name {get;set;}="";
 public string Address {get;set;}="";
 public string OS {get;set;}="";
 public WsusReport? Summary {get;set;}
 public string Error {get;set;}="";
}
public sealed class WsusServerSnapshot58 {
 [System.Text.Json.Serialization.JsonIgnore] internal readonly Dictionary<string,WsusRequiredUpdate37> Catalog611=new(StringComparer.OrdinalIgnoreCase);
 public string Server {get;set;}="";
 public string CollectedUtc {get;set;}="";
 public string ReceivedUtc {get;set;}="";
 public bool Complete {get;set;}
 public List<WsusServerRecord58> Records {get;set;}=new();
 public string LastError {get;set;}="";
 public string ErrorUtc {get;set;}="";
 Dictionary<string,List<WsusServerRecord58>>? names58,shortNames58;
 public List<WsusServerRecord58> Short612(string name){
  Find(name);return shortNames58?.GetValueOrDefault(name.Split('.')[0])??new();
 }
 public void Bind612(string name,WsusServerRecord58 record){Find(name);names58!.TryAdd(name.TrimEnd('.'),new(){record});}
 public List<WsusServerRecord58> Find(string name) {
  string key=name.Trim().TrimEnd('.');
  if(key.Length==0)return new();
  names58??=Records.GroupBy(r=>r.Name.TrimEnd('.'),StringComparer.OrdinalIgnoreCase).ToDictionary(g=>g.Key,g=>g.ToList(),StringComparer.OrdinalIgnoreCase);
  shortNames58??=Records.GroupBy(r=>r.Name.Split('.')[0],StringComparer.OrdinalIgnoreCase).ToDictionary(g=>g.Key,g=>g.ToList(),StringComparer.OrdinalIgnoreCase);
  if(names58.TryGetValue(key,out var exact))return exact;
  return key.Contains('.')?new():shortNames58.GetValueOrDefault(key)??new();
 }
}
public sealed partial class RemoteService {
 public async Task<WsusServerSnapshot58> ReadWsusSnapshot58(WsusSettings settings,CancellationToken token) {
  using var read=PollingControl43.Read();
  using var timeout=CancellationTokenSource.CreateLinkedTokenSource(token);
  timeout.CancelAfter(TimeSpan.FromMinutes(3));
  var script="$port="+settings.Port+";$ssl="+(settings.Ssl?"$true":"$false")+";"+SnapshotScript58;
  var json=await PowerShellBridge.Execute("# DC-REPORT252\n"+Invoke(settings.Host,script),timeout.Token);
  var result=JsonSerializer.Deserialize<WsusServerSnapshot58>(json,Store.Options)??throw new Exception("Пустой серверный снимок WSUS");
  if(!result.Complete||result.CollectedUtc.Length==0)throw new Exception("Серверный снимок WSUS неполон; прежние данные сохранены");
  result.Server=settings.Host+":"+settings.Port+(settings.Ssl?"|https":"|http");
  result.ReceivedUtc=DateTimeOffset.UtcNow.ToString("o");return result;
 }
 public async Task<List<OverviewReply>> ReadWsusDetails58(WsusSettings settings,List<ComputerRow> rows,WsusServerSnapshot58 snapshot,CancellationToken token){
  using var read=PollingControl43.Read();using var timeout=CancellationTokenSource.CreateLinkedTokenSource(token);timeout.CancelAfter(TimeSpan.FromSeconds(90));
  var wanted=rows.Select(r=>new{Host=r.Host,Name=snapshot.Find(ConnectionStore.WsusName(r.Host)).Single().Name,Id=snapshot.Find(ConnectionStore.WsusName(r.Host)).Single().Id,Summary=snapshot.Find(ConnectionStore.WsusName(r.Host)).Single().Summary==null}).ToList();
  // Share only immutable catalog attributes within this pass. Group-specific revisions are resolved per target.
  var known611=string.Join(",",snapshot.Catalog611.Keys.Where(k=>Guid.TryParse(k,out _)).Select(PowerShellBridge.Literal));
  string script="$wanted58=ConvertFrom-Json -InputObject "+PowerShellBridge.Literal(JsonSerializer.Serialize(wanted))+";$port="+settings.Port+";$ssl="+(settings.Ssl?"$true":"$false")+";"+RequiredUpdatesScript31+"\n$dcBatch061=$true\n"+"\nforeach($k611 in @("+known611+")){$known611[$k611]=$true}\n"+DetailsScript58;
  string json;
  try{json=await PowerShellBridge.Execute("# DC-REPORT252\n"+Invoke(settings.Host,script),timeout.Token);}
  catch(OperationCanceledException) when(!token.IsCancellationRequested){throw new TimeoutException("Истёк срок чтения пакета WSUS");}
  var replies=JsonSerializer.Deserialize<List<OverviewReply>>(json,Store.Options)??throw new Exception("Пустой ответ одобрений WSUS");
  foreach(var reply in replies.Where(r=>r.Error.Length==0&&r.Report!=null)){
   try{
   var items=reply.Report!.RequiredUpdates;
   for(int i=0;i<items.Count;i++){
    var item=items[i];
    if(item.Reference611){
     if(!snapshot.Catalog611.TryGetValue(item.Id,out var metadata))throw new System.IO.InvalidDataException("Потеряны сведения о ревизии WSUS");
     items[i]=metadata.ForTarget611(item.State);
    }else if(item.Shared611&&item.LinkError611.Length==0&&item.Content062.Length>0)
     snapshot.Catalog611[item.Id]=item.ForTarget611("");
   }
   var wantedRow=wanted.Single(r=>r.Host.Equals(reply.Host,StringComparison.OrdinalIgnoreCase));
   var record=snapshot.Records.Single(r=>r.Id==wantedRow.Id);
   if(record.Summary==null){
    if(string.IsNullOrEmpty(reply.Report!.LastReportedUtc)){reply.Error="Сводка клиента отсутствует в пакетном ответе";continue;}
    record.Summary=Store.Clone(reply.Report);
   }
   var summary=record.Summary;var report=reply.Report!;
   report.FullDomainName=summary.FullDomainName;report.LastReportedUtc=summary.LastReportedUtc;report.LastSyncUtc=summary.LastSyncUtc;report.LastSyncResult=summary.LastSyncResult;
   report.UnknownCount=summary.UnknownCount;report.NotApplicableCount=summary.NotApplicableCount;report.NotInstalledCount=summary.NotInstalledCount;report.DownloadedCount=summary.DownloadedCount;report.InstalledCount=summary.InstalledCount;report.InstalledPendingRebootCount=summary.InstalledPendingRebootCount;report.FailedCount=report.ApprovedFailedCount;
   }catch(Exception e){reply.Error="Не удалось обработать строку WSUS · "+e.Message;}
  }
  return replies;
 }
 public const string DetailsScript58="""
$ErrorActionPreference='Stop'
[void][Reflection.Assembly]::LoadWithPartialName('Microsoft.UpdateServices.Administration')
$s=[Microsoft.UpdateServices.Administration.AdminProxy]::GetUpdateServer($env:COMPUTERNAME,$ssl,$port)
$summaries612=@{}
if(@($wanted58 | Where-Object {$_.Summary}).Count){
 try{
  $scope612=New-Object Microsoft.UpdateServices.Administration.ComputerTargetScope
  foreach($summary612 in $s.GetSummariesPerComputerTarget((New-Object Microsoft.UpdateServices.Administration.UpdateScope),$scope612)){
   $summaries612[[string]$summary612.ComputerTargetId]=$summary612
  }
 }catch{$summaryError612=$_.Exception.Message}
}
$rows58=@(foreach($wantedRow58 in @($wanted58)){
 $reply58=@{Host=$wantedRow58.Host;Found=$true;Error='';Report=$null}
 try{
  $target58=$s.GetComputerTarget([string]$wantedRow58.Id)
  if($target58.FullDomainName.TrimEnd('.') -ne $wantedRow58.Name.TrimEnd('.') -and $target58.FullDomainName.Split('.')[0] -ne $wantedRow58.Name){throw 'Имя серверной записи изменилось; требуется новый обзор'}
  $need58=Read-RequiredUpdates31 $target58
  $reply58.Report=@{ComputerTargetId209=[string]$target58.Id;RequiredUpdates=@($need58.RequiredUpdates);RequiredListComplete=$need58.RequiredListComplete;RequiredListError=$need58.RequiredListError;NeededCount=$need58.NeededCount;ApprovedUnknownCount=$need58.ApprovedUnknownCount;ApprovedDownloadedCount=$need58.ApprovedDownloadedCount;ApprovedFailedCount=$need58.ApprovedFailedCount;RequiredComplete=$need58.RequiredComplete;RequiredError=$need58.RequiredError}
  if($wantedRow58.Summary){
   $sm=$summaries612[[string]$target58.Id]
   if(!$sm){throw "Нет сводки WSUS для клиента. $summaryError612"}
   foreach($field in 'UnknownCount','NotApplicableCount','NotInstalledCount','DownloadedCount','InstalledCount','InstalledPendingRebootCount'){$reply58.Report[$field]=[int]$sm.$field}
   $reply58.Report.FullDomainName=[string]$target58.FullDomainName
   $reply58.Report.LastReportedUtc=$target58.LastReportedStatusTime.ToUniversalTime().ToString('o')
   $reply58.Report.LastSyncUtc=$target58.LastSyncTime.ToUniversalTime().ToString('o')
   $reply58.Report.LastSyncResult=[string]$target58.LastSyncResult
  }
 }catch{$reply58.Error=$_.Exception.Message}
 $reply58
})
ConvertTo-Json -InputObject @($rows58) -Depth 8 -Compress
""";
 public const string SnapshotScript58="""
$ErrorActionPreference='Stop'
[void][Reflection.Assembly]::LoadWithPartialName('Microsoft.UpdateServices.Administration')
$s=[Microsoft.UpdateServices.Administration.AdminProxy]::GetUpdateServer($env:COMPUTERNAME,$ssl,$port)
$scope=New-Object Microsoft.UpdateServices.Administration.ComputerTargetScope
$known=@($s.GetComputerTargets($scope))
$summaryById=@{}
foreach($summary in $s.GetSummariesPerComputerTarget((New-Object Microsoft.UpdateServices.Administration.UpdateScope),$scope)){$summaryById[[string]$summary.ComputerTargetId]=$summary}
$records=@(foreach($t in $known){
 $summary=$summaryById[[string]$t.Id]
 $report=$null;$errorText=''
 if($null -eq $summary){$errorText='Сводка клиента отсутствует в пакетном ответе'}else{
  $report=@{FullDomainName=$t.FullDomainName;LastReportedUtc=$t.LastReportedStatusTime.ToUniversalTime().ToString('o');LastSyncUtc=$t.LastSyncTime.ToUniversalTime().ToString('o');LastSyncResult=[string]$t.LastSyncResult;UnknownCount=$summary.UnknownCount;NotApplicableCount=$summary.NotApplicableCount;NotInstalledCount=$summary.NotInstalledCount;DownloadedCount=$summary.DownloadedCount;InstalledCount=$summary.InstalledCount;InstalledPendingRebootCount=$summary.InstalledPendingRebootCount;FailedCount=0;RequiredComplete=$false;RequiredListComplete=$false;RequiredError='Эффективные одобрения уточняются отдельно'}
 }
 @{Id=[string]$t.Id;Name=$t.FullDomainName;Address=[string]$t.IPAddress;OS=[string]$t.OSDescription;Summary=$report;Error=$errorText}
})
@{Complete=$true;CollectedUtc=[DateTime]::UtcNow.ToString('o');Records=@($records)}|ConvertTo-Json -Depth 8 -Compress
""";
}
public partial class MainWindow {
 WsusServerSnapshot58 serverSnapshot58=Store.Read("wsus-server-snapshot58.json",new WsusServerSnapshot58());
 bool SnapshotMatches58=>serverSnapshot58.Server.Equals(OverviewServer+(activeWsus.Ssl?"|https":"|http"),StringComparison.OrdinalIgnoreCase);
 bool DuplicateRecords58(string host){
  if(!SnapshotMatches58)return false;
  var records=serverSnapshot58.Find(ConnectionStore.WsusName(host));
  if(records.Count<2)return false;
  if(!identities58.TryGetValue(host,out var identity)||!SameServer(identity.Source,ReadWsus()))return true;
  var current=records.FirstOrDefault(r=>r.Id.Equals(identity.SusClientId,StringComparison.OrdinalIgnoreCase)&&
   r.Name.TrimEnd('.').Equals(identity.Name.TrimEnd('.'),StringComparison.OrdinalIgnoreCase));
  if(current==null||!DateTimeOffset.TryParse(current.Summary?.LastReportedUtc,out var currentReport))return true;
  var confirmed=identityRepairs58.Values.Where(a=>a.Host.Equals(host,StringComparison.OrdinalIgnoreCase)&&
   a.Phase=="Подтверждено"&&a.NewId.Equals(current.Id,StringComparison.OrdinalIgnoreCase)&&MatchesRepairScope58(a,identity)).ToList();
  bool Retired(WsusServerRecord58 record)=>record.Name.TrimEnd('.').Equals(current.Name.TrimEnd('.'),StringComparison.OrdinalIgnoreCase)&&
   DateTimeOffset.TryParse(record.Summary?.LastReportedUtc,out var last)&&confirmed.Any(a=>
    a.OldId.Equals(record.Id,StringComparison.OrdinalIgnoreCase)&&
    DateTimeOffset.TryParse(a.ConfirmedReportUtc.Length>0?a.ConfirmedReportUtc:a.At,out var confirmedReport)&&
    last<confirmedReport&&last<currentReport);
  return records.Count(r=>!Retired(r))>1;
 }
}
