namespace DomainConsole.Shared {
 // Shared by the agent, console snapshots and the final SYSTEM-side checks.
 // Only recent execution records count. Merely loading TiWorker is routine.
 public static class Readiness231 {
  public static bool IsSystem061(string account) {
   if(string.IsNullOrWhiteSpace(account))throw new System.Security.Principal.IdentityNotMappedException("Пустое имя владельца задачи");
   var sid=account.StartsWith("S-",System.StringComparison.OrdinalIgnoreCase)
    ? new System.Security.Principal.SecurityIdentifier(account)
    : (System.Security.Principal.SecurityIdentifier)new System.Security.Principal.NTAccount(account).Translate(typeof(System.Security.Principal.SecurityIdentifier));
   return sid.IsWellKnown(System.Security.Principal.WellKnownSidType.LocalSystemSid);
  }
  public const string SidScript = """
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
  public const string WaitScript = ServicingScript + """
$ErrorActionPreference='Stop'
if ((New-Object -ComObject Microsoft.Update.Installer).IsBusy -or (Test-DcServicing231)) { exit 2 }
if (@(Get-BitsTransfer -AllUsers -ErrorAction Stop | Where-Object {
    $_.DisplayName -eq 'WU Client Download' -and $_.JobState -in 'Connecting','Transferring'
}).Count) { exit 2 }
""";
 }
}
