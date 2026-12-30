$ErrorActionPreference='Stop'
$ProgressPreference='SilentlyContinue'
$path=$PSScriptRoot
function Save-State($value){$tmp=Join-Path $path 'state.tmp';$value|ConvertTo-Json -Depth 8 -Compress|Set-Content -LiteralPath $tmp -Encoding UTF8;Move-Item -LiteralPath $tmp -Destination (Join-Path $path 'state.json') -Force}
$run=Get-Content -LiteralPath (Join-Path $path 'run.json') -Raw -Encoding UTF8|ConvertFrom-Json
$gate=$null;foreach($attempt in 1..30){try{$gate=[IO.File]::Open((Join-Path $path 'execution.lock'),[IO.FileMode]::OpenOrCreate,[IO.FileAccess]::ReadWrite,[IO.FileShare]::None);break}catch{Start-Sleep -Milliseconds 100}};if(!$gate){throw 'Не удалось получить execution.lock'}
$token061=[Security.Principal.WindowsIdentity]::GetCurrent()
try{$sid061=$token061.User.Value}finally{$token061.Dispose()}
$clock=[Diagnostics.Stopwatch]::StartNew();$errors=@();$parts=@{};$worker=$null
try{
 if($run.Dispatcher060 -and $sid061 -ne 'S-1-5-18'){throw 'Исполнитель запущен вне SYSTEM. Сбор отменён.'}
 $order=@('Reboot','Activity')
 if([IO.File]::ReadAllText((Join-Path $path 'Activity.ps1')).Contains('# BITS-FIRST611')){$order=@('Activity','Reboot')}
 foreach($part in $order){
  Save-State @{Id=$run.Id;Phase=$part;StartedUtc=$run.StartedUtc;UpdatedUtc=[DateTime]::UtcNow.ToString('o');Supervisor=$PID}
  if(Test-Path -LiteralPath (Join-Path $path 'cancel.flag')){$errors+='Запрошена остановка служебного сборщика';break}
  # One process, one bounded runspace at a time. The existing SYSTEM task
  # protects the whole collection with its verified 40/60 second deadline.
  $pending=$null;$ps=[PowerShell]::Create()
  try{
   $code=[IO.File]::ReadAllText((Join-Path $path ($part+'.ps1')))
   $null=$ps.AddScript($code)
   $pending=$ps.BeginInvoke()
   $timer=[Diagnostics.Stopwatch]::StartNew()
   $limit=if($part -eq 'Reboot'){20}else{15}
   $reason=''
   while(!$pending.AsyncWaitHandle.WaitOne(250)){
    if($timer.Elapsed.TotalSeconds -ge $limit){$reason='истёк срок чтения'}
    if(Test-Path -LiteralPath (Join-Path $path 'cancel.flag')){$reason='остановлено оператором'}
    if($reason){
     $null=$ps.BeginStop($null,$null)
     if(!$pending.AsyncWaitHandle.WaitOne(2000)){throw "Остановка чтения $part не подтверждена"}
     break
    }
   }
   if($reason){$errors+=($part+' · '+$reason);continue}
   $raw=$ps.EndInvoke($pending)
   $parts[$part]=($raw|ConvertFrom-Json -ErrorAction Stop)
   if(!$parts[$part].CollectedUtc){throw 'Нет времени получения данных'}
   $raw|Set-Content -LiteralPath (Join-Path $path ($part+'.json')) -Encoding UTF8
  }catch{$errors+=($part+' · '+$_.Exception.Message)}
  finally{if(!$pending -or $pending.IsCompleted){$ps.Dispose()}}
  if($pending -and !$pending.IsCompleted){break}
 }
 if($parts.Reboot -and $parts.Reboot.Error){$errors+=[string]$parts.Reboot.Error};if($parts.Activity -and $parts.Activity.Limitation){$errors+=[string]$parts.Activity.Limitation}
 if(!$parts.Reboot){$parts.Reboot=@{CollectedUtc=[DateTime]::UtcNow.ToString('o');Required=$null;Error=($errors -join '; ')}}
 if(!$parts.Activity){$parts.Activity=@{CollectedUtc=[DateTime]::UtcNow.ToString('o');Limitation=($errors -join '; ')}}
 $bundle=@{Executor062=$(if($run.Dispatcher060){[Diagnostics.Process]::GetCurrentProcess().MainModule.FileName}else{''});PrincipalSid061=$sid061;Path061=$(if($run.Dispatcher060){'Maintenance'}else{'Legacy'});CollectMs255=$clock.ElapsedMilliseconds;Id=$run.Id;CollectedUtc=[DateTime]::UtcNow.ToString('o');Reboot=$parts.Reboot;Activity=$parts.Activity;Complete=($errors.Count -eq 0);Healthy=([bool]$parts.Reboot.BootUtc -and !$parts.Reboot.Error);Error=($errors -join '; ')}
 $bundle|ConvertTo-Json -Depth 25 -Compress|Set-Content -LiteralPath (Join-Path $path 'result.tmp') -Encoding UTF8
 Move-Item -LiteralPath (Join-Path $path 'result.tmp') -Destination (Join-Path $path 'result.json') -Force
 Save-State @{Id=$run.Id;Phase='Completed';UpdatedUtc=[DateTime]::UtcNow.ToString('o');Error=$bundle.Error}
}catch{[IO.File]::WriteAllText((Join-Path $path 'error.txt'),$_.Exception.Message);Save-State @{Id=$run.Id;Phase='Failed';UpdatedUtc=[DateTime]::UtcNow.ToString('o');Error=$_.Exception.Message}}
finally{$gate.Dispose()}
