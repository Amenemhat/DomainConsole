using System.Text.Json;
using DomainConsole.Shared;
namespace DomainConsole;
public sealed class LiveUpdateActivity {
 internal LiveUpdateActivity WithDownloads612(List<BackgroundDownload> list){
  var copy=(LiveUpdateActivity)MemberwiseClone();copy.Downloads=list;return copy;
 }
 public string Age611 {get;set;}="";
 public string Outdated611 {get;set;}="";
 public string Bandwidth611 {get;set;}="";
 public string Signature611 {get;set;}="";
 public string SignatureDate611 {get;set;}="";
 public string Mode611 {get;set;}="";
 public bool Healthy611 {get;set;}
 public string ReceiptId610 {get;set;}="";public int ReceiptAttempt610 {get;set;} public long ReceiptBytes610 {get;set;} public string Receipt068 {get;set;}="";public bool ServicingActive231 {get;set;}public string ServicingError231 {get;set;}="";public string InstallerError061 {get;set;}="";public string BitsPolicy219 {get;set;}="";public bool UseWsus {get;set;}public string PolicySource {get;set;}="";public string CollectedUtc {get;set;}="";public bool InstallerBusy {get;set;}public bool InstallerRead221 {get;set;}public string InstallerObservedUtc221 {get;set;}="";public List<ServicingProcess221> Servicing221 {get;set;}=new();public string BitsService221 {get;set;}="";public bool Busy {get;set;}public List<string> Jobs {get;set;}=new();public List<BackgroundDownload> Downloads {get;set;}=new();public string Limitation {get;set;}="";public string InstallationEvidence {get;set;}="";}
public sealed class BackgroundDownload {public string PriorError611 {get;set;}="";public string FirstError611 {get;set;}="";public string Context611 {get;set;}="";public string Failure611 {get;set;}="";public bool SystemOwned {get;set;}public int Files {get;set;}public string Label=>System.IO.Path.GetFileName(LocalName)+" · "+State+" · "+Priority+" · "+(Received/1048576d).ToString("N1")+" МиБ · "+Id;public string Id {get;set;}="";public string State {get;set;}="";public long Received {get;set;}public long? Total {get;set;}public string Priority {get;set;}="";public string CreatedUtc {get;set;}="";public string ModifiedUtc {get;set;}="";public string RemoteName {get;set;}="";public string LocalName {get;set;}="";public bool Accelerated {get;set;}public string Error {get;set;}="";public string Code {get;set;}="";}
public sealed partial class RemoteService {
 const string InstallerProbe221=DomainConsole.Shared.Readiness231.SidScript+Readiness231.ServicingScript+"""
$installerBusy=$false;$installerRead=$false;$install=@();$servicing=@();$limitation='';$processNote=''
$wua255=[Diagnostics.Stopwatch]::StartNew()
if($skipWua061){$limitation+=$skipWua061}else{
try{$installerBusy=[bool](New-Object -ComObject Microsoft.Update.Installer).IsBusy;$installerRead=$true}catch{
 $hr061=$_.Exception.GetBaseException().HResult.ToString('X8')
 $context061=if([Security.Principal.WindowsIdentity]::GetCurrent().IsSystem){'SYSTEM'}else{'локальный сеанс'}
 $limitation+=('WUA · Installer · '+$context061+' · 0x'+$hr061+' · '+$_.Exception.Message)
}
}
$installerError061=$limitation;$wua255.Stop();$wmi255=[Diagnostics.Stopwatch]::StartNew()
try{
 $install=@(Get-CimInstance Win32_Process -Filter "Name='TiWorker.exe' OR Name='TrustedInstaller.exe' OR Name='MRT.exe'" -ErrorAction Stop)
 $servicing=@($install|Where-Object {$_.Name -in @('TiWorker.exe','TrustedInstaller.exe') -and $_.CreationDate -is [DateTime]}|ForEach-Object {
  @{Id=[int]$_.ProcessId;Started=$_.CreationDate.ToUniversalTime().ToString('o');CpuTicks=([long]$_.UserModeTime+[long]$_.KernelModeTime);IoBytes=([long]$_.ReadTransferCount+[long]$_.WriteTransferCount)}
 })
}catch{$processNote='Процессы обслуживания: '+$_.Exception.Message}
$wmi255.Stop()
$servicingActive231=$false;$servicingError231=''
try{$servicingActive231=Test-DcServicing231}catch{$servicingError231=$_.Exception.Message}
$installerAt=if($installerRead){[DateTime]::UtcNow.ToString('o')}else{''}
$evidence=if($install.Count){'Работают процессы обслуживания: '+(($install|Select-Object -ExpandProperty Name) -join ', ')+'. Установка обновления не подтверждена; процент недоступен.'}else{$processNote}
""";
 public const string LiveUpdateScript=InstallerProbe221+"\n"+Readiness231.RestorePriority611+"\n"+"""
$root=Join-Path $env:ProgramData 'DomainConsoleCSharp'
$jobs=@();$scanWarnings=@()
foreach($proc in @(Get-CimInstance Win32_Process -Filter "Name='DomainConsole.Agent.exe'")){
 if(!$proc.CommandLine -or $proc.CommandLine -notmatch '\brun\s+"([^\"]+)"'){continue}
 $folder=$matches[1];$id=Split-Path $folder -Leaf
 $guid=[Guid]::Empty;if(![Guid]::TryParse($id,[ref]$guid) -or !(Test-Path (Join-Path $folder 'job.json'))){continue}
 try{$job=Get-Content (Join-Path $folder 'job.json') -Raw -Encoding UTF8|ConvertFrom-Json -ErrorAction Stop}catch{$scanWarnings+=('Некорректный снимок задания '+$id);continue}
 $state=$null;if(Test-Path (Join-Path $folder 'status.json')){try{$state=Read-DcText061 (Join-Path $folder 'status.json')|ConvertFrom-Json}catch{$state=$null}}
 if($job.OutputChannel -eq 'WSUS' -and (!$state -or !$state.Ended -or $state.DiagnosticStatus -in @('Pending','Running','LegacyRunning'))){$jobs+= $id}
}
$bits255=[Diagnostics.Stopwatch]::StartNew()
$downloads=@();$limitation+=($scanWarnings -join '; ')
$bitsState=''
try{$bitsState=[string](Get-Service -Name BITS -ErrorAction Stop).Status}catch{$limitation+='; Служба BITS: '+$_.Exception.Message}
function Dc-Time($v){if($v -is [DateTime]){$v.ToUniversalTime().ToString('o')}else{''}}
if($bitsState -in @('StopPending','StartPending','PausePending','ContinuePending')){
 $limitation+='; Очередь BITS недоступна: переходное состояние службы '+$bitsState
}else{
try {Import-Module BitsTransfer -ErrorAction Stop;$queue611=@(Get-BitsTransfer -AllUsers -ErrorAction Stop|Where-Object {$_.DisplayName -eq 'WU Client Download'})
try{Restore-DcPriority611 $queue611}catch{Write-Verbose $_.Exception.Message}
foreach($b in $queue611){try{$total=$null;if($null -ne $b.BytesTotal -and [decimal]$b.BytesTotal -lt [decimal][long]::MaxValue){$total=[long]$b.BytesTotal};$files=@($b.FileList);$file=$files|Select-Object -First 1;$owner=[string]$b.OwnerAccount;try{$system=(Test-DcSystem061 $owner)}catch{$system=$false;$limitation+='; BITS · '+$_.Exception.Message};
$err611='';$code611=''
if($b.JobState -in 'TransientError','Error'){
 try{
  if($b.Error.ErrorCode){$code611='0x'+([int]$b.Error.ErrorCode).ToString('X8')}
  elseif([string]$b.ErrorDescription -match '(?i)\b0x[0-9a-f]{8}\b'){$code611=$Matches[0]}
  if($files.Count -eq 1){$err611=[string]$file.RemoteName+' → '+[string]$file.LocalName}
  if(!$code611 -or $files.Count -ne 1){$err611+=' · для уточнения откройте «Диагностика BITS»'}
 }catch{$err611=$_.Exception.Message}
}
$downloads+=@{Failure611=$err611;Context611=[string]$b.ErrorContextDescription;SystemOwned=$system;Files=$files.Count;Id=[string]$b.JobId;State=[string]$b.JobState;Received=[long]$b.BytesTransferred;Total=$total;Priority=[string]$b.Priority;CreatedUtc=(Dc-Time $b.CreationTime);ModifiedUtc=(Dc-Time $b.ModificationTime);RemoteName=[string]$file.RemoteName;LocalName=[string]$file.LocalName;Accelerated=(Test-Path (Join-Path (Join-Path $root 'Controls') ('priority-'+$b.JobId+'.json')));Error=[string]$b.ErrorDescription;Code=$code611}}catch{$limitation+='BITS '+$b.JobId+': '+$_.Exception.Message+'; '}}}catch{$limitation+='; BITS: '+$_.Exception.Message}
}
$bits255.Stop()
$busy=$installerBusy -or $servicingActive231 -or @($downloads|Where-Object {$_.State -in @('Connecting','Transferring')}).Count -gt 0
$policySource=[string](Get-ItemProperty 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate' -ErrorAction SilentlyContinue).WUServer
$useWsus=(Get-ItemProperty 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU' -ErrorAction SilentlyContinue).UseWUServer
$bitsPolicy=Get-ItemProperty 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\BITS' -ErrorAction SilentlyContinue
$policyNotes=@('EnableBITSMaxBandwidth','MaxTransferRateOnSchedule','MaxTransferRateOffSchedule','MaxBandwidthValidFrom','MaxBandwidthValidTo'|ForEach-Object {
 if($null -ne $bitsPolicy -and $bitsPolicy.PSObject.Properties[$_]){$_+'='+$bitsPolicy.PSObject.Properties[$_].Value}
})
$bandwidth611=''
if($bitsPolicy.EnableBITSMaxBandwidth -eq 1 -and $null -ne $bitsPolicy.MaxBandwidthValidFrom -and
   $null -ne $bitsPolicy.MaxBandwidthValidTo -and $null -ne $bitsPolicy.MaxTransferRateOnSchedule -and
   $null -ne $bitsPolicy.MaxTransferRateOffSchedule){
 $lo611=[int]$bitsPolicy.MaxBandwidthValidFrom
 $hi611=[int]$bitsPolicy.MaxBandwidthValidTo
 $hour611=[datetime]::Now.Hour
 $inside611=if($lo611 -le $hi611){$hour611 -ge $lo611 -and $hour611 -lt $hi611}else{$hour611 -ge $lo611 -or $hour611 -lt $hi611}
 $on611=[double]$bitsPolicy.MaxTransferRateOnSchedule
 $off611=[double]$bitsPolicy.MaxTransferRateOffSchedule
 $bandwidth611=('{0:00}:00–{1:00}:00 · {2} кбит/с (≈ {3:F2} КиБ/с) · вне интервала {4} кбит/с (≈ {5:F2} КиБ/с)' -f $lo611,$hi611,$on611,($on611*1000/8192),$off611,($off611*1000/8192))
 if($lo611 -ne $hi611){$bandwidth611+=if($inside611){' · сейчас по расписанию'}else{' · сейчас вне интервала'}}
}
$mp611=$null
if($dcDefender611){
 try{$mp611=Get-CimInstance -Namespace root/Microsoft/Windows/Defender -ClassName MSFT_MpComputerStatus -OperationTimeoutSec 2 -ErrorAction Stop}catch{}
}
@{Bandwidth611=$bandwidth611;Age611=[string]$mp611.AntivirusSignatureAge;Outdated611=[string]$mp611.DefenderSignaturesOutOfDate;Signature611=[string]$mp611.AntivirusSignatureVersion;SignatureDate611=(Dc-Time $mp611.AntivirusSignatureLastUpdated);Mode611=[string]$mp611.AMRunningMode;Healthy611=($mp611.AntivirusEnabled -and $mp611.AMServiceEnabled -and $mp611.DefenderSignaturesOutOfDate -eq $false);InstallerError061=$installerError061;WuaMs255=$wua255.ElapsedMilliseconds;WmiMs255=$wmi255.ElapsedMilliseconds;BitsMs255=$bits255.ElapsedMilliseconds;PolicySource=$policySource;UseWsus=($useWsus -eq 1);CollectedUtc=[DateTime]::UtcNow.ToString('o');InstallerBusy=$installerBusy;InstallerRead221=$installerRead;InstallerObservedUtc221=$installerAt;Servicing221=@($servicing);ServicingActive231=$servicingActive231;ServicingError231=$servicingError231;BitsService221=$bitsState;Busy=$busy;Jobs=@($jobs);Downloads=@($downloads);Limitation=$limitation;InstallationEvidence=$evidence;BitsPolicy219=($policyNotes -join ', ')}|ConvertTo-Json -Depth 5 -Compress
""";
 public Task<LiveUpdateActivity> LiveUpdates(TargetRecord target)=>LiveUpdates(target,CancellationToken.None);
 public async Task<LiveUpdateActivity> LiveUpdates(TargetRecord target,CancellationToken cancellation,bool refresh610=false){using var read43=PollingControl43.Read();if(Local(target))RequireLocalAdmin();using var timeout=CancellationTokenSource.CreateLinkedTokenSource(cancellation);timeout.CancelAfter(Limits234.Seconds("snapshot")+TimeSpan.FromSeconds(5));
  return ParseData34<LiveUpdateActivity>(await SnapshotPart42(target,"Activity",timeout.Token,refresh610),"фоновая активность");}
 public Task<LiveUpdateActivity> ReadManualUpdateActivity(TargetRecord target)=>ReadManualUpdateActivity(target,CancellationToken.None);
 public async Task<LiveUpdateActivity> ReadManualUpdateActivity(TargetRecord target,CancellationToken cancellation){
  using var manual=PollingControl43.Manual56("manual");
  return await LiveUpdates(target,cancellation);
 }
 public static string LiveProbeWrapper(string? collector=null)=>SnapshotWrapper41(collector!=null);


}
public partial class MainWindow {
 readonly Dictionary<string,string> preflightErrors=new(StringComparer.OrdinalIgnoreCase);
 readonly Dictionary<string,LiveUpdateActivity> backgroundUpdates=new(StringComparer.OrdinalIgnoreCase);
 readonly Dictionary<string,DateTimeOffset> backgroundReads=new(StringComparer.OrdinalIgnoreCase);
 readonly Dictionary<string,TargetRecord> backgroundReading=new(StringComparer.OrdinalIgnoreCase);
 public static bool FreshActivity(LiveUpdateActivity live)=>FreshWaitSample207(live.CollectedUtc,DateTimeOffset.UtcNow);
 async Task RefreshBackground(){
  if(Environment.GetEnvironmentVariable("DOMAINCONSOLE_UI_SMOKE")=="1"||TransportBudget41.Paused||closing||
     MainTabs.SelectedItem!=WsusTab||ComputerGrid.SelectedItem is not ComputerRow row||row.Target.AdDisabled||Held259(row.Host)||Visible610(row)||Watching610(row)||AgentActive259(row.Host)||backgroundReading.ContainsKey(row.Host)||LostObservation51(row.Host))return;
  var target=ConnectionStore.Capture(row.Target);
  if(!CurrentEndpoint(target)||!CurrentIdentity(target)||!ConnectionStore.CanConnect(target)||!ActivityDue255(row.Host,target)||RoutineReportOnly255(row))return;
  var now=DateTimeOffset.UtcNow;
  if(!ActivityReadDue221(backgroundReads.GetValueOrDefault(row.Host),now)||
     !ActivityReadDue221(LastActivityRead221(row.Host),now))return;
  backgroundReads[row.Host]=now;
  backgroundReading[row.Host]=target;
  var generation=PollingControl43.Token;
  bool Current()=>!Held259(row.Host)&&!closing&&!generation.IsCancellationRequested&&!TransportBudget41.Paused&&CurrentEndpoint(target)&&CurrentIdentity(target);
  void Display(){if(closing)return;RefreshOutcomes();if(IsCurrent(row))UpdateWsusStage();}
  try{
   if(IsCurrent(row))UpdateWsusStage();
   LiveUpdateActivity? live=null;
   try{live=await remote.ObserveActivity255(target,generation,"Карточка WSUS");}
   catch(PollWait42 wait) when(Current()&&wait.Next==DateTimeOffset.MaxValue){
    ReadFailed34(row.Host,"фоновая активность",wait);
    return;
   }
   catch(Exception ex) when(Current()){ReadFailed34(row.Host,"фоновая активность",ex);return;}
   if(!Current())return;
   if(live==null)return;
   AcceptActivity221(row,target,live);
  }catch(OperationCanceledException) when(!Current()){}
  catch(Exception ex){if(Current()){ReadFailed34(row.Host,"фоновая активность",ex);}}
  finally{backgroundReading.Remove(row.Host);Display();}
 }
 internal static bool ActivityReadDue221(DateTimeOffset last,DateTimeOffset now)=>last==default||now-last>=TimeSpan.FromSeconds(50);
 DateTimeOffset LastActivityRead221(string host){
  var context=activityContext221.GetValueOrDefault(host);
  return context.Endpoint!=null&&CurrentEndpoint(context.Endpoint)&&CurrentIdentity(context.Endpoint)&&
   backgroundUpdates.TryGetValue(host,out var live)&&DateTimeOffset.TryParse(live.CollectedUtc,out var at)?at:default;
 }
 internal static void ErrorHistory611(LiveUpdateActivity? previous,LiveUpdateActivity live){
  if(previous==live)return;
  foreach(var d in live.Downloads){
   if(!Guid.TryParse(d.Id,out var id)||id==Guid.Empty)continue;
   var prior=previous?.Downloads.FirstOrDefault(x=>x.Id==d.Id&&x.LocalName==d.LocalName&&x.RemoteName==d.RemoteName);
   bool failed=prior?.State is "Error" or "TransientError";
   if(d.State is "Error" or "TransientError"){
    d.FirstError611=failed&&prior!.Code==d.Code&&prior.Error==d.Error&&prior.FirstError611.Length>0?
     prior.FirstError611:live.CollectedUtc;
   }else if(prior!=null){
    d.PriorError611=failed?Display36.Date(prior.FirstError611.Length>0?prior.FirstError611:previous!.CollectedUtc)+
      " · "+prior.Code+" · "+prior.Error+" · "+prior.Context611+" · "+prior.Failure611:prior.PriorError611;
   }
  }
 }
 bool AcceptActivity221(ComputerRow row,TargetRecord target,LiveUpdateActivity live){
  var previous=backgroundUpdates.GetValueOrDefault(row.Host);
  if(previous!=null&&DateTimeOffset.TryParse(previous.CollectedUtc,out var before611)&&
     DateTimeOffset.TryParse(live.CollectedUtc,out var after611)&&after611>before611)ErrorHistory611(previous,live);
  else if(previous==null)ErrorHistory611(null,live);
  if(!RememberActivity221(row.Host,target,live))return false;
  if(live.InstallerRead221&&live.Limitation.Length==0)ReadSucceeded34(row.Host,"фоновая активность");
  if(live.Signature611.Length!=0&&reportCache.TryGetValue(row.Host,out var ws611)&&CacheMatches(ws611)&&ws611.Found){
   ws611.Report.Project611(live);
  }
  ObserveInstaller53(row,live);
  RememberBits(row.Host,target,live);
  TrackTransfer231(row,live);
  EndedTransfer068(row,target,live);
  ObserveBitsHandoff219(row,previous,live);
  return true;
 }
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
   if(d.Total>d.Received)text+=" · осталось "+((d.Total.Value-d.Received)/1048576.0).ToString("F1")+" МиБ";
   if(DateTimeOffset.TryParse(d.CreatedUtc,out var created))text+=" · возраст задания "+(DateTimeOffset.UtcNow-created).TotalHours.ToString("F1")+" ч";
   if(DateTimeOffset.TryParse(live.CollectedUtc,out var collected)){
    text+=" · снимок "+Display36.Date(live.CollectedUtc);
    if(BitsModification187(d,collected) is DateTimeOffset modified)text+=" · изменение задания BITS "+Display36.Date(modified.ToString("o"));
   }
   if(Guid.TryParse(d.Id,out var id)&&bits187.TryGetValue(BitsKey187(host,id),out var sample)&&sample.Samples>1){
    if(sample.Changed<sample.Seen&&sample.Samples>=2)text+=" · текущий объём с "+Display36.Date(sample.Changed.ToString("o"));
    text+=sample.Speed>0?" · рост байтов по замеру "+Display36.Date(sample.Changed.ToString("o")):
     " · без роста по замерам "+Age(sample.Seen-sample.Changed);
    text+=" · "+(sample.Speed/1024).ToString("F1")+" КиБ/с";
   }
   if(d.State is "Error" or "TransientError")
    text+=" · "+d.Id+" · обнаружено "+Display36.Date(d.FirstError611.Length>0?d.FirstError611:live.CollectedUtc)+" · "+(d.Code.Length>0?d.Code:"код недоступен")+" · "+d.Error+" · "+d.Context611+"\n"+d.Failure611;
   else if(d.PriorError611.Length>0)text+="\nПоследняя ошибка · "+d.Id+" · "+d.PriorError611;
   else if(d.Error.Length>0)text+=" · "+d.Error;
   if(d.Priority=="Foreground")text+=" · лимит фоновых передач не применяется";
   if(d.State is "Queued" or "Connecting"){
    text+=" · причина ожидания BITS не сообщена";
    if(!downloadSettings231.AutomaticRecovery)text+=" · автоматическая докачка отключена";
    else if(live.InstallerBusy||live.ServicingActive231)text+=" · идёт установка";
    else if(!Leader611(d,live))text+=" · нет однозначного выбора этой передачи";
    else text+=" · проверка права на докачку после "+Math.Clamp(downloadSettings231.NoMovementMinutes,5,180)+" мин без роста";
   }
   lines.Add(text);
  }
  if(live.Downloads.Count>0&&live.BitsPolicy219.Length>0)lines.Add("Политика BITS · часы клиента · "+(live.Bandwidth611.Length>0?live.Bandwidth611:live.BitsPolicy219));
  if(live.Downloads.GroupBy(d=>d.RemoteName+"|"+d.LocalName).Any(g=>g.Count()>1&&g.Key!="|"))lines.Add("Есть задания с одинаковыми адресами и путями. Автоматическое удаление не выполняется.");
  if(live.InstallerBusy)lines.Add("Установщик Windows Update занят · процент внешней установки недоступен.");
  if(live.ServicingActive231)lines.Add("CBS · подтверждено обслуживание Windows");
  if(live.ServicingError231.Length>0)lines.Add("Не удалось проверить CBS · "+live.ServicingError231);
  if(live.InstallationEvidence.Length>0)lines.Add(live.InstallationEvidence);
  if(live.Limitation.Length>0)lines.Add(live.Limitation);
  return string.Join("\n",lines);
 }
 public static async Task<(ComputerRow Row,LiveUpdateActivity? Live,string Error)[]> ProbeBatch(IEnumerable<ComputerRow> rows,Func<TargetRecord,Task<LiveUpdateActivity>> probe){using var gate=new SemaphoreSlim(8);return await Task.WhenAll(rows.Select(async row=>{await gate.WaitAsync();try{return (Row:row,Live:(LiveUpdateActivity?)await probe(row.Target),Error:"");}catch(Exception ex){return (Row:row,Live:(LiveUpdateActivity?)null,Error:ex.Message);}finally{gate.Release();}}));}
 async Task<bool> HasLiveWsus(List<ComputerRow> selected){bool active=false;foreach(var target60 in selected)preflightErrors.Remove(target60.Host);
  var endpoints53=selected.ToDictionary(r=>r.Host,r=>ConnectionStore.Capture(r.Target),StringComparer.OrdinalIgnoreCase);var generation53=PollingControl43.Token;
  var probes=await ProbeBatch(selected,PollingControl43.IsManual56?remote.ReadManualUpdateActivity:remote.LiveUpdates);
  foreach(var probe in probes){var row=probe.Row;if(generation53.IsCancellationRequested||PollingControl43.BackgroundPaused56||!CurrentEndpoint(endpoints53[row.Host])||!CurrentIdentity(endpoints53[row.Host])){preflightErrors[row.Host]="Контекст проверки изменён; нужен актуальный снимок";continue;}if(probe.Live==null){preflightErrors[row.Host]=probe.Error;continue;}var live=probe.Live;RememberActivity221(row.Host,endpoints53[row.Host],live);RememberBits(row.Host,endpoints53[row.Host],live);ObserveInstaller53(row,live);active|=live.Busy||live.Jobs.Count>0||queue.Any(q=>q.Target.Host.Equals(row.Host,StringComparison.OrdinalIgnoreCase)&&IsWsusJob(q.Job));
   foreach(var job in History.Where(IsWsusJob)){var target=job.Targets.FirstOrDefault(t=>t.Host.Equals(row.Host,StringComparison.OrdinalIgnoreCase));if(target==null||target.Status is not ("Queued" or "Submitted" or "Running")||live.Jobs.Contains(job.Id)||queue.Any(q=>q.Job.Id==job.Id&&q.Target.Host.Equals(row.Host,StringComparison.OrdinalIgnoreCase)))continue;
    if(!CurrentIdentity(target)||!CurrentEndpoint(target))continue;
    if(StatusReceiptFresh(target)){active=true;continue;}
    try{var data=await remote.Poll(target,job.Id,false);if(data.AgentAlive||data.TaskState=="Running"){active=true;continue;}if(data.State!=null&&!string.IsNullOrEmpty(data.State.Ended)){target.State=data.State;target.Status=data.State.Status;}else{target.Status="InterventionRequired";target.State??=new();target.State.Status="InterventionRequired";target.State.Error="Исполнитель отсутствует; исход задания неизвестен. Требуется диагностика.";}Sync(job);}catch(Exception ex){preflightErrors[row.Host]=ex.Message;}
   }
  }
  Save();return active;
 }
}

