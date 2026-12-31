using DomainConsole.Shared;

namespace DomainConsole;

public sealed class WsusInstallWatch209 {
 public string Scope {get;set;}="";
 public Dictionary<string,DateTimeOffset> ReadySince613 {get;set;}=new();
 public string Binding613 {get;set;}="";
 public string Pending {get;set;}="";
 public DateTimeOffset FirstSeen {get;set;}
 public DateTimeOffset LastReview210 {get;set;}
 public string ReviewKey210 {get;set;}="";
 public List<string> EffectiveKeys210 {get;set;}=new();
 public DateTimeOffset EffectiveSeen210 {get;set;}
}

public partial class MainWindow {
 const string InstallWatchFile209="wsus-install-watch209.json";
 readonly Dictionary<string,WsusInstallWatch209> installWatches209=new(
  Store.Read(InstallWatchFile209,new Dictionary<string,WsusInstallWatch209>()),StringComparer.OrdinalIgnoreCase);
 readonly Dictionary<string,DateTimeOffset> nextInstallRead209=new(StringComparer.OrdinalIgnoreCase);
 readonly Dictionary<string,(CachedWsusReport Report,string Reason)> installReadLimits209=new(StringComparer.OrdinalIgnoreCase);
 readonly Dictionary<string,(DateTimeOffset At,string ServerId)> verifiedAliases209=new(StringComparer.OrdinalIgnoreCase);


 internal const string ContentWait210="Готовых назначений к установке нет";
 static bool ServerWait210(WsusRequiredUpdate37 u)=>u is {State:"NotInstalled",Content062:"NotReady",Publication54:"Published"}&&
  (!u.PriorRevision210||u.AssignedRevision210);
 internal static bool OnlyServerWait210(WsusReport report)=>report.NeededCount>0&&report.RequiredComplete&&report.RequiredListComplete&&
  report.RequiredUpdates.Count==report.NeededCount&&report.RequiredError.Length==0&&report.ApprovedUnknownCount==0&&
  report.FailedCount==0&&report.ApprovedFailedCount==0&&report.InstalledPendingRebootCount==0&&report.RequiredUpdates.All(ServerWait210);
 bool WaitingForContent210(CachedWsusReport? cache,DateTimeOffset now)=>
  cache is {Found:true,LookupMissing53:false,LookupError53.Length:0}&&CacheMatches(cache)&&
  cache.Report.LastSyncResult=="Succeeded"&&FreshInstallReport209(cache.Report,now)&&OnlyServerWait210(cache.Report);

 static List<string> EligibleUpdates209(WsusReport report){
  if(report.NeededCount is null or <=0||!report.RequiredComplete||!report.RequiredListComplete||
     report.RequiredUpdates.Count!=report.NeededCount||report.RequiredError.Length>0||report.ApprovedUnknownCount>0)
   return new();
  return report.RequiredUpdates
   .Where(u=>u.Publication54=="Published"&&(!u.PriorRevision210||u.AssignedRevision210)&&(report.Raw611==null||u.Ready611)&&!ServerWait210(u)&&u.State is ("NotInstalled" or "Downloaded"))
   .Select(u=>WsusInstallScope209.UpdateKey(u.Id,u.Revision)).Where(key=>key.Length>0)
   .Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(key=>key,StringComparer.OrdinalIgnoreCase).ToList();
 }
 static bool FreshPolicy209(RebootSnapshot? snapshot,DateTimeOffset now)=>snapshot?.UpdatePolicy209!=null&&
  DateTimeOffset.TryParse(snapshot.CollectedUtc,out var at)&&at<=now&&now-at<Limits234.Minutes("policy");
 static string WindowText209(DateTimeOffset window)=>Display36.Date(window.ToString("o"));

 string InstallWaitText209(ComputerRow row,CachedWsusReport? cache,RebootView40 reboot,DateTimeOffset now,RemoteState? state=null,IReadOnlyList<InstalledUpdate45>? verifiedOffers=null){
  if(cache is not {Found:true}||(verifiedOffers==null&&(cache.Report.NeededCount is null or <=0)))return "";
  var report=cache.Report;
  if(cache.LookupError53.Length>0||!FreshInstallReport209(report,now))return "нужен свежий отчёт WSUS";
  if(reboot.Required==true||report.InstalledPendingRebootCount>0)return "требуется перезагрузка";
  if(report.FailedCount>0||report.ApprovedFailedCount>0)return "есть ошибка обновления · см. журнал";
  if(report.LastSyncResult is "Failed" or "FailedWithErrors")return "последний поиск WSUS завершился ошибкой";
  if(OnlyServerWait210(report))return ContentWait210;
  if(LostObservation51(row.Host)||ConnectionStore.Disconnected54(row.Host))return "клиент недоступен для текущей проверки";
  if(backgroundUpdates.TryGetValue(row.Host,out var activity)&&FreshActivity(activity)){
   if(activity.ServicingActive231)return "CBS выполняет обслуживание Windows";
   if(activity.InstallerBusy)return "установщик Windows занят";
   if(activity.Downloads.Any(d=>d.State is "Connecting" or "Transferring"))return "Windows скачивает обновления";
   if(activity.Downloads.Any(d=>d.State is "Queued" or "TransientError"))return "BITS ожидает передачи обновлений";
  }
  var snapshot=rebootSnapshots.GetValueOrDefault(row.Host);
  if(!FreshPolicy209(snapshot,now))return "политика установки пока не подтверждена";
  var policy=snapshot!.UpdatePolicy209!;
  if(policy.Disabled)return "автообновления отключены политикой клиента";
  if(IdentityConflict58(row.Host))return "требуется сверка идентичности WSUS";
  var reportedKeys=EligibleUpdates209(report);
  if(verifiedOffers==null&&reportedKeys.Count==0)
   return AutoServiceEnabled?"проверяет «Авто»":"автосверка выключена";
  var eligible=verifiedOffers?.Select(update=>WsusInstallScope209.UpdateKey(update.Id,update.Revision)).ToList()??reportedKeys;
  var prior=installWatches209.GetValueOrDefault(row.Host);
  var scope=ReportScope209(cache);
  if(installReadLimits209.TryGetValue(row.Host,out var limited)&&ReferenceEquals(limited.Report,cache))return limited.Reason;
  if(policy.ManualInstall)return AutoServiceEnabled?"политика ждёт ручной установки · проверяет «Авто»":"политика ждёт ручной установки · «Авто» выключено";
  if(policy.Windows(now,out var previous,out var next)){
   if(DateTimeOffset.TryParse(report.LastReportedUtc,out var atReport)&&atReport<=previous&&now>=previous.AddHours(2))
    return "окно политики прошло · ждём отчёт после него";
   if(prior?.Scope==scope&&prior.Pending==string.Join("|",reportedKeys)&&DateTimeOffset.TryParse(report.LastReportedUtc,out var at)&&
      WsusInstallPolicy209.Missed(previous,prior.FirstSeen,at,now))
    return AutoServiceEnabled?"окно политики прошло · проверяет «Авто»":"окно политики прошло · «Авто» выключено";
   if(now<previous.AddHours(2)&&DateTimeOffset.TryParse(report.LastReportedUtc,out var pending)&&pending<=previous)
    return "окно политики началось "+WindowText209(previous)+" · ожидается штатная установка";
   return "следующее окно политики · "+WindowText209(next);
  }
  return policy.AUOptions==4?WaitCaption613(row,cache,snapshot,now):"режим установки Windows не подтверждён";
 }

 static bool FreshInstallReport209(WsusReport report,DateTimeOffset now)=>
  DateTimeOffset.TryParse(report.LastReportedUtc,out var reported)&&reported<=now&&
  ReportPresentation35.Tone(report.LastReportedUtc,now,ReportPresentation35.FreshHours)=="Success";
 string ReportScope209(CachedWsusReport cache)=>cache.Server+"|"+activeWsus.Ssl+"|"+cache.Report.ComputerTargetId209;
 bool CanReviewInstall209(ComputerRow row,CachedWsusReport cache,DateTimeOffset now)=>
  !row.Target.AdDisabled&&!ConnectionStore.Disconnected54(row.Host)&&CacheMatches(cache)&&
  cache.Found&&cache.LookupError53.Length==0&&liveReports.Contains(row.Host)&&
  cache.Report.LastSyncResult=="Succeeded"&&FreshInstallReport209(cache.Report,now)&&
  cache.Report.InstalledPendingRebootCount==0&&!OnlyServerWait210(cache.Report)&&Independent066(cache.Report)&&
  Guid.TryParse(cache.Report.ComputerTargetId209,out var id)&&id!=Guid.Empty&&
  (cache.Report.NeededCount>0||NeedsOfferReview210(row,cache.Report));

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
   (!AutoServiceEnabled&&!item.Job.Manual56&&!item.Target.Priority234&&!item.Job.Immediate234||scope.ReportServer!=OverviewServer+"|"+activeWsus.Ssl)).ToArray();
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

 // A known future policy window needs no client reads. Invalidate the decision on new evidence.
 readonly Dictionary<string,(string Evidence,DateTimeOffset At)> policyWait060=new(StringComparer.OrdinalIgnoreCase);
 bool PolicyDue060(ComputerRow row,DateTimeOffset now)=>!policyWait060.TryGetValue(row.Host,out var w)||
   w.At<=now||w.Evidence!=ScenarioReportKey225(row);
 async Task AdvanceInstallWaiting209(){
  var now=DateTimeOffset.UtcNow;
  if(!AutoInstallAllowed209())return;
  List<ComputerRow> rows;
  var previousIndex=refreshJobs39;
  refreshJobs39??=IndexJobs39(History);
  try{
   rows=Computers.Where(r=>!LostObservation51(r.Host)&&!BlockReplay062(r.Host)&&!Returning062(r.Host)&&!stopping259.ContainsKey(r.Host)&&!immediate234.Contains(r.Host)&&!reviews234.Contains(r.Host)&&!steps234.Contains(r.Host)&&!bits234.Contains(r.Host)&&nextInstallRead209.GetValueOrDefault(r.Host)<=now&&
     reportCache.TryGetValue(r.Host,out var cached)&&CanReviewInstall209(r,cached,now)&&!HoldsInstall209(r)&&
     PolicyDue060(r,now)&&ReviewDue613(r,cached,now)&&(!ScenarioGovernsInstall215(r,cached,now)||
       scenarios215.GetValueOrDefault(r.Host)?.Paused!=true&&Flexible613(rebootSnapshots.GetValueOrDefault(r.Host)?.UpdatePolicy209,now)))
    .OrderBy(r=>nextInstallRead209.GetValueOrDefault(r.Host))
    .Take(Math.Max(0,Limits234.Batch("review",Computers.Count)-reviews234.Count)).ToList();
  }finally{refreshJobs39=previousIndex;}
  await Task.WhenAll(rows.Select(row=>ReviewInstallation209(row,reportCache[row.Host],now)));
 }

 async Task<RemoteJob?> ReviewInstallation209(ComputerRow row,CachedWsusReport cache,DateTimeOffset now,
  bool requestReport=false,Action<string>? progress=null,Func<bool>? scenarioCurrent=null){
  bool reviewOnly=requestReport;
  bool manual=immediate234.Contains(row.Host);
  bool Enabled()=>manual?!closing:AutoInstallAllowed209()&&!Held259(row.Host)&&!Ready613(row)&&!ManualPreparationPending(row.Host);
  if(!manual&&ReuseEmpty062(row,cache,now)){progress?.Invoke(ComparedText061(cache.Report));return null;}
  if(!Enabled()||!CanReviewInstall209(row,cache,now)||HoldsInstall209(row)||!reviews234.Add(row.Host))return null;
  waitingInstall234.Remove(row.Host);installReadLimits209.Remove(row.Host);
  void Explain(string reason){
   installReadLimits209[row.Host]=(cache,reason);
   progress?.Invoke(reason);
  }
  var target=ConnectionStore.Capture(row.Target);
  var generation=PollingControl43.Token;
  var server=OverviewServer;
  var ssl=activeWsus.Ssl;
  bool Current()=>!closing&&(manual||!stopping259.ContainsKey(row.Host)&&!TransportBudget41.Paused)&&!generation.IsCancellationRequested&&server==OverviewServer&&ssl==activeWsus.Ssl&&
   CurrentEndpoint(target)&&CurrentIdentity(target)&&Computers.Contains(row)&&reportCache.TryGetValue(row.Host,out var current)&&
   Enabled()&&(scenarioCurrent?.Invoke()??true)&&ReferenceEquals(current,cache)&&CanReviewInstall209(row,current,DateTimeOffset.UtcNow)&&!HoldsInstall209(row);
  try{
   var report=cache.Report;
   var reportedKeys=EligibleUpdates209(report);
   if(!DateTimeOffset.TryParse(report.LastReportedUtc,out var reported))return null;
   var watch=installWatches209.GetValueOrDefault(row.Host);
   string scope=ReportScope209(cache),pending=string.Join("|",reportedKeys);
   if(watch?.Scope!=scope){
    watch=new(){Scope=scope};
    installWatches209[row.Host]=watch;
   }
   if(watch.Pending!=pending||watch.FirstSeen==default){
    watch.Pending=pending;watch.FirstSeen=reported;
    QueueWrite236(InstallWatchFile209,installWatches209);
   }
   if(LostObservation51(row.Host)){
    Explain("Проверяем доступность клиента");
    if(!PollingControl43.IsManual56||!await CheckConnectionObserved47(row)||!Current())return null;
   }
   var snapshot=rebootSnapshots.GetValueOrDefault(row.Host);
   if(!FreshPolicy209(snapshot,now)||snapshot?.Identity58?.Fresh(now)!=true){
    progress?.Invoke("Читаем политику и флаги клиента");
    snapshot=await ReadClientStatus(row,generation);
   }
   if(!Current())return null;
   if(snapshot?.UpdatePolicy209 is not { } policy||!FreshPolicy209(snapshot,DateTimeOffset.UtcNow)){
    Explain(readOutcome45.GetValueOrDefault(row.Host,"Политика клиента пока не подтверждена"));return null;
   }
   if(snapshot.Required!=false||!snapshot.ControlRead37){
    Explain("нужна полная проверка флагов перезагрузки и заданий клиента");return null;
   }
   if(!DateTimeOffset.TryParse(snapshot.BootUtc,out var boot)||(!reviewOnly&&boot>reported)){
    Explain("нужен отчёт WSUS после последней загрузки");return null;
   }
   if(!Enabled())return null;
   if(!manual&&!HasScenarioSearchSlot223()){
    if(requestReport&&scenarios215.TryGetValue(row.Host,out var waitingSearch))waitingSearch.WaitingLane234="search";
    else waitingInstall234[row.Host]="search";
    Explain("Заняты места поиска Windows Update");return null;
   }

   var reportKey=ApprovalReportKey210(cache);
   policyWait060.Remove(row.Host);
   bool hasWindow=policy.Windows(now,out var previous,out var nextWindow);
   bool beforeWindow=hasWindow&&WsusInstallPolicy209.Missed(previous,watch.FirstSeen,reported,now);
   var due613=Deadlines613(row,cache,snapshot,now);
   bool fallback613=Flexible613(policy,now);
   bool mayInstall=boot<=reported&&(policy.ManualInstall||beforeWindow||
      fallback613&&(manual||due613.Values.Any(d=>d<=now))&&!NativeBusy613(row.Host,now));
   bool needsReview=reviewOnly;
   if(!mayInstall&&!needsReview){
    if(hasWindow&&nextWindow>now){
     var due=previous.AddHours(2)>now?previous.AddHours(2):nextWindow;
     policyWait060[row.Host]=(ScenarioReportKey225(row),due);
    }
    return null;
   }
   if(EffectiveUpdateViewFor210(row,cache,now) is {Offers.Count:0})return null;
   var identity=snapshot.Identity58;
   if(identity==null||!identity.Fresh(DateTimeOffset.UtcNow)||!IdentityPolicy58.Usable(identity)||
      !Guid.TryParse(identity.SusClientId,out var clientId)||clientId!=Guid.Parse(report.ComputerTargetId209)||
      !identity.Name.TrimEnd('.').Equals(report.FullDomainName.TrimEnd('.'),StringComparison.OrdinalIgnoreCase)){
    Explain("клиентский ID или имя не совпадает с записью WSUS");return null;
   }
   var settings=ReadWsus();
   progress?.Invoke("Подтверждаем источник WSUS и назначение клиента");
   if(!await IsClientWsus209(identity.Server,settings,generation)||
      !await IsClientWsus209(identity.StatusServer,settings,generation)){
    if(Current())Explain("источник или сервер отчётов клиента не совпадает с выбранным WSUS");
    return null;
   }
   if(!Current()||!Enabled())return null;
   progress?.Invoke("Читаем одобренные пакеты клиента в WSUS");
   var effective=await remote.ReadEffectiveUpdates210(settings,clientId,generation);
   if(!Current()||!Enabled())return null;
   var updates=effective.Select(update=>WsusInstallScope209.UpdateKey(update.Id,update.Revision))
    .Where(key=>key.Length>0).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
   if(updates.Count==0){
    if(report.NeededCount>0){
     Explain("Нет готовых назначений · ожидается обновление данных WSUS");
     return null;
    }
    noApprovals210[row.Host]=(DateTimeOffset.UtcNow,reportKey);
    return null;
   }
   noApprovals210.Remove(row.Host);
   var independentKeys=IndependentKeys066(report);
   var toInstall=mayInstall?updates.Where(key=>
    (!fallback613||manual||due613.TryGetValue(key,out var due)&&due<=now&&reportedKeys.Contains(key))&&
    (report.ApprovedFailedCount==0||independentKeys.Contains(key))&&
    (report.Raw611==null||reportedKeys.Contains(key))&&
    (policy.ManualInstall||reportedKeys.Contains(key)||watch.EffectiveKeys210.Contains(key)&&watch.EffectiveSeen210<previous))
    .ToList():new List<string>();
   if(!watch.EffectiveKeys210.Order(StringComparer.OrdinalIgnoreCase).SequenceEqual(updates.Order(StringComparer.OrdinalIgnoreCase))){
    watch.EffectiveKeys210=updates;
    watch.EffectiveSeen210=DateTimeOffset.UtcNow;
    QueueWrite236(InstallWatchFile209,installWatches209);
   }
   bool install=toInstall.Count>0;
   if(!install&&!needsReview)return null;
   bool needsDownload=install&&toInstall.Any(key=>!report.RequiredUpdates.Any(u=>u.State=="Downloaded"&&WsusInstallScope209.UpdateKey(u.Id,u.Revision)==key));
   bool Capacity066(){
    string lane=!HasScenarioSearchSlot223()?"search":install&&!Free234("install")?"install":needsDownload&&!Free234("download")?"download":"";
    if(lane=="")return true;
    if(requestReport&&scenarios215.TryGetValue(row.Host,out var waiting))waiting.WaitingLane234=lane;
    else waitingInstall234[row.Host]=lane;
    Explain(lane=="search"?"Заняты места поиска Windows Update":lane=="install"?"Все места установки заняты":"Все места скачивания заняты");return false;
   }
   if(!manual&&!Capacity066())return null;
   progress?.Invoke("Проверяем занятость установщика Windows");
   if(!backgroundUpdates.TryGetValue(row.Host,out var activity)||!FreshActivity(activity)||ActivityReadDue221(LastActivityRead221(row.Host),DateTimeOffset.UtcNow)){
    if(!manual&&!ActivityDue255(row.Host,target))return null;
    activity=await remote.ObserveActivity255(target,PollingControl43.Token,"Ожидание установки");
    if(!Current()||!Enabled())return null;
    AcceptActivity221(row,target,activity);
   }
   var admission=Admission231.Check(install?Action231.Install:Action231.Search,activity,DateTimeOffset.UtcNow);
   if(!admission.Allowed){Explain(admission.Reason);return null;}
   if(!Current()||!manual&&install&&NativeBusy613(row.Host,DateTimeOffset.UtcNow))return null;
   if(!manual&&!Capacity066())return null;
   target.Status="Queued";target.State=null!;target.Output="";
   string name=install?"Авто · установка доступных обновлений WSUS":"Авто · сверка доступных обновлений WSUS";
   var job=new RemoteJob{OutputChannel="WSUS",UpdateSource54="WSUS",ExclusiveMaintenance=true,
    SearchTimeoutMinutes37=Math.Clamp(Store.Read("search-minutes37.json",20),1,120),WaitForInstaller208=true,
    Name=name,Targets=new(){target},
    Steps=new(){new(){Kind=install?"Updates":"UpdateScan",Name=name}},
    InstallScope209=new(){Server=identity.Server,StatusServer=identity.StatusServer,ClientId=identity.SusClientId,ReportServer=server+"|"+ssl,
     ReportKey210=reportKey,ReviewKey066=ReviewKey066(report),PolicyKey=policy.Key,ExpiresUtc=(DateTimeOffset.UtcNow+Limits234.Minutes("scope")).ToString("o"),
     Updates=updates,InstallKeys210=toInstall,RequestReport215=requestReport}};
   watch.LastReview210=DateTimeOffset.UtcNow;watch.ReviewKey210=reportKey;
   QueueWrite236(InstallWatchFile209,installWatches209);
   History.Insert(0,job);queue.Enqueue((job,target));Save();
   Event31(row.Host,"install-wait209",job.Id,install?"Запланирована автоустановка WSUS":"Запланирована сверка обновлений WSUS","Info",
    "Используются действующие назначения WSUS для клиента; доступность пакетов проверит Windows.",scope:job.Id);
   progress?.Invoke("Поиск Windows и запрос отчёта подготовлены");
   if(!reviewOnly){if(manual){job.Manual56=true;job.Immediate234=true;}await SendQueue(manual?job.Id:"");}
   return job;
  }catch(Exception ex) when(!App.IsRenderFailure(ex)){
   if(Current())Explain("Проверка клиента или WSUS не завершилась · "+ShortConnectionError(ex.Message));
   Event31(row.Host,"install-wait209","read|"+ShortConnectionError(ex.Message),
    "Проверка причины ожидания установки отложена","Warning",ShortConnectionError(ex.Message));
   return null;
  }finally{
   reviews234.Remove(row.Host);
   if(waitingInstall234.TryGetValue(row.Host,out var lane)&&Free234(lane))ResourceReleased234();
   else nextInstallRead209[row.Host]=DateTimeOffset.UtcNow+Limits234.Seconds("reviewTime");
   RefreshOutcomes();if(CurrentHost(row.Host))ShowCurrent();}
 }
}
