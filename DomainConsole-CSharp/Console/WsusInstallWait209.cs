using DomainConsole.Shared;

namespace DomainConsole;

public sealed class WsusInstallWatch209 {
 public string Scope {get;set;}="";
 public string Pending {get;set;}="";
 public DateTimeOffset FirstSeen {get;set;}
 public DateTimeOffset LastAttempt {get;set;}
 public List<string> Attempted {get;set;}=new();
}

public partial class MainWindow {
 const string InstallWatchFile209="wsus-install-watch209.json";
 readonly Dictionary<string,WsusInstallWatch209> installWatches209=new(
  Store.Read(InstallWatchFile209,new Dictionary<string,WsusInstallWatch209>()),StringComparer.OrdinalIgnoreCase);
 readonly Dictionary<string,DateTimeOffset> nextInstallRead209=new(StringComparer.OrdinalIgnoreCase);
 readonly Dictionary<string,(CachedWsusReport Report,string Reason)> installReadLimits209=new(StringComparer.OrdinalIgnoreCase);
 readonly Dictionary<string,(DateTimeOffset At,string ServerId)> verifiedAliases209=new(StringComparer.OrdinalIgnoreCase);
 DateTimeOffset nextInstallReview209;
 bool reviewingInstall209;

 static List<string> EligibleUpdates209(WsusReport report){
  if(report.NeededCount is null or <=0||!report.RequiredComplete||!report.RequiredListComplete||
     report.RequiredUpdates.Count!=report.NeededCount||report.RequiredError.Length>0||report.ApprovedUnknownCount>0)
   return new();
  return report.RequiredUpdates
   .Where(u=>u.Superseded54==false&&u.Publication54=="Published"&&u.State is ("NotInstalled" or "Downloaded"))
   .Select(u=>WsusInstallScope209.UpdateKey(u.Id,u.Revision)).Where(key=>key.Length>0)
   .Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(key=>key,StringComparer.OrdinalIgnoreCase).ToList();
 }
 static bool ReplacedOnly209(WsusReport report)=>report.NeededCount>0&&report.RequiredListComplete&&
  report.RequiredUpdates.Count==report.NeededCount&&report.RequiredUpdates.All(update=>update.Superseded54==true);
 static bool FreshPolicy209(RebootSnapshot? snapshot,DateTimeOffset now)=>snapshot?.UpdatePolicy209!=null&&
  DateTimeOffset.TryParse(snapshot.CollectedUtc,out var at)&&at<=now&&now-at<TimeSpan.FromMinutes(30);
 static string WindowText209(DateTimeOffset window)=>Display36.Date(window.ToString("o"));

 string InstallWaitText209(ComputerRow row,CachedWsusReport? cache,RebootView40 reboot,DateTimeOffset now,RemoteState? state=null){
  if(cache is not {Found:true}||cache.Report.NeededCount is null or <=0)return "";
  var report=cache.Report;
  if(cache.LookupError53.Length>0||!FreshInstallReport209(report,now))return "нужен свежий отчёт WSUS";
  if(reboot.Required==true||report.InstalledPendingRebootCount>0)return "требуется перезагрузка";
  if(report.FailedCount>0||report.ApprovedFailedCount>0)return "есть ошибка обновления · см. журнал";
  if(report.LastSyncResult is "Failed" or "FailedWithErrors")return "последний поиск WSUS завершился ошибкой";
  if(ReplacedOnly209(report))return "заменённый пакет · нужна сверка замены в WSUS";
  if(LostObservation51(row.Host)||ConnectionStore.Disconnected54(row.Host))return "клиент недоступен для текущей проверки";
  if(backgroundUpdates.TryGetValue(row.Host,out var activity)&&FreshActivity(activity)){
   if(activity.InstallerBusy)return "установщик Windows занят";
   if(activity.Downloads.Any(d=>d.State is "Connecting" or "Transferring"))return "Windows скачивает обновления";
   if(activity.Downloads.Any(d=>d.State is "Queued" or "TransientError"))return "BITS ожидает передачи обновлений";
  }
  var snapshot=rebootSnapshots.GetValueOrDefault(row.Host);
  if(!FreshPolicy209(snapshot,now))return "политика установки пока не подтверждена";
  var policy=snapshot!.UpdatePolicy209!;
  if(policy.Disabled)return "автообновления отключены политикой клиента";
  if(IdentityConflict58(row.Host))return "требуется сверка идентичности WSUS";
  var eligible=EligibleUpdates209(report);
  if(eligible.Count==0)return "действующие одобрения и ревизии требуют сверки";
  var prior=installWatches209.GetValueOrDefault(row.Host);
  var scope=ReportScope209(cache);
  if(prior?.Scope==scope&&eligible.All(prior.Attempted.Contains))
   return state?.AutoInstallNoMatch209==true?"поиск клиента не подтвердил применимость одобренных ревизий":"автопопытка уже учтена · итог в истории";
  if(installReadLimits209.TryGetValue(row.Host,out var limited)&&ReferenceEquals(limited.Report,cache))return limited.Reason;
  if(policy.ManualInstall)return AutoServiceEnabled?"политика ждёт ручной установки · проверяет «Авто»":"политика ждёт ручной установки · «Авто» выключено";
  if(policy.Windows(now,out var previous,out var next)){
   if(DateTimeOffset.TryParse(report.LastReportedUtc,out var atReport)&&atReport<=previous&&now>=previous.AddHours(2))
    return "окно политики прошло · ждём отчёт после него";
   if(prior?.Scope==scope&&prior.Pending==string.Join("|",eligible)&&DateTimeOffset.TryParse(report.LastReportedUtc,out var at)&&
      WsusInstallPolicy209.Missed(previous,prior.FirstSeen,at,now))
    return AutoServiceEnabled?"окно политики прошло · проверяет «Авто»":"окно политики прошло · «Авто» выключено";
   if(now<previous.AddHours(2)&&DateTimeOffset.TryParse(report.LastReportedUtc,out var pending)&&pending<=previous)
    return "окно политики началось "+WindowText209(previous)+" · ожидается штатная установка";
   return "следующее окно политики · "+WindowText209(next);
  }
  return policy.AUOptions==4?"по политике Windows · точное окно установки не подтверждено":"режим установки Windows не подтверждён";
 }

 static bool FreshInstallReport209(WsusReport report,DateTimeOffset now)=>
  DateTimeOffset.TryParse(report.LastReportedUtc,out var reported)&&reported<=now&&
  ReportPresentation35.Tone(report.LastReportedUtc,now,ReportPresentation35.FreshHours)=="Success";
 string ReportScope209(CachedWsusReport cache)=>cache.Server+"|"+activeWsus.Ssl+"|"+cache.Report.ComputerTargetId209;
 bool CanReviewInstall209(ComputerRow row,CachedWsusReport cache,DateTimeOffset now)=>
  !row.Target.AdDisabled&&!ConnectionStore.Disconnected54(row.Host)&&CacheMatches(cache)&&
  cache.Found&&cache.LookupError53.Length==0&&liveReports.Contains(row.Host)&&
  cache.Report.LastSyncResult=="Succeeded"&&FreshInstallReport209(cache.Report,now)&&
  cache.Report.InstalledPendingRebootCount==0&&cache.Report.ApprovedFailedCount==0&&
  Guid.TryParse(cache.Report.ComputerTargetId209,out var id)&&id!=Guid.Empty&&EligibleUpdates209(cache.Report).Count>0;

 bool HoldsInstall209(ComputerRow row)=>ManualPreparationPending(row.Host)||IdentityConflict58(row.Host)||
  ForeignControl37(row.Host)||HeaderRebootJob(row)!=null||RebootReason(row).Length>0||
  maintenancePlans.GetValueOrDefault(row.Host) is {Done:false}||
  rebootWatches.GetValueOrDefault(row.Host) is {Done:false}||
  CurrentReportWait61(row.Host) is { } wait&&!ReportWaitExpired61(wait)||
  HostJobs39(row.Host).Any(entry=>IsWsusJob(entry.Job)&&ActiveTarget(entry.Target));
 bool AutoInstallAllowed209()=>AutoServiceEnabled&&!closing&&!TransportBudget41.Paused&&!App.RecoveryPending57;
 async Task<bool> IsClientWsus209(string address,WsusSettings settings,CancellationToken token){
  if(SameServer(address,settings))return true;
  string key=OverviewServer+"|"+settings.Ssl+"|"+address;
  var now=DateTimeOffset.UtcNow;
  if(!verifiedAliases209.TryGetValue(key,out var cached)||now-cached.At>TimeSpan.FromMinutes(cached.ServerId.Length>0?60:10)){
   if(verifiedAliases209.Count>=64)verifiedAliases209.Clear();
   cached=(now,"");
   if(Uri.TryCreate(address,UriKind.Absolute,out var policy)&&policy.Port==settings.Port&&
      policy.Scheme==(settings.Ssl?"https":"http")&&policy.AbsolutePath=="/"&&policy.Query.Length==0&&
      policy.UserInfo.Length==0&&policy.HostNameType is (UriHostNameType.Dns or UriHostNameType.IPv4 or UriHostNameType.IPv6))
    cached=(now,await remote.VerifyWsusAlias(settings,policy.DnsSafeHost,token));
   verifiedAliases209[key]=cached;
  }
  return Guid.TryParse(cached.ServerId,out var confirmed)&&confirmed!=Guid.Empty;
 }

 void CancelObsoleteInstallations209(){
  var cancelled=queue.Where(item=>item.Job.InstallScope209 is { } scope&&item.Target.Status=="Queued"&&
   (!AutoServiceEnabled||scope.ReportServer!=OverviewServer+"|"+activeWsus.Ssl)).ToArray();
  if(cancelled.Length==0)return;
  foreach(var (job,target) in cancelled){
   target.Status="Cancelled";
   target.State=new(){Status="Cancelled",Ended=DateTime.UtcNow.ToString("o")};
   target.Output=AutoServiceEnabled?"Автоустановка отменена до передачи: изменился выбранный WSUS.":
    "Автоустановка отменена до передачи: режим «Авто» выключен.";
   Sync(job);
  }
  var keep=queue.Where(item=>item.Target.Status=="Queued").ToArray();
  queue.Clear();
  foreach(var item in keep)queue.Enqueue(item);
  Save();
 }

 async Task AdvanceInstallWaiting209(){
  var now=DateTimeOffset.UtcNow;
  if(reviewingInstall209||closing||TransportBudget41.Paused||App.RecoveryPending57||now<nextInstallReview209)return;
  nextInstallReview209=now.AddMinutes(1);
  // One client at a time, independently of the server-only WSUS overview.
  var row=Computers.Where(r=>nextInstallRead209.GetValueOrDefault(r.Host)<=now&&
    reportCache.TryGetValue(r.Host,out var cached)&&CanReviewInstall209(r,cached,now)&&!HoldsInstall209(r))
   .OrderBy(r=>nextInstallRead209.GetValueOrDefault(r.Host)).FirstOrDefault();
  if(row==null)return;
  reviewingInstall209=true;
  nextInstallRead209[row.Host]=now.AddMinutes(30);
  var cache=reportCache[row.Host];
  installReadLimits209.Remove(row.Host);
  void Explain(string reason)=>installReadLimits209[row.Host]=(cache,reason);
  var target=ConnectionStore.Capture(row.Target);
  var generation=PollingControl43.Token;
  var server=OverviewServer;
  var ssl=activeWsus.Ssl;
  bool Current()=>!closing&&!TransportBudget41.Paused&&!generation.IsCancellationRequested&&server==OverviewServer&&ssl==activeWsus.Ssl&&
   CurrentEndpoint(target)&&CurrentIdentity(target)&&Computers.Contains(row)&&reportCache.TryGetValue(row.Host,out var current)&&
   ReferenceEquals(current,cache)&&CanReviewInstall209(row,current,DateTimeOffset.UtcNow)&&!HoldsInstall209(row);
  try{
   var report=cache.Report;
   var updates=EligibleUpdates209(report);
   if(!DateTimeOffset.TryParse(report.LastReportedUtc,out var reported))return;
   var watch=installWatches209.GetValueOrDefault(row.Host);
   string scope=ReportScope209(cache),pending=string.Join("|",updates);
   if(watch?.Scope!=scope){
    watch=new(){Scope=scope};
    installWatches209[row.Host]=watch;
   }
   if(watch.Pending!=pending){
    watch.Pending=pending;watch.FirstSeen=reported;
    Store.Write(InstallWatchFile209,installWatches209);
   }
   if(LostObservation51(row.Host)){
    await CheckConnectionObserved47(row);
    nextInstallRead209[row.Host]=now.AddMinutes(5);
    return;
   }
   var snapshot=rebootSnapshots.GetValueOrDefault(row.Host);
   if(!FreshPolicy209(snapshot,now))snapshot=await ReadClientStatus(row,generation);
   if(!Current()||snapshot?.UpdatePolicy209 is not { } policy||!FreshPolicy209(snapshot,DateTimeOffset.UtcNow))return;
   if(snapshot.Required!=false||!snapshot.ControlRead37){
    Explain("нужна полная проверка флагов перезагрузки и заданий клиента");return;
   }
   if(!DateTimeOffset.TryParse(snapshot.BootUtc,out var boot)||boot>reported){
    Explain("нужен отчёт WSUS после последней загрузки");return;
   }
   if(!AutoInstallAllowed209()||!policy.ManualInstall&&
      !(policy.Windows(now,out var previous,out _)&&WsusInstallPolicy209.Missed(previous,watch.FirstSeen,reported,now)))return;
   if(now-watch.LastAttempt<TimeSpan.FromHours(24)||History.Any(job=>job.InstallScope209!=null&&job.Targets.Any(ActiveTarget)))return;
   updates.RemoveAll(watch.Attempted.Contains);
   if(updates.Count==0)return;
   var identity=snapshot.Identity58;
   if(identity==null||!identity.Fresh(DateTimeOffset.UtcNow)||!IdentityPolicy58.Usable(identity)||
      !Guid.TryParse(identity.SusClientId,out var clientId)||clientId!=Guid.Parse(report.ComputerTargetId209)||
      !identity.Name.TrimEnd('.').Equals(report.FullDomainName.TrimEnd('.'),StringComparison.OrdinalIgnoreCase)){
    Explain("клиентский ID или имя не совпадает с записью WSUS");return;
   }
   var settings=ReadWsus();
   if(!await IsClientWsus209(identity.Server,settings,generation)||
      !await IsClientWsus209(identity.StatusServer,settings,generation)){
    if(Current())Explain("источник или сервер отчётов клиента не совпадает с выбранным WSUS");
    return;
   }
   if(!Current()||!AutoInstallAllowed209())return;
   var activity=await remote.LiveUpdates(target);
   if(!Current()||!AutoInstallAllowed209())return;
   backgroundUpdates[row.Host]=activity;
   if(!FreshActivity(activity)||!DateTimeOffset.TryParse(activity.CollectedUtc,out var activityAt)||
      activityAt>DateTimeOffset.UtcNow||activity.Limitation.Length>0){
    Explain("нужна актуальная проверка фоновой активности");return;
   }
   if(activity.Busy||activity.Jobs.Count>0){
    Explain("Windows или другое задание уже обслуживает клиент");return;
   }
   if(activity.InstallationEvidence.Length>0){
    Explain("обнаружены процессы обслуживания · ожидается проверка готовности");return;
   }
   target.Status="Queued";target.State=null!;target.Output="";
   var job=new RemoteJob{OutputChannel="WSUS",UpdateSource54="WSUS",ExclusiveMaintenance=true,
    Name="Авто · установка подтверждённых обновлений WSUS",Targets=new(){target},
    Steps=new(){new(){Kind="Updates",Name="Установка подтверждённых обновлений WSUS"}},
    InstallScope209=new(){Server=identity.Server,StatusServer=identity.StatusServer,ClientId=identity.SusClientId,ReportServer=server+"|"+ssl,
     PolicyKey=policy.Key,ExpiresUtc=DateTimeOffset.UtcNow.AddMinutes(45).ToString("o"),Updates=updates}};
   watch.LastAttempt=DateTimeOffset.UtcNow;
   watch.Attempted=watch.Attempted.Concat(updates).Distinct(StringComparer.OrdinalIgnoreCase).TakeLast(256).ToList();
   Store.Write(InstallWatchFile209,installWatches209);
   History.Insert(0,job);queue.Enqueue((job,target));Save();
   Event31(row.Host,"install-wait209",job.Id,"Запланирована автоустановка WSUS","Info",
    policy.ManualInstall?"Клиентская политика ожидает ручного запуска.":"Консоль подтвердила, что окно политики прошло, а обновления ещё нужны.",scope:job.Id);
   await SendQueue();
  }catch(Exception ex) when(!App.IsRenderFailure(ex)){
   if(Current())Explain("проверка клиента или WSUS не завершилась · см. журнал");
   Event31(row.Host,"install-wait209","read|"+ShortConnectionError(ex.Message),
    "Проверка причины ожидания установки отложена","Warning",ShortConnectionError(ex.Message));
  }finally{reviewingInstall209=false;RefreshOutcomes();if(CurrentHost(row.Host))ShowCurrent();}
 }
}
