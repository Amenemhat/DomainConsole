namespace DomainConsole;
public static class MaintenanceRegistration47 {
 public const string Script = """
$maintenanceLock47=$null
try {
 $maintenanceLock47=[IO.File]::Open((Join-Path $root 'maintenance47.lock'),[IO.FileMode]::OpenOrCreate,[IO.FileAccess]::ReadWrite,[IO.FileShare]::None)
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
  if(!$oldPath47.StartsWith($agentRoot47,[StringComparison]::OrdinalIgnoreCase) -or (Split-Path $oldPath47 -Leaf) -ne 'DomainConsole.Agent.exe' -or $parent47 -notmatch '^[a-fA-F0-9]{64}$' -or [string]$actions47[0].Arguments -notin @(('cleanup "'+$root+'"'),'run "$(Arg0)"')){throw 'Принадлежность задачи Maintenance не подтверждена; не изменена'}
  $principal47=[string]$oldMaintenance.Principal.UserId
  if($principal47 -ne 'S-1-5-18'){$principal47=(New-Object Security.Principal.NTAccount($principal47)).Translate([Security.Principal.SecurityIdentifier]).Value}
  if($principal47 -ne 'S-1-5-18'){throw 'Учетная запись Maintenance не SYSTEM; задача не изменена'}
  if((Get-FileHash -LiteralPath $oldPath47 -Algorithm SHA256).Hash -ne $parent47){throw 'Контрольная сумма прежнего Maintenance не совпадает; задача не изменена'}
  $previousVersion47=[version](Get-Item -LiteralPath $oldPath47).VersionInfo.FileVersion
  $incomingVersion47=[version](Get-Item -LiteralPath $exe).VersionInfo.FileVersion
  $differentBinary47=![string]::Equals($oldPath47,[IO.Path]::GetFullPath($exe),[StringComparison]::OrdinalIgnoreCase)
  if($shared060 -and $oldMaintenance.State -eq 'Disabled'){throw "Общая задача SYSTEM отключена. Проверьте разрешение на включение. Версии $previousVersion47 / $incomingVersion47"}
  $replace47=$oldMaintenance.State -eq 'Ready' -and ($previousVersion47 -lt $incomingVersion47 -or ($previousVersion47 -eq $incomingVersion47 -and ($differentBinary47 -or ($shared060 -and $actions47[0].Arguments -ne 'run "$(Arg0)"'))))
 }
 if($shared060 -and !$replace47 -and ($differentBinary47 -or $actions47[0].Arguments -ne 'run "$(Arg0)"' -or $oldMaintenance.State -eq 'Disabled')){
  $reason062=if($previousVersion47 -gt $incomingVersion47){'Установлен более новый исполнитель. Обновите консоль'}
    elseif($oldMaintenance.State -in @('Running','Queued')){'Исполнитель занят. Сохранена текущая версия до освобождения'}
    else{'Проверьте состояние и действие задачи Maintenance'}
  throw "SYSTEM · $reason062 · $($oldMaintenance.State) · зарегистрирован $previousVersion47 · предложен $incomingVersion47 · путь изменён: $differentBinary47 · действие: $($actions47[0].Arguments)"
 }
 if($replace47){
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
