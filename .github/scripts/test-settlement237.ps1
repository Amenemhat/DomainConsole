param([Parameter(Mandatory=$true)][string]$Script)
$ErrorActionPreference='Stop'
$fixture=Join-Path ([IO.Path]::GetTempPath()) ('settle237-'+[guid]::NewGuid())
$old=$env:ProgramData
$env:ProgramData=$fixture
try {
 $code=[scriptblock]::Create((Get-Content (Join-Path (Split-Path $Script) 'settlement061.ps1') -Raw -Encoding UTF8))
 $owner='console'
 $id=[guid]::NewGuid().ToString()
 $other=[guid]::NewGuid().ToString()
 $root=Join-Path $fixture DomainConsoleCSharp
 $dir=Join-Path $root $id
 New-Item $dir -ItemType Directory -Force|Out-Null
 $control=Join-Path $root 'control37.json'
 $statusFile=Join-Path $dir 'status.json'
 $grace=120
 $manualRepair=$false
 $exe=Join-Path $root 'DomainConsole.Agent.exe'
 $born=[datetime]::UtcNow.AddMinutes(-60)
 $data=@{OwnerId=$owner;OwnerLabel='fixture';AgentPath37=$exe;Protocol=1;JobIds=@($id,$other);PlanId=$id;LastJobId=$id}
 $jobdata=@{Id=$id;PlanId37=$id;ConsoleId37=$owner;Steps=@(@{Kind='Updates'})}
 $jobdata|ConvertTo-Json -Depth 9|Set-Content (Join-Path $dir 'job.json') -Encoding UTF8
 $record=@{Id=$id;Status='InterventionRequired';Ended='';Step=1;Stage='Скачивание Windows Update · BITS в очереди';HasUpdateSteps=$true;Error='Ожидание передачи BITS завершено.';ExecutorPid37=17;ExecutorStarted37=$born.ToString('o')}
 function Get-CimInstance {param($ClassName,$Filter,$ErrorAction) if($live.Value){[pscustomobject]@{CommandLine='run "'+$dir+'"';ProcessId=17;ExecutablePath=$exe}}}
 function Get-ScheduledTask {param($TaskPath,$ErrorAction,$TaskName) if($live.Value){[pscustomobject]@{TaskName='DomainConsoleCSharp-'+$id;Actions=@(@{Arguments='run "'+$dir+'"';Execute=$exe});State='Running'}}}
 function Get-Process {param($Id,$ErrorAction)
  $proc=[pscustomobject]@{StartTime=$born;Path=$exe;ProcessName='DomainConsole.Agent';Handle=1;HasExited=$false}
  $proc|Add-Member ScriptMethod Kill {$live.Value=$false}
  $proc|Add-Member ScriptMethod WaitForExit {param($ms) return $true}
  return $proc
 }
 function Check237($expected){
  $reply=& $code|ConvertFrom-Json
  if($reply.Kind -ne $expected){throw "Expected $expected received $($reply.Kind) $($reply.Message)"}
 }
 $live=[ref]$true
 $data|ConvertTo-Json|Set-Content $control -Encoding UTF8
 $record|ConvertTo-Json|Set-Content $statusFile -Encoding UTF8
 $owner='foreign';Check237 Held;$owner='console'
 $record.Stage='Установка Windows Update';$record|ConvertTo-Json|Set-Content $statusFile -Encoding UTF8
 Check237 Held
 $record.Stage='Скачивание Windows Update · BITS в очереди';$record|ConvertTo-Json|Set-Content $statusFile -Encoding UTF8
 Check237 Stopping
 if(!$live.Value){throw 'Stopped before grace interval'}
 $grace=0
 $record.LastMovementUtc='2026-01-02T03:04:05Z'
 $record|ConvertTo-Json|Set-Content $statusFile -Encoding UTF8
 Check237 Held
 if(!$live.Value){throw 'Changing transfer was terminated'}
 $record.Remove('LastMovementUtc')
 $record|ConvertTo-Json|Set-Content $statusFile -Encoding UTF8
 Check237 Released
 $saved=Get-Content $statusFile -Raw -Encoding UTF8|ConvertFrom-Json
 if(!$saved.Ended -or $saved.Error -ne $record.Error -or $live.Value -or (Get-Content $control -Raw|ConvertFrom-Json).JobIds[0] -ne $other){throw 'Lost evidence or wrong reservation removed'}
 Check237 Gone
 $data|ConvertTo-Json|Set-Content $control -Encoding UTF8
 Remove-Item $statusFile
 Check237 Held
 New-Item (Join-Path $dir 'delivery.lock') -ItemType File|Out-Null
 Check237 Released

 Remove-Item $statusFile
 $data|ConvertTo-Json|Set-Content $control -Encoding UTF8
 $flag=Join-Path $dir 'submitted.flag'
 New-Item $flag -ItemType File|Out-Null
 $localTask=[pscustomobject]@{TaskName='DomainConsoleCSharp-'+$id;Actions=@(@{Arguments='run "'+$dir+'"';Execute=$exe});State='Ready'}
 $info237=[pscustomobject]@{LastTaskResult=267011}
 function Get-ScheduledTask {param($TaskPath,$ErrorAction,$TaskName) $localTask}
 function Get-ScheduledTaskInfo {param($InputObject,$ErrorAction) $info237}
 function Disable-ScheduledTask {param($InputObject,$ErrorAction) $InputObject.State='Disabled'}
 Check237 Held
 $manualRepair=$true
 $info237.LastTaskResult=0
 Check237 Held
 if($localTask.State -ne 'Ready'){throw 'Changed previously run job'}
 $info237.LastTaskResult=267011
 $live.Value=$true
 Check237 Held
 $live.Value=$false
 $data.PlanId=$other
 $data|ConvertTo-Json|Set-Content $control -Encoding UTF8
 Check237 Held
 $data.PlanId=$id
 $data|ConvertTo-Json|Set-Content $control -Encoding UTF8
 $locked=[IO.File]::Open((Join-Path $dir 'delivery.lock'),'Open','ReadWrite','None')
 try{$busy=$false;try{& $code|Out-Null}catch{$busy=$true};if(!$busy -or (Test-Path $statusFile)){throw 'Failed to protect held delivery'}}
 finally{$locked.Dispose()}
 Check237 Released
 if($localTask.State -ne 'Disabled' -or !(Get-Content $statusFile -Raw|ConvertFrom-Json).Ended){throw 'Registration not settled'}
 Write-Output 'PASS registered, unknown, live, foreign plan, held delivery and never started'
 Write-Output 'Scoped observer stop, protected install, original error, foreign ownership and delivery rollback passed.'
}finally{$env:ProgramData=$old;Remove-Item $fixture -Force -Recurse}
