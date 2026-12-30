$ErrorActionPreference='Stop'
$root=Join-Path $env:ProgramData 'DomainConsoleCSharp'
$file=Join-Path $root 'control37.json'
$repair=@@REPAIR@@
function Time068($value){
 if($value -is [datetime]){return $value.ToString('o')}
 return [string]$value
}
function Sharing-Denied($record){
 $cause=$record.Exception.GetBaseException()
 return ($cause -is [IO.IOException] -and ($cause.HResult -band 65535) -in @(11,32,33))
}
function Read-JobStatus([string]$path){
 for($attempt=0;$attempt -lt 3;$attempt++){
  try{
   $stream=[IO.File]::Open($path,[IO.FileMode]::Open,[IO.FileAccess]::Read,([IO.FileShare]::ReadWrite -bor [IO.FileShare]::Delete))
   try{
    $reader=[IO.StreamReader]::new($stream,[Text.Encoding]::UTF8,$true)
    try{return ($reader.ReadToEnd()|ConvertFrom-Json -ErrorAction Stop)}finally{$reader.Dispose()}
   }finally{$stream.Dispose()}
  }catch{
   $cause=$_.Exception.GetBaseException()
   if($cause -is [IO.FileNotFoundException]){return $null}
   if($attempt -ge 2 -or !(Sharing-Denied $_)){throw}
   Start-Sleep -Milliseconds (60 * ($attempt+1))
  }
 }
}
$mutex=[Threading.Mutex]::new($false,'Global\DomainConsoleCSharp.Coordination37')
$held=$false
try {
 try{$held=$mutex.WaitOne(10000)}catch [Threading.AbandonedMutexException]{$held=$true}
 if(!$held){throw 'Координатор занят более 10 секунд. Изменений нет.'}
 foreach($protected in @($root,$file)){if((Test-Path -LiteralPath $protected) -and ((Get-Item -LiteralPath $protected).Attributes -band [IO.FileAttributes]::ReparsePoint)){throw 'Каталог или файл координации является ссылкой. Изменений нет.'}}
 if(!(Test-Path -LiteralPath $file)){@{Rows=@();Removed=@();Message='Сохранённых резерваций нет.'}|ConvertTo-Json -Depth 8 -Compress;return}
 $original068=[IO.File]::ReadAllText($file)
 $c=$original068|ConvertFrom-Json
 $initialPlan068=[string]$c.PlanId
 $initialOwner068=[string]$c.OwnerId
 if($repair -and $owner068 -and $c.OwnerId -ne $owner068){$repair=$false}
 if($repair -and $plan068 -and $c.PlanId -ne $plan068){$repair=$false}
 if($repair -and !$pick068 -and $c.JobIds.Count -eq 1){$pick068=$c.JobIds[0]}
 if($inline068 -and (!$repair -or ($c.JobIds.Count -and $pick068 -notin @($c.JobIds)))){return}
 function Save-Control068 {
  if([IO.File]::ReadAllText($file) -cne $original068){throw 'Резервация изменилась во время сверки'}
  $backup=$file+'.before-orphan56-'+[guid]::NewGuid()+'.bak'
  $temp=$file+'.'+[guid]::NewGuid()+'.tmp'
  try{
   [IO.File]::WriteAllText($temp,($c|ConvertTo-Json -Depth 20),[Text.UTF8Encoding]::new($false))
   [IO.File]::Replace($temp,$file,$backup)
  }finally{if(Test-Path $temp){Remove-Item -LiteralPath $temp -Force}}
  return $backup
 }
 function Clear-Owner068 {
  foreach($field in 'OwnerId','OwnerLabel','Operation','PlanId','LastJobId','StartedUtc'){
   $c|Add-Member NoteProperty $field '' -Force
  }
  $c.UpdatedUtc=[datetime]::UtcNow.ToString('o')
 }
 if($c.Protocol -ne 1){throw 'Неизвестный протокол координации.'}
 if(!$c.JobIds.Count){
  if($repair -and $done068 -and $plan068 -and $c.PlanId -eq $plan068 -and $c.OwnerId -eq $owner068 -and
     (!$c.LastJobId -or $c.LastJobId -eq $pick068)){
   Clear-Owner068
   $null=Save-Control068
  }
  @{Rows=@();Removed=@();Owner=$c.OwnerLabel;Plan=$c.PlanId;PreviousPlan=$initialPlan068;Message='Сохранённых резерваций нет.'}|ConvertTo-Json -Compress;return
 }
 if($inline068 -and $c.JobIds.Count -gt 1 -and !$plan068){return}
 $ids068=if($inline068){$pick068}else{$c.JobIds}
 $tasks=@(foreach($taskId063 in $ids068){
  $parsed063=[guid]::Empty
  if([guid]::TryParseExact([string]$taskId063,'D',[ref]$parsed063)){
   try{Get-ScheduledTask -TaskPath '\' -TaskName ('DomainConsoleCSharp-'+$taskId063) -ErrorAction Stop}
   catch{if($_.CategoryInfo.Category -ne 'ObjectNotFound'){throw}}
  }else{throw 'Некорректный ID резервации.'}
 })
 $processes=@(Get-CimInstance Win32_Process -Filter "Name='DomainConsole.Agent.exe'" -ErrorAction Stop)
 $boot=$null
 $rows=@();$removed=@()
 foreach($id in @($ids068)){
  $guid=[guid]::Empty
  if(![guid]::TryParse($id,[ref]$guid)){throw 'Некорректный ID резервации.'}
  $p=Join-Path $root $id
  $state=$null;$statusLocked=$false
  $stateFile=Join-Path $p 'status.json'
  foreach($check068 in @($p,$stateFile,(Join-Path $p 'job.json'))){
   if((Test-Path -LiteralPath $check068) -and ((Get-Item -LiteralPath $check068 -Force).Attributes -band [IO.FileAttributes]::ReparsePoint)){throw 'Ссылка вместо данных задания'}
  }
  if(Test-Path -LiteralPath $stateFile){
   try{$state=Read-JobStatus $stateFile}catch{if(!(Sharing-Denied $_)){throw};$statusLocked=$true}
  }
  $related=@($tasks|Where-Object{$_.TaskName -like "*$id*" -or (($_.Actions|ForEach-Object{$_.Arguments}) -join ' ') -like "*$id*"})
  $agents=@($processes|Where-Object{[string]::IsNullOrWhiteSpace($_.CommandLine) -or $_.CommandLine -like "*$id*"})
  $missing=!(Test-Path (Join-Path $p 'job.json')) -and !(Test-Path $stateFile) -and !(Test-Path (Join-Path $p 'submitted.flag'))
  $age=[datetimeoffset]::UtcNow-[datetimeoffset]::Parse($c.UpdatedUtc)
  $linked=(Test-Path $p) -and ((Get-Item -LiteralPath $p).Attributes -band [IO.FileAttributes]::ReparsePoint)
  $eligible=$missing -and !$linked -and !$related.Count -and !$agents.Count -and $age.TotalMinutes -ge 5
  $standalone610=$false
  $selected068=$repair -and $pick068 -eq $id -and @($c.JobIds|Where-Object{$_ -eq $id}).Count -eq 1
  $oldBoot=$false
  $safe068=$state -and $state.Id -eq $id -and !$state.ServiceRecoveryError47 -and
   $state.RestoreStatus -notin 'Pending','Running','InterventionRequired' -and
   $state.StopStatus -notin 'Unconfirmed230','AbortRequested','ForceRequired' -and
   !(Test-Path -LiteralPath (Join-Path $p 'restore060.flag'))
  if($safe068 -and $owner068){
   $job068=Read-JobStatus (Join-Path $p 'job.json')
   $standalone610=$selected068 -and $initialPlan068 -and !$job068.PlanId37 -and $c.LastJobId -eq $id -and $c.JobIds.Count -eq 1 -and
    ($c.Standalone610 -eq $id -or ($state.Status -eq 'Failed' -and $state.Error -like 'DC_CONTROL_BUSY37|*' -and $state.Stage -eq 'Ожидание других заданий'))
   $safe068=$job068 -and $job068.Id -eq $id -and $job068.ConsoleId37 -eq $initialOwner068 -and ($standalone610 -or [string]$job068.PlanId37 -eq $initialPlan068)
  }
  $diag068=$state.DiagnosticStatus -in 'Pending','Running','LegacyRunning'
  $fixDiag068=$false
  $quiet068=!$agents.Count -and !@($related|Where-Object{$_.State -notin 'Ready','Disabled' -or ($_.State -eq 'Ready' -and $_.Triggers)}).Count
  if($diag068 -and $safe068 -and $quiet068 -and $state.Ended -and $state.Updated -and
     $state.Status -in 'Completed','CompletedWithErrors','Failed','Cancelled','InterventionRequired','VerifiedAfterReboot' -and
     !(Test-Path -LiteralPath (Join-Path $p 'service-original.json'))){
   if(!$boot){$boot=(Get-CimInstance Win32_OperatingSystem -ErrorAction Stop).LastBootUpTime.ToUniversalTime()}
   $fixDiag068=$true
   foreach($when068 in @($state.Ended,$state.Updated,$state.DiagnosticStarted)){
    if(!$when068){continue}
    $dt068=[datetimeoffset]::MinValue
    if(![datetimeoffset]::TryParse((Time068 $when068),[ref]$dt068) -or $dt068.UtcDateTime -ge $boot){$fixDiag068=$false}
   }
  }
  $safe068=$safe068 -and (!$diag068 -or $fixDiag068)
  $terminal068=$safe068 -and $state.Ended -and $state.Status -in 'Completed','CompletedWithErrors','Failed','Cancelled','InterventionRequired','VerifiedAfterReboot' -and
   $quiet068 -and ($standalone610 -or $done068 -or !$c.PlanId -or $state.Error -like 'DC_INTERRUPTED46:*')
  if($safe068 -and !(Test-Path -LiteralPath (Join-Path $p 'service-original.json')) -and !$linked -and $quiet068 -and $state.Status -in @('Running','Queued','Submitted') -and !$state.Ended -and $state.RestoreStatus -notin @('Pending','InterventionRequired') -and $state.DiagnosticStatus -notin @('Pending','Running')){
   if(!$boot){$boot=(Get-CimInstance Win32_OperatingSystem -ErrorAction Stop).LastBootUpTime.ToUniversalTime()}
   $started=[datetimeoffset]::MinValue;$updated=[datetimeoffset]::MinValue
   $oldBoot=[datetimeoffset]::TryParse((Time068 $state.Started),[ref]$started) -and [datetimeoffset]::TryParse((Time068 $state.Updated),[ref]$updated) -and $started.UtcDateTime -lt $boot -and $updated.UtcDateTime -lt $boot -and !((Get-Item -LiteralPath $stateFile).Attributes -band [IO.FileAttributes]::ReparsePoint)
  }
  if($selected068 -and ($oldBoot -or $terminal068 -or $fixDiag068)){
   $last068=Read-JobStatus $stateFile
   if(!$last068 -or ($last068|ConvertTo-Json -Depth 80 -Compress) -cne ($state|ConvertTo-Json -Depth 80 -Compress) -or
      [IO.File]::ReadAllText($file) -cne $original068){throw 'Состояние задания изменилось'}
  }
  if($selected068 -and ($oldBoot -or $fixDiag068)){
   # Only reconcile a prior-boot executor. Never resume installation or stop Windows services.
   $backupState=$stateFile+'.before-reconcile60-'+[guid]::NewGuid()+'.bak'
   $now=[datetime]::UtcNow.ToString('o')
   if($fixDiag068){
    $state|Add-Member NoteProperty DiagnosticStatus 'Failed' -Force
    $state|Add-Member NoteProperty DiagnosticEnded $now -Force
    $state|Add-Member NoteProperty DiagnosticError 'Диагностика прервана перезагрузкой Windows' -Force
   }else{
   $state|Add-Member NoteProperty Status 'InterventionRequired' -Force
   $state|Add-Member NoteProperty Ended $now -Force
   $state|Add-Member NoteProperty Updated $now -Force
   $state|Add-Member NoteProperty Error 'DC_INTERRUPTED46: Исполнитель отсутствует после новой загрузки Windows. Исход установки неизвестен; повтор установки не назначен.' -Force
   }
   $tempState=$stateFile+'.'+[guid]::NewGuid()+'.tmp'
   try{
    [IO.File]::WriteAllText($tempState,($state|ConvertTo-Json -Depth 80),[Text.UTF8Encoding]::new($false))
    [IO.File]::Replace($tempState,$stateFile,$backupState)
   }catch{
    if(!(Sharing-Denied $_)){throw}
    $statusLocked=$true;$oldBoot=$false;$state=$null
   }finally{if(Test-Path $tempState){Remove-Item -LiteralPath $tempState -Force}}
  }
  $eligible=(!$statusLocked -and (($eligible -and !$inline068) -or $oldBoot -or $terminal068))
  $reason068=if($statusLocked){'Статус занят'}elseif($agents.Count){'Есть исполнитель'}elseif(!$quiet068){'Активна задача планировщика'}elseif(!$state){'Нет состояния'}elseif($state.Id -ne $id){'Другой идентификатор'}elseif($state.ServiceRecoveryError47){$state.ServiceRecoveryError47}elseif($diag068 -and !$fixDiag068){'Диагностика не завершена'}elseif(!$state.Ended){'Нет времени завершения'}elseif(!$eligible){'Не подтверждено освобождение плана или восстановление'}
  $phase239=if($state){'Получен результат исполнителя'}elseif($agents.Count){'Исполнитель запущен, ожидается статус'}elseif(Test-Path -LiteralPath (Join-Path $p 'submitted.flag')){'Запуск запрошен, ответ не подтверждён'}elseif($related.Count){'Задача зарегистрирована, запуск не подтверждён'}else{'Есть резервация, регистрация не подтверждена'}
  $rows+=@{Id=$id;Reason068=[string]$reason068;AgentVersion060=$state.AgentVersion060;Delivery=$phase239;Status=$(if($statusLocked){'Файл статуса занят; резервация сохранена'}elseif($state){$state.Status}else{'Результат отсутствует'});Started=$state.Started;Error=$state.Error;StopMessage=$state.StopMessage;Stage=$state.Stage;Updated=$state.Updated;Ended=$state.Ended;Restore=$state.RestoreStatus;Diagnostics=$state.DiagnosticStatus;Tasks=@($related|Select-Object TaskName,State);Processes=@($agents|Select-Object ProcessId,CreationDate);CanRelease=$eligible;StatusLocked=$statusLocked}
  if($selected068 -and $eligible){$removed+=@($id)}
 }
 $backup=''
 if($removed.Count){
  $c.JobIds=@($c.JobIds|Where-Object{$_ -notin $removed})
  if($c.Standalone610 -in $removed){$c.Standalone610=''}
  if($c.LastJobId -in $removed){$c.LastJobId=''}
  if(!$c.JobIds.Count -and (!$c.PlanId -or $done068 -or ($oldBoot -and !$keep068))){Clear-Owner068}
  $backup=Save-Control068
 }
 @{PreviousPlan=$initialPlan068;PreviousOwner=$initialOwner068;Rows=@($rows);Removed=@($removed);Backup=$backup;Owner=$c.OwnerLabel;Plan=$c.PlanId;Updated=$c.UpdatedUtc;Message=$(if($repair){'Снято оставшихся резерваций: '+$removed.Count}else{'Прочитано резерваций: '+$rows.Count})}|ConvertTo-Json -Depth 8 -Compress
}finally{if($held){$mutex.ReleaseMutex()};$mutex.Dispose()}
