# Isolated fixture. No Windows services, credentials or scheduler.
$ErrorActionPreference='Stop'
$root=Join-Path $PSScriptRoot '../../DomainConsole-CSharp/Console'
$template=Get-Content (Join-Path $root 'Polling42/bits-resume187.ps1') -Raw -Encoding UTF8
$fixture=Join-Path ([IO.Path]::GetTempPath()) ('control611-'+[guid]::NewGuid())
$prior=$env:ProgramData
$env:ProgramData=$fixture
function Test-DcSystem061($owner){$owner -eq 'SYSTEM'}
function Get-ItemProperty($path){@{WUServer='http://wsus.invalid:8530';UseWUServer=1}}
function Get-BitsTransfer([switch]$AllUsers){$script:queue}
function Set-BitsTransfer($BitsJob,$Priority){
 if($BitsJob.JobId -ne $script:id){throw 'Wrong target'}
 $script:writes++
 $BitsJob.Priority=$Priority
}
function Remove-BitsTransfer($BitsJob,[switch]$Confirm){
 if($BitsJob.JobId -ne $script:id){throw 'Wrong target'}
 $script:queue=@($script:queue|Where-Object JobId -ne $script:id)
}
function Run611($op,$context='$true'){
 $raw=$template.Replace('[Security.Principal.WindowsIdentity]::GetCurrent().IsSystem',$context)
 $args611=$script:q.Clone()
 $args611.Verb611=$op
 $json=$args611|ConvertTo-Json -Compress
 $code=$raw.Replace('@@REQUEST@@',"'"+$json.Replace("'","''")+"'")
 $result=& ([scriptblock]::Create($code))|ConvertFrom-Json
 if(!$result.Ok){Write-Host $result.Message}
 return $result.Ok
}
try{
 $script:id=[guid]::NewGuid()
 $script:writes=0
 $script:q=@{Id=[string]$script:id;PolicySource='http://wsus.invalid:8530';RemoteName='http://wsus.invalid:8530/Content/AA/a.cab';LocalName='C:\Windows\a.cab';State='Queued';Priority='High';Received=20;Total=100;Desired='Foreground'}
 $file=[pscustomobject]@{RemoteName=$q.RemoteName;LocalName=$q.LocalName}
 $job=[pscustomobject]@{JobId=$script:id;JobState='Queued';DisplayName='WU Client Download';OwnerAccount='SYSTEM';BytesTransferred=20;BytesTotal=100;Priority='High';FileList=@($file)}
 $other=$job.psobject.Copy();$other.JobId=[guid]::NewGuid();$other.BytesTransferred=8
 $script:queue=@($job,$other)
 if((Run611 Priority '$false') -or $writes){throw 'Context not checked'}
 if(!(Run611 Priority) -or $job.Priority -ne 'Foreground'){throw 'Priority not applied'}
 $q.Priority='Foreground'
 if(!(Run611 Restore) -or $job.Priority -ne 'High'){throw 'Priority not restored'}
 $q.Priority='High'
 if(Run611 Delete){throw 'No confirmation'}
 $q.Confirmed=$true
 $job.BytesTransferred++
 if(Run611 Delete){throw 'Deleted a moving job'}
 $q.Received++
 if(!(Run611 Delete) -or $queue.Count -ne 1 -or $queue[0].JobId -ne $other.JobId -or $other.Priority -ne 'High' -or $writes -ne 2){throw 'Lost unrelated job'}
 # Replay the same recovery markers after a fresh load. No desktop or SYSTEM token required.
 $source=Get-Content (Join-Path $root '../Shared/Readiness231.cs') -Raw -Encoding UTF8
 $restore=[regex]::Match($source,'(?s)public const string RestorePriority611="""(.*?)""";').Groups[1].Value
 . ([scriptblock]::Create($restore.Replace('[Security.Principal.WindowsIdentity]::GetCurrent().IsSystem','$true')))
 $save=Join-Path $fixture ('DomainConsoleCSharp\Controls\priority-'+$script:id+'.json')
 $queue=@($job,$other)
 function Save-Fixture611($age,$initiator='Auto611'){
  @{Id=[string]$script:id;Leader=[string]$script:id;Initiator=$initiator;ChangedUtc=[datetime]::UtcNow.AddMinutes(-$age).ToString('o');Bytes=$job.BytesTransferred;Priority='High';Applied='Foreground'}|
   ConvertTo-Json|Set-Content -LiteralPath $save -Encoding utf8
 }
 $job.Priority='Foreground'
 Save-Fixture611 0
 Restore-DcPriority611 $queue
 if($writes -ne 2){throw 'Premature restoration'}
 $job.BytesTransferred++
 Restore-DcPriority611 $queue
 if($writes -ne 3 -or $job.Priority -ne 'High'){throw 'Growth did not restore priority'}
 $job.Priority='Foreground'
 Save-Fixture611 8
 Restore-DcPriority611 $queue
 if($writes -ne 4 -or $job.Priority -ne 'High'){throw 'Ineffective boost retained'}
 $job.Priority='Foreground'
 Save-Fixture611 8 Manual
 Restore-DcPriority611 $queue
 if($writes -ne 4 -or $job.Priority -ne 'Foreground'){throw 'Manual choice overridden'}
 Save-Fixture611 8
 Restore-DcPriority611 @($other)
 if($writes -ne 4 -or (Test-Path $save) -or $other.Priority -ne 'High'){throw 'New GUID inherited priority'}
 'SYSTEM control fixture passed'
}finally{
 $env:ProgramData=$prior
 if(Test-Path -LiteralPath $fixture){Remove-Item -LiteralPath $fixture -Recurse -Force}
}
