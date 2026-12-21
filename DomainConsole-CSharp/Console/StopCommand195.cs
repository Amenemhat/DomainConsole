using System.Windows;
using DomainConsole.Shared;

namespace DomainConsole;

public partial class MainWindow {
 readonly HashSet<string> stoppingJobs=new(StringComparer.OrdinalIgnoreCase);
 readonly Dictionary<string,TaskCompletionSource> sendingReceipts195=new(StringComparer.OrdinalIgnoreCase);
 readonly Dictionary<string,(DateTimeOffset At,string Text)> commandStops195=new(StringComparer.OrdinalIgnoreCase);

 static string StopKey195(string id,string host)=>id+"|"+host;

 string? CommandStopText195(RemoteJob job,TargetRecord target,DateTimeOffset now){
  if(target.State?.StopStatus=="ForceRequired")return target.State.StopMessage;
  string key=StopKey195(job.Id,target.Host);
  if(commandStops195.TryGetValue(key,out var request)){
   return now-request.At<Limits234.Seconds("stopTime")?request.Text:
    "Остановка "+job.Name+" · завершение пока не подтверждено. Можно проверить результат в истории.";
  }
  return stoppingJobs.Contains(key)?"Останавливаем "+job.Name+" · ждём ответ клиента.":null;
 }

 void PauseForStop238(string host,string id){
  if(scenarios215.TryGetValue(host,out var run)&&(run.JobId==id||run.PendingJob237==id||run.SearchJob217==id)){
   run.Paused=true;run.Detail="Остановка запрошена вручную · автоматическое продолжение приостановлено";SaveScenarios215();
  }
 }
 async Task StopTarget195(RemoteJob job,TargetRecord target){
  if(!ActiveTarget(target)){Notify("Это задание уже завершено или его запуск не подтверждён.");return;}
  string key=StopKey195(job.Id,target.Host);
  if(stoppingJobs.Contains(key)){Notify("Запрос остановки этого задания уже выполняется.");return;}
  var stop=StopPolicy47.For(job,target.State);
  var row=new ComputerRow(target,job.Id);
  var dialog=new StopChoice(this,row.Name,stop.Force,stop.Wua,stop.Immediate,stop.Command,stop.Wua,
   stop.CanEscalateDownload(target.State),job.Name,job.PlainManualCommand195());
  if(dialog.ShowDialog()!=true)return;
  if(!ActiveTarget(target)){Notify("Задание уже завершилось.");return;}
  if(!stoppingJobs.Add(key))return;
  if(target.Status=="Sending")cancelDuring237.Add(key);
  if(IsWsusJob(job))PauseForStop238(target.Host,job.Id);
  bool commandNow=!IsWsusJob(job)&&dialog.Mode is ("now" or "force");
  try{
   if(dialog.Mode=="force"&&stop.Wua){await ForceWsus(row);return;}
   if(target is {Status:"Queued",State:null}){
    var pending=queue.Where(q=>q.Job.Id!=job.Id||!q.Target.Host.Equals(target.Host,StringComparison.OrdinalIgnoreCase)).ToList();
    queue.Clear();
    foreach(var item in pending)queue.Enqueue(item);
    CompleteLocalCancellation(target.Host,job.Id,"Задание удалено из очереди; команда не отправлялась.");
    return;
   }
   if(IsWsusJob(job)&&maintenancePlans.TryGetValue(target.Host,out var plan)&&!plan.Done&&plan.JobId==job.Id)FinishPlan44(target.Host);
   if(commandNow)commandStops195[key]=(DateTimeOffset.UtcNow,"Остановка "+job.Name+" · ждём ответ клиента.");
   if(CurrentHost(target.Host))ShowCurrent();
   Notify("Отправляется запрос остановки · "+row.Name+" · "+job.Name);
   var reply=await RequestStop195(job,target,dialog.Mode,remote.Cancel);
   Notify(reply.Message);
   Event31(target.Host,"stop195",job.Id,"Остановка задания",reply.Status=="Cancelled"?"Info":"Warning",reply.Message,scope:job.Id);
   if(commandNow&&ActiveTarget(target))commandStops195[key]=(DateTimeOffset.UtcNow,reply.Message);
   await Poll(row,true);
   if(reply.Status=="Cancelled"&&ActiveTarget(target))CompleteLocalCancellation(target.Host,job.Id,reply.Message);
  }catch(Exception ex){
   if(commandNow&&ActiveTarget(target))commandStops195[key]=(DateTimeOffset.UtcNow,"Остановка не подтверждена · "+ex.Message);
   Event31(target.Host,"stop195",job.Id,"Остановка не подтверждена","Warning",ex.Message,scope:job.Id);
   throw;
  }finally{
   stoppingJobs.Remove(key);
   if(!ActiveTarget(target))commandStops195.Remove(key);
   RefreshActivity();
   if(CurrentHost(target.Host))ShowCurrent();
   await SendQueue();
  }
 }

 async Task<CancellationReply> RequestStop195(RemoteJob job,TargetRecord target,string mode,
  Func<TargetRecord,string,string,Task<CancellationReply>> cancel){
  sendingReceipts195.TryGetValue(StopKey195(job.Id,target.Host),out var sending);
  var reply=await cancel(target,job.Id,mode);
  if(reply.Status!="NotSubmitted"||sending==null)return reply;
  try{await sending.Task.WaitAsync(Limits234.Seconds("stopTime"));}
  catch(TimeoutException){
   _=Guard(async()=>{await sending.Task;if(ActiveTarget(target)){
    var retry=await cancel(target,job.Id,mode);
    Event31(target.Host,"stop195",job.Id,"Повтор остановки после передачи","Info",retry.Message,scope:job.Id);
    await Poll(new ComputerRow(target,job.Id),true);
   }});
   return new(){Status="Pending",Message="Передача не подтверждена. Остановка будет повторена после передачи."};
  }
  if(!ActiveTarget(target))return new(){Status=target.Status,Message="Передача закончилась: "+ComputerRow.StatusText(target.Status)+"."};
  return await cancel(target,job.Id,mode);
 }
}
