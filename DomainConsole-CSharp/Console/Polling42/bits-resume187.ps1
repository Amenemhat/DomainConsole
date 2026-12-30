$ErrorActionPreference='Stop'
$ProgressPreference='SilentlyContinue'
$request=@@REQUEST@@ | ConvertFrom-Json -ErrorAction Stop

if($request.Verb611){
 $r=$request
 $lock611=$null;$held611=$false
 try{
  if(![Security.Principal.WindowsIdentity]::GetCurrent().IsSystem){throw 'Не подтверждён контекст SYSTEM'}
  if($r.Verb611 -eq 'Observe'){
   $key='HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate'
   $list=@(foreach($j in Get-BitsTransfer -AllUsers -ErrorAction Stop){
    if($j.DisplayName -ne 'WU Client Download'){continue}
    $f=@($j.FileList)
    @{Id=[string]$j.JobId;State=[string]$j.JobState;Files=$f.Count;SystemOwned=(Test-DcSystem061 $j.OwnerAccount);
      Total=$(if($j.BytesTotal -lt [long]::MaxValue){[long]$j.BytesTotal});Received=[long]$j.BytesTransferred;
      CreatedUtc=$j.CreationTime.ToUniversalTime().ToString('o');ModifiedUtc=$j.ModificationTime.ToUniversalTime().ToString('o');
      LocalName=[string]$f[0].LocalName;RemoteName=[string]$f[0].RemoteName;Priority=[string]$j.Priority;
      Error=[string]$j.ErrorDescription;Context611=[string]$j.ErrorContextDescription;
      Code=$(if($j.Error.ErrorCode){'0x'+([int]$j.Error.ErrorCode).ToString('X8')}else{''})}
   })
   $msg=@{Downloads=$list;CollectedUtc=[datetime]::UtcNow.ToString('o');InstallerRead221=$false;
      PolicySource=[string](Get-ItemProperty $key -ErrorAction SilentlyContinue).WUServer;
      UseWsus=((Get-ItemProperty "$key\AU" -ErrorAction SilentlyContinue).UseWUServer -eq 1)}|ConvertTo-Json -Compress -Depth 6
  }elseif($r.Verb611 -in 'ServerJobs','ServerErrors'){
   $entries=@(foreach($j in Get-BitsTransfer -AllUsers -ErrorAction Stop){
    if($j.DisplayName -notmatch 'WSUS|Update Services'){continue}
    $files=@($j.FileList)
    $info=''
    if($r.Verb611 -eq 'ServerErrors' -and $j.JobState -in 'TransientError','Error'){
     $info=(& "$env:windir\System32\bitsadmin.exe" /GetError ('{'+$j.JobId+'}') 2>&1|Out-String -Width 2048).Trim()
    }
    @{Id=[string]$j.JobId;State=[string]$j.JobState;Priority=[string]$j.Priority;Files=$files.Count;
      Received=[long]$j.BytesTransferred;Total=$(if($j.BytesTotal -lt [long]::MaxValue){[long]$j.BytesTotal});
      RemoteName=[string]$files[0].RemoteName;LocalName=[string]$files[0].LocalName;
      Error=([string]$j.ErrorDescription+' '+$j.ErrorContextDescription+' '+$info).Trim()}
   })
   $msg=ConvertTo-Json -InputObject $entries -Depth 4 -Compress
  }elseif($r.Verb611 -eq 'History'){
   $ids=@($r.Ids|ForEach-Object {([guid]$_).ToString('D')})
   $msg=& {
    $search=New-Object  -ComObject Microsoft.Update.Searcher;$total=$search.GetTotalHistoryCount();$count=[Math]::Min(500,$total);$items=@();if($count -gt 0){$items=@($search.QueryHistory(0,$count)|Where-Object {$ids -contains [string]$_.UpdateIdentity.UpdateID}|ForEach-Object {@{Id=[string]$_.UpdateIdentity.UpdateID;Revision=[int]$_.UpdateIdentity.RevisionNumber;Date=[DateTime]::SpecifyKind($_.Date,[DateTimeKind]::Utc).ToString('o');HResult=[int]$_.HResult;UnmappedResult=[int]$_.UnmappedResultCode;ResultCode=[int]$_.ResultCode;Operation=[int]$_.Operation;Initiator54=[string]$_.ClientApplicationID;Title54=[string]$_.Title}})};@{History=@($items);Limit=$count;Total=$total}|ConvertTo-Json -Depth 5 -Compress
   }
  }elseif($r.Verb611 -eq 'Diagnostics'){
   $dcSelectedBits187='';if($r.Id){$dcSelectedBits187=([guid]$r.Id).ToString('D')}
   $dcBitsDiagnostics187=$true
   if($r.Recent){$dcRecent066=$dcSelectedBits187;$dcAt066=$r.Recent.At;$dcReceived066=$r.Recent.Received;$dcDelta066=$r.Recent.Delta}
   $msg=& {

$dcReadOnly37=$true
$ProgressPreference='SilentlyContinue'
Get-Service bits,wuauserv,UsoSvc|Select-Object Name,Status,StartType|Format-Table -AutoSize
try {Import-Module BitsTransfer -ErrorAction Stop;$jobs=@(Get-BitsTransfer -AllUsers -ErrorAction Stop|Where-Object {$_.DisplayName -eq 'WU Client Download' -and (!$dcSelectedBits187 -or $_.JobId -eq $dcSelectedBits187)}|Select-Object -First 8)}catch{Write-Output ('Снимок BITS недоступен: '+$_.Exception.Message);$jobs=@()}
if($dcSelectedBits187){$jobs=@($jobs|Where-Object JobId -eq $dcSelectedBits187)}
foreach($failed611 in $jobs){
 if($failed611.JobState -notin 'TransientError','Error'){continue}
 "Ошибка BITS · $($failed611.JobId) · $($failed611.ErrorContextDescription)"
 try{
  & "$env:windir\System32\bitsadmin.exe" /GetError ('{'+([guid]$failed611.JobId).ToString('D')+'}') 2>&1|Out-String -Width 2048
 }catch{"Код и файл недоступны · "+$_.Exception.Message}
}
if(!$jobs.Count){'Заданий BITS Windows Update не найдено.'}
$before=@{}
foreach($j in $jobs){$before[[string]$j.JobId]=[decimal]$j.BytesTransferred;'BITS '+$j.JobId+'; состояние: '+$j.JobState+'; приоритет: '+$j.Priority+'; получено: '+$j.BytesTransferred+'; размер: '+$(if($j.BytesTotal -eq [uint64]::MaxValue){'неизвестен'}else{$j.BytesTotal});'Создано: '+$j.CreationTime+'; изменено: '+$j.ModificationTime+'; политика стоимости: '+$j.TransferPolicy;if($j.ErrorDescription){'Ошибка BITS: '+$j.ErrorDescription};$j.FileList|Select-Object -First 1|ForEach-Object {'Источник: '+$_.RemoteName;'Файл: '+$_.LocalName}}
if($dcRecent066 -and $jobs.Count -eq 1 -and $jobs[0].JobId -eq $dcRecent066 -and
   $jobs[0].BytesTransferred -eq $dcReceived066 -and [DateTimeOffset]::Parse($dcAt066) -ge [DateTimeOffset]::UtcNow.AddSeconds(-30)){
 'По двум последним снимкам BITS · прирост '+$dcDelta066+' байт · '+$dcAt066
}elseif($jobs.Count){Start-Sleep -Seconds 10;try{$after=@(Get-BitsTransfer -AllUsers -ErrorAction Stop)}catch{'Второй снимок BITS не получен: '+$_.Exception.Message;$after=$null};if($null -ne $after){foreach($j in $jobs){$fresh=$after|Where-Object JobId -eq $j.JobId;if($fresh){$change=[decimal]$fresh.BytesTransferred-$before[[string]$j.JobId];'Повторный снимок '+$j.JobId+' · '+$fresh.JobState+' · прирост '+$change+' байт';if($fresh.ErrorDescription){'Ошибка BITS: '+$fresh.ErrorDescription};if($fresh.Error){'Код ошибки BITS: 0x'+([int]$fresh.Error.ErrorCode).ToString('X8')}}else{'Задание '+$j.JobId+' больше не найдено; результат проверяется в Windows Update.'}}}}
if($dcBitsDiagnostics187){
 '## Политика BITS и диск'
 Get-ItemProperty 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\BITS' -ErrorAction SilentlyContinue|Select-Object EnableBITSMaxBandwidth,MaxTransferRateOnSchedule,MaxTransferRateOffSchedule,MaxBandwidthValidFrom,MaxBandwidthValidTo,UseSystemMaximum,MaxDownloadTime|Format-List|Out-String
 Get-CimInstance Win32_LogicalDisk -Filter ('DeviceID="'+$env:SystemDrive+'"')|Select-Object DeviceID,FreeSpace,Size|Format-List|Out-String
 '## Сеансы BITS'
 $transfers=@{}
 try{
  Get-WinEvent -FilterHashtable @{LogName='Microsoft-Windows-Bits-Client/Operational';Id=59,60,61;StartTime=(Get-Date).AddHours(-4)} -MaxEvents 512 -ErrorAction Stop|Sort-Object TimeCreated|ForEach-Object {
   $data=@{}
   foreach($v in ([xml]$_.ToXml()).Event.EventData.Data){$data[$v.Name]=$v.'#text'}
   $jid=([string]$data.Id).Trim('{}')
   if($jid -and $jid -in @($jobs.JobId|ForEach-Object {[string]$_})){
    $key=$jid+'/'+$data.transferId
    $status611=$data.status
    if(!$status611){$status611=$data.errorCode}
    if(!$status611){$status611=$data.hresult}
    $delta='';if($_.Id -eq 59){$transfers[$key]=$data.bytesTransferred}
    if($_.Id -eq 60 -and $transfers.ContainsKey($key)){$delta=' прирост '+([long]$data.bytesTransferred-[long]$transfers[$key])}
    "$($_.TimeCreated) $key событие $($_.Id) байт $($data.bytesTransferred) статус $status611 $delta"
   }
  }
 }catch{$_.Exception.Message}
 '## События BITS и Windows Update'
 foreach($log in 'Microsoft-Windows-Bits-Client/Operational','Microsoft-Windows-WindowsUpdateClient/Operational'){
  try{Get-WinEvent -FilterHashtable @{LogName=$log;StartTime=(Get-Date).AddHours(-2)} -MaxEvents 40 -ErrorAction Stop|Where-Object {!$dcSelectedBits187 -or $log -like '*WindowsUpdateClient*' -or @(([xml]$_.ToXml()).Event.EventData.Data|Where-Object {$_.Name -eq "Id" -and $_."#text".Trim("{}") -eq $dcSelectedBits187}).Count -gt 0}|Select-Object -First 10 TimeCreated,Id,Message|Format-List|Out-String}catch{'События не получены · '+$log+' · '+$_.Exception.Message}
 }
 if($jobs.Count -eq 1 -and (Test-DcSystem061 $jobs[0].OwnerAccount)){
  '## Источник WSUS · проба диапазона'
  try{
   $uri=[uri]($jobs[0].FileList|Select-Object -First 1).RemoteName
   $key='HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate'
   $policy=[uri](Get-ItemProperty -LiteralPath $key -ErrorAction Stop).WUServer
   if((Get-ItemProperty -LiteralPath (Join-Path $key 'AU') -ErrorAction Stop).UseWUServer -ne 1 -or !$uri.IsAbsoluteUri -or !$policy.IsAbsoluteUri -or $uri.Scheme -notin 'http','https' -or $uri.UserInfo -or $uri.Scheme -ne $policy.Scheme -or $uri.Host -ne $policy.Host -or $uri.Port -ne $policy.Port -or !$uri.AbsolutePath.StartsWith('/Content/',[StringComparison]::OrdinalIgnoreCase)){throw 'URL выбранного файла не принадлежит действующему WSUS'}
   $request=[Net.HttpWebRequest]::Create($uri);$request.AllowAutoRedirect=$false;$request.Timeout=5000;$request.ReadWriteTimeout=5000;$request.AddRange(0,65535)
   $watch=[Diagnostics.Stopwatch]::StartNew();$response=$request.GetResponse()
   try{'HTTP '+[int]$response.StatusCode+' · Content-Range '+$response.Headers['Content-Range']+' · ответ за '+$watch.ElapsedMilliseconds+' мс'}finally{$response.Close();$request.Abort()}
  }catch{'Проба HTTP: '+$_.Exception.Message}
  'Проба читает заголовки в контексте диагностической команды; прокси и скорость BITS проверяются отдельно.'
 }
}
'Сравните этот замер с последней точкой штатного наблюдения перед выбором восстановления.'
try{'Установщик WUA занят: '+(New-Object -ComObject Microsoft.Update.Installer).IsBusy}catch{'Состояние установщика неизвестно: '+$_.Exception.Message}
Get-CimInstance Win32_Process -Filter "Name='MRT.exe' OR Name='MsMpEng.exe' OR Name='TiWorker.exe'"|Select-Object Name,ProcessId,ParentProcessId,CreationDate|Format-Table -AutoSize
Get-WinEvent -FilterHashtable @{LogName='System';Id=7031,7034;StartTime=(Get-Date).AddHours(-2)} -MaxEvents 10 -ErrorAction SilentlyContinue|Format-List TimeCreated,Message
$p=Join-Path $env:windir 'debug\mrt.log';if(Test-Path $p){Get-Content $p -Tail 30}

   }|Out-String -Width 280
  }else{
   if($r.Verb611 -notin 'Priority','Restore','Delete','ServerResume'){throw 'Неизвестная команда SYSTEM'}
   $id=[guid]$r.Id
   $lock611=[Threading.Mutex]::new($false,('Global\DomainConsole-BitsResume-'+$id.ToString('N')))
   try{$held611=$lock611.WaitOne(0)}catch [Threading.AbandonedMutexException]{$held611=$true}
   if(!$held611){throw 'Эта передача уже обрабатывается'}
   function Read-One611 {Get-BitsTransfer -AllUsers -ErrorAction Stop|Where-Object JobId -eq $id}
   $j=Read-One611
   $f=@($j.FileList)
   if(!$j -or $f.Count -ne 1 -or $f[0].RemoteName -cne $r.RemoteName -or $f[0].LocalName -ne $r.LocalName -or
      $j.BytesTotal -ne $r.Total -or $j.Priority -ne $r.Priority){throw 'Изменились параметры выбранного файла'}
   if($r.Verb611 -eq 'ServerResume'){
    if(!$r.Confirmed -or $j.JobState -ne $r.State -or $j.JobState -notin 'Suspended','TransientError','Error' -or
       $j.DisplayName -notmatch 'WSUS|Update Services' -or $j.BytesTransferred -ne $r.Received){throw 'Передача сервера изменилась'}
    Resume-BitsTransfer -BitsJob $j -Asynchronous -ErrorAction Stop|Out-Null
    $msg="SYSTEM · $id · запрос принят · "+(Read-One611).JobState
   }else{
    $key='HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate'
    $source=[uri](Get-ItemProperty $key).WUServer
    if($j.DisplayName -ne 'WU Client Download' -or !(Test-DcSystem061 $j.OwnerAccount) -or
       $j.JobState -notin 'Queued','Connecting','Transferring','TransientError','Suspended','Error' -or
       ($j.JobState -eq 'Suspended' -and $r.State -ne 'Suspended') -or
       $source -ne [uri]$r.PolicySource -or $source.Authority -ne ([uri]$r.RemoteName).Authority -or
       (Get-ItemProperty "$key\AU").UseWUServer -ne 1){throw 'Владелец, состояние или источник WSUS изменились'}
    $path611=Join-Path $env:ProgramData 'DomainConsoleCSharp\Controls'
    $save611=Join-Path $path611 ('priority-'+$id+'.json')
    foreach($part in @($path611,$save611)){
     if((Test-Path -LiteralPath $part) -and ((Get-Item -LiteralPath $part -Force).Attributes -band [IO.FileAttributes]::ReparsePoint)){throw 'Ссылка вместо записи приоритета'}
    }
    if($r.Verb611 -eq 'Delete'){
     if(!$r.Confirmed -or $j.JobState -ne $r.State -or $j.BytesTransferred -ne $r.Received){throw 'Удаление отменено, снимок изменился'}
     Remove-BitsTransfer -BitsJob $j -Confirm:$false -ErrorAction Stop
     if(Read-One611){throw 'Удаление не подтверждено'}
     Remove-Item -LiteralPath $save611 -Force -ErrorAction SilentlyContinue
     $msg="SYSTEM · $id · удаление подтверждено"
    }else{
     $priority=[string]$r.Desired
     if($r.Verb611 -eq 'Restore'){
      $old=Get-Content -LiteralPath $save611 -Raw|ConvertFrom-Json
      if([guid]$old.Id -ne $id){throw 'Не найден исходный приоритет'}
      $priority=[string]$old.Priority
     }
     if($priority -notin 'Foreground','High','Normal','Low'){throw 'Недопустимый приоритет'}
     if(!(Test-Path -LiteralPath $save611)){
      New-Item $path611 -ItemType Directory -Force|Out-Null
      @{Id=[string]$id;Priority=[string]$j.Priority;ChangedUtc=[DateTime]::UtcNow.ToString('o')}|ConvertTo-Json|Set-Content -LiteralPath $save611 -Encoding UTF8
     }
     if($r.Verb611 -eq 'Priority'){
      $prior611=Get-Content -LiteralPath $save611 -Raw|ConvertFrom-Json
      if($prior611.Initiator -eq 'Auto611'){
       $prior611.Initiator='Manual'
       $prior611|ConvertTo-Json|Set-Content -LiteralPath $save611 -Encoding UTF8
      }
     }
     if($j.Priority -ne $priority){Set-BitsTransfer -BitsJob $j -Priority $priority -ErrorAction Stop|Out-Null}
     $check=Read-One611
     if(!$check -or $check.Priority -ne $priority){throw 'Приоритет не подтверждён'}
     if($r.Verb611 -eq 'Restore'){Remove-Item -LiteralPath $save611 -Force}
     $msg="SYSTEM · $id · $($r.Priority) → $priority · $($check.JobState) · $($check.BytesTransferred) байт · $($check.Priority)"
    }
   }
  }
  @{Ok=$true;Message=[string]$msg}|ConvertTo-Json -Compress
 }catch{
  @{Ok=$false;Message="SYSTEM · $($r.Verb611) · $($r.Id) · 0x$($_.Exception.GetBaseException().HResult.ToString('X8')) · $($_.Exception.Message)"}|ConvertTo-Json -Compress
 }finally{if($held611){$lock611.ReleaseMutex()};if($lock611){$lock611.Dispose()}}
 return
}
$priorityNote611=''
$attemptNumber=0

function Reply([string]$message,[bool]$awaitGrowth=$false) {
    @{Message=($message+$priorityNote611);Id=$request.Id;Received=$request.Received;AwaitGrowth=$awaitGrowth;Attempt=$attemptNumber;CollectedUtc=[DateTime]::UtcNow.ToString('o')} | ConvertTo-Json -Compress
}

function Owns-BitsJob($job) {
    if ($job.DisplayName -ne 'WU Client Download') { return $false }
    try {
        return (Test-DcSystem061 $job.OwnerAccount)
    } catch { return $false }
}

function Same-Transfer($job) {
    $files=@($job.FileList)
    return ($files.Count -eq 1 -and [uri]$files[0].RemoteName -eq $url -and
        $files[0].LocalName -eq [string]$request.LocalName)
}

function Matching-Files($job) {
    foreach ($file in @($job.FileList)) {
        $other=$null
        if (([uri]::TryCreate([string]$file.RemoteName,[UriKind]::Absolute,[ref]$other) -and $other -eq $url) -and
            $file.LocalName -eq [string]$request.LocalName) { return $true }
    }
    return $false
}

function Confirm-Leader611($all){
    $group=@($all|Where-Object {Matching-Files $_})
    if($group.Count -eq 1){return $group[0].JobId -eq $id}
    if(!$request.Proof -or $request.Proof.Id -ne $request.Id -or $group.Count -lt 2){return $false}
    $levels=@('Low','Normal','High','Foreground')
    $leader=@($group|Where-Object JobId -eq $id)
    if($leader.Count -ne 1 -or $leader[0].BytesTransferred -le 0){return $false}
    $rank=[array]::IndexOf($levels,[string]$leader[0].Priority)
    foreach($part in $group){
        if(!(Owns-BitsJob $part) -or !(Same-Transfer $part) -or $part.BytesTotal -ne $request.Total){return $false}
        if($part.JobId -eq $id){continue}
        $other=[array]::IndexOf($levels,[string]$part.Priority)
        if($other -lt 0 -or $other -gt $rank -or $part.JobState -ne 'Queued' -or
           $part.BytesTransferred -ge $leader[0].BytesTransferred){return $false}
    }
    return $true
}
function Confirm-ActiveUpdate($folder) {
    $operation=[guid]::Empty
    if (![guid]::TryParse([string]$request.Operation,[ref]$operation) -or $operation -eq [guid]::Empty) { return $false }
    $jobFolder=Join-Path $folder $operation.ToString('D')
    $statusPath=Join-Path $jobFolder 'status.json'
    foreach ($path in $folder,$jobFolder,$statusPath) {
        if (!(Test-Path -LiteralPath $path) -or ((Get-Item -LiteralPath $path -Force).Attributes -band [IO.FileAttributes]::ReparsePoint)) {
            return $false
        }
    }
    $state=Read-DcText061 $statusPath | ConvertFrom-Json
    if($request.Ended068){
        $age068=[datetimeoffset]::UtcNow-([datetimeoffset]$request.At068)
        if($age068.TotalSeconds -lt 0 -or $age068.TotalSeconds -ge 90 -or $state.Id -ne $request.Operation -or
           !$state.Ended -or $state.Status -notin 'Failed','CompletedWithErrors','InterventionRequired' -or
           $state.StopStatus -or $state.RebootRequired -or !$state.ManagedSource54 -or $state.ServiceRecoveryError47 -or
           $state.RestoreStatus -in 'Pending','Running','InterventionRequired' -or
           $state.DiagnosticStatus -in 'Pending','Running','LegacyRunning'){return $false}
        $spec=Read-DcText061 (Join-Path $jobFolder 'job.json')|ConvertFrom-Json -ErrorAction Stop
        if($spec.Id -ne $state.Id -or !$spec.ConsoleId37 -or $spec.ConsoleId37 -ne $request.Owner068){return $false}
        $ctrlPath068=Join-Path $folder 'control37.json'
        if(Test-Path -LiteralPath $ctrlPath068){
            $ctrl=Read-DcText061 $ctrlPath068|ConvertFrom-Json -ErrorAction Stop
            if($ctrl.Protocol -ne 1 -or ($ctrl.OwnerId -and $ctrl.OwnerId -ne $request.Owner068) -or
               ($ctrl.PlanId -and $ctrl.PlanId -ne $spec.PlanId37) -or @($ctrl.JobIds|Where-Object{$_ -ne $state.Id}).Count){return $false}
        }
        foreach($step612 in @($state.Plan612)){
            if($step612.StartedInstall -and $step612.Transfer -eq $request.Id -and
               $step612.Id -eq $request.Proof.UpdateId -and $step612.Revision -eq $request.Proof.Revision){return $false}
        }
        $old=$state.LastTransfer068
        return ($old -and $old.Id -eq $request.Id -and $old.UpdateId -eq $request.Proof.UpdateId -and
          $old.Revision -gt 0 -and $old.Revision -eq $request.Proof.Revision -and $old.LocalName -eq $request.LocalName -and
          $old.Url -eq $request.RemoteName -and $old.PolicySource -eq $request.PolicySource -and $old.SystemOwned)
    }
    $proof=$state.ManagedBits187
    if (!$request.Local068 -and $state.LocalRecovery068) { return $false }
    if ($state.Id -ne $operation.ToString('D') -or $state.StopStatus -or $state.Ended -or
        $state.Status -ne 'Running' -or $state.ManagedSource54 -ne $true -or !$proof -or
        [guid]$proof.Id -ne $id -or [guid]$proof.UpdateId -ne [guid]$request.Proof.UpdateId -or
        $proof.Revision -lt 1 -or $proof.Revision -ne $request.Proof.Revision -or [uri]$proof.Url -ne $url) { return $false }
    $seen=[DateTimeOffset]$proof.ObservedUtc
    if ($seen -gt [DateTimeOffset]::UtcNow -or [DateTimeOffset]::UtcNow-$seen -ge [TimeSpan]::FromSeconds(90)) { return $false }
    $executor=Get-Process -Id ([int]$state.ExecutorPid37) -ErrorAction SilentlyContinue
    if (!$executor -or $executor.ProcessName -ne 'DomainConsole.Agent') { return $false }
    return ([Math]::Abs(($executor.StartTime.ToUniversalTime()-([datetime]$state.ExecutorStarted37).ToUniversalTime()).TotalSeconds) -lt 2)
}

function Report-LocalWindowsUpdate([datetime]$after) {
    try {
        $session=New-Object -ComObject Microsoft.Update.Session
        if ($request.Proof -and $request.Proof.UpdateId -and $request.Proof.Revision -gt 0) {
            $searcher=$session.CreateUpdateSearcher()
            $limit=[Math]::Min(20,$searcher.GetTotalHistoryCount())
            if ($limit -gt 0) {
                $result=@($searcher.QueryHistory(0,$limit) | Where-Object {
                    $_.Operation -eq 1 -and $_.Date.ToUniversalTime() -ge $after -and
                    $_.UpdateIdentity.UpdateID -eq [string]$request.Proof.UpdateId -and
                    $_.UpdateIdentity.RevisionNumber -eq [int]$request.Proof.Revision
                } | Select-Object -First 1)
                if ($result.Count) {
                    return ('Локальная история Windows Update · код результата '+$result[0].ResultCode+
                        ', HRESULT 0x'+([int]$result[0].HResult).ToString('X8')+'.')
                }
            }
        }
        if ($session.CreateUpdateInstaller().IsBusy) { return 'Установщик Windows Update занят. Итог этого пакета уточняется.' }
        return 'Локальный результат Windows Update пока не подтверждён.'
    } catch {
        $errorCode=([int]$_.Exception.GetBaseException().HResult).ToString('X8')
        if ($errorCode -eq '80240009') { return 'Windows Update занят другой операцией (0x80240009). Дождитесь её завершения.' }
        return ('Ошибка отдельной проверки Windows Update · HRESULT 0x'+$errorCode+' · '+$_.Exception.Message)
    }
}

$id=[guid]::Empty
$url=$null
$policy=$null
if (![guid]::TryParse([string]$request.Id,[ref]$id) -or $id -eq [guid]::Empty -or
    ![uri]::TryCreate([string]$request.RemoteName,[UriKind]::Absolute,[ref]$url) -or
    ![uri]::TryCreate([string]$request.PolicySource,[UriKind]::Absolute,[ref]$policy) -or
    $url.Scheme -notin 'http','https' -or $url.Scheme -ne $policy.Scheme -or $url.Host -ne $policy.Host -or
    $url.Port -ne $policy.Port -or $url.UserInfo -or $url.Query -or $url.Fragment -or !$url.AbsolutePath.StartsWith('/Content/',[StringComparison]::OrdinalIgnoreCase)) {
    Reply 'Пропущено · источник выбранного задания WSUS не подтверждён.'
    return
}
$mutex=[Threading.Mutex]::new($false,('Global\DomainConsole-BitsResume-'+$id.ToString('N')))
$locked=$false
try {
    try { $locked=$mutex.WaitOne(0) } catch [Threading.AbandonedMutexException] { $locked=$true }
    if (!$locked) { Reply 'Запрос для этого задания BITS уже выполняется.'; return }
    $policyKey='HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate'
    if ((Get-ItemProperty -LiteralPath (Join-Path $policyKey 'AU')).UseWUServer -ne 1 -or
        [uri](Get-ItemProperty -LiteralPath $policyKey).WUServer -ne $policy) {
        Reply 'Пропущено · политика WSUS изменилась.'
        return
    }
    Import-Module BitsTransfer -ErrorAction Stop
    $transfers=@(Get-BitsTransfer -AllUsers -ErrorAction Stop)
    $jobs=@($transfers | Where-Object JobId -eq $id)
    if ($jobs.Count -ne 1) { Reply 'Пропущено · выбранное задание исчезло или не определяется однозначно.'; return }
    $job=$jobs[0]
    if (!(Owns-BitsJob $job) -or !(Same-Transfer $job) -or
        ($request.Automatic -and !(Confirm-Leader611 $transfers))) {
        Reply 'Пропущено · изменился состав передачи или обнаружен дубль.'
        return
    }
    if($request.Head067){
        if($request.Automatic -or $url.AbsolutePath -notmatch '^/Content/[0-9a-f]{2}/[0-9a-f]{32,64}\.[a-z0-9]{1,10}$'){
            Reply 'Не подтверждён путь файла WSUS. Проверка не выполнялась.'
            return
        }
        $response067=$null
        try{
            $head067=[Net.HttpWebRequest]::Create($url)
            $head067.Method='HEAD'
            $head067.Timeout=7000
            $head067.AllowAutoRedirect=$false
            $head067.UseDefaultCredentials=$false
            $head067.Proxy=$null
            $response067=$head067.GetResponse()
            Reply ('HEAD · HTTP '+[int]$response067.StatusCode+' · содержимое не скачивалось')
        }catch{
            $response067=$_.Exception.GetBaseException().Response
            if($response067){Reply ('HEAD · HTTP '+[int]$response067.StatusCode)}
            else{Reply ('HEAD · '+$_.Exception.GetBaseException().Message)}
        }finally{if($response067){$response067.Close()}}
        return
    }
    if($request.Network611 -and ($job.JobState -ne 'TransientError' -or
       !$job.Error -or ('{0:X8}' -f [int]$job.Error.ErrorCode) -ne '80200010')){
        Reply 'Причина сетевой ошибки изменилась. Передача сохранена.'
        return
    }
    if(($request.Automatic -and $job.JobState -eq 'TransientError' -or
       $job.Error -and ('{0:X8}' -f [int]$job.Error.ErrorCode) -eq '80070003') -and
       !(Test-Path -LiteralPath (Split-Path -Parent $request.LocalName) -PathType Container)){
        Reply 'Нет каталога назначения. Проверьте временный файл и удалите повреждённое задание по GUID для новой загрузки Windows Update.'
        return
    }
    $modified=$job.ModificationTime.ToUniversalTime()
    $unknown067=($null -eq $request.Total -and $job.JobState -eq 'TransientError' -and [decimal]$job.BytesTotal -eq [decimal][uint64]::MaxValue)
    if($job.JobState -eq 'TransientError' -and ($unknown067 -or ($job.Error -and ('{0:X8}' -f [int]$job.Error.ErrorCode) -eq '80200010'))){
        if($request.Automatic -and $unknown067){Reply 'Ожидается восстановление сети BITS. Повтор не создан.';return}
        if(!@(Get-NetConnectionProfile -ErrorAction Stop | Where-Object { $_.IPv4Connectivity -in 'Subnet','LocalNetwork','Internet' -or $_.IPv6Connectivity -in 'Subnet','LocalNetwork','Internet' }).Count){
            Reply 'Сетевой профиль пока не подтверждает связь BITS. Задание сохранено.';return
        }
    }
    if ($job.Error -and ('{0:X8}' -f [int]$job.Error.ErrorCode) -eq '8020003E') {
        Reply 'BITS откладывает передачу по политике · 0x8020003E.'
        return
    }
    $reconnect=((!$request.Automatic -or $request.Local068 -or $request.Ended068 -or $request.Proof) -and $request.State -eq 'Transferring' -and $job.JobState -eq 'Transferring')
    if ([decimal]$job.BytesTransferred -gt [decimal]$request.Received) {
        Reply 'Скачивание уже продолжается. Передача сохранена.'
        return
    }
    $observedRetry=$false
    if ($job.JobState -ne $request.State -or (!$reconnect -and !$observedRetry -and $job.JobState -notin 'Suspended','Queued','TransientError') -or
        [decimal]$job.BytesTransferred -lt [decimal]$request.Received -or (!$unknown067 -and [decimal]$job.BytesTotal -ne [decimal]$request.Total) -or
        [decimal]$job.BytesTransferred -ge [decimal]$job.BytesTotal -or
        (!$reconnect -and [decimal]$job.BytesTransferred -ne [decimal]$request.Received)) {
        Reply 'Пропущено · состояние или байты передачи изменились. Обновите снимок.'
        return
    }
    if (!$request.Automatic -and $job.JobState -eq 'Queued' -and $request.ManualJobAgeMinutes) {
        $minutes=[int]$request.ManualJobAgeMinutes
        if ($minutes -lt 5 -or $minutes -gt 180 -or $job.CreationTime -isnot [DateTime] -or
            $job.CreationTime -eq [DateTime]::MinValue -or $modified -lt $job.CreationTime.ToUniversalTime() -or
            [DateTime]::UtcNow-$modified -lt [TimeSpan]::FromMinutes($minutes)) {
            Reply 'Пропущено · BITS на клиенте не подтвердил нужное время без изменений.'
            return
        }
    }
    if ((New-Object -ComObject Microsoft.Update.Installer).IsBusy -or (Test-DcServicing231)) {
        Reply 'Пропущено · обнаружена установка или обслуживание Windows.'
        return
    }

    if ($request.Automatic) {
        $root=Join-Path $env:ProgramData 'DomainConsoleCSharp'
        $permitted068=$job.JobState -eq 'Queued' -or (($request.Local068 -or $request.Ended068 -or $request.Proof) -and $job.JobState -in 'Transferring','TransientError')
        if (!$permitted068 -or !(Confirm-ActiveUpdate $root) -or
            (Test-Path -LiteralPath (Join-Path $root ($request.Operation+'\stop-now.flag')))) {
            Reply 'Пропущено · текущее скачивание выбранного пакета не подтверждено.'
            return
        }
        $controls=Join-Path $root 'BitsResume'
        if (!(Test-Path -LiteralPath $controls)) { New-Item -Path $controls -ItemType Directory -Force | Out-Null }
        if ((Get-Item -LiteralPath $controls -Force).Attributes -band [IO.FileAttributes]::ReparsePoint) {
            throw 'Каталог попыток BITS является ссылкой.'
        }
        $marker=Join-Path $controls ($id.ToString('N')+'.attempt')
        # The GUID mutex also covers legacy marker migration and the byte checkpoint.
        $previousBytes=-1L
        $recent610=$false
        $nextNumber=1
        foreach ($checkpoint in @($marker,(Join-Path $controls ($id.ToString('N')+'.retry')))) {
            if (!(Test-Path -LiteralPath $checkpoint)) { continue }
            if ((Get-Item -LiteralPath $checkpoint -Force).Attributes -band [IO.FileAttributes]::ReparsePoint) {
                throw 'Отметка предыдущей попытки BITS является ссылкой.'
            }
            if ([IO.File]::GetLastWriteTimeUtc($checkpoint) -gt [DateTime]::UtcNow.AddMinutes(-15)) { $recent610=$true }
            $saved=[IO.File]::ReadAllText($checkpoint).Trim()
            if ($saved -notmatch '^([0-9]+)(?:,([0-9]+))?$') { throw 'Повреждена отметка BITS.' }
            $previousBytes=[Math]::Max($previousBytes,[long]$Matches[1])
            $number=if ($Matches[2]) { [int]$Matches[2] } elseif ($checkpoint -eq $marker) { 1 } else { 2 }
            $nextNumber=[Math]::Max($nextNumber,($number+1))
        }
        if ([decimal]$job.BytesTransferred -lt $previousBytes -or
            ([decimal]$job.BytesTransferred -eq $previousBytes -and ($recent610 -or $nextNumber -gt 2))) {
            $attemptNumber=$nextNumber-1
            Reply 'Автоматическая попытка уже была. Рост после неё не подтверждён.'
            return
        }
        if ([decimal]$job.BytesTransferred -gt $previousBytes) { $nextNumber=1 }
        $active=@($transfers | ForEach-Object { $_.JobId.ToString('N') })
        Get-ChildItem -LiteralPath $controls -File | Where-Object {
            $_.Extension -in '.attempt','.retry' -and
            $_.BaseName -match '^[0-9a-f]{32}$' -and $_.BaseName -notin $active -and
            $_.LastWriteTimeUtc -lt [DateTime]::UtcNow.AddDays(-30) -and !($_.Attributes -band [IO.FileAttributes]::ReparsePoint)
        } | Select-Object -First 16 | Remove-Item -ErrorAction SilentlyContinue
    }

    if ($request.Automatic -and
        ([decimal]$job.BytesTransferred -ne [decimal]$request.Received)) {
        Reply 'Передача изменилась. Восстановление пропущено.'
        return
    }
    if($request.Automatic){
        # Recheck the selected GUID immediately before changing its state.
        $last068=@(Get-BitsTransfer -AllUsers -ErrorAction Stop | Where-Object {Matching-Files $_})
        $group611=$last068
        if($last068.Count -gt 1){
            foreach($peer611 in $last068){
                $seen611=@($transfers|Where-Object JobId -eq $peer611.JobId)
                if($seen611.Count -ne 1 -or $seen611[0].BytesTransferred -ne $peer611.BytesTransferred -or
                   $seen611[0].Priority -ne $peer611.Priority -or $seen611[0].JobState -ne $peer611.JobState){
                    Reply 'Состав или прогресс дублей изменился. Изменений нет.';return
                }
            }
        }
        if(!(Confirm-Leader611 $last068)){Reply 'Состав дублей изменился или выбор не подтверждён. Изменений нет.';return}
        if($last068.Count -gt 1){
            $tmp611=(& "$env:windir\System32\bitsadmin.exe" /gettemporaryname ('{'+$id+'}') 0|Out-String)
            $pattern611=[regex]::Escape([IO.Path]::GetDirectoryName($request.LocalName))+'\\BIT[\da-f]+\.tmp'
            if($tmp611 -notmatch $pattern611 -or !(Test-Path -LiteralPath $Matches[0] -PathType Leaf)){
                Reply 'Не подтверждён временный файл выбранной передачи.';return
            }
            $last068=@($last068|Where-Object JobId -eq $id)
        }
        if($last068.Count -ne 1 -or $last068[0].JobId -ne $id -or !(Owns-BitsJob $last068[0]) -or
           !(Same-Transfer $last068[0]) -or $last068[0].JobState -ne $request.State -or
           $last068[0].BytesTransferred -ne $request.Received -or $last068[0].BytesTotal -ne $request.Total -or
           (Test-Path -LiteralPath (Join-Path $root ($request.Operation+'\stop-now.flag')))){
            Reply 'Передача изменилась перед продолжением. Изменений нет.'
            return
        }
        $job=$last068[0]
    }
    $priorityNote611=''
    if($request.Automatic -and ($request.Foreground611 -or $request.LowerDuplicate611) -and
       [Security.Principal.WindowsIdentity]::GetCurrent().IsSystem){
        $extra611=$null;$held611=$false
        try{
            $pick611=$null
            if($request.Foreground611 -and $job.Priority -ne 'Foreground'){
                $pick611=$job;$desired611='Foreground'
            }elseif(!$request.Foreground611 -and $request.LowerDuplicate611 -and $group611.Count -eq 2 -and $job.Priority -in 'High','Normal'){
                $smaller611=$group611|Where-Object JobId -ne $id
                if($smaller611.Priority -eq $job.Priority -and $smaller611.BytesTransferred -lt $job.BytesTransferred){
                    $extra611=[Threading.Mutex]::new($false,('Global\DomainConsole-BitsResume-'+([guid]$smaller611.JobId).ToString('N')))
                    $held611=$extra611.WaitOne(0)
                    if($held611){
                     $pick611=$smaller611
                     $desired611=if($job.Priority -eq 'High'){'Normal'}else{'Low'}
                    }
                }
            }
            if($pick611){
                $dir611=Join-Path $root 'Controls'
                [void][IO.Directory]::CreateDirectory($dir611)
                $save611=Join-Path $dir611 ('priority-'+$pick611.JobId+'.json')
                if(!([IO.File]::GetAttributes($dir611) -band [IO.FileAttributes]::ReparsePoint) -and !(Test-Path -LiteralPath $save611)){
                    $data611=@{Initiator='Auto611';Reason='Stall';Leader=[string]$id;Id=[string]$pick611.JobId;Bytes=$job.BytesTransferred;
                      ChangedUtc=[DateTime]::UtcNow.ToString('o');Priority=[string]$pick611.Priority;Applied=$desired611}
                    $data611|ConvertTo-Json|Out-File -LiteralPath $save611 -Encoding UTF8 -NoClobber
                    Set-BitsTransfer -BitsJob $pick611 -Priority $desired611 -ErrorAction Stop|Out-Null
                    $priorityNote611=" · временный приоритет $($pick611.JobId) → $desired611"
                }
            }
        }catch{$priorityNote611=' · приоритет не подтверждён · '+$_.Exception.Message}
        finally{if($held611){$extra611.ReleaseMutex()};if($extra611){$extra611.Dispose()}}
    }
    $compensated234=$false
    $paused234=$false
    $before=[decimal]$job.BytesTransferred
    $changedAt=[DateTime]::UtcNow
    try {
        if ($job.JobState -in 'Queued','Transferring') { Suspend-BitsTransfer -BitsJob $job -Confirm:$false -ErrorAction Stop | Out-Null; $paused234=$true }
        Resume-BitsTransfer -BitsJob $job -Asynchronous -Confirm:$false -ErrorAction Stop | Out-Null
    } catch {
        $reason234=$_.Exception.Message
        # A pause made by this request belongs to us only while we hold the GUID mutex.
        if ($paused234) {
            try {
                $own234=Get-BitsTransfer -AllUsers -ErrorAction Stop | Where-Object JobId -eq $id
                if ($own234 -and $own234.JobState -eq 'Suspended' -and (Same-Transfer $own234) -and $own234.BytesTransferred -eq $before) {
                    Resume-BitsTransfer -BitsJob $own234 -Asynchronous -Confirm:$false -ErrorAction Stop | Out-Null
                    $compensated234=$true
                }
            } catch { $reason234+=' · Не удалось снять паузу консоли. Доступно ручное продолжение.' }
        }
        if (!$compensated234) {
            Reply ('BITS не подтвердил запрос продолжения · '+$reason234)
            return
        }
    }
    if ($request.Automatic) {
        $attemptNumber=$nextNumber
        $temp231=Join-Path $controls ([guid]::NewGuid().ToString('N')+'.tmp')
        try {
            [IO.File]::WriteAllText($temp231,([string]$before+','+$attemptNumber),[Text.Encoding]::ASCII)
            if ([IO.File]::Exists($marker)) { [IO.File]::Replace($temp231,$marker,($temp231+'.bak')); [IO.File]::Delete($temp231+'.bak') }
            else { [IO.File]::Move($temp231,$marker) }
        } finally { if ([IO.File]::Exists($temp231)) { [IO.File]::Delete($temp231) } }
    }
    if ($compensated234) { Reply 'После ошибки восстановлена передача, приостановленная консолью. Проверяем рост байтов.' $true; return }
    # One immediate receipt. Growth is confirmed by the next shared sample.
    try { $after=@(Get-BitsTransfer -AllUsers -ErrorAction Stop | Where-Object JobId -eq $id) }
    catch { Reply ('Запрос принят. Повторное чтение BITS не удалось · '+$_.Exception.Message) $true; return }
    if ($after.Count -eq 0) {
        Reply ('Запрос принят. Задание больше не видно в BITS. '+(Report-LocalWindowsUpdate $changedAt))
    } elseif ($after.Count -eq 1 -and (Same-Transfer $after[0]) -and [decimal]$after[0].BytesTransferred -gt $before) {
        Reply ('Передача продолжилась · получено '+([decimal]$after[0].BytesTransferred-$before)+' новых байт.')
    } elseif ($after.Count -eq 1 -and (Same-Transfer $after[0])) {
        Reply ('Запрос принят. Рост байтов пока не подтверждён · BITS '+$after[0].JobState+'.') $true
    } else { Reply 'Запрос принят. Текущее состояние выбранной передачи не подтверждено.' }
} finally {
    if ($locked) { $mutex.ReleaseMutex() }
    $mutex.Dispose()
}
