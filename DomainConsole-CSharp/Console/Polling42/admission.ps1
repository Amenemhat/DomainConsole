$ErrorActionPreference='Stop';$ProgressPreference='SilentlyContinue'
$mode='@@MODE@@'
$internalRepair=@@INTERNAL_REPAIR@@
$package=@@PACKAGE@@
$disabled=Join-Path $env:ProgramData 'DomainConsoleCSharp\collector-disabled43.json'
$path=Join-Path $env:ProgramData 'DomainConsoleCSharp\Snapshot41'
foreach($check in @((Split-Path $path),$path)){if((Test-Path -LiteralPath $check) -and ((Get-Item -LiteralPath $check -Force).Attributes -band [IO.FileAttributes]::ReparsePoint)){throw 'Ссылка вместо каталога сборщика; запуск запрещён'}}
if($mode -ne 'Inspect' -and (Test-Path -LiteralPath (Join-Path (Split-Path $path) 'agent-disabled063.flag'))){
 @{Status='Disabled';Reason='Агент удалён вручную. Откройте Диагностика и восстановление → Агент SYSTEM.';RetrySeconds=3600}|ConvertTo-Json -Compress
 return
}
if($mode -ne 'Inspect'){
New-Item -Path $path -ItemType Directory -Force|Out-Null
$acl=New-Object Security.AccessControl.DirectorySecurity
$acl.SetAccessRuleProtection($true,$false)
foreach($sid in @('S-1-5-18','S-1-5-32-544')){$acl.AddAccessRule((New-Object Security.AccessControl.FileSystemAccessRule((New-Object Security.Principal.SecurityIdentifier($sid)),'FullControl','ContainerInherit,ObjectInherit','None','Allow')))}
Set-Acl -LiteralPath $path -AclObject $acl
}
function Read-Json($name){
 $f=Join-Path $path $name
 try{$file=Get-Item -LiteralPath $f -Force -ErrorAction Stop}catch [System.Management.Automation.ItemNotFoundException]{return $null}
 $attributes=$file.Attributes
 # FileSystemInfo can return -1 if the collector replaced this file between lookup and inspection.
 if([int]$attributes -eq -1){return $null}
 if($attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Ссылка вместо данных сборщика'}
 if($file.Length -gt 1048576){throw 'Снимок служебного опроса превышает 1 МБ'}
 try{return Get-Content -LiteralPath $f -Raw -Encoding UTF8|ConvertFrom-Json -ErrorAction Stop}catch{return $null}
}
function Reply($status,$reason,$seconds,$snapshot=$null){
 $currentState=Read-Json 'state.json'
 $reply=@{ConnectMs255=$connectMs255;Status=$status;Reason=$reason;RetrySeconds=$seconds;Snapshot=$snapshot;Run=$run;State=$currentState}
 if($status -eq 'Busy' -and $mode -eq 'Read' -and $run.Id -and $currentState.Id -eq $run.Id -and $currentState.Phase -eq 'Activity'){
  $partial=Read-Json 'Reboot.json'
  if($partial -and $partial.CollectedUtc){$reply.PartialReboot255=$partial}
 }
 if($status -eq 'Busy' -and $mode -eq 'Read' -and $run.Id -and $currentState.Id -eq $run.Id -and $currentState.Phase -eq 'Reboot'){
  $early611=Read-Json 'Activity.json'
  if($early611 -and $early611.CollectedUtc -and ([datetime]$early611.CollectedUtc).ToUniversalTime() -ge ([datetime]$run.StartedUtc).ToUniversalTime()){$reply.PartialBits611=$early611}
 }
 $reply|ConvertTo-Json -Depth 28 -Compress
}
function Is-LockContention($exception){($exception.GetBaseException().HResult -band 0xffff) -in @(32,33)}
function Save-Run{$run|ConvertTo-Json -Depth 6 -Compress|Set-Content -LiteralPath (Join-Path $path 'run.tmp') -Encoding UTF8;Move-Item -LiteralPath (Join-Path $path 'run.tmp') -Destination (Join-Path $path 'run.json') -Force}
$repairGate=$null;$lock=$null;$run=$null
try{
 if($mode -ne 'Inspect' -and !$internalRepair){
  $repairPath=Join-Path (Split-Path $path) 'repair48.lock'
  if((Test-Path -LiteralPath $repairPath) -and ((Get-Item -LiteralPath $repairPath -Force).Attributes -band [IO.FileAttributes]::ReparsePoint)){throw 'Ссылка вместо файла координации восстановления'}
  try{$repairGate=[IO.File]::Open($repairPath,[IO.FileMode]::OpenOrCreate,[IO.FileAccess]::ReadWrite,[IO.FileShare]::None)}
  catch{if(!(Is-LockContention $_.Exception)){throw ('Не удалось открыть координацию сборщика: '+$_.Exception.GetBaseException().Message)};Reply 'Busy' 'Клиентский сборщик уже координируется другой командой' 10;return}
 }
 if($mode -ne 'Inspect'){
  try{$lock=[IO.File]::Open((Join-Path $path 'admission.lock'),[IO.FileMode]::OpenOrCreate,[IO.FileAccess]::ReadWrite,[IO.FileShare]::None)}
  catch{if(!(Is-LockContention $_.Exception)){throw ('Не удалось открыть допуск сборщика: '+$_.Exception.GetBaseException().Message)};Reply $(if($internalRepair){'LockPending'}else{'Busy'}) 'Проверку уже координирует другая консоль' 10;return}
 }
 foreach($file in @(Get-ChildItem -LiteralPath $path -Force -ErrorAction SilentlyContinue)){
  $attributes=$file.Attributes
  if([int]$attributes -ne -1 -and ($attributes -band [IO.FileAttributes]::ReparsePoint)){throw 'Ссылка внутри каталога сборщика; запуск запрещён'}
 }
 $name='DomainConsoleCSharp-Snapshot41';$exe=Join-Path $env:windir 'System32\WindowsPowerShell\v1.0\powershell.exe';$script=Join-Path $path 'collect.ps1'
 $arguments='-NoLogo -NoProfile -NonInteractive -ExecutionPolicy Bypass -File "'+$script+'"'
 $task=Get-ScheduledTask -TaskName $name -TaskPath '\' -ErrorAction SilentlyContinue
 $differences=@();$seconds=0
 if($task){
  try{$seconds=[System.Xml.XmlConvert]::ToTimeSpan($task.Settings.ExecutionTimeLimit).TotalSeconds}catch{$differences+='ExecutionTimeLimit: некорректный формат'}
  $sid=[string]$task.Principal.UserId
  try{if($sid -ne 'S-1-5-18'){$sid=(New-Object Security.Principal.NTAccount($sid)).Translate([Security.Principal.SecurityIdentifier]).Value}}catch{$sid='unknown:'+ $sid}
  if(@($task.Actions).Count -ne 1){$differences+='Actions: ожидалось 1'}
  if($task.Actions[0].Execute -ne $exe){$differences+=('Execute: '+$task.Actions[0].Execute)}
  if($task.Actions[0].Arguments -ne $arguments){$differences+=('Arguments: '+$task.Actions[0].Arguments)}
  if($sid -ne 'S-1-5-18'){$differences+=('Principal SID: '+$sid)}
  if($task.Settings.MultipleInstances -ne 'IgnoreNew'){$differences+=('MultipleInstances: '+$task.Settings.MultipleInstances)}
  if($seconds -notin @(40,60)){$differences+=('ExecutionTimeLimit: '+$seconds)}
 }
 $installed=Read-Json 'package43.json'
 if($mode -eq 'Inspect'){@{Status='Inspected';Reason=$(if($differences.Count){'Конфигурация отличается: '+($differences -join '; ')}elseif(!$task){'Задача сборщика не установлена'}else{'Конфигурация задачи проверена'});TaskPresent=[bool]$task;ExpectedTask=@{Actions=1;Execute=$exe;Arguments=$arguments;PrincipalSid='S-1-5-18';MultipleInstances='IgnoreNew';ExecutionTimeLimitSeconds=60;CompatibleLegacyLimitSeconds=40};ActualTask=$(if($task){@{Actions=@($task.Actions).Count;Execute=[string]$task.Actions[0].Execute;Arguments=[string]$task.Actions[0].Arguments;Principal=[string]$task.Principal.UserId;PrincipalSid=$sid;MultipleInstances=[string]$task.Settings.MultipleInstances;ExecutionTimeLimitSeconds=$seconds}}else{$null});Expected=$package;Installed=$installed;Differences=@($differences);Disabled=(Test-Path -LiteralPath $disabled);TaskState=[string]$task.State;State=(Read-Json 'state.json');Run=(Read-Json 'run.json')}|ConvertTo-Json -Depth 12 -Compress;return}
 if(Test-Path -LiteralPath $disabled){Reply 'Disabled' 'Сборщик удалён или отключён; включите его явно в настройках' 0;return}
 if($installed -and ([int]$installed.Protocol -ne 1)){Reply 'Blocked' 'На клиенте несовместимый протокол сборщика, требуется восстановление' 0;return}
 if($differences.Count){Reply 'Blocked' ('Конфигурация задачи отличается; запуск не выполнен: '+($differences -join '; ')) 0;return}
 $run=Read-Json 'run.json';$snapshot=Read-Json 'result.json';$state=Read-Json 'state.json'
 $running=$task -and $task.State -in @('Running','Queued')
 if($running){
  $started=if($run){[DateTime]::Parse($run.StartedUtc).ToUniversalTime()}else{(Get-ScheduledTaskInfo -InputObject $task).LastRunTime.ToUniversalTime()}
  $age=([DateTime]::UtcNow-$started).TotalSeconds
  if($mode -in @('Stop','Reset') -or $age -ge 45){[IO.File]::WriteAllText((Join-Path $path 'cancel.flag'),'cancel')}
  # A command to stop is not proof of stop. Hold admission while rechecking.
  if($age -ge 65){Stop-ScheduledTask -InputObject $task -ErrorAction Stop;Reply 'Stopping' 'Превышен предел сборщика; проверяется остановка' 10;return}
  Reply $(if($mode -in @('Stop','Reset')){'Stopping'}else{'Busy'}) $(if($mode -in @('Stop','Reset')){'Запрошено штатное завершение сборщика'}elseif($age -ge 20){'Сборщик отвечает дольше обычного'}else{'Сборщик выполняется'}) 10;return
 }
 if($run.Dispatcher060 -and !$run.Accounted -and (!$snapshot -or $snapshot.Id -ne $run.Id)){
  $age060=([DateTime]::UtcNow-[DateTime]::Parse($run.StartedUtc).ToUniversalTime()).TotalSeconds
  if($mode -in @('Stop','Reset')){[IO.File]::WriteAllText((Join-Path $path 'cancel.flag'),'cancel')}
  if($age060 -lt 62){Reply 'Busy' 'Ожидается результат общего исполнителя' 10;return}
 }
 # OS task state alone is insufficient: a previous worker must also be gone.
 $execution=$null
 try{$execution=[IO.File]::Open((Join-Path $path 'execution.lock'),[IO.FileMode]::OpenOrCreate,[IO.FileAccess]::ReadWrite,[IO.FileShare]::None)}
 catch{if(!(Is-LockContention $_.Exception)){throw ('Не удалось открыть блокировку исполнения сборщика: '+$_.Exception.GetBaseException().Message)};Reply $(if($internalRepair){'LockPending'}else{'Unknown'}) 'Предыдущий исполнитель ещё удерживает блокировку; новый не запущен' 120;return}
 try{
  $workers=@(Get-CimInstance Win32_Process -Filter "Name='powershell.exe'" -ErrorAction Stop|Where-Object {$_.CommandLine -and ($_.CommandLine.IndexOf($script,[StringComparison]::OrdinalIgnoreCase) -ge 0 -or $_.CommandLine.IndexOf((Join-Path $path 'Reboot.ps1'),[StringComparison]::OrdinalIgnoreCase) -ge 0 -or $_.CommandLine.IndexOf((Join-Path $path 'Activity.ps1'),[StringComparison]::OrdinalIgnoreCase) -ge 0)})
  if($workers.Count){Reply 'Unknown' 'Процесс предыдущего сборщика ещё существует; требуется сверка' 120;return}
  if($mode -eq 'Inspect'){Reply 'Inspected' $(if($run){[string]$run.Error}else{'Сборщик не запускался этой версией'}) 0 $snapshot;return}
  if($mode -eq 'Stop'){Reply 'Stopped' 'Остановка служебного сборщика подтверждена' 120 $snapshot;return}
  if($mode -eq 'Reset'){if(!$run){$run=@{Id='';StartedUtc=[DateTime]::UtcNow.ToString('o');Failures=0;NextUtc='';Error='';Accounted=$true;Version=[int]$package.Version}};if($run){$run.Failures=0;$run.NextUtc=[DateTime]::UtcNow.AddSeconds(120).ToString('o');$run.Error='Предыдущий сборщик остановлен; повторная проверка после паузы';$run.Accounted=$true;Save-Run};Remove-Item -LiteralPath (Join-Path $path 'result.json') -Force -ErrorAction SilentlyContinue;Reply 'Cooldown' 'Остановка сборщика подтверждена; повторная проверка через 2 минуты' 120;return}
  if($mode -eq 'Recover'){
   if($run){$run.Failures=0;$run.NextUtc='';$run.Error='';$run.Accounted=$true;Save-Run}
   Remove-Item -LiteralPath (Join-Path $path 'blocked.flag'),(Join-Path $path 'result.json') -Force -ErrorAction SilentlyContinue
   Reply 'Recovered' 'Предыдущий исполнитель завершён; следующий опрос разрешён' 0;return
  }
  if($run -and !$run.Accounted -and (!$snapshot -or $snapshot.Id -ne $run.Id) -and ([DateTime]::UtcNow-[DateTime]::Parse($run.StartedUtc).ToUniversalTime()).TotalSeconds -lt 10){Reply 'Busy' 'Планировщик запускает сборщик' 10;return}
  if($run -and !$run.Accounted){
   if($snapshot -and $snapshot.Id -eq $run.Id -and $snapshot.Healthy){$run.Failures=0;$run.NextUtc='';$run.Error=''}
   else{
    $run.Failures=[int]$run.Failures+1;$reason=if($snapshot -and $snapshot.Id -eq $run.Id){[string]$snapshot.Error}else{'Сборщик завершился без результата (возможен предельный тайм-аут)'}
    $err=Join-Path $path 'error.txt';if(Test-Path -LiteralPath $err){$reason+='; '+[string](Get-Content -LiteralPath $err -Encoding UTF8 -TotalCount 8)}
    $run.Error=$reason;$delay=if($run.Failures -eq 1){@@BACK1@@}elseif($run.Failures -eq 2){@@BACK2@@}else{@@BACK3@@};$run.NextUtc=[DateTime]::UtcNow.AddSeconds($delay).ToString('o')
   }
   $run.Accounted=$true;Save-Run
  }
  $upgrade=(!$installed -or $installed.Collector -ne $package.Collector -or $installed.Reboot -ne $package.Reboot -or $installed.Activity -ne $package.Activity)
  foreach($part in @(@('collect.ps1','Collector'),@('Reboot.ps1','Reboot'),@('Activity.ps1','Activity'))){$file=Join-Path $path $part[0];if(!(Test-Path -LiteralPath $file)){$upgrade=$true;continue};if((Get-Item -LiteralPath $file -Force).Attributes -band [IO.FileAttributes]::ReparsePoint){Reply 'Blocked' 'Ссылка вместо файла сборщика; автоматическая замена запрещена' 0;return};$bytes=[Text.Encoding]::UTF8.GetBytes([IO.File]::ReadAllText($file));$sha=[Security.Cryptography.SHA256]::Create();try{$hash=([BitConverter]::ToString($sha.ComputeHash($bytes))).Replace('-','').ToLowerInvariant()}finally{$sha.Dispose()};if($hash -ne [string]$package.($part[1])){$upgrade=$true}}
  if(($mode -eq 'Read' -or !$upgrade) -and $snapshot -and $run -and $snapshot.Id -eq $run.Id){$at=[DateTime]::Parse($snapshot.CollectedUtc).ToUniversalTime();if(([DateTime]::UtcNow-$at).TotalSeconds -ge 0 -and ([DateTime]::UtcNow-$at).TotalSeconds -lt @@CACHE@@){Reply 'Ready' '' 0 $snapshot;return}}
  # A new verified package gets one bounded migration, never a repeated retry of the same failed package.
  if($upgrade -and $mode -eq 'Get' -and $run){$run.Failures=0;$run.NextUtc='';$run.Error='';Save-Run}
  if($run -and [int]$run.Failures -ge @@FAILURES@@){Reply 'Blocked' ('Сбои сборщика подряд (@@FAILURES@@): '+$run.Error) 0;return}
  if($run -and $run.NextUtc){$left=([DateTime]::Parse($run.NextUtc).ToUniversalTime()-[DateTime]::UtcNow).TotalSeconds;if($left -gt 0){Reply 'Cooldown' $run.Error ([int][Math]::Ceiling($left));return}}
  if($mode -eq 'Read'){Reply 'Idle' 'Предыдущий запуск завершён; новый не создавался' 0;return}
  # No live instance, protected admission and execution gates held: safe migration.
  if($upgrade){
  [IO.File]::WriteAllText($script,@@COLLECTOR@@,(New-Object Text.UTF8Encoding($true)))
  [IO.File]::WriteAllText((Join-Path $path 'Reboot.ps1'),@@REBOOT@@,(New-Object Text.UTF8Encoding($true)))
  [IO.File]::WriteAllText((Join-Path $path 'Activity.ps1'),@@ACTIVITY@@,(New-Object Text.UTF8Encoding($true)))
  }
  foreach($file in @('result.json','state.json','cancel.flag','error.txt','Reboot.json','Activity.json','Reboot.error','Activity.error','Reboot.cancel','Activity.cancel','blocked.flag')){Remove-Item -LiteralPath (Join-Path $path $file) -Force -ErrorAction SilentlyContinue}
  if($run){$history=@(Read-Json 'history.json')|Where-Object {$_};$history=@($history|Select-Object -Last 15)+@($run);ConvertTo-Json -InputObject @($history) -Depth 8 -Compress|Set-Content -LiteralPath (Join-Path $path 'history.json') -Encoding UTF8}
  $failures=if($run){[int]$run.Failures}else{0}
  $run=@{Id=[Guid]::NewGuid().ToString();StartedUtc=[DateTime]::UtcNow.ToString('o');Failures=$failures;NextUtc='';Error='';Accounted=$false;Version=[int]$package.Version};Save-Run
  $package|ConvertTo-Json -Depth 6 -Compress|Set-Content -LiteralPath (Join-Path $path 'package43.tmp') -Encoding UTF8
  Move-Item -LiteralPath (Join-Path $path 'package43.tmp') -Destination (Join-Path $path 'package43.json') -Force
  if(!$task -or $seconds -ne 60){$action=New-ScheduledTaskAction -Execute $exe -Argument $arguments;$principal=New-ScheduledTaskPrincipal -UserId 'S-1-5-18' -LogonType ServiceAccount -RunLevel Highest;$settings=New-ScheduledTaskSettingsSet -ExecutionTimeLimit ([TimeSpan]::FromSeconds(60)) -MultipleInstances IgnoreNew -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries;Register-ScheduledTask -TaskName $name -TaskPath '\' -Action $action -Principal $principal -Settings $settings -Description 'DomainConsole bounded read-only supervisor 47; no update actions' -Force|Out-Null}
  Start-ScheduledTask -TaskName $name -TaskPath '\'
  Reply 'Busy' 'Сборщик запущен; ожидается результат' 10
 }finally{if($execution){$execution.Dispose()}}
}finally{if($lock){$lock.Dispose()};if($repairGate){$repairGate.Dispose()}}

