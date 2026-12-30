using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using DomainConsole.Shared;
namespace DomainConsole.Agent {
 [ComVisible(true),Guid("88aee058-d4b0-4725-a2f1-814a67ae964c"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]public interface ISearchDone {void Invoke([MarshalAs(UnmanagedType.Interface)]object job,[MarshalAs(UnmanagedType.Interface)]object args);}
 [ComVisible(true),Guid("77254866-9f5b-4c8e-b9e2-c77a8530d64b"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]public interface IDownloadDone {void Invoke([MarshalAs(UnmanagedType.Interface)]object job,[MarshalAs(UnmanagedType.Interface)]object args);}
 [ComVisible(true),Guid("45f4f6f3-d602-4f98-9a8a-3efa152ad2d3"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]public interface IInstallDone {void Invoke([MarshalAs(UnmanagedType.Interface)]object job,[MarshalAs(UnmanagedType.Interface)]object args);}
 [ComVisible(true),Guid("8c3f1cdd-6173-4591-aebd-a56a53ca77c1"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]public interface IDownloadChanged {void Invoke([MarshalAs(UnmanagedType.Interface)]object job,[MarshalAs(UnmanagedType.Interface)]object args);}
 [ComVisible(true),Guid("e01402d5-f8da-43ba-a012-38894bd048f1"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]public interface IInstallChanged {void Invoke([MarshalAs(UnmanagedType.Interface)]object job,[MarshalAs(UnmanagedType.Interface)]object args);}
 [ComVisible(true),ClassInterface(ClassInterfaceType.None)]public sealed class UpdateCallback:ISearchDone,IDownloadDone,IInstallDone,IDownloadChanged,IInstallChanged {public void Invoke(object job,object args) {}}
 internal static partial class Program {
  static void ApplyRecommendation(string text){if(ExecutionDiagnosis.MemoryError(text)){State.Recommendation=ExecutionDiagnosis.Recommend(unchecked((int)0x8007000E));State.RecommendationAction="Memory";return;}var match=System.Text.RegularExpressions.Regex.Match(text,@"(?i)(?:0x|\[)(8[0-9a-f]{7})");if(!match.Success)return;uint code;if(!uint.TryParse(match.Groups[1].Value,System.Globalization.NumberStyles.HexNumber,null,out code))return;string advice=ExecutionDiagnosis.Recommend(unchecked((int)code));if(advice.Length==0)return;State.Recommendation="Относится к сбою: "+text+Environment.NewLine+advice;State.RecommendationAction=code==0x80246002||code==0x80240034||code==0x80070570||code==0x8007000D?"Download":"Diagnosis";}
  static int SearchRetries237=>Math.Min(20,Math.Max(0,Job.SearchRetries237));
  static DateTime searchDeadline37;
  // Only the search owns this deadline. Disarm before any download, install or recovery.
  static long searchLimit060;
  static void ArmSearch060(){
   if(Job.MicrosoftSource||State.RestoreStatus=="Pending"||!string.IsNullOrEmpty(State.ServiceRecoveryError47))return;
   var limit=DateTime.UtcNow.AddMinutes(Math.Max(1,Math.Min(120,Job.SearchTimeoutMinutes37)))
     .AddSeconds(Math.Max(10,Math.Min(600,Job.AbortSeconds234))+15);
   Interlocked.Exchange(ref searchLimit060,limit.Ticks);
  }
  static void DisarmSearch060(){
   // If the heartbeat claimed a stalled search, never hand it off to installation.
   if(Interlocked.Exchange(ref searchLimit060,0)==-1)
    throw new OperationCanceledException("Срок завершения поиска истёк.");
  }
  static void CheckSearch060(){
   long due=Interlocked.Read(ref searchLimit060);
   if(due<=0)return;
   var now=DateTime.UtcNow;
   if(File.Exists(FilePath("stop-now.flag"))&&due>now.AddSeconds(12).Ticks){
    Interlocked.CompareExchange(ref searchLimit060,now.AddSeconds(12).Ticks,due);return;
   }
   if(now.Ticks<due||Interlocked.CompareExchange(ref searchLimit060,-1,due)!=due)return;
   try{
    State.StopStatus="Unconfirmed230";
    State.Status="InterventionRequired";
    State.StageEnded=State.Ended=now.ToString("o");
    State.Progress=null;State.ProgressValue="";State.NextObservation230="";
    State.StopMessage="Исполнитель завершает работу. Исход поиска Windows Update не подтверждён.";
    if(string.IsNullOrEmpty(State.Error))State.Error=State.StopMessage;
    if(State.DiagnosticStatus=="Pending")State.DiagnosticStatus="NotRequested";
    Save();
   }finally{Environment.Exit(124);}
  }
  sealed class SearchTimeout37 : TimeoutException {
   public SearchTimeout37(string message):base(message){}
  }
  static dynamic SearchForRegistration157(dynamic search,Action checkReady,Action waitBeforeRetry){
   checkReady();
   try{return SearchWithRetry(search);}
   catch(SearchTimeout37){
    Log("Срок поиска истёк. Предыдущий поиск завершён; контрольный поиск WSUS будет повторён один раз.");
    State.StopStatus="";State.StopMessage="";
    waitBeforeRetry();
    if(Cancelled())throw new OperationCanceledException("Повторный поиск отменён администратором.");
    checkReady();
    return SearchWithRetry(search);
   }
  }
  static void WaitForRegistrationSearch157(){
   Stage("Перерегистрация WSUS · ожидание повторного поиска");
   for(int seconds=0;seconds<60&&!Cancelled();seconds++)Thread.Sleep(1000);
  }
  static void CheckRegistrationReady157(){
   var policy=ReadUpdatePolicy54();
   using(var root=Microsoft.Win32.RegistryKey.OpenBaseKey(Microsoft.Win32.RegistryHive.LocalMachine,
    Environment.Is64BitOperatingSystem?Microsoft.Win32.RegistryView.Registry64:Microsoft.Win32.RegistryView.Registry32))
   using(var update=root.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate"))
   using(var settings=root.OpenSubKey(@"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate")){
    var id=Convert.ToString(update?.GetValue("SusClientId"));
    var status=Convert.ToString(settings?.GetValue("WUStatusServer"))??"";
    if(!Guid.TryParse(id,out var actual)||actual!=Job.ExpectedRegistrationId157||policy.Item2!=1||
       !policy.Item1.TrimEnd('/').Equals(Job.ExpectedRegistrationServer157.TrimEnd('/'),StringComparison.OrdinalIgnoreCase)||
       !status.TrimEnd('/').Equals(Job.ExpectedRegistrationStatusServer157.TrimEnd('/'),StringComparison.OrdinalIgnoreCase))
     throw new InvalidOperationException("Идентичность клиента или политика WSUS изменилась. Контрольный поиск не запущен.");
   }
   if((bool)Com("Microsoft.Update.Installer").IsBusy||RebootEvidence.Collect().Required!=false)
    throw new InvalidOperationException("Готовность Windows Update не подтверждена. Контрольный поиск не запущен.");
  }
  static dynamic SearchWithRetry(dynamic search){var begun=DateTime.UtcNow;searchDeadline37=begun.AddMinutes(Math.Max(1,Math.Min(120,Job.SearchTimeoutMinutes37)));State.AbortRequested230="";State.SearchSettled230=false;State.NextObservation230="";State.SearchStarted225=begun.ToString("o");State.SearchDeadline225=searchDeadline37.ToString("o");for(int attempt=0;;attempt++){if(DateTime.UtcNow>=searchDeadline37)throw new SearchTimeout37("Превышен общий срок поиска; новая попытка не запускалась.");if(Cancelled())throw new OperationCanceledException("Поиск отменён администратором.");State.SearchAttempt259=attempt+1;State.SearchLimit259=1+SearchRetries237;Stage((Job.UpdateSource54=="WindowsUpdate"?"Windows Update":Job.UpdateSource54=="WSUS"?"WSUS":"Windows Update · по политике")+" · поиск обновлений · попытка "+(attempt+1)+" / "+(1+SearchRetries237));try{return AsyncSearch(search);}catch(Exception ex){if(Cancelled())throw new OperationCanceledException("Поиск отменён администратором.");if(unchecked((uint)ex.HResult)!=0x80244010||attempt>=SearchRetries237)throw;int seconds=Math.Max(1,Math.Min(10000,Job.SearchWait237[Math.Min(attempt,2)]));Log("0x80244010: достигнут лимит обменов с WSUS за один поиск. Кэш сохраняется; повтор через "+seconds+" сек.");Stage("WSUS · ожидание повторного поиска");for(int remaining=seconds;remaining>0;remaining--){if(DateTime.UtcNow>=searchDeadline37)throw new SearchTimeout37("Превышен общий срок поиска; повтор не запускался.");if(Cancelled())throw new OperationCanceledException("Повторный поиск отменён администратором.");State.ActivityMessage="Лимит обменов WSUS (0x80244010). Повтор через "+remaining+" сек · следующая попытка "+(attempt+2)+" / "+(1+SearchRetries237);Pulse259();Thread.Sleep(1000);}}}}
  static string ExecutionLane()=>(Job.AllowUpdateConflict||Job.IndependentControl||ManualCommands56(Job))?@"Global\DomainConsoleCSharp.Execution.Override."+Job.Id:@"Global\DomainConsoleCSharp.Execution."+(Job.Steps.Count>0&&Job.Steps.All(s=>s.Kind=="ClientDiagnostics"||s.Kind=="DeliveryDiagnostics"||s.Kind=="Diagnostics"||s.Code.Contains("$dcUpdateWizard=$true"))?"Diagnostics":(Job.QueueAfterWsus||Job.OutputChannel=="WSUS"||Job.MicrosoftSource||Job.ExclusiveMaintenance||Job.Steps.Any(s=>s.Kind=="Updates"||s.Kind=="UpdateScan"||s.Kind=="CacheCleanup"||s.Kind=="ReportRecovery")?"WSUS":"Commands"));
  static void MarkAction060(string action){
   State.LastAction060=action;State.ActionUtc060=DateTime.UtcNow.ToString("o");
  }
  static bool assignedSearch612;
  static dynamic AsyncSearch(dynamic search){
   if(Cancelled())throw new OperationCanceledException();
   var callback=new UpdateCallback();
   MarkAction060("Вызов BeginSearch · попытка "+State.SearchAttempt259);
   dynamic operation=search.BeginSearch("IsInstalled=0 and IsHidden=0 and DeploymentAction='Installation'"+(assignedSearch612?" and IsAssigned=1":""),callback,null);
   MarkAction060("Начало поиска подтверждено WUA · попытка "+State.SearchAttempt259);
   try{
    try{WaitUpdate(operation,"Поиск");}
    catch(TimeoutException){if((bool)operation.IsCompleted)try{search.EndSearch(operation);}catch{}throw;}
    MarkAction060("Получение результата EndSearch");
    var result=search.EndSearch(operation);
    MarkAction060("Результат поиска получен");return result;
   }finally{operation.CleanUp();GC.KeepAlive(callback);}
  }
  sealed class DownloadProgressTimeout223 : TimeoutException {
   public DownloadProgressTimeout223() : base("Прогресс фоновой загрузки WSUS не подтверждён. WUA подтвердил завершение операции."){}
  }
  static dynamic AsyncDownload(dynamic downloader){
   var callback=new UpdateCallback();
   dynamic operation=downloader.BeginDownload(callback,callback,null);
   try{
    try{WaitUpdate(operation,"Скачивание");}
    catch(DownloadProgressTimeout223){
     try{
      dynamic result=downloader.EndDownload(operation);
      dynamic item=result.GetUpdateResult(0);
      State.RecoveryDetail068="EndDownload · ResultCode="+item.ResultCode+" · HRESULT "+ExecutionDiagnosis.Code((int)item.HResult);
      Log(State.RecoveryDetail068);
      if((int)item.ResultCode==2&&(int)item.HResult==0)return result;
     }catch(Exception ex){Log("Завершение остановленного скачивания: "+ex.Message);}
     throw;
    }
    return downloader.EndDownload(operation);
   }finally{
    if((bool)operation.IsCompleted)operation.CleanUp();
    GC.KeepAlive(callback);
   }
  }
  sealed class UpdateInstallerBusy : Exception {}
  static dynamic AsyncInstall(dynamic installer,Action started612=null){
   if((bool)installer.IsBusy)throw new UpdateInstallerBusy();
   var callback=new UpdateCallback();
   dynamic operation;
   try{operation=installer.BeginInstall(callback,callback,null);}
   catch(Exception ex) when(ex.HResult==OperationInProgress){throw new UpdateInstallerBusy();}
   try{started612?.Invoke();WaitUpdate(operation,"Установка");return installer.EndInstall(operation);}
   finally{operation.CleanUp();GC.KeepAlive(callback);}
  }
  // Keep the COM job and the WSUS execution lane until WUA actually completes.
  // Never call EndSearch/CleanUp on an outstanding BeginSearch.
  static string ProbeSearch230(){
   var flags=RebootEvidence.Collect();
   State.RebootEvidence=flags;
   bool? busy=null;
   try{busy=(bool)Com("Microsoft.Update.Installer").IsBusy;}catch(COMException e){Log("WUA · не удалось проверить занятость установщика · 0x"+e.HResult.ToString("X8"));}
   return (busy==true?"Установщик занят":busy==false?"Установщик свободен":"Занятость не подтверждена")+
    (flags.Required==true?" · требуется перезагрузка":flags.Required==false?" · перезагрузка не требуется":" · флаги не подтверждены");
  }
  static void WaitUpdate(dynamic operation,string phase,TimeSpan? fixtureStall223=null,
                         TimeSpan? abortGrace230=null,Func<string> probe230=null){
   var nextObservation=DateTime.MinValue;
   var grace230=abortGrace230??TimeSpan.FromSeconds(Math.Max(1,Job.AbortSeconds234));
   TimeSpan? scopedStall=phase=="Скачивание"&&Job.InstallScope209 is {RequestReport215:true,DownloadKeys223.Count:>0}?
    fixtureStall223??TimeSpan.FromMinutes(Math.Max(1,Math.Min(120,Job.StallMinutes))):(TimeSpan?)null;
   bool downloadTimedOut=false;
   var scopedMovement=Stopwatch.StartNew();
   long confirmedBytes=0;
   int confirmedPercent=0;
   long bytes=-1,lastBytes=0;DateTime sample=DateTime.UtcNow;int percent=-1;DateTime movement=DateTime.UtcNow;DateTime? abort=null;bool diagnosed=false,timedOut37=false;Task<Action> diagnostic=null;var timer=Stopwatch.StartNew();
   while(!(bool)operation.IsCompleted){
    if(phase=="Поиск"&&searchDeadline37!=default(DateTime)&&DateTime.UtcNow>=searchDeadline37&&!abort.HasValue){timedOut37=true;try{operation.RequestAbort();State.StopStatus="AbortRequested";State.StopMessage="Превышен срок поиска; отмена WUA запрошена, ожидается подтверждение";}catch(Exception ex){State.StopStatus="AwaitingSafePoint";State.StopMessage="Превышен срок поиска; WUA не принял отмену: "+ex.Message+". Клиент остаётся занят";}abort=DateTime.UtcNow;Save();}
    if(phase=="Скачивание"&&!abort.HasValue&&File.Exists(FilePath("release-wua610.txt"))){
     try{
      var request610=File.ReadAllText(FilePath("release-wua610.txt"));
      if(request610==State.Id+"|"+State.StageStarted&&State.Stage.StartsWith("Скачивание ·",StringComparison.Ordinal)){
       File.WriteAllText(FilePath("stop-now.flag"),request610);
       Log("Отмена текущего скачивания WUA по запросу оператора. Команды BITS не отправлялись.");
      }
     }catch(IOException e){Log("Ожидание WUA · "+e.Message);}
    }
    if(File.Exists(FilePath("stop-now.flag"))&&!abort.HasValue){try{operation.RequestAbort();State.StopStatus="AbortRequested";State.StopMessage="WUA принял запрос отмены; ожидается завершение текущей операции";}catch(Exception ex){State.StopStatus="AwaitingSafePoint";State.StopMessage="Запрос отмены WUA не принят: "+ex.Message;}abort=DateTime.UtcNow;Save();}
    if((phase=="Поиск"||phase=="Скачивание")&&abort.HasValue){
     State.AbortRequested230=abort.Value.ToString("o");
     if(DateTime.UtcNow-abort.Value>=grace230){
      if(DateTime.UtcNow>=nextObservation){
       State.StopStatus="Unconfirmed230";
       State.StopMessage="Отмена WUA не подтверждена";
       State.Progress=null;State.ProgressValue="";State.TransferText="";
       State.Stage="Отмена WUA не подтверждена";
       State.Recommendation="";State.RecommendationAction="";
       try{State.ActivityMessage=phase=="Поиск"?(probe230??ProbeSearch230)():"Передача ещё не завершена · повтор не запускается";}
       catch(Exception ex){State.ActivityMessage="Состояние клиента не подтверждено · "+ex.Message;}
       nextObservation=DateTime.UtcNow.AddSeconds(Math.Max(1,Job.RecheckSeconds234));
       State.NextObservation230=nextObservation.ToString("o");
       Save();
      }
      Thread.Sleep(probe230==null?3000:50);
      continue;
     }
    }
    bool measuredDownload=false;bool observed068=false;
    try{if(phase!="Поиск"){dynamic progress=operation.GetProgress();int current=(int)progress.PercentComplete;long transferred=phase=="Скачивание"?Convert.ToInt64(progress.TotalBytesDownloaded):-1;if(current!=percent||transferred!=bytes){percent=current;bytes=transferred;movement=DateTime.UtcNow;State.LastMovementUtc=movement.ToString("o");State.LastProgressUtc=State.LastMovementUtc;}State.Progress=current>=0&&current<=100?current:(int?)null;State.ProgressValue=current>=0&&current<=100?current.ToString():"";if(phase=="Скачивание"){long total=Convert.ToInt64(progress.TotalBytesToDownload);observed068=bytes>=0&&bytes<total;measuredDownload=bytes>=0&&bytes<total&&current>=0&&current<100;
     if((measuredDownload||total<=0)&&scopedStall.HasValue&&(bytes>confirmedBytes||current>confirmedPercent&&current<=100)){
      confirmedBytes=Math.Max(confirmedBytes,bytes);confirmedPercent=Math.Max(confirmedPercent,current);
      scopedMovement.Restart();
     }
     double seconds=Math.Max(0.1,(DateTime.UtcNow-sample).TotalSeconds);double speed=Math.Max(0,bytes-lastBytes)/seconds/1024.0;State.TransferText=bytes>total||current>100?string.Format("WUA: объём передачи {0:F1} МБ; ожидаемый размер {1:F1} МБ · прогресс уточняется (возможна повторная передача)",bytes/1048576.0,total/1048576.0):string.Format("Скачано {0:F1} / {1:F1} МБ · {2:F1} КБ/с (последний замер)",bytes/1048576.0,total/1048576.0,speed);sample=DateTime.UtcNow;lastBytes=bytes;}}}catch(Exception ex){State.ActivityMessage="Промежуточный прогресс WUA недоступен: "+ex.Message;}
    if(download068!=null&&!abort.HasValue&&!(bool)operation.IsCompleted){
     download068.Progress(bytes,observed068);
     if(download068.Moved){scopedMovement.Restart();movement=DateTime.UtcNow;}
    }
    // Compatibility deadline for old background jobs. Missing telemetry is
    // never proof of a stalled transfer. Allow time for a targeted recovery.
    if(scopedStall.HasValue&&!abort.HasValue&&(measuredDownload||fixtureStall223.HasValue)&&scopedMovement.Elapsed>=
       (download068==null?scopedStall.Value:scopedStall.Value+TimeSpan.FromMinutes(Job.RecoverMinutes068*2))){
     downloadTimedOut=true;abort=DateTime.UtcNow;
     try{
      operation.RequestAbort();State.StopStatus="AbortRequested";
      State.StopMessage="У фоновой загрузки WSUS нет прогресса · ожидается подтверждение отмены WUA";
     }catch(Exception ex){
      State.StopStatus="AwaitingSafePoint";
      State.StopMessage="WUA не принял остановку фоновой загрузки: "+ex.Message;
     }
    }
    bool monthlyPlateau=string.IsNullOrEmpty(State.Error)&&phase=="Установка"&&State.Progress==24&&(State.Stage.IndexOf("Накопительное",StringComparison.OrdinalIgnoreCase)>=0||State.Stage.IndexOf("Cumulative",StringComparison.OrdinalIgnoreCase)>=0);if(monthlyPlateau){State.ActivityMessage="Windows пока не обновляет процент установки. Для месячных обновлений длительная пауза на 24% возможна; перезапуск служб не предлагается.";State.Recommendation="";State.RecommendationAction="";}
    int stall=Math.Max(1,Math.Min(120,Job.StallMinutes));if(phase!="Поиск"&&!monthlyPlateau&&DateTime.UtcNow-movement>TimeSpan.FromMinutes(stall)){State.ActivityMessage="Продвижение "+phase.ToLowerInvariant()+" не подтверждено "+(int)(DateTime.UtcNow-movement).TotalMinutes+" мин. Агент отвечает; это не доказательство зависания.";if(!diagnosed){diagnosed=true;diagnostic=Task.Run(()=>StallDiagnostic(State.Stage,State.StageStarted));}}else if(State.ActivityMessage.StartsWith("Продвижение"))State.ActivityMessage="";
    if(phase=="Поиск"){State.Progress=null;State.ActivityMessage="Поиск выполняется "+(int)timer.Elapsed.TotalMinutes+" мин; Windows не предоставляет процент выполнения. Агент отвечает."+(searchDeadline37!=default(DateTime)?" Срок поиска: "+Math.Max(1,Math.Min(120,Job.SearchTimeoutMinutes37))+" мин, включая повторы.":"");State.Recommendation="";State.RecommendationAction="";}
    if(abort.HasValue&&DateTime.UtcNow-abort.Value>TimeSpan.FromSeconds(30)&&State.ForceCandidatePid>0){State.StopStatus="ForceRequired";State.StopMessage="Отмена запрошена, MRT не завершён. Доступно отдельное принудительное прерывание MRT после подтверждения.";}
    if(diagnostic!=null&&diagnostic.Status==TaskStatus.RanToCompletion){diagnostic.Result();diagnostic=null;}
    if(File.Exists(FilePath("force-stop.flag"))&&State.ForceCandidatePid>0){try{var p=Process.GetProcessById(State.ForceCandidatePid);if(MrtParentMatches(p.Id)&&p.ProcessName.Equals("MRT",StringComparison.OrdinalIgnoreCase)&&p.StartTime.ToUniversalTime().ToString("o")==State.ForceCandidateStarted){p.Kill();Log("Администратор подтвердил принудительное завершение MRT PID "+p.Id);State.ForceCandidatePid=0;State.StopMessage="MRT принудительно завершён; ожидается результат WUA, успех установки не подтверждён";Save();}}catch(Exception ex){Log("MRT не завершён: "+ex.Message);}File.Delete(FilePath("force-stop.flag"));}
    Pulse259();Thread.Sleep(1000);
   }
   if(phase=="Поиск"&&abort.HasValue){
    State.SearchSettled230=timedOut37&&!Cancelled();
    State.NextObservation230="";
    State.StopStatus="";State.StopMessage="";
    State.Stage="Завершение поиска WUA подтверждено";
   }
   if(phase=="Скачивание"&&abort.HasValue){State.StopStatus="";State.NextObservation230="";State.StopMessage="";}
   // The end of this operation invalidates any late diagnostic result.
   if(downloadTimedOut&&!Cancelled()){
    State.StopStatus="";State.StopMessage="";State.ActivityMessage="";
    throw new DownloadProgressTimeout223();
   }
   State.ActivityMessage="";State.Recommendation="";State.RecommendationAction="";if(timedOut37)throw new SearchTimeout37(Job.ExpectedRegistrationId157==Guid.Empty?"Превышен срок поиска. Завершение операции WUA подтверждено.":"Превышен срок поиска. Завершение операции WUA подтверждено.");
  }
  static bool MrtParentMatches(int pid){try{using(var q=new System.Management.ManagementObjectSearcher("SELECT ParentProcessId FROM Win32_Process WHERE ProcessId="+pid)){foreach(System.Management.ManagementObject row in q.Get()){int parent=Convert.ToInt32(row["ParentProcessId"]);using(var pq=new System.Management.ManagementObjectSearcher("SELECT Name,CommandLine FROM Win32_Process WHERE ProcessId="+parent)){foreach(System.Management.ManagementObject p in pq.Get())if(Convert.ToString(p["Name"]).StartsWith("Windows-KB890830",StringComparison.OrdinalIgnoreCase)&&Convert.ToString(p["CommandLine"]).IndexOf("SoftwareDistribution",StringComparison.OrdinalIgnoreCase)>=0)return true;}}}return false;}catch{return false;}}
  static Action StallDiagnostic(string stage,string stageStarted){try{bool mrt=false;
   var candidates=Process.GetProcessesByName("MRT").Where(p=>p.StartTime.ToUniversalTime()>=DateTime.Parse(stageStarted).ToUniversalTime().AddSeconds(-10)).ToArray();double cpu=0;int pid=0;string started="";if(candidates.Length==1&&stage.Contains("KB890830")&&MrtParentMatches(candidates[0].Id)){pid=candidates[0].Id;cpu=candidates[0].TotalProcessorTime.TotalSeconds;started=candidates[0].StartTime.ToUniversalTime().ToString("o");Thread.Sleep(15000);try{var again=Process.GetProcessById(pid);if(again.StartTime.ToUniversalTime().ToString("o")==started&&again.TotalProcessorTime.TotalSeconds==cpu){mrt=true;}}catch{}}
   string script="$ProgressPreference='SilentlyContinue';'## Диагностика долгой операции';Get-Date -Format 'dd.MM.yyyy HH:mm:ss zzz';Get-CimInstance Win32_Process -Filter \"Name='MRT.exe' OR Name='MsMpEng.exe' OR Name='TiWorker.exe'\"|Select-Object Name,ProcessId,ParentProcessId,CreationDate|Format-Table;foreach($log in @('System','Application')){Get-WinEvent -FilterHashtable @{LogName=$log;StartTime=(Get-Date).AddHours(-2);Id=7031,7034,1000,1001} -MaxEvents 100 -ErrorAction SilentlyContinue|Where-Object {$_.Message -match 'MsMpEng|Defender|Защитник'}|Select-Object -First 8 TimeCreated,Id,Message|Format-List};$p=Join-Path $env:windir 'debug\\mrt.log';if(Test-Path $p){Get-Item $p|Select-Object LastWriteTime,Length;Get-Content $p -Tail 25}";
   int code=PowerShell(script,"stall-diagnostics",15000);var path=FilePath("stall-diagnostics.out");string text=File.Exists(path)?File.ReadAllText(path):"";return ()=>{if(mrt&&MrtParentMatches(pid)){State.ForceCandidatePid=pid;State.ForceCandidateStarted=started;}State.Recommendation="Откройте диагностику долгой операции; проверьте текущий установщик и доступ к источникам. Очистка кэша при установке не рекомендуется.";State.RecommendationAction="Diagnosis";
   if(text.Contains("MsMpEng.exe")&&text.Contains("c0000005")){State.RecommendationAction="Defender";State.Recommendation="Обнаружены падения Defender (MsMpEng.exe). Предлагается диагностика Defender, затем при подтверждённом сбое откат или сброс платформы после завершения установки; связь с ожиданием установки требует проверки. Очистка кэша не рекомендована.";}
   if(text.Contains("Failed to submit MAPS report"))State.Recommendation+=" MRT сообщил о тайм-ауте отправки MAPS: проверьте доступ фонового процесса к Microsoft через Kerio. Это не ошибка доставки отчёта WSUS.";if(code!=0)State.Recommendation+=" Сбор диагностики неполный.";Save();};
  }catch(Exception ex){return ()=>{State.Recommendation="Диагностику ожидания получить не удалось: "+ex.Message;Save();};}}
 }
}


