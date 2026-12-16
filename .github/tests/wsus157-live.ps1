$ErrorActionPreference = 'Stop'
if ($env:GITHUB_ACTIONS -ne 'true' -or $env:RUNNER_ENVIRONMENT -ne 'github-hosted') {
    throw 'Use this fixture on a disposable GitHub-hosted Windows runner only.'
}
$root = Join-Path $env:RUNNER_TEMP 'WSUS157Client'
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
    Restart-Service wuauserv -Force
    New-Item $gate -ItemType File -Force | Out-Null
    $jobId = [guid]::NewGuid().ToString()
    $jobDir = Join-Path $root $jobId
    New-Item $jobDir -ItemType Directory | Out-Null
    $job = @{
        Id=$jobId; Name='WSUS issue 157 integration'; OutputChannel='WSUS'; UpdateSource54='WSUS'
        SearchTimeoutMinutes37=1; ExpectedRegistrationId157=$id.ToString()
        ExpectedRegistrationServer157=$source; ExpectedRegistrationStatusServer157=$source
        AutoInstall54=$false; AutoReboot=$false
        Steps=@(@{ Kind='UpdateScan'; Name='WSUS search and report' })
    }
    $job | ConvertTo-Json -Depth 4 | Set-Content (Join-Path $jobDir 'job.json') -Encoding UTF8
    $agentPath = (Resolve-Path DomainConsole-CSharp/Agent/bin/Release/net462/DomainConsole.Agent.exe).Path
    $agent = Start-Process $agentPath -ArgumentList ('run "{0}"' -f $jobDir) -PassThru
    $statusPath = Join-Path $jobDir 'status.json'
    $status = $null
    $released = $false
    $deadline = [DateTime]::UtcNow.AddMinutes(6)
    while (!$agent.HasExited -and [DateTime]::UtcNow -lt $deadline) {
        try { $status = Get-Content $statusPath -Raw -ErrorAction Stop | ConvertFrom-Json -ErrorAction Stop }
        catch { $status = $null }
        if (!$released -and $status -and $status.StopStatus -in @('AbortRequested','AwaitingSafePoint')) {
            Write-Host 'The actual managed search reached the agent deadline.'
            Remove-Item $gate
            $released = $true
        }
        Start-Sleep 2
    }
    if (!$agent.HasExited) { throw 'The scan job did not settle on the disposable runner.' }
    $status = Get-Content $statusPath -Raw | ConvertFrom-Json
    $runner = Get-Content (Join-Path $jobDir 'runner.log') -Raw -Encoding UTF8
    $retryPattern = [regex]::Escape('контрольный поиск WSUS будет повторён один раз')
    if (!$released -or [regex]::Matches($runner,$retryPattern).Count -ne 1 -or
        $status.Status -ne 'Completed' -or !$status.ReportRequested -or $status.InstalledCount38 -ne 0) {
        Write-Host "Agent result: $($status.Status); request made: $($status.ReportRequested); timeout observed: $released"
        throw ('The expected single successful retry was not observed. ' + $status.Error)
    }
    if ([Guid](Get-ItemPropertyValue $identity -Name SusClientId) -ne $id) { throw 'The retry changed SusClientId.' }
    Write-Host 'One automatic retry against the real WSUS succeeded with the same client ID.'
    $started = [DateTime]::Parse($status.Started).ToUniversalTime()
    $deadline = [DateTime]::UtcNow.AddMinutes(3)
    do {
        $target = $null
        try { $target = $wsus.GetComputerTarget($id.ToString()) } catch {}
        if ($target -and $target.LastReportedStatusTime.ToUniversalTime() -ge $started) {
            Write-Host 'The real WSUS returned a fresh status report for the expected client ID.'
            $sourceFile = Resolve-Path DomainConsole-CSharp/Console/WsusEffectiveUpdates210.cs
            $sourceCode = [IO.File]::ReadAllText($sourceFile.Path,[Text.Encoding]::UTF8)
            $scriptBlock = [regex]::Match($sourceCode,'(?s)EffectiveUpdatesScript210="""\s*(.*?)\s*"""')
            if (!$scriptBlock.Success) { throw 'The effective-approval production script could not be located.' }
            $targetId = $id.ToString()
            $port = 8530
            $ssl = $false
            $effectiveJson = & ([scriptblock]::Create($scriptBlock.Groups[1].Value))
            if ($effectiveJson -ne '[]') { throw 'The new WSUS server unexpectedly offered a package without approvals.' }
            Write-Host 'The production approval query verified zero effective packages on the real server.'
            exit 0
        }
        Start-Sleep 5
    } while ([DateTime]::UtcNow -lt $deadline)
    throw 'The server has not confirmed a fresh status report within the integration run.'
} finally {
    Remove-Item $gate -ErrorAction SilentlyContinue
    if (!$relay.HasExited) { Stop-Process -Id $relay.Id }
}
