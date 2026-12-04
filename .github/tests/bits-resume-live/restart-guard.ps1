param([string]$Source,[string]$Policy,[guid]$Selected,[guid]$Peer,[long]$Bytes,[string]$Root,[string]$Commit)
$ErrorActionPreference='Stop'
if([Security.Principal.WindowsIdentity]::GetCurrent().User.Value -ne 'S-1-5-18'){throw 'This isolated fixture must run as SYSTEM'}
Import-Module BitsTransfer -ErrorAction Stop
function Test-BitsServiceRestart {
    function Read-RawScript($File,$Name) {
        $text=[IO.File]::ReadAllText((Join-Path $Source $File))
        $match=[regex]::Match($text,'(?s)\b'+$Name+'="""\r?\n(.*?)\r?\n""";')
        if(!$match.Success){throw "missing candidate script $Name"}
        $match.Groups[1].Value
    }
    $preflight=Read-RawScript 'UpdateControls.cs' 'RestartBitsPreflight187'
    $diagnostic=Read-RawScript 'UpdateControls.cs' 'DownloadDiagnosticScript'
    $restart=Read-RawScript 'UpdateConflict.cs' 'RestartBody'
    $policyFixture=@'
function Get-ItemProperty {
    [CmdletBinding()]param([string]$LiteralPath)
    if($LiteralPath -eq 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate') { return @{WUServer='@@POLICY@@'} }
    if($LiteralPath -eq 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU') { return @{UseWUServer=1} }
    Microsoft.PowerShell.Management\Get-ItemProperty @PSBoundParameters
}
'@
    $policyFixture=$policyFixture.Replace('@@POLICY@@',$Policy)
    $guard=[ScriptBlock]::Create($policyFixture+"`n"+$preflight)
    $result=@{Commit=$Commit;Guid=$Selected;Before=$Bytes;Phase='checking restart guards'}
    try {
        $before=Get-CimInstance Win32_Service -Filter "Name='BITS'"
        try { & $guard; throw 'Guard allowed another BITS job' }
        catch {
            if($_.Exception.Message -notmatch 'единственная передача BITS'){throw}
            $result.OtherJobRejected=$_.Exception.Message
        }
        $remaining=@(Get-BitsTransfer -AllUsers -ErrorAction Stop)
        if($remaining.Count -ne 2 -or $Peer -notin $remaining.JobId -or $Selected -notin $remaining.JobId){
            throw 'Unexpected BITS queue on the disposable runner'
        }
        $remaining | Where-Object JobId -eq $Peer | Remove-BitsTransfer -Confirm:$false -ErrorAction Stop
        $busyMock='function New-Object { param($ComObject) if($ComObject -ne "Microsoft.Update.Installer"){throw "Unexpected COM object"}; @{IsBusy=$true} }'
        $busyGuard=[ScriptBlock]::Create($policyFixture+"`n"+$busyMock+"`n"+$preflight)
        try { & $busyGuard; throw 'Guard allowed a busy installer' }
        catch {
            if($_.Exception.Message -notmatch 'обнаружена установка или обслуживание Windows'){throw}
            $result.BusyRejected=$_.Exception.Message
        }
        $afterRefusal=Get-CimInstance Win32_Service -Filter "Name='BITS'"
        if($before.ProcessId -eq 0 -or $before.ProcessId -ne $afterRefusal.ProcessId){throw 'BITS was disturbed by a rejected request'}
        $result.Phase='restarting only BITS under the actual preflight'
        $restartCommand='Add-Type -AssemblyName System.ServiceProcess; $names=@("BITS"); $withDependents=$false;'+"`n"+$restart
        $command=$policyFixture+"`n"+$preflight+"`n"+$restartCommand
        $result.RestartOutput=(& ([ScriptBlock]::Create($command)) | Out-String)
        $job=Get-BitsTransfer -AllUsers -ErrorAction Stop | Where-Object JobId -eq $Selected
        $result.After=[long]$job.BytesTransferred
        $result.State=[string]$job.JobState
        $result.Service=(Get-Service BITS).Status.ToString()
        if(!$job -or $result.After -ne $Bytes -or $result.State -ne 'Suspended' -or $result.Service -ne 'Running'){
            throw 'Restart did not preserve the original suspended job and its partial bytes'
        }
        $result.Phase='reading the selected download and its WSUS source'
        $check='$dcBitsDiagnostics187=$true; $dcSelectedBits187="'+$Selected+'";'
        $result.Diagnostics=& ([ScriptBlock]::Create($policyFixture+"`n"+$check+"`n"+$diagnostic)) | Out-String -Width 280
        if($result.Diagnostics -notmatch ('Повторный снимок '+$Selected+' · Suspended · прирост 0 байт') -or
           $result.Diagnostics -notmatch 'HTTP 206 · Content-Range bytes 0-65535/' -or
           $result.Diagnostics -notmatch 'FreeSpace' -or $result.Diagnostics -notmatch 'События BITS и Windows Update' -or
           $result.Diagnostics -match ([regex]::Escape([string]$Peer))){
            throw 'The selected BITS diagnostic did not report both samples, disk, events, and the expected source range'
        }
        $result.Phase='starting BITS that was already stopped'
        $jobs=@(Get-BitsTransfer -AllUsers -ErrorAction Stop)
        if($jobs.Count -ne 1 -or $jobs[0].JobId -ne $Selected){throw 'The disposable queue changed during diagnostics'}
        Stop-Service BITS -ErrorAction Stop
        (Get-Service BITS).WaitForStatus('Stopped',[TimeSpan]::FromSeconds(15))
        $result.StoppedServiceOutput=(& ([ScriptBlock]::Create($restartCommand)) | Out-String)
        $job=Get-BitsTransfer -AllUsers -ErrorAction Stop | Where-Object JobId -eq $Selected
        if($result.StoppedServiceOutput -notmatch 'Служба уже остановлена: BITS' -or
           (Get-Service BITS).Status -ne 'Running' -or !$job -or $job.BytesTransferred -ne $Bytes){
            throw 'The already stopped BITS service did not start while preserving its original job'
        }
        $result.Phase='passed'
    } catch {
        $result.Failure=$_.Exception.Message
        throw
    } finally {
        $result | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath (Join-Path $Root 'evidence.json') -Encoding UTF8
        Get-BitsTransfer -ErrorAction SilentlyContinue | Where-Object { $_.JobId -in $Selected,$Peer } | Remove-BitsTransfer -Confirm:$false -ErrorAction SilentlyContinue
    }
}
Test-BitsServiceRestart
