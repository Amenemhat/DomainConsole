# Scoped reconciliation. A heartbeat is not evidence that the transfer advanced.
$ErrorActionPreference='Stop'
$root=Join-Path $env:ProgramData 'DomainConsoleCSharp'
$file=Join-Path $root 'control37.json'
$p=Join-Path $root $id
$status=Join-Path $p 'status.json'
$jobFile=Join-Path $p 'job.json'
function Reply237($kind,$message,$wait=0){
 @{Kind=$kind;Message=$message;Wait=$wait;PreviousPlan=[string]$previous068;Empty=($kind -eq 'Released' -and !$c.JobIds.Count -and !$c.PlanId)}|ConvertTo-Json -Compress
}
function Read237($path){
 if((Get-Item -LiteralPath $path -Force).Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Обнаружена ссылка вместо записи задания'}
 Read-DcText061 $path|ConvertFrom-Json -ErrorAction Stop
}
function Write237($path,$value){
 $tmp=$path+'.'+[guid]::NewGuid()+'.tmp'
 try{
  [IO.File]::WriteAllText($tmp,($value|ConvertTo-Json -Depth 90 -Compress),[Text.UTF8Encoding]::new($false))
  $null=Read237 $tmp
  if(Test-Path -LiteralPath $path){[IO.File]::Replace($tmp,$path,($path+'.'+[guid]::NewGuid()+'.bak'))}
  else{[IO.File]::Move($tmp,$path)}
 }finally{if(Test-Path -LiteralPath $tmp){Remove-Item -LiteralPath $tmp -Force}}
}
function Agents237 {
 Get-CimInstance Win32_Process -Filter "Name='DomainConsole.Agent.exe'" -ErrorAction Stop |
  Where-Object{!$_.CommandLine -or $_.CommandLine.IndexOf($id,[StringComparison]::OrdinalIgnoreCase) -ge 0}
}
function TimedOut237($s) {
 $s -and !$s.Ended -and $s.Status -eq 'InterventionRequired' -and $s.HasUpdateSteps -and
 $s.Error -like 'Ожидание передачи BITS завершено*' -and
 $s.WaitPhase207 -notin @(2,'Install') -and $s.Stage -like 'Скачивание*BITS*' -and $s.Step -ge 1 -and $s.Step -le @($job.Steps).Count -and
 $job.Steps[$s.Step-1].Kind -in @('UpdateScan','Updates') -and !$s.ServiceRecoveryError47 -and
 $s.RestoreStatus -notin @('Pending','Running','InterventionRequired') -and
 $s.DiagnosticStatus -notin @('Running','Pending','LegacyRunning') -and
 $s.StopStatus -notin @('Unconfirmed230','AbortRequested','ForceRequired') -and !$s.RebootRequired
}
$guard=[Threading.Mutex]::new($false,'Global\DomainConsoleCSharp.Coordination37')
$held=$false
try{
 try{$held=$guard.WaitOne(10000)}catch [Threading.AbandonedMutexException]{$held=$true}
 if(!$held){throw 'Координатор занят'}
 if(!(Test-Path -LiteralPath $file)){Reply237 'Gone' 'Запись уже освобождена';return}
 foreach($path in @($root,$p)){
  if(!(Test-Path -LiteralPath $path)){Reply237 'Held' 'Каталог задания отсутствует';return}
  if((Get-Item -LiteralPath $path -Force).Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Каталог является ссылкой'}
 }
 $c=Read237 $file
 $previous068=$c.PlanId
 if($c.Protocol -ne 1){throw 'Неизвестный протокол управления'}
 if($id -notin @($c.JobIds)){Reply237 'Gone' 'Задание уже не удерживает клиент';return}
 if(!(Test-Path -LiteralPath $jobFile)){Reply237 'Held' 'Файл задания отсутствует';return}
 $job=Read237 $jobFile
 if(!$owner -or $c.OwnerId -ne $owner -or $job.ConsoleId37 -ne $owner -or $job.Id -ne $id -or
    ([string]$c.PlanId -ne [string]$job.PlanId37)){Reply237 'Held' 'Другой владелец или план';return}
 $s=$null
 if(Test-Path -LiteralPath $status){$s=Read237 $status;if($s.Id -ne $id){throw 'Изменилось задание'}}
 $name='DomainConsoleCSharp-'+$id
 function Read-Task063 {
  try{Get-ScheduledTask -TaskPath '\' -TaskName $name -ErrorAction Stop}
  catch{if($_.CategoryInfo.Category -ne 'ObjectNotFound'){throw}}
 }
 $tasks=@(Read-Task063|Where-Object{$_.TaskName -eq $name})
 $agents=@(Agents237)
 $interrupted=$false
 if(!$s){
  # Never infer non-delivery from elapsed time alone. Deployment holds delivery.lock
  # through registration and the Start-ScheduledTask call.
  $lock=Join-Path $p 'delivery.lock'
  if(!(Test-Path -LiteralPath $lock) -or $agents.Count){
   Reply237 'Held' 'Нет результата. Запуск ещё не исключён';return
  }
  $lease=[IO.File]::Open($lock,'Open','ReadWrite','None')
  try{
   if($tasks.Count -eq 1 -and $manualRepair){
    $task=$tasks[0]
    $info=Get-ScheduledTaskInfo -InputObject $task -ErrorAction Stop
    if($task.State -notin @('Ready','Disabled') -or $task.Triggers -or $info.LastTaskResult -ne 267011 -or
       @($task.Actions).Count -ne 1 -or $task.Actions[0].Execute -ne $c.AgentPath37 -or $task.Actions[0].Arguments -ne ('run "'+$p+'"')){
     Reply237 'Held' 'Запуск запрошен. Планировщик не исключает выполнение';return
    }
    Disable-ScheduledTask -InputObject $task -ErrorAction Stop|Out-Null
    $check=Get-ScheduledTask -TaskPath '\' -TaskName $name -ErrorAction Stop
    if($check.State -ne 'Disabled' -or (Get-ScheduledTaskInfo -InputObject $check).LastTaskResult -ne 267011 -or
       (Test-Path -LiteralPath $status) -or @(Agents237).Count){Reply237 'Held' 'Обнаружен поздний запуск';return}
   }elseif($tasks.Count -or (Test-Path -LiteralPath $status) -or (Test-Path -LiteralPath (Join-Path $p 'submitted.flag'))){
    Reply237 'Held' 'Регистрация задания уже началась';return
   }
   $stamp=[datetime]::UtcNow.ToString('o')
   $s=@{Id=$id;Status='Failed';Stage='Передача не завершена';Ended=$stamp;Updated=$stamp;Error='Регистрация прервана до запуска';Results=@()}
   Write237 $status $s
  }finally{$lease.Dispose()}
 }elseif(TimedOut237 $s){
  if($agents.Count){
   $shared060=$false
   if(!$tasks.Count -and (Test-Path -LiteralPath (Join-Path $p 'shared060.flag'))){
    $tasks=@(Get-ScheduledTask -TaskPath '\' -TaskName 'DomainConsoleCSharp-Maintenance' -ErrorAction Stop)
    $shared060=$true
    if($tasks.Count -ne 1){Reply237 'Held' 'Общая задача не найдена';return}
    try{$system061=Test-DcSystem061 $tasks[0].Principal.UserId}catch{Reply237 'Held' $_.Exception.Message;return}
    if(!$system061){Reply237 'Held' 'Владелец общей задачи не SYSTEM';return}
    if(
       $tasks[0].Actions[0].Arguments -ne 'run "$(Arg0)"' -or
       $agents[0].CommandLine -notmatch ('\s+run\s+(?:"'+[regex]::Escape($p)+'"|'+[regex]::Escape($p)+')\s*$')){Reply237 'Held' 'Общий исполнитель не подтверждён';return}
   }
   if($agents.Count -ne 1 -or $tasks.Count -ne 1){Reply237 'Held' 'Нет точного соответствия задания и процесса';return}
   $t=$tasks[0];$a=$agents[0]
   if(@($t.Actions).Count -ne 1 -or (!$shared060 -and $t.Actions[0].Arguments -ne ('run "'+$p+'"')) -or
      !$a.CommandLine -or $a.ProcessId -ne $s.ExecutorPid37 -or $a.ExecutablePath -ne $t.Actions[0].Execute -or
      $a.ExecutablePath -ne $c.AgentPath37 -or !$s.ExecutorStarted37){Reply237 'Held' 'Принадлежность агента не подтверждена';return}
   $ex=Get-Process -Id $a.ProcessId -ErrorAction Stop
   $null=$ex.Handle
   if($ex.ProcessName -ne 'DomainConsole.Agent' -or $ex.Path -ne $a.ExecutablePath -or
      $ex.StartTime.ToUniversalTime().Ticks -ne ([datetimeoffset]$s.ExecutorStarted37).UtcTicks){throw 'Изменился процесс агента'}
   $marker=Join-Path $p 'observer-stop237.json'
   if(Test-Path -LiteralPath $marker){
    $first=Read237 $marker
    if($first.Id -ne $id -or $first.Started -ne $s.ExecutorStarted37 -or $first.Movement -ne $s.LastMovementUtc -or
       $first.Stage -ne $s.Stage -or $first.Step -ne $s.Step){
     Reply237 'Held' 'Исполнитель или передача изменились со времени запроса остановки';return
    }
   }else{
    Write237 $marker @{Id=$id;Stage=$s.Stage;Step=$s.Step;Started=$s.ExecutorStarted37;Movement=$s.LastMovementUtc}
   }
   $stop=Join-Path $p 'stop-now.flag'
   if(!(Test-Path -LiteralPath $stop)){New-Item $stop -ItemType File -ErrorAction Stop|Out-Null}
   $remaining=[math]::Ceiling($grace-([datetime]::UtcNow-(Get-Item -LiteralPath $marker).CreationTimeUtc).TotalSeconds)
   if($remaining -gt 0){Reply237 'Stopping' "Останавливаем зависшее наблюдение BITS. Повторная сверка через $remaining с" $remaining;return}
   $last=Read237 $status
   if(!(TimedOut237 $last) -or $last.Id -ne $id -or $last.Step -ne $s.Step -or $last.ExecutorPid37 -ne $a.ProcessId -or
      $last.ExecutorStarted37 -ne $s.ExecutorStarted37 -or $last.LastMovementUtc -ne $s.LastMovementUtc -or $ex.HasExited){
    Reply237 'Held' 'Состояние изменилось, требуется свежий результат';return
   }
   # Only the failed observer. Never terminate BITS, WUA, CBS, or the installer.
   if($last.WaitPhase207 -in @(2,'Install') -or $last.Stage -ne $s.Stage -or $last.Error -ne $s.Error){
    Reply237 'Held' 'Изменилось состояние операции Windows Update';return
   }
   $ex.Kill()
   if(!$ex.WaitForExit(5000)){throw 'Выход агента пока не подтверждён'}
   $s=Read237 $status
   if(!(TimedOut237 $s) -or $s.Id -ne $id){Reply237 'Held' 'Результат изменился, повторите сверку';return}
  }
  if(@(Agents237).Count){throw 'Задание всё ещё имеет исполнителя'}
  if(@(Read-Task063|Where-Object{$_.TaskName -eq $name -and $_.State -in @('Running','Queued','Unknown')}).Count){
   Reply237 'Stopping' 'Планировщик подтверждает выход исполнителя' 3;return
  }
  $interrupted=$true
  $stamp=[datetime]::UtcNow.ToString('o')
  foreach($field in @('Ended','StageEnded','Updated')){$s|Add-Member NoteProperty $field $stamp -Force}
  $s|Add-Member NoteProperty StopStatus 'ObserverClosed237' -Force
  $s|Add-Member NoteProperty StopMessage 'Исполнитель наблюдения завершён. Состояние Windows Update требует проверки.' -Force
  $s|Add-Member NoteProperty WaitPhase207 0 -Force
  $s|Add-Member NoteProperty Progress $null -Force
  $s.Stage='Наблюдение BITS завершено по таймауту'
  Write237 $status $s
 }elseif($s.StopStatus -in @('Unconfirmed230','AbortRequested','ForceRequired') -or $s.RestoreStatus -eq 'Running' -or
          (Test-Path -LiteralPath (Join-Path $p 'restore060.flag'))){
  Reply237 'Held' 'Отмена или восстановление ещё не подтверждены';return
 }elseif((!$manualRepair -and $s.StopStatus -notin @('Forced','Unconfirmed230') -and $s.Error -notlike 'Ожидание передачи BITS завершено*' -and $s.Error -notlike 'Регистрация прервана*') -or !$s.Ended -or $s.Status -notin @('Completed','CompletedWithErrors','Failed','Cancelled','InterventionRequired','VerifiedAfterReboot') -or
         $s.DiagnosticStatus -in @('Running','Pending','LegacyRunning') -or $s.RestoreStatus -in @('Pending','Running','InterventionRequired') -or
         $s.ServiceRecoveryError47 -or $s.RebootRequired -or $agents.Count){
  Reply237 'Held' 'Есть незавершённая операция. Проверьте задание и блокировки';return
 }
 $check=@(Read-Task063|Where-Object{$_.TaskName -eq $name -and $_.State -in @('Running','Unknown','Queued')})
 if($check.Count -or @(Agents237).Count){Reply237 'Stopping' 'Ожидается подтверждение завершения задачи' 3;return}
 $lastControl068=Read237 $file
 if(($lastControl068|ConvertTo-Json -Depth 20 -Compress) -cne ($c|ConvertTo-Json -Depth 20 -Compress) -or
    @($c.JobIds|Where-Object{$_ -eq $id}).Count -ne 1){Reply237 'Held' 'Изменился план или состав заданий';return}
 $c.JobIds=@($c.JobIds|Where-Object{$_ -ne $id})
 if($c.LastJobId -eq $id){$c.LastJobId=''}
 if(!$keep068 -and !$c.JobIds.Count -and (!$c.PlanId -or $manualRepair -or $s.Status -notin 'Completed','VerifiedAfterReboot')){$c.OwnerId='';$c.OwnerLabel='';$c.PlanId='';$c|Add-Member NoteProperty Operation '' -Force}
 Write237 $file $c
 Reply237 'Released' 'Завершение подтверждено. Прежняя резервация снята'
}finally{if($held){$guard.ReleaseMutex()};$guard.Dispose()}
