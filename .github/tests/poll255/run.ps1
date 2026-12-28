$ErrorActionPreference='Stop'
if ($env:GITHUB_ACTIONS -ne 'true' -or $env:RUNNER_ENVIRONMENT -ne 'github-hosted') { throw 'Disposable CI only' }
Enable-PSRemoting -SkipNetworkProfileCheck -Force
$account='dcProbe'+[guid]::NewGuid().ToString('N').Substring(0,8)
$secret=[guid]::NewGuid().ToString('N')+'9!aB'
$reg='HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System'
$old=(Get-ItemProperty $reg).LocalAccountTokenFilterPolicy
$trusted=(Get-Item WSMan:\localhost\Client\TrustedHosts).Value
try {
 New-LocalUser $account -Password (ConvertTo-SecureString $secret -AsPlainText -Force) | Out-Null
 Add-LocalGroupMember -Group (Get-LocalGroup -SID 'S-1-5-32-544').Name -Member $account
 New-ItemProperty $reg -Name LocalAccountTokenFilterPolicy -Value 1 -PropertyType DWord -Force | Out-Null
 Set-Item WSMan:\localhost\Client\TrustedHosts 'localhost,127.0.0.1' -Force
 $id=(Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Cryptography').MachineGuid
 $folder=Join-Path $env:ProgramData 'DomainConsoleCSharp\Snapshot41'
 # Provision this new account's Windows profile outside both measured intervals.
 $credential=[pscredential]::new("$env:COMPUTERNAME\$account",(ConvertTo-SecureString $secret -AsPlainText -Force))
 $fixtureSession=New-PSSession -ComputerName 127.0.0.1 -Credential $credential -Authentication Negotiate -ErrorAction Stop
 try {
  if((Invoke-Command -Session $fixtureSession -ScriptBlock { $env:COMPUTERNAME }) -ne $env:COMPUTERNAME){throw 'Wrong disposable endpoint'}
 } finally { Remove-PSSession $fixtureSession }
 $candidate=Resolve-Path '.github/tests/poll255/bin/Release/net10.0-windows/Compare.exe'
 $secret | & $candidate.Path "$env:COMPUTERNAME\$account" $id 'none' 'none' 'clean'
 if($LASTEXITCODE -or (Get-ScheduledTask -TaskName 'DomainConsoleCSharp-Snapshot41' -ErrorAction SilentlyContinue)){throw 'Unexpected task or error during fresh remote read'}
 # Compare the same already-installed collector in both versions, outside measured intervals.
 if($env:BASELINE060 -in '0fc18a4a634b8b038a584c5845bce30c84b0f756','2a4a17ea947c61d76e7826679e8ad013205d88da','4fb0aebb4d1a5575a84c79742a63558346c89656','98fba06a30a5d9d001d61ee5c6bb17d33c5a0c72','ddb4298041204f288c163383c116edff121c3fed','399967eb58dc77f0e475254e7830098fec4414ad','e8addc5e5f1facfdeb73a251b90817fc417f2b10','0693fd1d714cfd63ef00ef1fd543c532aca95a03','e58899b484a1b9ecd2c102daeb57291a389b6df5'){
  $legacy=New-ScheduledTaskAction -Execute (Join-Path $env:windir 'System32\WindowsPowerShell\v1.0\powershell.exe') -Argument ('-NoLogo -NoProfile -NonInteractive -ExecutionPolicy Bypass -File "'+$folder+'\collect.ps1"')
  $principal=New-ScheduledTaskPrincipal -UserId SYSTEM -LogonType ServiceAccount -RunLevel Highest
  $settings=New-ScheduledTaskSettingsSet -ExecutionTimeLimit ([TimeSpan]::FromSeconds(60)) -MultipleInstances IgnoreNew
  Register-ScheduledTask -TaskName 'DomainConsoleCSharp-Snapshot41' -Action $legacy -Principal $principal -Settings $settings -ErrorAction Stop|Out-Null
 }
 $seq=0
 $rows=foreach($version in 'previous','.','previous','.','previous','.','.','previous') {
  $seq++
  $last='none'
  if(Test-Path "$folder\run.json"){$last=(Get-Content "$folder\run.json" -Raw|ConvertFrom-Json).Id}
  if(Test-Path "$folder\result.json"){
   $r=Get-Content "$folder\result.json" -Raw|ConvertFrom-Json
   $r.CollectedUtc=[DateTime]::UtcNow.AddMinutes(-3).ToString('o')
   $r|ConvertTo-Json -Depth 30|Set-Content "$folder\result.json" -Encoding utf8
  }
  $taskXml=if($version -eq '.' -and $seq -le 4){Export-ScheduledTask -TaskName 'DomainConsoleCSharp-Snapshot41'}
  $beforeStart=(Get-ScheduledTaskInfo -TaskName 'DomainConsoleCSharp-Snapshot41' -ErrorAction SilentlyContinue).LastRunTime
  $out=Join-Path $env:RUNNER_TEMP "sample-$seq.json"
  $exe=Resolve-Path "$version/.github/tests/poll255/bin/Release/net10.0-windows/Compare.exe"
  $mode=if($seq -gt 4){'slow'}else{'normal'}
  $secret | & $exe.Path "$env:COMPUTERNAME\$account" $id $last $out $mode | Out-Host
  if ($LASTEXITCODE) {throw "Sample $seq failed"}
  $tasks=@(Get-ScheduledTask -TaskName 'DomainConsoleCSharp-Snapshot41')
  if ($tasks.Count -ne 1 -or $tasks[0].State -in 'Running','Queued') {throw 'Collector not settled'}
  $result=Get-Content "$folder\result.json" -Raw|ConvertFrom-Json
  if($mode -eq 'normal' -and $version -eq '.' -and ($taskXml -ne (Export-ScheduledTask -TaskName 'DomainConsoleCSharp-Snapshot41') -or $result.Id -eq $last -or $beforeStart -eq (Get-ScheduledTaskInfo -InputObject $tasks[0]).LastRunTime)){throw 'Expected one fresh full SYSTEM read with the same task registration'}
  if(!$result.Complete){throw "Incomplete collection $($result.Error)"}
  Get-Content $out -Raw|ConvertFrom-Json
 }
 $peer060=$env:BASELINE060 -in '0fc18a4a634b8b038a584c5845bce30c84b0f756','2a4a17ea947c61d76e7826679e8ad013205d88da','4fb0aebb4d1a5575a84c79742a63558346c89656','98fba06a30a5d9d001d61ee5c6bb17d33c5a0c72','ddb4298041204f288c163383c116edff121c3fed','399967eb58dc77f0e475254e7830098fec4414ad','e8addc5e5f1facfdeb73a251b90817fc417f2b10','0693fd1d714cfd63ef00ef1fd543c532aca95a03','e58899b484a1b9ecd2c102daeb57291a389b6df5'
 if($peer060 -and ($rows[1].psStarts+$rows[3].psStarts -gt $rows[0].psStarts+$rows[2].psStarts -or $rows[5].psStarts -gt $rows[4].psStarts -or $rows[6].psStarts -gt $rows[7].psStarts)){throw 'More processes than the reference version'}
 if(!$peer060 -and $rows[1].psStarts+$rows[3].psStarts -ge $rows[0].psStarts+$rows[2].psStarts){throw 'No reduction in process starts'}
 if($rows[1].requests+$rows[3].requests -gt $rows[0].requests+$rows[2].requests){throw 'WinRM request count increased'}
 if($rows[5].requests -gt $rows[4].requests -or $rows[5].calls -ne $rows[4].calls -or $rows[5].calls -notmatch 'B' -or ($rows[5].readBytes -gt $rows[4].readBytes -or (!$peer060 -and $rows[5].readBytes -eq $rows[4].readBytes))){throw 'Additional work or missing sources during slow collection'}
 if($rows[6].requests -gt $rows[7].requests -or $rows[6].calls -ne $rows[7].calls -or $rows[6].files -ne $rows[5].files){throw 'Slow repeat created additional work'}
 Start-Sleep 3
 if(Get-Process -Name DomainConsole.Agent,Compare -ErrorAction SilentlyContinue){throw 'Orphaned sample process'}
 if($peer060){
  $peer=New-PSSession -ComputerName 127.0.0.1 -Credential $credential -Authentication Negotiate -ErrorAction Stop
  try{
   foreach($version in 'previous','.'){
    $exe=Resolve-Path "$version/.github/tests/poll255/bin/Release/net10.0-windows/Compare.exe"
    $before=@(Get-Process wsmprovhost -ErrorAction SilentlyContinue).Count
    $secret| & $exe.Path "$env:COMPUTERNAME\$account" $id none none stop060
    if($LASTEXITCODE -or (Invoke-Command -Session $peer -ScriptBlock {'untouched'}) -ne 'untouched'){throw 'Stop affected the other console'}
    Start-Sleep 3
    $after=@(Get-Process wsmprovhost -ErrorAction SilentlyContinue).Count
    Write-Output "$version WinRM processes at start $before and after cancellation $after"
    if($version -eq '.' -and $after -gt $before){throw 'Abandoned WinRM session'}
    if($version -eq 'previous' -and $after -gt $before){Start-Sleep 65}
   }
  }finally{Remove-PSSession $peer}
 }
 Write-Output 'PASS single run and identical telemetry calls with a slow client and two console processes.'
}finally{
 Set-Item WSMan:\localhost\Client\TrustedHosts $trusted -Force
 if($null -eq $old){Remove-ItemProperty $reg -Name LocalAccountTokenFilterPolicy -ErrorAction SilentlyContinue}
 else{Set-ItemProperty $reg -Name LocalAccountTokenFilterPolicy -Value $old}
 Remove-LocalUser $account -ErrorAction SilentlyContinue
}
