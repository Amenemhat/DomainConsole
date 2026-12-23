  $reboot259=@@REBOOT@@
  $activity259=@@ACTIVITY@@
  if($mode -eq 'Direct' -or !$task){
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
  if($task.State -ne 'Ready'){Reply 'Disabled' 'Существующий сборщик отключён' 0;return}
