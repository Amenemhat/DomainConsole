$ErrorActionPreference='Stop'
if($env:GITHUB_ACTIONS -ne 'true' -or $env:RUNNER_ENVIRONMENT -ne 'github-hosted'){throw 'Disposable CI only'}
$name='DomainConsoleCSharp-Maintenance'
if(Get-ScheduledTask -TaskName $name -ErrorAction SilentlyContinue){throw 'Existing dispatcher'}
$root=Join-Path $env:ProgramData 'DomainConsoleCSharp'
$smoke=Join-Path $env:RUNNER_TEMP 'DomainConsole-smoke'
$source=(Resolve-Path './Publish/Agent/DomainConsole.Agent.exe').Path
$hash=(Get-FileHash $source).Hash.ToLowerInvariant()
$cache=Join-Path $root ('Agent\'+$hash)
New-Item $cache -ItemType Directory -Force|Out-Null
Copy-Item $source $cache -Force
$register=[ScriptBlock]::Create([IO.File]::ReadAllText((Join-Path $smoke 'shared060.ps1')).Replace('HASH060',$hash))
$created=@()
try{
 # Real Task Scheduler migration. The old fixture must never be executed.
 $fixture=Join-Path $env:RUNNER_TEMP 'legacy-maintenance47.cs'
 $legacy=Join-Path $env:RUNNER_TEMP 'legacy-maintenance47.exe'
 '[assembly:System.Reflection.AssemblyFileVersion("1.0.0.0")] class Legacy { static int Main(){return 1;} }'|Set-Content $fixture -Encoding ASCII
 & "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo "/out:$legacy" $fixture
 if($LASTEXITCODE -ne 0 -or (Get-Item $legacy).VersionInfo.FileVersion -ne '1.0.0.0'){throw 'Legacy fixture build'}
 $oldDir=Join-Path $root ('Agent\'+(Get-FileHash $legacy).Hash.ToLowerInvariant())
 New-Item $oldDir -ItemType Directory -ErrorAction Stop|Out-Null
 $created+=$oldDir
 $old=Join-Path $oldDir 'DomainConsole.Agent.exe'
 Copy-Item $legacy $old
 $principal=New-ScheduledTaskPrincipal -UserId 'S-1-5-18' -LogonType ServiceAccount -RunLevel Highest
 $cleanup='cleanup "'+$root+'"'
 Enable-PSRemoting -SkipNetworkProfileCheck -Force | Out-Null
 $upgrade064=[scriptblock]::Create([IO.File]::ReadAllText((Join-Path $smoke 'check064.ps1')).Replace('HASH060',$hash).Replace('FILE064',$source.Replace("'","''")))
 function Test-Inline064{
  $oldEvent064=$env:DC_CANCEL060
  $env:DC_CANCEL060='DomainConsoleCheck064-'+[guid]::NewGuid().ToString('N')
  $cancel064=[Threading.EventWaitHandle]::new($false,[Threading.EventResetMode]::ManualReset,$env:DC_CANCEL060)
  try{
   $s=New-PSSession -ComputerName localhost -ErrorAction Stop
   $dcConnectWatch=[Diagnostics.Stopwatch]::StartNew()
   $response064=& $upgrade064 | ConvertFrom-Json
   if(!$response064.Confirmed064 -or $response064.Status -ne 'Ready' -or
      $response064.Version069 -ne '1.0.0.10' -or $response064.Id069 -ne $hash){
     throw "Inline upgrade failed $($response064.Status) $($response064.Version069) $($response064.Reason069) $($response064.Reason)"
   }
  }finally{$cancel064.Dispose();$env:DC_CANCEL060=$oldEvent064}
 }
 $runAction='run "$(Arg0)"'
 foreach($variant in @(@{Path=$old;Args=$cleanup},@{Path=$old;Args=$runAction},@{Path=(Join-Path $cache 'DomainConsole.Agent.exe');Args=$cleanup})){
  $prior=New-ScheduledTaskAction -Execute $variant.Path -Argument $variant.Args
  Register-ScheduledTask -TaskName $name -Action $prior -Principal $principal -Force|Out-Null
  Test-Inline064
  $after=Get-ScheduledTask -TaskName $name
  if($after.Actions[0].Execute -ne (Join-Path $cache 'DomainConsole.Agent.exe') -or $after.Actions[0].Arguments -ne $runAction -or $after.State -ne 'Ready'){throw 'Migration did not converge'}
  $beforeReuse=Export-ScheduledTask -TaskName $name
  Test-Inline064
  & $register
  if((Export-ScheduledTask -TaskName $name) -ne $beforeReuse){throw 'Repeated migration'}
  Write-Output "PASS Maintenance migration inline 064 and reuse $($variant.Args) from $($variant.Path)"
 }
 & $register
 Disable-ScheduledTask -TaskName $name|Out-Null
 try{
  $input060='{"Id":"invalid"}'
  $blocked069=$false
  try{& ([ScriptBlock]::Create([IO.File]::ReadAllText((Join-Path $smoke 'bits060.ps1'))))|Out-Null}catch{$blocked069=$_.Exception.Message -like 'DC_BITS_NOT_SENT069|*'}
  if(!$blocked069){throw 'Disabled dispatcher did not refuse BITS before dispatch'}
  $refused062=$false
  try{& $register}catch{$refused062=$_.Exception.Message -match 'SYSTEM'}
  if(!$refused062 -or (Get-ScheduledTask -TaskName $name).State -ne 'Disabled'){throw 'Disabled SYSTEM task was overwritten or accepted'}
 }finally{Enable-ScheduledTask -TaskName $name|Out-Null}
 & $register
 Write-Output 'PASS disabled dispatcher refused, re-enabled registration reused'
 $service=New-Object -ComObject Schedule.Service
 $service.Connect()
 $runner=$service.GetFolder('\').GetTask($name)
 $xml=Export-ScheduledTask -TaskName $name
 foreach($round in 1,2){
  $id=[guid]::NewGuid().ToString()
  $path=Join-Path $root $id
  New-Item $path -ItemType Directory|Out-Null
  $created+=$path
  $identity061=@{Name='Identity';Kind='CMD';Code='whoami /user'}
  if($round -eq 2){
   $identity061.Kind='PowerShell'
   $identity061.Code=@'
$ErrorActionPreference='Stop'
$token=[Security.Principal.WindowsIdentity]::GetCurrent()
try{
 if(!$token.IsSystem){throw 'Expected SYSTEM'}
 Write-Output $token.User.Value
 foreach($culture in 'ru-RU','en-US'){
  [Threading.Thread]::CurrentThread.CurrentCulture=[Globalization.CultureInfo]::GetCultureInfo($culture)
  [Threading.Thread]::CurrentThread.CurrentUICulture=[Globalization.CultureInfo]::GetCultureInfo($culture)
  if([Threading.Thread]::CurrentThread.CurrentUICulture.Name -ne $culture){throw 'Wrong culture'}
  $info=New-Object -ComObject Microsoft.Update.SystemInfo
  $installer=New-Object -ComObject Microsoft.Update.Installer
  try{
   if($info.RebootRequired -isnot [bool] -or $installer.IsBusy -isnot [bool]){throw 'Missing WUA status'}
   Write-Output "WUA_OK_$culture"
  }finally{[void][Runtime.InteropServices.Marshal]::ReleaseComObject($installer);[void][Runtime.InteropServices.Marshal]::ReleaseComObject($info)}
 }
}finally{$token.Dispose()}
'@
  }
  @{Id=$id;OutputChannel='Commands';Manual56=$true;Steps=@($identity061)}|ConvertTo-Json -Depth 6|Set-Content (Join-Path $path 'job.json') -Encoding UTF8
  New-Item (Join-Path $path 'shared060.flag') -ItemType File|Out-Null
  $state=$null
  $worker=$runner.Run([string]$path)
  $until=[datetime]::UtcNow.AddSeconds(35)
  do{
   Start-Sleep -Milliseconds 300
   $status=Join-Path $path 'status.json'
   # Read one generation of the status while allowing the agent to replace it.
   $stream=$null
   $reader=$null
   try{
    $stream=[IO.File]::Open($status,[IO.FileMode]::Open,[IO.FileAccess]::Read,([IO.FileShare]::ReadWrite -bor [IO.FileShare]::Delete))
    $reader=[IO.StreamReader]::new($stream,[Text.Encoding]::UTF8)
    $state=$reader.ReadToEnd()|ConvertFrom-Json
   }catch [IO.IOException]{continue}
   finally{if($reader){$reader.Dispose()}elseif($stream){$stream.Dispose()}}
   if($state.Ended -and $runner.GetInstances(0).Count -eq 0){break}
  }while([datetime]::UtcNow -lt $until)
  if($state.Id -ne $id -or $state.Status -ne 'Completed' -or !$state.Ended -or $state.AgentVersion060 -ne (Get-Item $source).VersionInfo.FileVersion -or
    !(Select-String -Path "$path\step-1.out" -SimpleMatch 'S-1-5-18')){throw ("Missing SYSTEM result for $id "+($state|ConvertTo-Json -Depth 4))}
  if($round -eq 2){
   foreach($locale in 'ru-RU','en-US'){
    if(!(Select-String -Path "$path\step-1.out" -SimpleMatch "WUA_OK_$locale")){throw "Missing WUA under $locale"}
    Write-Output "PASS real SYSTEM WUA SystemInfo + Installer with thread culture $locale"
   }
  }
  & $register
  if((Export-ScheduledTask -TaskName $name) -ne $xml -or (Get-ScheduledTask -TaskName "DomainConsoleCSharp-$id" -ErrorAction SilentlyContinue)){throw 'Task churn'}
 }
 & {
  $script062=[IO.File]::ReadAllText((Join-Path $smoke 'actions062.ps1'))
  $null=[scriptblock]::Create($script062)
  $keysCode062=$script062.Substring($script062.IndexOf('$keys=@('))
  $keysCode062=$keysCode062.Replace('$s=(New-Object -ComObject Microsoft.Update.Session).CreateUpdateSearcher()','$s=$mock062')
  $wu=@{WUServer='http://example.test'}
  $mock062=[pscustomobject]@{ServerSelection=0;Online=$true;IncludePotentiallySupersededUpdates=$false;Calls=0;Action=3}
  $mock062|Add-Member ScriptMethod Search {
   param($criteria)
   $this.Calls++
   if($this.Online -or $this.ServerSelection -ne 1 -or !($criteria -match "UpdateID='([a-f0-9-]+)' and DeploymentAction=\*")){throw 'Incorrect offline action query'}
   $item=[pscustomobject]@{Identity=@{UpdateID=$Matches[1];RevisionNumber=200};DeploymentAction=$this.Action;Title='test';IsInstalled=$false;IsHidden=$false}
   return @{ResultCode=2;Warnings=@();Updates=@($item)}
  }
  foreach($number062 in 3,1,4){
   $mock062.Action=$number062
   $out062=& ([scriptblock]::Create($keysCode062))|Out-String
   if(!$out062.Contains("DeploymentAction=$number062")){throw "Unknown or mixed action $out062"}
  }
  if($mock062.Calls -ne 3){throw 'Extra local detection'}
  Write-Output 'PASS synthetic offline WUA actions 3, 1, 4, once per manual diagnostic'
 }
 $input060='{"Id":"invalid"}'
 $response=& ([ScriptBlock]::Create([IO.File]::ReadAllText((Join-Path $smoke 'bits060.ps1'))))|ConvertFrom-Json
 if(!$response.Message -or $response.AwaitGrowth -or (Get-ScheduledTask -TaskName 'DomainConsoleCSharp-BitsControl187' -ErrorAction SilentlyContinue)){throw 'BITS dispatch failed'}
 $code061=[IO.File]::ReadAllText((Join-Path $smoke 'snapshot060.ps1'))
 $ast061=[Management.Automation.Language.Parser]::ParseInput($code061,[ref]$null,[ref]$null)
 $resolver061=$ast061.Find({param($n) $n -is [Management.Automation.Language.FunctionDefinitionAst] -and $n.Name -eq 'Test-DcSystem061'},$true)
 if(!$resolver061){throw 'SID resolver missing'}
 $account061=([Security.Principal.SecurityIdentifier]::new('S-1-5-18')).Translate([Security.Principal.NTAccount]).Value
 Write-Output "Windows language $((Get-UICulture).Name) principal $account061"
 & {
  . ([scriptblock]::Create($resolver061.Extent.Text))
  if(!(Test-DcSystem061 $account061) -or !(Test-DcSystem061 'S-1-5-18') -or (Test-DcSystem061 'S-1-5-19')){throw 'Wrong principal resolution'}
  $failed=$false
  try{Test-DcSystem061 ''}catch{$failed=$true}
  if(!$failed){throw 'Empty owner accepted'}
 }
 & {
  # Only emulate the OS name lookup, keep the production SID comparison.
  $lookup='[Security.Principal.NTAccount]::new($account).Translate([Security.Principal.SecurityIdentifier]).Value'
  $localized=$resolver061.Extent.Text.Replace($lookup,'$names061[$account]')
  $ru061=-join ([char[]](1057,1048,1057,1058,1045,1052,1040))
  $names061=@{'SYSTEM'='S-1-5-18';'NT AUTHORITY\SYSTEM'='S-1-5-18';'other'='S-1-5-20'}
  $names061[$ru061]='S-1-5-18'
  $names061['NT AUTHORITY\'+$ru061]='S-1-5-18'
  . ([scriptblock]::Create($localized))
  $before061=[Threading.Thread]::CurrentThread.CurrentCulture
  $ui061=[Threading.Thread]::CurrentThread.CurrentUICulture
  try{
   foreach($locale061 in 'ru-RU','en-US'){
    [Threading.Thread]::CurrentThread.CurrentCulture=[Globalization.CultureInfo]::GetCultureInfo($locale061)
    [Threading.Thread]::CurrentThread.CurrentUICulture=[Globalization.CultureInfo]::GetCultureInfo($locale061)
    foreach($label in $names061.Keys){if((Test-DcSystem061 $label) -ne ($label -ne 'other')){throw "Localized SID failed $label"}}
   }
  }finally{[Threading.Thread]::CurrentThread.CurrentCulture=$before061;[Threading.Thread]::CurrentThread.CurrentUICulture=$ui061}
  Write-Output 'PASS simulated RU/EN account forms, foreign SID rejected'
 }
 Remove-Item -LiteralPath (Join-Path $root 'maintenance47.lock') -ErrorAction Stop
 $snapshot=& ([ScriptBlock]::Create([IO.File]::ReadAllText((Join-Path $smoke 'snapshot060.ps1'))))|ConvertFrom-Json
 if($snapshot.Status -ne 'Busy'){throw ('Missing SYSTEM snapshot dispatch '+($snapshot|ConvertTo-Json -Compress))}
 $result=Join-Path $root 'Snapshot41\result.json'
 $until=[datetime]::UtcNow.AddSeconds(65)
 while(!(Test-Path $result) -and [DateTime]::UtcNow -lt $until){Start-Sleep -Milliseconds 500}
 $snapshot=Get-Content $result -Raw -Encoding UTF8|ConvertFrom-Json
 $meta061=Get-Content (Join-Path $root 'Snapshot41\run.json') -Raw -Encoding UTF8|ConvertFrom-Json
 if($snapshot.Executor062 -ne (Join-Path $cache "DomainConsole.Agent.exe") -or !$meta061.Dispatcher060 -or $snapshot.Id -ne $meta061.Id -or $snapshot.PrincipalSid061 -ne 'S-1-5-18' -or !$snapshot.Activity.InstallerRead221 -or $null -eq $snapshot.Reboot.Required){throw 'Shared dispatcher identity or WUA fields missing'}
 Write-Output "PASS actual SYSTEM $($snapshot.PrincipalSid061), WUA Installer and SystemInfo read"
 if(!$snapshot.Complete -or !$snapshot.Reboot.BootUtc -or !$snapshot.Activity.CollectedUtc -or
    (Get-ScheduledTask -TaskName 'DomainConsoleCSharp-Snapshot41' -ErrorAction SilentlyContinue)){throw ("Snapshot incomplete "+$snapshot.Error)}
 if((Get-Item $source).VersionInfo.FileVersion -ne '1.0.0.10'){throw 'Agent build sequence mismatch'}
 function Read063($part063){[IO.File]::ReadAllText((Join-Path $smoke ($part063+'.ps1'))).Replace('HASH060',$hash)}
 function Idle063 {
  $end063=[datetime]::UtcNow.AddSeconds(15)
  while((Get-ScheduledTask -TaskName $name).State -ne 'Ready'){
   if([datetime]::UtcNow -gt $end063){throw 'Dispatcher failed to exit'}
   Start-Sleep -Milliseconds 500
  }
 }
 Idle063
 $claimId063=[guid]::NewGuid().ToString()
 $claimPath063=Join-Path $root $claimId063
 $created+=$claimPath063
 New-Item $claimPath063 -ItemType Directory|Out-Null
 $controlFile063=Join-Path $root 'control37.json'
 if(Test-Path $controlFile063){throw 'Unexpected owner on disposable runner'}
 try{
  @{Id=$claimId063;ConsoleId37='fixture063';ConsoleLabel37='Fixture'}|ConvertTo-Json|Set-Content (Join-Path $claimPath063 'job.json') -Encoding UTF8
  & {
   $exe=Join-Path $cache 'DomainConsole.Agent.exe'
   $p=$claimPath063
   & ([scriptblock]::Create((Read063 'claim063')+"{throw 'No claim reply'}"))
  }
  $claimReply063=Get-Content (Join-Path $claimPath063 'admission38.json') -Raw -Encoding UTF8|ConvertFrom-Json
  if(!$claimReply063.Allowed -or (Get-Content $controlFile063 -Raw -Encoding UTF8|ConvertFrom-Json).OwnerId -ne 'fixture063'){throw 'Ownership transfer via SYSTEM failed'}
  Idle063
  Write-Output 'PASS ownership transfer and installer check via SYSTEM'
 }finally{Remove-Item $controlFile063 -Force -ErrorAction SilentlyContinue}
 $preview063=& ([scriptblock]::Create((Read063 'inspect063')))
 if(($preview063 -join ' ') -notmatch [regex]::Escape((Get-Item $source).VersionInfo.FileVersion)){throw 'Preview failed'}
 $stageCode063=Read063 'stage063'
 $executable063=Join-Path $cache 'DomainConsole.Agent.exe'
 function Deliver063($force063){
  $hash063=$hash
  $mode063='Stage'
  $stage063=& ([scriptblock]::Create($stageCode063))
  Copy-Item $source $stage063 -ErrorAction Stop
  $mode063='Run'
  $lease063=$null
  try{
   . ([scriptblock]::Create($stageCode063))
   if($force063){& ([scriptblock]::Create((Read063 'install063')))}else{& $register}
  }finally{if($lease063){$lease063.Dispose()}}
  if((Get-FileHash $executable063).Hash -ne $hash){throw 'Delivered binary mismatch'}
 }
 [IO.File]::WriteAllText($executable063,'broken')
 Deliver063 $false
 Remove-Item $executable063 -Force
 Deliver063 $false
 Write-Output 'PASS damaged and missing binary with preserved task'
 $remove063=[scriptblock]::Create((Read063 'remove063'))
 & $remove063
 if((Test-Path $executable063) -or (Get-ScheduledTask -TaskName $name -ErrorAction SilentlyContinue)){throw 'Uninstall incomplete'}
 $blocked063=$false
 try{Deliver063 $false}catch{$blocked063=$true}
 if(!$blocked063 -or (Test-Path $executable063)){throw 'Automatic reinstallation after removal'}
 $disabledReply063=& ([scriptblock]::Create((Read063 'snapshot060')))|ConvertFrom-Json
 if($disabledReply063.Status -ne 'Disabled'){throw 'Poll bypassed manual removal'}
 Deliver063 $true
 Idle063
 $fresh063=Get-Content $result -Raw -Encoding UTF8|ConvertFrom-Json
 if($fresh063.Id -eq $snapshot.Id -or $fresh063.PrincipalSid061 -ne 'S-1-5-18' -or !$fresh063.Complete){throw 'No new SYSTEM proof after reinstall'}
 Write-Output 'PASS explicit removal, disabled polling and forced reinstall with fresh SYSTEM proof'
 Write-Output 'PASS two distinct SYSTEM jobs, same registration, exact IDs, shared BITS refusal without a transfer.'
}finally{
 Unregister-ScheduledTask -TaskName $name -Confirm:$false -ErrorAction SilentlyContinue
 foreach($dir in $created){
  for($retry=0;$retry -lt 12 -and (Test-Path $dir);$retry++){
   try{Remove-Item $dir -Recurse -Force -ErrorAction Stop}catch [IO.IOException]{Start-Sleep -Milliseconds 400}
  }
  if(Test-Path $dir){Write-Warning "Fixture directory still in use: $dir"}
 }
}
