  $reboot259=@@REBOOT@@
  $activity259=@@ACTIVITY@@
  $dispatch060=$null
  if($mode -eq 'Shared' -and !$task -and (Test-Path -LiteralPath (Join-Path (Split-Path $path) 'maintenance47.lock'))){
   try{
    $service060=New-Object -ComObject Schedule.Service
    $service060.Connect()
    $candidate060=$service060.GetFolder('\').GetTask('DomainConsoleCSharp-Maintenance')
    $action060=$candidate060.Definition.Actions.Item(1)
    if($candidate060.Enabled -and $candidate060.Definition.Actions.Count -eq 1 -and
       $candidate060.Definition.Principal.UserId -in @('SYSTEM','S-1-5-18','NT AUTHORITY\SYSTEM') -and
       $action060.Arguments -eq 'run "$(Arg0)"' -and
       (Split-Path $action060.Path -Leaf) -eq 'DomainConsole.Agent.exe' -and
       (Split-Path (Split-Path $action060.Path)) -eq (Join-Path (Split-Path $path) 'Agent') -and
       (Split-Path (Split-Path $action060.Path) -Leaf) -match '^[0-9a-f]{64}$'){$dispatch060=$candidate060}
   }catch{}
  }
  if($mode -eq 'Direct' -or (!$task -and !$dispatch060)){
   $run=@{Id=[Guid]::NewGuid().ToString();StartedUtc=[DateTime]::UtcNow.ToString('o');Failures=0;NextUtc='';Error='';Accounted=$true;Version=47}
   $watch259=[Diagnostics.Stopwatch]::StartNew()
   $flags259=& ([ScriptBlock]::Create($reboot259)) | ConvertFrom-Json -ErrorAction Stop
   $live259=& ([ScriptBlock]::Create($activity259)) | ConvertFrom-Json -ErrorAction Stop
   if(!$flags259.CollectedUtc -or !$live259.CollectedUtc){throw 'Неполный ответ проверки состояния'}
   $issues259=@($flags259.Error,$live259.Limitation)|Where-Object {$_}
   $result259=@{Id=$run.Id;CollectedUtc=[DateTime]::UtcNow.ToString('o');CollectMs255=$watch259.ElapsedMilliseconds;Reboot=$flags259;Activity=$live259;Healthy=[bool]$flags259.BootUtc -and !$flags259.Error;Complete=!$issues259;Error=($issues259 -join ' · ')}
   $result259|ConvertTo-Json -Depth 25 -Compress|Set-Content -LiteralPath (Join-Path $path 'result.tmp') -Encoding UTF8
   Move-Item -LiteralPath (Join-Path $path 'result.tmp') -Destination (Join-Path $path 'result.json') -Force
   Save-Run
   Reply 'Ready' '' 0 $result259
   return
  }
  if(!$dispatch060 -and $task.State -ne 'Ready'){Reply 'Disabled' 'Существующий сборщик отключён' 0;return}
