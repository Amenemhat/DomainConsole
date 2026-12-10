using DomainConsole.Shared;
using System.Windows;
using System.Windows.Controls;
namespace DomainConsole;
public sealed class RebootPlan {public string DispatchUtc {get;set;}="";public int? DispatchExitCode {get;set;}public string DispatchError {get;set;}="";public bool Cancelled {get;set;}public string RequestedUtc {get;set;}="";public string DueUtc {get;set;}="";public string BeforeBootUtc {get;set;}="";}
public sealed class PostRebootSettings {public int ProbeSeconds {get;set;}=60;public int SettleSeconds {get;set;}=120;public bool Scan {get;set;}}
public partial class MainWindow {
 PostRebootSettings postReboot=Store.Read("post-reboot-settings.json",new PostRebootSettings());
 void RegisterRebootPlan(RemoteJob? job,ComputerRow row,PollResult data){if(job==null)return;if(data.RebootPlan==null)return;bool header=job.Name=="Перезагрузка текущего компьютера";if(!header&&data.State?.Status!="RebootScheduled")return;
  if(!rebootWatches.TryGetValue(row.Host,out var watch)||watch.JobId!=job.Id){if(rebootWatches.TryGetValue(row.Host,out var existing)&&existing.JobId!=job.Id&&DateTimeOffset.TryParse(existing.RequestedUtc,out var newer)&&DateTimeOffset.TryParse(data.RebootPlan.RequestedUtc,out var older)&&newer>older)return;WatchReboot(job,row.Host,0);watch=rebootWatches[row.Host];}
  var plan=data.RebootPlan;watch.DispatchUtc=plan.DispatchUtc;watch.DispatchExitCode=plan.DispatchExitCode??(!header&&data.State?.Status=="RebootScheduled"?0:null);watch.DispatchError=plan.DispatchError;
  if(plan.Cancelled){watch.Done=true;watch.Phase="Перезагрузка отменена до отправки команды";watch.LastError="";Store.Write("reboot-watches.json",rebootWatches);return;}
  if(plan.DispatchExitCode is not null and not 0||plan.DispatchError.Length>0){watch.Done=true;watch.Phase="Команда перезагрузки не принята";watch.LastError=plan.DispatchError.Length>0?plan.DispatchError:"shutdown: код "+plan.DispatchExitCode;Store.Write("reboot-watches.json",rebootWatches);return;}
  if(watch.Confirmed){Store.Write("reboot-watches.json",rebootWatches);return;}if(!DateTimeOffset.TryParse(plan.RequestedUtc,out _)||!DateTimeOffset.TryParse(plan.DueUtc,out var due)||!DateTimeOffset.TryParse(data.ClientUtc,out var now))return;
  watch.RequestedUtc=plan.RequestedUtc;watch.BeforeBootUtc=plan.BeforeBootUtc;watch.ExpectedUtc=DateTimeOffset.UtcNow.AddSeconds((due-now).TotalSeconds);watch.Confirmed=true;watch.Scan=job.ScanAfterReboot;watch.ExplicitScan51=job.ExplicitRebootScan51;watch.Phase="Ожидается назначенная перезагрузка";watch.Next=watch.ExpectedUtc.AddSeconds(Math.Max(15,postReboot.ProbeSeconds));watch.Until=watch.ExpectedUtc.AddDays(2);Store.Write("reboot-watches.json",rebootWatches);
 }
 async Task TryResetRebootPoll51(string host,RebootWatch watch,TargetRecord target,Func<TargetRecord,Task<string>>? reset=null){
  if(TransportBudget41.Paused||watch.Done||!watch.Confirmed||watch.PollResetAttempted51||watch.ExpectedUtc>DateTimeOffset.UtcNow||!repairingCollectors47.Add(host))return;
  var generation=PollingControl43.Token;
  bool Current51()=>!closing&&!TransportBudget41.Paused&&!generation.IsCancellationRequested&&!watch.Done&&CurrentEndpoint(target)&&rebootWatches.TryGetValue(host,out var current)&&ReferenceEquals(current,watch);
  try{
   if(!Current51())return;
   watch.PollResetAttempted51=true;Store.Write("reboot-watches.json",rebootWatches);
   Event31(host,"reboot-poll51","reset","Восстановление опроса после перезагрузки","Info","Одна попытка штатного сброса собственного сборщика; установки не останавливаются.",scope:watch.JobId);
   var recovered53=await RecoverCollectorStatus53(target,reset);
   if(!Current51())return;
   AllowStatusRetry53(host);
   if(recovered53!=null){ReadSucceeded34(host,"флаги и аптайм");ApplyClientSnapshot(host,recovered53);watch.Phase="Сборщик восстановлен · свежий статус получен";watch.LastError="";watch.Next=DateTimeOffset.UtcNow;}
   else{watch.Phase="Сборщик сброшен · ожидается свежая проверка";watch.LastError="Свежий результат пока не получен";watch.Next=DateTimeOffset.UtcNow.AddMinutes(2);}
  }catch(Exception ex){if(Current51()){watch.LastError="Автоматический сброс опроса не подтверждён: "+ShortConnectionError(ex.Message);watch.Phase="Требуется восстановление опроса";Event31(host,"reboot-poll51","failed",watch.Phase,"Warning",watch.LastError,scope:watch.JobId);}}
  finally{repairingCollectors47.Remove(host);Store.Write("reboot-watches.json",rebootWatches);}
 }
 static string RebootHeadline51(RebootWatch w,DateTimeOffset now){
  if(!w.Confirmed)return "Назначение перезагрузки ещё не подтверждено клиентом";
  if(w.ExpectedUtc>now){var left=w.ExpectedUtc-now;return "Перезагрузка назначена · через "+(left.TotalHours>=1?((int)left.TotalHours).ToString("00")+":":"")+left.Minutes.ToString("00")+":"+left.Seconds.ToString("00");}
  if(w.ReadyAfter!=default)return "Новая загрузка подтверждена · проверка состояния";
  return w.Overdue?w.Phase:"Ожидается ответ после перезагрузки";
 }
 // Fresh snapshots from either manual recovery or the normal poll advance the
 // same checkpoint. No new remote work is launched from snapshot presentation.
 void ObserveRebootCheckpoint51(string host,RebootSnapshot snapshot){
  var now=DateTimeOffset.UtcNow;
  if(!DateTimeOffset.TryParse(snapshot.BootUtc,out var boot)||!DateTimeOffset.TryParse(snapshot.CollectedUtc,out var at)||at<boot||at>now.AddMinutes(1)||now-at>TimeSpan.FromMinutes(5))return;
  bool returned=false;
  if(rebootWatches.TryGetValue(host,out var watch)&&!watch.Done&&watch.Confirmed&&RebootReturned(watch,snapshot)){
   returned=true;ObserveWatchBoot(watch,snapshot,now);
   if(watch.ReadyAfter==default){
    if(History.Any(j=>j.Id==watch.JobId&&j.Name=="Перезагрузка текущего компьютера"))RetireQueuedAfterBoot(host,watch);
    watch.ReadyAfter=now.AddSeconds(Math.Clamp(postReboot.SettleSeconds,0,1800));
   }
   watch.Phase="Новая загрузка подтверждена · проверка состояния";watch.Next=watch.ReadyAfter>now?watch.ReadyAfter:now;
   Store.Write("reboot-watches.json",rebootWatches);
  }
  if(maintenancePlans.TryGetValue(host,out var p)&&!p.Done&&p.Phase=="Ожидается перезагрузка"){
   var state=History.FirstOrDefault(j=>j.Id==p.JobId)?.Targets.FirstOrDefault(t=>t.Host.Equals(host,StringComparison.OrdinalIgnoreCase))?.State;
   bool afterInstall=RequiresPostInstallBoot203(state);
   if(afterInstall?(!DateTimeOffset.TryParse(state!.Ended,out var ended)||boot<=ended):
      !returned&&!RebootSnapshotPolicy.NewBoot(new(){BootUtc=p.BootUtc},snapshot))return;
   p.BootUtc=snapshot.BootUtc;p.SearchAfterBoot49=true;p.Phase="После перезагрузки: ожидание готовности";p.Detail="";
   p.ReadyAfter=now.AddSeconds(Math.Clamp(postReboot.SettleSeconds,0,1800));p.Next=p.ReadyAfter;SaveMaintenance();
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
 async Task ContinueAfterReboot(string host,RebootWatch watch,TargetRecord target,Func<TargetRecord,Task<LiveUpdateActivity>>? activityProbe49=null){var generation49=PollingControl43.Token;bool auto49=AutoServiceEnabled;if(watch.FollowupId.Length>0&&History.Any(j=>j.Id==watch.FollowupId)){EnsureFollowupJob(host,watch,target);return;}if(!watch.Scan){if(!rebootSnapshots.TryGetValue(host,out var checked53)||checked53.Required==null||checked53.Error.Length>0){watch.Phase="Новая загрузка подтверждена · проверка флагов неполная";watch.LastError=checked53?.Error??"Снимок клиента не получен";return;}watch.Phase="Перезагрузка подтверждена; статус обновлён"+(rebootSnapshots.GetValueOrDefault(host)?.Required==true?". Клиент снова требует перезагрузку":rebootSnapshots.GetValueOrDefault(host)?.Required==null?". Флаги перезагрузки прочитаны не полностью":"");watch.Done=true;return;}
  if(History.Any(j=>IsWsusJob(j)&&j.Targets.Any(t=>t.Host.Equals(host,StringComparison.OrdinalIgnoreCase)&&(t.Status is "Queued" or "Sending" or "Submitted" or "Running")))){watch.LastError="Есть активное задание WSUS; поиск отложен";return;}
  var live=await (activityProbe49??remote.LiveUpdates)(target);if(!watch.Scan||!rebootWatches.TryGetValue(host,out var currentWatch49)||!ReferenceEquals(watch,currentWatch49)||closing||TransportBudget41.Paused||generation49.IsCancellationRequested||watch.Done||!CurrentEndpoint(target)||!CurrentIdentity(target)||auto49!=AutoServiceEnabled)return;if(live.InstallerBusy||live.InstallationEvidence.Length>0||live.Limitation.Length>0){watch.LastError="Клиент ещё занят либо его готовность не подтверждена; поиск отложен";return;}
  EnsureFollowupJob(host,watch,target);
 }
 void EnsureFollowupJob(string host,RebootWatch watch,TargetRecord target){if(maintenancePlans.TryGetValue(host,out var maintenance)&&!maintenance.Done){watch.Done=true;watch.Phase="Перезагрузка подтверждена; продолжает сценарий обслуживания";watch.LastError="";return;}if(watch.FollowupId.Length==0){watch.FollowupId=Guid.NewGuid().ToString();Store.Write("reboot-watches.json",rebootWatches);}var job=History.FirstOrDefault(j=>j.Id==watch.FollowupId);if(job==null){var t=Store.Clone(target);t.Status="Queued";t.State=null;t.Output="";job=new(){AutoInstall54=AutoServiceEnabled,UpdateSource54=History.FirstOrDefault(j=>j.Id==watch.JobId)?.UpdateSource54??"Policy",SearchTimeoutMinutes37=Store.Read("search-minutes37.json",20),AutomaticChild31=!watch.ExplicitScan51,Id=watch.FollowupId,Name="После перезагрузки: проверка обновлений",OutputChannel="WSUS",Targets=new(){t},Steps=new(){new(){Kind="UpdateScan",Name="WSUS · поиск после перезагрузки"}}};History.Insert(0,job);if(AutoServiceEnabled)BeginMaintenance(job);Save();}foreach(var t in job.Targets.Where(t=>t.Status=="Queued"&&t.State==null))if(!queue.Any(q=>q.Job.Id==job.Id&&q.Target.Host==t.Host))queue.Enqueue((job,t));watch.Done=true;watch.Phase="После перезагрузки создано задание поиска";watch.LastError="";}
 void RestoreFollowupQueues(){foreach(var entry in rebootWatches.Where(x=>x.Value.FollowupId.Length>0)){var job=History.FirstOrDefault(j=>j.Id==entry.Value.FollowupId);if(job!=null)foreach(var t in job.Targets.Where(t=>t.Status=="Queued"&&t.State==null))if(!queue.Any(q=>q.Job.Id==job.Id&&q.Target.Host==t.Host))queue.Enqueue((job,t));}}

 async Task MonitorReboots(){if(App.RecoveryPending57||TransportBudget41.Paused||checkingReboots||closing)return;checkingReboots=true;var generation49=PollingControl43.Token;try{foreach(var entry in rebootWatches.Where(x=>!x.Value.Done&&x.Value.Next<=DateTimeOffset.UtcNow).Take(2).ToList()){
  var host=entry.Key;var watch=entry.Value;var job=History.FirstOrDefault(j=>j.Id==watch.JobId);var target=job?.Targets.FirstOrDefault(t=>t.Host.Equals(host,StringComparison.OrdinalIgnoreCase));watch.Next=DateTimeOffset.UtcNow.AddSeconds(Math.Clamp(postReboot.ProbeSeconds,30,600));var captured49=target==null?null:ConnectionStore.Capture(target);bool Current49()=>!closing&&!TransportBudget41.Paused&&!generation49.IsCancellationRequested&&!watch.Done&&captured49!=null&&CurrentEndpoint(captured49)&&CurrentIdentity(captured49)&&rebootWatches.TryGetValue(host,out var current49)&&ReferenceEquals(current49,watch);
  if(target==null||target.Status=="Cancelled"){watch.Done=true;watch.Phase="Наблюдение отменено";continue;}
  if(DateTimeOffset.UtcNow>watch.Until){watch.Done=true;watch.Phase="Ожидание возврата/продолжения завершено по сроку";continue;}
  if(!watch.Confirmed&&target.State!=null&&target.State.SchemaVersion<28&&DateTimeOffset.TryParse(target.State.Started,out var legacyStart)){watch.Confirmed=true;watch.RequestedUtc=legacyStart.ToString("o");watch.Scan=false;watch.Phase="Прежнее наблюдение: только проверка возврата";}
  if(!watch.Confirmed&&target.Status is ("Failed" or "LaunchRejected" or "AccessDenied")){watch.Done=true;watch.Phase="Назначение перезагрузки не подтверждено";watch.LastError=target.State?.Error??target.Status;continue;}
  try{if(!CurrentIdentity(target)){watch.Done=true;watch.Phase="Наблюдение остановлено: идентичность клиента изменена";continue;}
   if(LostObservation51(host))continue;
   // A terminal collector wait is not due, so the old early return made its
   // recovery catch unreachable. Only retry the known exhausted or orphaned collector,
   // never disabled, incompatible or access-denied installations.
   if(RecoverableCollector53(RemoteService.SnapshotWait42(captured49!))){await TryResetRebootPoll51(host,watch,captured49!);continue;}
   if(!RemoteService.SnapshotDue42(captured49!))continue;
   var started38=DateTimeOffset.UtcNow;watch.LastProbeUtc=DateTimeOffset.UtcNow.ToString("o");var snapshot=await remote.ReadRebootState(captured49!,rebootJobId:job!.Id);if(!Current49())continue;ConnectionSucceeded(host,DateTimeOffset.TryParse(watch.LastProbeUtc,out var probe38)?probe38:default);
   if(snapshot.RebootPlan!=null)RegisterRebootPlan(job,new ComputerRow(target,job.Id),new(){RebootPlan=snapshot.RebootPlan,ClientUtc=snapshot.ClientUtc,State=target.State});
   if(watch.Done)continue;ReadSucceeded34(host,"флаги и аптайм");ApplyClientSnapshot(host,snapshot);if(!watch.Confirmed){watch.Phase="Клиент отвечает; план перезагрузки ещё не получен";watch.LastResponseUtc=DateTimeOffset.UtcNow.ToString("o");watch.LastBootUtc=snapshot.BootUtc;continue;}ObserveWatchBoot(watch,snapshot,DateTimeOffset.UtcNow);
   if(!RebootReturned(watch,snapshot))continue;
   if(job!.Name=="Перезагрузка текущего компьютера"&&watch.ReadyAfter==default)RetireQueuedAfterBoot(host,watch);
   if(watch.ReadyAfter==default){watch.ReadyAfter=DateTimeOffset.UtcNow.AddSeconds(Math.Clamp(postReboot.SettleSeconds,0,1800));watch.Phase="Перезагрузка подтверждена; ожидание готовности служб";watch.Next=watch.ReadyAfter;watch.LastError="";continue;}
   if(DateTimeOffset.UtcNow<watch.ReadyAfter)continue;
   try{var settings=ReadWsus();var reply=(await remote.WsusOverview(settings,new(){host},CancellationToken.None)).SingleOrDefault();if(!Current49())continue;if(reply?.Found==true&&reply.Report!=null&&reply.Error.Length==0){var started=reportCache.GetValueOrDefault(host)?.Started??"";SaveReportCache(host,reply.Report,settings.Host+":"+settings.Port,started,false);serverReports[host]=reply.Report.Format(settings.Host+":"+settings.Port,started);}}catch(Exception ex){if(!Current49())continue;overviewErrors[host]=ex.Message;}
   watch.Phase="Возврат подтверждён; проверка готовности";if(Current49())await ContinueAfterReboot(host,watch,captured49!);
  }catch(PollWait42 wait42){if(!Current49())continue;RecordPollWait42(host,"флаги и аптайм",wait42);watch.Phase="Ожидается восстановление опроса";watch.LastError=wait42.Message;if(RecoverableCollector53(wait42))await TryResetRebootPoll51(host,watch,captured49!);}catch(Exception ex) when(ex is RebootProbeException || ex is RemoteDataException){if(!Current49())continue;ConnectionSucceeded(host,DateTimeOffset.TryParse(watch.LastProbeUtc,out var probe38)?probe38:default);RecordStatusDiagnostic(host,new(){CollectedUtc=DateTime.UtcNow.ToString("o"),Error=ex.Message});watch.Phase="Клиент отвечает; диагностический снимок не получен";watch.LastError="Повторный опрос запланирован; подробности в журнале";}catch(Exception ex){if(!Current49())continue;ConnectionFailed(host,ex.Message,DateTimeOffset.TryParse(watch.LastProbeUtc,out var probe38)?probe38:default);watch.Phase=watch.DispatchExitCode==0?"Команда перезагрузки принята; ожидается восстановление связи":"Связь пока недоступна; отправка команды перезагрузки не подтверждена";watch.LastError="При подключении через VPN может потребоваться подключить его на клиенте.";}
  finally{Store.Write("reboot-watches.json",rebootWatches);RefreshOutcomes();if(CurrentHost(host))ShowCurrent();}
 }}finally{Store.Write("reboot-watches.json",rebootWatches);checkingReboots=false;await SendQueue();}}
 void SavePostReboot_Click(object sender,RoutedEventArgs e)=>Guard(()=>{if(!int.TryParse(RebootProbeSeconds.Text,out var probe)||probe<30||probe>600||!int.TryParse(RebootSettleSeconds.Text,out var settle)||settle<0||settle>1800)throw new Exception("Период: 30–600 секунд; готовность: 0–1800 секунд.");postReboot=new(){ProbeSeconds=probe,SettleSeconds=settle,Scan=PostRebootScan.IsChecked==true};Store.Write("post-reboot-settings.json",postReboot);Notify("Параметры наблюдения сохранены. Уже назначенные действия поиска не меняются.");});
 void PostRebootInfo_Click(object sender,RoutedEventArgs e){var row=Current();if(!rebootWatches.TryGetValue(row.Host,out var watch)){Notify("Наблюдение за перезагрузкой этого ПК не назначено.");return;}var window=new Window{Owner=this,Title="После перезагрузки · "+row.Name,Width=500,SizeToContent=SizeToContent.Height,WindowStartupLocation=WindowStartupLocation.CenterOwner};var panel=new StackPanel{Margin=new(16)};panel.Children.Add(new TextBlock{Text=PostRebootText(row.Host)+"\nПоиск после возврата: "+(watch.Scan?"включён":"выключен"),TextWrapping=TextWrapping.Wrap});var stop=new Button{Content="Прекратить наблюдение и продолжение",IsEnabled=!watch.Done};stop.Click+=(s,a)=>{watch.Done=true;watch.Phase="Наблюдение остановлено пользователем";Store.Write("reboot-watches.json",rebootWatches);window.Close();};panel.Children.Add(stop);panel.Children.Add(new TextBlock{Text="Это не отменяет перезагрузку и не останавливает уже созданное задание поиска. Для них используйте соответствующие кнопки отмены.",TextWrapping=TextWrapping.Wrap});window.Content=panel;window.ShowDialog();}
}

