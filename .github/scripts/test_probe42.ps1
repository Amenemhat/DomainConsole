param([Parameter(Mandatory)]$Session,[Parameter(Mandatory)][pscredential]$Credential,[Parameter(Mandatory)][string]$Fixture)
$ErrorActionPreference='Stop'
$baseline42=@(Get-Process wsmprovhost -ErrorAction SilentlyContinue).Count
$task='DomainConsoleCSharp-Snapshot41';$path=Join-Path $env:ProgramData 'DomainConsoleCSharp\Snapshot41'
function Code($mode){[IO.File]::ReadAllText((Join-Path $Fixture ('probe42-'+$mode+'.ps1')))}
function Invoke-Probe([string]$body){Invoke-Command -Session $Session -ScriptBlock {param($text);& ([ScriptBlock]::Create($text))} -ArgumentList $body -ErrorAction Stop}
function Query($mode){Invoke-Probe (Code $mode)|ConvertFrom-Json}
$script:signals53=@{};$script:advances53=0
function Await-Result { $until=[DateTime]::UtcNow.AddSeconds(100);do{$r=Query 'Read';if($r.Run.Id -and $r.State.Id -eq $r.Run.Id -and $r.State.Phase -in @('Reboot','Activity')){$key53=$r.State.Id+'|'+$r.State.Phase;$previous53=$script:signals53[$key53];if($previous53 -and [DateTime]::Parse($r.State.UpdatedUtc) -gt [DateTime]::Parse($previous53)){$script:advances53++};$script:signals53[$key53]=$r.State.UpdatedUtc};if($r.Status -notin @('Busy','Stopping')){return $r};Start-Sleep -Seconds 2}while([DateTime]::UtcNow -lt $until);throw 'Collector did not settle' }
function Expire-Cache {$f=Join-Path $path 'result.json';if(Test-Path $f){$v=Get-Content $f -Raw|ConvertFrom-Json;$v.CollectedUtc=[DateTime]::UtcNow.AddMinutes(-2).ToString('o');$v|ConvertTo-Json -Depth 28|Set-Content $f -Encoding UTF8}}
function Admit-Next {Expire-Cache;$f=Join-Path $path 'run.json';if(Test-Path $f){$v=Get-Content $f -Raw|ConvertFrom-Json;$v.NextUtc=[DateTime]::UtcNow.AddSeconds(-1).ToString('o');$v|ConvertTo-Json -Depth 8|Set-Content $f -Encoding UTF8}}
# Parse every generated script before any execution.
foreach($f in Get-ChildItem $Fixture -Filter 'probe42-*.ps1'){$tokens=$null;$errors=$null;$null=[Management.Automation.Language.Parser]::ParseFile($f.FullName,[ref]$tokens,[ref]$errors);if($errors){throw ($f.Name+': '+($errors|Out-String))}}
& {
 $code=(Code 'Get')
 $ast=[Management.Automation.Language.Parser]::ParseInput($code,[ref]$null,[ref]$null)
 $read=$ast.Find({param($node) $node -is [Management.Automation.Language.FunctionDefinitionAst] -and $node.Name -eq 'Read-Json'},$true)
 if(!$read){throw 'Collector JSON reader fixture is missing'}
 function Get-Item {param($LiteralPath,[switch]$Force,$ErrorAction) [pscustomobject]@{Attributes=$attributesFixture;Length=12}}
 function Get-Content {param($LiteralPath,[switch]$Raw,$Encoding,$ErrorAction) '{"Opened":true}'}
 . ([scriptblock]::Create($read.Extent.Text))
 $attributesFixture=-1
 if($null -ne (Read-Json 'state.json')){throw 'An atomic replacement was treated as data'}
 $attributesFixture=[IO.FileAttributes]::ReparsePoint
 $blocked=$false
 try{$null=Read-Json 'state.json'}catch{if($_.Exception.Message -notlike 'Ссылка вместо данных сборщика*'){throw};$blocked=$true}
 if(!$blocked){throw 'A real reparse attribute was not rejected'}
}
# A fresh remote snapshot must use the existing shared SYSTEM executor.
& {
 $common='DomainConsoleCSharp-Maintenance'
 if(Get-ScheduledTask -TaskName $common -ErrorAction SilentlyContinue){throw 'Unexpected existing test dispatcher'}
 $exe=(Resolve-Path './Publish/Agent/DomainConsole.Agent.exe').Path
 $hash=(Get-FileHash $exe).Hash.ToLowerInvariant()
 $cache=Join-Path $env:ProgramData ('DomainConsoleCSharp\Agent\'+$hash)
 New-Item $cache -ItemType Directory -Force|Out-Null
 if(!(Test-Path (Join-Path $cache 'DomainConsole.Agent.exe'))){Copy-Item $exe $cache}
 $register=[IO.File]::ReadAllText((Join-Path $Fixture 'shared060.ps1')).Replace('HASH060',$hash)
 $shared=[IO.File]::ReadAllText((Join-Path $Fixture 'snapshot060.ps1'))
 try{
  & ([scriptblock]::Create($register))
  $xml=Export-ScheduledTask -TaskName $common
  $start=Invoke-Probe $shared|ConvertFrom-Json
  if($start.Status -ne 'Busy'){throw "No shared launch $($start.Status) $($start.Reason)"}
  $end=Await-Result
  if($end.Status -ne 'Ready' -or !$end.Snapshot.Complete -or !$end.Run.Dispatcher060 -or $end.Run.Id -ne $end.Snapshot.Id -or $end.Snapshot.PrincipalSid061 -ne 'S-1-5-18'){throw ('Bad remote shared snapshot '+($end|ConvertTo-Json -Depth 4))}
  if((Export-ScheduledTask -TaskName $common) -ne $xml){throw 'Task registration changed'}
  Write-Output 'PASS WinRM to existing SYSTEM dispatcher, complete WUA, matching ID'
 }finally{Unregister-ScheduledTask -TaskName $common -Confirm:$false -ErrorAction SilentlyContinue}
}
if((Query 'Recover').Status -ne 'Recovered'){throw 'Initial collector has not settled'}
if(Get-ScheduledTask $task -ErrorAction SilentlyContinue){Set-ScheduledTask -TaskName $task -Settings (New-ScheduledTaskSettingsSet -ExecutionTimeLimit ([TimeSpan]::FromSeconds(40)) -MultipleInstances IgnoreNew -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries)|Out-Null}
$first=Query 'Get';if($first.Status -ne 'Busy'){throw ('Start failed: '+($first|ConvertTo-Json -Depth 5))}
$result=Await-Result;if($result.Status -ne 'Ready' -or !$result.Snapshot.Reboot.CollectedUtc -or !$result.Snapshot.Activity.CollectedUtc -or !$result.Snapshot.Healthy){throw ('No SYSTEM snapshot: '+($result|ConvertTo-Json -Depth 6))}
if([System.Xml.XmlConvert]::ToTimeSpan((Get-ScheduledTask $task).Settings.ExecutionTimeLimit).TotalSeconds -ne 60){throw 'Legacy task was not safely migrated'}
$registered=(Get-ScheduledTaskInfo $task).LastRunTime
foreach($n in 1..12){if((Query 'Get').Status -ne 'Ready'){throw 'Cache lost'}}
$jobs=@();try{foreach($n in 1..6){$jobs+=Invoke-Command -ComputerName localhost -Credential $Credential -Authentication Negotiate -AsJob -ScriptBlock {param($text);& ([ScriptBlock]::Create($text))} -ArgumentList (Code 'Get')};$jobs|Wait-Job -Timeout 40|Out-Null;foreach($j in $jobs){if($j.State -ne 'Completed'){$detail=@($jobs|ForEach-Object {@{Id=$_.Id;State=[string]$_.State;Reason=[string]$_.JobStateInfo.Reason;Children=@($_.ChildJobs|ForEach-Object {@{State=[string]$_.State;Reason=[string]$_.JobStateInfo.Reason;Errors=@($_.Error|ForEach-Object {$_.ToString()})}})}});throw ('Concurrent request failed after 40 seconds: '+($detail|ConvertTo-Json -Depth 6 -Compress))};$r=Receive-Job $j -ErrorAction Stop|ConvertFrom-Json;if($r.Status -notin @('Ready','Busy')){throw 'Busy became persistent block'}}}finally{$jobs|Remove-Job -Force -ErrorAction SilentlyContinue}
if((Get-ScheduledTaskInfo $task).LastRunTime -ne $registered){throw 'Cache/concurrency restarted collector'}
# Failure reason, bounded cooldown, three errors then explicit recovery.
$null=Query 'Recover'
foreach($n in 1..3){Admit-Next;$start=Invoke-Probe (Code 'error')|ConvertFrom-Json;if($start.Status -ne 'Busy'){throw 'Fixture start rejected'};$r=Await-Result;if($r.Status -ne 'Ready' -or $r.Snapshot.Complete -or $r.Snapshot.Error -notlike '*FIXTURE_REBOOT_ERROR42*' -or !$r.Snapshot.Activity.CollectedUtc){throw ('Partial result/reason lost at attempt '+$n+': '+($r|ConvertTo-Json -Depth 12 -Compress))};Expire-Cache;$state=Query 'error';$expected=if($n -lt 3){'Cooldown'}else{'Blocked'};if($state.Status -ne $expected){throw "Expected $expected, got $($state.Status)"};$last=(Get-ScheduledTaskInfo $task).LastRunTime;foreach($repeat in 1..4){$null=Query 'error'};if((Get-ScheduledTaskInfo $task).LastRunTime -ne $last){throw 'Cooldown restarted collector'}}
# A genuinely changed package can migrate after three failures, once. The same failed package above stays blocked.
if((Query 'Get').Status -ne 'Busy'){throw 'New collector package remained blocked by old failures'}
if((Await-Result).Status -ne 'Ready'){throw 'Migrated collector failed to return a snapshot'}
# A fresh remote snapshot must use the existing shared SYSTEM executor.
& {
 $common='DomainConsoleCSharp-Maintenance'
 if(Get-ScheduledTask -TaskName $common -ErrorAction SilentlyContinue){throw 'Unexpected existing test dispatcher'}
 $exe=(Resolve-Path './Publish/Agent/DomainConsole.Agent.exe').Path
 $hash=(Get-FileHash $exe).Hash.ToLowerInvariant()
 $cache=Join-Path $env:ProgramData ('DomainConsoleCSharp\Agent\'+$hash)
 New-Item $cache -ItemType Directory -Force|Out-Null
 if(!(Test-Path (Join-Path $cache 'DomainConsole.Agent.exe'))){Copy-Item $exe $cache}
 $register=[IO.File]::ReadAllText((Join-Path $Fixture 'shared060.ps1')).Replace('HASH060',$hash)
 $shared=[IO.File]::ReadAllText((Join-Path $Fixture 'snapshot060.ps1'))
 try{
  & ([scriptblock]::Create($register))
  $xml=Export-ScheduledTask -TaskName $common
  $start=Invoke-Probe $shared|ConvertFrom-Json
  if($start.Status -ne 'Busy'){throw "No shared launch $($start.Status) $($start.Reason)"}
  $end=Await-Result
  if($end.Status -ne 'Ready' -or !$end.Snapshot.Complete -or !$end.Run.Dispatcher060 -or $end.Run.Id -ne $end.Snapshot.Id -or $end.Snapshot.PrincipalSid061 -ne 'S-1-5-18'){throw ('Bad remote shared snapshot '+($end|ConvertTo-Json -Depth 4))}
  if((Export-ScheduledTask -TaskName $common) -ne $xml){throw 'Task registration changed'}
  Write-Output 'PASS WinRM to existing SYSTEM dispatcher, complete WUA, matching ID'
 }finally{Unregister-ScheduledTask -TaskName $common -Confirm:$false -ErrorAction SilentlyContinue}
}
if((Query 'Recover').Status -ne 'Recovered'){throw 'Verified recovery failed'}
# Non-cooperating read worker is bounded, its sibling result retained.
Admit-Next;$script:advances53=0;$script:signals53=@{};$null=Invoke-Probe (Code 'slow')
$beforeManual=Query 'Read'
if($beforeManual.Status -ne 'Busy' -or !$beforeManual.Run.Id){throw 'Manual-priority fixture did not hold the collector'}
$manualResult=Invoke-Probe ([IO.File]::ReadAllText((Join-Path $Fixture 'live-updates.ps1')))|ConvertFrom-Json
if(!$manualResult.CollectedUtc){throw 'Direct WinRM activity read did not complete with the collector busy'}
$afterManual=Query 'Read'
if($afterManual.Run.Id -ne $beforeManual.Run.Id){throw 'Manual activity read started a second collector'}
Write-Output 'PASS direct WinRM activity read with a blocked collector and no duplicate run.'
$r=Await-Result;if($script:advances53 -lt 1){throw 'Collector heartbeat did not advance while waiting for an unresponsive worker'};if($r.Status -ne 'Ready' -or $r.Snapshot.Complete -or !$r.Snapshot.Reboot.CollectedUtc){throw 'Hung optional source destroyed reboot result'}
$left=@(Get-CimInstance Win32_Process -Filter "Name='powershell.exe'"|Where-Object {$_.CommandLine -like ('*'+$path+'\Activity.ps1*')});if($left.Count){throw 'Read worker survived supervision'}
$null=Query 'Recover';Admit-Next
# Start without any waiting console. Task Scheduler must stop the supervisor.
$null=Invoke-Probe (Code 'autonomous');Start-Sleep -Seconds 64
if((Get-ScheduledTask $task).State -in @('Running','Queued')){throw 'Autonomous timeout failed'}
$r=Query 'Read';if($r.Run.Id -and $r.State.Id -eq $r.Run.Id -and $r.State.Phase -in @('Reboot','Activity')){$key53=$r.State.Id+'|'+$r.State.Phase;$previous53=$script:signals53[$key53];if($previous53 -and [DateTime]::Parse($r.State.UpdatedUtc) -gt [DateTime]::Parse($previous53)){$script:advances53++};$script:signals53[$key53]=$r.State.UpdatedUtc};if($r.Status -ne 'Cooldown'){throw 'Unknown result blindly restarted'}
$null=Query 'Recover';Admit-Next;$null=Query 'Get';if((Await-Result).Status -ne 'Ready'){throw 'Recovery did not collect'}
# Existing legacy ownership/cleanup fixture remains exercised separately below.
# Legacy cleanup: absent directory, foreign task, fresh task and running task.
$created=@();$preview=[IO.File]::ReadAllText((Join-Path $Fixture 'probe-clean-preview41.ps1'));$apply=[IO.File]::ReadAllText((Join-Path $Fixture 'probe-clean-apply41.ps1'))
$exe=Join-Path $env:windir 'System32\WindowsPowerShell\v1.0\powershell.exe'
function New-Fixture([string]$Body,[bool]$Old,[bool]$Foreign=$false){
 $name='DomainConsoleCSharp-Probe-'+[Guid]::NewGuid().ToString();$script:created+=$name
 $arguments=if($Foreign){'-NoProfile -Command exit'}else{'-NoProfile -NonInteractive -EncodedCommand '+[Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes($Body))}
 $action=New-ScheduledTaskAction -Execute $exe -Argument $arguments
 $settings=New-ScheduledTaskSettingsSet -ExecutionTimeLimit ([TimeSpan]::FromSeconds(30))
 $principal=New-ScheduledTaskPrincipal -UserId SYSTEM -LogonType ServiceAccount -RunLevel Highest
 Register-ScheduledTask -TaskName $name -Action $action -Settings $settings -Principal $principal|Out-Null
 [xml]$xml=Export-ScheduledTask $name
 $date=$xml.Task.RegistrationInfo.SelectSingleNode('*[local-name()="Date"]');if(!$date){$date=$xml.CreateElement('Date',$xml.DocumentElement.NamespaceURI);$null=$xml.Task.RegistrationInfo.AppendChild($date)};$date.InnerText=[DateTime]::UtcNow.AddMinutes($(if($Old){-20}else{0})).ToString('o')
 Unregister-ScheduledTask $name -Confirm:$false
 Register-ScheduledTask -TaskName $name -Xml $xml.OuterXml|Out-Null
 return $name
}
try{
 $old=New-Fixture 'exit 0' $true;$fresh=New-Fixture 'exit 0' $false;$foreign=New-Fixture 'exit 0' $true $true;$running=New-Fixture 'Start-Sleep 25' $true
 Start-ScheduledTask $running;Start-Sleep -Seconds 1
 $before=Invoke-Probe $preview|ConvertFrom-Json
 if(!($before.Rows|Where-Object {$_.Task -eq $old -and $_.Result -eq 'Можно удалить'})){throw 'Orphan without directory not identified'}
 if(!(Get-ScheduledTask $old -ErrorAction SilentlyContinue)){throw 'Preview changed tasks'}
 $result=Invoke-Probe $apply|ConvertFrom-Json
 if(Get-ScheduledTask $old -ErrorAction SilentlyContinue){throw 'Confirmed orphan was not removed'}
 foreach($keep in @($fresh,$foreign,$running)){if(!(Get-ScheduledTask $keep -ErrorAction SilentlyContinue)){throw 'Fresh, foreign or running task removed'}}
 if(!(Get-ScheduledTask 'DomainConsoleCSharp-Maintenance' -ErrorAction SilentlyContinue)){throw 'Maintenance removed'}
}finally{foreach($name in $created){Stop-ScheduledTask $name -ErrorAction SilentlyContinue;Unregister-ScheduledTask $name -Confirm:$false -ErrorAction SilentlyContinue}}
$until42=[DateTime]::UtcNow.AddSeconds(70)
while(@(Get-Process wsmprovhost -ErrorAction SilentlyContinue).Count -gt $baseline42 -and [DateTime]::UtcNow -lt $until42){Start-Sleep -Seconds 1}
$finalHosts42=@(Get-Process wsmprovhost -ErrorAction SilentlyContinue).Count
if($finalHosts42 -gt $baseline42){throw 'WinRM processes did not return to baseline'}
$collectorCount42=@(Get-ScheduledTask -TaskName $task -ErrorAction Stop).Count
if($collectorCount42 -ne 1){throw 'Expected exactly one fixed collector task'}
[pscustomobject]@{ConcurrentReaders=6;CachedSequentialReads=12;WinRMHostsBefore=$baseline42;WinRMHostsAfter=$finalHosts42;CollectorTasksAfter=$collectorCount42;HungActivityWorkersAfter=$left.Count;AutonomousDeadlineSeconds=60;HeartbeatAdvances53=$script:advances53}|ConvertTo-Json -Compress|Write-Output
Write-Output 'Probe42: real SYSTEM single-flight/cache, six WinRM readers, partial failures, cooldown/circuit breaker, non-cooperating worker termination, autonomous scheduler deadline, verified recovery and legacy cleanup passed.'
