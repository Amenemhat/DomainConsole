$ErrorActionPreference = 'Stop'

$app = (Resolve-Path 'Publish/DomainConsole.exe').Path
$runtimes = & dotnet --list-runtimes
if ($LASTEXITCODE -ne 0 -or !($runtimes -match '^Microsoft.WindowsDesktop.App 10\.')) {
    throw 'The Windows runner needs .NET Desktop Runtime 10 for the startup tests.'
}
$core = $runtimes | Where-Object { $_ -match '^Microsoft.NETCore.App 10\.' } | Select-Object -Last 1
if ($core -notmatch '^Microsoft\.NETCore\.App (10\.[^ ]+) \[(.+)\]$') {
    throw 'Cannot locate the .NET 10 core runtime on the Windows runner.'
}
$coreVersion = $Matches[1]
$coreDirectory = $Matches[2]
$installedRoot = (Get-Item -LiteralPath $coreDirectory).Parent.Parent.FullName

$testRoot = Join-Path $env:RUNNER_TEMP "DomainConsole-runtime-$([guid]::NewGuid().ToString('N'))"
$emptyRoot = Join-Path $testRoot 'empty'
$coreRoot = Join-Path $testRoot 'core-only'
New-Item -ItemType Directory -Path $emptyRoot -Force | Out-Null
$coreTarget = Join-Path $coreRoot 'shared/Microsoft.NETCore.App'
New-Item -ItemType Directory -Path $coreTarget -Force | Out-Null
try {
    Copy-Item -LiteralPath (Join-Path $installedRoot 'host') -Destination $coreRoot -Recurse
    Copy-Item -LiteralPath (Join-Path $coreDirectory $coreVersion) -Destination $coreTarget -Recurse
    foreach ($case in @('empty', 'core-only')) {
        $trace = Join-Path $testRoot "$case.log"
        $start = [Diagnostics.ProcessStartInfo]::new($app)
        $start.UseShellExecute = $false
        $start.Environment['DOTNET_ROOT_X64'] = Join-Path $testRoot $case
        $start.Environment['DOTNET_ROOT'] = $start.Environment['DOTNET_ROOT_X64']
        $start.Environment['DOTNET_DISABLE_GUI_ERRORS'] = '0'
        $start.Environment['DOTNET_HOST_TRACE'] = '1'
        $start.Environment['DOTNET_HOST_TRACEFILE'] = $trace
        $process = [Diagnostics.Process]::Start($start)
        try {
            $deadline = [DateTime]::UtcNow.AddSeconds(25)
            do {
                Start-Sleep -Milliseconds 200
                $process.Refresh()
            } until ($process.HasExited -or $process.MainWindowHandle -ne 0 -or [DateTime]::UtcNow -ge $deadline)

            $dialog = Get-Content -LiteralPath $trace -ErrorAction SilentlyContinue |
                Where-Object { $_ -like '*Showing error dialog for application:*' } | Select-Object -Last 1
            if ($process.HasExited -or $process.MainWindowHandle -eq 0 -or
                $dialog -notmatch "url: '(https://aka\.ms/dotnet-core-applaunch\?[^']+)'" ) {
                Get-Content -LiteralPath $trace -Tail 18 -ErrorAction SilentlyContinue
                throw "Expected a visible .NET download dialog for $case."
            }
            $downloadUrl = $Matches[1]
            if ($case -eq 'core-only' -and ($downloadUrl -notmatch 'framework=Microsoft\.WindowsDesktop\.App' -or
                $downloadUrl -notmatch 'framework_version=10\.')) {
                throw "The download dialog does not select .NET Desktop Runtime 10: $downloadUrl"
            }
            Write-Output "Verified the visible .NET download dialog for $case ($downloadUrl)."
        } finally {
            if (!$process.HasExited) { $process.Kill(); $process.WaitForExit() }
            $process.Dispose()
        }
    }
} finally {
    Remove-Item -LiteralPath $testRoot -Recurse -Force
}
