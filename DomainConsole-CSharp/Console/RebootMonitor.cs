using System.IO;
using System.Text.Json;
using DomainConsole.Shared;
namespace DomainConsole;
public sealed class RebootProbeException:IOException {public RebootProbeException(string message):base(message){}}
public sealed class RebootWatch {public int? Delay061 {get;set;}public bool Started061 {get;set;}public bool PollResetAttempted51 {get;set;}public bool ExplicitScan51 {get;set;}public bool Overdue {get;set;}public string LastProbeUtc {get;set;}="";public string LastResponseUtc {get;set;}="";public string LastBootUtc {get;set;}="";public string DispatchUtc {get;set;}="";public int? DispatchExitCode {get;set;}public string DispatchError {get;set;}="";public bool Confirmed {get;set;}public bool Scan {get;set;}public bool Done {get;set;}public string Phase {get;set;}="";public string FollowupId {get;set;}="";public string BeforeBootUtc {get;set;}="";public DateTimeOffset ExpectedUtc {get;set;}public DateTimeOffset ReadyAfter {get;set;}public string JobId {get;set;}="";public string RequestedUtc {get;set;}="";public string LastError {get;set;}="";public DateTimeOffset Next {get;set;}public DateTimeOffset Until {get;set;}}
public sealed class RebootSnapshot {public WsusInstallPolicy209? UpdatePolicy209 {get;set;}public ClientIdentity58? Identity58 {get;set;}public string Address40 {get;set;}="";public string AddressReceived40 {get;set;}="";public string AddressKey40 {get;set;}="";public bool ControlRead37 {get;set;}public ControlRecord37? Control37 {get;set;}public List<RemoteState> ExternalJobs37 {get;set;}=new();public string UserError37 {get;set;}="";public List<InteractiveUser37> Users37 {get;set;}=new();public bool UsersComplete37 {get;set;}public RebootPlan? RebootPlan {get;set;}public string UptimeReceivedUtc {get;set;}="";public string UptimeCollectedUtc {get;set;}="";public double? UptimeSeconds {get;set;}public string ClientUtc {get;set;}="";public List<string> PreservedSources45 {get;set;}=new();public bool? PreservedRequired {get;set;}public string PreservedUtc {get;set;}="";public List<string> Sources {get;set;}=new();public List<string> PendingFileOperations {get;set;}=new();public int ProbeVersion {get;set;}public string BootUtc {get;set;}="";public string CollectedUtc {get;set;}="";public bool? Required {get;set;}public string Error {get;set;}="";}
public partial class MainWindow {
 readonly Dictionary<string,RebootWatch> rebootWatches=new(Store.Read("reboot-watches.json",new Dictionary<string,RebootWatch>()),StringComparer.OrdinalIgnoreCase);
 readonly Dictionary<string,RebootSnapshot> rebootSnapshots=new(Store.Read("reboot-snapshots.json",new Dictionary<string,RebootSnapshot>()),StringComparer.OrdinalIgnoreCase);

 static bool RebootReturned(RebootWatch watch,RebootSnapshot snapshot)=>RebootSnapshotPolicy.Coherent255(snapshot)&&DateTimeOffset.TryParse(watch.RequestedUtc,out var sent)&&DateTimeOffset.TryParse(snapshot.BootUtc,out var boot)&&boot>sent&&(!DateTimeOffset.TryParse(watch.BeforeBootUtc,out var before)||boot>before);
 static bool ObservedAfter(RebootSnapshot snapshot,string stamp)=>DateTimeOffset.TryParse(snapshot.CollectedUtc,out var observed)&&DateTimeOffset.TryParse(stamp,out var earlier)&&observed>=earlier;
 string RebootReason(ComputerRow row){var view=RebootViewFor40(row);return view.Required==true?"Требуется перезагрузка. "+view.Details:"";}
 void WatchReboot(RemoteJob job,string host,int delaySeconds){rebootWatches[host]=new(){Delay061=delaySeconds,JobId=job.Id,RequestedUtc=job.Created,Next=DateTimeOffset.UtcNow.AddSeconds(delaySeconds+15),Until=DateTimeOffset.UtcNow+Limits234.Hours("bootHours")};QueueWrite236("reboot-watches.json",rebootWatches);}

 bool CurrentHost(string host)=>(ComputerGrid.SelectedItem as ComputerRow)?.Host.Equals(host,StringComparison.OrdinalIgnoreCase)==true;
}
public sealed partial class RemoteService {
 public Task<RebootSnapshot> ReadRebootState(string host)=>ReadRebootState(new TargetRecord{Host=host});
 public async Task<RebootSnapshot> ReadRebootState(TargetRecord target,CancellationToken cancellation=default,string rebootJobId="",bool fresh58=false,Action<LiveUpdateActivity>? activity221=null){using var read43=PollingControl43.Read();using var timeout=CancellationTokenSource.CreateLinkedTokenSource(cancellation,PollingControl43.Token);timeout.CancelAfter(Limits234.Seconds("snapshot")+TimeSpan.FromSeconds(5));string connected40="";if(!Local(target)&&(fresh58||(!Collecting255(target)&&!HasCache255(target)))){var captured=ConnectionStore.Capture(target);var address=ConnectionStore.Address(captured);using var tcp=new System.Net.Sockets.TcpClient();using var quick=CancellationTokenSource.CreateLinkedTokenSource(timeout.Token);quick.CancelAfter(TimeSpan.FromSeconds(3));try{await tcp.ConnectAsync(address.Length>0?address:target.Host,ConnectionStore.Ssl(captured)?5986:5985,quick.Token);connected40=(tcp.Client.RemoteEndPoint as System.Net.IPEndPoint)?.Address.ToString()??"";}catch(OperationCanceledException) when(!cancellation.IsCancellationRequested){throw new TimeoutException("Клиент не ответил на проверку подключения вовремя. Это не отменяет переданное задание.");}catch(System.Net.Sockets.SocketException ex){throw new IOException("Нет соединения с WinRM (сетевая ошибка "+ex.SocketErrorCode+").",ex);}}string json;
  if(fresh58)json=await SnapshotPart42(target,"Reboot",timeout.Token,fresh259:true);
  else if(activity221==null)json=await SnapshotPart42(target,"Reboot",timeout.Token);
  else {
   using var bundle=JsonDocument.Parse(await SnapshotBundle42(target,timeout.Token));
   activity221(ReadBundledActivity221(bundle.RootElement));
   json=bundle.RootElement.GetProperty("Reboot").GetRawText();
  }
  var snapshot=ParseData34<RebootSnapshot>(json,"флаги перезагрузки и аптайм");if(rebootJobId.Length>0){if(!Guid.TryParse(rebootJobId,out _))throw new ArgumentException("Некорректный ID перезагрузки");var receipt=await PowerShellBridge.Execute(Invoke(target,"$p=Join-Path $env:ProgramData "+PowerShellBridge.Literal("DomainConsoleCSharp/"+rebootJobId+"/reboot-plan.json")+";if(Test-Path -LiteralPath $p){Get-Content -LiteralPath $p -Raw -Encoding UTF8}else{'null'}"),timeout.Token);snapshot.RebootPlan=JsonSerializer.Deserialize<RebootPlan>(receipt,Store.Options);}if(snapshot.CollectedUtc.Length==0)throw new RebootProbeException("Диагностический снимок клиента не получен: "+json);if(snapshot.ProbeVersion>=2)snapshot.UptimeReceivedUtc=DateTime.UtcNow.ToString("o");if(!RebootSnapshotPolicy.Coherent255(snapshot))throw new RebootProbeException(RebootSnapshotPolicy.ClockError255(snapshot));snapshot.Address40=connected40;snapshot.AddressReceived40=DateTime.UtcNow.ToString("o");snapshot.AddressKey40=Identity40.EndpointKey(target);return snapshot;}
 internal static LiveUpdateActivity ReadBundledActivity221(JsonElement bundle){
  try{
   if(bundle.TryGetProperty("Activity",out var activity))return ParseData34<LiveUpdateActivity>(activity.GetRawText(),"фоновая активность");
  }catch(RemoteDataException){return new(){Limitation="Некорректный снимок активности Windows Update"};}
  return new(){Limitation="Сборщик не вернул снимок активности Windows Update"};
 }
 public const string RebootStateScript=ControlProbe37+UserProbeScript37+IdentityProbe58+"""
$wmi255=[Diagnostics.Stopwatch]::StartNew()
$os=Get-CimInstance Win32_OperatingSystem -ErrorAction Stop
$wmi255.Stop()
$clientNow=[DateTime]::UtcNow;$uptime=($clientNow-$os.LastBootUpTime.ToUniversalTime()).TotalSeconds;if($uptime -lt 0){$uptime=$null}
$sources=@();$errors=@();$pendingFiles=@()
$wua255=[Diagnostics.Stopwatch]::StartNew()
if($skipWua061){$errors+=$skipWua061}else{
try{if((New-Object -ComObject Microsoft.Update.SystemInfo).RebootRequired){$sources+='Windows Update API'}}catch{
 $hr061=$_.Exception.GetBaseException().HResult.ToString('X8')
 $context061=if([Security.Principal.WindowsIdentity]::GetCurrent().IsSystem){'SYSTEM'}else{'локальный сеанс'}
 $errors+=('WUA · SystemInfo · '+$context061+' · 0x'+$hr061+' · '+$_.Exception.Message)
}
}
$wua255.Stop()
$root=$null
try{
 $view=if([Environment]::Is64BitOperatingSystem){[Microsoft.Win32.RegistryView]::Registry64}else{[Microsoft.Win32.RegistryView]::Registry32}
 $root=[Microsoft.Win32.RegistryKey]::OpenBaseKey([Microsoft.Win32.RegistryHive]::LocalMachine,$view)
 foreach($path in @('SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate\Auto Update\RebootRequired','SOFTWARE\Microsoft\Windows\CurrentVersion\Component Based Servicing\RebootPending')){
  $key=$null;try{$key=$root.OpenSubKey($path);if($key){$sources+=$path}}catch{$errors+=($path+': '+$_.Exception.Message)}finally{if($key){$key.Dispose()}}
 }
 $key=$null;try{$key=$root.OpenSubKey('SYSTEM\CurrentControlSet\Control\Session Manager');if(!$key){throw 'Session Manager unavailable'};$pendingFiles=@($key.GetValue('PendingFileRenameOperations'))}catch{$errors+=('Session Manager: '+$_.Exception.Message)}finally{if($key){$key.Dispose()}}
}catch{$errors+=('Registry: '+$_.Exception.Message)}finally{if($root){$root.Dispose()}}
$required=if($sources.Count){$true}elseif($errors.Count){$null}else{$false}
$plan=$null;if($dcRebootJobId){try{$planFile=Join-Path $env:ProgramData ('DomainConsoleCSharp\'+$dcRebootJobId+'\reboot-plan.json');if(Test-Path -LiteralPath $planFile){$plan=Get-Content -LiteralPath $planFile -Raw -Encoding UTF8 -ErrorAction Stop|ConvertFrom-Json -ErrorAction Stop}}catch{$errors+=('Reboot receipt: '+$_.Exception.Message)}}
$policy209=$null
try{
 $au209=Get-ItemProperty 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU' -ErrorAction Stop
 $weeks209=0
 if($au209.ScheduledInstallEveryWeek -ne 1){
  $weekNames209=@('ScheduledInstallFirstWeek','ScheduledInstallSecondWeek','ScheduledInstallThirdWeek','ScheduledInstallFourthWeek')
  for($week209=0;$week209 -lt 4;$week209++){if($au209.($weekNames209[$week209]) -eq 1){$weeks209=$weeks209 -bor (1 -shl $week209)}}
  if($au209.ScheduledInstallEveryWeek -eq 0 -and !$weeks209){$weeks209=16}
 }
 $policy209=@{AUOptions=$au209.AUOptions;NoAutoUpdate=$au209.NoAutoUpdate;Day=$au209.ScheduledInstallDay;Hour=$au209.ScheduledInstallTime;Maintenance=$au209.AutomaticMaintenanceEnabled;WeekMask=$weeks209;TimeZoneId=[TimeZoneInfo]::Local.Id}
}catch{}
@{WmiMs255=$wmi255.ElapsedMilliseconds;WuaMs255=$wua255.ElapsedMilliseconds;UpdatePolicy209=$policy209;Identity58=$dcIdentity58;ControlRead37=$dcControlRead37;Control37=$dcControl37;ExternalJobs37=@($dcExternal37);Users37=@($dcUsers37);UsersComplete37=$dcUsersComplete37;UserError37=$dcUserError37;RebootPlan=$plan;ClientUtc=$clientNow.ToString('o');UptimeSeconds=$uptime;BootUtc=$os.LastBootUpTime.ToUniversalTime().ToString('o');CollectedUtc=[DateTime]::UtcNow.ToString('o');Required=$required;Sources=@($sources);ProbeVersion=2;PendingFileOperations=@($pendingFiles);Error=($errors -join '; ')}|ConvertTo-Json -Depth 8 -Compress

""";
}


