param([Parameter(Mandatory=$true)][string]$Script)
$ErrorActionPreference='Stop'
# Production transmits the embedded Unicode script as a string, not an ANSI file.
$body=[scriptblock]::Create([IO.File]::ReadAllText($Script,[Text.Encoding]::UTF8))
$oldProgramData=$env:ProgramData
$fixture=Join-Path $env:TEMP ('control56-'+[guid]::NewGuid())
$env:ProgramData=$fixture
try {
 $root=Join-Path $fixture 'DomainConsoleCSharp'
 New-Item $root -ItemType Directory -Force|Out-Null
 $orphan=[guid]::NewGuid().ToString();$taskId=[guid]::NewGuid().ToString();$agentId=[guid]::NewGuid().ToString();$knownId=[guid]::NewGuid().ToString()
 $file=Join-Path $root 'control37.json'
 $control=@{Protocol=1;OwnerId='fixture-owner';OwnerLabel='Fixture';PlanId='fixture-plan';LastJobId=$orphan;UpdatedUtc=[datetime]::UtcNow.AddMinutes(-10).ToString('o');JobIds=@($orphan,$taskId,$agentId,$knownId)}
 $control|ConvertTo-Json -Depth 8|Set-Content $file -Encoding UTF8
 New-Item (Join-Path $root $knownId) -ItemType Directory|Out-Null
 '{}'|Set-Content (Join-Path (Join-Path $root $knownId) 'job.json') -Encoding UTF8
 function Get-ScheduledTask { [pscustomobject]@{TaskName="DomainConsoleCSharp-$taskId";State='Ready';Actions=@()} }
 function Get-CimInstance { param($ClassName,$Filter) if($ClassName -eq 'Win32_OperatingSystem'){return [pscustomobject]@{LastBootUpTime=(Get-Date).AddHours(-1)}}; [pscustomobject]@{ProcessId=1234;CommandLine="agent run $agentId";CreationDate=Get-Date} }
 $pick068=$orphan
 $reply=(& $body)|ConvertFrom-Json
 if(@($reply.Removed).Count -ne 1 -or $reply.Removed[0] -ne $orphan){throw 'Repair removed wrong reservation'}
 $after=Get-Content $file -Raw|ConvertFrom-Json
 if(@($after.JobIds).Count -ne 3 -or $after.OwnerId -ne 'fixture-owner' -or $after.PlanId -ne 'fixture-plan'){throw 'Repair changed unrelated state'}
 if(!(Test-Path $reply.Backup)){throw 'Repair backup missing'}
 $again=(& $body)|ConvertFrom-Json
 if(@($again.Removed).Count){throw 'Repair is not idempotent'}

 $oldId=[guid]::NewGuid().ToString();$sameBootId=[guid]::NewGuid().ToString();$pendingId=[guid]::NewGuid().ToString()
 foreach($id in @($oldId,$sameBootId,$pendingId)){
  $folder=Join-Path $root $id;New-Item $folder -ItemType Directory|Out-Null
  '{}'|Set-Content (Join-Path $folder 'job.json') -Encoding UTF8
  $at=if($id -eq $sameBootId){[datetime]::UtcNow.AddMinutes(-10)}else{[datetime]::UtcNow.AddDays(-2)}
  @{Id=$id;Status='Running';Started=$at.ToString('o');Updated=$at.ToString('o');Ended='';Stage='Installation';RestoreStatus=$(if($id -eq $pendingId){'Pending'}else{'NotRequested'});DiagnosticStatus='NotRequested'}|ConvertTo-Json|Set-Content (Join-Path $folder 'status.json') -Encoding UTF8
 }
 $after.JobIds=@($oldId,$sameBootId,$pendingId);$after|ConvertTo-Json -Depth 8|Set-Content $file -Encoding UTF8
 function Get-ScheduledTask { [pscustomobject]@{TaskName="DomainConsoleCSharp-$oldId";State='Ready';Actions=@()} }
 $lockedPath=Join-Path (Join-Path $root $sameBootId) 'status.json'
 $before=Get-FileHash $lockedPath
 $lock=[IO.File]::Open($lockedPath,[IO.FileMode]::Open,[IO.FileAccess]::ReadWrite,[IO.FileShare]::None)
 try{
  $pick068=$oldId
  $recovered=(& $body)|ConvertFrom-Json
  $lockedRow=@($recovered.Rows|Where-Object Id -eq $sameBootId)
  if($lockedRow.Count -ne 1 -or $lockedRow[0].CanRelease -or !$lockedRow[0].StatusLocked){
   throw 'Exclusive status lock did not produce a retained reservation'
  }
 }finally{$lock.Dispose()}
 if((Get-FileHash $lockedPath).Hash -ne $before.Hash){throw 'Locked status was changed'}
 if(@($recovered.Removed).Count -ne 1 -or $recovered.Removed[0] -ne $oldId){throw 'Prior-boot reconciliation removed wrong jobs'}
 $old=Get-Content (Join-Path (Join-Path $root $oldId) 'status.json') -Raw|ConvertFrom-Json
 if($old.Status -ne 'InterventionRequired' -or !$old.Ended -or !$old.Error.StartsWith('DC_INTERRUPTED46:')){throw 'Interrupted outcome not preserved'}
 if(!@(Get-ChildItem (Join-Path $root $oldId) -Filter '*.bak').Count){throw 'Interrupted status backup missing'}
 # Two provably stale siblings. Select exactly one under the mutex.
 $owner068='fixture-owner';$plan068=$after.PlanId;$done068=$true
 $pair=@([guid]::NewGuid().ToString(),[guid]::NewGuid().ToString())
 foreach($n in $pair){
  $f=Join-Path $root $n;New-Item $f -ItemType Directory|Out-Null
  @{Id=$n;ConsoleId37=$owner068;PlanId37=$plan068}|ConvertTo-Json|Set-Content (Join-Path $f 'job.json') -Encoding UTF8
  $stamp=[datetime]::UtcNow.AddDays(-1).ToString('o')
  @{Id=$n;Status='Running';Started=$stamp;Updated=$stamp;Ended='';RestoreStatus='NotRequested';DiagnosticStatus='NotRequested'}|ConvertTo-Json|Set-Content (Join-Path $f 'status.json') -Encoding UTF8
 }
 $after.JobIds=$pair;$after.LastJobId=$pair[0];$after|ConvertTo-Json|Set-Content $file -Encoding UTF8
 $otherFile=Join-Path (Join-Path $root $pair[1]) 'status.json'
 $h=(Get-FileHash $otherFile).Hash
 $pick068=$pair[0]
 $one=& $body|ConvertFrom-Json
 if($one.Removed.Count -ne 1 -or $one.Removed[0] -ne $pick068 -or (Get-FileHash $otherFile).Hash -ne $h -or $one.Plan -ne $plan068){throw 'Wrong sibling released'}
 $pick068=$pair[1];$owner068='another'
 if((& $body|ConvertFrom-Json).Removed.Count){throw 'Foreign owner'}
 $owner068='fixture-owner';$inline068=$true
 $two=& $body|ConvertFrom-Json
 $final=Get-Content $file -Raw|ConvertFrom-Json
 if($two.Removed.Count -ne 1 -or $final.OwnerId -or $final.OwnerLabel -or $final.PlanId -or $final.JobIds.Count -or $final.LastJobId){throw 'Stranded owner'}
 $final.OwnerId=$owner068;$final.PlanId=$plan068;$final|ConvertTo-Json|Set-Content $file -Encoding UTF8
 $done068=$false;$null=& $body
 if(!(Get-Content $file -Raw|ConvertFrom-Json).PlanId){throw 'Active plan lost'}
 $done068=$true;$null=& $body
 if((Get-Content $file -Raw|ConvertFrom-Json).PlanId){throw 'Finished empty plan retained'}
 foreach($pending in 'Running','LegacyRunning','Pending'){
  $after.JobIds=@($pick068);$after.LastJobId=$pick068
  $after|ConvertTo-Json|Set-Content $file -Encoding UTF8
  $old=@{Id=$pick068;Status='Failed';Error='original';Updated=$stamp;Ended=$stamp;DiagnosticStatus=$pending;DiagnosticStarted=[datetime]::UtcNow.ToString('o')}
  $old|ConvertTo-Json|Set-Content $otherFile -Encoding UTF8
  if((& $body|ConvertFrom-Json).Removed.Count){throw 'Current diagnostics released'}
  $old.DiagnosticStarted=$stamp;$old|ConvertTo-Json|Set-Content $otherFile -Encoding UTF8
  if((& $body|ConvertFrom-Json).Removed.Count -ne 1){throw 'Old diagnostics retained'}
  $repaired=Get-Content $otherFile -Raw|ConvertFrom-Json
  if($repaired.Error -ne 'original' -or $repaired.Status -ne 'Failed' -or $repaired.DiagnosticStatus -ne 'Failed' -or !$repaired.DiagnosticEnded){throw 'Changed primary result'}
 }
 'PASS 068 scoped release, stale sibling, foreign owner, empty and active plans'
 'Control60 repair: orphan and prior-boot dead task released; same-boot, active and recovery-pending jobs retained; backups and idempotence verified.'
} finally {
 $env:ProgramData=$oldProgramData
 Remove-Item $fixture -Recurse -Force -ErrorAction SilentlyContinue
}

& (Join-Path $PSScriptRoot "test-settlement237.ps1") -Script $Script
