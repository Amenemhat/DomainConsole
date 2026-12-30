namespace DomainConsole.Shared {
 // Shared by the agent, console snapshots and the final SYSTEM-side checks.
 // Only recent execution records count. Merely loading TiWorker is routine.
 public static class Readiness231 {
  public const string RestorePriority611="""
function Restore-DcPriority611($queue){
 if(![Security.Principal.WindowsIdentity]::GetCurrent().IsSystem){return}
 $folder611=Join-Path $env:ProgramData 'DomainConsoleCSharp\Controls'
 if(![IO.Directory]::Exists($folder611)){return}
 if([IO.File]::GetAttributes($folder611) -band [IO.FileAttributes]::ReparsePoint){return}
 foreach($record in [IO.Directory]::EnumerateFiles($folder611,'priority-*.json')){
  $held=$false;$gate611=$null
  try{
   if([IO.File]::GetAttributes($record) -band [IO.FileAttributes]::ReparsePoint){continue}
   $saved=Get-Content -LiteralPath $record -Raw -Encoding UTF8|ConvertFrom-Json
   if($saved.Initiator -ne 'Auto611'){continue}
   $rid=[guid]$saved.Id
   if([IO.Path]::GetFileName($record) -ne ('priority-'+$rid+'.json')){continue}
   $gate611=[Threading.Mutex]::new($false,('Global\DomainConsole-BitsResume-'+$rid.ToString('N')))
   try{$held=$gate611.WaitOne(0)}catch [Threading.AbandonedMutexException]{$held=$true}
   if(!$held){continue}
   $current=Get-Content -LiteralPath $record -Raw -Encoding UTF8|ConvertFrom-Json
   if($current.Initiator -ne 'Auto611' -or $current.ChangedUtc -ne $saved.ChangedUtc){continue}
   $entry=$queue|Where-Object JobId -eq $rid
   $main=$queue|Where-Object JobId -eq ([guid]$saved.Leader)
   if($entry -and $entry.Priority -eq $saved.Applied){
    if($main -and $main.BytesTransferred -eq $saved.Bytes -and $main.JobState -in 'Queued','Connecting','Transferring','TransientError' -and
      [datetime]::UtcNow -lt ([datetime]$saved.ChangedUtc).ToUniversalTime().AddMinutes(5)){continue}
    if(!(Test-DcSystem061 $entry.OwnerAccount) -or $entry.DisplayName -ne 'WU Client Download' -or
       $saved.Priority -notin 'Foreground','High','Normal','Low' -or $entry.JobState -eq 'Transferred'){continue}
    Set-BitsTransfer -BitsJob $entry -Priority $saved.Priority -ErrorAction Stop|Out-Null
   }
   [IO.File]::Delete($record)
  }catch{Write-Verbose $_.Exception.Message}
  finally{if($held){$gate611.ReleaseMutex()};if($gate611){$gate611.Dispose()}}
 }
}

""";

  public static bool IsSystem061(string account) {
   if(string.IsNullOrWhiteSpace(account))throw new System.Security.Principal.IdentityNotMappedException("Пустое имя владельца задачи");
   var sid=account.StartsWith("S-",System.StringComparison.OrdinalIgnoreCase)
    ? new System.Security.Principal.SecurityIdentifier(account)
    : (System.Security.Principal.SecurityIdentifier)new System.Security.Principal.NTAccount(account).Translate(typeof(System.Security.Principal.SecurityIdentifier));
   return sid.IsWellKnown(System.Security.Principal.WellKnownSidType.LocalSystemSid);
  }
  public static string ReadText061(string path) {
   using(var stream=System.IO.File.Open(path,System.IO.FileMode.Open,System.IO.FileAccess.Read,System.IO.FileShare.ReadWrite|System.IO.FileShare.Delete))
   using(var reader=new System.IO.StreamReader(stream,System.Text.Encoding.UTF8,true))return reader.ReadToEnd();
  }
  public const string FileScript061 = """
function Read-DcText061([string]$path){
 $stream=[IO.File]::Open($path,[IO.FileMode]::Open,[IO.FileAccess]::Read,([IO.FileShare]::ReadWrite -bor [IO.FileShare]::Delete))
 $reader=$null
 try{
  if($stream.Length -gt 8388608){throw 'Снимок превышает лимит 8 МБ'}
  $reader=[IO.StreamReader]::new($stream,[Text.Encoding]::UTF8)
  return $reader.ReadToEnd()
 }finally{if($reader){$reader.Dispose()}else{$stream.Dispose()}}
}

""";
  public const string SidScript = FileScript061+"""
function Test-DcSystem061([string]$account) {
 if([string]::IsNullOrWhiteSpace($account)){throw 'Не указан владелец задачи'}
 if($account -like 'S-*'){return $account -eq 'S-1-5-18'}
 try{return [Security.Principal.NTAccount]::new($account).Translate([Security.Principal.SecurityIdentifier]).Value -eq 'S-1-5-18'}
 catch{throw 'Не удалось определить SID владельца. Действие пропущено.'}
}

""";
  public const string ServicingScript = """
function Test-DcServicing231 {
    $path231 = Join-Path $env:windir 'Logs\CBS\CBS.log'
    if (![IO.File]::Exists($path231)) { return $false }
    $now231 = [DateTime]::Now
    if (($now231 - [IO.File]::GetLastWriteTime($path231)).TotalSeconds -gt 90) { return $false }
    $file231 = [IO.File]::Open($path231,'Open','Read',[IO.FileShare]::ReadWrite -bor [IO.FileShare]::Delete)
    try {
        $file231.Position = [Math]::Max([long]0, $file231.Length - 32768L)
        $buf231 = [byte[]]::new(32768)
        $count231 = $file231.Read($buf231,0,$buf231.Length)
        $lines231 = [Text.Encoding]::UTF8.GetString($buf231,0,$count231) -split '\r?\n'
        for ($i231=$lines231.Count-1; $i231 -ge 0; $i231--) {
            if ($lines231[$i231] -notmatch '^(\d{4}-\d\d-\d\d \d\d:\d\d:\d\d).*?\bCBS\s+Exec:\s+(.*)$') { continue }
            $record231 = $Matches[2]
            $age231 = ($now231 - [DateTime]::ParseExact($Matches[1],'yyyy-MM-dd HH:mm:ss',[Globalization.CultureInfo]::InvariantCulture)).TotalSeconds
            if ($age231 -gt 90 -or $age231 -lt -5) { break }
            if ($record231 -match 'Processing complete|Execution completed|Ending execution') { return $false }
            if ($record231 -match 'Processing started|Executing|Applying|Installing|Processing package|Staging Package|Resolving Package|Installing Package') { return $true }
        }
        return $false
    } finally { $file231.Dispose() }
}

""";
  public const string MaintenanceScript = ServicingScript + """
$ErrorActionPreference='Stop'
if ((New-Object -ComObject Microsoft.Update.Installer).IsBusy) { throw 'Установщик Windows Update занят.' }
if (Test-DcServicing231) { throw 'CBS выполняет обслуживание Windows.' }

""";
  public const string ServiceChange066 = MaintenanceScript + """
if (@(Get-BitsTransfer -AllUsers -ErrorAction Stop | Where-Object {
    $_.JobState -notin 'Transferred','Acknowledged','Cancelled'
}).Count) { throw 'Есть незавершённые передачи BITS. Службы не изменены.' }

""";
  public const string WaitScript = ServicingScript + """
$ErrorActionPreference='Stop'
if ((New-Object -ComObject Microsoft.Update.Installer).IsBusy) { 'Занят установщик Windows Update'; return }
if (Test-DcServicing231) { 'Выполняется обслуживание CBS'; return }
'Ready'
""";
 }
}
