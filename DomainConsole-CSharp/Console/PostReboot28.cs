using DomainConsole.Shared;
using System.Windows;
using System.Windows.Controls;
namespace DomainConsole;
public sealed class RebootPlan {public string DispatchUtc {get;set;}="";public int? DispatchExitCode {get;set;}public string DispatchError {get;set;}="";public bool Cancelled {get;set;}public string RequestedUtc {get;set;}="";public string DueUtc {get;set;}="";public string BeforeBootUtc {get;set;}="";}
public sealed class PostRebootSettings {public int ProbeSeconds {get;set;}=60;public int SettleSeconds {get;set;}=120;public bool Scan {get;set;}}
public partial class MainWindow {
 PostRebootSettings postReboot=Store.Read("post-reboot-settings.json",new PostRebootSettings());
 void RegisterRebootPlan(RemoteJob? job,ComputerRow row,PollResult data){if(job==null)return;if(data.RebootPlan==null)return;bool header=job.Name=="Перезагрузка текущего компьютера";if(!header&&data.State?.Status!="RebootScheduled")return;
  if(header&&rebootWatches.TryGetValue(row.Host,out var prior067)&&prior067.JobId!=job.Id&&
     History.IndexOf(job)>History.ToList().FindIndex(j=>j.Id==prior067.JobId))return;
  if(!rebootWatches.TryGetValue(row.Host,out var watch)||watch.JobId!=job.Id){if(rebootWatches.TryGetValue(row.Host,out var existing)&&existing.JobId!=job.Id&&DateTimeOffset.TryParse(existing.RequestedUtc,out var newer)&&DateTimeOffset.TryParse(data.RebootPlan.RequestedUtc,out var older)&&newer>older)return;WatchReboot(job,row.Host,0);watch=rebootWatches[row.Host];}
  if(watch.Done||watch.ReadyAfter!=default)return;
  var plan=data.RebootPlan;watch.DispatchUtc=plan.DispatchUtc;watch.DispatchExitCode=plan.DispatchExitCode??(!header&&data.State?.Status=="RebootScheduled"?0:null);watch.DispatchError=plan.DispatchError;
  if(plan.Cancelled){watch.Done=true;watch.Phase="Перезагрузка отменена до отправки команды";watch.LastError="";QueueWrite236("reboot-watches.json",rebootWatches);return;}
  if(plan.DispatchExitCode is not null and not 0||plan.DispatchError.Length>0){watch.Done=true;watch.Phase="Команда перезагрузки не принята";watch.LastError=plan.DispatchError.Length>0?plan.DispatchError:"shutdown: код "+plan.DispatchExitCode;QueueWrite236("reboot-watches.json",rebootWatches);return;}
  if(watch.Confirmed){QueueWrite236("reboot-watches.json",rebootWatches);return;}if(!DateTimeOffset.TryParse(plan.RequestedUtc,out _)||!DateTimeOffset.TryParse(plan.DueUtc,out var due)||!DateTimeOffset.TryParse(data.ClientUtc,out var now))return;
  watch.RequestedUtc=plan.RequestedUtc;watch.BeforeBootUtc=plan.BeforeBootUtc;watch.ExpectedUtc=DateTimeOffset.UtcNow.AddSeconds((due-now).TotalSeconds);watch.Confirmed=true;watch.Scan=job.ScanAfterReboot;watch.ExplicitScan51=job.ExplicitRebootScan51;watch.Phase="Ожидается назначенная перезагрузка";watch.Next=watch.ExpectedUtc.AddSeconds(Math.Max(15,postReboot.ProbeSeconds));watch.Until=watch.ExpectedUtc+Limits234.Hours("bootHours");QueueWrite236("reboot-watches.json",rebootWatches);
 }
 async Task TryResetRebootPoll51(string host,RebootWatch watch,TargetRecord target,Func<TargetRecord,Task<string>>? reset=null){
  if(TransportBudget41.Paused||watch.Done||!watch.Confirmed||watch.PollResetAttempted51||watch.ExpectedUtc>DateTimeOffset.UtcNow||!repairingCollectors47.Add(host))return;
  var generation=PollingControl43.Token;
  bool Current51()=>!closing&&!TransportBudget41.Paused&&!generation.IsCancellationRequested&&!watch.Done&&CurrentEndpoint(target)&&rebootWatches.TryGetValue(host,out var current)&&ReferenceEquals(current,watch);
  try{
   if(!Current51())return;
   watch.PollResetAttempted51=true;QueueWrite236("reboot-watches.json",rebootWatches);
   Event31(host,"reboot-poll51","reset","Восстановление опроса после перезагрузки","Info","Одна попытка штатного сброса собственного сборщика; установки не останавливаются.",scope:watch.JobId);
   var recovered53=await RecoverCollectorStatus53(target,reset);
   if(!Current51())return;
   AllowStatusRetry53(host);
   if(recovered53!=null){ReadSucceeded34(host,"флаги и аптайм");ApplyClientSnapshot(host,recovered53);watch.Phase="Сборщик восстановлен · свежий статус получен";watch.LastError="";watch.Next=DateTimeOffset.UtcNow;}
   else{watch.Phase="Сборщик сброшен · ожидается свежая проверка";watch.LastError="Свежий результат пока не получен";watch.Next=DateTimeOffset.UtcNow.AddMinutes(2);}
  }catch(Exception ex){if(Current51()){watch.LastError="Автоматический сброс опроса не подтверждён: "+ShortConnectionError(ex.Message);watch.Phase="Требуется восстановление опроса";Event31(host,"reboot-poll51","failed",watch.Phase,"Warning",watch.LastError,scope:watch.JobId);}}
  finally{repairingCollectors47.Remove(host);QueueWrite236("reboot-watches.json",rebootWatches);}
 }
 static string RebootHeadline51(RebootWatch w,DateTimeOffset now){
  if(!w.Confirmed)return "Назначение перезагрузки ещё не подтверждено клиентом";
  if(w.ReadyAfter!=default)return "Новая загрузка подтверждена · "+(now<w.ReadyAfter?"готовность служб после "+ScenarioTime215(w.ReadyAfter):
   (w.LastError.Length>0?w.LastError:"проверка состояния")+" · до "+ScenarioTime215(w.ReadyAfter.Add(Limits234.Minutes("ready"))));
  if(w.ExpectedUtc>now){var left=w.ExpectedUtc-now;return "Перезагрузка назначена · через "+(left.TotalHours>=1?((int)left.TotalHours).ToString("00")+":":"")+left.Minutes.ToString("00")+":"+left.Seconds.ToString("00");}

  return w.Overdue?w.Phase:"Ожидается ответ после перезагрузки";
 }
 // Fresh snapshots from either manual recovery or the normal poll advance the
 // same checkpoint. No new remote work is launched from snapshot presentation.
 internal static DateTimeOffset Settle062(RebootSnapshot snapshot,int seconds,DateTimeOffset now){
  double remaining=Math.Clamp(seconds,0,1800);
  if(DateTimeOffset.TryParse(snapshot.BootUtc,out var boot)&&DateTimeOffset.TryParse(snapshot.CollectedUtc,out var at)&&
     at>=boot&&at<=now.AddMinutes(1)&&at>=now.AddMinutes(-5))
   remaining=Math.Max(0,remaining-(at-boot).TotalSeconds);
  return now.AddSeconds(remaining);
 }
 bool Returning062(string host){
  if(!rebootWatches.TryGetValue(host,out var watch)||watch.Done||!watch.Confirmed||watch.ReadyAfter!=default)return false;
  var now=DateTimeOffset.UtcNow;
  return now<watch.Until&&now>=watch.ExpectedUtc&&!watch.Overdue;
 }
 void ObserveRebootCheckpoint51(string host,RebootSnapshot snapshot){
  var now=DateTimeOffset.UtcNow;
  if(!DateTimeOffset.TryParse(snapshot.BootUtc,out var boot)||!DateTimeOffset.TryParse(snapshot.CollectedUtc,out var at)||at<boot||at>now.AddMinutes(1)||now-at>TimeSpan.FromMinutes(5))return;
  bool returned=false;
  if(rebootWatches.TryGetValue(host,out var missed)&&!missed.Done&&!missed.Confirmed&&RebootReturned(missed,snapshot)&&
    History.FirstOrDefault(j=>j.Id==missed.JobId&&j.Name=="Перезагрузка текущего компьютера") is {} original&&
    original.Targets.Any(t=>t.Host.Equals(host,StringComparison.OrdinalIgnoreCase)&&CurrentIdentity(t)&&CurrentEndpoint(t))){
   missed.Confirmed=true;missed.Scan=original.ScanAfterReboot;missed.ExplicitScan51=original.ExplicitRebootScan51;
   missed.LastError="Смена загрузки подтверждена. Инициатор не установлен.";
   Event31(host,"external067",missed.JobId,"Новая загрузка Windows", "Info",missed.LastError);
  }
  if(rebootWatches.TryGetValue(host,out var watch)&&!watch.Done&&watch.Confirmed&&RebootReturned(watch,snapshot)){
   returned=true;ObserveWatchBoot(watch,snapshot,now);
   if(watch.ReadyAfter==default){
    if(History.Any(j=>j.Id==watch.JobId&&j.Name=="Перезагрузка текущего компьютера"))RetireQueuedAfterBoot(host,watch);
    watch.ReadyAfter=Settle062(snapshot,postReboot.SettleSeconds,now);
    watch.Next=watch.ReadyAfter;
    watch.Phase="Новая загрузка подтверждена";
    Event31(host,"boot061",watch.JobId,watch.Phase,"Info",watch.ReadyAfter<=now?"Проверяем готовность служб":"Проверка готовности "+ScenarioTime215(watch.ReadyAfter),scope:watch.JobId);
    if(CurrentHost(host))RefreshRebootHeader();
   }
   if(!watch.Done&&snapshot.Error.Length>0&&WuaError061(snapshot.Error))
    FinishBoot061(host,watch,"Проверка завершена частично",StatusErrorSummary(snapshot.Error));
   QueueWrite236("reboot-watches.json",rebootWatches);
  }
  if(maintenancePlans.TryGetValue(host,out var p)&&!p.Done&&p.Phase=="Ожидается перезагрузка"){
   var state=History.FirstOrDefault(j=>j.Id==p.JobId)?.Targets.FirstOrDefault(t=>t.Host.Equals(host,StringComparison.OrdinalIgnoreCase))?.State;
   bool afterInstall=RequiresPostInstallBoot203(state);
   if(afterInstall?(!DateTimeOffset.TryParse(state!.Ended,out var ended)||boot<=ended):
      !returned&&!RebootSnapshotPolicy.NewBoot(new(){BootUtc=p.BootUtc},snapshot))return;
   p.BootUtc=snapshot.BootUtc;p.VerifyUntil067=default;p.SearchAfterBoot49=true;p.Phase="После перезагрузки: ожидание готовности";p.Detail="";
   p.ReadyAfter=Settle062(snapshot,postReboot.SettleSeconds,now);p.Next=p.ReadyAfter;SaveMaintenance();
  }
 }
 string PostRebootText(string host){if(!rebootWatches.TryGetValue(host,out var w))return "";if(w.Done)return "";if(!w.Confirmed)return "Назначение перезагрузки ещё не подтверждено клиентом";
  var text=RebootHeadline51(w,DateTimeOffset.UtcNow);
  text+="\nКоманда shutdown: "+(w.DispatchExitCode==0?"принята (код 0); завершение перезагрузки проверяется отдельно":w.DispatchUtc.Length>0?"вызвана; результат отправки не получен":"результат отправки ещё не получен");
  if(w.LastResponseUtc.Length>0)text+="\nПоследний ответ клиента: "+LocalDateConverter.Format(w.LastResponseUtc)+"; загрузка Windows: "+LocalDateConverter.Format(w.LastBootUtc);
  if(DateTimeOffset.TryParse(w.LastProbeUtc,out var attempted)&&(!DateTimeOffset.TryParse(w.LastResponseUtc,out var responded)||attempted>responded))text+="\nПоследняя попытка опроса: "+LocalDateConverter.Format(w.LastProbeUtc);
  return text+(w.LastError.Length>0?"\n"+w.LastError:"");}
 static void ObserveWatchBoot(RebootWatch watch,RebootSnapshot snapshot,DateTimeOffset now){watch.LastResponseUtc=now.ToString("o");watch.LastBootUtc=snapshot.BootUtc;watch.LastError=snapshot.Error.Length>0?"Проверка флагов неполная; подробности в журнале":"";
  watch.Overdue=!RebootReturned(watch,snapshot)&&watch.ExpectedUtc!=default&&now>=watch.ExpectedUtc.AddMinutes(5);
  if(!RebootReturned(watch,snapshot)){if(DateTimeOffset.TryParse(snapshot.BootUtc,out _)){watch.Phase=watch.Overdue?"Срок перезагрузки прошёл, но время загрузки не изменилось: клиент пока не перезагрузился":"Клиент отвечает; новая загрузка Windows пока не обнаружена";if(watch.Overdue)watch.LastError+=" Проверьте результат команды и уведомления на клиенте. Приложения или Windows могли задержать/отменить перезапуск; причина пока не установлена. Автоматический повтор и принудительное закрытие не выполняются.";}else{watch.Phase="Клиент отвечает, время загрузки прочитать не удалось";}}
 }
 static bool WuaError061(string error)=>error.Contains("80070005",StringComparison.OrdinalIgnoreCase)||
  error.StartsWith("Общая задача",StringComparison.Ordinal)||error.Contains("WUA ·",StringComparison.Ordinal);
 void FinishBoot061(string host,RebootWatch w,string phase,string error=""){
  if(w.Done)return;
  w.Done=true;w.Phase=phase;w.LastError=error;
  Event31(host,"boot-end061",w.JobId,phase,error.Length>0?"Warning":"Info",error,scope:w.JobId);
  QueueWrite236("reboot-watches.json",rebootWatches);
 }
 string ExistingBootSearch061(string host,string boot,string source){
  if(!DateTimeOffset.TryParse(boot,out var boundary))return "";
  foreach(var pair in HostJobs39(host)){
   var t=pair.Target;
   if(!IsWsusJob(pair.Job)||!CurrentIdentity(t)||!CurrentEndpoint(t)||pair.Job.MicrosoftSource||
      pair.Job.UpdateSource54!=source||pair.Job.InstallScope209 is {Updates.Count:>0}||
      t.Status is not ("Completed" or "VerifiedAfterReboot" or "AwaitingReboot")||t.State is not {} state||
      !DateTimeOffset.TryParse(state.Started,out var started)||started<boundary||!DateTimeOffset.TryParse(state.Ended,out var end)||end<started)continue;
   if(state.Results.Any(s=>s.Kind is ("Updates" or "UpdateScan")&&s.ExitCode==0&&s.Ended.Length>0)&&
      (state.SearchCompleted217||state.SchemaVersion<28)&&SearchCompatible061(host,state))return pair.Job.Id;
  }
  return "";
 }
 bool SkipRepeatBoot061(RemoteJob job,TargetRecord target){
  if(job.Manual56||job.Immediate234||target.Priority234||target.State!=null||job.Steps.Count!=1||job.Steps[0].Kind!="UpdateScan")return false;
  string host=target.Host;
  bool watched=rebootWatches.TryGetValue(host,out var watch)&&watch.FollowupId==job.Id;
  bool planned=maintenancePlans.TryGetValue(host,out var plan)&&!plan.Done&&plan.JobId==job.Id&&
   (plan.PostBootFallbackJobId==job.Id||plan.ObservedReboot203||job.Name=="Контрольный поиск после перезагрузки");
  if(!watched&&!planned)return false;
  var existing=ExistingBootSearch061(host,watched?watch!.LastBootUtc:plan!.BootUtc,job.UpdateSource54);
  if(existing.Length==0)return false;
  target.Status="Cancelled";target.Output="Повтор не отправлен · использован поиск после загрузки "+existing;
  if(watched){watch!.FollowupId="";watch.Done=true;watch.Phase=target.Output;QueueWrite236("reboot-watches.json",rebootWatches);}
  if(plan!=null&&plan.JobId==job.Id){plan.JobId=existing;plan.Detail=target.Output;SaveMaintenance();}
  Event31(host,"boot-reuse061",job.Id,target.Output,"Info",scope:job.Id);return true;
 }
 async Task ContinueAfterReboot(string host,RebootWatch watch,TargetRecord target,Func<TargetRecord,Task<LiveUpdateActivity>>? activityProbe49=null){
  if(watch.Done||Held259(host))return;
  var generation49=PollingControl43.Token;bool auto49=AutoServiceEnabled;
  if(!watch.Started061){
   watch.Started061=true;
   Event31(host,"boot-check061",watch.JobId,"Проверка после перезагрузки начата","Info",scope:watch.JobId);
  }
  if(watch.Scan&&rebootSnapshots.TryGetValue(host,out var flags061)&&RebootReturned(watch,flags061)&&
     (flags061.Required!=false||flags061.Error.Length>0)){
   FinishBoot061(host,watch,"Контрольный поиск не запущен",flags061.Required==true?"Снова требуется перезагрузка":"Проверка флагов неполная");return;
  }
  if(!watch.Scan){
   if(!rebootSnapshots.TryGetValue(host,out var check)||check.Required==null||check.Error.Length>0)
    FinishBoot061(host,watch,"Проверка завершена частично",check==null||check.Error.Length==0?"Флаги не подтверждены":StatusErrorSummary(check.Error));
   else FinishBoot061(host,watch,check.Required==true?"После загрузки снова требуется перезагрузка":"Перезагрузка подтверждена · состояние проверено");
   return;
  }
  if(watch.FollowupId.Length>0&&History.Any(j=>j.Id==watch.FollowupId)){EnsureFollowupJob(host,watch,target);return;}
  bool Covered(){
   var source=History.FirstOrDefault(j=>j.Id==watch.JobId)?.UpdateSource54??"Policy";
   var existing=ExistingBootSearch061(host,watch.LastBootUtc,source);
   if(existing.Length>0){FinishBoot061(host,watch,"После загрузки уже выполнен поиск · "+existing);return true;}
   if(HostJobs39(host).Any(x=>IsWsusJob(x.Job)&&ActiveTarget(x.Target))||ManualPreparationPending(host)){
    watch.LastError="Ожидается результат текущей операции WSUS";return true;
   }
   return false;
  }
  if(Covered())return;
  if(!watch.ExplicitScan51&&Computers.FirstOrDefault(x=>x.Host==host) is {} bootRow613&&
     reportCache.TryGetValue(host,out var current613)&&!Criteria45.Newer(watch.LastBootUtc,current613.Report.LastReportedUtc)&&Ready613(bootRow613)){
   FinishBoot061(host,watch,ReadyReason613);return;
  }
  var live=await (activityProbe49??remote.LiveUpdates)(target);
  if(!watch.Scan||!rebootWatches.TryGetValue(host,out var currentWatch49)||!ReferenceEquals(watch,currentWatch49)||closing||TransportBudget41.Paused||generation49.IsCancellationRequested||watch.Done||!CurrentEndpoint(target)||!CurrentIdentity(target)||auto49!=AutoServiceEnabled||Held259(host)||Covered())return;
  var admission=Admission231.Check(Action231.Search,live,DateTimeOffset.UtcNow);
  if(!admission.Allowed){
   if(admission.Decision==Decision231.Deny)FinishBoot061(host,watch,"Контрольный поиск не запущен",admission.Reason);
   else watch.LastError=admission.Reason+" · контрольный поиск отложен";
   return;
  }
  EnsureFollowupJob(host,watch,target);
 }
 void EnsureFollowupJob(string host,RebootWatch watch,TargetRecord target){if(maintenancePlans.TryGetValue(host,out var maintenance)&&!maintenance.Done){watch.Done=true;watch.Phase="Перезагрузка подтверждена; продолжает сценарий обслуживания";watch.LastError="";return;}if(watch.FollowupId.Length==0){watch.FollowupId=Guid.NewGuid().ToString();QueueWrite236("reboot-watches.json",rebootWatches);}var job=History.FirstOrDefault(j=>j.Id==watch.FollowupId);if(job==null){var t=Store.Clone(target);t.Status="Queued";t.State=null;t.Output="";job=new(){AutoInstall54=AutoServiceEnabled,UpdateSource54=History.FirstOrDefault(j=>j.Id==watch.JobId)?.UpdateSource54??"Policy",SearchTimeoutMinutes37=Store.Read("search-minutes37.json",20),AutomaticChild31=!watch.ExplicitScan51,Id=watch.FollowupId,Name="После перезагрузки: проверка обновлений",OutputChannel="WSUS",Targets=new(){t},Steps=new(){new(){Kind="UpdateScan",Name="WSUS · поиск после перезагрузки"}}};History.Insert(0,job);if(AutoServiceEnabled)BeginMaintenance(job);Save();}foreach(var t in job.Targets.Where(t=>t.Host.Equals(host,StringComparison.OrdinalIgnoreCase)&&t.Status=="Queued"&&t.State==null))if(!queue.Any(q=>q.Job.Id==job.Id&&q.Target.Host==t.Host))queue.Enqueue((job,t));FinishBoot061(host,watch,"Контрольный поиск поставлен в очередь · "+job.Id);}
 void RestoreFollowupQueues(){foreach(var entry in rebootWatches.Where(x=>x.Value.FollowupId.Length>0)){var job=History.FirstOrDefault(j=>j.Id==entry.Value.FollowupId);if(job!=null)foreach(var t in job.Targets.Where(t=>t.Host.Equals(entry.Key,StringComparison.OrdinalIgnoreCase)&&t.Status=="Queued"&&t.State==null))if(!queue.Any(q=>q.Job.Id==job.Id&&q.Target.Host==t.Host))queue.Enqueue((job,t));}}

 async Task MonitorReboots(){if(App.RecoveryPending57||TransportBudget41.Paused||closing)return;var generation49=PollingControl43.Token;if(!rebootWatches.Any(e=>!e.Value.Done&&e.Value.Next<=DateTimeOffset.UtcNow&&!boots234.Contains(e.Key)))return;
  try{await Task.WhenAll(rebootWatches.Where(e=>!e.Value.Done&&e.Value.Next<=DateTimeOffset.UtcNow).OrderBy(e=>e.Value.Next).Where(e=>!boots234.Contains(e.Key)).Take(Math.Max(0,Limits234.Batch("boots",rebootWatches.Count)-boots234.Count)).ToArray().Select(async entry=>{
   if(!boots234.Add(entry.Key))return;
   try{
  var host=entry.Key;var watch=entry.Value;var job=History.FirstOrDefault(j=>j.Id==watch.JobId);var target=job?.Targets.FirstOrDefault(t=>t.Host.Equals(host,StringComparison.OrdinalIgnoreCase));watch.Next=DateTimeOffset.UtcNow.AddSeconds(Math.Clamp(postReboot.ProbeSeconds,30,600));var captured49=target==null?null:ConnectionStore.Capture(target);bool Current49()=>!closing&&!TransportBudget41.Paused&&!generation49.IsCancellationRequested&&!watch.Done&&captured49!=null&&CurrentEndpoint(captured49)&&CurrentIdentity(captured49)&&rebootWatches.TryGetValue(host,out var current49)&&ReferenceEquals(current49,watch);
  if(target==null||target.Status=="Cancelled"){watch.Done=true;watch.Phase="Наблюдение отменено";return;}
  if(Held259(host))return;
  if(watch.ReadyAfter!=default&&DateTimeOffset.UtcNow>=watch.ReadyAfter.Add(Limits234.Minutes("ready"))){
   FinishBoot061(host,watch,"Проверка после загрузки завершена частично",watch.LastError.Length>0?watch.LastError:"Срок ожидания готовности истёк");return;
  }
  if(DateTimeOffset.UtcNow>watch.Until){watch.Done=true;watch.Phase="Ожидание возврата/продолжения завершено по сроку";return;}
  if(!watch.Confirmed&&target.State!=null&&target.State.SchemaVersion<28&&DateTimeOffset.TryParse(target.State.Started,out var legacyStart)){watch.Confirmed=true;watch.RequestedUtc=legacyStart.ToString("o");watch.Scan=false;watch.Phase="Прежнее наблюдение: только проверка возврата";}
  if(!watch.Confirmed&&target.Status is ("Failed" or "LaunchRejected" or "AccessDenied")){watch.Done=true;watch.Phase="Назначение перезагрузки не подтверждено";watch.LastError=target.State?.Error??target.Status;return;}
  try{if(!CurrentIdentity(target)){watch.Done=true;watch.Phase="Наблюдение остановлено: идентичность клиента изменена";return;}
   if(!Returning062(host)&&LostObservation51(host))return;
   // A terminal collector wait is not due, so the old early return made its
   // recovery catch unreachable. Only retry the known exhausted or orphaned collector,
   // never disabled, incompatible or access-denied installations.
   if(!Returning062(host)&&RecoverableCollector53(RemoteService.SnapshotWait42(captured49!))){await TryResetRebootPoll51(host,watch,captured49!);return;}
   if(!RemoteService.SnapshotDue42(captured49!))return;
   var started38=DateTimeOffset.UtcNow;watch.LastProbeUtc=DateTimeOffset.UtcNow.ToString("o");LiveUpdateActivity? bundled061=null;var snapshot=await remote.ReadRebootState(captured49!,rebootJobId:watch.Confirmed?"":job!.Id,activity221:value=>bundled061=value);if(!Current49())return;ConnectionSucceeded(host,DateTimeOffset.TryParse(watch.LastProbeUtc,out var probe38)?probe38:default);
   if(snapshot.RebootPlan!=null)RegisterRebootPlan(job,new ComputerRow(target,job.Id),new(){RebootPlan=snapshot.RebootPlan,ClientUtc=snapshot.ClientUtc,State=target.State});
   if(watch.Done)return;ReadSucceeded34(host,"флаги и аптайм");ApplyClientSnapshot(host,snapshot);if(!watch.Confirmed){watch.Phase="Клиент отвечает; план перезагрузки ещё не получен";watch.LastResponseUtc=DateTimeOffset.UtcNow.ToString("o");watch.LastBootUtc=snapshot.BootUtc;return;}ObserveWatchBoot(watch,snapshot,DateTimeOffset.UtcNow);
   if(watch.Done||!RebootReturned(watch,snapshot))return;
   if(job!.Name=="Перезагрузка текущего компьютера"&&watch.ReadyAfter==default)RetireQueuedAfterBoot(host,watch);
   if(watch.ReadyAfter==default){watch.ReadyAfter=Settle062(snapshot,postReboot.SettleSeconds,DateTimeOffset.UtcNow);watch.Phase="Перезагрузка подтверждена; ожидание готовности служб";watch.Next=watch.ReadyAfter;watch.LastError="";}
   if(DateTimeOffset.UtcNow<watch.ReadyAfter)return;
   watch.Phase="Возврат подтверждён · проверка готовности";
   if(Current49())await ContinueAfterReboot(host,watch,captured49!,_=>Task.FromResult(bundled061??new LiveUpdateActivity{InstallerError061="Снимок установщика не получен"}));
  }catch(PollWait42 wait42){if(!Current49())return;RecordPollWait42(host,"флаги и аптайм",wait42);watch.Phase="Ожидается восстановление опроса";watch.LastError=wait42.Message;if(!Returning062(host)&&RecoverableCollector53(wait42))await TryResetRebootPoll51(host,watch,captured49!);}catch(Exception ex) when(ex is RebootProbeException || ex is RemoteDataException){if(!Current49())return;ConnectionSucceeded(host,DateTimeOffset.TryParse(watch.LastProbeUtc,out var probe38)?probe38:default);RecordStatusDiagnostic(host,new(){CollectedUtc=DateTime.UtcNow.ToString("o"),Error=ex.Message});watch.Phase="Клиент отвечает; диагностический снимок не получен";watch.LastError="Повторный опрос запланирован; подробности в журнале";}catch(Exception ex){if(!Current49())return;
   if(Returning062(host)&&!System.Text.RegularExpressions.Regex.IsMatch(ex.Message,@"(?i)0x80070005|access.*denied|отказано в доступе|парол|credentials|logon failure|authentication failed")){
    watch.Phase="Ожидаем возвращения после перезагрузки";watch.LastError=ex.Message;return;
   }
   ConnectionFailed(host,ex.Message,DateTimeOffset.TryParse(watch.LastProbeUtc,out var probe38)?probe38:default);watch.Phase=watch.DispatchExitCode==0?"Команда перезагрузки принята; ожидается восстановление связи":"Связь пока недоступна; отправка команды перезагрузки не подтверждена";watch.LastError="При подключении через VPN может потребоваться подключить его на клиенте.";}
  finally{QueueWrite236("reboot-watches.json",rebootWatches);RefreshOutcomes();if(CurrentHost(host))ShowCurrent();}
  }finally{
   boots234.Remove(entry.Key);
   if(!closing&&!TransportBudget41.Paused&&queue.Count>0)await SendQueue();
  }
 }));}finally{QueueWrite236("reboot-watches.json",rebootWatches);await SendQueue();}}
 void PostRebootInfo_Click(object sender,RoutedEventArgs e){var row=Current();if(!rebootWatches.TryGetValue(row.Host,out var watch)){Notify("Наблюдение за перезагрузкой этого ПК не назначено.");return;}var window=new Window{Owner=this,Title="После перезагрузки · "+row.Name,Width=500,SizeToContent=SizeToContent.Height,WindowStartupLocation=WindowStartupLocation.CenterOwner};var panel=new StackPanel{Margin=new(16)};panel.Children.Add(new TextBlock{Text=PostRebootText(row.Host)+"\nПоиск после возврата: "+(watch.Scan?"включён":"выключен"),TextWrapping=TextWrapping.Wrap});var stop=new Button{Content="Прекратить наблюдение и продолжение",IsEnabled=!watch.Done};stop.Click+=(s,a)=>{watch.Done=true;watch.Phase="Наблюдение остановлено пользователем";QueueWrite236("reboot-watches.json",rebootWatches);window.Close();};panel.Children.Add(stop);panel.Children.Add(new TextBlock{Text="Это не отменяет перезагрузку и не останавливает уже созданное задание поиска. Для них используйте соответствующие кнопки отмены.",TextWrapping=TextWrapping.Wrap});window.Content=panel;window.ShowDialog();}
}

