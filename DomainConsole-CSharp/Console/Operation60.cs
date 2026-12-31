using System.Windows;
using DomainConsole.Shared;
namespace DomainConsole;
public partial class MainWindow {
 sealed record Work60(string Text,bool Busy,int? Percent=null,bool Interrupted=false,bool Fast=false,bool Reboot=false);
 static bool TransferStage(RemoteState? state)=>state!=null&&(state.Stage.StartsWith("Установка",StringComparison.OrdinalIgnoreCase)||state.Stage.StartsWith("Скачивание",StringComparison.OrdinalIgnoreCase)||state.Stage.StartsWith("Скачивает",StringComparison.OrdinalIgnoreCase));
 static bool TransferObservedAtLoss(ClientConnectionState link,RemoteState? stage,string received){
  if(string.IsNullOrWhiteSpace(stage?.Stage))return false;
  if(!DateTimeOffset.TryParse(received,out var at)&&!DateTimeOffset.TryParse(stage!.Updated,out at))return false;
  var first=link.FailureObservedSince==default?link.LossConfirmedUtc:link.FailureObservedSince;
  // The local receipt belongs to this job even when its installer hasn't changed the percentage for an hour.
  return first!=default&&at<=link.LossConfirmedUtc&&at>=first.AddMinutes(-5);
 }
 static Work60? InterruptedTransfer(ClientConnectionState? link,RemoteState? state,DateTimeOffset now,string received=""){
  if(link==null||!link.Lost38||link.Error.Length==0||AccessError38(link.Error)||string.IsNullOrWhiteSpace(state?.Stage))return null;
  string last=state!.Stage+(state.Progress is int progress?" · "+progress+"%":"");
  string contact=link.LastSuccess==default?"время последней связи неизвестно":"последняя связь "+Display36.Date(link.LastSuccess.ToString("o"));
  if(TransferStage(state)&&link.InLinkGrace(now)&&TransferObservedAtLoss(link,state,received))return new(last+" · связь временно отсутствует · получено "+Display36.Date(received.Length==0?state.Updated:received),true,state.Progress,Interrupted:true);
  return new("Последний этап: "+last+" · "+Display36.Date(received.Length==0?state.Updated:received)+" · "+contact+" · текущее состояние неизвестно",false,Interrupted:true);
 }
 Work60? ObservationGap60(RemoteJob job,TargetRecord target,DateTimeOffset now){
  var row=new ComputerRow(target,job.Id);
  if(!IsCurrentExecution(target.Status)||!CurrentIdentity(target)||!CurrentEndpoint(target))return null;
  if(ObservationStopped51(row)||ObservationExpired51(job.Created,now))return LastObservation60(row,"Результат неизвестен · ожидание завершено",false);
  if(TransportBudget41.Paused&&!ManualJob56(job.Id))return LastObservation60(row,"Опрос приостановлен",false);
  if(LostObservation51(row.Host))
   return InterruptedTransfer(clientConnections.GetValueOrDefault(row.Host),target.State,now,target.OutputReceivedUtc58)
    ??LastObservation60(row,"Связь потеряна",false);
  if(ActivityConfirmed61(job,target))return null;
  bool recent=target.Status=="Running"&&DateTimeOffset.TryParse(target.OutputReceivedUtc58,out var at)&&at<=now&&now-at<TimeSpan.FromMinutes(5);
  return LastObservation60(row,ConnectionFresh(row.Host)?"Связь есть · уточняем состояние задания":"Уточняем состояние задания",recent);
 }
 Work60 LastObservation60(ComputerRow row,string headline,bool recent){
  var stage=row.Target.State;
  var link=clientConnections.GetValueOrDefault(row.Host);
  string sample=Display36.Date(row.Target.OutputReceivedUtc58.Length>0?row.Target.OutputReceivedUtc58:stage?.Updated??"");
  string contact=link?.LastSuccess is DateTimeOffset success&&success!=default?" · последний ответ "+Display36.Date(success.ToString("o")):"";
  return new(headline+" · последний этап: "+(string.IsNullOrWhiteSpace(stage?.Stage)?"не получен":stage.Stage)+" · "+sample+contact,
   recent,recent?stage?.Progress:null,Interrupted:true);
 }
 static string PreparationKey60(string host,string channel)=>host+"|"+channel;
 readonly Dictionary<string,(string Channel,string Stage,DateTimeOffset At)> preparing60=new(StringComparer.OrdinalIgnoreCase);
  (RemoteJob Job,TargetRecord Target) ActiveWork60(string host,bool wsus,IEnumerable<(RemoteJob Job,TargetRecord Target)>? indexed=null)=>
   RelevantActive61((indexed??HostJobs39(host)).Where(x=>IsWsusJob(x.Job)==wsus));
 Work60? WorkState60(ComputerRow selected,bool wsus,IEnumerable<(RemoteJob Job,TargetRecord Target)>? indexed=null){
  var now=DateTimeOffset.UtcNow;
   var live=ActiveWork60(selected.Host,wsus,indexed);
   if(live.Target!=null&&CommandStopText195(live.Job,live.Target,now) is { } stopText)return new(stopText,false);
   if((wsus||live.Target==null)&&preparing60.TryGetValue(PreparationKey60(selected.Host,wsus?"WSUS":"Commands"),out var prep)&&prep.Channel==(wsus?"WSUS":"Commands"))return new(prep.Stage+" · "+Age(now-prep.At),true);
  if(live.Target!=null){
   var row=new ComputerRow(live.Target,live.Job.Id);var state=live.Target.State;
    if(ObservationGap60(live.Job,live.Target,now) is { } gap)return wsus?gap:gap with{Busy=false};
   if(wsus&&state?.StopStatus=="Unconfirmed230")return new(AbortSummary230(state,now),false);
   string stage=row.Target.Status=="Queued"?"Ожидает отправки":row.Target.Status=="Sending"?"Передаём задание":row.Target.Status=="SubmissionUnknown"?"Проверяем передачу задания":StatusReceiptFresh(live.Target)?state?.Stage??"Ожидаем результат":"Получаем результат задания · последнее состояние устарело";
   if(state==null&&live.Job.PlanId37.Length>0){
    var predecessor=(indexed??HostJobs39(selected.Host)).FirstOrDefault(x=>x.Job.Id!=live.Job.Id&&x.Job.PlanId37==live.Job.PlanId37&&
     CurrentIdentity(x.Target)&&CurrentEndpoint(x.Target)&&x.Target.State is {Stage.Length:>0,Ended.Length:>0}).Target;
    if(predecessor!=null)stage="Ожидаем следующий этап · последний: "+predecessor.State!.Stage;
   }
   bool search=state!=null&&stage.Contains(" · поиск обновлений",StringComparison.Ordinal);
   string since=state?.StageStarted.Length>0?state.StageStarted:state?.Started??live.Job.Created;
   if(search&&state!.SearchLimit259>0&&live.Job.UpdateSource54!="WindowsUpdate")
    stage+=" · обмены WSUS — нет данных";
   return new(stage+(DateTimeOffset.TryParse(since,out var at)?" · "+Age(now-at):""),true,StatusReceiptFresh(live.Target)?state?.Progress:null,Fast:row.Target.Status=="Running"&&StatusReceiptFresh(live.Target)&&TransferStage(state));
  }
  if(!wsus)return null;
  maintenancePlans.TryGetValue(selected.Host,out var plan);
  if(plan is {Done:false,Phase:"Ожидается перезагрузка"})return new("Требуется перезагрузка",false,Reboot:true);
  if(CurrentReportWait61(selected.Host) is { } wait){
   if(ReportWaitExpired61(wait))return new(ReportTimeout064(wait),false);
   if(TransportBudget41.Paused)return new("Ожидание отчёта WSUS · опрос приостановлен",false);
   int sec=Math.Max(0,(int)Math.Ceiling((wait.Until-now).TotalSeconds));
   return new((reportReading.ContainsKey(selected.Host)?"Получаем отчёт WSUS":"Ожидаем новый отчёт WSUS")+" · до срока ожидания "+sec/60+" мин "+sec%60+" с",true);
  }
  if(plan!=null&&!plan.Done){
   if(PostBootReadinessDeadline(plan) is { } deadline&&!TransportBudget41.Paused){
    if(deadline<=now)return new("Контрольный поиск после перезагрузки · ожидает запуска",false);
    var remaining=deadline-now;
    int minutes=(int)Math.Ceiling(remaining.TotalMinutes);
    string cause=plan.Detail.Length>0?plan.Detail:now<plan.ReadyAfter?"Пауза перед контрольной проверкой":"Ожидаем контрольную проверку клиента";
    return new("Обслуживание · "+plan.Phase+" · "+cause+" · проверка "+ScenarioTime215(now<plan.ReadyAfter?plan.ReadyAfter:plan.Next)+" · до тайм-аута "+minutes+" мин",!LostObservation51(selected.Host));
   }

   if(Recovering067(plan)&&!TransportBudget41.Paused)
    return new(plan.Phase+" · "+plan.Detail+" · попыток освобождения "+plan.ReleaseAttempts063+"/3 · "+(LostObservation51(selected.Host)?"ожидается связь":"следующая проверка "+ScenarioTime215(plan.Next)),false);
   bool waiting=plan.Phase=="Требуется действие";
   return new(TransportBudget41.Paused?"Наблюдение за обслуживанием приостановлено":waiting?plan.Phase:"Обслуживание · "+plan.Phase, !waiting&&!TransportBudget41.Paused&&!LostObservation51(selected.Host));
  }
  return null;
 }
 static string AbortSummary230(RemoteState state,DateTimeOffset now){
  var next=DateTimeOffset.TryParse(state.NextObservation230,out var due)&&due>now?
   " · проверка "+ScenarioTime215(due):" · ожидается свежий снимок";
  return "Отмена WUA не подтверждена · "+state.ActivityMessage+
   " · ответ "+Display36.Date(state.Updated)+next;
 }
 void RenderWork60(ComputerRow selected){
  var work=WorkState60(selected,true);
  CurrentProgressMotion.Visibility=Visibility.Collapsed;
  if(work!=null){
   var row=ExecutionRow(selected,true);bool error=row.Target.Status is "Failed" or "CompletedWithErrors" or "InterventionRequired";
   if((error||!work.Reboot&&AssessClient41(selected).Activity221!=null)&&!(work.Busy&&ActiveWork60(selected.Host,true).Target!=null)){OperationDetail38.Text=work.Text;OperationDetail38.Visibility=Visibility.Visible;}
   else {
    if(work.Busy&&ActiveWork60(selected.Host,true).Target is {} target064&&target064.State?.Id!=row.Target.State?.Id)
     OperationDetail38.Visibility=DiagnosticStage.Visibility=RecommendationButton.Visibility=Visibility.Collapsed;
    CurrentStage.Text=work.Text;
    CurrentStage.Foreground=Theme.Tone(work.Reboot?"Reboot":work.Busy?"Info":"Warning");
    OperationGlyph38.Kind=work.Reboot?"Reboot":work.Busy?AssessClient41(selected).StageGlyph613??StatusGlyph.ForOperation50(work.Text):"Warning";
    OperationGlyph38.Tint=CurrentStage.Foreground;
   }
   CurrentProgress.Visibility=work.Busy?Visibility.Visible:Visibility.Collapsed;CurrentProgress.IsIndeterminate=false;CurrentProgress.Value=work.Percent??0;CurrentProgressMotion.Visibility=work.Busy&&!work.Interrupted&&!LostObservation51(selected.Host)?Visibility.Visible:Visibility.Collapsed;CurrentProgressMotion.Tag=work.Fast?"fast":"slow";CurrentProgress.ToolTip="Процесс операции; ожидание результата не является процентом установки";
  }
  var command=WorkState60(selected,false);
  CommandActivity60.Visibility=command==null?Visibility.Collapsed:Visibility.Visible;
  CommandStage60.Text=command?.Text??"";CommandProgress60.Visibility=command?.Busy==true?Visibility.Visible:Visibility.Collapsed;CommandProgress60.IsIndeterminate=command?.Busy==true&&!command.Percent.HasValue;CommandProgress60.Value=command?.Percent??0;
  LinkBusy60.Visibility=manualLinkReads31.Contains(selected.Host)?Visibility.Visible:Visibility.Hidden;
 }
 void ApplyReconciled60(string host,System.Text.Json.JsonElement result){
  var removed=result.GetProperty("Removed").EnumerateArray().Select(x=>x.GetString()).ToHashSet();if(removed.Count==0)return;
  if(result.TryGetProperty("PreviousPlan",out var plan068)&&result.TryGetProperty("Plan",out var after068)&&
     result.TryGetProperty("PreviousOwner",out var owner068)&&owner068.GetString()==RemoteService.ConsoleId37)
   foreach(var id in removed)if(id!=null)PlanReceipt068(host,id,plan068.GetString(),string.IsNullOrEmpty(after068.GetString()));
  foreach(var job in History.Where(j=>removed.Contains(j.Id)))foreach(var target in job.Targets.Where(t=>t.Host.Equals(host,StringComparison.OrdinalIgnoreCase)&&ActiveTarget(t))){
   target.State??=new(){Id=job.Id};target.Status=target.State.Status="InterventionRequired";target.State.Ended=target.State.Updated=DateTime.UtcNow.ToString("o");target.State.Error="DC_INTERRUPTED46: Прежняя резервация освобождена после проверки исполнителя. Результат задания не подтверждён; требуется свежая проверка.";Sync(job);
  }
  Save();RefreshActivity();if(CurrentHost(host))ShowCurrent();
 }
 async Task VerifyRoutineWsusEndpoint208(ComputerRow row){
  var target=row.Target;
  if(!CurrentEndpoint(target)||!CurrentIdentity(target))
   throw new InvalidOperationException("Подключение изменилось. Проверьте адрес клиента и запустите задание заново.");
  if(ConnectionStore.Address(target).Length==0)return;
  if(!ConnectionStore.CanConnect(target))
   throw new InvalidOperationException("Для подключения по IP нужны учётные данные. Откройте настройки подключения клиента.");
  await Task.CompletedTask; // Authentication is performed by the submission itself.
 }

 static bool SubmissionCanStillRun(TargetRecord target,bool queued)=>target.Status is "Sending" or "Submitted" or "SubmissionUnknown"||
  ActiveTarget(target)&&(queued||StateFresh(target.State));

 readonly HashSet<string> preparations234=new(StringComparer.Ordinal);
 readonly Capacity234 preparationSlots60=Capacity234.For("prepare");

 async Task SubmitTargets60(RemoteJob template,List<ComputerRow> selected,List<ComputerRow> frozen,bool beginPlan,
  Func<TargetRecord,Task<string>>? inspect=null,Func<string,Task>? dispatch=null,Action<RemoteJob>? accepted223=null){
  if(template.Manual56&&template.Steps.Count==1&&template.Steps[0].Kind is ("UpdateScan" or "Updates")&&inspect==null){
   frozen=frozen.Where(r=>!FollowExisting066(template,r)).ToList();
   if(frozen.Count==0)return;
  }
  // Limit preparation across successive clicks as well as within a batch.
  if(template.Manual56&&template.Steps.Count==1&&template.Steps[0].Kind=="UpdateScan"&&inspect==null){
   if(frozen.Count>1){
    // One slow stop must not delay dispatch to other confirmed targets.
    await Task.WhenAll(frozen.Select(r=>SubmitTargets60(template,new(){selected.Single(s=>s.Host==r.Host)},new(){r},beginPlan,inspect,dispatch,accepted223)));
    return;
   }
   var requests=frozen.Select(async r=>{
    if(!CurrentEndpoint(r.Target)||!CurrentIdentity(r.Target)){
     Notify(r.Name+" · адрес или идентификатор компьютера изменился. Обновите карточку.");return false;
    }
    if(ForeignControl37(r.Host)){Notify(r.Name+" · управление у другой консоли. Проверка не запущена.");return false;}
    if(preparing60.ContainsKey(PreparationKey60(r.Host,"WSUS"))||HostJobs39(r.Host).Any(x=>IsWsusJob(x.Job)&&ActiveTarget(x.Target))){
     Notify(r.Name+" · выполняется другое задание WSUS. Для замены используйте «Остановить».");return false;
    }
    if(stopping259.ContainsKey(r.Host)||CanStopReportWait(r.Host))return await ReplaceCheck259(r);
    return true;
   }).ToArray();
   var accepted=await Task.WhenAll(requests);
   frozen=frozen.Where((r,i)=>accepted[i]).ToList();
  }
  var epochs=frozen.ToDictionary(r=>r.Host,r=>Generation063(r.Host,template.OutputChannel),StringComparer.OrdinalIgnoreCase);
  var admitted=new List<(ComputerRow Selected,ComputerRow Frozen)>();
  // A second click can arrive during preparation, before a JobId exists.
  var intent066=ManualInstall066(template)?
   System.Text.Json.JsonSerializer.Serialize(new{Install=true,template.UpdateSource54,template.MicrosoftSource,template.AutoReboot,template.ScanAfterReboot}):
   System.Text.Json.JsonSerializer.Serialize(new{template.Steps,template.UpdateSource54,template.MicrosoftSource,template.AutoReboot});
  string Key234(string host)=>PreparationKey60(host,template.OutputChannel)+"|"+epochs[host]+"|"+intent066;
  foreach(var frozenRow in frozen){if(preparations234.Contains(Key234(frozenRow.Host))||History.Any(j=>j.OutputChannel==template.OutputChannel&&j.UpdateSource54==template.UpdateSource54&&j.MicrosoftSource==template.MicrosoftSource&&j.AutoReboot==template.AutoReboot&&j.Steps.Count==template.Steps.Count&&j.Steps.Zip(template.Steps).All(p=>p.First.Kind==p.Second.Kind&&p.First.Code==p.Second.Code)&&j.Targets.Any(t=>t.Host.Equals(frozenRow.Host,StringComparison.OrdinalIgnoreCase)&&SubmissionCanStillRun(t,queue.Any(q=>q.Job.Id==j.Id&&q.Target.Host.Equals(t.Host,StringComparison.OrdinalIgnoreCase)))))){Notify(frozenRow.Name+": это действие уже принято или его исход уточняется. Проверьте результат в истории.");continue;}preparations234.Add(Key234(frozenRow.Host));preparing60[PreparationKey60(frozenRow.Host,template.OutputChannel)]=(template.OutputChannel,"Подготовка · проверяем возможность запуска",DateTimeOffset.UtcNow);admitted.Add((selected.Single(r=>r.Host==frozenRow.Host),frozenRow));}
  PromoteRecent(admitted.Select(p=>p.Frozen.Host),true);
  RefreshActivity();UpdateWsusStage();
  await Task.WhenAll(admitted.Select(async pair=>{
   var job=Store.Clone(template);job.Id=Guid.NewGuid().ToString();job.Targets.Clear();
   void FailedPreparation(string message){if(History.Contains(job))return;var target=Store.Clone(pair.Frozen.Target);target.Status="LaunchRejected";target.State=new(){Id=job.Id,Status="LaunchRejected",Ended=DateTime.UtcNow.ToString("o")};target.Output="## Запуск не выполнен\n"+message;job.Targets.Add(target);History.Insert(0,job);Event31(target.Host,"prepare60",job.Id,"Запуск не выполнен","Warning",message);Save();}
   try{
    Event31(pair.Frozen.Host,"manual-accepted",job.Id,"Ручная команда принята","Info",job.Name+" · проверка перед отправкой",scope:job.Id);
    bool Valid()=>epochs[pair.Frozen.Host]==Generation063(pair.Frozen.Host,template.OutputChannel);
    async Task<(bool Accepted,bool Force,bool Wait)> Prepare(){
     if(!Valid())return (false,false,false);
     if(template.OutputChannel=="WSUS"&&releaseWait067.TryGetValue(pair.Frozen.Host,out var releasing)){
      var released=await releasing.Task;
      if(!Valid()||!CurrentEndpoint(pair.Frozen.Target)||!CurrentIdentity(pair.Frozen.Target))return (false,false,false);
      if(!released)throw new InvalidOperationException("Прежняя резервация не освобождена · "+
       (maintenancePlans.GetValueOrDefault(pair.Frozen.Host)?.Detail??"проверьте задания и блокировки"));
     }
     if(template.OutputChannel=="WSUS"&&job.WaitForInstaller208&&inspect==null){
      await VerifyRoutineWsusEndpoint208(pair.Frozen);
      if(!Valid())return (false,false,false);
     }else if(template.OutputChannel=="WSUS"){
      bool direct=job.Manual56&&inspect==null;
      using var read259=direct?PollingControl43.Read():null;
      if(!direct)await preparationSlots60.WaitAsync();
      try{
       if(job.WaitForInstaller208)
        await VerifyRoutineWsusEndpoint208(pair.Frozen);
       if(!Valid())return (false,false,false);
       var repaired=await (inspect??(target=>remote.InspectControl56(target,true,preparing259:direct)))(pair.Frozen.Target);
       if(job.WaitForInstaller208&&(!CurrentEndpoint(pair.Frozen.Target)||!CurrentIdentity(pair.Frozen.Target)))
        throw new InvalidOperationException("Подключение изменилось во время подготовки. Запустите задание заново.");
       using var repairDoc=System.Text.Json.JsonDocument.Parse(repaired);
       if(!Valid())return (false,false,false);
       ApplyReconciled60(pair.Frozen.Host,repairDoc.RootElement);
       if(repairDoc.RootElement.GetProperty("Removed").GetArrayLength()>0)
        Event31(pair.Frozen.Host,"reconcile60",job.Id,"Освобождены блокировки прерванных заданий","Warning",repairDoc.RootElement.GetProperty("Message").GetString()??"");
      }catch(Exception ex){throw new InvalidOperationException("Проверка заданий и блокировок: "+ex.Message,ex);}
      finally{if(!direct)preparationSlots60.Release();}
     }
     if(job.WaitForInstaller208)return (true,false,false);
     return await PrepareUpdateAction(new(){pair.Frozen},job.Steps,job.MicrosoftSource,preparationSlots60);
    }
    if(await CompletePreparedSubmission47(job,new(){pair.Selected},new(){pair.Frozen},Prepare,beginPlan)){
     accepted223?.Invoke(job);
     await (dispatch??SendQueue)(job.Id);
    }else FailedPreparation("Подготовка не подтверждена или действие отменено пользователем. Прежние задания продолжаются.");
   }catch(Exception ex){FailedPreparation(ex.Message);Notify(pair.Frozen.Name+": "+ShortConnectionError(ex.Message));}
   finally{preparations234.Remove(Key234(pair.Frozen.Host));if(epochs[pair.Frozen.Host]==Generation063(pair.Frozen.Host,template.OutputChannel)&&!preparations234.Any(k=>k.StartsWith(PreparationKey60(pair.Frozen.Host,template.OutputChannel)+"|"+epochs[pair.Frozen.Host]+"|",StringComparison.OrdinalIgnoreCase)))preparing60.Remove(PreparationKey60(pair.Frozen.Host,template.OutputChannel));RefreshActivity();if(CurrentHost(pair.Frozen.Host))ShowCurrent();}
  }));
 }
}
