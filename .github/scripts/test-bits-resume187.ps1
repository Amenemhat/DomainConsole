param([Parameter(Mandatory)][string]$Template,[Parameter(Mandatory)][string]$Fixture)
$ErrorActionPreference='Stop'
$raw=[IO.File]::ReadAllText($Template)
function Import-Module {}
function Get-CimInstance { param($ClassName,$Filter) if ($ClassName -eq 'Win32_Process') { [pscustomobject]@{Name='TiWorker.exe'} } }
$env:windir=Join-Path $env:TEMP ('bits-fixture-'+[guid]::NewGuid().ToString('N'))
function Get-ItemProperty {
    param($LiteralPath)
    @{UseWUServer=1;WUServer='http://wsus.fixture.invalid:8530'}
}
function New-Object {
    param($ComObject)
    if($ComObject -eq 'Microsoft.Update.Session') {
        $session=[pscustomobject]@{}
        $session | Add-Member ScriptMethod CreateUpdateInstaller { @{IsBusy=$false} }
        return $session
    }
    @{IsBusy=$script:busy}
}
function Get-BitsTransfer {
    param([switch]$AllUsers)
    $script:reads++
    if($script:case -eq 'disappear' -and $script:reads -gt 1){return}
    if($script:case -eq 'read-fails' -and $script:reads -gt 1){throw 'snapshot denied'}
    $script:job
    if($script:case -eq 'duplicate' -or ($script:case -eq 'late-duplicate' -and $script:reads -gt 1)){$script:duplicate}
}
function Suspend-BitsTransfer {
    param($BitsJob,[switch]$Confirm)
    $script:calls+='Suspend'
    if($script:case -eq 'own-pause'){$BitsJob.JobState='Suspended'}
}
function Resume-BitsTransfer {
    param($BitsJob,[switch]$Asynchronous,[switch]$Confirm)
    if(!$Asynchronous){throw 'synchronous Resume'}
    $script:calls+='Resume'
    if($script:case -eq 'own-pause'){
        if($script:calls.Count -eq 2){throw 'temporary resume failure'}
        $BitsJob.JobState='Queued'
    }
    if($script:case -eq 'denied'){throw 'access denied'}
    if($script:case -eq 'finish'){$BitsJob.BytesTransferred=$BitsJob.BytesTotal;$BitsJob.JobState='Transferred'}
    if($script:case -eq 'growth'){$BitsJob.BytesTransferred+=5}
}
function Start-Sleep { param($Seconds) }

$id=[guid]::NewGuid()
$at=[datetime]::UtcNow
foreach($name in 'own-pause','now-transient','paused','queued','moving','active-reconnect','active-growing','foreign','duplicate','busy','bytes-changed','missing','denied','growth','disappear','read-fails','manual-old','manual-young','manual-time-changed'){
    $script:case=$name
    $request=Get-Content -LiteralPath $Fixture -Raw -Encoding UTF8 | ConvertFrom-Json
    $request.Id=$id.ToString()
    $modified=if($name -in 'manual-old','manual-time-changed'){$at.AddMinutes(-12)}else{$at}
    $request.ModifiedUtc=$modified.ToString('o')
    if($name -like 'manual-*'){$request.ManualJobAgeMinutes=10}
    if($name -eq 'now-transient'){$request.State='TransientError'}
    if($name -eq 'paused'){$request.State='Suspended'}
    if($name -in 'active-reconnect','active-growing'){$request.State='Transferring'}
    $state=if($name -eq 'moving'){'Transferring'}else{$request.State}
    $owner=if($name -eq 'foreign'){'NT AUTHORITY\LOCAL SERVICE'}else{'NT AUTHORITY\SYSTEM'}
    $script:job=[pscustomobject]@{
        DisplayName='WU Client Download'; OwnerAccount=$owner; JobId=if($name -eq 'missing'){[guid]::NewGuid()}else{$id}
        JobState=$state; BytesTransferred=if($name -in 'bytes-changed','active-growing'){[long]$request.Received+1}else{[long]$request.Received}
        BytesTotal=[long]$request.Total; CreationTime=$at.AddHours(-1)
        ModificationTime=if($name -eq 'manual-time-changed'){$at}else{$modified}
        FileList=@(@{RemoteName=$request.RemoteName;LocalName=$request.LocalName})
    }
    $script:duplicate=[pscustomobject]@{JobId=[guid]::NewGuid();FileList=$script:job.FileList}
    $script:busy=($name -eq 'busy')
    $script:reads=0
    $script:calls=@()
    $literal="'"+($request|ConvertTo-Json -Compress).Replace("'","''")+"'"
    $result=& ([ScriptBlock]::Create($raw.Replace("'{}'",$literal))) | ConvertFrom-Json
    $expected=switch($name) {
        'paused' {'Resume'}
        'now-transient' {'Resume'}
        'own-pause' {'Suspend,Resume,Resume'}
        {$_ -in 'queued','duplicate','active-reconnect','denied','growth','disappear','read-fails','manual-old'} {'Suspend,Resume'}
        default {''}
    }
    if(($script:calls -join ',') -ne $expected){throw "Wrong BITS actions for ${name}: $($script:calls -join ',') · $($result.Message)"}
    if(($name -in 'own-pause','now-transient','queued','duplicate','active-reconnect','paused','read-fails','manual-old') -ne [bool]$result.AwaitGrowth){throw "Wrong continuation state for ${name}"}
    if($name -eq 'disappear' -and $result.Message -notmatch 'больше не видно.+Windows Update'){throw 'Missing job was not diagnosed separately'}
    if($name -eq 'growth' -and $result.Message -notmatch '5 новых байт'){throw 'Byte growth was not confirmed'}
    if($name -eq 'denied' -and $result.Message -notmatch 'access denied'){throw 'Resume failure was hidden'}
    if($name -eq 'manual-young' -and $result.Message -notmatch 'не подтвердил'){throw 'Young native timestamp was not refused'}
    Write-Output "PASS BITS resume $name"
}

function Get-Process {
    param($Id)
    @{ProcessName='DomainConsole.Agent';StartTime=$script:executorStart}
}
$fixtureRoot=Join-Path ([IO.Path]::GetTempPath()) ('dc-bits187-'+[guid]::NewGuid().ToString('N'))
$previousRoot=$env:ProgramData
try {
    $env:ProgramData=$fixtureRoot
    $operation=[guid]::NewGuid()
    $jobPath=Join-Path $fixtureRoot ('DomainConsoleCSharp\'+$operation.ToString())
    New-Item -ItemType Directory -Path $jobPath -Force | Out-Null
    $script:executorStart=[DateTime]::UtcNow
    $remoteTime=([DateTimeOffset]$script:executorStart).ToOffset([TimeSpan]::FromHours(3)).ToString('o')
    $proof=@{Id=$id.ToString();UpdateId=[guid]::NewGuid().ToString();Revision=4;Url=$request.RemoteName;ObservedUtc=$remoteTime}
    $state=@{Id=$operation.ToString('D');Status='Running';ManagedSource54=$true;ManagedBits187=$proof
             ExecutorPid37=42;ExecutorStarted37=$remoteTime}
    $state | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath (Join-Path $jobPath 'status.json') -Encoding UTF8
    $request | Add-Member -NotePropertyName Proof -NotePropertyValue $proof
    $request | Add-Member -NotePropertyName Operation -NotePropertyValue ($operation.ToString())
    $request.Automatic=$true
    $request.ModifiedUtc=$at.ToString('o')
    $request.ManualJobAgeMinutes=0
    $script:job.CreationTime=$at.AddHours(-92)
    $script:case='automatic'
    $script:reads=0
    $script:calls=@()
    $literal="'"+($request | ConvertTo-Json -Depth 6 -Compress).Replace("'","''")+"'"
    $autoScript=[ScriptBlock]::Create($raw.Replace("'{}'",$literal))
    $script:case='late-duplicate'
    $race069=& $autoScript | ConvertFrom-Json
    if($race069.AwaitGrowth -or $script:calls.Count -or $race069.Attempt -or $race069.Message -notmatch 'Изменений нет'){throw 'Second transfer appeared before dispatch'}
    $script:case='automatic'
    $script:reads=0
    $accepted=& $autoScript | ConvertFrom-Json
    $again=& $autoScript | ConvertFrom-Json
    if(!$accepted.AwaitGrowth -or $accepted.Attempt -ne 1 -or $again.AwaitGrowth -or ($script:calls -join ',') -ne 'Suspend,Resume' -or
       $again.Message -notmatch 'уже была'){
        throw "Single automatic attempt was not persisted. $($accepted.Message) / $($again.Message)"
    }
    $checkpoint610=Join-Path $env:ProgramData ('DomainConsoleCSharp\BitsResume\'+$id.ToString('N')+'.attempt')
    [IO.File]::SetLastWriteTimeUtc($checkpoint610,[datetime]::UtcNow.AddMinutes(-16))
    $retry610=& $autoScript | ConvertFrom-Json
    [IO.File]::SetLastWriteTimeUtc($checkpoint610,[datetime]::UtcNow.AddMinutes(-16))
    $held610=& $autoScript | ConvertFrom-Json
    if($retry610.Attempt -ne 2 -or !$retry610.AwaitGrowth -or $held610.AwaitGrowth -or $script:calls.Count -ne 4){throw 'Second stalled retry was lost or exceeded'}
    $script:calls=@()
    $script:job.BytesTransferred+=17
    $request.Received=$script:job.BytesTransferred
    $request.Proof.Revision=5
    $literal="'"+($request | ConvertTo-Json -Depth 6 -Compress).Replace("'","''")+"'"
    $mismatch=& ([ScriptBlock]::Create($raw.Replace("'{}'",$literal))) | ConvertFrom-Json
    if($mismatch.Message -notmatch 'пакета не подтверждено' -or $script:calls.Count -ne 0){throw 'Changed update revision was accepted'}
    $request.Proof.Revision=4
    $literal="'"+($request | ConvertTo-Json -Depth 6 -Compress).Replace("'","''")+"'"
    $autoScript=[ScriptBlock]::Create($raw.Replace("'{}'",$literal))
    $retry=& $autoScript | ConvertFrom-Json
    $last=& $autoScript | ConvertFrom-Json
    if(!$retry.AwaitGrowth -or $retry.Attempt -ne 1 -or $last.AwaitGrowth -or
       $last.Message -notmatch 'уже была' -or ($script:calls -join ',') -ne 'Suspend,Resume'){
        throw "The second attempt or the persisted limit was incorrect. $($retry.Message) / $($last.Message)"
    }
    $script:job.BytesTransferred+=3
    $request.Received=$script:job.BytesTransferred
    $literal="'"+($request | ConvertTo-Json -Depth 6 -Compress).Replace("'","''")+"'"
    $autoScript=[ScriptBlock]::Create($raw.Replace("'{}'",$literal))
    $third=& $autoScript | ConvertFrom-Json
    $same=& $autoScript | ConvertFrom-Json
    if (!$third.AwaitGrowth -or $third.Attempt -ne 1 -or $same.AwaitGrowth -or $script:calls.Count -ne 4) {
        throw "Failed to distinguish a new stall from a duplicate: $($third.Message)"
    }
    $script:job.BytesTransferred++
    $request.Received=$script:job.BytesTransferred
    $script:case='finish'
    $literal="'"+($request | ConvertTo-Json -Depth 6 -Compress).Replace("'","''")+"'"
    $autoScript=[ScriptBlock]::Create($raw.Replace("'{}'",$literal))
    $done=& $autoScript | ConvertFrom-Json
    $late=& $autoScript | ConvertFrom-Json
    if ($done.Attempt -ne 1 -or $script:calls.Count -ne 6 -or $script:job.BytesTransferred -ne $script:job.BytesTotal -or $late.Attempt -ne 0) {
        throw "Did not finish multi-day transfer or retried after completion: $($done.Message)"
    }
    $script:case='local068'
    $script:job.JobState='Transferring'
    $script:job.BytesTransferred=65
    $script:job.JobId=[guid]::NewGuid()
    $proof.Id=$script:job.JobId.ToString()
    $request.Id=$proof.Id;$request.State='Transferring';$request.Received=65
    $request|Add-Member NoteProperty Local068 $true
    $state|ConvertTo-Json -Depth 6|Set-Content (Join-Path $jobPath 'status.json') -Encoding UTF8
    $literal="'"+($request | ConvertTo-Json -Depth 6 -Compress).Replace("'","''")+"'"
    $localScript=[ScriptBlock]::Create($raw.Replace("'{}'",$literal))
    $script:calls=@()
    New-Item (Join-Path $jobPath 'stop-now.flag') -ItemType File|Out-Null
    $denied=& $localScript|ConvertFrom-Json
    if($script:calls.Count){throw 'Stop was ignored'}
    Remove-Item (Join-Path $jobPath 'stop-now.flag')
    $first=& $localScript|ConvertFrom-Json
    $second=& $localScript|ConvertFrom-Json
    if(!$first.AwaitGrowth -or $second.AwaitGrowth -or $script:calls.Count -ne 2){throw "Local stall failed · $($first.Message) · $($second.Message)"}
    $script:job.JobId=[guid]::NewGuid()
    $proof.Id=$script:job.JobId.ToString()
    $proof.SystemOwned=$true;$proof.PolicySource=$request.PolicySource;$proof.LocalName=$request.LocalName
    $proof.Total=$request.Total;$proof.Bytes=65
    $request.Id=$proof.Id;$request.Local068=$false
    $request|Add-Member NoteProperty Ended068 $true
    $request|Add-Member NoteProperty At068 ([datetime]::UtcNow.ToString('o'))
    $request|Add-Member NoteProperty Owner068 'fixture'
    $state.Id=$operation.ToString();$state.Status='Failed';$state.Ended=$remoteTime;$state.LastTransfer068=$proof
    $state|ConvertTo-Json -Depth 6|Set-Content (Join-Path $jobPath 'status.json') -Encoding UTF8
    @{Id=$state.Id;ConsoleId37='fixture'}|ConvertTo-Json|Set-Content (Join-Path $jobPath 'job.json') -Encoding UTF8
    $control=Join-Path (Split-Path $jobPath) 'control37.json'
    @{Protocol=1;OwnerId='fixture';JobIds=@([guid]::NewGuid().ToString())}|ConvertTo-Json|Set-Content $control -Encoding UTF8
    $literal="'"+($request | ConvertTo-Json -Depth 6 -Compress).Replace("'","''")+"'"
    $endedScript=[ScriptBlock]::Create($raw.Replace("'{}'",$literal))
    $script:calls=@()
    $null=& $endedScript
    if($script:calls.Count){throw 'Other reservation ignored'}
    Remove-Item $control
    $first=& $endedScript|ConvertFrom-Json
    $second=& $endedScript|ConvertFrom-Json
    if(!$first.AwaitGrowth -or $second.AwaitGrowth -or $script:calls.Count -ne 2){throw "Ended transfer failed · $($first.Message)"}
    'PASS 068 ended transfer and conflicting reservation'
    'PASS 068 local agent stalled transfer, deduplication and Stop'
    Write-Output 'PASS four distinct BITS stalls to completion and duplicate suppression, update revision and offset timestamps'
}finally{
    $env:ProgramData=$previousRoot
    if(Test-Path -LiteralPath $fixtureRoot){Remove-Item -LiteralPath $fixtureRoot -Recurse -Force}
}
