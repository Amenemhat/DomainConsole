$ErrorActionPreference='Stop'
$root=Join-Path $env:ProgramData 'DomainConsoleCSharp'
$agents063=Join-Path $root 'Agent'
$cache=Join-Path $agents063 $hash063
$exe=Join-Path $cache 'DomainConsole.Agent.exe'
$disabled063=Join-Path $root 'agent-disabled063.flag'
$guard063=Join-Path $root 'maintenance47.lock'
function Assert-Plain063($path063){
 if((Test-Path -LiteralPath $path063) -and ((Get-Item -LiteralPath $path063 -Force).Attributes -band [IO.FileAttributes]::ReparsePoint)){throw "Ссылка вместо файла или каталога · $path063"}
}
foreach($check063 in @($root,$agents063,$cache,$exe,$guard063,$disabled063,(Join-Path $root 'control37.json'),(Join-Path $root 'retention.json'))){Assert-Plain063 $check063}
function Assert-Enabled063 {
 if(!$force063 -and (Test-Path -LiteralPath $disabled063)){throw 'Агент удалён вручную. Выберите «Диагностика и восстановление → Агент SYSTEM → Установить».'}
}
function Assert-Idle063 {
 # Reconcile068
 $file063=Join-Path $root 'control37.json'
 if(Test-Path -LiteralPath $file063){
  $control063=Get-Content -LiteralPath $file063 -Raw -Encoding UTF8|ConvertFrom-Json
  if($control063.Protocol -ne 1){throw 'Неизвестный протокол управления'}
  foreach($id063 in $control063.JobIds){
   $guid063=[guid]::Empty
   if(![guid]::TryParseExact($id063,'D',[ref]$guid063)){throw 'Неизвестный идентификатор задания'}
   $status063=Join-Path $root "$id063\status.json"
   Assert-Plain063 (Split-Path $status063)
   Assert-Plain063 $status063
   if(!(Test-Path -LiteralPath $status063)){throw "Результат не подтверждён · $id063 · $($control063.OwnerLabel). Откройте «Задания и блокировки»."}
   $s063=Get-Content -LiteralPath $status063 -Raw -Encoding UTF8|ConvertFrom-Json
   $why063=if($s063.Id -ne $id063){'Несовпадение ID'}elseif(!$s063.Ended){'Нет подтверждения завершения'}elseif($s063.RestoreStatus -in 'Pending','Running','InterventionRequired' -or $s063.ServiceRecoveryError47){'Восстановление не завершено'}elseif($s063.DiagnosticStatus -in 'Pending','Running','LegacyRunning'){'Диагностика не завершена'}elseif($s063.StopStatus -in 'Unconfirmed230','AbortRequested','ForceRequired'){'Остановка не подтверждена'}
   if($why063){throw "$why063 · задание $id063 · $($control063.OwnerLabel). Откройте «Задания и блокировки»."}
  }
 }
 $live063=@(Get-CimInstance Win32_Process -Filter "Name='DomainConsole.Agent.exe'" -ErrorAction Stop|Where-Object{!$_.ExecutablePath -or $_.ExecutablePath.StartsWith($agents063+'\',[StringComparison]::OrdinalIgnoreCase)})
 if($live063.Count){throw "Исполнитель занят · PID $($live063.ProcessId -join ', '). Откройте «Задания и блокировки»."}
}
Assert-Enabled063
if($mode063 -eq 'Stage'){
 New-Item $root -ItemType Directory -Force|Out-Null
 $acl=New-Object Security.AccessControl.DirectorySecurity
 $acl.SetAccessRuleProtection($true,$false)
 foreach($sid in @('S-1-5-18','S-1-5-32-544')){$acl.AddAccessRule((New-Object Security.AccessControl.FileSystemAccessRule((New-Object Security.Principal.SecurityIdentifier($sid)),'FullControl','ContainerInherit,ObjectInherit','None','Allow')))}
 Set-Acl -LiteralPath $root -AclObject $acl
 New-Item $cache -ItemType Directory -Force|Out-Null
 return ($exe+'.'+[guid]::NewGuid().ToString('N')+'.tmp')
}
if($mode063 -eq 'Tools'){return}
$valid063=(Test-Path -LiteralPath $exe -PathType Leaf) -and (Get-FileHash -LiteralPath $exe -Algorithm SHA256).Hash -eq $hash063
if(!$valid063 -and !$stage063){throw 'DC_MISSING060'}
if($stage063){
 if((Split-Path $stage063) -ne $cache -or (Split-Path $stage063 -Leaf) -notmatch '^DomainConsole\.Agent\.exe\.[0-9a-f]{32}\.tmp$'){throw 'Неверный путь доставки'}
 Assert-Plain063 $stage063
 if((Get-FileHash -LiteralPath $stage063 -Algorithm SHA256).Hash -ne $hash063){throw 'Повреждена переданная копия'}
}
$lease063=[IO.File]::Open($guard063,'OpenOrCreate','ReadWrite','None')
Assert-Enabled063
if(!$valid063){
 if(Test-Path -LiteralPath $exe){
  Assert-Idle063
  try{$existing063=Get-ScheduledTask -TaskName 'DomainConsoleCSharp-Maintenance' -TaskPath '\' -ErrorAction Stop}
  catch{if($_.CategoryInfo.Category -ne 'ObjectNotFound'){throw}}
  if($existing063.State -in @('Running','Queued','Unknown')){throw 'Исполнитель занят. Файл сохранён.'}
  [IO.File]::Replace($stage063,$exe,$stage063+'.bad')
  Remove-Item -LiteralPath ($stage063+'.bad') -ErrorAction SilentlyContinue
 }else{[IO.File]::Move($stage063,$exe)}
}
$verified063=$exe
