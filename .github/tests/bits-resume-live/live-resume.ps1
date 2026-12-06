param([string]$Package,[switch]$Queued,[switch]$RestartGuard,[switch]$PackagedRestart)
$ErrorActionPreference='Stop'
if($env:GITHUB_ACTIONS -ne 'true' -or (Get-CimInstance Win32_ComputerSystem).PartOfDomain){
    throw 'Only the disposable workgroup Windows runner is supported.'
}
Import-Module BitsTransfer -ErrorAction Stop
$root=Join-Path $env:RUNNER_TEMP $(if($Package){'dc-bits187-ui'}elseif($RestartGuard){'dc-bits187-restart'}else{'dc-bits187-live'})
New-Item -Path $root -ItemType Directory -Force | Out-Null
$utf8=[Text.UTF8Encoding]::new($false)
$task='DomainConsoleLab-BitsResume-'+[guid]::NewGuid().ToString('N')
$server=$null
$ids=@()
try {
    if($Package -or $RestartGuard){
        $quietUntil=[DateTime]::UtcNow.AddMinutes(6)
        do {
            $busy=@(Get-Process TiWorker,TrustedInstaller,MRT -ErrorAction SilentlyContinue)
            if(!$busy.Count){break}
            Start-Sleep -Seconds 6
        }while([DateTime]::UtcNow -lt $quietUntil)
        if($busy.Count){throw 'Windows maintenance on the runner did not become idle for the BITS test'}
    }
    $portFile=Join-Path $root 'port.txt'
    $http=Join-Path $PSScriptRoot 'http_fixture.py'
    $server=Start-Process python -ArgumentList ('"'+$http+'" "'+$portFile+'"') -PassThru -NoNewWindow
    $deadline=[DateTime]::UtcNow.AddSeconds(12)
    while(!(Test-Path -LiteralPath $portFile) -and [DateTime]::UtcNow -lt $deadline){Start-Sleep -Milliseconds 200}
    if($server.HasExited -or !(Test-Path -LiteralPath $portFile)){throw 'Private HTTP fixture did not start'}
    $policy='http://127.0.0.1:'+([int](Get-Content -LiteralPath $portFile -Raw))
    $seed=@'
param([string]$Root,[string]$Policy,[switch]$Queued,[switch]$Single)
$ErrorActionPreference='Stop'
try {
    Import-Module BitsTransfer -ErrorAction Stop
    $ids=@()
    $keys=if($Single){'chosen'}else{'chosen','peer'}
    foreach($key in $keys){
        $label=if($key -eq 'chosen'){'WU Client Download'}else{'Isolated BITS peer'}
        $paused=($key -eq 'peer')
        $job=Start-BitsTransfer -Source ($Policy+'/Content/Lab/'+$key+'.cab') -Destination (Join-Path $Root ($key+'.cab')) -DisplayName $label -Asynchronous -Suspended:$paused -Priority Foreground -ProxyUsage NoProxy
        $ids+=$job.JobId.ToString()
        $ids|Set-Content -LiteralPath (Join-Path $Root 'jobs.txt') -Encoding ASCII
    }
    $deadline=[DateTime]::UtcNow.AddSeconds(32)
    do {
        $active=Get-BitsTransfer -JobId ([guid]$ids[0])
        if($active.BytesTransferred -gt 0 -and $active.BytesTotal -lt [long]::MaxValue){break}
        Start-Sleep -Milliseconds 500
    }while([DateTime]::UtcNow -lt $deadline)
    if($active.BytesTransferred -le 0 -or $active.BytesTransferred -ge $active.BytesTotal){
        throw ('Failed to start a partial native transfer: '+$active.JobState+' · '+$active.ErrorDescription)
    }
    Suspend-BitsTransfer -BitsJob $active -Confirm:$false -ErrorAction Stop
    if($Queued){
        Set-BitsTransfer -BitsJob $active -Priority Low
        $blocker=Start-BitsTransfer -Source ($Policy+'/Content/Lab/blocker.cab') -Destination (Join-Path $Root 'blocker.cab') `
            -DisplayName 'Isolated BITS scheduler fixture' -Asynchronous -Priority High -ProxyUsage NoProxy
        $ids+=$blocker.JobId.ToString()
        $ids|Set-Content -LiteralPath (Join-Path $Root 'jobs.txt') -Encoding ASCII
        $limit=[DateTime]::UtcNow.AddSeconds(25)
        do {
            $blocker=Get-BitsTransfer -JobId $blocker.JobId
            if($blocker.JobState -eq 'Transferring'){break}
            Start-Sleep -Milliseconds 500
        }while([DateTime]::UtcNow -lt $limit)
        if($blocker.JobState -ne 'Transferring'){throw 'High-priority blocker did not start'}
        Resume-BitsTransfer -BitsJob $active -Asynchronous -Confirm:$false
    }
    'seeded'|Set-Content -LiteralPath (Join-Path $Root 'ready.txt')
}catch{
    $_|Out-String|Set-Content -LiteralPath (Join-Path $Root 'seed-error.txt')
    exit 1
}
'@
    $seedPath=Join-Path $root 'seed.ps1'
    [IO.File]::WriteAllText($seedPath,$seed,$utf8)
    $arguments='-NoProfile -NonInteractive -ExecutionPolicy Bypass -File "'+$seedPath+'" -Root "'+$root+'" -Policy "'+$policy+'"'
    if($Queued){$arguments+=' -Queued'}
    if($PackagedRestart){$arguments+=' -Single'}
    $action=New-ScheduledTaskAction -Execute (Join-Path $PSHOME 'powershell.exe') -Argument $arguments
    $limit=New-ScheduledTaskSettingsSet -ExecutionTimeLimit (New-TimeSpan -Minutes 2) -MultipleInstances IgnoreNew
    Register-ScheduledTask -TaskName $task -Action $action -Settings $limit -User SYSTEM -RunLevel Highest -Force | Out-Null
    Start-ScheduledTask -TaskName $task
    $deadline=[DateTime]::UtcNow.AddSeconds(85)
    $ready=Join-Path $root 'ready.txt'
    $failure=Join-Path $root 'seed-error.txt'
    while(!(Test-Path -LiteralPath $ready) -and [DateTime]::UtcNow -lt $deadline){
        if(Test-Path -LiteralPath $failure){throw (Get-Content -LiteralPath $failure -Raw)}
        Start-Sleep -Milliseconds 500
    }
    if(!(Test-Path -LiteralPath $ready)){throw 'SYSTEM did not create the two fixture jobs'}
    $ids=@(Get-Content -LiteralPath (Join-Path $root 'jobs.txt') | ForEach-Object { [guid]$_ })
    $expectedJobs=if($PackagedRestart){1}elseif($Queued){3}else{2}
    if($ids.Count -ne $expectedJobs -or @($ids|Select-Object -Unique).Count -ne $expectedJobs){
        throw 'Unexpected BITS fixture job count'
    }
    $chosen=Get-BitsTransfer -AllUsers | Where-Object JobId -eq $ids[0]
    if($Queued){
        $deadline=[DateTime]::UtcNow.AddMinutes(12)
        do {
            $chosen=Get-BitsTransfer -AllUsers | Where-Object JobId -eq $ids[0]
            $age=[DateTime]::UtcNow-$chosen.ModificationTime.ToUniversalTime()
            if($chosen.JobState -eq 'Queued' -and $age.TotalMinutes -ge 10){break}
            Start-Sleep -Seconds 15
        }while([DateTime]::UtcNow -lt $deadline)
        if($chosen.JobState -ne 'Queued' -or $age.TotalMinutes -lt 10){throw 'Native BITS did not keep the original job in Queued for ten minutes'}
    }
    if(!$PackagedRestart){$peer=Get-BitsTransfer -AllUsers | Where-Object JobId -eq $ids[1]}
    $expectedState=if($Queued){'Queued'}else{'Suspended'}
    if($chosen.JobState -ne $expectedState -or (!$PackagedRestart -and $peer.JobState -ne 'Suspended')){throw 'Initial jobs are not in the expected states'}
    $file=@($chosen.FileList)[0]
    $request=@{
        Id=$ids[0].ToString();State=$expectedState;Received=[long]$chosen.BytesTransferred;Total=[long]$chosen.BytesTotal
        RemoteName=$file.RemoteName;LocalName=$file.LocalName;ModifiedUtc=$chosen.ModificationTime.ToUniversalTime().ToString('o')
        PolicySource=$policy;Automatic=$false
    }
    $serviceBefore=Get-CimInstance Win32_Service -Filter "Name='BITS'"
    if($PackagedRestart){
        if(!$Package -or $Queued -or $RestartGuard){throw 'Use the exact package and one suspended fixture job'}
        . (Join-Path $PSScriptRoot 'packaged-ui.ps1')
        $restarted=Invoke-PackagedContinuation $Package $policy $ids[0] $request.Received $expectedState -Restart
        $after=Get-BitsTransfer -AllUsers -ErrorAction Stop | Where-Object JobId -eq $ids[0]
        if(!$after -or $after.JobState -ne $expectedState -or $after.BytesTransferred -ne $request.Received -or
           (Get-Service BITS).Status -ne 'Running'){throw 'The packaged restart did not preserve the original BITS job and bytes'}
        $proof=@{Commit=$env:APP_COMMIT;PackageSha256=$env:APP_SHA256;Before=$request
            After=@{Id=$after.JobId;State=[string]$after.JobState;Bytes=[long]$after.BytesTransferred};Command=$restarted}
        [IO.File]::WriteAllText((Join-Path $root 'evidence.json'),($proof|ConvertTo-Json -Depth 6),$utf8)
        Write-Output 'PASS Windows service restart through the exact compact package preserved the BITS GUID and bytes.'
        return
    }
    if($RestartGuard){
        $script=Join-Path $PSScriptRoot 'restart-guard.ps1'
        $source=Join-Path $env:GITHUB_WORKSPACE 'candidate-src/DomainConsole-CSharp/Console'
        $scriptArguments='-NoProfile -NonInteractive -ExecutionPolicy Bypass -File "{0}" -Source "{1}" -Policy "{2}" -Selected {3} -Peer {4} -Bytes {5} -Root "{6}" -Commit {7}' -f `
            $script,$source,$policy,$ids[0],$ids[1],$request.Received,$root,$env:APP_COMMIT
        $restartAction=New-ScheduledTaskAction -Execute (Join-Path $PSHOME 'powershell.exe') -Argument $scriptArguments
        $null=Set-ScheduledTask -TaskName $task -Action $restartAction
        Start-ScheduledTask -TaskName $task
        $evidencePath=Join-Path $root 'evidence.json'
        $deadline=[DateTime]::UtcNow.AddSeconds(90)
        while((!(Test-Path -LiteralPath $evidencePath) -or (Get-ScheduledTask -TaskName $task).State -in 'Running','Queued') -and [DateTime]::UtcNow -lt $deadline){
            Start-Sleep -Seconds 1
        }
        if(!(Test-Path -LiteralPath $evidencePath)){throw 'SYSTEM restart fixture did not report a result'}
        $result=Get-Content -LiteralPath $evidencePath -Raw | ConvertFrom-Json
        if($result.Phase -ne 'passed'){throw $result.Failure}
        Write-Output 'PASS guarded SYSTEM restart preserved the original BITS GUID and bytes.'
        return
    }
    if($Package){
        . (Join-Path $PSScriptRoot 'packaged-ui.ps1')
        $reply=Invoke-PackagedContinuation $Package $policy $ids[0] $request.Received $expectedState
        if($Queued){
            $mutated=Get-BitsTransfer -AllUsers | Where-Object JobId -eq $ids[0]
            $originalModification=([DateTimeOffset]$request.ModifiedUtc).UtcDateTime
            if($mutated.JobState -ne 'Queued' -or $mutated.ModificationTime.ToUniversalTime() -le $originalModification){
                throw 'The manual command did not change the original Queued job before the blocker was released'
            }
            $reply.NewModificationTime=$mutated.ModificationTime.ToUniversalTime().ToString('o')
            [IO.File]::WriteAllText((Join-Path $root 'release.txt'),'release',$utf8)
        }
    }else{
    $source=Join-Path $env:GITHUB_WORKSPACE 'DomainConsole-CSharp/Console/Polling42/bits-resume187.ps1'
    $literal="'"+($request|ConvertTo-Json -Compress).Replace("'","''")+"'"
    $logic=[IO.File]::ReadAllText($source).Replace('@@REQUEST@@',$literal)
    $isolation=@'
function Get-ItemProperty {param($LiteralPath) @{UseWUServer=1;WUServer='FIXTURE_URL'}}
function Get-CimInstance {param($ClassName,$Filter)}
function New-Object {param($ComObject) @{IsBusy=$false}}
'@
    $prefix=$isolation.Replace('FIXTURE_URL',$policy)
    $worker='$ErrorActionPreference="Stop"; try {$value=& {'+[Environment]::NewLine+$prefix+[Environment]::NewLine+
        $logic+[Environment]::NewLine+'}|ConvertFrom-Json -ErrorAction Stop;'+
        '$value|ConvertTo-Json -Depth 12 -Compress|Set-Content -LiteralPath (Join-Path $PSScriptRoot "result.tmp") -Encoding UTF8;'+
        'Move-Item -LiteralPath (Join-Path $PSScriptRoot "result.tmp") -Destination (Join-Path $PSScriptRoot "result.json") -Force}'+
        'catch{[IO.File]::WriteAllText((Join-Path $PSScriptRoot "error.txt"),$_.Exception.Message);exit 1}'
    $outer=Join-Path $env:GITHUB_WORKSPACE 'DomainConsole-CSharp/Console/ManualReboot59.cs'
    $template=[regex]::Match([IO.File]::ReadAllText($outer),'(?s)ManualRebootTemplate59="""
?
(.*?)
?
""";')
    if(!$template.Success){throw 'Bounded SYSTEM template missing from the candidate'}
    $launcher=$template.Groups[1].Value.Replace('@@DIRECTORY@@',"'BitsControl187'").Replace('@@BODY@@',("'"+$worker.Replace("'","''")+"'"))
    $reply=& ([ScriptBlock]::Create($launcher)) | ConvertFrom-Json
    }
    $control=Get-ScheduledTask -TaskName 'DomainConsoleCSharp-BitsControl187'
    if($control.State -in 'Running','Queued' -or $control.Settings.MultipleInstances -ne 'IgnoreNew'){
        throw 'Expected a single completed reusable SYSTEM task'
    }
    $deadline=[DateTime]::UtcNow.AddSeconds($(if($Queued){145}else{35}))
    do {
        $after=Get-BitsTransfer -AllUsers | Where-Object JobId -eq $ids[0]
        if($after -and $after.BytesTransferred -gt $request.Received){break}
        Start-Sleep -Seconds 1
    }while([DateTime]::UtcNow -lt $deadline)
    $other=Get-BitsTransfer -AllUsers | Where-Object JobId -eq $ids[1]
    $serviceAfter=Get-CimInstance Win32_Service -Filter "Name='BITS'"
    $proof=@{Version=$env:APP_COMMIT;PackageSha256=if($Package){$env:APP_SHA256};Initial=$request;Reply=$reply;SameJob=$after.JobId -eq $ids[0]
        State=[string]$after.JobState;Bytes=[long]$after.BytesTransferred;BitsError=[string]$after.ErrorDescription
        ControlTask=[string]$control.TaskName;ControlTaskState=[string]$control.State
        OtherState=[string]$other.JobState;OtherBytes=[long]$other.BytesTransferred;SameServicePid=$serviceBefore.ProcessId -eq $serviceAfter.ProcessId}
    [IO.File]::WriteAllText((Join-Path $root 'evidence.json'),($proof|ConvertTo-Json -Depth 6),$utf8)
    if(!$proof.SameJob -or $proof.Bytes -le $request.Received -or $proof.OtherState -ne 'Suspended' -or
       $proof.OtherBytes -ne $peer.BytesTransferred -or !$proof.SameServicePid){
        throw "Expected native byte growth on the original BITS GUID while keeping the other job and service intact. $($reply.Message)"
    }
    Write-Output 'PASS native BITS resumed the original SYSTEM job and left the adjacent job and service intact.'
}finally{
    $seeds=Join-Path $root 'jobs.txt'
    if(Test-Path -LiteralPath $seeds){
        $ids=@(Get-Content -LiteralPath $seeds | ForEach-Object { [guid]$_ })
        Get-BitsTransfer -AllUsers | Where-Object { $_.JobId -in $ids } | Remove-BitsTransfer -Confirm:$false -ErrorAction SilentlyContinue
    }
    Unregister-ScheduledTask -TaskName $task -Confirm:$false -ErrorAction SilentlyContinue
    Unregister-ScheduledTask -TaskName DomainConsoleCSharp-BitsControl187 -Confirm:$false -ErrorAction SilentlyContinue
    if($server -and !$server.HasExited){Stop-Process -Id $server.Id}
}
