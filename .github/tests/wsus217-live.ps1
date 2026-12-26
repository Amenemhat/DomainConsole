$ErrorActionPreference = 'Stop'
if ($env:GITHUB_ACTIONS -ne 'true' -or $env:RUNNER_ENVIRONMENT -ne 'github-hosted') {
    throw 'Use this fixture on a disposable GitHub-hosted Windows runner only.'
}
$root = Join-Path $env:RUNNER_TEMP 'WSUS217Client'
New-Item $root -ItemType Directory -Force | Out-Null
$wsus = Get-WsusServer -Name $env:COMPUTERNAME -PortNumber 8530
$policy = 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate'
$identity = 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate'
$gate = Join-Path $root 'hold-first-search'
$python = (Get-Command python.exe).Source
$relayFile = (Resolve-Path .github/tests/wsus157-relay.py).Path
$relay = Start-Process $python -ArgumentList ('"{0}" "{1}"' -f $relayFile,$gate) -PassThru
try {
    for ($i=0; $i -lt 20; $i++) {
        $tcp = [Net.Sockets.TcpClient]::new()
        try { $tcp.Connect('127.0.0.1',18530); break }
        catch { if ($i -eq 19) { throw 'WSUS fault relay did not start.' }; Start-Sleep 1 }
        finally { $tcp.Dispose() }
    }
    $source = 'http://127.0.0.1:18530'
    New-Item "$policy\AU" -Force | Out-Null
    New-ItemProperty $policy -Name WUServer -Value $source -Force | Out-Null
    New-ItemProperty $policy -Name WUStatusServer -Value $source -Force | Out-Null
    New-ItemProperty "$policy\AU" -Name UseWUServer -Value 1 -PropertyType DWord -Force | Out-Null
    $fixtureAu = @{ AUOptions=3; NoAutoUpdate=0; ScheduledInstallDay=0; ScheduledInstallTime=3
                    AutomaticMaintenanceEnabled=0; ScheduledInstallEveryWeek=1 }
    foreach ($pair in $fixtureAu.GetEnumerator()) {
        New-ItemProperty "$policy\AU" -Name $pair.Key -Value $pair.Value -PropertyType DWord -Force | Out-Null
    }
    # The disposable Windows image may disable Windows Update during CI.
    Set-Service wuauserv -StartupType Manual
    foreach ($name in 'BITS','UsoSvc') {
        $service = Get-Service $name -ErrorAction SilentlyContinue
        if ($service -and $service.StartType -eq 'Disabled') { Set-Service $name -StartupType Manual }
    }
    Restart-Service wuauserv -Force
    $baseline = Start-Job {
        $search = (New-Object -ComObject Microsoft.Update.Session).CreateUpdateSearcher()
        $search.ServerSelection = 1
        $search.Online = $true
        $search.Search('IsInstalled=0 and IsHidden=0').ResultCode
    }
    try {
        if (!(Wait-Job $baseline -Timeout 120)) { throw 'Baseline managed WUA search timed out.' }
        $code = Receive-Job $baseline -ErrorAction Stop
        if ($baseline.State -ne 'Completed' -or $code -ne 2) { throw 'Baseline managed WUA search did not succeed.' }
    } finally { Remove-Job $baseline -Force }
    $id = [Guid](Get-ItemPropertyValue $identity -Name SusClientId)
    if ($id -eq [Guid]::Empty) { throw 'WUA has not created a client ID.' }
    Write-Host 'Baseline managed WUA search against the real WSUS succeeded.'
    $key = '3|0|0|3|0|0|' + [TimeZoneInfo]::Local.Id
    $agentPath = (Resolve-Path DomainConsole-CSharp/Agent/bin/Release/net462/DomainConsole.Agent.exe).Path
    function Start-ScenarioJob([array]$steps) {
        $jobId = [Guid]::NewGuid().ToString()
        $dir = Join-Path $root $jobId
        New-Item $dir -ItemType Directory | Out-Null
        @{
            Id=$jobId; Name='WSUS issue 217 integration'; OutputChannel='WSUS'; UpdateSource54='WSUS'
            SearchTimeoutMinutes37=1; ExclusiveMaintenance=$true; Manual56=($steps[0].Kind -eq 'ServiceRepair066')
            InstallScope209=@{ RequestReport215=$true; Server=$source; StatusServer=$source; ClientId=$id.ToString()
                PolicyKey=$key; ExpiresUtc=[DateTimeOffset]::UtcNow.AddMinutes(12).ToString('o')
                Updates=@(); InstallKeys210=@() }
            Steps=$steps
        } | ConvertTo-Json -Depth 6 | Set-Content (Join-Path $dir 'job.json') -Encoding UTF8
        @{ Dir=$dir; Process=(Start-Process $agentPath -ArgumentList ('run "{0}"' -f $dir) -PassThru) }
    }
    function Read-State($run) {
        try { Get-Content (Join-Path $run.Dir 'status.json') -Raw | ConvertFrom-Json }
        catch { $null }
    }
    function Wait-ScenarioWindowsIdle([datetime]$deadline) {
        do {
            $servicing = @(Get-Process TiWorker,TrustedInstaller,MRT -ErrorAction SilentlyContinue)
            $installer = New-Object -ComObject Microsoft.Update.Installer
            try { $busy = [bool]$installer.IsBusy }
            finally { [void][Runtime.InteropServices.Marshal]::ReleaseComObject($installer) }
            if (!$busy -and !$servicing.Count) { return }
            Start-Sleep -Seconds 10
        } while ([DateTime]::UtcNow -lt $deadline)
        throw 'Windows servicing on the disposable WSUS image did not finish in time.'
    }
    function Invoke-ScenarioRestart([array]$steps,[int]$waitMilliseconds) {
        $deadline = [DateTime]::UtcNow.AddMinutes(8)
        do {
            Wait-ScenarioWindowsIdle $deadline
            $run = Start-ScenarioJob $steps
            if (!$run.Process.WaitForExit($waitMilliseconds)) { throw 'The group recovery job did not settle.' }
            $state = Read-State $run
            if ($state.Error -notmatch 'Обслуживание Windows ещё не завершено|Windows сейчас устанавливает обновления|CBS выполняет обслуживание|Установщик Windows Update занят') {
                return @{ Run=$run; State=$state }
            }
            Write-Host 'The agent observed new Windows servicing and left services untouched. Waiting for the fixture to settle.'
            Start-Sleep -Seconds 10
        } while ([DateTime]::UtcNow -lt $deadline)
        throw 'Windows servicing repeatedly deferred the grouped recovery on the disposable image.'
    }
    $searchStep = @{ Kind='UpdateScan'; Name='Controlled Windows search' }
    Restart-Service wuauserv -Force
    New-Item $gate -ItemType File -Force | Out-Null
    $first = Start-ScenarioJob @($searchStep)
    $releaseStamps = @{}
    $released = $false
    $deadline = [DateTime]::UtcNow.AddMinutes(5)
    while (!$first.Process.HasExited -and [DateTime]::UtcNow -lt $deadline) {
        $status = Read-State $first
        if ($status.SearchAttempt259 -and !$released -and !$status.StopStatus) {
            if ($status.SearchAttempt259 -ne 1 -or $status.SearchLimit259 -lt 1 -or !$status.StageStarted) {
                throw 'Missing or inconsistent time and attempt counters.'
            }
            $releaseStamps[$status.Updated] = $true
        }
        if (!$released -and $status.StopStatus -in @('AbortRequested','AwaitingSafePoint')) {
            Remove-Item $gate
            $released = $true
        }
        Start-Sleep 2
    }
    $firstState = Read-State $first
    if (!$first.Process.HasExited -or !$released -or $firstState.Status -ne 'Failed' -or
        $firstState.Error -notmatch 'Завершение операции WUA подтверждено') {
        throw ('The real WUA deadline did not settle as a retryable failure. ' + $firstState.Error)
    }
    Write-Host 'The real WUA search reached its deadline and reached a terminal state.'

    Write-Host ('Distinct running search timestamps sampled every two seconds on a one-minute stall: ' + $releaseStamps.Count)
    if ($releaseStamps.Count -lt 2 -or $releaseStamps.Count -gt 12) { throw 'Heartbeat missing or repeated too often' }
    $before = [DateTime]::MinValue
    try { $before = $wsus.GetComputerTarget($id.ToString()).LastReportedStatusTime.ToUniversalTime() } catch {}
    $script = Get-Content DomainConsole-CSharp/Console/WsusRecovery217.cs -Raw -Encoding UTF8
    $body = [regex]::Match($script,'(?s)RestartGroup217=Readiness231.ServicingScript\+"""\s*(.*?)\s*"""')
    if (!$body.Success) { throw 'The production group restart script was not found.' }
    $names = @('UsoSvc','wuauserv','BITS','CryptSvc')
    $shared = Get-Content DomainConsole-CSharp/Shared/Readiness231.cs -Raw -Encoding UTF8
    $probe = [regex]::Match($shared,'(?s)ServicingScript = """\s*(.*?)\s*"""')
    if (!$probe.Success) { throw 'Shared readiness check missing' }
    $restartSource = $probe.Groups[1].Value + "`n" + '$names=@(''UsoSvc'',''wuauserv'',''BITS'',''CryptSvc'');' + $body.Groups[1].Value
    $restartStep = @{Kind='WsusRestart217'; Name='Group restart'; Code=$restartSource}
    # A legacy automatic command must never reach the script, even before a search.
    $legacy066 = (Invoke-ScenarioRestart @($restartStep,$searchStep) 60000).State
    if ($legacy066.Status -ne 'Failed' -or $legacy066.Results.Count -ne 1 -or $legacy066.SearchCompleted217 -or
        $legacy066.Error -notmatch 'Автоматический перезапуск' -or (Get-Service WsusService).Status -ne 'Running') {
        throw ('An obsolete automatic restart was not isolated. '+$legacy066.Error)
    }
    Write-Host 'PASS 066: legacy restart rejected before service changes and search.'
    # Keep both dependency rejection and a real administrative intervention on the disposable machine.
    $restartStep = @{Kind='ServiceRepair066'; Name='Explicit maintenance'; Code=$restartSource; TouchesUpdates=$true}
    $blockedState = (Invoke-ScenarioRestart @($restartStep) 60000).State
    if ($blockedState.Status -ne 'Failed' -or $blockedState.Results.Count -ne 1 -or
        $blockedState.Error -notmatch 'WsusService' -or (Get-Service WsusService).Status -ne 'Running') {
        throw ('The recovery did not protect the running server dependency. '+$blockedState.Error)
    }
    Write-Host 'The recovery rejected an external dependency without stopping it or starting a search.'

    # Both roles share this disposable runner. Stop the fixture-only WSUS
    # service around the client-only restart, then restore it before scanning.
    Stop-Service WsusService -ErrorAction Stop
    try {
        # The Windows image may let BITS switch its demand-start mode during a
        # scan or while WSUS is shutting down. Pin the fixture's mode before
        # taking the baseline, and restore it during fixture teardown.
        $originalBits = (Get-Service BITS).StartType
        Set-Service BITS -StartupType Automatic
        $types = @{}
        foreach ($name in $names) { $types[$name] = (Get-Service $name).StartType }
        $attempt = Invoke-ScenarioRestart @($restartStep) 300000
        $recovery = $attempt.Run
        $restartResult = $attempt.State
        if ($restartResult.Status -ne 'Completed' -or $restartResult.Results.Count -ne 1) {
            throw ('Group restart failed. ' + $restartResult.Error)
        }
        $transcript = Get-Content (Join-Path $recovery.Dir 'step-1.out') -Raw -Encoding UTF8
        foreach ($name in $names) {
            $after = (Get-Service $name).StartType
            $confirmed = $transcript -match [regex]::Escape($name+': запуск подтверждён')
            Write-Host ('Client service {0}: startup before={1}, after={2}, running verified by agent={3}' -f $name,$types[$name],$after,$confirmed)
            if ($after -ne $types[$name] -or !$confirmed) {
                Write-Host $transcript
                throw ('Service restart or preservation of startup type was not confirmed: '+$name)
            }
        }
        Write-Host 'The four real client services restarted in one job. All startup types retained.'
    } finally {
        if ($null -ne $originalBits) { Set-Service BITS -StartupType $originalBits }
        Start-Service WsusService -ErrorAction Stop
    }

    $repeat = Start-ScenarioJob @($searchStep)
    if (!$repeat.Process.WaitForExit(180000)) { throw 'The repeated managed search did not settle.' }
    $result = Read-State $repeat
    if ($result.Status -ne 'Completed' -or $result.Results.Count -ne 1 -or
        !$result.SearchCompleted217 -or !$result.ReportRequested -or $result.InstalledCount38 -ne 0) {
        throw ('The repeated managed search failed. ' + $result.Error)
    }
    if ([Guid](Get-ItemPropertyValue $identity -Name SusClientId) -ne $id) { throw 'The recovery changed SusClientId.' }
    Write-Host 'The repeated search succeeded with the same WSUS identity.'
    $began = [DateTimeOffset]::Parse($result.Results[0].Started).UtcDateTime
    $requested = [DateTimeOffset]::Parse($result.ReportRequestedUtc54).UtcDateTime
    Write-Host ('Baseline report {0:o}, search started {1:o}, client requested {2:o}, client result {3}' -f $before,$began,$requested,$result.ReportRequestStatus)
    $diagnostic = $env:DC_DIAGNOSTIC_2025 -eq 'yes'
    # Record the 10-minute outcome separately. Continue server-side observation only.
    # No extra client search, report command or service restart.
    $tenMinutes060 = [DateTime]::UtcNow.AddMinutes(10)
    $reported060 = $false
    $deadline = [DateTime]::UtcNow.AddMinutes($(if($diagnostic){20}else{4}))
    do {
        $client = $null
        try { $client = $wsus.GetComputerTarget($id.ToString()) } catch {}
        if ($client) {
            $at = $client.LastReportedStatusTime.ToUniversalTime()
            if ($at -gt $before -and ($at -ge $requested -or ($result.UpdatesRemaining -eq 0 -and $at -ge $began))) {
                Write-Host ('Fresh report for the expected WSUS client after recovery: '+$at.ToString('o'))
                return
            }
        }
        if($diagnostic -and !$reported060 -and [DateTime]::UtcNow -ge $tenMinutes060){
            Write-Host 'No confirmation within 10 minutes. Continue server observation without any new client action.'
            $reported060=$true
        }
        if($diagnostic){Start-Sleep 15}else{Start-Sleep 5}
    } while ([DateTime]::UtcNow -lt $deadline)
    if ($client) { Write-Host ('Last report {0:o}, sync {1:o}' -f $client.LastReportedStatusTime,$client.LastSyncTime) }
    else { Write-Host 'No WSUS target returned for this disposable computer identity' }
    $lines=Get-ChildItem "$env:SystemDrive\inetpub\logs\LogFiles" -Filter '*.log' -Recurse -ErrorAction SilentlyContinue |
        Get-Content -Tail 200 | Where-Object { $_ -match '/(ReportingWebService|ClientWebService)/' }
    foreach($line in @($lines|Select-Object -Last 10)){
        $parts=$line -split ' '
        Write-Host ('Fixture IIS {0} {1} {2} {3} status {4}' -f $parts[0],$parts[1],$parts[3],$parts[4],$parts[-4])
    }
    throw 'The real server did not confirm a fresh report after the repeated search.'
} finally {
    Remove-Item $gate -ErrorAction SilentlyContinue
    if (!$relay.HasExited) { Stop-Process -Id $relay.Id }
}
