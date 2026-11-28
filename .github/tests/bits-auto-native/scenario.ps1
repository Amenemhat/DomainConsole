param([Parameter(Mandatory)][string]$Package)
$ErrorActionPreference='Stop'
if($env:GITHUB_ACTIONS -ne 'true' -or (Get-CimInstance Win32_ComputerSystem).PartOfDomain){throw 'Disposable Windows runner only'}
Import-Module BitsTransfer -ErrorAction Stop
$root=Join-Path $env:RUNNER_TEMP 'dc-native-auto187'
New-Item -ItemType Directory -Path $root | Out-Null
$utf8=[Text.UTF8Encoding]::new($false)
$bom=[Text.UTF8Encoding]::new($true)
$task='DCLab-BitsNativeAuto187'
$control='DomainConsoleCSharp-BitsControl187'
$process=$null
$server=$null
$saved=@()
$evidence=@{Commit=$env:APP_COMMIT;Sha256=$env:APP_SHA256;Origin='Real BITS with an isolated HTTP queue and a simulated WUA package association'}
$policyKey='HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate'
$dcRoot=Join-Path $env:ProgramData 'DomainConsoleCSharp'
$id=[guid]::NewGuid().ToString('D')
$update=[guid]::NewGuid().ToString('D')
$proofFolder=Join-Path $dcRoot $id
function Save-Evidence{[IO.File]::WriteAllText((Join-Path $root 'evidence.json'),($evidence|ConvertTo-Json -Depth 5),$utf8)}
function Wait-For($Read,[int]$Seconds,$Why){
    $until=[DateTime]::UtcNow.AddSeconds($Seconds)
    do {
        $value=& $Read
        if($value){return $value}
        Start-Sleep -Milliseconds 700
    }while([DateTime]::UtcNow -lt $until)
    throw $Why
}
function Quote($text){"'"+$text.Replace("'","''")+"'"}
try{
    $null=Wait-For {if(!(Get-Process TrustedInstaller,TiWorker,MRT -ErrorAction SilentlyContinue)){$true}} 210 'Windows servicing remained busy'
    $server=Start-Process python -ArgumentList ('"'+(Join-Path $PSScriptRoot 'content.py')+'" "'+(Join-Path $root 'port.txt')+'"') -PassThru -NoNewWindow
    $port=Wait-For {if(Test-Path (Join-Path $root 'port.txt')){[int][IO.File]::ReadAllText((Join-Path $root 'port.txt'))}} 12 'HTTP fixture did not start'
    $wsus="http://127.0.0.1:$port"
    foreach($setting in @(@{Path=$policyKey;Name='WUServer';Type='String';Value=$wsus},@{Path="$policyKey\AU";Name='UseWUServer';Type='DWord';Value=1})){
        if(!(Test-Path $setting.Path)){New-Item -Path $setting.Path -Force|Out-Null}
        $prior=(Get-ItemProperty -LiteralPath $setting.Path).PSObject.Properties[$setting.Name]
        $saved+=@{Path=$setting.Path;Name=$setting.Name;Prior=$prior}
        New-ItemProperty -LiteralPath $setting.Path -Name $setting.Name -PropertyType $setting.Type -Value $setting.Value -Force|Out-Null
    }
    $seedPath=Join-Path $root 'seed.ps1'
    $seed=@'
param($Root,$Wsus)
$ErrorActionPreference='Stop'
try{
    Import-Module BitsTransfer
    $selected=Start-BitsTransfer -Source "$Wsus/Content/Lab/selected.cab" -Destination (Join-Path $Root 'selected.cab') -DisplayName 'WU Client Download' -Asynchronous -Priority Foreground -ProxyUsage NoProxy
    [IO.File]::WriteAllText((Join-Path $Root 'chosen.id'),$selected.JobId.ToString())
    $until=[DateTime]::UtcNow.AddSeconds(35)
    do{
        $selected=Get-BitsTransfer -JobId $selected.JobId
        if($selected.BytesTransferred -gt 0){break}
        Start-Sleep -Milliseconds 500
    }while([DateTime]::UtcNow -lt $until)
    if($selected.BytesTransferred -le 0 -or $selected.BytesTransferred -ge $selected.BytesTotal){throw 'No partial transfer'}
    Suspend-BitsTransfer -BitsJob $selected -Confirm:$false
    Set-BitsTransfer -BitsJob $selected -Priority Low
    $blocker=Start-BitsTransfer -Source "$Wsus/Content/Lab/blocker.cab" -Destination (Join-Path $Root 'blocker.cab') -DisplayName 'DC fixture queue blocker' -Asynchronous -Priority High -ProxyUsage NoProxy
    [IO.File]::WriteAllText((Join-Path $Root 'blocker.id'),$blocker.JobId.ToString())
    $until=[DateTime]::UtcNow.AddSeconds(35)
    do{
        $blocker=Get-BitsTransfer -JobId $blocker.JobId
        if($blocker.JobState -eq 'Transferring'){break}
        Start-Sleep -Milliseconds 500
    }while([DateTime]::UtcNow -lt $until)
    if($blocker.JobState -ne 'Transferring'){throw ('Queue blocker state '+$blocker.JobState)}
    Resume-BitsTransfer -BitsJob $selected -Asynchronous -Confirm:$false
    [IO.File]::WriteAllText((Join-Path $Root 'seed.done'),'ready')
}catch{[IO.File]::WriteAllText((Join-Path $Root 'seed.error'),($_|Out-String));exit 1}
'@
    [IO.File]::WriteAllText($seedPath,$seed,$bom)
    $exe=Join-Path $PSHOME 'powershell.exe'
    $arguments='-NoProfile -NonInteractive -ExecutionPolicy Bypass -File "'+$seedPath+'" -Root "'+$root+'" -Wsus "'+$wsus+'"'
    $action=New-ScheduledTaskAction -Execute $exe -Argument $arguments
    $settings=New-ScheduledTaskSettingsSet -MultipleInstances IgnoreNew -ExecutionTimeLimit (New-TimeSpan -Minutes 2)
    Register-ScheduledTask -TaskName $task -Action $action -Settings $settings -User SYSTEM -RunLevel Highest|Out-Null
    Start-ScheduledTask -TaskName $task
    $null=Wait-For {
        if(Test-Path (Join-Path $root 'seed.error')){throw [IO.File]::ReadAllText((Join-Path $root 'seed.error'))}
        if(Test-Path (Join-Path $root 'seed.done')){$true}
    } 85 'The native BITS fixture did not start'
    $chosen=[guid][IO.File]::ReadAllText((Join-Path $root 'chosen.id'))
    $queued=Wait-For {
        $job=Get-BitsTransfer -AllUsers|Where-Object JobId -eq $chosen
        if($job.JobState -eq 'Queued'){$job}
    } 30 'Native background BITS did not stay queued behind the higher priority fixture'
    $queuedBytes=[long]$queued.BytesTransferred
    $evidence.Queued=@{Guid=$chosen;State=[string]$queued.JobState;Bytes=$queuedBytes;Total=$queued.BytesTotal}
    Save-Evidence
    $commandFolder=Join-Path $root 'real-agent'
    New-Item -ItemType Directory -Path $commandFolder,$proofFolder|Out-Null
    $job=@{Id=[guid]::NewGuid().ToString('D');OutputChannel='Commands';Steps=@(@{Kind='PowerShell';Name='Test liveness';Code='Start-Sleep -Seconds 100'})}
    [IO.File]::WriteAllText((Join-Path $commandFolder 'job.json'),($job|ConvertTo-Json -Depth 5),$utf8)
    $process=Start-Process (Join-Path $Package 'Agent\DomainConsole.Agent.exe') -ArgumentList ('run "'+$commandFolder+'"') -PassThru -NoNewWindow
    $console=Join-Path $env:GITHUB_WORKSPACE 'DomainConsole-CSharp/Console'
    $pattern='(?s)ManualRebootTemplate59="""\r?\n(.*?)\r?\n""";'
    $outer=[regex]::Match([IO.File]::ReadAllText((Join-Path $console 'ManualReboot59.cs')),$pattern)
    if(!$outer.Success){throw 'Candidate SYSTEM template not found'}
    $logic=[IO.File]::ReadAllText((Join-Path $console 'Polling42/bits-resume187.ps1'))
    function Invoke-Automatic([int]$ExpectedRevision,[switch]$Concurrent){
        $job=Get-BitsTransfer -AllUsers|Where-Object JobId -eq $chosen
        if($job.JobState -ne 'Queued' -or [long]$job.BytesTransferred -ne $queuedBytes){throw 'Original queued GUID changed before admission'}
        $file=@($job.FileList)[0]
        $proof=@{Id=$chosen.ToString();UpdateId=$update;Revision=1;Url=$file.RemoteName;ObservedUtc=[DateTimeOffset]::UtcNow.ToString('o')}
        $state=@{Status='Running';ManagedSource54=$true;ManagedBits187=$proof
            ExecutorPid37=$process.Id;ExecutorStarted37=$process.StartTime.ToUniversalTime().ToString('o')}
        [IO.File]::WriteAllText((Join-Path $proofFolder 'status.json'),($state|ConvertTo-Json -Depth 5),$utf8)
        $request=@{Id=$chosen.ToString();State='Queued';Received=[long]$job.BytesTransferred;Total=[long]$job.BytesTotal
            RemoteName=$file.RemoteName;LocalName=$file.LocalName;ModifiedUtc=$job.ModificationTime.ToUniversalTime().ToString('o')
            PolicySource=$wsus;Automatic=$true;Proof=($proof.Clone());Operation=$id}
        $request.Proof.Revision=$ExpectedRevision
        $body=$logic.Replace('@@REQUEST@@',(Quote ($request|ConvertTo-Json -Depth 6 -Compress)))
        $newline=[Environment]::NewLine
        $wrapper='$ErrorActionPreference="Stop";try{$value=& {'+$newline+$body+$newline+'}|ConvertFrom-Json -ErrorAction Stop;'+
            '$value|ConvertTo-Json -Depth 12 -Compress|Set-Content (Join-Path $PSScriptRoot "result.tmp") -Encoding utf8;'+
            'Move-Item (Join-Path $PSScriptRoot "result.tmp") (Join-Path $PSScriptRoot "result.json") -Force}'+
            'catch{[IO.File]::WriteAllText((Join-Path $PSScriptRoot "error.txt"),$_.Exception.Message);exit 1}'
        $launcher=$outer.Groups[1].Value.Replace('@@DIRECTORY@@',(Quote 'BitsControl187')).Replace('@@BODY@@',(Quote $wrapper))
        $script=Join-Path $root ('invoke-'+[guid]::NewGuid().ToString('N')+'.ps1')
        [IO.File]::WriteAllText($script,$launcher,$bom)
        if($Concurrent){
            $callers=@(foreach($number in 1,2){
                $output=Join-Path $root ('caller-'+$number+'.json')
                $errorFile=Join-Path $root ('caller-'+$number+'.error')
                $body='$ErrorActionPreference="Stop";$ProgressPreference="SilentlyContinue";try{& '+(Quote $script)+'|Set-Content -Encoding UTF8 -LiteralPath '+(Quote $output)+
                    '}catch{$_.Exception.Message|Set-Content -Encoding UTF8 -LiteralPath '+(Quote $errorFile)+';exit 1}'
                $encoded=[Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes($body))
                $caller=Start-Process $exe -ArgumentList ('-NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand '+$encoded) -PassThru -NoNewWindow
                @{Process=$caller;Output=$output;Error=$errorFile}
            })
            return @(foreach($call in $callers){
                if(!$call.Process.WaitForExit(55000)){throw 'Concurrent launcher did not finish'}
                if(Test-Path -LiteralPath $call.Output){
                    $receipt=[IO.File]::ReadAllText($call.Output) | ConvertFrom-Json
                    @{Message=[string]$receipt.Message;AwaitGrowth=[bool]$receipt.AwaitGrowth;CollectedUtc=[string]$receipt.CollectedUtc}
                }elseif(Test-Path -LiteralPath $call.Error){
                    @{Message=[IO.File]::ReadAllText($call.Error);AwaitGrowth=$false}
                }else{throw ('Concurrent launcher produced no receipt · '+$call.Process.Id)}
            })
        }
        $json=& $exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File $script
        if($LASTEXITCODE){throw "Controller returned $LASTEXITCODE"}
        $json|ConvertFrom-Json
    }
    $marker=Join-Path (Join-Path $dcRoot 'BitsResume') ($chosen.ToString('N')+'.attempt')
    $serviceBefore=(Get-CimInstance Win32_Service -Filter "Name='BITS'").ProcessId
    $evidence.Refused=Invoke-Automatic 2
    Save-Evidence
    if($evidence.Refused.Message -notmatch 'пакета не подтверждено' -or (Test-Path $marker)){throw 'Wrong revision was not refused'}
    $evidence.Concurrent=@(Invoke-Automatic 1 -Concurrent)
    $admitted=@($evidence.Concurrent | Where-Object {$_.Message -like 'Запрос принят.*'})
    $rejected=@($evidence.Concurrent | Where-Object {$_.Message -match 'другой консолью|повторный запуск не создан|уже была отмечена'})
    Save-Evidence
    if(!(Test-Path $marker) -or $admitted.Count -ne 1 -or $rejected.Count -ne 1){
        throw 'Expected exactly one automatic attempt from two concurrent native callers'
    }
    $evidence.Repeat=Invoke-Automatic 1
    Save-Evidence
    if($evidence.Repeat.Message -notmatch 'уже была отмечена'){throw 'Fresh caller did not respect the persisted same-GUID attempt'}
    [IO.File]::WriteAllText((Join-Path $root 'release.txt'),'off')
    $null=Wait-For {
        $job=Get-BitsTransfer -AllUsers|Where-Object JobId -eq $chosen
        $evidence.LastObserved=@{Guid=$job.JobId;Bytes=$job.BytesTransferred;State=[string]$job.JobState
            Error=[string]$job.ErrorDescription}
        if([long]$evidence.LastObserved.Bytes -gt $queuedBytes){$true}
    } 145 'The original GUID did not move after the test scheduler blocker finished'
    $controlState=(Get-ScheduledTask -TaskName $control).State
    $evidence.After=@{Guid=$evidence.LastObserved.Guid;Bytes=$evidence.LastObserved.Bytes;State=$evidence.LastObserved.State;Controller=[string]$controlState
        SameServicePid=$serviceBefore -eq (Get-CimInstance Win32_Service -Filter "Name='BITS'").ProcessId}
    Save-Evidence
    if($controlState -in 'Queued','Running' -or !$evidence.After.SameServicePid){throw 'Unexpected active controller or restarted service'}
    Write-Output 'PASS native queued BITS admission, exact revision, concurrent admission, persistent marker, and continued partial transfer'
}catch{
    $evidence.Failure=$_.Exception.Message
    Save-Evidence
    throw
}finally{
    foreach($name in 'chosen','blocker'){
        $path=Join-Path $root ($name+'.id')
        if(Test-Path $path){
            $item=[guid][IO.File]::ReadAllText($path)
            Get-BitsTransfer -AllUsers|Where-Object JobId -eq $item|Remove-BitsTransfer -Confirm:$false -ErrorAction SilentlyContinue
        }
    }
    foreach($setting in $saved){
        if($null -eq $setting.Prior){Remove-ItemProperty -LiteralPath $setting.Path -Name $setting.Name -ErrorAction SilentlyContinue}
        else{Set-ItemProperty -LiteralPath $setting.Path -Name $setting.Name -Value $setting.Prior.Value}
    }
    Unregister-ScheduledTask -TaskName $task -Confirm:$false -ErrorAction SilentlyContinue
    Unregister-ScheduledTask -TaskName $control -Confirm:$false -ErrorAction SilentlyContinue
    if($server -and !$server.HasExited){Stop-Process -Id $server.Id}
}
