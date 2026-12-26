using DomainConsole.Shared;

namespace DomainConsole;

public partial class MainWindow {
 const string RestartStep217="WsusRestart217";
 const string ReportStep217="WsusReport217";
 internal static readonly string[] RecoveryServices217={"UsoSvc","wuauserv","BITS","CryptSvc"};

 internal static string AutomaticRestartScript217()=>
  "$names=@("+string.Join(",",RecoveryServices217.Select(PowerShellBridge.Literal))+");"+RestartGroup217;

 internal const string RestartGroup217=Readiness231.ServicingScript+"""
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.ServiceProcess
if ((New-Object -ComObject Microsoft.Update.Installer).IsBusy) { throw 'Windows сейчас устанавливает обновления.' }
$rebootKeys=@('HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate\Auto Update\RebootRequired','HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Component Based Servicing\RebootPending')
if (@($rebootKeys|Where-Object {Test-Path -LiteralPath $_}).Count) { throw 'Требуется перезагрузка Windows.' }
if (Test-DcServicing231) { throw 'Обслуживание Windows ещё не завершено.' }
Import-Module BitsTransfer -ErrorAction Stop
if (@(Get-BitsTransfer -AllUsers|Where-Object {$_.JobState -in 'Connecting','Transferring'}).Count) { throw 'BITS сейчас передаёт данные.' }
$controllers=@{}
foreach($name in $names){
 $svc=Get-Service -Name $name -ErrorAction SilentlyContinue
 if($null -eq $svc){throw ($name+': служба отсутствует')}
 if($svc.StartType -eq 'Disabled'){throw ($name+': служба отключена')}
 if($svc.Status -notin 'Stopped','Running'){throw ($name+': переходное состояние '+$svc.Status)}
 $controllers[$name]=$svc
}
$order=New-Object 'System.Collections.Generic.List[string]'
function Add-StopOrder217([string]$name){
 if($order.Contains($name)){return}
 foreach($child in $controllers[$name].DependentServices){
  if($child.Status -eq 'Stopped'){continue}
  if(!$controllers.ContainsKey($child.ServiceName)){throw ($name+': работает зависимая служба '+$child.ServiceName)}
  $target=@($names|Where-Object {$_ -eq $child.ServiceName})[0]
  Add-StopOrder217 $target
 }
 $order.Add($name)
}
foreach($name in $names){Add-StopOrder217 $name}
$restartErrors=New-Object 'System.Collections.Generic.List[string]'
$completed=$false
try {
 foreach($name in $order){
  $svc=$controllers[$name];$svc.Refresh()
  if($svc.Status -eq 'Stopped'){Write-Output ($name+': была остановлена');continue}
  if($svc.Status -ne 'Running'){throw ($name+': состояние изменилось перед остановкой')}
  [IO.File]::WriteAllText((Join-Path $dcServiceRecovery47 ($name+'.pending')),'restart217')
  $svc.Stop()
  $svc.WaitForStatus([ServiceProcess.ServiceControllerStatus]::Stopped,[TimeSpan]::FromSeconds(15))
  Write-Output ($name+': остановлена')
 }
 $completed=$true
}catch{$restartErrors.Add($name+': '+$_.Exception.Message)}
finally{
 for($i=$order.Count-1;$i -ge 0;$i--){
  $name=$order[$i]
  $intent=Join-Path $dcServiceRecovery47 ($name+'.pending')
  if(!$completed -and !(Test-Path -LiteralPath $intent)){continue}
  try{
   $svc=$controllers[$name];$svc.Refresh()
   if($svc.Status -eq 'StopPending'){
    $svc.WaitForStatus([ServiceProcess.ServiceControllerStatus]::Stopped,[TimeSpan]::FromSeconds(15))
    $svc.Refresh()
   }
   if($svc.Status -eq 'Stopped'){$svc.Start()}
   $svc.WaitForStatus([ServiceProcess.ServiceControllerStatus]::Running,[TimeSpan]::FromSeconds(15))
   if(Test-Path -LiteralPath $intent){Remove-Item -LiteralPath $intent}
   Write-Output ($name+': запуск подтверждён')
  }catch{$restartErrors.Add($name+': '+$_.Exception.Message)}
 }
}
if($restartErrors.Count){throw ($restartErrors -join ' | ')}
""";

 static bool CompletedScenarioSearch217(RemoteState state)=>state.ManagedSource54==true&&
  (state.SearchCompleted217||state.Results.Any(step=>step.Kind=="UpdateScan"&&step.ExitCode==0));

 static string ScenarioJobError217(TargetRecord target)=>target.State?.Error is {Length:>0} error?
  error:target.Output is {Length:>0} output?output.Split('\n')[0]:ComputerRow.StatusText(target.Status);

 static bool LocalSearchFailure217(TargetRecord target){
  if(target.Status is not ("Failed" or "CompletedWithErrors")||target.State is not {} state||string.IsNullOrEmpty(state.Ended))return false;
  if(CanRepeatSearch215(target))return true;
  return state.Results.LastOrDefault() is {Kind:"UpdateScan",ExitCode:not 0} step&&
   new[]{"0x8024001E","0x80070426","0x8007041D"}.Any(code=>step.Error.Contains(code,StringComparison.OrdinalIgnoreCase));
 }

 static bool ShouldRestart217(ClientScenario215 run)=>false; // Common services require explicit operator action.

 static bool FreshScenarioReport217(WsusReport report,RemoteState? state,Guid expected,DateTimeOffset now){
  if(expected==Guid.Empty||!Guid.TryParse(report.ComputerTargetId209,out var id)||id!=expected||
     state==null||!DateTimeOffset.TryParse(state.ReportRequestedUtc54,out var request)||
     !DateTimeOffset.TryParse(report.LastReportedUtc,out var reported)||reported>now.AddMinutes(1))return false;
  return reported>=request||ConfirmsEmptySearch54(state,report,reported);
 }

 bool ScenarioReportConfirmed217(ComputerRow row,RemoteJob job,TargetRecord target,DateTimeOffset now)=>
  job.InstallScope209 is {RequestReport215:true} scope&&scope.ReportServer==OverviewServer+"|"+activeWsus.Ssl&&
  CurrentEndpoint(target)&&CurrentIdentity(target)&&Guid.TryParse(scope.ClientId,out var client)&&
  reportCache.GetValueOrDefault(row.Host) is {Found:true,LookupMissing53:false,LookupError53.Length:0} cached&&CacheMatches(cached)&&
  FreshScenarioReport217(cached.Report,target.State,client,now);

 string ScenarioReportKey225(ComputerRow row)=>reportCache.TryGetValue(row.Host,out var cache)&&CacheMatches(cache)&&
  cache.Found&&cache.LookupError53.Length==0?ApprovalReportKey210(cache)+"|"+cache.Report.LastSyncResult:"";

 bool NeedsNewRun217(ComputerRow row,ClientScenario215 run){
  if(!run.Finished||run.Resolved217||run.Completed217==default)return false;
  if(reportCache.TryGetValue(row.Host,out var same061)&&same061.Job061.Length>0&&Compared061(row,same061,DateTimeOffset.UtcNow))return false;
  if(clientConnections.TryGetValue(row.Host,out var connection)&&connection.LastRestoredUtc>run.Completed217)return true;
  var reportKey=ScenarioReportKey225(row);
  if(reportKey.Length>0&&reportKey!=run.CompletedReport225&&
     DateTimeOffset.TryParse(reportCache[row.Host].Report.LastReportedUtc,out var reportAt)&&reportAt>run.Completed217)
   return true;
  return DateTimeOffset.TryParse(rebootSnapshots.GetValueOrDefault(row.Host)?.BootUtc,out var boot)&&boot>run.Completed217;
 }
}
