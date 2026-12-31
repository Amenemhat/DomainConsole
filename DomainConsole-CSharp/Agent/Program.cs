using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using System.Web.Script.Serialization;
using Microsoft.Win32;
using System.ServiceProcess;
using DomainConsole.Shared;
namespace DomainConsole.Agent {
 public class RegistrySnapshot {public string Key {get;set;}public string Name {get;set;}public bool Exists {get;set;}public int Value {get;set;}}
 internal static partial class Program {
  static readonly JavaScriptSerializer Json=new JavaScriptSerializer{MaxJsonLength=int.MaxValue,RecursionLimit=100};
  static readonly object Gate=new object();static string Folder;static RemoteState State;static RemoteJob Job;
  static string FilePath(string name)=>Path.Combine(Folder,name);
  static string Quote(string s){
   var result=new StringBuilder("\"");int slashes=0;
   foreach(char c in s){if(c=='\\'){slashes++;continue;}if(c=='\"'){result.Append('\\',slashes*2+1);result.Append(c);}else{result.Append('\\',slashes);result.Append(c);}slashes=0;}
   result.Append('\\',slashes*2);result.Append('\"');return result.ToString();
  }
  static bool statusWritePending;static DateTime nextStatusWrite;
  static void WriteJson(string name,object value){lock(Gate){var path=FilePath(name);var staging=path+"."+Guid.NewGuid().ToString("N")+".tmp";try{File.WriteAllText(staging,Json.Serialize(value),new UTF8Encoding(true));for(int attempt=0;;attempt++){try{if(File.Exists(path))File.Replace(staging,path,null);else File.Move(staging,path);return;}catch(IOException){if(attempt>=4)throw;Thread.Sleep(50*(attempt+1));}}}finally{if(File.Exists(staging))try{File.Delete(staging);}catch(IOException){}}}}
  static DateTime lastWrite259;
  static string lastKey259="";
  static void Pulse259(){
   lock(Gate){
    string key=State.Id+"|"+State.Stage+"|"+State.Status+"|"+State.StopStatus+"|"+State.Progress+"|"+State.Error;
    if(lastKey259==key&&!statusWritePending&&DateTime.UtcNow-lastWrite259<TimeSpan.FromSeconds(10))return;
    if(statusWritePending&&DateTime.UtcNow<nextStatusWrite)return;
    lastKey259=key;Save();
   }
  }
  static void Save(){lock(Gate){State.Updated=DateTime.UtcNow.ToString("o");try{WriteJson("status.json",State);lastWrite259=DateTime.UtcNow;if(statusWritePending)Log("Запись статуса восстановлена; операция продолжала контролироваться агентом.");statusWritePending=false;}catch(IOException ex){if(!statusWritePending)Log("WARNING: Временно не удалось сохранить статус; операция продолжает выполняться: "+ex.Message);statusWritePending=true;nextStatusWrite=DateTime.UtcNow.AddSeconds(3);}}}
  static void Log(string message){lock(Gate)File.AppendAllText(FilePath("runner.log"),DateTime.UtcNow.ToString("o")+" "+message+Environment.NewLine,Encoding.UTF8);}
  static void Stage(string value,UpdateWaitPhase waitPhase=UpdateWaitPhase.None){lock(Gate){DateTimeOffset started;if(DateTimeOffset.TryParse(State.StageStarted,out started))Log("Этап завершён: "+State.Stage+"; секунд: "+(int)(DateTimeOffset.UtcNow-started).TotalSeconds);State.Stage=value;State.WaitPhase207=waitPhase;State.StageEnded="";State.StageStarted=DateTime.UtcNow.ToString("o");State.Progress=null;State.ProgressValue="";State.LastOutputUtc="";State.LastProgressUtc="";State.LastMovementUtc=DateTime.UtcNow.ToString("o");State.ActivityMessage="";State.TransferText="";State.ForceCandidatePid=0;Log("Начат этап: "+value);Save();}}
  static int Report(){State.ReportRequested=true;State.ReportRequestedUtc54=DateTime.UtcNow.ToString("o");Save();Stage("WSUS · запрос отправки отчёта");int a=Run("UsoClient.exe","Report","report-uso",30000),b=Run("wuauclt.exe","/reportnow","report-wuauclt",30000);State.ReportRequestStatus="Запросы завершены: UsoClient="+a+", wuauclt="+b+". Это результат команд клиента; получение отчёта проверяется отдельно на сервере.";Log(State.ReportRequestStatus);Save();return a==0||b==0?0:1;}
  static int ReportUpdateResult(bool useWsus,Func<RebootEvidence> probe=null,Func<int> request=null){
   if(!useWsus||Cancelled())return 0;
   if(!State.RebootRequired)State.RebootRequired=(probe??RebootEvidence.Collect)().Required==true;
   if(!State.RebootRequired)return Cancelled()?0:(request??Report)();

   State.ReportDeferredForReboot203=true;
   State.ReportRequestStatus="Запрос контрольного отчёта WSUS отложен до перезагрузки и последующей проверки обновлений.";
   Log(State.ReportRequestStatus);
   Save();
   return 0;
  }
  static bool Cancelled()=>File.Exists(FilePath("cancel.flag"))||File.Exists(FilePath("stop-now.flag"));
  static string CurrentKind="";
  static ServiceRecovery47 serviceRecovery47;
  [DllImport("kernel32.dll")]static extern uint GetOEMCP();
  static int Run(string exe,string args,string prefix=null,int diagnosticTimeout=0){
   var psi=new ProcessStartInfo(exe,args){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};string name=prefix??"system";
   using(var command=diagnosticTimeout==0&&(CurrentKind=="CMD"||CurrentKind=="PowerShell")&&name.StartsWith("step-")?new CommandProcess(exe,args):null)using(var group=diagnosticTimeout>0?new DiagnosticProcessGroup():null)using(var ordinary=command==null?new Process{StartInfo=psi}:null)using(var output=new ProgressLogWriter(FilePath(name+".out")))using(var rawOut=new FileStream(FilePath(name+".stdout.bin"),FileMode.Append,FileAccess.Write,FileShare.ReadWrite))using(var rawErr=new FileStream(FilePath(name+".stderr.bin"),FileMode.Append,FileAccess.Write,FileShare.ReadWrite)){
    var process=command==null?ordinary:command.Process;var native=Encoding.GetEncoding((int)GetOEMCP());if(command==null)process.Start();if(group!=null)group.Attach(process);if(serviceRecovery47!=null)serviceRecovery47.Remember(process);if(State!=null){lock(Gate){if(group!=null)State.DiagnosticProcessId=process.Id;else{State.ProcessId=process.Id;State.ProcessName=Path.GetFileName(exe);}Save();}}
    var stdout=Task.Run(()=>OutputReader.Read((command==null?process.StandardOutput.BaseStream:command.Output),rawOut,native,line=>{File.AppendAllText(FilePath(name+".stdout.raw"),line+Environment.NewLine,Encoding.UTF8);output.WriteLine(line);if(State!=null&&group==null&&!string.IsNullOrWhiteSpace(line)){lock(Gate){State.LastOutputUtc=DateTime.UtcNow.ToString("o");if(ProgressText.Key(line)!=null){var value=ProgressText.Value(line);var number=value.HasValue?value.Value.ToString():"";if(State.ProgressValue!=number)State.LastProgressUtc=State.LastOutputUtc;State.ProgressValue=number;State.Progress=value;if(ProgressText.IsChkdsk(line))State.ActivityMessage=value.HasValue?line.Trim():"CHKDSK: прогресс пересчитывается; ожидайте итог проверки.";}Save();}}}));
    var stderr=Task.Run(()=>OutputReader.Read((command==null?process.StandardError.BaseStream:command.Error),rawErr,native,line=>File.AppendAllText(FilePath(name+".err"),line+Environment.NewLine,Encoding.UTF8)));
     bool timeout=false,deadlineExpired47=false;var clock=Stopwatch.StartNew();
     if(command!=null)WaitForCommand195(command,stdout,stderr);
     else while(!process.WaitForExit(250)){
     if(group!=null&&(clock.ElapsedMilliseconds>=diagnosticTimeout||File.Exists(FilePath("diagnostic-cancel.flag"))||(File.Exists(FilePath("stop-now.flag"))&&CurrentKind!="ReportRecovery"))){timeout=true;deadlineExpired47=clock.ElapsedMilliseconds>=diagnosticTimeout;group.Stop();if(!process.WaitForExit(10000))throw new Exception("Диагностический процесс не завершился после остановки.");break;}
    }
     if(group!=null&&!Task.WaitAll(new[]{stdout,stderr},10000)){group.Stop();throw new Exception("Диагностические потоки не закрылись после остановки.");}if(command==null&&group==null)Task.WaitAll(stdout,stderr);
    if(timeout&&!File.Exists(FilePath(name+".failure.txt")))File.WriteAllText(FilePath(name+".failure.txt"),(deadlineExpired47?"Превышен предел выполнения служебного процесса ("+(diagnosticTimeout/1000)+" с).":"Запрошено прерывание служебного процесса.")+" Остановка процесса подтверждена. Код исполнителя: 124; это не код ошибки Windows Update. Результат незавершённой операции не подтверждён.");
    if(State!=null){lock(Gate){if(group!=null)State.DiagnosticProcessId=0;else{State.ProcessId=0;State.ProcessName="";}Save();}}return timeout?124:process.ExitCode;
   }
  }
  static string network067;
  static string Network067(){
   if(network067!=null)return network067;
   network067=" Состояние сети BITS не уточнено.";
   try{
    const string script=@"$ErrorActionPreference='Stop'
$lines=@()
try{$lines+=@(Get-NetConnectionProfile | ForEach-Object { 'IPv4 '+$_.IPv4Connectivity+' · IPv6 '+$_.IPv6Connectivity })}catch{}
try{$d=Get-MpComputerStatus;$lines+=('Defender '+$d.AntivirusSignatureVersion+' · возраст, дн. '+$d.AntivirusSignatureAge+' · обновлены '+$d.AntivirusSignatureLastUpdated+' · устарели '+$d.DefenderSignaturesOutOfDate)}catch{}
if($lines.Count){[IO.File]::WriteAllText('";
    var path=FilePath("network067-"+Guid.NewGuid().ToString("N")+".txt");
    if(PowerShell(script+path.Replace("'","''")+"',($lines -join ' · '))}","network067",8000)==0&&File.Exists(path)){
     network067=" Снимок BITS "+DateTime.UtcNow.ToString("o")+" · "+File.ReadAllText(path)+". Доступность WinRM учитывается отдельно.";
     File.Delete(path);
    }
   }catch{}
   return network067;
  }
  static int PowerShell(string code,string prefix,int diagnosticTimeout=0){
   foreach(var suffix47 in new[]{".powershell-started.txt",".failure.txt",".native.json"})if(File.Exists(FilePath(prefix+suffix47)))File.Delete(FilePath(prefix+suffix47));
   var file=FilePath(prefix+".command.txt");File.WriteAllText(file,code,new UTF8Encoding(true));
   var loader="[IO.File]::WriteAllText('"+FilePath(prefix+".powershell-started.txt").Replace("'","''")+"',[DateTime]::UtcNow.ToString('o'));$dcAllowUpdateConflict="+(Job!=null&&Job.AllowUpdateConflict?"$true":"$false")+";[Console]::OutputEncoding=New-Object Text.UTF8Encoding($false);$OutputEncoding=[Console]::OutputEncoding;$ProgressPreference='SilentlyContinue';$ErrorActionPreference='Stop';$global:LASTEXITCODE=$null;try{& ([ScriptBlock]::Create([IO.File]::ReadAllText('"+file.Replace("'","''")+"',[Text.Encoding]::UTF8)));if($null -ne $LASTEXITCODE){[IO.File]::WriteAllText('"+FilePath(prefix+".native.json").Replace("'","''")+"',[string]$LASTEXITCODE)}}catch{[IO.File]::WriteAllText('"+FilePath(prefix+".failure.txt").Replace("'","''")+"',$_.Exception.Message);[Console]::Error.WriteLine($_.Exception.Message);[Console]::Error.WriteLine('Target: '+[string]$_.TargetObject);[Console]::Error.WriteLine('Exception: '+$_.Exception.GetType().FullName+'; HRESULT: 0x'+$_.Exception.HResult.ToString('X8'));[Console]::Error.WriteLine('ErrorId: '+$_.FullyQualifiedErrorId);if($_.Exception.InnerException){[Console]::Error.WriteLine($_.Exception.InnerException.ToString())};[Console]::Error.WriteLine('Stack: '+$_.ScriptStackTrace);[Console]::Error.WriteLine($_.InvocationInfo.PositionMessage);exit 1}";
   var exe=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System),@"WindowsPowerShell\v1.0\powershell.exe");
   int exit47=1;Exception runError47=null;var restoreErrors47=new List<string>();var protected47=ServiceRecovery47.Protected(CurrentKind);
   if(protected47){serviceRecovery47=new ServiceRecovery47(FilePath(prefix+".service-recovery"),serviceRestorerFixture47);loader="$dcServiceRecovery47='"+serviceRecovery47.Root.Replace("'","''")+"';"+loader;}
   try{exit47=Run(exe,"-NoLogo -NoProfile -NonInteractive -EncodedCommand "+Convert.ToBase64String(Encoding.Unicode.GetBytes(loader)),prefix,diagnosticTimeout);}catch(Exception ex){runError47=ex;}finally{if(serviceRecovery47!=null){try{restoreErrors47=serviceRecovery47.Recover();}finally{serviceRecovery47=null;}
    if(restoreErrors47.Count>0){var message47="Не восстановлены службы: "+string.Join("; ",restoreErrors47);File.AppendAllText(FilePath(prefix+".service-recovery.log"),Environment.NewLine+message47);if(State!=null)State.ServiceRecoveryError47=message47;Log(message47);}
   }}
   if(runError47!=null&&!File.Exists(FilePath(prefix+".failure.txt")))File.WriteAllText(FilePath(prefix+".failure.txt"),runError47.Message);
   if(exit47!=0&&!File.Exists(FilePath(prefix+".failure.txt"))){
    string detail47="";if(File.Exists(FilePath(prefix+".err"))){using(var source47=new FileStream(FilePath(prefix+".err"),FileMode.Open,FileAccess.Read,FileShare.ReadWrite)){source47.Seek(Math.Max(0,source47.Length-8192),SeekOrigin.Begin);using(var reader47=new StreamReader(source47,Encoding.UTF8))detail47=reader47.ReadToEnd();}}
    File.WriteAllText(FilePath(prefix+".failure.txt"),ExecutionDiagnosis.PowerShellProcessFailure47(exit47,File.Exists(FilePath(prefix+".powershell-started.txt")),detail47,prefix));
   }
   if(restoreErrors47.Count>0){File.AppendAllText(FilePath(prefix+".failure.txt"),Environment.NewLine+"Не восстановлены службы: "+string.Join("; ",restoreErrors47));if(exit47==0)exit47=1;}
   if(runError47!=null)throw new IOException("Ошибка выполнения PowerShell; подробности сохранены в журнале шага.",runError47);
   return exit47;
  }
  static void StartupTask(string suffix,string mode){
   if(File.Exists(FilePath("shared060.flag"))&&suffix=="Restore"){
    File.WriteAllText(FilePath("restore060.flag"),DateTime.UtcNow.ToString("o"));return;
   }
   var executable=Path.Combine(Folder,"DomainConsole.Agent.exe");var action=Quote(executable)+" "+mode+" "+Quote(Folder);
   int code=Run("schtasks.exe","/Create /TN "+Quote("DomainConsoleCSharp-"+suffix+"-"+Job.Id)+" /TR "+Quote(action)+" /SC ONSTART /RU SYSTEM /RL HIGHEST /F","scheduler");
   if(code!=0)throw new Exception("Cannot register startup recovery task: "+code);
  }
  static void DeleteTask(string suffix){
   if(File.Exists(FilePath("shared060.flag"))){if(suffix=="Restore")File.Delete(FilePath("restore060.flag"));return;}
   Run("schtasks.exe","/Delete /TN "+Quote("DomainConsoleCSharp-"+suffix+"-"+Job.Id)+" /F","scheduler");}
  static void EnableMicrosoft(){
   var list=new List<RegistrySnapshot>();
   foreach(var pair in new[]{new[]{@"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate","DoNotConnectToWindowsUpdateInternetLocations"},new[]{@"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU","UseWUServer"}}){
    using(var key=Registry.LocalMachine.OpenSubKey(pair[0])){var value=key==null?null:key.GetValue(pair[1]);if(value!=null&&!(value is int))throw new Exception("Unexpected registry type: "+pair[1]);list.Add(new RegistrySnapshot{Key=pair[0],Name=pair[1],Exists=value!=null,Value=value==null?0:(int)value});}
   }
   using(var service=new ServiceController("wuauserv")){WriteJson("service-original.json",service.Status.ToString());}
   WriteJson("original.json",list);StartupTask("Restore","restore");State.RestoreStatus="Pending";Save();
   foreach(var item in list)using(var key=Registry.LocalMachine.CreateSubKey(item.Key)){key.SetValue(item.Name,0,RegistryValueKind.DWord);}
   int stop=Run("net.exe","stop wuauserv","services");Log("wuauserv stop result: "+stop);
   if(Run("net.exe","start wuauserv","services")!=0)throw new Exception("Cannot start wuauserv after source change.");
  }
  static void Restore(){
   if(!File.Exists(FilePath("original.json")))return;
   var list=Json.Deserialize<List<RegistrySnapshot>>(File.ReadAllText(FilePath("original.json")));
   foreach(var item in list)using(var key=Registry.LocalMachine.CreateSubKey(item.Key)){if(item.Exists)key.SetValue(item.Name,item.Value,RegistryValueKind.DWord);else key.DeleteValue(item.Name,false);}
   Log("wuauserv stop result: "+Run("net.exe","stop wuauserv","services"));
   if(Run("net.exe","start wuauserv","services")!=0)throw new Exception("Settings restored, but wuauserv restart failed.");
   if(File.Exists(FilePath("service-original.json"))&&Json.Deserialize<string>(File.ReadAllText(FilePath("service-original.json")))=="Stopped"){if(Run("net.exe","stop wuauserv","services")!=0)throw new Exception("Cannot restore stopped service state.");}
   WriteJson("restored.json",new{RestoredAt=DateTime.UtcNow.ToString("o")});if(State!=null){State.RestoreStatus="Restored";Save();}DeleteTask("Restore");
  }
  static dynamic Com(string name){if(fixtureCom54!=null)return fixtureCom54(name);var type=Type.GetTypeFromProgID(name);if(type==null)throw new Exception("COM component missing: "+name);return Activator.CreateInstance(type);}
  static Func<Tuple<string,int,int>> fixturePolicy54;
  static Tuple<string,int,int> ReadUpdatePolicy54(){
   if(fixturePolicy54!=null)return fixturePolicy54();
   string source="";int managed=0,blocked=0;
   using(var key=Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate")){if(key!=null){source=Convert.ToString(key.GetValue("WUServer",""));blocked=Convert.ToInt32(key.GetValue("DoNotConnectToWindowsUpdateInternetLocations",0));}}
   using(var au=Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU")){if(au!=null)managed=Convert.ToInt32(au.GetValue("UseWUServer",0));}
   return Tuple.Create(source,managed,blocked);
  }
  // Only COM object creation runs on the pool. It never submits a search or mutates job state.
  static Tuple<object,object> OpenSearch060(string selected,bool managed){
   var task=Task.Run(()=>{
    dynamic session=Com("Microsoft.Update.Session");session.ClientApplicationID="DomainConsole CSharp / "+Job.Id;
    dynamic search=session.CreateUpdateSearcher();search.ServerSelection=selected=="WSUS"?1:selected=="WindowsUpdate"?2:0;search.Online=true;
    // Supersedence alone does not revoke a managed deployment. Keep the
    // Installation / visible / not-installed criteria and the exact job scope.
    if(managed&&Job.ExpectedRegistrationId157==Guid.Empty)search.IncludePotentiallySupersededUpdates=true;
    return Tuple.Create((object)session,(object)search);
   });
   var clock=Stopwatch.StartNew();
   while(!((IAsyncResult)task).AsyncWaitHandle.WaitOne(1000)){
    if(Cancelled())throw new OperationCanceledException();
    if(clock.Elapsed>=TimeSpan.FromSeconds(90)){
     State.Status="InterventionRequired";State.StageEnded=DateTime.UtcNow.ToString("o");
     throw new System.TimeoutException("Windows Update не создал сеанс за 90 с. Поиск не запускался.");
    }
   }
   return task.GetAwaiter().GetResult();
  }
  static int Updates(string prefix,bool scanOnly=false){
   if(Cancelled())throw new OperationCanceledException();
   Stage("Проверка источника обновлений");
   MarkAction060("Чтение политики");
   var policyRead060=Task.Run(()=>ReadUpdatePolicy54());
   var policyWait060=Stopwatch.StartNew();
   while(!((IAsyncResult)policyRead060).AsyncWaitHandle.WaitOne(1000)){
    if(Cancelled())throw new OperationCanceledException();
    if(policyWait060.Elapsed>=TimeSpan.FromSeconds(30)){
     State.Status="InterventionRequired";State.StageEnded=DateTime.UtcNow.ToString("o");
     throw new System.TimeoutException("Не получена политика за 30 с. Поиск не запускался.");
    }
   }
   if(Cancelled())throw new OperationCanceledException();
   var policy=policyRead060.GetAwaiter().GetResult();string source=policy.Item1;int managed=policy.Item2,blocked=policy.Item3;
   string selected=Job.UpdateSource54??"Policy";
   if(selected=="WSUS"&&(managed!=1||string.IsNullOrWhiteSpace(source)))throw new InvalidOperationException("Выбран WSUS, но политика клиента не задаёт этот источник. Выберите текущие политики или Windows Update; настройки клиента не изменены.");
   if(selected=="WindowsUpdate"&&blocked==1)throw new InvalidOperationException("Обращение к Windows Update в Интернете запрещено политикой клиента. Политика не изменена.");
   if(selected!="Policy"&&selected!="WSUS"&&selected!="WindowsUpdate")throw new InvalidOperationException("Неизвестный источник обновлений: "+selected);
   VerifyAutomaticInstall209(source,scanOnly&&!Job.AutoInstall54);
   State.UpdateSource54=selected;Save();
   bool useWsus=selected=="WSUS"||(selected=="Policy"&&managed==1);
   State.ManagedSource54=useWsus;Save();
   if(useWsus){Uri address;if(!Uri.TryCreate(source,UriKind.Absolute,out address)||(address.Scheme!="http"&&address.Scheme!="https"))throw new InvalidOperationException("Некорректный адрес WSUS в политике клиента.");
    // WUA selects the effective proxy and transport. A second TCP connection here
    // cannot validate that route and delayed cancellation before BeginSearch.
   }
   if(Cancelled())return 0;Stage("Создание сеанса Windows Update Agent");
   MarkAction060("Создание сеанса и поисковика WUA");
   var opened060=OpenSearch060(selected,useWsus);
   dynamic session=opened060.Item1,search=opened060.Item2;
   if(Cancelled())return 0;
   Log("Источник поиска: "+selected+"; политика WSUS: "+managed+"; "+source);
   dynamic result;
   assignedSearch612=useWsus&&(!scanOnly||Job.AutoInstall54)&&Job.ExpectedRegistrationId157==Guid.Empty;
   ArmSearch060();
   try{result=Job.ExpectedRegistrationId157==Guid.Empty?SearchWithRetry(search):
    SearchForRegistration157((object)search,CheckRegistrationReady157,WaitForRegistrationSearch157);}
   finally{assignedSearch612=false;DisarmSearch060();}
   if(Cancelled())throw new OperationCanceledException();
   if((int)result.ResultCode!=2)throw new Exception("Search ResultCode: "+result.ResultCode);
   var details=new List<object>();int failures=0;
   var installScope=Job.InstallScope209;
   bool reportOnly=installScope is {RequestReport215:true,Updates.Count:0};
   bool downloadOnly=scanOnly&&!Job.AutoInstall54&&reportOnly&&installScope.DownloadKeys223?.Count>0;
   State.SearchEnd061=DateTime.UtcNow.ToString("o");
   State.Selection061=(int)search.ServerSelection;
   State.Server061=useWsus?source:"";
   State.Scoped061=installScope!=null&&!reportOnly;
   State.SearchMode062=downloadOnly?"Download":scanOnly&&!Job.AutoInstall54?"Scan":"Install";
   State.RevisionMismatch062=State.OutsideIds062=0;State.Excluded062=null;
   State.Raw061=(int)result.Updates.Count;
   var searchMatches=new List<int>();
   for(int position=0;position<State.Raw061.Value;position++){
    if(installScope==null||reportOnly)searchMatches.Add(position);
    else{
     dynamic option=result.Updates.Item(position);
     if(installScope.Match062((string)option.Identity.UpdateID,(int)option.Identity.RevisionNumber,State))searchMatches.Add(position);
    }
   }
   State.Plan612=null;
   State.CatalogStamp612="";
   if(State.SearchMode062=="Install"&&useWsus)
    searchMatches=Build612((object)result,searchMatches);
   if(useWsus||State.SearchMode062=="Install"){
    State.OfferedUpdates210=new List<InstalledUpdate45>();
    foreach(int position in searchMatches){
     dynamic option=result.Updates.Item(position);
     var offer613=new InstalledUpdate45{Id=(string)option.Identity.UpdateID,
      Revision=(int)option.Identity.RevisionNumber,Title=(string)option.Title};
     try{offer613.Downloaded613=(bool)option.IsDownloaded;}catch{}
     try{DateTime end=(DateTime)option.Deadline;if(end.Year>=2000)offer613.Deadline613=end.ToUniversalTime().ToString("o");}catch{}
     State.OfferedUpdates210.Add(offer613);
    }
   }
   if(useWsus&&!Cancelled()&&Job.Review064!=null)ReviewActions064((object)result,Job.Review064);
   int total=searchMatches.Count;
   State.Matched061=total;
   State.Allowed061=scanOnly&&!Job.AutoInstall54?0:installScope==null?total:
    (State.OfferedUpdates210??new List<InstalledUpdate45>()).Count(u=>installScope.CanInstall(u.Id,u.Revision));
   Log("Предложено WUA: "+State.Raw061+" · в области задания: "+total+" · разрешено заданием к установке: "+State.Allowed061+
    " · исключено областью: "+(State.Raw061-total)+" · ServerSelection: "+State.Selection061);
   if(State.Excluded062!=null)Log("Вне списка по ID: "+State.OutsideIds062+" · отличается ревизия: "+State.RevisionMismatch062+" · "+string.Join(" / ",State.Excluded062));
   State.SearchCompleted217=true;State.UpdateTotal38=total;State.InstalledCount38=0;State.UpdatesRemaining=total;
   Log("Поиск завершён. Применимых обновлений: "+total);Save();
   if(Cancelled()){WriteJson(prefix+".updates.json",details);return 0;}
   if(scanOnly&&(!Job.AutoInstall54&&!downloadOnly||total==0)){
    foreach(int position in searchMatches){
     dynamic candidate=result.Updates.Item(position);
     details.Add(new{Id=(string)candidate.Identity.UpdateID,Revision=(int)candidate.Identity.RevisionNumber,Title=(string)candidate.Title,Downloaded=(bool)candidate.IsDownloaded});
    }
    WriteJson(prefix+".updates.json",details);
    // A scoped applicability check supplies its own evidence without waiting for WSUS reporting.
    return installScope is {RequestReport215:false}&&!Job.AutoInstall54?0:ReportUpdateResult(useWsus);
   }
   void Deferred067(int position,string reason){
    Mark612(position,"Отложено","",reason);
    dynamic u=result.Updates.Item(position);
    details.Add(new{Id=(string)u.Identity.UpdateID,Revision=(int)u.Identity.RevisionNumber,Title=(string)u.Title,Skipped066=reason});
   }
   sampled066=null;
   UpdateObservationTimeout deferred066=null;
   for(int i=0;i<total;i++){
    if(Cancelled()){
     for(int j=i;j<total;j++)Deferred067(searchMatches[j],"Отменено до начала обработки");
     break;
    }
    if(ChangedPlan612(searchMatches,i,ref total)){i--;continue;}
    int pos612=searchMatches[i];
    bool revised612=false;
    dynamic update=result.Updates.Item(pos612);
    State.Observation066=""; State.LastTransfer068=null;State.RecoveryDetail068="";State.LocalRecovery068=false;
    if(downloadOnly){
     string key=WsusInstallScope209.UpdateKey((string)update.Identity.UpdateID,(int)update.Identity.RevisionNumber);
     if(!installScope.DownloadKeys223.Contains(key,StringComparer.OrdinalIgnoreCase)||(bool)update.IsDownloaded)continue;
    }else if(installScope!=null&&!installScope.CanInstall((string)update.Identity.UpdateID,(int)update.Identity.RevisionNumber)){
     Deferred067(searchMatches[i],"Пропущено по условиям задания");continue;
    }
    State.UpdateIndex38=i+1;string updateStarted54=DateTime.UtcNow.ToString("o");
    var observation=Stopwatch.StartNew();
    bool installerWasBusy=false, downloadedHere=false;
    UpdateAttempt54 intent54=null;
    while(!Cancelled()){
     if(downloadOnly){
      // Submit the same approved package to WUA. An observation loop alone
      // cannot restart a queue whose progress already stopped.
      if(InstallerBusy37()||!MatchingQueuedTransfer223((object)update,prefix,source)){
       var reason="Продолжение пропущено · активная очередь пакета не подтверждена либо установщик занят";
       details.Add(new{Id=(string)update.Identity.UpdateID,Revision=(int)update.Identity.RevisionNumber,Title=(string)update.Title,Skipped066=reason});
       State.ActivityMessage=reason;Log(reason);failures++;if(string.IsNullOrEmpty(State.Error))State.Error=reason;break;
      }
     }else{
      try{update=ObserveExistingUpdate(session,(object)update,(int)search.ServerSelection,prefix,observation,installerWasBusy,!downloadedHere,source);}
      catch(UpdateObservationTimeout e) when(e.Bits){
       // No BeginDownload or BeginInstall is outstanding for this package.
       details.Add(new{Id=(string)update.Identity.UpdateID,Revision=(int)update.Identity.RevisionNumber,Title=(string)update.Title,
        Started54=updateStarted54,Ended54=DateTime.UtcNow.ToString("o"),Observation066=State.Observation066,Error=e.Message});
       Mark612(pos612,"Отложено","",e.Message);deferred066=e;Log(e.Message);
       if(InstallerBusy37()||(bool)Com("Microsoft.Update.SystemInfo").RebootRequired)throw;
       break;
      }
     }
     if(Cancelled())break;
     string title=(string)update.Title;
     string id=(string)update.Identity.UpdateID;
     int revision=(int)update.Identity.RevisionNumber;
     if((bool)update.IsInstalled){
      State.InstalledCount38++;
      State.OfferedUpdates210?.RemoveAll(u=>u.Id.Equals(id,StringComparison.OrdinalIgnoreCase)&&u.Revision==revision);
      dynamic systemInfo=Com("Microsoft.Update.SystemInfo");
      State.RebootRequired=State.RebootRequired||(bool)systemInfo.RebootRequired;
      details.Add(new{Id=id,Revision=revision,Started54=updateStarted54,Ended54=DateTime.UtcNow.ToString("o"),Title=title,ResultCode=2,HResult=0,RebootRequired=State.RebootRequired,InstalledByWindows=true});
      Mark612(pos612,"Установлено","Windows");
      Log("Штатная установка подтверждена Windows Update: "+title);
      break;
     }
     if(revised612=ChangedPlan612(searchMatches,i,ref total))break;
     if((bool)update.InstallationBehavior.CanRequestUserInput){Deferred067(searchMatches[i],"Пропущено · требуется участие пользователя");Log("Skipped interactive update: "+title);break;}
     VerifyAutomaticInstall209(source,downloadOnly);
     if(!(bool)update.EulaAccepted)update.AcceptEula();
     dynamic one=Com("Microsoft.Update.UpdateColl");
     one.Add(update);
     if(intent54==null){
      intent54=new UpdateAttempt54{Id=id,Revision=revision,Title=title,Started54=updateStarted54,Phase54=downloadOnly?"Download":"Install"};
      State.UpdateIntents54.Add(intent54);
     }
     if(!(bool)update.IsDownloaded&&!downloadedHere){
      Mark612(pos612,"Скачивание","DomainConsole");Stage("Скачивание · "+title);
      intent54.Phase54="Download";Save();
      dynamic downloader=session.CreateUpdateDownloader();downloader.Updates=one;dynamic downloaded;
      download068=WatchTransfer068((object)update,id,revision,source,prefix);State.LocalRecovery068=false;
      try{downloaded=AsyncDownload(downloader);}
      finally{download068=null;State.ManagedBits187=null;}
      dynamic downloadItem=downloaded.GetUpdateResult(0);
      if((int)downloadItem.ResultCode!=2||(int)downloadItem.HResult!=0){
       Mark612(pos612,"Ошибка скачивания");failures++;int hr=(int)downloadItem.HResult;if(hr==0)hr=(int)downloaded.HResult;
       string failure="Не скачано: "+title+"; HRESULT "+ExecutionDiagnosis.Code(hr)+"; ResultCode="+downloadItem.ResultCode+". "+ExecutionDiagnosis.Explain(hr);
       if(hr==unchecked((int)0x80200010))failure+=Network067();
       Log(failure);if(string.IsNullOrEmpty(State.Error))State.Error=failure;ApplyRecommendation(failure);
       details.Add(new{Id=id,Revision=revision,Started54=updateStarted54,Ended54=DateTime.UtcNow.ToString("o"),Title=title,Download=(int)downloadItem.ResultCode,HResult=hr});
       break;
      }
      downloadedHere=true;
     }
     if(downloadOnly||Cancelled()){
      details.Add(new{Id=id,Revision=revision,Started54=updateStarted54,Ended54=DateTime.UtcNow.ToString("o"),Title=title,Download=2,HResult=0});
      break;
     }
     if(downloadedHere)VerifyAutomaticInstall209(source);
     if(Cancelled()||(revised612=ChangedPlan612(searchMatches,i,ref total)))break;
     // AsyncInstall performs the final IsBusy check and handles the race
     // at BeginInstall. Never create a second search for an ordinary step.
     Mark612(pos612,"Подготовка установки");
     dynamic installer=session.CreateUpdateInstaller();installer.Updates=one;installer.AllowSourcePrompts=false;
     intent54.Phase54="Install";Save();
     dynamic installed;
     Action started612=()=>{Mark612(pos612,"Установка","DomainConsole");Stage("Установка · "+title);};
     try{installed=AsyncInstall(installer,started612);}
     catch(UpdateInstallerBusy){
      Mark612(pos612,"Ожидание установщика","Инициатор не установлен");
      Stage("Ожидание установщика Windows Update");
      // A transient busy result can disappear before IsBusy is observed.
      // Avoid spinning BeginInstall / local cache searches during that race.
      for(int tick=0;tick<10&&!Cancelled();tick++)Thread.Sleep(200);
      installerWasBusy=true;downloadedHere=false;continue;
     }
     dynamic item=installed.GetUpdateResult(0);int code=(int)item.ResultCode;
     Mark612(pos612,code==2?"Установлено":"Ошибка установки","DomainConsole");
     if(code==2){
      State.InstalledCount38++;
      State.OfferedUpdates210?.RemoveAll(u=>u.Id.Equals(id,StringComparison.OrdinalIgnoreCase)&&u.Revision==revision);
      State.InstalledUpdates45.Add(new InstalledUpdate45{Id=id,Revision=revision,Title=title,At=DateTime.UtcNow.ToString("o")});
     }
     details.Add(new{Id=id,Revision=revision,Started54=updateStarted54,Ended54=DateTime.UtcNow.ToString("o"),Title=title,ResultCode=code,HResult=(int)item.HResult,RebootRequired=(bool)installed.RebootRequired});
     if(code!=2){
      failures++;int hr=(int)item.HResult;string installError="Не установлено: "+title+"; HRESULT "+ExecutionDiagnosis.Code(hr)+". "+ExecutionDiagnosis.Explain(hr);
      Log(installError);if(string.IsNullOrEmpty(State.Error))State.Error=installError;ApplyRecommendation(installError);
     }
     State.RebootRequired=State.RebootRequired||(bool)installed.RebootRequired;
     break;
    }
    if(revised612){i--;continue;}
    if(State.RebootRequired&&!downloadOnly){
     for(int j=i+1;j<total;j++){
      dynamic next=result.Updates.Item(searchMatches[j]);
      bool allowed=installScope==null||installScope.CanInstall((string)next.Identity.UpdateID,(int)next.Identity.RevisionNumber);
      Deferred067(searchMatches[j],allowed?"Отложено до перезагрузки":"Пропущено по условиям задания");
     }
    }
    State.UpdatesRemaining=total-State.InstalledCount38;WriteJson(prefix+".updates.json",details);Save();if(State.RebootRequired)break;
   }
   dynamic info=Com("Microsoft.Update.SystemInfo");State.RebootRequired=State.RebootRequired||(bool)info.RebootRequired;WriteJson(prefix+".updates.json",details);
   if(installScope!=null&&total==0&&!Cancelled()){
    State.AutoInstallNoMatch209=true;Save();
    Log("Поиск Windows Update не подтвердил применимость согласованных с WSUS обновлений. Автоустановка не выполнялась.");
   }
   if(deferred066!=null&&!Cancelled())throw deferred066;
   int report=ReportUpdateResult(useWsus);return failures>0?1:report;
  }
  static string UpdateLogCode(string prefix){DateTimeOffset start;if(!DateTimeOffset.TryParse(State.Started,out start))start=DateTimeOffset.UtcNow.AddHours(-1);
   string folder=FilePath("").Replace("'","''"),log=FilePath(prefix+".WindowsUpdate.log").Replace("'","''"),quality=FilePath(prefix+".quality.log").Replace("'","''");
   return "$ProgressPreference='SilentlyContinue';$since=[DateTime]::Parse('"+start.UtcDateTime.AddMinutes(-Math.Max(0,Math.Min(1440,Job==null?15:Job.DiagnosticLookbackMinutes))).ToString("o")+"').ToUniversalTime();"+
    "$all=@(Get-ChildItem (Join-Path $env:windir 'Logs\\WindowsUpdate') -Filter '*.etl'|Where-Object {$_.LastWriteTimeUtc -ge $since}|Sort-Object LastWriteTimeUtc -Descending);$etl=@($all|Select-Object -First 8 -ExpandProperty FullName);"+
    "if(!$etl.Count){'WARNING: Нет ETL-файлов, обновлённых в интервале задания; расшифровка недоступна.'|Set-Content '"+quality+"' -Encoding UTF8;exit 0};if($all.Count -gt 8){'WARNING: Выбраны последние 8 ETL-файлов; журнал интервала может быть неполным.'|Set-Content '"+quality+"' -Encoding UTF8};"+
    "'## Технический журнал · преобразование ETL';'ETL выбраны по времени изменения файла; это не гарантирует, что все записи относятся к интервалу задания.';$copied=@();foreach($file in $etl){try{$dest=Join-Path '"+folder+"' ([IO.Path]::GetFileName($file));Copy-Item -LiteralPath $file -Destination $dest -Force -ErrorAction Stop;$copied+=$dest}catch{'ETL пропущен при копировании: '+[IO.Path]::GetFileName($file)}};if($copied.Count){try{Get-WindowsUpdateLog -ETLPath $copied -LogPath '"+log+"' -ErrorAction Stop}catch{'Преобразование ETL недоступно: '+$_.Exception.Message|Out-File '"+quality+"' -Encoding utf8}}else{'Нет доступных ETL для преобразования'|Out-File '"+quality+"' -Encoding utf8};"+
    "$bad=@(Select-String -ErrorAction SilentlyContinue -LiteralPath '"+log+"' -Pattern 'No Format Information|Unknown\\(');if($bad.Count){('WARNING: Журнал Windows Update расшифрован не полностью: '+$bad.Count+' записей без формата. Для Windows до 1709 требуется доступ к серверу символов Microsoft; исходные ETL сохранены.')|Add-Content '"+quality+"' -Encoding UTF8}";
  }
  static void CollectUpdateDiagnostics(string prefix)=>CollectDiagnostics(prefix,UpdateLogCode(prefix),300000);
  static void CollectDiagnostics(string prefix,string command,int timeout){State.DiagnosticStatus="Running";State.DiagnosticStarted=DateTime.UtcNow.ToString("o");State.DiagnosticEnded="";State.DiagnosticError="";Save();try{int code=PowerShell(command,prefix+"-diagnostics",timeout);State.DiagnosticStatus=code==124?"TimedOut":code==0?"Completed":"Failed";if(code!=0)State.DiagnosticError=code==124?"Сбор диагностики остановлен по лимиту 5 минут либо запросу администратора. Основное задание уже завершено; доступны частичные журналы.":"Диагностическая команда завершилась с кодом "+ExecutionDiagnosis.Code(code);}catch(Exception ex){State.DiagnosticStatus="Failed";State.DiagnosticError=ex.Message;Log(ex.ToString());}finally{State.DiagnosticProcessId=0;State.DiagnosticEnded=DateTime.UtcNow.ToString("o");Save();}}
  static void Verify(){
   if(File.Exists(FilePath("original.json"))&&!File.Exists(FilePath("restored.json")))Restore();
   dynamic session=Com("Microsoft.Update.Session");session.ClientApplicationID="DomainConsole CSharp / "+Job.Id;dynamic search=session.CreateUpdateSearcher();search.ServerSelection=Job.UpdateSource54=="WSUS"?1:Job.UpdateSource54=="WindowsUpdate"?2:0;search.Online=true;
   if(Job.UpdateSource54=="WSUS"||Job.UpdateSource54!="WindowsUpdate"&&ReadUpdatePolicy54().Item2==1)
    search.IncludePotentiallySupersededUpdates=true;
   dynamic result=SearchWithRetry(search);if((int)result.ResultCode!=2)throw new Exception("Post-reboot Search ResultCode: "+result.ResultCode);
   State.UpdatesRemaining=(int)result.Updates.Count;State.RebootRequired=(bool)Com("Microsoft.Update.SystemInfo").RebootRequired;
   WriteJson("post-reboot.json",new{Checked=DateTime.UtcNow.ToString("o"),SearchResult=(int)result.ResultCode,RemainingUpdates=State.UpdatesRemaining,RebootRequired=State.RebootRequired});State.Status="VerifiedAfterReboot";State.Stage="Проверка после перезагрузки завершена";Save();DeleteTask("Verify");
  }
  static void EmitEncodingFixture(){var stream=Console.OpenStandardOutput();Action<Encoding,string> write=(encoding,text)=>{var bytes=encoding.GetBytes(text);for(int i=0;i<bytes.Length;i+=3){int count=Math.Min(3,bytes.Length-i);stream.Write(bytes,i,count);stream.Flush();Thread.Sleep(1);}};write(Encoding.ASCII,"Header OEM\r\n");write(Encoding.Unicode,"\r\n\r\nНачало проверки системных файлов.\r\nПроверка 10% завершена.\rПроверка 20% завершена.\r\nЗащита ресурсов Windows обнаружила повреждённые файлы.\r\n");write(new UTF8Encoding(false),"UTF8: Привет мир ✓\r\n");write(Encoding.ASCII,"OEM diagnostic: 25% retained\r\n");}
  static int VerifyOutput(string folder){Directory.CreateDirectory(folder);Folder=folder;State=new RemoteState();var oem="Русская OEM строка\r\n";var decoded=new StringBuilder();using(var input=new MemoryStream(Encoding.GetEncoding(866).GetBytes(oem)))using(var binary=new MemoryStream())OutputReader.Read(input,binary,Encoding.GetEncoding(866),line=>decoded.Append(line));if(decoded.ToString().Trim()!="Русская OEM строка")throw new Exception("OEM866 decoding failed.");var script=FilePath("fixture.cmd");File.WriteAllText(script,"@echo off\r\necho Header\r\necho [==== 10.0%% ====]\r\necho.\r\necho [==== 20.0%% ====]\r\necho Error diagnostic: 25%% complete\r\necho [==== 30.0%% ====]\r\necho Done\r\nexit /b 0\r\n",Encoding.ASCII);if(Run("cmd.exe","/d /c "+Quote(script),"fixture")!=0)return 1;var text=File.ReadAllText(FilePath("fixture.out"));var raw=File.ReadAllText(FilePath("fixture.stdout.raw"));if(text.Contains("10.0%")||!text.Contains("20.0%")||!text.Contains("30.0%")||!text.Contains("Error diagnostic: 25% complete")||!text.Contains("Header")||!text.Contains("Done")||!raw.Contains("10.0%"))throw new Exception("Progress output integration check failed.");var executable=System.Reflection.Assembly.GetExecutingAssembly().Location;if(Run(executable,"emit-encoding-fixture","encoding")!=0)return 1;var encoded=File.ReadAllText(FilePath("encoding.out"));if(!encoded.Contains("Начало проверки")||!encoded.Contains("Проверка 20% завершена.")||encoded.Contains("Проверка 10% завершена.")||!encoded.Contains("повреждённые файлы")||!encoded.Contains("Привет мир ✓")||!encoded.Contains("OEM diagnostic: 25% retained")||encoded.Contains("\u0004"))throw new Exception("Mixed UTF-16 / UTF-8 / OEM pipe check failed.");if(PowerShell("'FIRST47';'SECOND47'","ps-output47",15000)!=0)throw new Exception("PowerShell output fixture failed");var ps47=File.ReadAllText(FilePath("ps-output47.out"));if(!ps47.Contains("FIRST47")||!ps47.Contains("SECOND47"))throw new Exception("PowerShell discarded sequential output");
   if(PowerShell("exit -65536","ps-exit47",15000)!=-65536||!File.ReadAllText(FilePath("ps-exit47.failure.txt")).Contains("Код процесса: -65536 (0xFFFF0000)"))throw new Exception("Unknown PowerShell process exit lost context");
   var liveFile=FilePath("live60.out");CurrentKind="CMD";var liveTask=Task.Run(()=>Run(executable,"emit-live60","step-live60"));
   var liveUntil=DateTime.UtcNow.AddSeconds(8);bool seenLive=false;
   while(DateTime.UtcNow<liveUntil&&!liveTask.IsCompleted){var path=FilePath("step-live60.out");if(File.Exists(path)){try{using(var liveStream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))using(var liveReader=new StreamReader(liveStream)){if(liveReader.ReadToEnd().Contains("Проверка 10%")){seenLive=true;break;}}}catch(IOException){}}Thread.Sleep(50);}
   if(!seenLive)throw new Exception("No partial stdout before command completion");if(liveTask.Result!=0)throw new Exception("Live fixture failed");CurrentKind="";
   var finalLive=File.ReadAllText(FilePath("step-live60.out"));if(finalLive.Contains("Проверка 10%")||!finalLive.Contains("Проверка 20%")||!finalLive.Contains("Готово"))throw new Exception("Live progress did not replace one line");
   Console.WriteLine("Progress replaced; Cyrillic mixed encoding and raw binary stdout verified.");return 0;}
  static int DiagnosticSmoke(string folder){Directory.CreateDirectory(folder);Folder=folder;State=new RemoteState{Status="Failed",Ended=DateTime.UtcNow.ToString("o"),StageEnded=DateTime.UtcNow.ToString("o"),Error="original failure"};string ended=State.Ended;string child=FilePath("child.pid").Replace("'","''");CollectDiagnostics("timeout","$child=Start-Process cmd.exe -ArgumentList '/d /c ping 127.0.0.1 -n 90 >nul' -PassThru;$child.Id|Set-Content '"+child+"';while($true){Start-Sleep -Milliseconds 100}",3500);if(State.DiagnosticStatus!="TimedOut"||State.Status!="Failed"||State.Ended!=ended||State.Error!="original failure")throw new Exception("Diagnostic timeout changed main outcome.");if(!File.Exists(FilePath("child.pid")))throw new Exception("Diagnostic child fixture did not start.");if(File.Exists(FilePath("child.pid"))){int pid=int.Parse(File.ReadAllText(FilePath("child.pid")).Trim());try{var p=Process.GetProcessById(pid);if(!p.HasExited)throw new Exception("Diagnostic child survived timeout.");}catch(ArgumentException){}}CollectDiagnostics("success","Write-Output 'diagnostic done'",10000);if(State.DiagnosticStatus!="Completed"||State.Ended!=ended||State.Error!="original failure")throw new Exception("Diagnostic completion changed failure.");Console.WriteLine("Bounded diagnostic group stopped only its child processes; main outcome and duration preserved.");return 0;}
  static int CommandStopSmoke(){foreach(bool ignore in new[]{false,true}){using(var child=new CommandProcess(System.Reflection.Assembly.GetExecutingAssembly().Location,"stop-fixture "+(ignore?"ignore":"exit"))){var reader=new StreamReader(child.Output);if(reader.ReadLine()!="READY")throw new Exception("Console fixture not ready");if(!child.Interrupt())throw new Exception("Ctrl+C delivery failed");if(ignore){if(child.Process.WaitForExit(1000))throw new Exception("Ignoring Ctrl+C fixture exited unexpectedly");child.Force();if(!child.Process.WaitForExit(5000))throw new Exception("Explicit force did not terminate owned process");}else if(!child.Process.WaitForExit(8000))throw new Exception("Ctrl+C did not stop console fixture");}}return 0;}
  static int Main(string[] args){try{Console.OutputEncoding=new UTF8Encoding(false);}catch{}AppContext.SetSwitch("Switch.System.IO.UseLegacyPathHandling",false);AppContext.SetSwitch("Switch.System.IO.BlockLongPaths",false);
   if(args.Length==2&&args[0]=="waiting-smoke52")return WaitingSmoke52(args[1]);
   if(args.Length==2&&args[0]=="coordination-smoke37")return CoordinationSmoke37(args[1]);
   if(args.Length==2&&args[0]=="stop-fixture"){Console.CancelKeyPress+=(s,e)=>e.Cancel=args[1]=="ignore";Console.WriteLine("READY");Thread.Sleep(60000);return 0;}
   if(args.Length==1&&args[0]=="command-stop-smoke")return CommandStopSmoke();
   if(args.Length==1&&args[0]=="emit-live60"){var pipe=Console.OpenStandardOutput();foreach(var text in new[]{"Проверка 10% завершена.\r","Проверка 20% завершена.\r","Готово\r\n"}){var bytes=Encoding.Unicode.GetBytes(text);pipe.Write(bytes,0,bytes.Length);pipe.Flush();Thread.Sleep(1500);}return 0;}
   if(args.Length==1&&args[0]=="emit-encoding-fixture"){EmitEncodingFixture();return 0;}
   if(args.Length==2&&args[0]=="service-recovery-smoke47")return ServiceRecoverySmoke47(args[1]);
   if(args.Length==2&&args[0]=="service-interruption-worker47")return ServiceInterruptionWorker47(args[1]);
   if(args.Length==2&&args[0]=="interruption-smoke47")return InterruptionSmoke47(args[1]);
   if(args.Length==2&&args[0]=="interruption-worker47")return InterruptionWorker47(args[1]);
   if(args.Length==2&&args[0]=="update-smoke")return UpdateSmoke(args[1]);
   if(args.Length==2&&args[0]=="cleanup-smoke")return ClientCleanup.Smoke(args[1]);
   if(args.Length==2&&args[0]=="cache-smoke34")return CacheCleanup31.Smoke34(args[1]);
   if(args.Length==2&&args[0]=="cache-cleanup")return CacheCleanup31.Run(args[1]);
   if(args.Length==2&&args[0]=="cache-delete")return CacheCleanup31.Delete(args[1]);
   if(args.Length>=1&&args[0]=="run"){
    if(args.Length==1||string.IsNullOrEmpty(args[1])||args[1]=="$(Arg0)")return Maintenance060();
    if(args.Length==2&&args[1].StartsWith("claim063-",StringComparison.Ordinal)){
     Guid claim;
     if(!System.Security.Principal.WindowsIdentity.GetCurrent().IsSystem||!Guid.TryParseExact(args[1].Substring(9),"D",out claim))return 2;
     var request=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),"DomainConsoleCSharp",claim.ToString("D"));
     if((File.GetAttributes(request)&FileAttributes.ReparsePoint)!=0||File.Exists(Path.Combine(request,"admission38.json")))return 2;
     args=new[]{"claim38",request};
    }
    if(args.Length==2&&args[1].StartsWith("snapshot060-",StringComparison.Ordinal))return Snapshot060(args[1].Substring(12));
    if(args.Length==2&&args[1].StartsWith("bits060-",StringComparison.Ordinal))return Bits060(args[1].Substring(8));
   }
   if(args.Length==2&&args[0]=="cleanup")return ClientCleanup.Run(args[1]);
   if(args.Length==2&&args[0]=="diagnostic-smoke")return DiagnosticSmoke(args[1]);
   if(args.Length==2&&args[0]=="output-smoke")return VerifyOutput(args[1]);
   if(args.Length!=2)return 2;Folder=Path.GetFullPath(args[1]);if(!Directory.Exists(Folder))return 2;
   try{Job=Json.Deserialize<RemoteJob>(File.ReadAllText(FilePath("job.json")));Guid parsed;if(!Guid.TryParse(Job.Id,out parsed))throw new Exception("Invalid job ID");
    if(args[0]=="claim38"){Admission38(true);return 0;}if(args[0]=="reserve38"){Admission38();return 0;}if(args[0]=="reserve37"){ReserveControl37();return 0;}if(args[0]=="release37"){Console.WriteLine(ReleaseControl37()?"released37":"busy37|"+reason067);return 0;}if(args[0]=="claim37"){ClaimControl37();return 0;}
    if(args[0]=="restore"||args[0]=="verify"){
     if(File.Exists(FilePath("status.json")))State=Json.Deserialize<RemoteState>(DomainConsole.Shared.Readiness231.ReadText061(FilePath("status.json")));else State=new RemoteState{Id=Job.Id};
    if(args[0]=="restore")Restore();else Verify();return 0;
    }
    if(args[0]!="run")return 2;
    if(File.Exists(FilePath("status.json"))){var previous=Json.Deserialize<RemoteState>(DomainConsole.Shared.Readiness231.ReadText061(FilePath("status.json")));if(previous.Status!="Queued")return 0;}
    State=new RemoteState{AgentVersion060=typeof(Program).Assembly.GetName().Version.ToString(),ExecutorPid37=Process.GetCurrentProcess().Id,ExecutorStarted37=Process.GetCurrentProcess().StartTime.ToUniversalTime().ToString("o"),HasUpdateSteps=Job.Steps.Any(s=>s.Kind=="Updates"||s.Kind=="UpdateScan"),SchemaVersion=28,SupportsWuaCancel=true,SupportsImmediateStop=true,Id=Job.Id,Total=Job.Steps.Count,Started=DateTime.UtcNow.ToString("o"),Status="Queued",Stage="Ожидание других заданий"};Save();
    bool bitsTimeout237=false;var diagnostics=new List<string>();using(var mutex=new Mutex(false,ExecutionLane())){
     var admissionClock52=Stopwatch.StartNew();bool owns=false;try{try{while(!(owns=mutex.WaitOne(500))){if(Cancelled()){State.Status="Cancelled";State.Ended=DateTime.UtcNow.ToString("o");Save();return 0;}if(DeferWait52(admissionClock52.Elapsed,"Ожидание собственного исполнителя"))return 0;}}catch(AbandonedMutexException){owns=true;}
      try{ReserveControl37();}catch(Exception coordinationError){State.Status="Failed";State.Error=coordinationError.Message;State.Ended=DateTime.UtcNow.ToString("o");Save();return 1;}
      State.Status="Running";Save();if(Job.AllowUpdateConflict)Log("Пользователь подтвердил выполнение несмотря на конфликт Windows Update. Ограничения самой ОС сохраняются.");using(var heartbeat=new Timer(o=>{try{CheckSearch060();if(File.Exists(FilePath("cancel.flag"))&&!File.Exists(FilePath("stop-now.flag"))){State.StopStatus="AfterCurrent";State.StopMessage="Остановка после текущей команды / обновления запрошена";}if(File.Exists(FilePath("stop-now.flag"))&&CurrentKind!="CMD"&&CurrentKind!="PowerShell"){if(State.StopStatus!="AbortRequested"&&State.StopStatus!="ForceRequired"&&State.StopStatus!="Unconfirmed230"&&string.IsNullOrEmpty(State.Ended)){State.StopStatus="AwaitingSafePoint";State.StopMessage="Остановка запрошена; ожидается безопасная точка встроенной операции";}}Pulse259();}catch{}},null,5000,5000)){
       try{
        if(Cancelled()){State.Status="Cancelled";return 0;}
        if(!Job.AllowUpdateConflict&&!ManualCommands56(Job)&&!Job.QueueAfterWsus&&(Job.ExclusiveMaintenance||Job.OutputChannel=="WSUS"))using(var legacyGate=new Mutex(false,@"Global\DomainConsoleCSharp.Execution")){bool legacy=false;try{try{legacy=legacyGate.WaitOne(0);}catch(AbandonedMutexException){legacy=true;}if(!legacy)throw new Exception("На клиенте выполняется задание старого исполнителя. Дождитесь его завершения; разделение очередей доступно для новых заданий.");}finally{if(legacy)legacyGate.ReleaseMutex();}}
        if(Job.MicrosoftSource&&Job.Steps.Any(s=>(s.Kind=="Updates"||s.Kind=="UpdateScan")))throw new Exception("Separate Microsoft repair and WSUS update jobs.");
        if(!Job.AllowUpdateConflict&&!ManualCommands56(Job)&&!Job.QueueAfterWsus&&(Job.ExclusiveMaintenance||Job.MicrosoftSource)){
         using(var maintenance=new Mutex(false,@"Global\DomainConsoleCSharp.Execution.WSUS")){
          bool taken=false;
          try{
           try{taken=maintenance.WaitOne(0);}catch(AbandonedMutexException){taken=true;}
           if(!taken)throw new Exception("На клиенте выполняется операция WSUS. Обслуживание не начато; дождитесь её завершения.");
           if(Job.WaitForInstaller208){
            if(!WaitForNativeInstaller208(admissionClock52.Elapsed))return 0;
           }else if((bool)Com("Microsoft.Update.Installer").IsBusy){
            throw new Exception("Установщик Windows Update занят. Обслуживание не начато.");
           }
          }finally{if(taken)maintenance.ReleaseMutex();}
         }
        }
        if(Job.QueueAfterWsus){
         Stage("Ожидание завершения Windows Update");
         bool repair=Job.Steps.Any(x=>x.Kind!="Updates"&&x.Kind!="UpdateScan"&&x.Kind!="WsusReport217"&&x.Kind!="ReportOnly066");
         if(!WaitForNativeInstaller208(admissionClock52.Elapsed))return 0;
         if(repair){
          while(true){
           if(Cancelled()){State.Status="Cancelled";return 0;}
           if(DeferWait52(admissionClock52.Elapsed,"Ожидание готовности Windows Update"))return 0;
           var check=Probe066(Readiness231.WaitScript,15);
           if(check=="Ready")break;
           State.ActivityMessage=check;Save();
           var next=admissionClock52.Elapsed+TimeSpan.FromSeconds(Math.Max(10,Job.SampleSeconds234));
           while(!Cancelled()&&admissionClock52.Elapsed<next&&admissionClock52.Elapsed.TotalSeconds<Job.WaitBudgetSeconds52)Thread.Sleep(500);
          }
         }
        }
        if(Job.MicrosoftSource)EnableMicrosoft();
        foreach(var step in Job.Steps){
         if(step.Kind=="PS")step.Kind="PowerShell";
         if(Cancelled()){State.Status="Cancelled";break;}
         State.Step++;CurrentKind=step.Kind;Stage(step.Name);var prefix="step-"+State.Step;var stepResult=new StepResult{Kind=step.Kind,Name=step.Name,Started=DateTime.UtcNow.ToString("o")};
         try{
          if(step.Kind is "WsusRestart217" or "BitsRestart219")
           throw new InvalidOperationException("Автоматический перезапуск общих служб отключён. Проверьте состояние клиента.");
          if(step.Kind=="Updates"){State.UpdateOperationStarted=true;Save();stepResult.ExitCode=Updates(prefix);if(stepResult.ExitCode==0)stepResult.UpdatesFound50=State.UpdateTotal38;}
          else if(step.Kind=="UpdateScan"){State.UpdateOperationStarted=true;Save();stepResult.ExitCode=Updates(prefix,true);if(stepResult.ExitCode==0)stepResult.UpdatesFound50=State.UpdateTotal38;}
          else if(step.Kind=="Diagnostics")stepResult.ExitCode=PowerShell(UpdateLogCode(prefix),prefix,300000);
          else if(step.Kind=="CacheResidueCleanup")stepResult.ExitCode=Run(typeof(Program).Assembly.Location,"cache-cleanup \""+Path.GetDirectoryName(Folder)+"\"",prefix,300000);
          else if(step.Kind=="CacheCleanup"){
           var cacheFile50=FilePath(prefix+".cache-result50.json");if(File.Exists(cacheFile50))File.Delete(cacheFile50);
           stepResult.ExitCode=PowerShell((Job.Manual56&&Job.AllowUpdateConflict?"":Readiness231.MaintenanceScript)+"$dcCacheResult50='"+cacheFile50.Replace("'","''")+"';"+step.Code,prefix,300000);
           if(stepResult.ExitCode==0&&File.Exists(cacheFile50)){try{stepResult.Cache50=Json.Deserialize<CacheResult50>(File.ReadAllText(cacheFile50));}catch(Exception ex){Log("Не удалось прочитать сводку очистки: "+ex.Message);}}
          }
          else if(step.Kind=="ServiceRepair066"){
           if(!(Job.Manual56||Job.Recovery610)||Job.Steps.Count!=1||Job.AutoInstall54||Job.AutoReboot)
            throw new InvalidOperationException("Для перезапуска служб требуется отдельная ручная команда.");
           stepResult.ExitCode=PowerShell((Job.Manual56&&Job.AllowUpdateConflict?"":Readiness231.MaintenanceScript)+step.Code,prefix,240000);
          }
          else if(step.Kind=="ReportOnly066"){
           var policy066=ReadUpdatePolicy54();
           using(var key066=Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate")){
            string status066=Convert.ToString(key066?.GetValue("WUStatusServer",""));
            if(Job.AutoInstall54||Job.AutoReboot||policy066.Item2!=1||string.IsNullOrWhiteSpace(policy066.Item1)||string.IsNullOrWhiteSpace(status066)||
               !policy066.Item1.TrimEnd('/').Equals(Job.ExpectedRegistrationServer157.TrimEnd('/'),StringComparison.OrdinalIgnoreCase)||
               !status066.TrimEnd('/').Equals(Job.ExpectedRegistrationStatusServer157.TrimEnd('/'),StringComparison.OrdinalIgnoreCase))
             throw new InvalidOperationException("Источник отчётности WSUS изменился. Запрос отменён.");
           }
           State.ManagedSource54=true;State.UpdateSource54="WSUS";Save();
           stepResult.ExitCode=ReportUpdateResult(true);
          }
          else if(step.Kind=="WsusReport217"){
           if(Job.InstallScope209 is not {RequestReport215:true}||Job.AutoInstall54)
            throw new InvalidOperationException("Служебное действие требует подтверждённого источника WSUS.");
           VerifyAutomaticInstall209(ReadUpdatePolicy54().Item1,true);
           State.ManagedSource54=true;
           State.UpdateSource54="WSUS";
           Save();
           stepResult.ExitCode=ReportUpdateResult(true);
          }
          else if(step.Kind=="ReportRecovery")stepResult.ExitCode=PowerShell((Job.Manual56&&Job.AllowUpdateConflict?"":Readiness231.MaintenanceScript)+step.Code,prefix,120000);
          else if(step.Kind=="ReportQueueVerify")stepResult.ExitCode=PowerShell(step.Code,prefix,45000);
          else if(step.Kind=="ClientDiagnostics")stepResult.ExitCode=PowerShell("$dcFolder='"+Folder.Replace("'","''")+"';"+step.Code,prefix,120000);
          else if(step.Kind=="DeliveryDiagnostics"){stepResult.ExitCode=PowerShell("$dcFolder='"+Folder.Replace("'","''")+"';"+step.Code,prefix,300000);if(stepResult.ExitCode==0){Report();PowerShell("Get-Service wuauserv,bits,cryptsvc,UsoSvc | Select-Object Name,Status,StartType | Format-Table | Out-String",prefix+"-after-report");}}
          else if(step.Kind=="PowerShell"){int native60;stepResult.ExitCode=NativeProgress60(step.Code,prefix,out native60)?native60:PowerShell(step.Code,prefix);}
          else if(step.Kind=="CMD"&&NativeProgress60(step.Code,prefix,out var cmdNative60))stepResult.ExitCode=cmdNative60;
          else if(step.Kind=="CMD"){
           var file=FilePath(prefix+".cmd");File.WriteAllText(file,step.Code,Encoding.GetEncoding(System.Globalization.CultureInfo.CurrentCulture.TextInfo.OEMCodePage));stepResult.ExitCode=Run("cmd.exe","/d /c \"\""+file+"\"\"",prefix);
          }else throw new Exception("Неподдерживаемый тип команды: "+step.Kind+". Ошибка формата задания; используйте CMD или PowerShell.");
          var nativeFile=FilePath(prefix+".native.json");int nativeCode;if(File.Exists(nativeFile)&&int.TryParse(File.ReadAllText(nativeFile),out nativeCode))stepResult.NativeExitCode=nativeCode;
          if(stepResult.ExitCode==3010){State.RebootRequired=true;stepResult.ExitCode=0;}
         }catch(UpdateObservationTimeout ex){
          stepResult.ExitCode=1;stepResult.Error=State.Error=ex.Message;
          State.Status="InterventionRequired";
          bitsTimeout237=ex.Bits;State.ObserverClosed066=ex.Bits;
          if(bitsTimeout237){
           // The observer owns no Windows transfer. Persist its terminal checkpoint
           // before any further diagnostic calls, even if the notification log is busy.
           State.WaitPhase207=UpdateWaitPhase.None;State.Progress=null;
           State.StopStatus="ObserverClosed237";
           State.Stage="Наблюдение BITS завершено по таймауту";
           State.ActivityMessage=ex.Message;
           stepResult.Ended=State.StageEnded=DateTime.UtcNow.ToString("o");
           lock(Gate){State.Results.Add(stepResult);}
           Save();break;
          }
          Log(ex.Message);
         }
         catch(CommandStopUnconfirmed195 ex){stepResult.ExitCode=1;stepResult.Error=State.Error=ex.Message;State.Status="InterventionRequired";Log(ex.Message);}
         catch(OperationCanceledException) when(Cancelled()){
          stepResult.ExitCode=1;stepResult.Error="Остановлено администратором";State.Status="Cancelled";
          State.StageEnded=DateTime.UtcNow.ToString("o");Save();
         }
         catch(Exception ex){stepResult.ExitCode=1;stepResult.Error=ex.Message+" [HRESULT 0x"+ex.HResult.ToString("X8")+"]";State.Error=stepResult.Error;Log(ex.ToString());}
         if(stepResult.ExitCode!=0&&File.Exists(FilePath(prefix+".failure.txt")))stepResult.Error=File.ReadAllText(FilePath(prefix+".failure.txt"));
         if(stepResult.ExitCode!=0&&!Cancelled()){if(string.IsNullOrWhiteSpace(stepResult.Error))stepResult.Error=!string.IsNullOrWhiteSpace(State.Error)&&(step.Kind=="Updates"||step.Kind=="UpdateScan")?State.Error:"Код завершения: "+ExecutionDiagnosis.Code(stepResult.ExitCode)+". "+ExecutionDiagnosis.Explain(stepResult.ExitCode);State.Error=stepResult.Error;ApplyRecommendation(stepResult.Error);Log(stepResult.Error);}
         stepResult.Ended=DateTime.UtcNow.ToString("o");State.StageEnded=stepResult.Ended;lock(Gate){State.Results.Add(stepResult);}Save();
         if(stepResult.ExitCode!=0&&(!Job.ContinueOnError||ServiceRecovery47.Protected(step.Kind))&&!Cancelled()&&State.Status!="InterventionRequired"){State.Status="Failed";Save();}
         if((step.Kind=="Updates"||step.Kind=="UpdateScan")&&stepResult.ExitCode!=0&&!Cancelled()&&State.Status!="InterventionRequired"){diagnostics.Add(prefix);State.DiagnosticStatus="Pending";Save();}
         if(stepResult.ExitCode!=0&&(!Job.ContinueOnError||ServiceRecovery47.Protected(step.Kind)||State.Status=="InterventionRequired"))break;
        }
        if(Cancelled()&&State.Status!="InterventionRequired")State.Status="Cancelled";
        if(State.Status=="Running")State.Status=State.Results.Any(r=>r.ExitCode!=0)?"CompletedWithErrors":State.RebootRequired?"AwaitingReboot":"Completed";
       }catch(Exception ex){State.Status="Failed";State.Error=ex.Message;Log(ex.ToString());}
       finally{
        if(State.RestoreStatus=="Pending"){try{Restore();}catch(Exception ex){State.RestoreStatus="InterventionRequired";State.Status="InterventionRequired";State.Error=ex.Message;Log(ex.ToString());}}
        if(!string.IsNullOrEmpty(State.ServiceRecoveryError47)){State.Status="InterventionRequired";if(!State.Error.Contains(State.ServiceRecoveryError47))State.Error+="\n"+State.ServiceRecoveryError47;}
        if(!Cancelled()&&!bitsTimeout237&&(State.HasUpdateSteps||Job.AutoReboot||Job.Steps.Any(s=>s.TouchesUpdates))){State.RebootEvidence=RebootEvidence.Collect();}if(State.RebootEvidence!=null&&State.RebootEvidence.Required==true){State.RebootRequired=true;if(State.Status=="Completed")State.Status="AwaitingReboot";}
        State.Ended=DateTime.UtcNow.ToString("o");if(State.Status=="Cancelled"){State.StageEnded=State.Ended;State.DiagnosticStatus="NotRequested";State.StopStatus="Stopped";State.StopMessage="Задание остановлено администратором";}Save();

        if(bitsTimeout237){
         lock(Gate){WriteJson("status.json",State);}
         try{Log(State.Error);}catch(IOException){}
        }
        if(Job.AutoReboot&&State.RebootRequired&&(State.Status=="Completed"||State.Status=="AwaitingReboot")&&State.RestoreStatus!="InterventionRequired"){
         PowerShell("$os=Get-CimInstance Win32_OperatingSystem;$now=[DateTime]::UtcNow;@{RequestedUtc=$now.ToString('o');DueUtc=$now.AddSeconds(900).ToString('o');BeforeBootUtc=$os.LastBootUpTime.ToUniversalTime().ToString('o')}|ConvertTo-Json -Compress|Set-Content -Encoding UTF8 -LiteralPath '"+FilePath("reboot-plan.json").Replace("'","''")+"'", "reboot-plan");
         if(Run("shutdown.exe","/r /t 900 /c \"Domain Console: maintenance completed. Reboot in 15 minutes.\"","reboot")==0){State.AutoRebootDueUtc=DateTime.UtcNow.AddSeconds(900).ToString("o");State.Status="RebootScheduled";Save();}
        }
       }
      }
     }finally{if(owns)mutex.ReleaseMutex();}
    }
    foreach(var prefix in diagnostics){
     if(Cancelled()){if(State.DiagnosticStatus=="Pending"){State.DiagnosticStatus="NotRequested";Save();}break;}
     CollectUpdateDiagnostics(prefix);
    }
    if(!File.Exists(FilePath("shared060.flag")))ClientCleanup.RemoveLaunchTask(Job.Id);
    return 0;
   }catch(Exception ex){try{Log(ex.ToString());}catch{}Console.Error.WriteLine(ex);return 1;}
  }
 }
}



