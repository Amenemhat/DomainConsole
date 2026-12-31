using DomainConsole.Shared;

namespace DomainConsole;

public sealed record ServicingProcess221(int Id, string Started, long CpuTicks,long IoBytes=0);
public sealed record ClientActivity221(string Title, string Detail, string Glyph, bool Busy, bool WaitingForDownload = false);

public partial class MainWindow {
 readonly Dictionary<string,(TargetRecord Endpoint,DateTimeOffset ServicingAt)> activityContext221=new(StringComparer.OrdinalIgnoreCase);

 bool RememberActivity221(string host,TargetRecord target,LiveUpdateActivity live){
  if(!CurrentEndpoint(target)||!CurrentIdentity(target)||!FreshActivity(live))return false;
  var previous=backgroundUpdates.GetValueOrDefault(host);
  var context=activityContext221.GetValueOrDefault(host);
  bool compatible=context.Endpoint!=null&&CurrentEndpoint(context.Endpoint)&&CurrentIdentity(context.Endpoint);
  if(compatible&&previous!=null&&!Criteria45.Newer(live.CollectedUtc,previous.CollectedUtc))return false;

  var servicingAt=default(DateTimeOffset);
  if(compatible&&previous!=null&&DateTimeOffset.TryParse(live.InstallerObservedUtc221,out var observed)&&
     DateTimeOffset.TryParse(previous.InstallerObservedUtc221,out var prior)&&observed>prior&&observed-prior<=TimeSpan.FromSeconds(110)&&
     live.Servicing221.Any(process=>previous.Servicing221.Any(old=>old.Id==process.Id&&old.Started==process.Started&&
      (process.CpuTicks-old.CpuTicks>=TimeSpan.TicksPerSecond/10||process.IoBytes-old.IoBytes>=1048576))))servicingAt=observed;
  backgroundUpdates[host]=live;
  activityContext221[host]=(target,servicingAt);
  return true;
 }

 static double? ActivityPercent221(BackgroundDownload download)=>
  download.Total>0&&download.Received>=0&&download.Received<=download.Total?(double)download.Received*100/download.Total.Value:null;

 internal static ClientActivity221? ClassifyActivity221(LiveUpdateActivity live,DateTimeOffset servicingAt,
    DateTimeOffset now,DateTimeOffset since,Func<BackgroundDownload,bool>? stalled=null){
  if(!FreshWaitSample207(live.CollectedUtc,now)||!DateTimeOffset.TryParse(live.CollectedUtc,out var at)||at<since)return null;

  if(live.InstallerBusy&&InstallerReadAfter221(live,now,since))
   return new("Установщик Windows Update занят","Операция WUA подтверждена · пакет и процент установки недоступны.","Install",true);

  if(live.ServicingActive231)return new("Обслуживание Windows · CBS","В журнале CBS подтверждено выполнение операции.","Working",true);
  var downloads=live.Downloads.Where(d=>d.SystemOwned&&Guid.TryParse(d.Id,out _)).ToList();
  var transferring=downloads.FirstOrDefault(d=>d.State=="Transferring"&&stalled?.Invoke(d)!=true);
  if(transferring!=null)return new("Скачивание Windows Update · BITS"+Progress(transferring),
   "BITS сообщает о передаче данных Windows Update.","Download",true);

  if(servicingAt!=default&&servicingAt>=since&&now-servicingAt<TimeSpan.FromSeconds(90))
   return new("Обслуживание Windows · процессы активны","Замеры подтверждают работу процессов обслуживания. Установка конкретного обновления не подтверждена.","Working",true);

  var waiting=downloads.FirstOrDefault(d=>d.State is "Queued" or "Connecting" or "Transferring" or "Suspended" or "TransientError" or "Error");
  if(waiting!=null){
   string detail=waiting.State switch{
    "Queued"=>"В очереди · передача не подтверждена",
    "Connecting"=>"Подключение · передача не подтверждена",
    "Transferring"=>"Передача без роста байтов по замерам",
    "Suspended"=>"Загрузка приостановлена",
    "TransientError"=>"Временная ошибка передачи",
    _=>"Ошибка передачи"
   };
   var icon=waiting.State switch{
    "Queued" or "Connecting"=>"DownloadWait","Suspended"=>"Pause","Error"=>"Error",_=>"Warning"
   };
   return new("BITS · "+detail+Progress(waiting),waiting.Error,icon,false,waiting.State is "Queued" or "Connecting");
  }
  if(live.BitsService221 is "StopPending" or "StartPending" or "PausePending" or "ContinuePending")
   return new("BITS · состояние службы меняется","Состояние службы: "+live.BitsService221+". Очередь BITS пока недоступна.","Warning",false);
  if(downloads.Any(d=>d.State=="Transferred"&&(d.Total==null||d.Total==d.Received)&&
     BitsModification187(d,at) is { } finished&&finished>=since&&now-finished<TimeSpan.FromSeconds(120)))
   return new("BITS · данные переданы · установка уточняется","BITS подтверждает передачу файлов Windows Update. Установка пока не подтверждена.","Info",false);
  if(live.InstallationEvidence.Length>0)
   return new("Обнаружены процессы обслуживания Windows",live.InstallationEvidence,"Info",false);
  return null;

 }
 static string Progress(BackgroundDownload download)=>ActivityPercent221(download) is double value?" · "+value.ToString("0.#")+" %":"";

 static bool InstallerReadAfter221(LiveUpdateActivity live,DateTimeOffset now,DateTimeOffset minimum)=>
  live.InstallerRead221&&DateTimeOffset.TryParse(live.InstallerObservedUtc221,out var observed)&&observed>=minimum&&
  observed<=now&&now-observed<TimeSpan.FromSeconds(90);

 ClientAssessment41 ApplyActivity221(ComputerRow row,ClientAssessment41 status,RemoteState? state){
  if(status.Kind is "Reboot" or "Working"||row.Target.AdDisabled||TransportBudget41.Paused||LostObservation51(row.Host)||
     ConnectionStore.Disconnected54(row.Host)||HeaderRebootJob(row)!=null)return status;

  bool error=status.Kind is "Error" or "SyncError";
  // A local operation can end between two snapshots. Expect a newer reading
  // for its current activity. WSUS timestamps describe a separate observation.
  DateTimeOffset.TryParse(state?.Ended,out var since);
  var now=DateTimeOffset.UtcNow;
  var context=activityContext221.GetValueOrDefault(row.Host);
  var live=context.Endpoint!=null&&CurrentEndpoint(context.Endpoint)&&CurrentIdentity(context.Endpoint)?backgroundUpdates.GetValueOrDefault(row.Host):null;
  ClientActivity221? activity=null;
  if(live!=null){
   var collected=DateTimeOffset.TryParse(live.CollectedUtc,out var at)?at:default;
   bool Stalled(BackgroundDownload d)=>Guid.TryParse(d.Id,out var id)&&bits187.TryGetValue(BitsKey187(row.Host,id),out var sample)&&
    sample.Seen==collected&&sample.Samples>=2&&sample.Seen-sample.Changed>=TimeSpan.FromSeconds(45);
   activity=ClassifyActivity221(live,context.ServicingAt,now,since,Stalled);
  }
  bool currentSnapshot=live!=null&&FreshActivity(live)&&DateTimeOffset.TryParse(live.CollectedUtc,out var stamp)&&stamp>=since;
  if(activity==null&&currentSnapshot){
   if(live!.Limitation.Length>0)
    activity=new(live.InstallerError061.Length>0?Admission231.InstallerFailure061(live.InstallerError061):"Текущее состояние Windows Update уточнено частично",live.Limitation.Trim(' ',';'),"Warning",false);
   else if(error&&InstallerReadAfter221(live,now,since)&&!live.InstallerBusy)
    activity=new("Активность BITS и установщика WUA сейчас не обнаружена", "Последний результат обновления требует проверки.","Warning",false);
  }
  if(activity==null&&!currentSnapshot){
   if(backgroundReading.TryGetValue(row.Host,out var reading)&&CurrentEndpoint(reading)&&CurrentIdentity(reading))
    activity=new("Проверяем BITS и установщик Windows Update","Опрос текущей активности клиента выполняется.","Info",false);
   else if(error&&readFailures34.TryGetValue(row.Host+"|фоновая активность",out var failure)&&failure.Last>=since)
    activity=new("Текущее состояние Windows Update не подтверждено",failure.Error,"Warning",false);
   else if(error&&live!=null)
    activity=new("Текущее состояние Windows Update не подтверждено","Снимок активности устарел либо получен до завершения последней операции.","Warning",false);
  }
  if(activity==null){
   if(!currentSnapshot&&live!=null&&DateTimeOffset.TryParse(live.CollectedUtc,out var last)&&last>=since&&last<=now&&
      live.Downloads.FirstOrDefault(d=>d.SystemOwned&&d.State=="Transferring") is {} saved)
    return status with{Details=status.Details+"\nПоследний замер BITS · "+Display36.Date(live.CollectedUtc)+Progress(saved)+" · передача не подтверждена"};
   return status;
  }

  // Observing a process or an in-flight read is not an update result.
  if(!activity.Busy&&activity.Glyph=="Info"&&
     (activity.Title=="Обнаружены процессы обслуживания Windows"||!currentSnapshot))
   return status with {Details=status.Details+"\n"+activity.Detail,Activity221=activity};
  string source=currentSnapshot?"Снимок клиента · "+Display36.Date(live!.CollectedUtc):"";
  string detail=string.Join("\n",new[]{activity.Detail,source,error?"Предыдущий результат · "+status.Title:""}.Where(text=>text.Length>0));
  if(criteria45.TryGetValue(row.Host,out var criteria)){
   var checks=new List<Check45>();
   if(activity.Detail.Length>0)checks.Add(new(activity.Detail,"Info","Info"));
   if(source.Length>0)checks.Add(new(source,"Info","Info"));
   if(error)checks.Add(new("Предыдущий результат · "+status.Title,"Warning","Warning"));
   criteria[0]=criteria[0] with{Text="Обновления · "+activity.Title,Tone=activity.Glyph switch{"Error"=>"Error","Warning" or "Pause"=>"Warning",_=>"Info"},Glyph=activity.Glyph,Checks=checks};
  }
  return status with{Kind=activity.Busy?"Working":status.Kind,Title=activity.Title,Details=detail+"\n"+status.Details,Activity221=activity};
 }
}
