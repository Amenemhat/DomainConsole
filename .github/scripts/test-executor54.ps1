$ErrorActionPreference='Stop'
$fixture=Join-Path $env:RUNNER_TEMP ('executor54-'+[guid]::NewGuid().ToString('N'))
$env:ProgramData=$fixture
$id=[guid]::NewGuid().ToString();$mode='executor'
$p=Join-Path $fixture ('DomainConsoleCSharp/'+$id)
New-Item $p -ItemType Directory -Force|Out-Null
$exe=Join-Path $fixture 'DomainConsole.Agent.exe'
Add-Type -TypeDefinition 'public class Fixture54 {public static void Main(string[] args){System.Threading.Thread.Sleep(120000);}}' -OutputAssembly $exe -OutputType ConsoleApplication
$process=Start-Process $exe -ArgumentList ('run "'+$p+'"') -PassThru
$sentinel=Start-Process $exe -ArgumentList 'run "unrelated-fixture"' -PassThru
$script=[IO.File]::ReadAllText((Join-Path $env:RUNNER_TEMP 'DomainConsole-smoke/cancel-executor54.ps1'))
$task54=[pscustomobject]@{State='Running';Actions=@([pscustomobject]@{Execute=$exe;Arguments=('run "'+$p+'"')})}
function Get-ScheduledTask {param($TaskName) $script:task54}
function Disable-ScheduledTask {param($InputObject) $script:disabled54=$true}
try {
 @{Id=$id;Steps=@(@{Kind='UpdateScan'})}|ConvertTo-Json -Depth 6|Set-Content (Join-Path $p 'job.json') -Encoding UTF8
 $state=@{Id=$id;Stage='Скачивание Windows Update · BITS в очереди';Status='Running';Ended='';Updated='';HasUpdateSteps=$true;Step=1;RestoreStatus='NotRequested';ExecutorPid37=$process.Id;ExecutorStarted37=$process.StartTime.ToUniversalTime().AddMinutes(-1).ToString('o');Error='';Results=@(@{Name='preserve';ExitCode=0})}
 $status=Join-Path $p 'status.json';$flag=Join-Path $p 'stop-now.flag';New-Item $flag -ItemType File|Out-Null
 $state|ConvertTo-Json -Depth 10|Set-Content $status -Encoding UTF8
 $rejected=$false;try{& ([scriptblock]::Create($script))}catch{$rejected=$_.Exception.Message -match 'Штатную отмену.*120'}
 if(!$rejected -or $process.HasExited){throw 'Premature executor termination not rejected'}
 (Get-Item $flag).CreationTimeUtc=[DateTime]::UtcNow.AddMinutes(-3)
 $rejected=$false;try{& ([scriptblock]::Create($script))}catch{$rejected=$_.Exception.Message -match 'PID уже'}
 if(!$rejected -or $process.HasExited){throw 'PID/start-time mismatch not rejected'}
 $state.ExecutorStarted37=$process.StartTime.ToUniversalTime().ToString('o');$state|ConvertTo-Json -Depth 10|Set-Content $status -Encoding UTF8
 $state.Error='Исходная ошибка передачи'
 $state.Stage='Установка Windows Update'
 $state|ConvertTo-Json -Depth 10|Set-Content $status -Encoding UTF8
 $guarded=& ([scriptblock]::Create($script))|ConvertFrom-Json
 if($process.HasExited -or $script:disabled54 -or $guarded.Message -notmatch 'защищён'){throw 'Executor escalation touched an installation'}
 $state.Stage='Скачивание Windows Update · BITS в очереди'
 $state|ConvertTo-Json -Depth 10|Set-Content $status -Encoding UTF8
 $result=& ([scriptblock]::Create($script))|ConvertFrom-Json
 if(!$process.WaitForExit(5000) -or $result.Status -ne 'InterventionRequired' -or !$script:disabled54){throw 'Owned executor not confirmed stopped'}
 $saved=Get-Content $status -Raw -Encoding UTF8|ConvertFrom-Json
 if($saved.Error -cne $state.Error){throw ('Original UTF-8 diagnostic changed: '+$saved.Error)}
 if($saved.Results.Count -ne 1 -or $saved.Results[0].Name -ne 'preserve' -or $saved.Results[0].ExitCode -ne 0){throw 'Partial result lost'}
 if($sentinel.HasExited){throw 'Unrelated executor exited'}
 $download=Start-Process $exe -ArgumentList ('run "'+$p+'"') -PassThru
 $mode='download'
 Remove-Item $flag
 $state.ExecutorPid37=$download.Id
 $state.ExecutorStarted37=$download.StartTime.ToUniversalTime().ToString('o')
 $state.SupportsImmediateStop=$true
 $state.SupportsWuaCancel=$true
 $state.Stage='Установка · fixture'
 $state|ConvertTo-Json -Depth 10|Set-Content $status -Encoding UTF8
 $rejected=$false
 try{& ([scriptblock]::Create($script))}catch{$rejected=$_.Exception.Message -match 'Скачивание не подтверждено'}
 if(!$rejected -or $download.HasExited -or (Test-Path $flag)){throw 'Immediate download stop touched an installation'}
 $state.Stage='Скачивание · fixture'
 $state|ConvertTo-Json -Depth 10|Set-Content $status -Encoding UTF8
 $result=& ([scriptblock]::Create($script))|ConvertFrom-Json
 $saved=Get-Content $status -Raw -Encoding UTF8|ConvertFrom-Json
 if(!(Test-Path $flag) -or !$download.WaitForExit(5000) -or $result.Status -ne 'InterventionRequired' -or $saved.StopStatus -ne 'Forced' -or $saved.Results.Count -ne 1 -or $sentinel.HasExited){throw 'Download did not cancel and escalate to only its own agent'}
 Remove-Item $flag -Force
 $scan060=Start-Process $exe -ArgumentList ('run "'+$p+'"') -PassThru
 $actual060=Get-CimInstance Win32_Process -Filter ("ProcessId="+$scan060.Id)
 Write-Host ('Isolated fixture command line = ['+$actual060.CommandLine+']')
 $mode='now';$confirmStop259=$true;$confirmMs259=15000
 $script:disabled54=$false
 $state.Stage='Создание сеанса Windows Update Agent'
 $state.ExecutorPid37=$scan060.Id
 $state.ExecutorStarted37=$scan060.StartTime.ToUniversalTime().ToString('o')
 $state|ConvertTo-Json -Depth 10|Set-Content $status -Encoding UTF8
 New-Item (Join-Path $p 'shared060.flag') -ItemType File|Out-Null
 function Get-ScheduledTask {param($TaskPath,$TaskName)
  if($TaskName -eq 'DomainConsoleCSharp-Maintenance'){
   [pscustomobject]@{State='Running';Principal=@{UserId='SYSTEM'};Actions=@([pscustomobject]@{Execute=$exe;Arguments='run "$(Arg0)"'})}
  }
 }
 $result=& ([scriptblock]::Create($script))|ConvertFrom-Json
 $saved=Get-Content $status -Raw -Encoding UTF8|ConvertFrom-Json
 if(!$scan060.WaitForExit(5000) -or $sentinel.HasExited -or $script:disabled54 -or $saved.StopStatus -ne 'Forced' -or
    !$saved.Ended -or !$saved.StageEnded -or $result.Status -ne 'InterventionRequired'){throw 'Shared dispatcher stop affected the wrong job or did not terminate'}
 'PASS one stop for a stalled search, shared task and independent executor preserved.'
 'PASS: bounded download cancellation, install protection, verified executor ownership and partial results.'
}finally{
 foreach($owned in @($process,$sentinel,$download,$scan060)|Where-Object {$_}){if(!$owned.HasExited){$owned.Kill();$null=$owned.WaitForExit(5000)};$owned.Dispose()}
 Remove-Item $fixture -Recurse -Force
}
