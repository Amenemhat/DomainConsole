$ErrorActionPreference = 'Stop'
$agent = (Resolve-Path './Publish/Agent/DomainConsole.Agent.exe').Path
$originalProgramData = $env:ProgramData
$env:ProgramData = Join-Path $env:RUNNER_TEMP ('command-stop195-' + [guid]::NewGuid().ToString('N'))
$job = @{
    Id = [guid]::NewGuid().ToString()
    OutputChannel = 'Commands'
    Manual56 = $true
    Steps = @(
        @{ Name = 'Child keeping pipes open'; Kind = 'CMD'; Code = ('start "" /b "{0}" stop-fixture ignore' -f $agent) }
        @{ Name = 'Must not run'; Kind = 'CMD'; Code = 'echo SHOULD_NOT_RUN' }
    )
}
$folder = Join-Path $env:ProgramData ('DomainConsoleCSharp/' + $job.Id)
New-Item $folder -ItemType Directory -Force | Out-Null
$job | ConvertTo-Json -Depth 6 | Set-Content (Join-Path $folder 'job.json') -Encoding utf8
$cancel = [ScriptBlock]::Create([IO.File]::ReadAllText((Join-Path $env:RUNNER_TEMP 'DomainConsole-smoke/cancel-executor54.ps1')))
$peer = $executor = $child = $null
try {
    $mode = 'now'
    $id = [guid]::NewGuid().ToString()
    if ((& $cancel | ConvertFrom-Json).Status -ne 'NotSubmitted') { throw 'A missing job was treated as already stopped' }
    $peer = Start-Process $agent -ArgumentList 'stop-fixture ignore' -PassThru
    $executor = Start-Process $agent -ArgumentList @('run', ('"' + $folder + '"')) -PassThru
    $status = Join-Path $folder 'status.json'
    $output = Join-Path $folder 'step-1.stdout.raw'
    $limit = [DateTime]::UtcNow.AddSeconds(15)
    $state = $null
    do {
        Start-Sleep -Milliseconds 150
        if (Test-Path $status) { $state = Get-Content $status -Raw | ConvertFrom-Json }
        $ready = (Test-Path $output) -and (Select-String -Path $output -SimpleMatch 'READY' -Quiet)
        $shellGone = $state -and $state.ProcessId -and !(Get-Process -Id $state.ProcessId -ErrorAction SilentlyContinue)
    } until (($ready -and $shellGone) -or $executor.HasExited -or [DateTime]::UtcNow -gt $limit)
    if (!$ready -or !$shellGone -or $executor.HasExited) { throw 'Fixture did not leave the executor waiting on output after CMD exited' }
    $descendants = @(Get-CimInstance Win32_Process -Filter ('ParentProcessId=' + $state.ProcessId) |
        Where-Object { $_.ExecutablePath -eq $agent -and $_.CommandLine -match 'stop-fixture ignore' })
    if ($descendants.Count -ne 1) { throw 'Could not identify the test child' }
    $child = Get-Process -Id $descendants[0].ProcessId
    $id = $job.Id
    $reply = & $cancel | ConvertFrom-Json
    if ($reply.Status -or !(Test-Path (Join-Path $folder 'stop-now.flag'))) { throw 'Cancellation endpoint did not acknowledge a pending stop' }
    if (!$executor.WaitForExit(16000)) { throw 'Stop was lost while the agent was draining output' }
    $state = Get-Content $status -Raw | ConvertFrom-Json
    if ($state.Status -ne 'Cancelled' -or !$state.Ended -or $state.Step -ne 1 -or !$child.HasExited -or $peer.HasExited) {
        throw 'Stop failed to finish only the owning command or did not retain the terminal result'
    }
    if (!(Select-String -Path $output -SimpleMatch 'READY' -Quiet) -or (Test-Path (Join-Path $folder 'step-2.cmd'))) {
        throw 'Stop lost prior output or allowed the next step'
    }
    Write-Output 'PASS: CMD exited first; stop closed the owned child and untouched peer remained running.'
} finally {
    foreach ($process in @($executor, $child, $peer) | Where-Object { $_ }) {
        if (!$process.HasExited) { $process.Kill(); $null = $process.WaitForExit(5000) }
        $process.Dispose()
    }
    $env:ProgramData = $originalProgramData
}
