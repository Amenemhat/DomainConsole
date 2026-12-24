using System.IO;
using System.Diagnostics;
using System.DirectoryServices;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using DomainConsole.Shared;
namespace DomainConsole;
public static class Store {
 public static readonly object DataLock57=new();
 public static readonly string Root=Path.Combine(AppContext.BaseDirectory,"Data");
 public static readonly JsonSerializerOptions Options=new(){WriteIndented=true,PropertyNameCaseInsensitive=true};
 static Store(){Directory.CreateDirectory(Root);}
 public static T Read<T>(string file,T fallback){lock(DataLock57)return File.Exists(Path.Combine(Root,file))?JsonSerializer.Deserialize<T>(File.ReadAllText(Path.Combine(Root,file)),Options)??fallback:fallback;}
 public static void Write<T>(string file,T value){var bytes=JsonSerializer.SerializeToUtf8Bytes(value,Options);lock(DataLock57)DataBackup57.DurableReplace(Path.Combine(Root,file),bytes);}
 public static T Clone<T>(T item)=>JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(item,Options),Options)!;
}
public static partial class PowerShellBridge {
 public static string PlainError(string value){
 int start=value.IndexOf("<Objs",StringComparison.Ordinal);if(start<0)return value.Replace("#< CLIXML","").Trim();
 string prefix=value[..start].Replace("#< CLIXML","").Trim();int end=value.LastIndexOf("</Objs>",StringComparison.Ordinal);if(end<start)return prefix.Length>0?prefix:"Служебный ответ PowerShell не удалось разобрать; полный контекст сохранён в техническом журнале.";
 try{var xml=XDocument.Parse(value[start..(end+7)]);var errors=xml.Descendants().Where(x=>(string?)x.Attribute("S")=="Error").Select(x=>x.Name.LocalName=="Obj"?x.Descendants().FirstOrDefault(y=>y.Name.LocalName=="ToString")?.Value??x.Value:x.Value);var message=string.Join("\n",new[]{prefix}.Concat(errors).Append(value[(end+7)..].Trim()).Where(x=>x.Length>0).Distinct());return Regex.Replace(message,@"_x([0-9a-fA-F]{4})_",m=>((char)Convert.ToInt32(m.Groups[1].Value,16)).ToString());}catch{return prefix.Length>0?prefix:"Служебный ответ PowerShell не удалось разобрать; полный контекст сохранён в техническом журнале.";}
 }
 public static string Literal(string value)=>"'"+value.Replace("'","''")+"'";
 public static async Task<string> Execute(string code,CancellationToken token=default){using var bounded=PollingControl43.IsRead?CancellationTokenSource.CreateLinkedTokenSource(token,PollingControl43.Token):CancellationTokenSource.CreateLinkedTokenSource(token);if(PollingControl43.IsRead&&(PollingControl43.BackgroundPaused56||PollingControl43.Cancelled))throw new OperationCanceledException("Опрос выключен");bounded.CancelAfter(Limits234.Seconds("command"));
  try{return await TransportBudget41.Run(code,bounded.Token,t=>ExecuteCore41(code,t));}
  catch(Exception) when(bounded.IsCancellationRequested&&!token.IsCancellationRequested&&!PollingControl43.Cancelled){
   if(Sample255.Active.Value is {} sample)sample.CancelCause??="Истёк срок выполнения "+Limits234.Get("command")+" с";
   throw;
  }}
 static async Task<string> ExecuteCore41(string code,CancellationToken token){if(Environment.GetEnvironmentVariable("DOMAINCONSOLE_PAUSE_SMOKE43")=="1")File.AppendAllText(Path.Combine(AppContext.BaseDirectory,"poll-network43.txt"),"transport started\n");
  var exe=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System),"WindowsPowerShell","v1.0","powershell.exe");
  var wrapped="$ErrorActionPreference='Stop';$ProgressPreference='SilentlyContinue';[Console]::OutputEncoding=New-Object Text.UTF8Encoding($false);try{\n"+code+"\n}catch{[Console]::Error.WriteLine($_.Exception.Message);exit 1}";
  var start=new ProcessStartInfo(exe){UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,StandardInputEncoding=new UTF8Encoding(false),RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8};
  start.Environment.Remove("PSModulePath"); // Windows PowerShell must build its own module path, not inherit PowerShell 7 modules.
  start.ArgumentList.Add("-NoLogo");start.ArgumentList.Add("-NoProfile");start.ArgumentList.Add("-NonInteractive");start.ArgumentList.Add("-EncodedCommand");start.ArgumentList.Add(Convert.ToBase64String(Encoding.Unicode.GetBytes("[Console]::OutputEncoding=New-Object Text.UTF8Encoding($false);$OutputEncoding=[Console]::OutputEncoding;$dcStream=New-Object IO.MemoryStream;[Console]::OpenStandardInput().CopyTo($dcStream);$dcInput=(New-Object Text.UTF8Encoding($false,$true)).GetString($dcStream.ToArray()).TrimStart([char]0xFEFF);& ([ScriptBlock]::Create($dcInput))")));
  var signalName060=@"Local\DomainConsole.Read."+Guid.NewGuid().ToString("N");
  using var signal060=code.Contains("$env:DC_CANCEL060",StringComparison.Ordinal)?
   new EventWaitHandle(false,EventResetMode.ManualReset,signalName060):null;
  if(signal060!=null)start.Environment["DC_CANCEL060"]=signalName060;
  using var p=Process.Start(start)??throw new Exception("Не удалось запустить встроенный PowerShell.");
  var stdout=p.StandardOutput.ReadToEndAsync(token);var stderr=p.StandardError.ReadToEndAsync(token);
  try{await p.StandardInput.WriteAsync(wrapped.AsMemory(),token);p.StandardInput.Close();await p.WaitForExitAsync(token);}catch(Exception transport060){signal060?.Set();try{p.StandardInput.Close();}catch{}try{using var grace42=new CancellationTokenSource(TimeSpan.FromMilliseconds(signal060==null?750:2500));try{await p.WaitForExitAsync(grace42.Token);}catch(OperationCanceledException){p.Kill(true);using var killed42=new CancellationTokenSource(TimeSpan.FromSeconds(5));await p.WaitForExitAsync(killed42.Token);}}catch{}try{await Task.WhenAll(stdout,stderr).WaitAsync(TimeSpan.FromSeconds(1));}catch{}if(transport060 is not OperationCanceledException)throw;if(signal060!=null&&token.IsCancellationRequested)throw;if(PollingControl43.IsRead&&(PollingControl43.BackgroundPaused56||PollingControl43.Cancelled))throw new OperationCanceledException("Опрос выключен",token);throw new TimeoutException("Превышено время операции подключения или чтения. Удалённые задания обслуживания не остановлены.");}var output=await stdout;var error=await stderr;
  if(p.ExitCode!=0){SaveTransportError34(error,output);var plain=PlainError(error);throw new Exception(string.IsNullOrWhiteSpace(plain)?"PowerShell завершился с кодом "+p.ExitCode+"; сообщение об ошибке не получено.":plain);}return output.Trim();
 }
}
public sealed class UpdateOutcome : UpdateAttempt54 {}
public sealed class RetentionSettings {public int CopiedDays {get;set;}=7;public int UncopiedDays {get;set;}=30;}
public sealed class CancellationReply {public string Message {get;set;}="";public string Status {get;set;}="";}
public sealed class RemoteOutputFile {public string Name {get;set;}="";public string Body {get;set;}="";}
public sealed class PollResult {public List<string> ReadWarnings47 {get;set;}=new();public RebootPlan? RebootPlan {get;set;}public string ClientUtc {get;set;}="";public List<RemoteOutputFile>? Files {get;set;}public string BootUtc {get;set;}="";public ClientReportProbe? Client {get;set;}public List<UpdateOutcome> Updates {get;set;}=new();public string TaskState {get;set;}="";public long? TaskResult {get;set;}public bool AgentAlive {get;set;}public RemoteState? State {get;set;}public string Output {get;set;}="";}
public sealed class WsusSettings {public string Host {get;set;}="";public int Port {get;set;}=8530;public bool Ssl {get;set;}}
public sealed partial class RemoteService {
 public static bool IsLocal(string host){var name=host.Trim().TrimEnd('.');var machine=Environment.MachineName;var domain=System.Net.NetworkInformation.IPGlobalProperties.GetIPGlobalProperties().DomainName;return name.Equals(machine,StringComparison.OrdinalIgnoreCase)||(!string.IsNullOrEmpty(domain)&&name.Equals(machine+"."+domain,StringComparison.OrdinalIgnoreCase))||name.Equals("localhost",StringComparison.OrdinalIgnoreCase)||name==".";}
 static void RequireLocalAdmin(){using var identity=System.Security.Principal.WindowsIdentity.GetCurrent();if(!new System.Security.Principal.WindowsPrincipal(identity).IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator))throw new UnauthorizedAccessException("Для работы с собственным компьютером запустите DomainConsole от имени администратора. Задание не запускалось.");}

 public async Task<string> MemoryDiagnostics(TargetRecord target){using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(30));return await PowerShellBridge.Execute(Invoke(target,MainWindow.MemoryDiagnosticsScript),timeout.Token);}
 public async Task<string> CheckConnection(TargetRecord target){using var read43=PollingControl43.Read();using var checkTimeout=new CancellationTokenSource(Limits234.Seconds("connect"));if(Local(target))RequireLocalAdmin();return await PowerShellBridge.Execute(Invoke(target,(Local(target)?"'Локальный доступ с правами администратора успешен.';":"'Подключение WinRM успешно.';")+"whoami;hostname"),checkTimeout.Token);}
 public static RemoteJob ClientJob(TargetRecord target,RemoteJob job){var wire=new RemoteJob();foreach(var property in typeof(RemoteJob).GetProperties().Where(p=>p.CanRead&&p.CanWrite&&p.Name is not ("Targets" or "Steps")))property.SetValue(wire,property.GetValue(job));wire.Steps=Store.Clone(job.Steps);wire.Targets=new(){new(){Name=target.Name,Host=target.Host,OU=target.OU,OS=target.OS,Status="Queued"}};return wire;}

 internal static string SharedRegistration060(string hash,RetentionSettings retention)=>"$ErrorActionPreference='Stop';$root=Join-Path $env:ProgramData 'DomainConsoleCSharp';$exe=Join-Path (Join-Path (Join-Path $root 'Agent') "+PowerShellBridge.Literal(hash)+") 'DomainConsole.Agent.exe';if((Get-FileHash $exe -Algorithm SHA256).Hash.ToLowerInvariant() -ne "+PowerShellBridge.Literal(hash)+"){throw 'Контрольная сумма исполнителя не совпадает'};if(!(Test-Path (Join-Path $root 'retention.json'))){[IO.File]::WriteAllText((Join-Path $root 'retention.json'),"+PowerShellBridge.Literal(JsonSerializer.Serialize(retention,Store.Options))+",(New-Object Text.UTF8Encoding($false)))};$shared060=$true;$maintenance=New-ScheduledTaskAction -Execute $exe -Argument 'run \"$(Arg0)\"';$principal=New-ScheduledTaskPrincipal -UserId 'S-1-5-18' -LogonType ServiceAccount -RunLevel Highest;$settings=New-ScheduledTaskSettingsSet -ExecutionTimeLimit ([TimeSpan]::Zero) -MultipleInstances Parallel -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries;"+MaintenanceRegistration47.Script;
 async Task<string> DeployAgent47(TargetRecord target,string agent,string hash,string finish,CancellationToken deployTimeoutToken,bool dispatcherOnly060=false,bool repair060=false){
  using var deployTimeout=CancellationTokenSource.CreateLinkedTokenSource(deployTimeoutToken);
  string setup="$root=Join-Path $env:ProgramData 'DomainConsoleCSharp';New-Item $root -ItemType Directory -Force|Out-Null;$acl=New-Object Security.AccessControl.DirectorySecurity;$acl.SetAccessRuleProtection($true,$false);foreach($sid in @('S-1-5-18','S-1-5-32-544')){$acl.AddAccessRule((New-Object Security.AccessControl.FileSystemAccessRule((New-Object Security.Principal.SecurityIdentifier($sid)),'FullControl','ContainerInherit,ObjectInherit','None','Allow')))};Set-Acl $root $acl;$cache=Join-Path (Join-Path $root 'Agent') "+PowerShellBridge.Literal(hash)+";New-Item $cache -ItemType Directory -Force|Out-Null;$exe=Join-Path $cache 'DomainConsole.Agent.exe';if(Test-Path $exe){if((Get-FileHash $exe -Algorithm SHA256).Hash.ToLowerInvariant() -ne "+PowerShellBridge.Literal(hash)+"){throw 'Общий агент повреждён; не заменён во время возможной работы.'}};$exe";
  if(dispatcherOnly060&&!Local(target)){
   // BITS and explicit recovery normally use the existing protected cache in one WinRM call.
   // Provision only on a positive missing-file answer. Never replay a timed-out operation.
   string cached="$root=Join-Path $env:ProgramData 'DomainConsoleCSharp';$cache=Join-Path (Join-Path $root 'Agent') "+PowerShellBridge.Literal(hash)+
     ";$exe=Join-Path $cache 'DomainConsole.Agent.exe';foreach($path060 in @($root,(Join-Path $root 'Agent'),$cache,$exe)){if((Test-Path -LiteralPath $path060) -and ((Get-Item -LiteralPath $path060 -Force).Attributes -band [IO.FileAttributes]::ReparsePoint)){throw 'Ссылка вместо каталога исполнителя'}};"+
     "if(!(Test-Path -LiteralPath $exe -PathType Leaf)){throw 'DC_MISSING060'};"+finish;
   string script=(repair060?"# DC-MANUAL41\n":"")+SessionCode(ConnectionStore.Capture(target))+
    "try{$operation060={ "+cached+" };try{Invoke-Command -Session $s -ScriptBlock $operation060 -ErrorAction Stop}catch{if($_.Exception.Message -ne 'DC_MISSING060'){throw};"+
    "$exe=Invoke-Command $s { "+setup+" } -ErrorAction Stop;$stage=$exe+'.'+[guid]::NewGuid().ToString()+'.tmp';"+
    "Copy-Item "+PowerShellBridge.Literal(agent)+" -Destination $stage -ToSession $s -Force -ErrorAction Stop;"+
    "Invoke-Command $s {param($stage,$exe);try{if(!(Test-Path $exe)){Move-Item $stage $exe -ErrorAction Stop}}finally{Remove-Item $stage -ErrorAction SilentlyContinue}} -ArgumentList $stage,$exe -ErrorAction Stop;"+
    "Invoke-Command -Session $s -ScriptBlock $operation060 -ErrorAction Stop}}finally{Remove-PSSession $s -ErrorAction SilentlyContinue}";
   return await PowerShellBridge.Execute(script,deployTimeout.Token);
  }
  if(Local(target)){var exe=(await PowerShellBridge.Execute(setup,deployTimeout.Token)).Trim();if(!File.Exists(exe)){var staging=exe+"."+Guid.NewGuid()+".tmp";File.Copy(agent,staging);try{File.Move(staging,exe,false);}catch(IOException){if(!File.Exists(exe))throw;}finally{if(File.Exists(staging))File.Delete(staging);}}return await PowerShellBridge.Execute(finish,deployTimeout.Token);}
  else {var command=SessionCode(ConnectionStore.Capture(target))+"try{$exe=Invoke-Command $s { "+setup+" };$exists=Invoke-Command $s {param($p);Test-Path $p} -ArgumentList $exe;if(!$exists){$stage=$exe+'.'+[Guid]::NewGuid().ToString()+'.tmp';Copy-Item "+PowerShellBridge.Literal(agent)+" -Destination $stage -ToSession $s -Force;Invoke-Command $s {param($stage,$exe);try{if(!(Test-Path $exe)){Move-Item $stage $exe -ErrorAction Stop}}finally{Remove-Item $stage -ErrorAction SilentlyContinue}} -ArgumentList $stage,$exe};try{Invoke-Command $s { "+finish+" }}catch{if($_.Exception.Message -match 'DC_ADMISSION38\\||DC_CONTROL_BUSY37\\||DC_PREPARE062\\|'){throw};throw ('DC_SUBMISSION_UNKNOWN|'+$_.Exception.Message)}}finally{Remove-PSSession $s -ErrorAction SilentlyContinue}";return await PowerShellBridge.Execute(command,deployTimeout.Token);}
 }
 public async Task Deploy(TargetRecord target,RemoteJob job){
  using var manual56=job.Manual56||target.Priority234?PollingControl43.Manual56(job.Immediate234||target.Priority234?"now-"+job.Id:job.IndependentControl?"control":"manual"):null;
  ConnectionStore.EnsureCurrent54(target);
  using var deployTimeout=new CancellationTokenSource(Limits234.Seconds("send"));target=ConnectionStore.Capture(target);StampConsole37(job);job=ClientJob(target,job);
  job.SearchRetries237=Limits234.Get("wuaRetries");job.SearchWait237=new[]{Limits234.Get("wuaFirst"),Limits234.Get("wuaSecond"),Limits234.Get("wuaLater")};
  job.WaitBudgetSeconds52=Limits234.Get("admission");job.InstallerSeconds234=Limits234.Get("installer");
  job.AbortSeconds234=Limits234.Get("abort"); job.RecheckSeconds234=Limits234.Get("recheck");
  job.TransferHours234=Limits234.Get("transfer");job.PackageMinutes234=Limits234.Get("native");
  job.EffectMinutes234=Limits234.Get("effect");job.SampleSeconds234=Limits234.Get("sample");
  if(!Guid.TryParse(job.Id,out _))throw new ArgumentException("Некорректный ID задания.");if(Local(target))RequireLocalAdmin();
  var agent=Path.Combine(AppContext.BaseDirectory,"Agent","DomainConsole.Agent.exe");if(!File.Exists(agent))throw new FileNotFoundException("Отсутствует Agent/DomainConsole.Agent.exe.");
  var hash=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(agent))).ToLowerInvariant();
  var retention=Store.Read("retention.json",new RetentionSettings());
  string finish="$ErrorActionPreference='Stop';try{"+SharedRegistration060(hash,retention)+"\n}catch{throw ('DC_PREPARE062|'+$_.Exception.Message)};$path=Join-Path $root "+PowerShellBridge.Literal(job.Id)+";New-Item $path -ItemType Directory -Force|Out-Null;$delivery=[IO.File]::Open((Join-Path $path 'delivery.lock'),'OpenOrCreate','ReadWrite','None');try{if((Test-Path (Join-Path $path 'submitted.flag')) -and !(Test-Path (Join-Path $path 'status.json'))){throw 'Запуск ранее запрошен. Требуется проверка результата'};if(!(Test-Path (Join-Path $path 'submitted.flag')) -and !(Test-Path (Join-Path $path 'status.json'))){[IO.File]::WriteAllText((Join-Path $path 'job.json'),"+PowerShellBridge.Literal(JsonSerializer.Serialize(job,Store.Options))+",(New-Object Text.UTF8Encoding($false)));$admissionFile=Join-Path $path 'admission38.json';Remove-Item -LiteralPath $admissionFile -Force -ErrorAction SilentlyContinue;$null=& $exe reserve38 $path 2>&1;if($LASTEXITCODE -ne 0 -or !(Test-Path -LiteralPath $admissionFile)){throw 'DC_ADMISSION38|MISSING'};$admission=Get-Content -LiteralPath $admissionFile -Raw -Encoding UTF8|ConvertFrom-Json -ErrorAction Stop;if(!$admission.Allowed){throw ('DC_ADMISSION38|'+[Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes((Get-Content -LiteralPath $admissionFile -Raw -Encoding UTF8))))};$registered=$false;$requested062=$false;$phase239='Регистрация задачи';try{New-Item (Join-Path $path 'shared060.flag') -ItemType File -Force|Out-Null;$service060=New-Object -ComObject Schedule.Service;$service060.Connect();$runner060=$service060.GetFolder('\\').GetTask('DomainConsoleCSharp-Maintenance');$owner062=[string]$runner060.Definition.Principal.UserId;if($owner062 -ne 'S-1-5-18'){$owner062=([Security.Principal.NTAccount]::new($owner062)).Translate([Security.Principal.SecurityIdentifier]).Value};if($owner062 -ne 'S-1-5-18' -or !$runner060.Enabled -or $runner060.Definition.Actions.Count -ne 1 -or $runner060.Definition.Actions.Item(1).Path -ne $exe -or $runner060.Definition.Actions.Item(1).Arguments -ne 'run \"$(Arg0)\"'){throw 'Действие SYSTEM изменилось'};$phase239='Запрос запуска';New-Item (Join-Path $path 'submitted.flag') -ItemType File -Force|Out-Null;$requested062=$true;$null=$runner060.Run([string]$path);$registered=$true}catch{$cause=$_;if($requested062){throw ('DC_SUBMISSION_UNKNOWN|'+$cause.Exception.Message)};if(!$registered -and !(Test-Path (Join-Path $path 'status.json'))){$stamp=[datetime]::UtcNow.ToString('o');@{Id=(Split-Path $path -Leaf);Status='Failed';Stage='Регистрация прервана';Updated=$stamp;Ended=$stamp;Error=('Регистрация прервана до запуска. '+$cause.Exception.Message);Results=@()}|ConvertTo-Json -Compress|Set-Content (Join-Path $path 'status.json') -Encoding UTF8;$null=& $exe release37 $path};throw ('DC_PREPARE062|'+$phase239+' · '+$cause.Exception.Message)}}}finally{$delivery.Dispose()}";
  await DeployAgent47(target,agent,hash,finish,deployTimeout.Token);
 }
 public async Task<PollResult> Poll(TargetRecord target,string id,bool includeOutput=true){using var read43=PollingControl43.Read();using var pollTimeout=new CancellationTokenSource();if(!Guid.TryParse(id,out _))throw new ArgumentException("Некорректный ID задания.");string prefix="$dcJobId34="+PowerShellBridge.Literal(id)+";$includeOutput34="+(includeOutput?"$true":"$false")+";$p=Join-Path (Join-Path $env:ProgramData 'DomainConsoleCSharp') $dcJobId34;";var sample=new Sample255(TransportBudget41.Key(target)+"-job","Чтение результата задания"){ReadDeadline=pollTimeout};
  using var timing=sample.Attach();
  try{
   var json=await PowerShellBridge.Execute(InvokeRead060(target,prefix+PollScript34),pollTimeout.Token);
   sample.Stage="Разбор результата";
   var result=ParseData34<PollResult>(json,"результат задания");
   sample.Finish("Получен результат");return result;
  }catch(Exception ex) when(ex is TimeoutException or OperationCanceledException){
   if(!sample.WasSent&&!PollingControl43.Cancelled)throw new PollWait42("NotSent","Очередь чтения · запрос не отправлен",Math.Max(1,Limits234.Get("busy")));
   var cause=sample.CancelCause??(PollingControl43.Cancelled?"Опрос выключен":pollTimeout.IsCancellationRequested?"Истёк срок чтения "+Limits234.Get("read")+" с":"Источник отмены не установлен");
   var reason=sample.Finish(cause);
   if(PollingControl43.Cancelled)throw new OperationCanceledException(reason,ex,PollingControl43.Token);
   throw new TimeoutException(reason+" · "+ex.Message,ex);
  }catch(Exception ex) when(ex.Message.Contains("DC_DATA_ERROR",StringComparison.OrdinalIgnoreCase)||ex.Message.Contains("недопустимый примитив",StringComparison.OrdinalIgnoreCase)){throw new RemoteDataException("Чтение результата: "+ex.Message,ex);}}
 public async Task<CancellationReply> Cancel(TargetRecord target,string id,string mode="after"){
  if(!Guid.TryParse(id,out var jobId))throw new ArgumentException("Некорректное задание.");if(mode is not ("after" or "now" or "force" or "executor" or "download"))throw new ArgumentException("Некорректный режим остановки.");
  using var manual56=PollingControl43.Manual56("stop195-"+jobId.ToString("N"));using var stopTimeout=new CancellationTokenSource(Limits234.Seconds("stopTime"));
  target=ConnectionStore.Capture(target);string json;try{json=await PowerShellBridge.Execute(Invoke(target,GuardJobControl56(id,"$confirmStop259=$true;$confirmMs259="+Math.Clamp((long)Limits234.Get("stopTime")*1000-5000,500,25000)+";"+CancellationScript(id,mode))),stopTimeout.Token);}catch(Exception ex){throw new InvalidOperationException("Остановка не подтверждена. Адрес управления: "+(ConnectionStore.Address(target).Length>0?ConnectionStore.Address(target):target.Host)+". "+ex.Message,ex);}return JsonSerializer.Deserialize<CancellationReply>(json,Store.Options)??throw new Exception("Ответ отмены не получен");
 }
 public static string CancellationScript(string id,string mode)=>"$id="+PowerShellBridge.Literal(id)+";$mode="+PowerShellBridge.Literal(mode)+";$stopGrace238="+Limits234.Get("stopGrace")+";"+CancelScript;
 public const string CancelScript=DomainConsole.Shared.Readiness231.SidScript+"""
if(!(Get-Variable stopGrace238 -ErrorAction SilentlyContinue)){$stopGrace238=120}
function Dc-Reply($message,$status=''){@{Message=$message;Status=$status}|ConvertTo-Json -Compress}
$p=Join-Path (Join-Path $env:ProgramData 'DomainConsoleCSharp') $id
$name='DomainConsoleCSharp-'+$id
$task=Get-ScheduledTask -TaskName $name -ErrorAction SilentlyContinue
$owned=@(Get-CimInstance Win32_Process -Filter "Name='DomainConsole.Agent.exe'" -ErrorAction Stop|Where-Object {$_.CommandLine -and $_.CommandLine.IndexOf($p,[StringComparison]::OrdinalIgnoreCase) -ge 0})
$statePath=Join-Path $p 'status.json'
$state=$null
if(Test-Path $statePath){$state=Read-DcText061 $statePath|ConvertFrom-Json}
 if($state -and $state.Id -and [string]$state.Id -ne $id){throw 'ID состояния не совпал; остановка не выполнялась.'}
if($state -and $state.Ended -and !$owned.Count -and $state.DiagnosticStatus -notin @('Pending','Running','LegacyRunning')){Dc-Reply 'Задание уже завершено' ([string]$state.Status);return}
if(!$owned.Count -and (!$task -or $task.State -ne 'Running')){
  if(!$state -and !$task -and !(Test-Path -LiteralPath (Join-Path $p 'job.json'))){
   Dc-Reply 'Задание ещё не найдено на клиенте; отмена пока не подтверждена.' 'NotSubmitted';return
  }
  if(Test-Path -LiteralPath (Join-Path $p 'job.json')){
   New-Item -Path (Join-Path $p 'cancel.flag') -ItemType File -Force -ErrorAction Stop|Out-Null
  }
 if($task){Disable-ScheduledTask -InputObject $task -ErrorAction Stop|Out-Null}
 $check=Get-ScheduledTask -TaskName $name -ErrorAction SilentlyContinue
 $again=@(Get-CimInstance Win32_Process -Filter "Name='DomainConsole.Agent.exe'" -ErrorAction Stop|Where-Object {$_.CommandLine -and $_.CommandLine.IndexOf($p,[StringComparison]::OrdinalIgnoreCase) -ge 0})
 if(($check -and $check.State -eq 'Running') -or $again.Count){throw 'Исполнитель появился во время проверки. Состояние не изменено; повторите запрос остановки.'}

 $closed=@{Id=$id;Status='Cancelled';Stage='Отмена неработающего задания';Ended=[DateTime]::UtcNow.ToString('o');Updated=[DateTime]::UtcNow.ToString('o');DiagnosticStatus='NotRequested';Error='';Results=@()}
 if($state){foreach($key in @($closed.Keys|Where-Object {$_ -ne 'Results' -and $_ -ne 'Error'})){$state|Add-Member NoteProperty $key $closed[$key] -Force};$closed=$state}
 if(Test-Path (Join-Path $p 'job.json')){
  $tmp=$statePath+'.'+[guid]::NewGuid()+'.tmp'
  try{
   [IO.File]::WriteAllText($tmp,($closed|ConvertTo-Json -Depth 90),(New-Object Text.UTF8Encoding($false)))
   if($state){[IO.File]::Replace($tmp,$statePath,($tmp+'.bak'))}else{[IO.File]::Move($tmp,$statePath)}
  }finally{if(Test-Path $tmp){Remove-Item $tmp -Force}}
 }
 if($task){Unregister-ScheduledTask -TaskName $name -Confirm:$false -ErrorAction Stop}
 Dc-Reply 'Неработающее задание отменено. История сохранена; автоматический повтор не запускается.' 'Cancelled';return
}
if(!$state){
 if(!(Test-Path $p)){throw 'Исполнение ещё проверяется; каталог отсутствует. Задание не помечено отменённым.'}
  New-Item (Join-Path $p 'cancel.flag') -ItemType File -Force -ErrorAction Stop|Out-Null
  if($mode -ne 'after'){New-Item (Join-Path $p 'stop-now.flag') -ItemType File -Force -ErrorAction Stop|Out-Null}
 Dc-Reply 'Файл состояния отсутствует, но исполнитель или задача ещё работает. Запрос отмены записан; завершение пока не подтверждено.';return
}
# Ordinary cancellation gets one bounded grace interval in this same session.
$shared060=$false
if($confirmStop259 -and $mode -eq 'now' -and !$state.Ended -and $state.SupportsImmediateStop -and
   $state.HasUpdateSteps -and $state.Step -ge 1 -and $owned.Count -eq 1 -and $owned[0].ProcessId -eq $state.ExecutorPid37 -and
   $state.Id -eq $id -and $confirmMs259 -ge 10000){
 $scan060=Get-Content -LiteralPath (Join-Path $p 'job.json') -Raw -Encoding UTF8 -ErrorAction Stop|ConvertFrom-Json
 if($scan060.Id -eq $id -and !$scan060.AutoInstall54 -and !$scan060.MicrosoftSource -and
    $state.Step -le @($scan060.Steps).Count -and $scan060.Steps[$state.Step-1].Kind -eq 'UpdateScan' -and
    !$state.ServiceRecoveryError47 -and $state.RestoreStatus -notin @('Pending','InterventionRequired') -and
    $state.Stage -notlike 'Установка*' -and $state.WaitPhase207 -notin @(2,'Install')){
  $flag060=Join-Path $p 'stop-now.flag'
  if(!(Test-Path -LiteralPath $flag060)){New-Item $flag060 -ItemType File -ErrorAction Stop|Out-Null}
  $scanProcess060=Get-Process -Id $state.ExecutorPid37 -ErrorAction SilentlyContinue
  if(!$scanProcess060 -or ($scanProcess060.StartTime.ToUniversalTime().Ticks -eq ([datetimeoffset]$state.ExecutorStarted37).UtcTicks -and $scanProcess060.WaitForExit(6000))){
   $ended060=Read-DcText061 $statePath|ConvertFrom-Json
   if($ended060.Id -eq $id -and $ended060.Ended){Dc-Reply 'Исполнитель завершил работу.' ([string]$ended060.Status);return}
   Dc-Reply 'Исполнитель вышел без подтверждённого итога.' 'Pending';return
  }
  $mode='executor';$stopGrace238=5
 }
}
if($mode -eq 'download'){
 if(!$state.SupportsImmediateStop -or !$state.SupportsWuaCancel -or !$state.HasUpdateSteps -or !$state.Stage -or !$state.Stage.StartsWith('Скачивание ·',[StringComparison]::Ordinal) -or $state.RestoreStatus -eq 'Pending'){
  throw 'Скачивание не подтверждено по текущему состоянию. Обновите результат задания.'
 }
 $stopFlag=Join-Path $p 'stop-now.flag'
 if(!(Test-Path -LiteralPath $stopFlag)){New-Item -Path $stopFlag -ItemType File -Force -ErrorAction Stop|Out-Null}
 $deadline=[DateTime]::UtcNow.AddSeconds(10)
 while($true){
  try{$state=Read-DcText061 $statePath|ConvertFrom-Json -ErrorAction Stop}
  catch{if([DateTime]::UtcNow -ge $deadline){throw 'Запрос отмены записан; результат нельзя прочитать. Завершение агента не подтверждено.'};Start-Sleep -Milliseconds 500;continue}
  if($state.Ended){Dc-Reply 'Получен итог задания после запроса остановки.' ([string]$state.Status);return}
  if(!$state.Stage -or !$state.Stage.StartsWith('Скачивание ·',[StringComparison]::Ordinal) -or $state.RestoreStatus -eq 'Pending'){Dc-Reply 'Запрос отмены передан. Этап скачивания уже сменился; ожидается итог текущего этапа.';return}
  if([DateTime]::UtcNow -ge $deadline){break}
  Start-Sleep -Milliseconds 500
 }
}
if($mode -in @('executor','download')){
 $job=Get-Content -LiteralPath (Join-Path $p 'job.json') -Raw -Encoding UTF8 -ErrorAction Stop|ConvertFrom-Json
 if($job.Id -ne $id -or $state.Id -ne $id){throw 'Неверный ID исполнителя'}
 if(!$state.HasUpdateSteps -or $state.Step -lt 1 -or $state.Step -gt @($job.Steps).Count -or $job.Steps[$state.Step-1].Kind -notin @('Updates','UpdateScan') -or $state.RestoreStatus -eq 'Pending'){throw 'Принудительное завершение здесь разрешено только собственному исполнителю поиска/обновлений вне восстановления политик. Для команды используйте её отдельную остановку.'}

 $stopFile=Join-Path $p 'stop-now.flag'
 if(!(Test-Path $stopFile)){$stopFile=Join-Path $p 'cancel.flag'}
 if($mode -eq 'executor' -and (!(Test-Path $stopFile) -or ([DateTime]::UtcNow-(Get-Item $stopFile).CreationTimeUtc).TotalSeconds -lt $stopGrace238)){throw ('Сначала запросите штатную отмену. Срок для выхода исполнителя, с — '+$stopGrace238)}
 if(!$task -and (Test-Path -LiteralPath (Join-Path $p 'shared060.flag'))){
  $task=Get-ScheduledTask -TaskPath '\' -TaskName 'DomainConsoleCSharp-Maintenance' -ErrorAction Stop
  $shared060=$true
  if(!(Test-DcSystem061 $task.Principal.UserId)){throw 'Общая задача не принадлежит SYSTEM.'}
  if($task.Actions[0].Arguments -ne 'run "$(Arg0)"'){throw 'Неверное действие общей задачи.'}
  if($owned.Count -ne 1){throw 'Неоднозначный процесс общего исполнителя.'}
  $exe060=[regex]::Escape([string]$task.Actions[0].Execute)
  $dir060=[regex]::Escape($p)
  if($owned[0].CommandLine -notmatch ('^\s*(?:"'+$exe060+'"|'+$exe060+')\s+run\s+(?:"'+$dir060+'"|'+$dir060+')\s*$')){throw 'Командная строка общего исполнителя не совпала.'}
 }
 if(!$task -or @($task.Actions).Count -ne 1 -or !$state.ExecutorPid37 -or !$state.ExecutorStarted37){throw 'Не получены точные сведения о задаче, PID и времени запуска; принудительное завершение запрещено.'}
 if(!$shared060 -and $task.Actions[0].Arguments -ne ('run "'+$p+'"')){throw 'Назначение задачи не совпало; завершение запрещено.'}
 $candidate=@($owned|Where-Object {$_.ProcessId -eq $state.ExecutorPid37 -and $_.ExecutablePath -eq $task.Actions[0].Execute})
 if($candidate.Count -ne 1){throw 'Принадлежность процесса заданию не подтверждена.'}
 $process=Get-Process -Id $state.ExecutorPid37 -ErrorAction Stop
 $null=$process.Handle
 if($process.StartTime.ToUniversalTime().Ticks -ne ([datetimeoffset]$state.ExecutorStarted37).UtcTicks){throw 'PID уже принадлежит другому запуску; завершение запрещено.'}
 if($mode -eq 'executor'){
  $latest=Read-DcText061 $statePath|ConvertFrom-Json -ErrorAction Stop
  if(($latest.Ended -and $latest.Status -notin @('Failed','InterventionRequired','CompletedWithErrors')) -or
     $latest.ServiceRecoveryError47 -or $latest.RebootRequired -or $latest.WaitPhase207 -in @(2,'Install') -or
     $latest.Ended -ne $state.Ended -or $latest.Status -ne $state.Status -or $latest.Id -ne $id -or $latest.Step -ne $state.Step -or $latest.Stage -ne $state.Stage -or $latest.Stage -like 'Установка*' -or
     $latest.ExecutorPid37 -ne $state.ExecutorPid37 -or $latest.ExecutorStarted37 -ne $state.ExecutorStarted37 -or
     $latest.RestoreStatus -in @('Pending','InterventionRequired') -or $latest.DiagnosticStatus -in @('Pending','Running')){
   Dc-Reply 'Этап изменился или защищён. Прочитайте актуальный результат.';return
  }
  $state=$latest
 }
 if($mode -eq 'download'){
  $latest=Read-DcText061 $statePath|ConvertFrom-Json -ErrorAction Stop
  if($latest.Ended){Dc-Reply 'Получен итог задания после запроса остановки.' ([string]$latest.Status);return}
  if($latest.Step -ne $state.Step -or $latest.ExecutorPid37 -ne $state.ExecutorPid37 -or $latest.ExecutorStarted37 -ne $state.ExecutorStarted37 -or !$latest.Stage -or !$latest.Stage.StartsWith('Скачивание ·',[StringComparison]::Ordinal) -or $latest.RestoreStatus -eq 'Pending'){Dc-Reply 'Запрос отмены передан. Состояние изменилось, завершение агента пропущено.';return}
  $state=$latest
 }
 if(!$shared060){Disable-ScheduledTask -InputObject $task -ErrorAction Stop|Out-Null}
 try{
  $verify=Read-DcText061 $statePath|ConvertFrom-Json -ErrorAction Stop
  if($verify.Id -ne $id -or $verify.Status -ne $state.Status -or $verify.Ended -ne $state.Ended -or
     $verify.Step -ne $state.Step -or $verify.Stage -ne $state.Stage -or $verify.WaitPhase207 -in @(2,'Install') -or
     $verify.DiagnosticStatus -in @('Pending','Running','LegacyRunning') -or $verify.ServiceRecoveryError47 -or
     $verify.RestoreStatus -in @('Pending','InterventionRequired') -or $verify.RebootRequired -or
     $verify.ExecutorPid37 -ne $state.ExecutorPid37 -or $verify.ExecutorStarted37 -ne $state.ExecutorStarted37){
   throw 'Состояние изменилось во время запроса. Завершение отменено.'
  }
  $process.Kill()
 }catch{
  if(!$process.HasExited){if(!$shared060 -and $task.Settings.Enabled){Enable-ScheduledTask -InputObject $task|Out-Null};throw}
  $finished=Read-DcText061 $statePath|ConvertFrom-Json -ErrorAction Stop
  if($finished.Ended){Dc-Reply 'Исполнитель завершился после запроса остановки.' ([string]$finished.Status);return}
  throw 'Исполнитель завершился; итог операции не записан.'
 }
 if(!$process.WaitForExit(5000)){throw 'Завершение агента не подтверждено.'}
 $final=Read-DcText061 $statePath|ConvertFrom-Json
 if($final.Ended -and !$state.Ended){Dc-Reply 'Исполнитель самостоятельно записал итог.' ([string]$final.Status);return}
 if($final.Id -ne $state.Id -or $final.ExecutorStarted37 -ne $state.ExecutorStarted37){throw 'Сменился исполнитель'}
 $state=$final
 if(!$state.Ended){$state.Status='InterventionRequired';$state.Ended=[DateTime]::UtcNow.ToString('o')}
 $state.Updated=[DateTime]::UtcNow.ToString('o')
 $state|Add-Member NoteProperty StageEnded $state.Ended -Force
 $state|Add-Member NoteProperty Progress $null -Force
 $state|Add-Member NoteProperty ActivityMessage '' -Force
 $state|Add-Member NoteProperty StopStatus 'Forced' -Force
 $state|Add-Member NoteProperty StopMessage 'Исполнитель завершён принудительно. Результат Windows Update неизвестен.' -Force
 if(!$state.Error){$state.Error='Собственный агент завершён принудительно. Исход переданной Windows Update операции не подтверждён; проверьте установщик и результаты перед повтором.'}
 $tmp=$statePath+'.'+[guid]::NewGuid()+'.tmp'
 try{[IO.File]::WriteAllText($tmp,($state|ConvertTo-Json -Depth 90),(New-Object Text.UTF8Encoding($false)));[IO.File]::Replace($tmp,$statePath,($tmp+'.bak'))}finally{if(Test-Path $tmp){Remove-Item $tmp -Force}}
 Dc-Reply $state.Error 'InterventionRequired';return
}
if($mode -eq 'now' -and !$state.SupportsImmediateStop){$mode='after'}
if($mode -ne 'after' -and !$state.SupportsImmediateStop){throw 'Исполнитель поддерживает только остановку после шага. Выберите этот режим.'}
if($mode -eq 'force' -and $state.StopStatus -ne 'ForceRequired'){throw 'Принудительное завершение доступно после неуспешного запроса Ctrl+C'}
$flag=if($mode -eq 'after'){'cancel.flag'}elseif($mode -eq 'now'){'stop-now.flag'}else{'force-stop.flag'}
 if(!(Test-Path (Join-Path $p $flag))){New-Item (Join-Path $p $flag) -ItemType File -ErrorAction Stop|Out-Null}
 if($mode -in @('force','now') -and !(Test-Path -LiteralPath (Join-Path $p 'stop-now.flag'))){New-Item (Join-Path $p 'stop-now.flag') -ItemType File -Force -ErrorAction Stop|Out-Null}
if($confirmStop259 -and $mode -eq 'now' -and $owned.Count -eq 1 -and $state.ExecutorPid37 -eq $owned[0].ProcessId){
 $process=Get-Process -Id $state.ExecutorPid37 -ErrorAction SilentlyContinue
 if(!$process -or ($process.StartTime.ToUniversalTime().ToString('o') -eq $state.ExecutorStarted37 -and $process.WaitForExit($confirmMs259))){
  $done=Read-DcText061 $statePath|ConvertFrom-Json
  if($done.Id -eq $id -and $done.Ended){Dc-Reply 'Исполнитель завершил работу.' ([string]$done.Status);return}
 }
}
Dc-Reply 'Запрос остановки передан; итог появится после завершения исполнителя.'
""";


 public Task<string> AbortReboot(TargetRecord target)=>PowerShellBridge.Execute(Invoke(target,GuardControlScript37("shutdown.exe /a;if($LASTEXITCODE -ne 0){throw ('shutdown exit '+$LASTEXITCODE)};'Перезагрузка отменена.'")));
 static readonly System.Collections.Concurrent.ConcurrentDictionary<string,SemaphoreSlim> logLocks=new(StringComparer.OrdinalIgnoreCase);
 public async Task<string> Logs(TargetRecord target,string id,bool requireFinal=false){var gate=logLocks.GetOrAdd(target.Host+"|"+id,_=>new SemaphoreSlim(1,1));await gate.WaitAsync();try{return await LogsCore(target,id,requireFinal);}finally{gate.Release();}}
 async Task<string> LogsCore(TargetRecord target,string id,bool requireFinal=false){
  if(!Guid.TryParse(id,out _))throw new ArgumentException("Некорректный ID задания.");var destination=Path.Combine(Store.Root,"Logs",target.Host+"_"+id);var local=Path.Combine(Store.Root,"Logs",".staging-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(local);try{
  var body="$p=Join-Path (Join-Path $env:ProgramData 'DomainConsoleCSharp') "+PowerShellBridge.Literal(id)+";if(!(Test-Path $p)){throw 'Журналы удалены по сроку хранения либо задание не найдено. Сохранённый архив ищите в Data/Logs.'};@(Get-ChildItem $p -File -ErrorAction SilentlyContinue|Where-Object {$_.Name -ne 'DomainConsole.Agent.exe' -and $_.Name -ne 'archived.json' -and $_.Extension -ne '.tmp'}|ForEach-Object {@{Name=$_.Name;Hash=(Get-FileHash $_.FullName -Algorithm SHA256).Hash}})|ConvertTo-Json -Compress";
  var manifestJson=await PowerShellBridge.Execute(Invoke(target,body));using var doc=JsonDocument.Parse(manifestJson);var manifest=doc.RootElement.ValueKind==JsonValueKind.Array?doc.RootElement.EnumerateArray().ToList():new List<JsonElement>{doc.RootElement};
  if(Local(target)){RequireLocalAdmin();await PowerShellBridge.Execute("$p=Join-Path (Join-Path $env:ProgramData 'DomainConsoleCSharp') "+PowerShellBridge.Literal(id)+";Get-ChildItem $p -File -ErrorAction SilentlyContinue|Where-Object {$_.Name -ne 'DomainConsole.Agent.exe' -and $_.Name -ne 'archived.json' -and $_.Extension -ne '.tmp'}|Copy-Item -Destination "+PowerShellBridge.Literal(local)+" -Force");}
  else await PowerShellBridge.Execute(SessionCode(ConnectionStore.Capture(target))+"try{$p=Invoke-Command $s {Join-Path (Join-Path $env:ProgramData 'DomainConsoleCSharp') "+PowerShellBridge.Literal(id)+"};$files=Invoke-Command $s {param($p);Get-ChildItem $p -File -ErrorAction SilentlyContinue|Where-Object {$_.Name -ne 'DomainConsole.Agent.exe' -and $_.Name -ne 'archived.json' -and $_.Extension -ne '.tmp'}|Select-Object -ExpandProperty FullName} -ArgumentList $p;foreach($file in $files){Copy-Item $file -Destination "+PowerShellBridge.Literal(local)+" -FromSession $s -Force}}finally{Remove-PSSession $s}");
  foreach(var file in manifest){var name=file.GetProperty("Name").GetString()!;if(Path.GetFileName(name)!=name)throw new Exception("Недопустимое имя файла архива.");var path=Path.Combine(local,name);if(!File.Exists(path)||!Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(path))).Equals(file.GetProperty("Hash").GetString(),StringComparison.OrdinalIgnoreCase))throw new Exception("Журнал изменился при копировании; подтверждение сохранения не отправлено. Повторите скачивание.");}
  var ack=JsonSerializer.Serialize(new Dictionary<string,string>{{"SavedUtc",DateTime.UtcNow.ToString("o")},{"StateHash",Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(Path.Combine(local,"status.json"))))}},Store.Options);Directory.CreateDirectory(destination);foreach(var sourceFile in Directory.GetFiles(local)){var finalPath=Path.Combine(destination,Path.GetFileName(sourceFile));File.Move(sourceFile,finalPath,true);}var confirmed=await PowerShellBridge.Execute(Invoke(target,DomainConsole.Shared.Readiness231.FileScript061+"$p=Join-Path (Join-Path $env:ProgramData 'DomainConsoleCSharp') "+PowerShellBridge.Literal(id)+";$s=Read-DcText061 (Join-Path $p 'status.json')|ConvertFrom-Json;$active=@(Get-CimInstance Win32_Process -Filter \"Name='DomainConsole.Agent.exe'\"|Where-Object {$_.CommandLine -and $_.CommandLine.IndexOf($p,[StringComparison]::OrdinalIgnoreCase) -ge 0});if($s.Status -in @('Completed','CompletedWithErrors','Failed','Cancelled','VerifiedAfterReboot','InterventionRequired') -and $s.Ended -and $s.DiagnosticStatus -notin @('Pending','Running','LegacyRunning') -and $s.RestoreStatus -notin @('Pending','InterventionRequired') -and !$s.RebootRequired -and !$active.Count){[IO.File]::WriteAllText((Join-Path $p 'archived.json'),"+PowerShellBridge.Literal(ack)+",(New-Object Text.UTF8Encoding($false)));'CONFIRMED'}else{'NOT_FINAL'}"));if(requireFinal&&confirmed!="CONFIRMED")throw new Exception("Архив скопирован, но задание ещё активно или ожидает восстановления/перезагрузки. Подтверждение очистки отложено.");return destination;}finally{if(Directory.Exists(local))Directory.Delete(local,true);}
 }
 public async Task<string> SystemLogs(TargetRecord target){if(Local(target))RequireLocalAdmin();var destination=Path.Combine(Store.Root,"Diagnostics",target.Host+"_system_"+DateTime.Now.ToString("yyyyMMdd_HHmmss"));Directory.CreateDirectory(destination);var script="$snapshot=Join-Path $env:TEMP ('DomainConsoleLogs-'+[Guid]::NewGuid());New-Item $snapshot -ItemType Directory|Out-Null;try{foreach($relative in @('Logs\\CBS\\CBS.log','Logs\\DISM\\dism.log')){$source=Join-Path $env:windir $relative;if(!(Test-Path $source)){continue};$sourceStream=New-Object IO.FileStream($source,[IO.FileMode]::Open,[IO.FileAccess]::Read,([IO.FileShare]::ReadWrite -bor [IO.FileShare]::Delete));try{$output=[IO.File]::Create((Join-Path $snapshot ([IO.Path]::GetFileName($source))));try{$remaining=$sourceStream.Length;$buffer=New-Object byte[] 65536;while($remaining -gt 0){$read=$sourceStream.Read($buffer,0,[int][Math]::Min($buffer.Length,$remaining));if($read -le 0){break};$output.Write($buffer,0,$read);$remaining-=$read}}finally{$output.Dispose()}}finally{$sourceStream.Dispose()}};$snapshot}catch{Remove-Item $snapshot -Recurse -Force -ErrorAction SilentlyContinue;throw}";
  if(Local(target)){var snapshot=(await PowerShellBridge.Execute(script)).Trim();try{await PowerShellBridge.Execute("Get-ChildItem -LiteralPath "+PowerShellBridge.Literal(snapshot)+" -File|Copy-Item -Destination "+PowerShellBridge.Literal(destination));}finally{await PowerShellBridge.Execute("Remove-Item -LiteralPath "+PowerShellBridge.Literal(snapshot)+" -Recurse -Force");}}
  else await PowerShellBridge.Execute(SessionCode(ConnectionStore.Capture(target))+"$snapshot=$null;try{$snapshot=Invoke-Command $s { "+script+" };$files=Invoke-Command $s {param($p);Get-ChildItem -LiteralPath $p -File|Select-Object -ExpandProperty FullName} -ArgumentList $snapshot;foreach($file in $files){Copy-Item $file -Destination "+PowerShellBridge.Literal(destination)+" -FromSession $s -Force}}finally{if($snapshot){Invoke-Command $s {param($p);Remove-Item -LiteralPath $p -Recurse -Force} -ArgumentList $snapshot};Remove-PSSession $s}");
  File.WriteAllText(Path.Combine(destination,"snapshot.txt"),"Текущий снимок системных журналов компьютера "+target.Host+"\nПолучен: "+DateTimeOffset.Now.ToString("o")+"\nЭто системные журналы, не доказательство результата отдельного задания.");return destination;}
 public static string DiagnosticsScript(string id,int minutes)=>DomainConsole.Shared.Readiness231.FileScript061+"$id="+PowerShellBridge.Literal(id)+";$minutes="+minutes+";"+"$now=[DateTime]::UtcNow;$state=$null;$jobPath=$null;'Снимок (UTC): '+$now.ToString('o');\nif($id){$jobPath=Join-Path (Join-Path $env:ProgramData 'DomainConsoleCSharp') $id;if(Test-Path ($jobPath+'\\status.json')){$state=Read-DcText061 ($jobPath+'\\status.json')|ConvertFrom-Json}}\n$since=$now.AddHours(-1);if($state -and $state.Started){$since=([DateTime]::Parse($state.Started)).ToUniversalTime().AddMinutes(-$minutes)}\n'Интервал (UTC): '+$since.ToString('o')+' — '+$now.ToString('o');'Журналы системные, совпадение по времени не доказывает связь записи с заданием.';\n$processes=@(Get-Process dism,sfc,TiWorker,TrustedInstaller -ErrorAction SilentlyContinue);'Процессы: CPU — накопленные секунды, сравните два снимка';if(!$processes.Count){'DISM/SFC/TiWorker/TrustedInstaller сейчас не найдены.'};$processes|Select-Object Name,Id,CPU,StartTime|Format-Table -AutoSize|Out-String;\n'Задание: '+$id;if($state){'Статус: '+$state.Status+'; этап: '+$state.Stage;'Обновлён (UTC): '+$state.Updated+'; завершён (UTC): '+$state.Ended;'Ошибка: '+$state.Error;'Диагностика: '+$state.DiagnosticStatus+'; '+$state.DiagnosticError;$state.Results|Select-Object Name,ExitCode,Error,Ended|Format-Table -Wrap|Out-String}\n'События Windows Update в выбранном интервале:';Get-WinEvent -FilterHashtable @{LogName='Microsoft-Windows-WindowsUpdateClient/Operational';StartTime=$since.ToLocalTime();EndTime=$now.ToLocalTime()} -MaxEvents 30 -ErrorAction SilentlyContinue|Select-Object TimeCreated,Id,LevelDisplayName,Message|Format-List|Out-String;\n$logs=@((Join-Path $env:windir 'Logs\\DISM\\dism.log'),(Join-Path $env:windir 'Logs\\DISM\\dism.log.bak'),(Join-Path $env:windir 'Logs\\CBS\\CBS.log'));$logs+=@(Get-ChildItem (Join-Path $env:windir 'Logs\\CBS') -Filter 'CbsPersist_*.log' -ErrorAction SilentlyContinue|Where-Object {$_.LastWriteTimeUtc -ge $since}|Sort-Object LastWriteTimeUtc -Descending|Select-Object -First 3 -ExpandProperty FullName);if($jobPath){$logs+=@(Get-ChildItem $jobPath -Filter '*.WindowsUpdate.log' -ErrorAction SilentlyContinue|Select-Object -ExpandProperty FullName)}\nforeach($log in $logs){if(!(Test-Path $log)){continue};$file=Get-Item $log;'--- '+$log+' ---';'Изменён (UTC): '+$file.LastWriteTimeUtc.ToString('o')+'; размер: '+$file.Length+'; возраст: '+[math]::Round(($now-$file.LastWriteTimeUtc).TotalMinutes,1)+' мин';$rows=New-Object 'System.Collections.Generic.Queue[string]';$selected=$false;$dropped=0;\ntry{Get-Content $log -ReadCount 1000|ForEach-Object {foreach($line in $_){if($line -match '^(\\d{4}[-/.]\\d{2}[-/.]\\d{2})[ T](\\d{2}:\\d{2}:\\d{2})'){$stamp=[DateTime]::MinValue;$date=$matches[1].Replace('/','-').Replace('.','-')+' '+$matches[2];if([DateTime]::TryParseExact($date,'yyyy-MM-dd HH:mm:ss',[Globalization.CultureInfo]::InvariantCulture,[Globalization.DateTimeStyles]::None,[ref]$stamp)){$utc=$stamp.ToUniversalTime();$selected=$utc -ge $since -and $utc -le $now}};if($selected){$rows.Enqueue([string]$line);if($rows.Count -gt 6000){$null=$rows.Dequeue();$dropped++}}}}}catch{'Ошибка чтения: '+$_.Exception.Message};if($dropped){'Ограничение размера: опущено ранних строк '+$dropped+'. Полный журнал доступен на целевом ПК.'};if(!$rows.Count){'В выбранном интервале записей нет. Старые записи не подставлены вместо актуальных.'}else{'Ошибки и предупреждения с контекстом:';$array=$rows.ToArray();$indices=New-Object 'System.Collections.Generic.SortedSet[int]';for($i=0;$i -lt $array.Length;$i++){if($array[$i] -match '(?i)\\berror\\b|\\bfailed\\b|\\bfailure\\b|\\btimeout\\b|0x8[0-9a-f]{7}|ошиб|сбой'){for($j=[math]::Max(0,$i-2);$j -le [math]::Min($array.Length-1,$i+2);$j++){$null=$indices.Add($j)}}};if(!$indices.Count){'Явных ошибок не найдено; это не подтверждает успешность задания.'}else{$previous=-2;$shown=0;foreach($index in $indices){if($shown -ge 120){'… Вывод ограничен 120 строками контекста; полный журнал доступен для скачивания.';break};$shown++;if($index -gt $previous+1){'…'};$array[$index];$previous=$index}};'Полные записи интервала в окно не выводятся. При необходимости скачайте исходный журнал.'}}\n'Архивы CBS CAB не распаковывались. Полные исходные журналы не изменены.';";
 public async Task<string> ServicingDiagnostics(TargetRecord target,string id,int minutes=15){using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(90));return await PowerShellBridge.Execute(Invoke(target,DiagnosticsScript(id,minutes)),timeout.Token);}

 public async Task<string> Wsus(string host,int port,bool ssl,string computer){using var read43=PollingControl43.Read();using var timeout=new CancellationTokenSource(Limits234.Seconds("wsusRead"));return await PowerShellBridge.Execute("# DC-REPORT252\n"+Invoke(host,
  RequiredUpdatesScript31+"[void][Reflection.Assembly]::LoadWithPartialName('Microsoft.UpdateServices.Administration');$s=[Microsoft.UpdateServices.Administration.AdminProxy]::GetUpdateServer($env:COMPUTERNAME,"+(ssl?"$true":"$false")+","+port+");$scope=New-Object Microsoft.UpdateServices.Administration.ComputerTargetScope;$scope.NameIncludes="+PowerShellBridge.Literal(computer.Split('.')[0])+";$targets=@($s.GetComputerTargets($scope)|Where-Object {$_.FullDomainName -eq "+PowerShellBridge.Literal(computer)+" -or $_.FullDomainName.Split('.')[0] -eq "+PowerShellBridge.Literal(computer.Split('.')[0])+"});if(!$targets.Count){throw 'Компьютер не найден в WSUS'};if($targets.Count -ne 1){throw 'Найдено несколько клиентов; уточните полное доменное имя'};$t=$targets[0];$summary=$t.GetUpdateInstallationSummary();$need31=Read-RequiredUpdates31 $t;$failed=@();$detailError='';if($need31.ApprovedFailedCount -gt 0){try{$updateScope=New-Object Microsoft.UpdateServices.Administration.UpdateScope;$updateScope.IncludedInstallationStates=[Microsoft.UpdateServices.Administration.UpdateInstallationStates]::Failed;foreach($info in @($t.GetUpdateInstallationInfoPerUpdate($updateScope)|Where-Object {$_.UpdateInstallationState -eq 'Failed' -and [string]$_.UpdateApprovalAction -eq 'Install'}|Select-Object -First 20)){$update=$info.GetUpdate();$failed+=@{Id=[string]$info.UpdateId;Title=$update.Title;Revision=[int]$update.Id.RevisionNumber;KB=($update.KnowledgebaseArticles -join ',')}}}catch{$detailError=$_.Exception.Message}};@{ComputerTargetId209=[string]$t.Id;RequiredUpdates=@($need31.RequiredUpdates);RequiredListComplete=$need31.RequiredListComplete;RequiredListError=$need31.RequiredListError;NeededCount=$need31.NeededCount;ApprovedUnknownCount=$need31.ApprovedUnknownCount;ApprovedDownloadedCount=$need31.ApprovedDownloadedCount;ApprovedFailedCount=$need31.ApprovedFailedCount;RequiredComplete=$need31.RequiredComplete;RequiredError=$need31.RequiredError;FailedUpdates=@($failed);FailureDetailsError=$detailError;FullDomainName=$t.FullDomainName;LastReportedUtc=$t.LastReportedStatusTime.ToUniversalTime().ToString('o');LastSyncUtc=$t.LastSyncTime.ToUniversalTime().ToString('o');LastSyncResult=[string]$t.LastSyncResult;UnknownCount=$summary.UnknownCount;NotApplicableCount=$summary.NotApplicableCount;NotInstalledCount=$summary.NotInstalledCount;DownloadedCount=$summary.DownloadedCount;InstalledCount=$summary.InstalledCount;InstalledPendingRebootCount=$summary.InstalledPendingRebootCount;FailedCount=$need31.ApprovedFailedCount}|ConvertTo-Json -Depth 6 -Compress"),timeout.Token);}
}
public static class DirectoryReader {
 public static bool IsDisabled(string flags)=>long.TryParse(flags,out var value)&&(value&2)!=0;
 public static string AdDate(object? value){try{return value!=null&&Convert.ToInt64(value)>0?DateTime.FromFileTimeUtc(Convert.ToInt64(value)).ToString("o"):"";}catch{return "";}}
 public static List<TargetRecord> Read(){
  using var root=new DirectoryEntry("LDAP://RootDSE");var naming=(string?)root.Properties["defaultNamingContext"].Value??throw new Exception("Домен недоступен.");
  using var entry=new DirectoryEntry("LDAP://"+naming);using var search=new DirectorySearcher(entry){Filter="(objectCategory=computer)",PageSize=500,ClientTimeout=TimeSpan.FromSeconds(15),ServerTimeLimit=TimeSpan.FromSeconds(15)};
  search.PropertiesToLoad.AddRange(new[]{"name","dnshostname","distinguishedname","operatingsystem","objectguid","lastlogontimestamp","useraccountcontrol"});using var results=search.FindAll();var list=new List<TargetRecord>();
  foreach(SearchResult r in results){string Get(string n)=>r.Properties[n].Count>0?r.Properties[n][0]?.ToString()??"":"";var name=Get("name");list.Add(new(){AdDisabled=IsDisabled(Get("useraccountcontrol")),Name=name,Host=string.IsNullOrEmpty(Get("dnshostname"))?name:Get("dnshostname"),OU=Regex.Replace(Get("distinguishedname"),@"^CN=(?:\\.|[^,])+,",""),OS=Get("operatingsystem"),Status="Не проверен",DirectoryId=r.Properties["objectguid"].Count>0?new Guid((byte[])r.Properties["objectguid"][0]).ToString():"",AdLastLogonUtc=AdDate(r.Properties["lastlogontimestamp"].Count>0?r.Properties["lastlogontimestamp"][0]:null),AdCollectedUtc=DateTime.UtcNow.ToString("o")});}return list.OrderBy(x=>x.Name).ToList();
 }
}


