$name063='DomainConsoleCSharp-Maintenance'
function Read-Registration063 {
 try{return Get-ScheduledTask -TaskPath '\' -TaskName $name063 -ErrorAction Stop}
 catch{if($_.CategoryInfo.Category -ne 'ObjectNotFound'){throw}}
}
function Assert-Owned063($t){
 if(!$t){return}
 $owner063=[string]$t.Principal.UserId
 if($owner063 -ne 'S-1-5-18'){$owner063=([Security.Principal.NTAccount]::new($owner063)).Translate([Security.Principal.SecurityIdentifier]).Value}
 $a063=$t.Actions[0]
 if($owner063 -ne 'S-1-5-18' -or @($t.Actions).Count -ne 1 -or
   $a063.Arguments -notin @('run "$(Arg0)"',('cleanup "'+$root+'"')) -or
   $a063.Execute -notmatch ('^'+[regex]::Escape($agents063)+'\\[0-9a-f]{64}\\DomainConsole\.Agent\.exe$')){throw 'Не подтверждена принадлежность задачи SYSTEM. Изменений нет.'}
 Assert-Plain063 (Split-Path $a063.Execute)
 Assert-Plain063 $a063.Execute
}
function Remove-Free063([string]$keep){
 $retained=0
 if(!(Test-Path -LiteralPath $agents063)){return 'Файлов агента нет'}
 # Only on explicit maintenance, never on a poll or an ordinary submission.
 $references=@(Get-ScheduledTask -ErrorAction Stop|ForEach-Object{$_.Actions}|ForEach-Object{$_.Execute})
 $references+=@(Get-CimInstance Win32_Process -Filter "Name='DomainConsole.Agent.exe'" -ErrorAction Stop|ForEach-Object{$_.ExecutablePath})
 foreach($dir063 in Get-ChildItem -LiteralPath $agents063 -Directory){
  if($dir063.Name -notmatch '^[a-f0-9]{64}$' -or ($dir063.Attributes -band [IO.FileAttributes]::ReparsePoint)){continue}
  $file063=Join-Path $dir063.FullName 'DomainConsole.Agent.exe'
  if($file063 -eq $keep -or !(Test-Path -LiteralPath $file063 -PathType Leaf)){continue}
  try{
   Assert-Plain063 $file063
   if($file063 -in $references -or (Get-FileHash -LiteralPath $file063).Hash -ne $dir063.Name){$retained++;continue}
   Remove-Item -LiteralPath $file063 -Force -ErrorAction Stop
   if(!@(Get-ChildItem -LiteralPath $dir063.FullName -Force).Count){[IO.Directory]::Delete($dir063.FullName)}
  }catch{$retained++}
 }
 return "Очистка завершена. Сохранено занятых или неподтверждённых копий · $retained"
}
$before063=Read-Registration063
Assert-Owned063 $before063
$old063=if($before063){$before063.Actions[0].Execute}else{''}
if($tool063 -eq 'Inspect'){
 $v063=if($old063 -and (Test-Path -LiteralPath $old063)){(Get-Item -LiteralPath $old063).VersionInfo.FileVersion}else{'файл отсутствует'}
 $action063=if($before063){$before063.Actions[0].Arguments}else{'нет регистрации'}
 $last063=Join-Path $root 'agent-last063.txt'
 Assert-Plain063 $last063
 $note063=if(Test-Path -LiteralPath $last063){[IO.File]::ReadAllText($last063)}
 "$name063 · $($before063.State) · $v063 · $action063"
 $old063
 if(Test-Path -LiteralPath $disabled063){'Отключено вручную'}
 if($note063){"Последняя операция · $note063"}
 return
}
try{
if($before063 -and $before063.State -notin @('Ready','Disabled')){throw "Задача занята · $($before063.State). Откройте «Задания и блокировки»."}
Assert-Idle063
}catch{throw ('DC_PREPARE062|'+$_.Exception.Message)}
$idleChecked063=$true
$last063=Join-Path $root 'agent-last063.txt'
Assert-Plain063 $last063
function Note063($value){[IO.File]::WriteAllText($last063,([datetime]::Now.ToString('g')+' · '+$value))}
if($tool063 -eq 'Remove'){
 [IO.File]::WriteAllText($disabled063,'manual')
 Note063 'Отключено. Снятие регистрации'
 if($before063){Unregister-ScheduledTask -InputObject $before063 -Confirm:$false -ErrorAction Stop}
 if(Read-Registration063){throw 'Удаление регистрации не подтверждено'}
 $result063='Регистрация удалена. Автоматическая установка отключена. '+(Remove-Free063 '')
 Note063 $result063
 return $result063
}
$wasOff063=Test-Path -LiteralPath $disabled063
$rollback063=$null
if($old063 -and (Test-Path -LiteralPath $old063) -and (Get-FileHash -LiteralPath $old063).Hash -eq (Split-Path (Split-Path $old063) -Leaf)){
 $rollback063=Export-ScheduledTask -TaskPath '\' -TaskName $name063
}
$validated063=$false
try{
 Note063 'Подготовка проверенной копии'
 @@REGISTER@@
 Note063 'Регистрация подтверждена. Проверка SYSTEM'
 if($wasOff063){Remove-Item -LiteralPath $disabled063 -Force}
 $start063=[datetime]::UtcNow
 $snapshot063=Join-Path $root 'Snapshot41'
 Assert-Plain063 $snapshot063
 $runFile063=Join-Path $snapshot063 'run.json'
 Assert-Plain063 $runFile063
 if(Test-Path -LiteralPath $runFile063){
  $oldRun063=Get-Content -LiteralPath $runFile063 -Raw -Encoding UTF8|ConvertFrom-Json
  if($oldRun063.Accounted -and ($oldRun063.Failures -or $oldRun063.NextUtc)){
   $oldRun063.Failures=0
   $oldRun063.NextUtc=''
   $oldRun063.Error=''
   $runTemp063=$runFile063+'.'+[guid]::NewGuid()+'.tmp'
   try{
    $oldRun063|ConvertTo-Json -Depth 8 -Compress|Set-Content -LiteralPath $runTemp063 -Encoding UTF8
    [IO.File]::Replace($runTemp063,$runFile063,$runTemp063+'.bak')
   }finally{Remove-Item -LiteralPath $runTemp063,($runTemp063+'.bak') -ErrorAction SilentlyContinue}
  }
 }
 $answer063=& {
 @@SNAPSHOT@@
 }|ConvertFrom-Json
 if($answer063.Status -ne 'Busy' -or !$answer063.Run.Dispatcher060){throw "Снимок SYSTEM не запущен · $($answer063.Reason)"}
 $out063=Join-Path $root 'Snapshot41\result.json'
 do{
  Start-Sleep -Seconds 1
  if(Test-Path -LiteralPath $out063){
   $reply063=Get-Content -LiteralPath $out063 -Raw -Encoding UTF8|ConvertFrom-Json
   if($reply063.Id -eq $answer063.Run.Id){break}
  }
 }while([datetime]::UtcNow -lt $start063.AddSeconds(65))
 if(!$reply063 -or $reply063.Id -ne $answer063.Run.Id -or $reply063.Executor062 -ne $exe -or
   $reply063.PrincipalSid061 -ne 'S-1-5-18' -or !$reply063.Complete -or !$reply063.Activity.InstallerRead221 -or $null -eq $reply063.Reboot.Required){
  throw "Нет полного снимка SYSTEM · $($reply063.Error)"
 }
 $validated063=$true
 Note063 'Получен снимок SYSTEM. Очистка'
 $result063='Регистрация и снимок SYSTEM подтверждены. '+(Remove-Free063 $exe)
 Note063 $result063
 $result063
}catch{
 $reason063=$_.Exception.Message
 $back063='Регистрация сохранена, проверьте состояние'
 if(!$validated063){
  if($wasOff063){[IO.File]::WriteAllText($disabled063,'manual')}
  $current063=Read-Registration063
  if($rollback063 -and (!$current063 -or ($current063.State -eq 'Ready' -and $current063.Actions[0].Execute -eq $exe))){
   Assert-Owned063 $current063
   Assert-Idle063
   Register-ScheduledTask -TaskName $name063 -Xml $rollback063 -Force -ErrorAction Stop|Out-Null
   $back063='Возвращена проверенная регистрация'
  }
 }
 Note063 ($reason063+' · '+$back063)
 throw ($reason063+' · '+$back063)
}
