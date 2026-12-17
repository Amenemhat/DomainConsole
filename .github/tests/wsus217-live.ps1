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
    $au = Get-ItemProperty "$policy\AU"
    $weeks = @('ScheduledInstallFirstWeek','ScheduledInstallSecondWeek','ScheduledInstallThirdWeek','ScheduledInstallFourthWeek')
    $weekMask = 0
    if ($au.ScheduledInstallEveryWeek -ne 1) {
        for ($i=0; $i -lt $weeks.Length; $i++) {
            if ($au.($weeks[$i]) -eq 1) { $weekMask = $weekMask -bor (1 -shl $i) }
        }
        if ($null -ne $au.ScheduledInstallEveryWeek -and $au.ScheduledInstallEveryWeek -eq 0 -and $weekMask -eq 0) { $weekMask = 16 }
    }
    $key = @($au.AUOptions,$au.NoAutoUpdate,$au.ScheduledInstallDay,$au.ScheduledInstallTime,$au.AutomaticMaintenanceEnabled,$weekMask,[TimeZoneInfo]::Local.Id) -join '|'
    $agentPath = (Resolve-Path DomainConsole-CSharp/Agent/bin/Release/net462/DomainConsole.Agent.exe).Path
    function Start-ScenarioJob([array]$steps) {
        $jobId = [Guid]::NewGuid().ToString()
        $dir = Join-Path $root $jobId
        New-Item $dir -ItemType Directory | Out-Null
        @{
            Id=$jobId; Name='WSUS issue 217 integration'; OutputChannel='WSUS'; UpdateSource54='WSUS'
            SearchTimeoutMinutes37=1; ExclusiveMaintenance=$true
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
    $searchStep = @{ Kind='UpdateScan'; Name='Controlled Windows search' }
    Restart-Service wuauserv -Force
    New-Item $gate -ItemType File -Force | Out-Null
    $first = Start-ScenarioJob @($searchStep)
    $released = $false
    $deadline = [DateTime]::UtcNow.AddMinutes(5)
    while (!$first.Process.HasExited -and [DateTime]::UtcNow -lt $deadline) {
        $status = Read-State $first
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

    $before = [DateTime]::MinValue
    try { $before = $wsus.GetComputerTarget($id.ToString()).LastReportedStatusTime.ToUniversalTime() } catch {}
    $script = Get-Content DomainConsole-CSharp/Console/WsusRecovery217.cs -Raw -Encoding UTF8
    $body = [regex]::Match($script,'(?s)RestartGroup217="""\s*(.*?)\s*"""')
    if (!$body.Success) { throw 'The production group restart script was not found.' }
    $names = @('UsoSvc','wuauserv','BITS','CryptSvc')
    $types = @{}; foreach ($name in $names) { $types[$name] = (Get-Service $name).StartType }
    $restartSource = '$names=@(''UsoSvc'',''wuauserv'',''BITS'',''CryptSvc'');' + $body.Groups[1].Value
    $deadline = [DateTime]::UtcNow.AddMinutes(5)
    while (@(Get-Process TiWorker,TrustedInstaller,MRT -ErrorAction SilentlyContinue).Count -and [DateTime]::UtcNow -lt $deadline) { Start-Sleep 5 }
    $recovery = Start-ScenarioJob @(@{Kind='WsusRestart217'; Name='Group restart'; Code=$restartSource},$searchStep)
    if (!$recovery.Process.WaitForExit(360000)) { throw 'The group recovery job did not settle.' }
    $result = Read-State $recovery
    if ($result.Status -ne 'Completed' -or $result.Results.Count -ne 2 -or
        !$result.SearchCompleted217 -or !$result.ReportRequested -or $result.InstalledCount38 -ne 0) {
        throw ('Group restart and repeated managed search failed. ' + $result.Error)
    }
    $transcript = Get-Content (Join-Path $recovery.Dir 'step-1.out') -Raw -Encoding UTF8
    foreach ($name in $names) {
        if ((Get-Service $name).StartType -ne $types[$name] -or $transcript -notmatch [regex]::Escape($name+': запуск подтверждён')) {
            throw ('Service restart or preservation of startup type was not confirmed: '+$name)
        }
    }
    if ([Guid](Get-ItemPropertyValue $identity -Name SusClientId) -ne $id) { throw 'The recovery changed SusClientId.' }
    Write-Host 'The four real services restarted in one job. Startup types retained. Repeated search succeeded.'

    $began = [DateTimeOffset]::Parse($result.Results[1].Started).UtcDateTime
    $requested = [DateTimeOffset]::Parse($result.ReportRequestedUtc54).UtcDateTime
    $deadline = [DateTime]::UtcNow.AddMinutes(4)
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
        Start-Sleep 5
    } while ([DateTime]::UtcNow -lt $deadline)
    throw 'The real server did not confirm a fresh report after the repeated search.'
} finally {
    Remove-Item $gate -ErrorAction SilentlyContinue
    if (!$relay.HasExited) { Stop-Process -Id $relay.Id }
}
