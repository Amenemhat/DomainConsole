using DomainConsole.Shared;
namespace DomainConsole;

public partial class MainWindow {
 const string QuietFile259="stop-until259.json";
 readonly Dictionary<string,DateTimeOffset> quiet259=new(Store.Read(QuietFile259,new Dictionary<string,DateTimeOffset>()),StringComparer.OrdinalIgnoreCase);
 readonly Dictionary<string,long> epoch259=new(StringComparer.OrdinalIgnoreCase);
 readonly Dictionary<string,Task<bool>> stopping259=new(StringComparer.OrdinalIgnoreCase);
 readonly HashSet<string> replacing259=new(StringComparer.OrdinalIgnoreCase);
 bool Quiet259(string host,DateTimeOffset now)=>quiet259.GetValueOrDefault(host)>now;
 bool Quiet259(string host)=>Quiet259(host,DateTimeOffset.UtcNow);
 bool AgentActive259(string host)=>HostJobs39(host).Any(x=>IsWsusJob(x.Job)&&x.Target.Status is ("Running" or "Submitted")&&
   CurrentIdentity(x.Target)&&CurrentEndpoint(x.Target)&&StatusReceiptFresh(x.Target));
 bool Held259(string host)=>Quiet259(host)||stopping259.ContainsKey(host);
 static bool IsLegacyStop259(ClientScenario215 run)=>run.Detail=="Проверка остановлена"||
  run.Detail.StartsWith("Остановка запрошена вручную",StringComparison.Ordinal);
 void Hold259(string host,DateTimeOffset now){
  if(Quiet259(host,now))return;
  quiet259[host]=now+Limits234.Minutes("stopPause");
  QueueWrite236(QuietFile259,quiet259);
 }
 void ReturnDue259(DateTimeOffset now){
  if(quiet259.Count==0)return;
  bool changed=false;
  foreach(var host in quiet259.Keys.ToArray()){
   if(Quiet259(host,now)||stopping259.ContainsKey(host))continue;
   quiet259.Remove(host);changed=true;
   Event31(host,"resume259",now.ToString("o"),"Пауза после остановки завершена","Info","Дальше действуют общие настройки опроса и автоматики.");
  }
  if(changed)QueueWrite236(QuietFile259,quiet259);
 }
 readonly Dictionary<string,long> replaced063=new(StringComparer.OrdinalIgnoreCase);
 long Generation063(string host,string channel)=>epoch259.GetValueOrDefault(host)+(channel=="WSUS"?replaced063.GetValueOrDefault(host):0);
 void EndLocal259(ComputerRow row,bool replacing=false){
  string host=row.Host;
  if(replacing){
   replaced063[host]=replaced063.GetValueOrDefault(host)+1;
   preparing60.Remove(PreparationKey60(host,"WSUS"));
   if(reportWaiting.TryGetValue(host,out var oldWait)){
    oldWait.Stopped=true;wsusChecked.Add(oldWait.Id+host);QueueWrite236("report-waits.json",reportWaiting);
   }
   Event31(host,"replace063",replaced063[host].ToString(),"Запрошена замена проверки","Info","Ручные команды и наблюдение за перезагрузкой сохранены.");
   return;
  }
  epoch259[host]=epoch259.GetValueOrDefault(host)+1;
  Hold259(host,DateTimeOffset.UtcNow);
  preparing60.Remove(PreparationKey60(host,"WSUS"));
  preparing60.Remove(PreparationKey60(host,"Commands"));
  if(scenarios215.TryGetValue(host,out var run)){
   scenarios215[host]=run.AfterStop259();SaveScenarios215();
  }
  if(reportWaiting.TryGetValue(host,out var report)){
   report.Stopped=true;wsusChecked.Add(report.Id+host);
   QueueWrite236("report-waits.json",reportWaiting);
  }
  if(reportRecoveries.TryGetValue(host,out var recovery)){recovery.Done=true;SaveReportRecoveries();}
  if(rebootWatches.TryGetValue(host,out var watch)){
   watch.Done=true;watch.Scan=false;QueueWrite236("reboot-watches.json",rebootWatches);
  }
  if(maintenancePlans.TryGetValue(host,out var plan)&&!plan.Done)FinishPlan44(host);
  waitingInstall234.Remove(host);ResetJobBits187(host);
  TransportBudget41.CancelReads259(ConnectionStore.Capture(row.Target));
  Event31(host,"stop259",epoch259[host].ToString(),"Работа консоли остановлена","Info",
   "Обычный опрос с "+ScenarioTime215(quiet259[host])+" · ручные команды доступны");
 }
 static bool Stoppable060(TargetRecord t)=>ActiveTarget(t)||t.Status!="LaunchRejected"&&PendingExit240(t.State);
 bool CanStop060(ComputerRow row){
  var host=row.Host;
  if(stopping259.ContainsKey(host)||row.Target.AdDisabled||ForeignControl37(host))return false;
  if(ManualPreparationPending(host)||CanStopReportWait(host))return true;
  if(HostJobs39(host).Any(x=>Stoppable060(x.Target)&&CurrentIdentity(x.Target)&&CurrentEndpoint(x.Target)&&
     !commandStops195.ContainsKey(StopKey195(x.Job.Id,host))))return true;
  return !Quiet259(host)&&(steps234.Contains(host)||reviews234.Contains(host)||bits234.Contains(host)||
    backgroundReading.ContainsKey(host)||waitingInstall234.ContainsKey(host)||
    (maintenancePlans.TryGetValue(host,out var plan)&&!plan.Done)||
    (reportRecoveries.TryGetValue(host,out var recovery)&&!recovery.Done)||
    (rebootWatches.TryGetValue(host,out var watch)&&!watch.Done)||
    (scenarios215.TryGetValue(host,out var run)&&!run.Finished&&!run.Paused&&run.Next!=default));
 }
 async Task<bool> StopClient259(ComputerRow row,bool replacing=false,Func<TargetRecord,string,string,Task<CancellationReply>>? cancel=null){
  var host=row.Host;
  if(stopping259.TryGetValue(host,out var prior)){
   // Concurrent stop and replacement share the same acknowledgement.
   return await prior;
  }
  var result=new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
  stopping259.Add(host,result.Task);
  bool ok=false;
  try{
   var active=HostJobs39(host).Where(x=>Stoppable060(x.Target)&&CurrentIdentity(x.Target)&&CurrentEndpoint(x.Target)&&
      (!replacing||IsWsusJob(x.Job))).ToArray();
   if(Quiet259(host)&&!ManualPreparationPending(host)&&!CanStopReportWait(host)){
    if(active.Length==0)return ok=true;
    if(!replacing&&active.All(x=>commandStops195.ContainsKey(StopKey195(x.Job.Id,host))))return false;
   }
   if(replacing&&active.Any(x=>x.Job.Steps.Count!=1||x.Job.Steps[0].Kind!="UpdateScan")){Notify("Другая операция обслуживания активна. Проверка её не остановит.");return false;}
   if(replacing&&active.Any(x=>x.Target.State is {} s&&(s.WaitPhase207==UpdateWaitPhase.Install||s.Stage.StartsWith("Установка",StringComparison.Ordinal)))){
    Notify("Windows устанавливает обновление. Повторный поиск не запущен.");return false;
   }
   EndLocal259(row,replacing);
   var left=queue.Where(x=>!active.Any(a=>a.Job.Id==x.Job.Id&&a.Target.Host==x.Target.Host)).ToArray();
   queue.Clear();foreach(var request in left)queue.Enqueue(request);
   foreach(var (job,target) in active){
    if(target.Status=="Sending")cancelDuring237.Add(StopKey195(job.Id,host));
    if(target.Status=="Queued"&&target.State==null)CompleteLocalCancellation(host,job.Id,"Остановлено до отправки.");
    else commandStops195[StopKey195(job.Id,host)]=(DateTimeOffset.UtcNow,replacing?"Перезапускаем проверку":"Останавливаем задание");
   }
   RefreshActivity();if(CurrentHost(host))ShowCurrent();
   async Task<bool> StopOne(RemoteJob job,TargetRecord target){
    var key=StopKey195(job.Id,host);
    if(!stoppingJobs.Add(key))return false;
    try{
     var reply=await RequestStop195(job,target,"now",cancel??remote.Cancel);
     if(reply.Status=="Cancelled"&&ActiveTarget(target))CompleteLocalCancellation(host,job.Id,reply.Message);
     else if(Stoppable060(target)&&reply.Status.Length>0&&reply.Status!="Pending")await Poll(new ComputerRow(target,job.Id),true);
     var confirmed=!Stoppable060(target);
     if(!confirmed)commandStops195[key]=(DateTimeOffset.UtcNow,"В консоли остановлено · завершение на клиенте не подтверждено");
     Event31(host,"stop195",job.Id,confirmed?"Завершение подтверждено":"Остановка не подтверждена",confirmed?"Info":"Warning",reply.Message,scope:job.Id);
     return confirmed;
    }catch(Exception ex){
     commandStops195[key]=(DateTimeOffset.UtcNow,"Остановка не подтверждена · "+ShortConnectionError(ex.Message));
     Event31(host,"stop195",job.Id,"Остановка не подтверждена","Warning",ex.Message,scope:job.Id);
     return false;
    }finally{stoppingJobs.Remove(key);if(!Stoppable060(target))commandStops195.Remove(key);}
   }
   ok=(await Task.WhenAll(active.Where(x=>Stoppable060(x.Target)).Select(x=>StopOne(x.Job,x.Target)))).All(x=>x);
   if(!ok)Notify(row.Name+" · в консоли остановлено. Завершение на клиенте не подтверждено.");
   return ok;
  }finally{
   stopping259.Remove(host);result.TrySetResult(ok);RefreshActivity();if(CurrentHost(host))ShowCurrent();
  }
 }
 async Task<bool> ReplaceCheck259(ComputerRow row){
  string host=row.Host;
  if(!replacing259.Add(host))return false;
  try{
   var pending=StopClient259(row,true);
   var epoch=epoch259.GetValueOrDefault(host);
   return await pending&&!closing&&epoch==epoch259.GetValueOrDefault(host)&&CurrentIdentity(row.Target)&&CurrentEndpoint(row.Target);
  }finally{replacing259.Remove(host);}
 }
}
