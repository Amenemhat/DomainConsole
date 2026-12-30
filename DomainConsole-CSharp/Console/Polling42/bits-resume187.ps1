$ErrorActionPreference='Stop'
$ProgressPreference='SilentlyContinue'
$request=@@REQUEST@@ | ConvertFrom-Json -ErrorAction Stop
$attemptNumber=0

function Reply([string]$message,[bool]$awaitGrowth=$false) {
    @{Message=$message;Id=$request.Id;Received=$request.Received;AwaitGrowth=$awaitGrowth;Attempt=$attemptNumber;CollectedUtc=[DateTime]::UtcNow.ToString('o')} | ConvertTo-Json -Compress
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
        ($request.Automatic -and @($transfers | Where-Object { Matching-Files $_ }).Count -ne 1)) {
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
    if($job.Error -and ('{0:X8}' -f [int]$job.Error.ErrorCode) -eq '80070003' -and
       !(Test-Path -LiteralPath (Split-Path -Parent $request.LocalName) -PathType Container)){
        Reply 'Нет каталога назначения. Проверьте временный файл и удалите повреждённое задание по GUID для новой загрузки Windows Update.'
        return
    }
    $modified=$job.ModificationTime.ToUniversalTime()
    $unknown067=($null -eq $request.Total -and $job.JobState -eq 'TransientError' -and [decimal]$job.BytesTotal -eq [decimal][uint64]::MaxValue)
    if($job.JobState -eq 'TransientError' -and ($unknown067 -or ($job.Error -and ('{0:X8}' -f [int]$job.Error.ErrorCode) -eq '80200010'))){
        if($request.Automatic){Reply 'Ожидается восстановление сети BITS. Повтор не создан.';return}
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
        if($last068.Count -ne 1 -or $last068[0].JobId -ne $id -or !(Owns-BitsJob $last068[0]) -or
           !(Same-Transfer $last068[0]) -or $last068[0].JobState -ne $request.State -or
           $last068[0].BytesTransferred -ne $request.Received -or $last068[0].BytesTotal -ne $request.Total -or
           (Test-Path -LiteralPath (Join-Path $root ($request.Operation+'\stop-now.flag')))){
            Reply 'Передача изменилась перед продолжением. Изменений нет.'
            return
        }
        $job=$last068[0]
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
