  $reboot259=@@REBOOT@@
  $activity259=@@ACTIVITY@@
  $dispatch060=$null
  $skipWua061=''
  $reason061='Общая задача SYSTEM не подготовлена'
  if($mode -eq 'Shared' -and (!$task -or $task.State -eq 'Ready') -and (Test-Path -LiteralPath (Join-Path (Split-Path $path) 'maintenance47.lock'))){
   try{
    $service060=New-Object -ComObject Schedule.Service
    $service060.Connect()
    $candidate060=$service060.GetFolder('\').GetTask('DomainConsoleCSharp-Maintenance')
    if(!$candidate060.Enabled){throw 'Общая задача SYSTEM отключена'}
    if($candidate060.Definition.Actions.Count -ne 1){throw 'Неверное число действий общей задачи'}
    if(!(Test-DcSystem061 $candidate060.Definition.Principal.UserId)){throw 'Владелец общей задачи не SYSTEM'}
    $action060=$candidate060.Definition.Actions.Item(1)
    if($action060.Arguments -eq 'run "$(Arg0)"' -and
       (Split-Path $action060.Path -Leaf) -eq 'DomainConsole.Agent.exe' -and
       (Split-Path (Split-Path $action060.Path)) -eq (Join-Path (Split-Path $path) 'Agent') -and
       (Split-Path (Split-Path $action060.Path) -Leaf) -match '^[0-9a-f]{64}$'){
      if(!(Test-Path -LiteralPath $action060.Path -PathType Leaf)){throw 'Исполнитель общей задачи не найден'}
      if($task -and $run.Dispatcher060 -and $run.Failures -gt 0){throw 'Сохранён прежний сборщик до восстановления SYSTEM'}
      $dispatch060=$candidate060
    }else{throw 'Не подтверждены путь или аргументы общей задачи'}
   }catch{
    $reason061=if($_.Exception.GetBaseException().HResult -eq -2147024894){'Общая задача SYSTEM не найдена'}else{'Общая задача SYSTEM недоступна · '+$_.Exception.Message}
   }
  }
  if($mode -eq 'Direct' -or (!$task -and !$dispatch060)){
   if($mode -eq 'Shared'){$skipWua061=$reason061+'. Данные WUA не получены. Проверьте общую задачу в разделе обслуживания.'}
   $run=@{Path061=$mode;Reason061=$skipWua061;Id=[Guid]::NewGuid().ToString();StartedUtc=[DateTime]::UtcNow.ToString('o');Failures=0;NextUtc='';Error='';Accounted=$true;Version=47}
   $watch259=[Diagnostics.Stopwatch]::StartNew()
   $flags259=& ([ScriptBlock]::Create($reboot259)) | ConvertFrom-Json -ErrorAction Stop
   $live259=& ([ScriptBlock]::Create($activity259)) | ConvertFrom-Json -ErrorAction Stop
   if(!$flags259.CollectedUtc -or !$live259.CollectedUtc){throw 'Неполный ответ проверки состояния'}
   $issues259=@($flags259.Error,$live259.Limitation)|Where-Object {$_}
   $result259=@{Path061=$(if($skipWua061){'WinRM'}else{'Local'});Id=$run.Id;CollectedUtc=[DateTime]::UtcNow.ToString('o');CollectMs255=$watch259.ElapsedMilliseconds;Reboot=$flags259;Activity=$live259;Healthy=[bool]$flags259.BootUtc -and !$flags259.Error;Complete=!$issues259;Error=($issues259 -join ' · ')}
   $result259|ConvertTo-Json -Depth 25 -Compress|Set-Content -LiteralPath (Join-Path $path 'result.tmp') -Encoding UTF8
   Move-Item -LiteralPath (Join-Path $path 'result.tmp') -Destination (Join-Path $path 'result.json') -Force
   if($skipWua061){$run.Error=$skipWua061}
   Save-Run
   Reply 'Ready' '' 0 $result259
   return
  }
  if(!$dispatch060 -and $task.State -ne 'Ready'){Reply 'Disabled' 'Существующий сборщик отключён' 0;return}
