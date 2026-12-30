namespace DomainConsole;
public static class MaintenanceRegistration47 {
 public const string Script = """
$maintenanceLock47=$null
try {
 if(!$lease063){$maintenanceLock47=[IO.File]::Open((Join-Path $root 'maintenance47.lock'),[IO.FileMode]::OpenOrCreate,[IO.FileAccess]::ReadWrite,[IO.FileShare]::None)}
 $oldMaintenance=$null
 try{$oldMaintenance=Get-ScheduledTask -TaskName 'DomainConsoleCSharp-Maintenance' -TaskPath '\' -ErrorAction Stop}
 catch{if($_.CategoryInfo.Category -ne 'ObjectNotFound'){throw}}
 $replace47=!$oldMaintenance
 if($oldMaintenance){
  $actions47=@($oldMaintenance.Actions)
  if($actions47.Count -ne 1){throw 'Задача Maintenance имеет неизвестные действия; не изменена'}
  $oldPath47=[IO.Path]::GetFullPath([string]$actions47[0].Execute)
  $agentRoot47=[IO.Path]::GetFullPath((Join-Path $root 'Agent'))+[IO.Path]::DirectorySeparatorChar
  $parent47=Split-Path (Split-Path $oldPath47) -Leaf
  if((Split-Path (Split-Path $oldPath47)) -ne (Join-Path $root 'Agent') -or !$oldPath47.StartsWith($agentRoot47,[StringComparison]::OrdinalIgnoreCase) -or (Split-Path $oldPath47 -Leaf) -ne 'DomainConsole.Agent.exe' -or $parent47 -notmatch '^[a-fA-F0-9]{64}$' -or [string]$actions47[0].Arguments -notin @(('cleanup "'+$root+'"'),'run "$(Arg0)"')){throw 'Принадлежность задачи Maintenance не подтверждена; не изменена'}
  $principal47=[string]$oldMaintenance.Principal.UserId
  if($principal47 -ne 'S-1-5-18'){$principal47=(New-Object Security.Principal.NTAccount($principal47)).Translate([Security.Principal.SecurityIdentifier]).Value}
  if($principal47 -ne 'S-1-5-18'){throw 'Учетная запись Maintenance не SYSTEM; задача не изменена'}
  # SharedRegistration060 already verified the incoming file against the console SHA-256.
  # Historical cleanup agents can report 1.0.0.0. FileVersion is not a compatibility test.
  $differentPath47=![string]::Equals($oldPath47,[IO.Path]::GetFullPath($exe),[StringComparison]::OrdinalIgnoreCase)
  if(!$shared060){
   if((Get-FileHash -LiteralPath $oldPath47 -Algorithm SHA256 -ErrorAction Stop).Hash -ne $parent47){throw 'Контрольная сумма прежнего Maintenance не совпадает; задача не изменена'}
  }
  $incomingHash47=Split-Path (Split-Path $exe) -Leaf
  $change47=$parent47 -ne $incomingHash47 -or $differentPath47 -or ($shared060 -and $actions47[0].Arguments -ne 'run "$(Arg0)"')
  if($shared060){
   foreach($part063 in @((Split-Path $oldPath47),$oldPath47)){
    if((Test-Path -LiteralPath $part063) -and ((Get-Item -LiteralPath $part063 -Force).Attributes -band [IO.FileAttributes]::ReparsePoint)){throw 'Ссылка вместо прежнего агента'}
   }
   if(!$force063 -and $differentPath47 -and (Test-Path -LiteralPath $oldPath47)){
    if((Get-FileHash -LiteralPath $oldPath47 -Algorithm SHA256 -ErrorAction Stop).Hash -ne $parent47){throw 'Контрольная сумма прежнего агента не совпадает'}
    $oldVer069=[version](Get-Item -LiteralPath $oldPath47).VersionInfo.FileVersion
    $newVer069=[version](Get-Item -LiteralPath $exe).VersionInfo.FileVersion
    if(!$oldVer069 -or !$newVer069 -or $oldVer069 -ge $newVer069){throw 'Версия не подтверждена, новее комплекта или совпадает при другом хеше. Автозамена запрещена'}
   }
   $change47=$change47 -or $force063 -or [string]$oldMaintenance.Settings.MultipleInstances -ne 'Parallel' -or
    $oldMaintenance.Settings.DisallowStartIfOnBatteries -or $oldMaintenance.Settings.StopIfGoingOnBatteries -or
    $oldMaintenance.Settings.ExecutionTimeLimit -notin @('PT0S','P0D') -or @($oldMaintenance.Triggers).Count -ne 2
  }
  if($shared060 -and !$force063 -and $oldMaintenance.State -eq 'Disabled'){throw 'Общая задача SYSTEM отключена. Проверьте разрешение на включение.'}
  $replace47=$change47 -and ($oldMaintenance.State -eq 'Ready' -or ($force063 -and $oldMaintenance.State -eq 'Disabled'))
  # A verified running dispatcher can execute ordinary commands without switching binaries.
  if($plain610 -and $shared060 -and !$force063 -and $differentPath47 -and $change47 -and
     $oldMaintenance.State -eq 'Running' -and [string]$oldMaintenance.Settings.MultipleInstances -eq 'Parallel' -and
     $actions47[0].Arguments -eq 'run "$(Arg0)"' -and $oldVer069 -ge [version]'1.0.0.4' -and
     $oldVer069 -lt $newVer069 -and (Test-Path -LiteralPath $oldPath47 -PathType Leaf)){
   $exe=$oldPath47
   $change47=$false
  }
  if($shared060 -and $change47 -and !$replace47){
   $reason062=if($oldMaintenance.State -in @('Running','Queued')){'Исполнитель занят. Задача сохранена до освобождения'}
     else{'Проверьте состояние и действие задачи Maintenance'}
   throw "$reason062 · $($oldMaintenance.State) · действие: $($actions47[0].Arguments)"
  }
 }
 if($replace47){
  if($lease063 -and $oldMaintenance -and !$idleChecked063){Assert-Idle063}
  $triggers060=@(New-ScheduledTaskTrigger -Daily -At '00:30')
  if($shared060){$triggers060+=New-ScheduledTaskTrigger -AtStartup}
  Register-ScheduledTask -TaskName 'DomainConsoleCSharp-Maintenance' -Action $maintenance -Trigger $triggers060 -Principal $principal -Settings $settings -Force -ErrorAction Stop|Out-Null
  if($shared060){
   $registered062=Get-ScheduledTask -TaskName 'DomainConsoleCSharp-Maintenance' -TaskPath '\' -ErrorAction Stop
   $user062=[string]$registered062.Principal.UserId
   if($user062 -ne 'S-1-5-18'){$user062=([Security.Principal.NTAccount]::new($user062)).Translate([Security.Principal.SecurityIdentifier]).Value}
   if($user062 -ne 'S-1-5-18' -or $registered062.State -eq 'Disabled' -or @($registered062.Actions).Count -ne 1 -or $registered062.Actions[0].Execute -ne $exe -or $registered062.Actions[0].Arguments -ne 'run "$(Arg0)"'){throw 'Не удалось подтвердить регистрацию общей задачи SYSTEM'}
  }
 }
} finally {if($maintenanceLock47){$maintenanceLock47.Dispose()}}
""";
}
