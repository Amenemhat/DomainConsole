using DomainConsole.Shared;
namespace DomainConsole;

public partial class MainWindow {
 const string ReadyReason613="Готово · дальнейшее обслуживание по политике Windows";
 static bool Green613(string kind)=>kind is "Success" or "WsusHealthy";
 // An unsent queue entry can mask the underlying result with "Working".
 // Re-evaluate the update evidence independently of that entry at handoff.
 bool Ready613(ComputerRow row){
  if(Green613(row.Outcome))return true;
  var badge=ReadBadge065(row,DateTimeOffset.UtcNow);
  if(badge.Kind=="Needed"&&badge.Count>0)return false;
  if(badge.Kind=="WsusHealthy")return true;
  return Green613(AssessClient41(row).Kind);
 }

 static bool Automatic613(RemoteJob job,TargetRecord target)=>
  !job.Manual56&&!job.Immediate234&&!target.Priority234&&IsWsusJob(job)&&
  (job.InstallScope209!=null||job.AutomaticChild31);

 static bool ManualUpdate613(RemoteJob job,TargetRecord target)=>
  (job.Manual56||job.Immediate234||target.Priority234)&&ActiveTarget(target)&&
  IsWsusJob(job)&&job.Steps.Any(step=>step.Kind is "UpdateScan" or "Updates");

 // Drop unsent work even while delivery slots are busy or the link is down.
 void RetirePending613(){
  if(queue.Count==0)return;
  var pending=queue.Where(x=>Automatic613(x.Job,x.Target)).ToArray();
  bool changed=false;
  foreach(var (job,target) in pending)
   if(SkipAutomatic613(job,target,true)){changed=true;Sync(job);}
  if(!changed)return;
  int count=queue.Count;
  while(count-->0){var q=queue.Dequeue();if(q.Target.Status=="Queued")queue.Enqueue(q);}
  Save();
 }

 bool SkipAutomatic613(RemoteJob job,TargetRecord target,bool pending=false){
  if(!Automatic613(job,target)||target.Status!="Queued"||target.State!=null)return false;
  var row=Computers.FirstOrDefault(x=>x.Host.Equals(target.Host,StringComparison.OrdinalIgnoreCase));
  if(row==null)return false;
  var scope=job.InstallScope209;
  string reason="";
  if(Ready613(row))reason=ReadyReason613;
  else if(HostJobs39(row.Host).Any(x=>x.Job.Id!=job.Id&&ManualUpdate613(x.Job,x.Target)))
   reason="Передано управление ручной команде";
  else if(pending)return false;
  else if(scope?.InstallKeys210 is {Count:>0}){
   if(!reportCache.TryGetValue(row.Host,out var cache)||!CanReviewInstall209(row,cache,DateTimeOffset.UtcNow)||
      !CurrentEndpoint(target)||!CurrentIdentity(target)||IdentityConflict58(row.Host)||ForeignControl37(row.Host)||
      RebootReason(row).Length>0||HeaderRebootJob(row)!=null||scope.ReportKey210!=ApprovalReportKey210(cache)||
      scope.PolicyKey!=rebootSnapshots.GetValueOrDefault(row.Host)?.UpdatePolicy209?.Key)
    reason="Назначения, источник или готовность изменились · требуется новая оценка";
   else if(NativeBusy613(row.Host,DateTimeOffset.UtcNow))reason="Windows уже выполняет обновление";
  }
  if(reason.Length==0)return false;
  target.Status="Cancelled";target.Output=reason;
  target.State=new(){Id=job.Id,Status=target.Status,Ended=DateTime.UtcNow.ToString("o")};
  if(maintenancePlans.TryGetValue(row.Host,out var plan)&&plan.JobId==job.Id){
   plan.Done=true;plan.Phase=reason;SaveMaintenance();
  }
  if(rebootWatches.TryGetValue(row.Host,out var watch)&&watch.FollowupId==job.Id)
   FinishBoot061(row.Host,watch,reason);
  if(scenarios215.TryGetValue(row.Host,out var run)&&run.JobId==job.Id){
   run.JobId="";run.StepStarted=default;run.Finished=true;run.Resolved217=true;run.Detail=reason;SaveScenarios215();
  }
  return true;
 }

 bool NativeBusy613(string host,DateTimeOffset now)=>backgroundUpdates.TryGetValue(host,out var live)&&
  FreshWaitSample207(live.CollectedUtc,now)&&(live.InstallerBusy||live.ServicingActive231||
   live.Downloads.Any(d=>d.SystemOwned&&d.State is "Transferring" or "Connecting" or "Queued"));

 // A clock belongs to one target, source and update revision. Reordering the
 // report or adding a sibling never restarts it. No network or WUA calls here.
 internal static bool Reconcile613(WsusInstallWatch209 watch,string binding,HashSet<string> allowed,
  IEnumerable<string>? offered,DateTimeOffset confirmed,DateTimeOffset now){
  bool changed=watch.Binding613!=binding;
  watch.ReadySince613??=new();
  if(changed){watch.Binding613=binding;watch.ReadySince613.Clear();}
  var times=watch.ReadySince613;
  foreach(var k in times.Keys.Where(k=>!allowed.Contains(k)||times[k]>now||times[k]==default).ToArray())
   changed|=times.Remove(k);
  if(offered!=null&&confirmed!=default&&confirmed<=now)
   foreach(var key in offered.Where(allowed.Contains))changed|=times.TryAdd(key,confirmed);
  return changed;
 }
 static string OfferKey613(InstalledUpdate45 item)=>WsusInstallScope209.UpdateKey(item.Id,item.Revision);
 static DateTimeOffset Due613(DateTimeOffset first,string? deadline){
  var due=first.AddMinutes(30);
  return DateTimeOffset.TryParse(deadline,out var at)&&at.Year>=2000&&at<due?at:due;
 }
 static bool Flexible613(WsusInstallPolicy209? policy,DateTimeOffset now)=>
  policy is {Disabled:false,AUOptions:4}&&!policy.Windows(now,out _,out _);

 // Only the most recent successful search from the same managed source can
 // authorize a fallback. Elapsed time alone is never permission to install.
 RemoteState? Evidence613(ComputerRow row,CachedWsusReport cache,RebootSnapshot snapshot,DateTimeOffset now){
  if(!IdentityMatches061(cache.Report,snapshot))return null;
  var entry=HostJobs39(row.Host).FirstOrDefault(x=>IsWsusJob(x.Job)&&x.Target.Status is not ("Cancelled" or "LaunchRejected"));
  if(entry.Target?.Status is not ("Completed" or "VerifiedAfterReboot")||!CurrentEndpoint(entry.Target)||!CurrentIdentity(entry.Target)||
     entry.Target.State is not {SearchCompleted217:true,ManagedSource54:true,OfferedUpdates210:not null} state||
     state.StopStatus.Length>0||state.RebootRequired||!ApprovalEvidenceFresh210(state.SearchEnd061,now)||
     Criteria45.Newer(snapshot.BootUtc,state.SearchEnd061)||state.Selection061 is not (0 or 1)||
     !WsusInstallScope209.SameUri(snapshot.Identity58!.Server,state.Server061))return null;
  if(entry.Job.InstallScope209 is {} scope&&(scope.ReportServer!=OverviewServer+"|"+activeWsus.Ssl||
     !Guid.TryParse(scope.ClientId,out var id)||!Guid.TryParse(cache.Report.ComputerTargetId209,out var current)||id!=current))return null;
  return state;
 }
 bool UpdateClocks613(ComputerRow row,DateTimeOffset now){
  var watch=installWatches209.GetValueOrDefault(row.Host);
  if(!reportCache.TryGetValue(row.Host,out var cache)||!CacheMatches(cache)||!cache.Found||cache.LookupError53.Length>0||
     !cache.Report.RequiredComplete||!cache.Report.RequiredListComplete||cache.Report.RequiredError.Length>0)return false;
  var report=cache.Report;
  if(report.NeededCount==0&&watch?.ReadySince613 is not {Count:>0})return false;
  var keys=EligibleUpdates209(report).ToHashSet();
  keys.IntersectWith(report.RequiredUpdates.Where(x=>x.Ready611&&x.AssignedRevision210)
   .Select(x=>WsusInstallScope209.UpdateKey(x.Id,x.Revision)));
  if(keys.Count==0&&watch?.ReadySince613 is not {Count:>0})return false;
  var snap=rebootSnapshots.GetValueOrDefault(row.Host);
  var state=snap==null?null:Evidence613(row,cache,snap,now);
  if(state==null&&watch==null)return false;
  if(snap?.Identity58==null&&keys.Count>0)return false;
  var scope=ReportScope209(cache);
  if(watch==null||watch.Scope!=scope)installWatches209[row.Host]=watch=new(){Scope=scope};
  string binding=scope+"|"+InventoryKey069(row.Target)+"|"+snap?.Identity58?.Server;
  DateTimeOffset.TryParse(state?.SearchEnd061,out var at);
  if(state!=null){
   keys.ExceptWith(state.InstalledUpdates45.Select(OfferKey613));
   if(DateTimeOffset.TryParse(report.LastReportedUtc,out var reported)&&reported>at&&
      HostJobs39(row.Host).FirstOrDefault(x=>x.Target.State==state).Job?.InstallScope209?.ReportKey210!=ApprovalReportKey210(cache))at=reported;
  }
  return Reconcile613(watch,binding,keys,state?.OfferedUpdates210?.Select(OfferKey613),at,now);
 }
 Dictionary<string,DateTimeOffset> Deadlines613(ComputerRow row,CachedWsusReport cache,RebootSnapshot snapshot,DateTimeOffset now){
  var result=new Dictionary<string,DateTimeOffset>();
  if(!Flexible613(snapshot.UpdatePolicy209,now)||!installWatches209.TryGetValue(row.Host,out var watch)||
     watch.Scope!=ReportScope209(cache)||watch.ReadySince613 is not {Count:>0})return result;
  var state=Evidence613(row,cache,snapshot,now);
  if(state==null)return result;
  foreach(var item in state.OfferedUpdates210){
   var key=OfferKey613(item);
   if(watch.ReadySince613.TryGetValue(key,out var first)&&first<=now&&!state.InstalledUpdates45.Any(x=>OfferKey613(x)==key))
    result[key]=Due613(first,item.Deadline613);
  }
  return result;
 }
 bool ReviewDue613(ComputerRow row,CachedWsusReport cache,DateTimeOffset now){
  if(Green613(row.Outcome)||Held259(row.Host)||NativeBusy613(row.Host,now))return false;
  if(!rebootSnapshots.TryGetValue(row.Host,out var snap)||snap.UpdatePolicy209==null)return true;
  if(!FreshPolicy209(snap,now)&&snap.UpdatePolicy209.AUOptions!=4)return true;
  if(!Flexible613(snap.UpdatePolicy209,now))return snap.UpdatePolicy209.ManualInstall||snap.UpdatePolicy209.Windows(now,out _,out _);
  return Deadlines613(row,cache,snap,now).Values.Any(at=>at<=now);
 }
 string WaitCaption613(ComputerRow row,CachedWsusReport cache,RebootSnapshot snap,DateTimeOffset now){
  if(!AutoServiceEnabled)return "ожидается установка Windows · «Авто» выключено";
  if(TransportBudget41.Paused||Held259(row.Host)||scenarios215.GetValueOrDefault(row.Host)?.Paused==true)
   return "ожидается установка Windows · автоматика приостановлена";
  var due=Deadlines613(row,cache,snap,now);
  if(due.Count==0)return "ожидается подтверждение применимости по WUA";
  var at=due.Values.Min();
  return at>now?"ожидается установка Windows · автозапуск консолью "+WindowText209(at):
   "срок автозапуска консолью наступил · проверяется готовность";
 }
}
