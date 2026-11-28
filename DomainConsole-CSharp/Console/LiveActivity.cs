using System.Text.Json;
using DomainConsole.Shared;
namespace DomainConsole;
public sealed class LiveUpdateActivity {public bool UseWsus {get;set;}public string PolicySource {get;set;}="";public string CollectedUtc {get;set;}="";public bool InstallerBusy {get;set;}public bool Busy {get;set;}public List<string> Jobs {get;set;}=new();public List<BackgroundDownload> Downloads {get;set;}=new();public string Limitation {get;set;}="";public string InstallationEvidence {get;set;}="";}
public sealed class BackgroundDownload {public bool SystemOwned {get;set;}public int Files {get;set;}public string Label=>System.IO.Path.GetFileName(LocalName)+" · "+State+" · "+Priority+" · "+Id;public string Id {get;set;}="";public string State {get;set;}="";public long Received {get;set;}public long? Total {get;set;}public string Priority {get;set;}="";public string CreatedUtc {get;set;}="";public string ModifiedUtc {get;set;}="";public string RemoteName {get;set;}="";public string LocalName {get;set;}="";public bool Accelerated {get;set;}public string Error {get;set;}="";public string Code {get;set;}="";}
public sealed partial class RemoteService {
 public const string LiveUpdateScript="""
$root=Join-Path $env:ProgramData 'DomainConsoleCSharp'
$jobs=@();$scanWarnings=@()
foreach($proc in @(Get-CimInstance Win32_Process -Filter "Name='DomainConsole.Agent.exe'")){
 if(!$proc.CommandLine -or $proc.CommandLine -notmatch '\brun\s+"([^\"]+)"'){continue}
 $folder=$matches[1];$id=Split-Path $folder -Leaf
 $guid=[Guid]::Empty;if(![Guid]::TryParse($id,[ref]$guid) -or !(Test-Path (Join-Path $folder 'job.json'))){continue}
 try{$job=Get-Content (Join-Path $folder 'job.json') -Raw -Encoding UTF8|ConvertFrom-Json -ErrorAction Stop}catch{$scanWarnings+=('Некорректный снимок задания '+$id);continue}
 $state=$null;if(Test-Path (Join-Path $folder 'status.json')){try{$state=Get-Content (Join-Path $folder 'status.json') -Raw -Encoding UTF8|ConvertFrom-Json}catch{$state=$null}}
 if($job.OutputChannel -eq 'WSUS' -and (!$state -or !$state.Ended -or $state.DiagnosticStatus -in @('Pending','Running','LegacyRunning'))){$jobs+= $id}
}
$busy=$false; $installerBusy=$false # This script is executed under local SYSTEM.
$downloads=@();$limitation=$scanWarnings -join '; '
function Dc-Time($v){if($v -is [DateTime]){$v.ToUniversalTime().ToString('o')}else{''}}
try {Import-Module BitsTransfer -ErrorAction Stop;foreach($b in @(Get-BitsTransfer -AllUsers -ErrorAction Stop|Where-Object {$_.DisplayName -eq 'WU Client Download'})){try{$total=$null;if($null -ne $b.BytesTotal -and [decimal]$b.BytesTotal -lt [decimal][long]::MaxValue){$total=[long]$b.BytesTotal};$files=@($b.FileList);$file=$files|Select-Object -First 1;$owner=[string]$b.OwnerAccount;try{$system=([Security.Principal.NTAccount]::new($owner).Translate([Security.Principal.SecurityIdentifier]).Value -eq 'S-1-5-18')}catch{$system=$false};$downloads+=@{SystemOwned=$system;Files=$files.Count;Id=[string]$b.JobId;State=[string]$b.JobState;Received=[long]$b.BytesTransferred;Total=$total;Priority=[string]$b.Priority;CreatedUtc=(Dc-Time $b.CreationTime);ModifiedUtc=(Dc-Time $b.ModificationTime);RemoteName=[string]$file.RemoteName;LocalName=[string]$file.LocalName;Accelerated=(Test-Path (Join-Path (Join-Path $root 'Controls') ('priority-'+$b.JobId+'.json')));Error=[string]$b.ErrorDescription;Code='0x'+([int]$b.Error.ErrorCode).ToString('X8')}}catch{$limitation+='BITS '+$b.JobId+': '+$_.Exception.Message+'; '}}}catch{$limitation+='; BITS: '+$_.Exception.Message}
$busy=@($downloads|Where-Object {$_.State -in @('Connecting','Transferring','Queued','TransientError')}).Count -gt 0
$install=@(Get-CimInstance Win32_Process -Filter "Name='TiWorker.exe' OR Name='TrustedInstaller.exe' OR Name='MRT.exe'")
try{$installerBusy=[bool](New-Object -ComObject Microsoft.Update.Installer).IsBusy;$busy=$busy -or $installerBusy}catch{$limitation+='; WUA: '+$_.Exception.Message}
$evidence=if($install.Count){'Работают процессы обслуживания: '+(($install|Select-Object -ExpandProperty Name) -join ', ')+'. Установка обновления не подтверждена; процент недоступен.'}else{''}
$policySource=[string](Get-ItemProperty 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate' -ErrorAction SilentlyContinue).WUServer
$useWsus=(Get-ItemProperty 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU' -ErrorAction SilentlyContinue).UseWUServer
@{PolicySource=$policySource;UseWsus=($useWsus -eq 1);CollectedUtc=[DateTime]::UtcNow.ToString('o');InstallerBusy=$installerBusy;Busy=$busy;Jobs=@($jobs);Downloads=@($downloads);Limitation=$limitation;InstallationEvidence=$evidence}|ConvertTo-Json -Depth 5 -Compress
""";
 public async Task<LiveUpdateActivity> LiveUpdates(TargetRecord target){using var read43=PollingControl43.Read();if(Local(target))RequireLocalAdmin();using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(95));
  return ParseData34<LiveUpdateActivity>(await SnapshotPart42(target,"Activity",timeout.Token),"фоновая активность");}
 public Task<LiveUpdateActivity> ReadManualUpdateActivity(TargetRecord target)=>ReadManualUpdateActivity(target,CancellationToken.None);
 public async Task<LiveUpdateActivity> ReadManualUpdateActivity(TargetRecord target,CancellationToken cancellation){
  using var manual=PollingControl43.Manual56("manual");
  using var timeout=CancellationTokenSource.CreateLinkedTokenSource(cancellation);
  timeout.CancelAfter(TimeSpan.FromSeconds(20));
  if(Local(target))RequireLocalAdmin();
  var json=await PowerShellBridge.Execute(Invoke(ConnectionStore.Capture(target),LiveUpdateScript),timeout.Token);
  return ParseData34<LiveUpdateActivity>(json,"проверка активности Windows Update перед ручной командой");
 }
 public static string LiveProbeWrapper(string? collector=null)=>SnapshotWrapper41(collector!=null);


}
public partial class MainWindow {
 readonly Dictionary<string,string> preflightErrors=new(StringComparer.OrdinalIgnoreCase);
 readonly Dictionary<string,LiveUpdateActivity> backgroundUpdates=new(StringComparer.OrdinalIgnoreCase);
 readonly Dictionary<string,DateTimeOffset> backgroundReads=new(StringComparer.OrdinalIgnoreCase);
 bool backgroundReading; public static bool FreshActivity(LiveUpdateActivity live)=>DateTimeOffset.TryParse(live.CollectedUtc,out var at)&&DateTimeOffset.UtcNow-at<TimeSpan.FromSeconds(90);
 async Task RefreshBackground(){if(Environment.GetEnvironmentVariable("DOMAINCONSOLE_UI_SMOKE")=="1")return;if(TransportBudget41.Paused||backgroundReading||ComputerGrid.SelectedItem is not ComputerRow row||closing)return;if(LostObservation51(row.Host))return;if(!RemoteService.SnapshotDue42(ConnectionStore.Capture(row.Target))||!ReadDue34(row.Host+"|фоновая активность"))return;var outcome=AssessClient41(row).Kind;if(outcome!="Working"&&!NeedsRoutineClientDiagnosis(row,outcome))return;if(backgroundReads.TryGetValue(row.Host,out var last)&&DateTimeOffset.UtcNow-last<TimeSpan.FromMinutes(IsCurrentExecution(ExecutionRow(row,true).Target.Status)?1:5))return;backgroundReads[row.Host]=DateTimeOffset.UtcNow;backgroundReading=true;var started38=DateTimeOffset.UtcNow;var target53=ConnectionStore.Capture(row.Target);var generation53=PollingControl43.Token;try{var live=await remote.LiveUpdates(target53);if(generation53.IsCancellationRequested||TransportBudget41.Paused||!CurrentEndpoint(target53))return;backgroundUpdates[row.Host]=live;ObserveInstaller53(row,live);ReadSucceeded34(row.Host,"фоновая активность");if(FreshActivity(live))ConnectionSucceeded(row.Host,started38);RememberBits(row.Host,target53,live);if(IsCurrent(row))UpdateWsusStage();RefreshActivity();if(!TransportBudget41.Paused)await MaybeRecoverDownload(row,live);}catch(OperationCanceledException) when(TransportBudget41.Paused||PollingControl43.Cancelled){}catch(Exception ex){ForgetBits(row.Host);ReadFailed34(row.Host,"фоновая активность",ex);if(backgroundUpdates.TryGetValue(row.Host,out var previous))previous.Limitation="Снимок не обновлён: "+ShortConnectionError(ex.Message);else backgroundUpdates[row.Host]=new(){Limitation="Снимок не получен: "+ShortConnectionError(ex.Message)};if(IsCurrent(row))UpdateWsusStage();RefreshActivity();}finally{backgroundReading=false;}}
 string BackgroundText(string host,LiveUpdateActivity live){
  var lines=new List<string>();
  foreach(var d in live.Downloads.Take(8)){
   var progress=d.Total>0&&d.Received<=d.Total?((double)d.Received*100/d.Total.Value).ToString("F1")+"%":"размер неизвестен";
   var label=d.State switch{
    "Queued"=>"В очереди · передача не подтверждена","Transferring"=>"Передача данных","Connecting"=>"Подключение",
    "TransientError"=>"Ошибка · ожидается повтор","Suspended"=>"Приостановлено","Error"=>"Ошибка",_=>d.State
   };
   var text="BITS · "+label+" · "+(d.Received/1048576.0).ToString("F1")+" / "+
    (d.Total.HasValue?(d.Total.Value/1048576.0).ToString("F1"):"?")+" МиБ · "+progress+" · "+d.Priority+(d.Accelerated?" · ускоренный режим":"");
   if(DateTimeOffset.TryParse(d.CreatedUtc,out var created))text+=" · возраст задания "+(DateTimeOffset.UtcNow-created).TotalHours.ToString("F1")+" ч";
   if(DateTimeOffset.TryParse(live.CollectedUtc,out var collected)){
    text+=" · снимок "+Display36.Date(live.CollectedUtc);
    if(BitsModification187(d,collected) is DateTimeOffset modified)text+=" · изменение задания BITS "+Display36.Date(modified.ToString("o"));
   }
   if(Guid.TryParse(d.Id,out var id)&&bits187.TryGetValue(BitsKey187(host,id),out var sample)&&sample.Samples>1){
    text+=sample.Speed>0?" · рост байтов по замеру "+Display36.Date(sample.Changed.ToString("o")):
     " · без роста по замерам "+Age(sample.Seen-sample.Changed);
    text+=" · "+(sample.Speed/1024).ToString("F1")+" КиБ/с";
   }
   if(d.Error.Length>0)text+=" · "+d.Error;
   lines.Add(text);
  }
  if(live.Downloads.GroupBy(d=>d.RemoteName+"|"+d.LocalName).Any(g=>g.Count()>1&&g.Key!="|"))lines.Add("Есть задания с одинаковыми адресами и путями. Автоматическое удаление не выполняется.");
  if(live.InstallerBusy)lines.Add("Установщик Windows Update занят · процент внешней установки недоступен.");
  if(live.InstallationEvidence.Length>0)lines.Add(live.InstallationEvidence);
  if(live.Limitation.Length>0)lines.Add(live.Limitation);
  return string.Join("\n",lines);
 }
 public static async Task<(ComputerRow Row,LiveUpdateActivity? Live,string Error)[]> ProbeBatch(IEnumerable<ComputerRow> rows,Func<TargetRecord,Task<LiveUpdateActivity>> probe){using var gate=new SemaphoreSlim(8);return await Task.WhenAll(rows.Select(async row=>{await gate.WaitAsync();try{return (Row:row,Live:(LiveUpdateActivity?)await probe(row.Target),Error:"");}catch(Exception ex){return (Row:row,Live:(LiveUpdateActivity?)null,Error:ex.Message);}finally{gate.Release();}}));}
 async Task<bool> HasLiveWsus(List<ComputerRow> selected){bool active=false;foreach(var target60 in selected)preflightErrors.Remove(target60.Host);
  var endpoints53=selected.ToDictionary(r=>r.Host,r=>ConnectionStore.Capture(r.Target),StringComparer.OrdinalIgnoreCase);var generation53=PollingControl43.Token;
  var probes=await ProbeBatch(selected,PollingControl43.IsManual56?remote.ReadManualUpdateActivity:remote.LiveUpdates);
  foreach(var probe in probes){var row=probe.Row;if(generation53.IsCancellationRequested||PollingControl43.BackgroundPaused56||!CurrentEndpoint(endpoints53[row.Host])||!CurrentIdentity(endpoints53[row.Host])){preflightErrors[row.Host]="Контекст проверки изменён; нужен актуальный снимок";continue;}if(probe.Live==null){preflightErrors[row.Host]=probe.Error;continue;}var live=probe.Live;backgroundUpdates[row.Host]=live;RememberBits(row.Host,endpoints53[row.Host],live);ObserveInstaller53(row,live);active|=live.Busy||live.Jobs.Count>0||queue.Any(q=>q.Target.Host.Equals(row.Host,StringComparison.OrdinalIgnoreCase)&&IsWsusJob(q.Job));
   foreach(var job in History.Where(IsWsusJob)){var target=job.Targets.FirstOrDefault(t=>t.Host.Equals(row.Host,StringComparison.OrdinalIgnoreCase));if(target==null||target.Status is not ("Queued" or "Submitted" or "Running")||live.Jobs.Contains(job.Id)||queue.Any(q=>q.Job.Id==job.Id&&q.Target.Host.Equals(row.Host,StringComparison.OrdinalIgnoreCase)))continue;
    try{var data=await remote.Poll(target,job.Id);if(data.AgentAlive||data.TaskState=="Running"){active=true;continue;}if(data.State!=null&&!string.IsNullOrEmpty(data.State.Ended)){target.State=data.State;target.Status=data.State.Status;}else{target.Status="InterventionRequired";target.State??=new();target.State.Status="InterventionRequired";target.State.Error="Исполнитель отсутствует; исход задания неизвестен. Требуется диагностика.";}Sync(job);}catch(Exception ex){preflightErrors[row.Host]=ex.Message;}
   }
  }
  Save();return active;
 }
}

