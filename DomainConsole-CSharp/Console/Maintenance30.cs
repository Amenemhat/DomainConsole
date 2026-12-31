using System.Windows;
using System.Windows.Controls;
using DomainConsole.Shared;
namespace DomainConsole;
public sealed class AttentionRow30 {public string Host {get;set;}="";public string Text {get;set;}="";public Action Stop {get;set;}=()=>{};}
public sealed class ReportWait30 {public bool Stopped {get;set;}public bool TimeoutRecorded61 {get;set;}public string Server54 {get;set;}="";public DateTimeOffset Requested54 {get;set;}public bool Delayed54 {get;set;}public int Attempts42 {get;set;}public string Id {get;set;}="";public DateTimeOffset Until {get;set;}public DateTimeOffset Next {get;set;}}
public sealed partial class MaintenancePlan {public int ReleaseAttempts063 {get;set;}public string UpdateSource54 {get;set;}="Policy";public bool PollRecoveryAttempted53 {get;set;}public bool RecheckAfterConnection52 {get;set;}public bool SearchAfterBoot49 {get;set;}public bool RecoveryCheck47 {get;set;}public string DeadlineUtc44 {get;set;}="";public bool Released37 {get;set;}public string PlanId37 {get;set;}="";
 public string RecoveryJob230 {get;set;}="";
 public bool RecoverySearch230 {get;set;}
 public string PostBootFallbackJobId {get;set;}="";
 public bool ObservedReboot203 {get;set;}
 public bool BootFlagsCleared203 {get;set;}
 public bool RebootFlagsOnly203 {get;set;}
 public string Host {get;set;}="";public string Identity {get;set;}="";public string JobId {get;set;}="";public string Phase {get;set;}="";public string BootUtc {get;set;}="";public string StartedUtc {get;set;}=DateTime.UtcNow.ToString("o");public string NextJobId {get;set;}="";public bool Install {get;set;}public bool Done {get;set;}public int Cycles {get;set;}public DateTimeOffset Next {get;set;}public DateTimeOffset ReadyAfter {get;set;}public string Detail {get;set;}="";
}
public partial class MainWindow {
 static string CycleText234(int n)=>n+" "+((n%100 is >=11 and <=14)?"циклов":(n%10) switch {1=>"цикл",2 or 3 or 4=>"цикла",_=>"циклов"});
 readonly Dictionary<string,MaintenancePlan> maintenancePlans=new(Store.Read("maintenance-plans.json",new Dictionary<string,MaintenancePlan>()),StringComparer.OrdinalIgnoreCase);
 readonly Dictionary<string,string> observedReturns=new(Store.Read("observed-return-scans.json",new Dictionary<string,string>()),StringComparer.OrdinalIgnoreCase);

 static bool ActiveTarget(TargetRecord t)=>t.Status is "Queued" or "Sending" or "Submitted" or "Running" or "SubmissionUnknown";
 static bool TerminalSuccess(TargetRecord t)=>t.Status is "Completed" or "VerifiedAfterReboot" or "AwaitingReboot" or "RebootScheduled" or "RebootObserved";
 static string MaintenanceEventSignature51(MaintenancePlan plan)=>plan.Phase+"|cycle="+plan.Cycles+"|boot="+plan.BootUtc+(plan.Phase=="Требуется действие"||Recovering067(plan)?"|"+(Recovering067(plan)?plan.Detail.Split(" · проверка ")[0]:plan.Detail):"");
 void SaveMaintenance()=>QueueWrite236("maintenance-plans.json",maintenancePlans);
 void BeginMaintenance(RemoteJob job){if(job.PlanId37.Length==0)job.PlanId37=job.Id;foreach(var t in job.Targets){if(maintenancePlans.TryGetValue(t.Host,out var existing44)&&(existing44.PlanId37==job.PlanId37||existing44.JobId==job.Id))continue;maintenancePlans[t.Host]=new(){UpdateSource54=job.UpdateSource54,StartedUtc=job.Created,DeadlineUtc44=(DateTimeOffset.Parse(job.Created)+Limits234.Hours("planHours")).ToString("o"),PlanId37=job.PlanId37,Host=t.Host,Identity=t.ConnectionIdentity,JobId=job.Id,Install=true,Phase="Выполняется полное обслуживание",Cycles=job.Steps.Any(s=>s.Kind=="Updates")?1:0};}SaveMaintenance();}
 // A positive indication from the previous boot is history, never a fresh request to restart again.
 void ObserveUnplannedReturn(string host,RebootSnapshot? old,RebootSnapshot next){
  if(!DateTimeOffset.TryParse(next.BootUtc,out var boot)||!DateTimeOffset.TryParse(next.CollectedUtc,out var collected)||
     boot>collected||DateTimeOffset.UtcNow-collected>TimeSpan.FromMinutes(5)||collected>DateTimeOffset.UtcNow.AddMinutes(1))return;
  bool previous=old is {Required:true} or {PreservedRequired:true};
  bool confirmedBoot=RebootSnapshotPolicy.NewBoot(old,next)||RebootSnapshotPolicy.SupersedesPositive(old,next);
  bool flagsOnly=previous&&!confirmedBoot&&!DateTimeOffset.TryParse(old?.BootUtc,out _)&&next.Required==false&&
   next.Error.Length==0&&DateTimeOffset.TryParse(old?.CollectedUtc,out var before)&&collected>before;
  if(previous&&!confirmedBoot&&!flagsOnly)return;
  if(!previous){
   var entry=HostJobs39(host).FirstOrDefault(x=>IsWsusJob(x.Job)&&CurrentEndpoint(x.Target)&&
    CurrentIdentity(x.Target)&&x.Target.State is {HasUpdateSteps:true,Ended.Length:>0});
   previous=entry.Target?.State is {RebootRequired:true} state&&DateTimeOffset.TryParse(state.Ended,out var ended)&&ended<boot;
  }
  if(!previous||observedReturns.GetValueOrDefault(host)==next.BootUtc)return;
  if(rebootWatches.TryGetValue(host,out var watch)&&!watch.Done)return;
  if(maintenancePlans.TryGetValue(host,out var active)&&!active.Done)return;
  maintenancePlans[host]=new(){Host=host,Identity=ConnectionStore.Capture(new TargetRecord{Host=host}).ConnectionIdentity,BootUtc=next.BootUtc,
   Install=AutoServiceEnabled,SearchAfterBoot49=true,ObservedReboot203=true,Phase="После перезагрузки: ожидание готовности",
   RebootFlagsOnly203=flagsOnly,Detail=flagsOnly?"Флаги перезагрузки сняты · готовим контрольный поиск":"",
   ReadyAfter=Settle062(next,postReboot.SettleSeconds,DateTimeOffset.UtcNow),Next=Settle062(next,postReboot.SettleSeconds,DateTimeOffset.UtcNow)};
  SaveMaintenance();observedReturns[host]=next.BootUtc;Store.Write("observed-return-scans.json",observedReturns);
 }
 async Task AdvanceMaintenance(Func<ComputerRow,Task<RebootSnapshot?>>? statusProbe=null,Func<TargetRecord,Task<LiveUpdateActivity>>? activityProbe=null,bool dispatch=true,Func<TargetRecord,string,Task<bool>>? releaseProbe47=null,Func<TargetRecord,Task<string>>? resetProbe53=null,MaintenancePlan? runNow234=null){
  bool manual=runNow234!=null;
  if(App.RecoveryPending57||TransportBudget41.Paused&&!manual||closing)return;releaseProbe47??=(t,p)=>remote.Control37(t,"release37",p,maintenancePlans.GetValueOrDefault(t.Host)?.JobId??"");statusProbe??=r=>ReadClientStatus(r,force:manual);activityProbe??=remote.LiveUpdates;var generation49=PollingControl43.Token;
  var due=maintenancePlans.Values.Where(p=>!p.Done&&(manual?ReferenceEquals(p,runNow234):!LostObservation51(p.Host)&&!Returning062(p.Host)&&!boots234.Contains(p.Host)&&p.Next<=DateTimeOffset.UtcNow))
   .OrderBy(p=>p.Next).Where(p=>!plans234.Contains(p.Host)&&!releasing237.Contains(p.Host)&&(manual||!Held259(p.Host))).Take(manual?1:Math.Max(0,Limits234.Batch("plans",maintenancePlans.Count)-plans234.Count)).ToArray();
  if(due.Length==0){if(dispatch&&!manual)await ReleaseFinishedPlans37();return;}
  try{await Task.WhenAll(due.Select(async p=>{
   if(!plans234.Add(p.Host))return;
   try{
   var probing51=p;
   p.Next=DateTimeOffset.UtcNow+Limits234.Seconds("planTime");
   try{
   NormalizePlan44(p);
   if(!manual&&Recovering067(p)&&(Until067(p,DateTimeOffset.UtcNow)<=DateTimeOffset.UtcNow||p.ReleaseAttempts063>=3))return;
   if(p.RecoveryJob230.Length>0&&p.JobId==p.RecoveryJob230){
    var control=History.FirstOrDefault(j=>j.Id==p.JobId)?.Targets.FirstOrDefault(t=>t.Host.Equals(p.Host,StringComparison.OrdinalIgnoreCase));
    if(control==null||!ActiveTarget(control)&&control.State==null){p.Done=true;p.Phase="Контрольный поиск не найден";p.Detail="Проверьте историю заданий";}
    else if(!ActiveTarget(control)&&control.State!=null)ReconcilePlan44(p.Host,p.JobId,new(){State=control.State});
    return;
   }
   if(p.PostBootFallbackJobId.Length>0&&p.JobId==p.PostBootFallbackJobId){
    var fallback=History.FirstOrDefault(j=>j.Id==p.JobId)?.Targets.FirstOrDefault(t=>t.Host.Equals(p.Host,StringComparison.OrdinalIgnoreCase));
    if(fallback==null||!ActiveTarget(fallback))FinishPostBootSearch(p,fallback?.Status);
    return;
   }
   if(!manual&&!AutoServiceEnabled&&p.Install){p.Done=true;p.Phase="Автоматическое продолжение выключено";return;}var row=Computers.FirstOrDefault(r=>r.Host.Equals(p.Host,StringComparison.OrdinalIgnoreCase));
   if(row==null||row.Target.AdDisabled){p.Done=true;p.Phase="Требуется действие";p.Detail=row==null?"Компьютер отсутствует в рабочем списке":"Учётная запись отключена в AD";return;}
   if(!manual&&Ready613(row)&&!HostJobs39(p.Host).Any(e=>IsWsusJob(e.Job)&&ActiveTarget(e.Target))){
    p.Done=true;p.Phase=ReadyReason613;p.Detail="";SaveMaintenance();return;
   }
   if(ForeignControl37(p.Host)){p.Done=true;p.Phase="Требуется действие";p.Detail="Управление передано другой консоли; автоматическое продолжение прекращено";return;}
   var captured=ConnectionStore.Capture(row.Target);bool Current49()=>!closing&&(manual||!TransportBudget41.Paused&&!Ready613(row))&&!generation49.IsCancellationRequested&&!p.Done&&!(PostBootReadinessDeadline(p) is { } deadline&&deadline<=DateTimeOffset.UtcNow)&&(manual||!p.Install||AutoServiceEnabled)&&!row.Target.AdDisabled&&CurrentEndpoint(captured)&&CurrentIdentity(captured)&&maintenancePlans.TryGetValue(p.Host,out var current49)&&ReferenceEquals(current49,p)&&!ForeignControl37(p.Host)&&(manual||!Held259(p.Host)&&(!Recovering067(p)||Until067(p,DateTimeOffset.UtcNow)>DateTimeOffset.UtcNow));if(captured.ConnectionIdentity!=p.Identity){p.Done=true;p.Phase="Требуется действие";p.Detail="Идентичность подключения изменилась; проверьте цель перед продолжением";return;}
   if(PostBootReadinessDeadline(p) is { } dueReady&&dueReady<=DateTimeOffset.UtcNow){ExpirePlans44();return;}
   if(PlanExpired44(p,DateTimeOffset.UtcNow)){p.Done=true;p.Phase="Требуется действие";p.Detail="Срок автоматического продолжения истёк";return;}
   if(LostObservation51(p.Host)){p.Detail="Связь потеряна; ожидается отдельная проверка доступности. Клиентское задание не остановлено.";return;}
   var job=History.FirstOrDefault(j=>j.Id==p.JobId);var target=job?.Targets.FirstOrDefault(t=>t.Host.Equals(p.Host,StringComparison.OrdinalIgnoreCase));
   if(p.JobId.Length>0&&target==null&&!p.RecoveryCheck47&&p.NextJobId.Length==0){
    Retire067(p,DateTimeOffset.UtcNow,"Задание не найдено. Проверьте историю клиента.");return;
   }
   if(reportRecoveries.TryGetValue(p.Host,out var report52)&&!report52.Done&&report52.JobId!=p.JobId){p.Detail="Ожидается восстановление и проверка отчётности";return;}
   if((p.SearchAfterBoot49||p.Phase=="Ожидается перезагрузка")&&RecoverableCollector53(RemoteService.SnapshotWait42(captured))){
    if(p.PollRecoveryAttempted53){p.Detail="Автоматическое восстановление сборщика уже выполнено; новый снимок не получен. Доступна диагностика и восстановление в шапке.";return;}
    if(!repairingCollectors47.Add(p.Host)){p.Detail="Восстановление сборщика уже выполняется; повтор не создан";return;}
    p.PollRecoveryAttempted53=true;SaveMaintenance();
    try{var recovered53=await RecoverCollectorStatus53(captured,resetProbe53);if(!Current49())return;AllowStatusRetry53(p.Host);if(recovered53!=null){ReadSucceeded34(p.Host,"флаги и аптайм");ApplyClientSnapshot(p.Host,recovered53);p.Detail="Сборщик восстановлен; свежий статус получен";p.Next=DateTimeOffset.UtcNow;}else{p.Detail="Остановка сборщика подтверждена; ожидается свежая проверка после паузы";p.Next=DateTimeOffset.UtcNow.AddMinutes(2);}}
    catch(Exception ex){if(!Current49())return;p.Detail="Автоматическое восстановление опроса не подтверждено: "+ShortConnectionError(ex.Message);}
    finally{repairingCollectors47.Remove(p.Host);}
    return;
   }
   if(target!=null&&ActiveTarget(target)){
    if(target.State?.StopStatus=="Unconfirmed230"){
     p.Phase="Отмена WUA не подтверждена";p.Detail=AbortSummary230(target.State,DateTimeOffset.UtcNow);
     p.Next=DateTimeOffset.UtcNow+Limits234.Seconds("installerPoll");
    }else p.Phase="Выполняется обслуживание";
    return;
   }
   if(target!=null&&!TerminalSuccess(target)&&!p.RecoveryCheck47&&!(p.RecoverySearch230&&target.State?.SearchSettled230==true&&target.Status=="Failed")){if(target.Status is "ConnectionFailed" or "Unavailable" or "AccessDenied" or "SubmissionUnknown"){p.Detail="Связь/передача не подтверждена; требуется проверка результата, повторный запуск не выполняется";return;}p.Done=true;p.Phase=target.Status=="Cancelled"?"Обслуживание остановлено":"Требуется действие";p.Detail="Автоматическое продолжение прекращено: "+ComputerRow.StatusText(target.Status)+". См. результат задания.";return;}
   if(p.Phase=="Ожидается перезагрузка"){
    var snapshot=await statusProbe(row).WaitAsync(Limits234.Seconds("repairTime"));if(!Current49())return;if(snapshot==null){p.Detail="Клиент пока не ответил; повторный опрос запланирован";return;}
    bool postInstallBoot=RequiresPostInstallBoot203(target?.State);
    string bootBoundary=postInstallBoot?target!.State!.Ended:p.BootUtc;
    if(!RebootSnapshotPolicy.NewBoot(new(){BootUtc=bootBoundary},snapshot)){if(!postInstallBoot&&snapshot.Required==false&&(!rebootWatches.TryGetValue(p.Host,out var scheduledWatch32)||scheduledWatch32.Done)&&HeaderRebootJob(row)==null){p.Phase="Флаги перезагрузки сняты";p.Detail="Свежий опрос не подтвердил требование перезагрузки; обслуживание продолжается";p.Next=DateTimeOffset.UtcNow;}else p.Detail="Перезагрузите компьютер в согласованное время; продолжение сохранено";return;}
    p.BootUtc=snapshot.BootUtc;p.VerifyUntil067=default;p.SearchAfterBoot49=true;p.Phase="После перезагрузки: ожидание готовности";p.ReadyAfter=Settle062(snapshot,postReboot.SettleSeconds,DateTimeOffset.UtcNow);p.Next=p.ReadyAfter;p.Detail="";return;
   }
   if(!manual&&(DateTimeOffset.UtcNow<p.ReadyAfter||ReuseBoot061(p)))return;
   if(p.RecoveryCheck47&&p.JobId.Length>0&&ManualPreparationPending(p.Host))return;
   if(p.RecoveryCheck47&&p.JobId.Length>0){
    // Reconcile and release the dead executor on the client before starting a new plan.
    // No force-stop and no automatic replay of the interrupted installation.
    if(Active067(p)||!BeginRelease067(p.Host))return;
    var owner=p.PlanId37;bool confirmed067=false;
    try{
     if(!manual){ReserveAttempt067(p,DateTimeOffset.UtcNow);SaveMaintenance();}
     var released=await releaseProbe47(captured,owner);
     if(!Current49()||p.Released37||p.PlanId37!=owner||Active067(p))return;
     if(!released){p.Detail="Агент не подтвердил завершение прежнего задания или восстановления служб";return;}
    confirmed067=true;
    }catch(PollWait42 ex){
     if(!manual)p.ReleaseAttempts063--;
     p.Detail=ex.Message;return;
    }catch(Exception ex){if(Current49()&&!p.Released37)p.Detail="Освобождение не подтверждено · "+ShortConnectionError(ex.Message);return;}
    finally{EndRelease067(p.Host,confirmed067);}
    p.PlanId37="";p.JobId="";p.Released37=false;p.ReleaseAttempts063=0;target=null;p.Phase="После прерывания: проверка готовности";SaveMaintenance();
   }

   // Current operation may have completed with a reboot requirement. Observe once and wait for a new boot.
   if(target!=null&&p.Phase!="После перезагрузки: ожидание готовности"){
    var snapshot=await statusProbe(row).WaitAsync(Limits234.Seconds("repairTime"));if(!Current49())return;if(snapshot==null){p.Detail="Не удалось обновить статус клиента; будет повторный опрос";return;}
    if(DateTimeOffset.TryParse(snapshot.BootUtc,out var completedBoot)&&DateTimeOffset.TryParse(target.State?.Ended,out var completedAt)&&completedBoot>completedAt&&p.BootUtc!=snapshot.BootUtc){p.BootUtc=snapshot.BootUtc;p.VerifyUntil067=default;p.SearchAfterBoot49=true;p.Phase="После перезагрузки: ожидание готовности";p.ReadyAfter=Settle062(snapshot,postReboot.SettleSeconds,DateTimeOffset.UtcNow);p.Next=p.ReadyAfter;p.Detail="";return;}
    if(snapshot.Required==true){
     p.Phase="Ожидается перезагрузка";p.BootUtc=snapshot.BootUtc;p.Detail="Перезагрузите в согласованное время. После возврата обслуживание продолжится автоматически.";return;
    }
    if(snapshot.Required==null){p.Phase="Ожидается проверка готовности";p.Detail="Флаги пока не уточнены; повторная проверка запланирована. Новая установка не запускается.";return;}
    if(p.RecoverySearch230){p.SearchAfterBoot49=true;p.Phase="Контрольный поиск после отмены WUA";}
    else if(p.RecheckAfterConnection52){
     p.RecheckAfterConnection52=false;
     bool clean069=target.State is {ManagedSource54:not false,Status:"Completed"} prior069&&
       ReadBadge065(row,DateTimeOffset.UtcNow).Kind=="WsusHealthy"&&
       reportCache.TryGetValue(p.Host,out var last069)&&last069.LookupError53.Length==0&&
       Criteria45.Newer(last069.Report.LastReportedUtc,prior069.Ended)&&
       !Criteria45.Newer(snapshot.BootUtc,last069.Report.LastReportedUtc);
     if(clean069||target.State is {Status:"Completed",UpdatesRemaining:0}||!p.Install){
      p.Done=true;p.Phase="Обслуживание завершено";
      p.Detail=clean069?"Связь восстановлена · по более новому отчёту WSUS обновлений нет":"Результат получен · повторный поиск не требуется";
      Event31(p.Host,"reconnect069",p.JobId,p.Phase,"Info",p.Detail);return;
     }
     p.SearchAfterBoot49=true;p.Phase="После восстановления связи: проверка оставшихся назначений";
    }
    else if(!p.Install||target.State?.UpdatesRemaining==0){p.Done=true;p.Phase="Обслуживание завершено";p.Detail="Результат сохранён; получение отчёта WSUS отслеживается отдельно.";return;}
   }
   if(History.Any(j=>IsWsusJob(j)&&j.Targets.Any(t=>t.Host.Equals(p.Host,StringComparison.OrdinalIgnoreCase)&&ActiveTarget(t)))){p.Detail="Ожидается завершение другого задания WSUS";return;}
   if((p.Install||p.ObservedReboot203)&&(p.Phase=="После перезагрузки: ожидание готовности"||p.RecoveryCheck47)){
    if(!manual&&ManualPreparationPending(p.Host)){p.Detail="Запущена ручная подготовка";return;}
    var fresh=await statusProbe(row).WaitAsync(Limits234.Seconds("repairTime"));if(!Current49())return;if(fresh==null){p.Detail="Ожидается свежий снимок клиента";return;}
    if(!DateTimeOffset.TryParse(fresh.BootUtc,out var freshBoot47)||!DateTimeOffset.TryParse(fresh.CollectedUtc,out var freshAt47)||freshAt47<freshBoot47||(DateTimeOffset.TryParse(p.BootUtc,out var expectedBoot47)&&freshBoot47<expectedBoot47)){p.Detail="Снимок не подтверждает текущую загрузку Windows; продолжение ожидает свежие данные";return;}
    if(WuaError061(fresh.Error)){p.Done=true;p.Phase="Требуется действие";p.Detail=StatusErrorSummary(fresh.Error);return;}
    if((p.ObservedReboot203||p.RecoverySearch230||p.RecoveryCheck47)&&fresh.Required!=false){
     p.BootFlagsCleared203=false;
     p.Detail=fresh.Required==true?"После запуска Windows снова требуется перезагрузка":"После запуска Windows флаги ещё не подтверждены";
     if(fresh.Required==true){p.Phase="Ожидается перезагрузка";p.BootUtc=fresh.BootUtc;p.Next=DateTimeOffset.UtcNow.AddMinutes(5);}
     return;
    }
    if(p.ObservedReboot203)p.BootFlagsCleared203=true;
    if(fresh.Required!=false&&!p.SearchAfterBoot49&&!p.RecoveryCheck47){p.Phase=fresh.Required==true?"Ожидается перезагрузка":"Требуется действие";p.Done=fresh.Required==null;p.BootUtc=fresh.BootUtc;p.Detail=fresh.Required==true?"После загрузки подтверждено новое требование перезагрузки; источники в журнале":"Не удалось уточнить флаги; установка автоматически не продолжается";return;}
   }
   if(!manual&&p.RecoveryCheck47&&p.JobId.Length==0){
    var existing=ExistingBootSearch061(p.Host,p.BootUtc,p.UpdateSource54);
    if(existing.Length>0&&History.FirstOrDefault(x=>x.Id==existing) is {} prior&&Criteria45.Newer(prior.Created,p.StartedUtc)){
     p.Done=true;p.Phase="Проверка уже выполнена";p.Detail="Использован результат "+existing;return;
    }
   }
   if(p.RecoverySearch230)p.SearchAfterBoot49=true;
   if(Limits234.Get("cycles")>0&&p.Cycles>=Limits234.Get("cycles")&&!p.RecoveryCheck47&&!p.SearchAfterBoot49){p.Done=true;p.Phase="Требуется действие";p.Detail="Достигнут предел · "+CycleText234(Limits234.Get("cycles"))+". Проверьте оставшиеся обновления. Доступно ручное продолжение.";return;}
   try{var live=await activityProbe(captured).WaitAsync(Limits234.Seconds("repairTime"));if(!Current49())return;var admission=Admission231.Check(p.SearchAfterBoot49||p.RecoveryCheck47?Action231.Search:Action231.Install,live,DateTimeOffset.UtcNow);
    if(admission.Decision==Decision231.Deny){p.Done=true;p.Phase="Требуется действие";p.Detail=admission.Reason;return;}
    if(!admission.Allowed){p.Next=DateTimeOffset.UtcNow+Limits234.Seconds("installerPoll");p.Detail=admission.Reason+" · проверка "+ScenarioTime215(p.Next);return;}}
   catch(Exception ex){if(!Current49())return;p.Detail="Проверка готовности не удалась: "+ShortConnectionError(ex.Message);return;}
   if(!Current49()||!manual&&(ManualPreparationPending(p.Host)||ReuseBoot061(p)))return;QueueMaintenanceJob(p,captured,manual);
   }catch(TimeoutException){
    if(!probing51.Done){probing51.Detail="Проверка затянулась. Клиентское задание сохранено.";probing51.Next=DateTimeOffset.UtcNow+Limits234.Seconds("retry");}
   }
   }finally{
   plans234.Remove(p.Host);
   if(dispatch&&!closing&&(manual||!TransportBudget41.Paused)&&queue.Count>0)await SendQueue(manual?p.JobId:"");
  }
 }));
 }finally{foreach(var entry in due.Where(x=>maintenancePlans.GetValueOrDefault(x.Host)==x))Event31(entry.Host,"maintenance",MaintenanceEventSignature51(entry),entry.Phase=="Обслуживание завершено"?"Клиентская часть обслуживания завершена":entry.Phase,entry.Phase=="Требуется действие"?"Warning":"Info",entry.Detail,scope:entry.PlanId37.Length>0?entry.PlanId37:entry.StartedUtc);SaveMaintenance();RefreshAttentionButton();if(ComputerGrid.SelectedItem is ComputerRow selected&&maintenancePlans.ContainsKey(selected.Host))ShowCurrent();if(dispatch&&!TransportBudget41.Paused){await ReleaseFinishedPlans37();await SendQueue();}}}
 void QueueMaintenanceJob(MaintenancePlan p,TargetRecord captured,bool manual=false){
  // Persist the id before creating history/queue: recovery reuses the same job, never repeats deployment with a new id.
  if(p.NextJobId.Length==0){p.NextJobId=Guid.NewGuid().ToString();SaveMaintenance();}
  if(p.PlanId37.Length==0)p.PlanId37=p.JobId.Length>0?p.JobId:p.NextJobId;
  var job=History.FirstOrDefault(j=>j.Id==p.NextJobId);
  bool fallback=p.PostBootFallbackJobId==p.NextJobId;
  bool install47=!fallback&&p.Install&&!p.RecoveryCheck47&&!p.SearchAfterBoot49;
  if(job!=null&&(job.Steps.Count!=1||job.Steps[0].Kind!=(install47?"Updates":"UpdateScan")||(fallback||p.RecoveryCheck47||p.RecoverySearch230)&&(job.AutoInstall54||job.AutoReboot))){p.Done=true;p.Phase="Требуется действие";p.Detail="Сохранённый следующий шаг не соответствует текущей контрольной точке. Он не перезапущен; проверьте результат прежнего задания перед новым обслуживанием.";SaveMaintenance();return;}
  if(job==null){var t=Store.Clone(captured);t.Status="Queued";t.State=null;t.Output="";job=new(){UpdateSource54=p.UpdateSource54,WaitForInstaller208=p.RecoverySearch230,AutoInstall54=p.Install&&!p.RecoveryCheck47&&!fallback&&!p.ObservedReboot203&&!p.RecoverySearch230,PlanId37=p.PlanId37,SearchTimeoutMinutes37=Store.Read("search-minutes37.json",20),AutomaticChild31=true,Id=p.NextJobId,Name=p.RebootFlagsOnly203?"Контрольный поиск после проверки флагов":fallback||p.ObservedReboot203?"Контрольный поиск после перезагрузки":install47?"Полное обслуживание · продолжение":"Проверка результата · поиск и отчёт",OutputChannel="WSUS",Steps=new(){new(){Kind=install47?"Updates":"UpdateScan",Name=install47?"WSUS · установка и запрос отчёта":"WSUS · проверка и запрос отчёта"}},Targets=new(){t}};History.Insert(0,job);Save();}
  if(manual){job.Manual56=true;job.Immediate234=true;}
  if(p.JobId!=job.Id&&install47)p.Cycles++;if(p.RecoveryCheck47||p.RecoverySearch230){p.RecoveryJob230=job.Id;}p.JobId=job.Id;p.RecoveryCheck47=false;p.SearchAfterBoot49=false;p.RecheckAfterConnection52=false;p.NextJobId="";p.ReadyAfter=default;p.Phase=fallback?"Контрольный поиск после перезагрузки":"Выполняется обслуживание";p.Detail="";SaveMaintenance();
  foreach(var t in job.Targets.Where(t=>t.Host.Equals(p.Host,StringComparison.OrdinalIgnoreCase)&&t.Status=="Queued"&&t.State==null))if(!queue.Any(q=>q.Job.Id==job.Id&&q.Target.Host==t.Host))queue.Enqueue((job,t));
 }
 void RestoreMaintenanceQueues(){foreach(var p in maintenancePlans.Values.Where(p=>!p.Done&&!PlanExpired44(p,DateTimeOffset.UtcNow))){
  var id=p.NextJobId.Length>0?p.NextJobId:p.JobId;var job=History.FirstOrDefault(j=>j.Id==id);if(job==null)continue;
  foreach(var t in job.Targets.Where(t=>t.Host.Equals(p.Host,StringComparison.OrdinalIgnoreCase)&&t.Status=="Queued"&&t.State==null))if(!queue.Any(q=>q.Job.Id==job.Id&&q.Target.Host==t.Host))queue.Enqueue((job,t));
 }}
 bool ReuseBoot061(MaintenancePlan plan){
  if(!plan.SearchAfterBoot49||plan.RecoveryCheck47||plan.RecoverySearch230||plan.RecheckAfterConnection52||plan.ReadyAfter==default)return false;
  if(ManualPreparationPending(plan.Host)||HostJobs39(plan.Host).Any(x=>IsWsusJob(x.Job)&&ActiveTarget(x.Target)))return true;
  string existing=ExistingBootSearch061(plan.Host,plan.BootUtc,plan.UpdateSource54);
  if(existing.Length==0)return false;
  plan.JobId=existing;plan.NextJobId="";plan.SearchAfterBoot49=false;plan.ReadyAfter=default;
  plan.Phase="Выполняется обслуживание";plan.Detail="Использован поиск после перезагрузки · "+existing;
  SaveMaintenance();return true;
 }
 void QueuePostBootSearch(MaintenancePlan plan){
  if(App.RecoveryPending57||closing||TransportBudget41.Paused||plan.Install&&!AutoServiceEnabled)return;
  var row=Computers.FirstOrDefault(r=>r.Host.Equals(plan.Host,StringComparison.OrdinalIgnoreCase));
  if(row==null||row.Target.AdDisabled||ForeignControl37(plan.Host))return;
  if(Ready613(row)){plan.Done=true;plan.Phase=ReadyReason613;SaveMaintenance();return;}
  var target=ConnectionStore.Capture(row.Target);
  if(target.ConnectionIdentity!=plan.Identity||!CurrentEndpoint(target)||!CurrentIdentity(target))return;
  if(History.Any(j=>j.Id!=plan.PostBootFallbackJobId&&IsWsusJob(j)&&j.Targets.Any(t=>t.Host.Equals(plan.Host,StringComparison.OrdinalIgnoreCase)&&ActiveTarget(t))))return;
  if(HeaderRebootJob(row)!=null||ManualPreparationPending(plan.Host))return;

  if(ReuseBoot061(plan))return;
  if(rebootSnapshots.TryGetValue(plan.Host,out var last061)&&last061.BootUtc==plan.BootUtc&&WuaError061(last061.Error)){
   plan.Done=true;plan.Phase="Требуется действие";plan.Detail=StatusErrorSummary(last061.Error);SaveMaintenance();return;
  }
  if(plan.PostBootFallbackJobId.Length==0){
   plan.PostBootFallbackJobId=Guid.NewGuid().ToString();
   plan.NextJobId=plan.PostBootFallbackJobId;
   SaveMaintenance();
  }
  QueueMaintenanceJob(plan,target);
 }

 void ExpirePlans44(DateTimeOffset? time=null){
  var now=time??DateTimeOffset.UtcNow;
  foreach(var p in maintenancePlans.Values)NormalizePlan44(p);
  bool changed=false;
  foreach(var p in maintenancePlans.Values.Where(p=>!p.Done)){
   if(RetireIfDue067(p,now)){changed=true;continue;}
   var readinessDeadline=PostBootReadinessDeadline(p);
   if(PlanExpired44(p,now)){
    if(readinessDeadline.HasValue||p.PostBootFallbackJobId.Length>0){
     FinishPlan44(p.Host,false,"Срок плана обслуживания истёк.",quiet:true);
    }else{
     FinishPlan44(p.Host,false,"Срок автоматического продолжения истёк. Работающие клиентские задания не остановлены.");
    }
    changed=true;
   }else if(readinessDeadline is { } deadline&&deadline<=now){
    QueuePostBootSearch(p);
   }
  }
  if(changed){SaveMaintenance();Save();}
 }

 static string MaintenanceText(MaintenancePlan? plan,string jobId,string status,bool showOtherPlan){
  if(plan==null)return "";
  bool sameJob=jobId.Length>0&&(jobId==plan.JobId||jobId==plan.NextJobId||jobId==plan.PostBootFallbackJobId);
  if(!sameJob&&(!showOtherPlan||plan.Done))return "";
  bool rebootShown=sameJob&&status is ("AwaitingReboot" or "RebootScheduled")&&plan.Phase=="Ожидается перезагрузка";
  var detail=rebootShown&&plan.Detail.StartsWith("Связь восстановлена; проверяем ",StringComparison.Ordinal)?"":plan.Detail;
  string metadata="План начат: "+Display36.Date(plan.StartedUtc,true)+" · задание: "+plan.JobId+
   "\nРежим: "+(plan.Install?"полное обслуживание":"только поиск и отчёт")+
   (plan.Cycles>0?"; циклов: "+plan.Cycles+" / "+Limits234.Get("cycles"):"");
  string overview=rebootShown?"":"\n\n## План обслуживания\n"+plan.Phase+(detail.Length>0?"\n"+detail:"");
  return overview+"\n\n## Технические подробности · план обслуживания\n"+
   (rebootShown&&detail.Length>0?detail+"\n":"")+metadata;
 }
 void RefreshAttentionButton(){if(Batch236&&!painting236){attention236=true;Invalidate236();return;}if(AttentionButton==null)return;var rows=AttentionEntries36().Where(x=>x.Required).ToList();AttentionButton.Content="Требуют внимания · "+rows.Count;AttentionButton.Foreground=rows.Any(x=>x.Tone=="Error")?Theme.Tone("Error"):rows.Count>0?Theme.Tone("Warning"):Theme.Brush("TextPrimary");}
 void Attention_Click(object sender,RoutedEventArgs e)=>AttentionWindow36().ShowDialog();
 async void FullMaintenance_Click(object sender,RoutedEventArgs e)=>await Guard(async()=>{if(SelectedUpdateSource54()=="WSUS")ReadWsus();MicrosoftBox.IsChecked=false;RebootBox.IsChecked=false;await Submit(new(){new(){Kind="Updates",Name="Полное обслуживание · установка и запрос отчёта"}},"WSUS",fullMaintenance:true);});
}


