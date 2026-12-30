using System.IO;
using System.Text;
using System.Text.Json;
using System.Security.Cryptography;
using DomainConsole.Shared;
namespace DomainConsole;

// One fixed, bounded SYSTEM collector. The latch survives loss of the calling
// WinRM shell: an unknown outcome never admits another collection automatically.
public sealed partial class RemoteService {
 public static string SnapshotCollector41=>"$ErrorActionPreference='Stop';$ProgressPreference='SilentlyContinue';$dcRebootJobId='';try{$reboot=& {\n"+RebootStateScript+"\n}|ConvertFrom-Json -ErrorAction Stop;$activity=& {\n"+LiveUpdateScript+"\n}|ConvertFrom-Json -ErrorAction Stop;@{Reboot=$reboot;Activity=$activity;CollectedUtc=[DateTime]::UtcNow.ToString('o')}|ConvertTo-Json -Depth 12 -Compress|Set-Content -LiteralPath (Join-Path $PSScriptRoot 'result.tmp') -Encoding UTF8;Move-Item -LiteralPath (Join-Path $PSScriptRoot 'result.tmp') -Destination (Join-Path $PSScriptRoot 'result.json') -Force}catch{[IO.File]::WriteAllText((Join-Path $PSScriptRoot 'error.txt'),$_.Exception.Message);exit 1}";
 public static string SnapshotWrapper41(bool reboot)=>SnapshotWrapperTemplate41.Replace("@@SCRIPT@@",PowerShellBridge.Literal(SnapshotCollector41)).Replace("@@KIND@@",reboot?"Reboot":"Activity");
 public const string SnapshotWrapperTemplate41=DomainConsole.Shared.Readiness231.SidScript+"""
$root=Join-Path $env:ProgramData 'DomainConsoleCSharp'
$path=Join-Path $root 'Snapshot41'
New-Item -Path $path -ItemType Directory -Force|Out-Null
$acl=New-Object Security.AccessControl.DirectorySecurity
$acl.SetAccessRuleProtection($true,$false)
foreach($sid in @('S-1-5-18','S-1-5-32-544')){$acl.AddAccessRule((New-Object Security.AccessControl.FileSystemAccessRule((New-Object Security.Principal.SecurityIdentifier($sid)),'FullControl','ContainerInherit,ObjectInherit','None','Allow')))}
Set-Acl -LiteralPath $path -AclObject $acl
$lock=$null
try{
 try{$lock=[IO.File]::Open((Join-Path $path 'admission.lock'),[IO.FileMode]::OpenOrCreate,[IO.FileAccess]::ReadWrite,[IO.FileShare]::None)}catch{throw 'DC_PROBE_PAUSED: сборщик занят другой консолью; новый запуск не выполнен'}
 $name='DomainConsoleCSharp-Snapshot41'
 $task=Get-ScheduledTask -TaskName $name -TaskPath '\' -ErrorAction SilentlyContinue
 $out=Join-Path $path 'result.json';$latch=Join-Path $path 'blocked.flag'
 $cached=$null
 if(Test-Path -LiteralPath $out){try{$cached=Get-Content -LiteralPath $out -Raw -Encoding UTF8|ConvertFrom-Json -ErrorAction Stop}catch{}}
 if($cached){$parsed=[DateTime]::MinValue;if([DateTime]::TryParse([string]$cached.CollectedUtc,[ref]$parsed) -and $cached.Reboot.CollectedUtc -and $cached.Activity.CollectedUtc){$age=([DateTime]::UtcNow-$parsed.ToUniversalTime()).TotalSeconds;if($age -ge 0 -and $age -lt 45){$cached.@@KIND@@|ConvertTo-Json -Depth 12 -Compress;return}}}
 if(Test-Path -LiteralPath $latch){throw 'DC_PROBE_PAUSED: предыдущая проверка не завершила уборку; автоматические проверки приостановлены. Откройте диагностику опроса'}
 if($task -and $task.State -in @('Running','Queued')){throw 'DC_PROBE_PAUSED: сборщик уже работает; новый запуск не выполнен'}
 $script=Join-Path $path 'collect.ps1';$exe=Join-Path $env:windir 'System32\WindowsPowerShell\v1.0\powershell.exe'
 $argument='-NoLogo -NoProfile -NonInteractive -ExecutionPolicy Bypass -File "'+$script+'"'
 if($task -and (@($task.Actions).Count -ne 1 -or $task.Actions[0].Execute -ne $exe -or $task.Actions[0].Arguments -ne $argument -or !(Test-DcSystem061 $task.Principal.UserId) -or $task.Settings.MultipleInstances -ne 'IgnoreNew' -or [System.Xml.XmlConvert]::ToTimeSpan($task.Settings.ExecutionTimeLimit).TotalSeconds -ne 40)){throw 'DC_PROBE_PAUSED: параметры сборщика отличаются; автоматическая замена не выполнена'}
 [IO.File]::WriteAllText($latch,[DateTime]::UtcNow.ToString('o'))
 [IO.File]::WriteAllText($script,@@SCRIPT@@,(New-Object Text.UTF8Encoding($true)))
 Remove-Item -LiteralPath $out,(Join-Path $path 'result.tmp'),(Join-Path $path 'error.txt') -Force -ErrorAction SilentlyContinue
 if(!$task){$action=New-ScheduledTaskAction -Execute $exe -Argument $argument;$principal=New-ScheduledTaskPrincipal -UserId 'S-1-5-18' -LogonType ServiceAccount -RunLevel Highest;$settings=New-ScheduledTaskSettingsSet -ExecutionTimeLimit ([TimeSpan]::FromSeconds(40)) -MultipleInstances IgnoreNew -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries;Register-ScheduledTask -TaskName $name -TaskPath '\' -Action $action -Principal $principal -Settings $settings -Description 'DomainConsole 0.41 bounded read-only snapshot; no maintenance actions' -Force|Out-Null}
 Start-ScheduledTask -TaskName $name -TaskPath '\'
 $watch=[Diagnostics.Stopwatch]::StartNew()
 do{Start-Sleep -Milliseconds 250;$state=(Get-ScheduledTask -TaskName $name -TaskPath '\' -ErrorAction Stop).State;if((Test-Path -LiteralPath $out) -and $state -notin @('Running','Queued')){break}}while($watch.Elapsed.TotalSeconds -lt 45)
 if($state -in @('Running','Queued') -or !(Test-Path -LiteralPath $out)){throw 'DC_PROBE_PAUSED: сборщик не вернул полный снимок вовремя; повторные запуски остановлены'}
 $result=Get-Content -LiteralPath $out -Raw -Encoding UTF8|ConvertFrom-Json -ErrorAction Stop
 if(!$result.Reboot.CollectedUtc -or !$result.Activity.CollectedUtc){throw 'DC_PROBE_PAUSED: снимок неполный; повторные запуски остановлены'}
 Remove-Item -LiteralPath $latch -Force -ErrorAction Stop
 $result.@@KIND@@|ConvertTo-Json -Depth 12 -Compress
}finally{if($lock){$lock.Dispose()}}
""";
 public async Task<string> ProbeInventory41(TargetRecord target,bool clean=false){using var read48=clean?null:PollingControl43.Read();using var timeout=CancellationTokenSource.CreateLinkedTokenSource(clean?CancellationToken.None:PollingControl43.Token);timeout.CancelAfter(TimeSpan.FromSeconds(60));return await PowerShellBridge.Execute("# DC-MANUAL41\n"+Invoke(target,LegacyProbeInventory41.Replace("@@CLEAN@@",clean?"$true":"$false")),timeout.Token);}
 public const string LegacyProbeInventory41="""
$clean=@@CLEAN@@
$root=Join-Path $env:ProgramData 'DomainConsoleCSharp';$base=Join-Path $root 'Probes'
$rows=@();$tasks=@(Get-ScheduledTask -TaskName 'DomainConsoleCSharp-Probe-*' -ErrorAction SilentlyContinue)
foreach($t in @($tasks|Select-Object -First 500)){
 $status='Пропущено';$reason='Принадлежность или возраст не подтверждены';$owned=$false;$when=$null
 try{
  $id=$t.TaskName.Substring('DomainConsoleCSharp-Probe-'.Length);$guid=[Guid]::Empty
  $principalSid=[string]$t.Principal.UserId;try{if($principalSid -ne 'S-1-5-18'){$principalSid=(New-Object Security.Principal.NTAccount($principalSid)).Translate([Security.Principal.SecurityIdentifier]).Value}}catch{$principalSid='unknown'};$action=@($t.Actions);$exe=Join-Path $env:windir 'System32\WindowsPowerShell\v1.0\powershell.exe'
  $owned=$t.TaskPath -eq '\' -and [Guid]::TryParseExact($id,'D',[ref]$guid) -and $action.Count -eq 1 -and $action[0].Execute -eq $exe -and $action[0].Arguments -match '^-NoProfile -NonInteractive -EncodedCommand [A-Za-z0-9+/=]+$' -and $principalSid -eq 'S-1-5-18' -and [System.Xml.XmlConvert]::ToTimeSpan($t.Settings.ExecutionTimeLimit).TotalSeconds -eq 30
  if($owned){[xml]$xml=Export-ScheduledTask -TaskName $t.TaskName -TaskPath $t.TaskPath -ErrorAction Stop;$date=[string]$xml.Task.RegistrationInfo.Date;if($date){$when=[DateTime]::Parse($date).ToUniversalTime()}}
  # No commands are decoded or executed. The exact legacy signature, registration
  # age and a second live state check are required; missing metadata is a skip.
  if($owned -and !$when){$last=(Get-ScheduledTaskInfo -TaskName $t.TaskName -TaskPath $t.TaskPath -ErrorAction Stop).LastRunTime;if($last.Year -ge 2000){$when=$last.ToUniversalTime()}}
  if($owned -and $when -and ([DateTime]::UtcNow-$when).TotalMinutes -ge 10 -and $t.State -in @('Ready','Disabled')){
   $status='Можно удалить';$reason='Завершённая старая Probe; сигнатура и возраст подтверждены'
   if($clean){$again=Get-ScheduledTask -TaskName $t.TaskName -TaskPath $t.TaskPath -ErrorAction Stop;if($again.State -notin @('Ready','Disabled') -or $again.Actions[0].Arguments -ne $action[0].Arguments){$status='Пропущено';$reason='Состояние изменилось'}else{Unregister-ScheduledTask -TaskName $t.TaskName -TaskPath $t.TaskPath -Confirm:$false -ErrorAction Stop;$status='Удалено';$dir=Join-Path $base $id;if(Test-Path -LiteralPath $dir){$item=Get-Item -LiteralPath $dir -Force;if(!($item.Attributes -band [IO.FileAttributes]::ReparsePoint)){foreach($file in @(Get-ChildItem -LiteralPath $dir -Force)){if(!$file.PSIsContainer -and !($file.Attributes -band [IO.FileAttributes]::ReparsePoint) -and $file.Name -in @('activity.json','activity.tmp','error.txt')){Remove-Item -LiteralPath $file.FullName -Force -ErrorAction Stop}};if(!(Get-ChildItem -LiteralPath $dir -Force)){Remove-Item -LiteralPath $dir -Force -ErrorAction Stop}}}}}
  }elseif($t.State -in @('Running','Queued')){$reason='Проверка выполняется или ожидает запуска'}
 }catch{$status='Пропущено';$reason=$_.Exception.Message}
 $rows+=@{Task=$t.TaskName;State=[string]$t.State;Result=$status;Reason=$reason;RegisteredUtc=$(if($when){$when.ToString('o')}else{''})}
}
@{Total=$tasks.Count;Inspected=$rows.Count;Rows=@($rows);Note='Maintenance, задания обслуживания, процессы WinRM и каталоги не изменяются. Неизвестные задачи пропущены.'}|ConvertTo-Json -Depth 5 -Compress
""";
 public async Task ResumeProbe41(TargetRecord target){var result=await InspectSnapshot42(target,"Recover");if(!result.Contains("Recovered"))throw new IOException(result);}

}

// Admission happens before PowerShell/New-PSSession. Shared file locks also
// prevent separate console processes on this workstation from overlapping.
public static class TransportBudget41 {
 static readonly Dictionary<string,TaskCompletionSource> wake066=new(StringComparer.OrdinalIgnoreCase);
 static Task Wait066(string endpoint){
  lock(activeGate54){
   if(!wake066.TryGetValue(endpoint,out var t))wake066[endpoint]=t=new(TaskCreationOptions.RunContinuationsAsynchronously);
   return t.Task;
  }
 }
 static void Signal066(string endpoint){
  lock(activeGate54)if(wake066.Remove(endpoint,out var t))t.TrySetResult();
 }
 static readonly Capacity234 slots=Capacity234.For("background");
 static readonly Capacity234 manualSlots56=Capacity234.For("manual"),controlSlots56=Capacity234.For("control");
 static readonly Capacity234 stopSlots195=Capacity234.For("stop");
 static readonly Dictionary<string,HashSet<CancellationTokenSource>> background56=new();
 static readonly object activeGate54=new();static readonly Dictionary<string,HashSet<CancellationTokenSource>> active54=new();
 public static void CancelEndpoint54(TargetRecord target){CancellationTokenSource[] reads;lock(activeGate54)reads=active54.TryGetValue(Key(target),out var found)?found.ToArray():Array.Empty<CancellationTokenSource>();foreach(var read in reads)Sample255.Cancel(read,"Подключение отключено или изменена цель");}

 static readonly Dictionary<string,HashSet<CancellationTokenSource>> readers259=new();
 public static void CancelReads259(TargetRecord target){
  CancellationTokenSource[] reads;
  lock(activeGate54)reads=readers259.TryGetValue(Key(target),out var found)?found.ToArray():[];
  foreach(var source in reads)Sample255.Cancel(source,"Остановлено оператором");
  RemoteService.StopSnapshot259(target);
 }
 public static void CancelBackground56(TargetRecord target){CancellationTokenSource[] reads;lock(activeGate54)reads=background56.TryGetValue(Key(target),out var found)?found.ToArray():Array.Empty<CancellationTokenSource>();foreach(var read in reads)Sample255.Cancel(read,"Оператор отменил фоновое чтение");}
 public static bool Paused {get;set;}=Store.Read("poll-paused41.json",false);
 public static string Key(TargetRecord t)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Identity40.EndpointKey(t)+"|"+ConnectionStore.Ssl(t)+"|"+ConnectionStore.Generation54(t))));
 public static void Reset(TargetRecord t){string file=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DomainConsole","Transport41",Key(t)+".blocked");if(File.Exists(file))File.Delete(file);}
 public static async Task<string> Run(string code,CancellationToken token,Func<CancellationToken,Task<string>> execute){
  var match=System.Text.RegularExpressions.Regex.Match(code,@"# DC-ENDPOINT41:([A-F0-9]{64})");
  var admission=RebootAdmission.Current.Value;if(!match.Success){admission?.Enter();if(Sample255.Active.Value?.ReadDeadline!=null)Sample255.Active.Value.Sent(0);return await execute(token);}
  string endpoint54=match.Groups[1].Value;using var linked54=CancellationTokenSource.CreateLinkedTokenSource(token);lock(activeGate54){if(Sample255.Active.Value is {} trace)Sample255.Running[linked54]=trace;if(!active54.TryGetValue(endpoint54,out var runs)){runs=new();active54[endpoint54]=runs;}runs.Add(linked54);if(PollingControl43.IsRead){if(!readers259.TryGetValue(endpoint54,out var readers)){readers=new();readers259[endpoint54]=readers;}readers.Add(linked54);}if(!PollingControl43.IsManual56&&PollingControl43.IsRead){if(!background56.TryGetValue(endpoint54,out var bg)){bg=new();background56[endpoint54]=bg;}bg.Add(linked54);}}token=linked54.Token;bool waiting56=false;
  try{
  bool manual=PollingControl43.IsManual56||code.Contains("# DC-MANUAL41\n",StringComparison.Ordinal);
  if(Paused&&!manual&&(PollingControl43.IsRead||code.Contains("# DC-READ42",StringComparison.Ordinal)))throw new IOException("DC_PROBE_PAUSED: служебные подключения приостановлены в этой консоли");
  string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DomainConsole","Transport41");Directory.CreateDirectory(dir);string path=Path.Combine(dir,match.Groups[1].Value);FileStream gate;
  bool client063=code.Contains("New-PSSession",StringComparison.OrdinalIgnoreCase);
  if(code.StartsWith("# DC-REPORT252",StringComparison.Ordinal))path+=".wsus";
  else if(Sample255.Active.Value?.ReadDeadline!=null)path+=".result";
  else if(client063){
   // Share the physical shell budget even across job IDs and UI lanes.
   if(manual&&PollingControl43.Lane56.StartsWith("stop195-",StringComparison.Ordinal))path+=".stop";
   else if(manual)path+=".command";
  }
  else if(manual)path+="."+(PollingControl43.IsManual56?PollingControl43.Lane56:"control");
  using var waiting=CancellationTokenSource.CreateLinkedTokenSource(token,admission?.Token??CancellationToken.None);
  if(Sample255.Active.Value?.ReadDeadline!=null)waiting.CancelAfter(Limits234.Seconds("read"));
  var maxWait=Limits234.Seconds("manualWait");
  if(manual&&maxWait>TimeSpan.Zero)waiting.CancelAfter(maxWait);
  var budget56=manual?(PollingControl43.Lane56.StartsWith("stop195-",StringComparison.Ordinal)?stopSlots195:
   PollingControl43.Lane56=="control"?controlSlots56:manualSlots56):slots;
  var total=Capacity234.For("total");
  // Control and stop use independent reserves. An explicit one-off only bypasses
  // capacity, never the endpoint lock or the owner's Windows admission checks.
  bool immediate=manual&&PollingControl43.Lane56.StartsWith("now-",StringComparison.Ordinal);
  bool shared=!manual;
  async Task Enter(){
   if(immediate)return;
   if(manual&&maxWait==TimeSpan.Zero){
    if(!budget56.TryEnter())throw Busy234();
    if(shared&&!total.TryEnter()){budget56.Release();throw Busy234();}
    return;
   }
   await budget56.WaitAsync(waiting.Token);
   if(shared){
    try{await total.WaitAsync(waiting.Token);}
    catch{budget56.Release();throw;}
   }
  }
  void Leave(){
   if(immediate)return;
   if(shared)total.Release();
   budget56.Release();
  }
  PollWait42 Busy234()=>new("ManualBusy","Канал занят. Команда не передана. Доступен повтор сейчас.",5);
  var wait56=System.Diagnostics.Stopwatch.StartNew();
  int candidate=0;try{
  while(true){
   await Enter();
   var released066=manual?Wait066(endpoint54):Task.CompletedTask;
   try{
    string suffix=candidate==0?"":"."+candidate;
    gate=new FileStream(path+suffix+".lock",FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
    break;
   }catch(IOException ex) when((ex.HResult&0xffff) is 32 or 33){
    Leave();
    if(!manual&&!code.StartsWith("# DC-REPORT252",StringComparison.Ordinal)&&!client063&&++candidate<Limits234.Get("endpoint"))continue;
    if(!manual)throw new PollWait42("Busy",code.StartsWith("# DC-REPORT252",StringComparison.Ordinal)?"Занят канал чтения сервера WSUS":"Идёт другое фоновое подключение к этому ПК",Math.Max(1,Limits234.Get("busy")));
    if(wait56.Elapsed>=Limits234.Seconds("manualWait"))
     throw new PollWait42("ManualBusy","Канал занят. Команда не передана. Доступен повтор сейчас.",5);
    waiting56=true;PollingControl43.Show(endpoint54,"Ожидание ручного подключения · "+(int)wait56.Elapsed.TotalSeconds+" с");
    try{await released066.WaitAsync(TimeSpan.FromMilliseconds(600),waiting.Token);}catch(TimeoutException){}
   }catch{Leave();throw;}
  }
  }catch(OperationCanceledException) when(manual&&!token.IsCancellationRequested&&admission?.Token.IsCancellationRequested!=true){throw Busy234();}
  try{using(gate){admission?.Enter();token.ThrowIfCancellationRequested();if(Paused&&!manual&&PollingControl43.IsRead)throw new OperationCanceledException("Опрос выключен");string label=manual&&!PollingControl43.IsRead?"Ручное действие: передача запроса":code.Contains("# DC-HISTORY48")?"Чтение истории Windows Update":code.Contains("$dcJobId34=")?"Чтение состояния задания":code.Contains("# DC-READ42")?"Чтение флагов и активности":code.Contains("whoami;hostname")?"Проверка связи":"Получение данных WSUS";if(PollingControl43.IsRead||manual)PollingControl43.Show(match.Groups[1].Value,label);waiting56=false;async Task<string> Start069(CancellationToken ct){ct.ThrowIfCancellationRequested();Sample255.Active.Value?.Sent(wait56.ElapsedMilliseconds);return await execute(ct);}
  return client063?await ClientWire064.Send(endpoint54,code,manual,token,Start069):await Start069(token);}}finally{if(PollingControl43.IsRead||manual)PollingControl43.Show(match.Groups[1].Value,"");Leave();Signal066(endpoint54);}
  }finally{if(waiting56)PollingControl43.Show(endpoint54,"");lock(activeGate54){Sample255.Running.TryRemove(linked54,out _);if(readers259.TryGetValue(endpoint54,out var readers)){readers.Remove(linked54);if(readers.Count==0)readers259.Remove(endpoint54);}if(background56.TryGetValue(endpoint54,out var bg)){bg.Remove(linked54);if(bg.Count==0)background56.Remove(endpoint54);}if(active54.TryGetValue(endpoint54,out var runs)){runs.Remove(linked54);if(runs.Count==0)active54.Remove(endpoint54);}}}
 }
}
