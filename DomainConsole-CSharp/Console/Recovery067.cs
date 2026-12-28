using DomainConsole.Shared;
namespace DomainConsole;

public sealed partial class MaintenancePlan {
 public DateTimeOffset VerifyUntil067 {get;set;}
 public DateTimeOffset AwaitControl067 {get;set;}
}
public partial class MainWindow {
 readonly Dictionary<string,TaskCompletionSource<bool>> releaseWait067=new(StringComparer.OrdinalIgnoreCase);
 bool BeginRelease067(string host){
  if(!releasing237.Add(host))return false;
  releaseWait067[host]=new(TaskCreationOptions.RunContinuationsAsynchronously);
  return true;
 }
 void EndRelease067(string host,bool released){
  releasing237.Remove(host);
  if(releaseWait067.Remove(host,out var completion))completion.TrySetResult(released);
 }
 static string PackageSummary067(RemoteState state,IEnumerable<UpdateOutcome> results){
  var rows=results.Where(x=>x.Id.Length>0).GroupBy(x=>(x.Id.ToUpperInvariant(),x.Revision)).Select(g=>g.Last()).ToArray();
  int failed=rows.Count(x=>x.ResultCode is 3 or 4||x.Download is 3 or 4);
  int cancelled=rows.Count(x=>x.ResultCode==5||x.Download==5||x.Skipped066.StartsWith("Отменено"));
  int pending=rows.Count(x=>x.Skipped066.StartsWith("Отложено"));
  int skipped=rows.Count(x=>x.Skipped066.StartsWith("Пропущено"));
  int unknown=Math.Max(0,state.UpdateTotal38-state.InstalledCount38-failed-cancelled-pending-skipped);
  var parts=new List<string>{"Найдено "+state.UpdateTotal38,"установлено "+state.InstalledCount38};
  if(failed>0)parts.Add("с ошибкой или замечаниями "+failed);
  if(cancelled>0)parts.Add("отменено "+cancelled);
  if(pending>0)parts.Add("отложено до перезагрузки "+pending);
  if(skipped>0)parts.Add("пропущено "+skipped);
  if(unknown>0)parts.Add("без подтверждения "+unknown);
  return string.Join(" · ",parts);
 }
 static bool Recovering067(MaintenancePlan p)=>!p.Done&&p.Phase!="Ожидается перезагрузка"&&
  (p.RecoveryCheck47||p.RecoverySearch230&&p.RecoveryJob230.Length==0||
   p.ObservedReboot203&&!p.BootFlagsCleared203&&p.SearchAfterBoot49);
 static DateTimeOffset Until067(MaintenancePlan p,DateTimeOffset now){
  if(p.VerifyUntil067==default){
   var anchor=p.ReadyAfter!=default?p.ReadyAfter:DateTimeOffset.TryParse(p.StartedUtc,out var at)?at:DateTimeOffset.MinValue;
   if(anchor>now.AddMinutes(31))anchor=now;
   p.VerifyUntil067=anchor+Limits234.Minutes("ready");
  }
  return p.VerifyUntil067;
 }
 static void Retire067(MaintenancePlan p,DateTimeOffset now,string reason){
  p.Done=true;
  p.Phase="Автоматическое продолжение завершено";
  p.Detail=reason+" Исход прежнего задания сохранён в истории. Повтор установки не назначен.";
  if(!p.Released37&&p.PlanId37.Length>0)p.AwaitControl067=now;
 }
 bool Active067(MaintenancePlan p)=>HostJobs39(p.Host).Any(x=>ActiveTarget(x.Target));
 bool Confirmed067(MaintenancePlan p,DateTimeOffset now){
  var row=Computers.FirstOrDefault(r=>r.Host.Equals(p.Host,StringComparison.OrdinalIgnoreCase));
  var state=HostJobs39(p.Host).FirstOrDefault(x=>x.Job.Id==p.JobId).Target?.State;
  return row!=null&&!row.Target.AdDisabled&&ConnectionStore.Capture(row.Target).ConnectionIdentity==p.Identity&&
   p.UpdateSource54=="Policy"&&reportCache.TryGetValue(p.Host,out var c)&&
   DateTimeOffset.TryParse(c.Report.LastReportedUtc,out var at)&&DateTimeOffset.TryParse(p.StartedUtc,out var start)&&at>start&&(!DateTimeOffset.TryParse(state?.Ended,out var ended)||at>ended)&&
   ReadBadge065(row,now).Kind=="WsusHealthy"&&
   rebootSnapshots.GetValueOrDefault(p.Host) is not ({Required:true} or {PreservedRequired:true});
 }
 // Pure local pass, including plans not selected in the UI and offline hosts.
 bool RetireIfDue067(MaintenancePlan p,DateTimeOffset now){
  if(!Recovering067(p)||plans234.Contains(p.Host)||releasing237.Contains(p.Host))return false;
  if(HostJobs39(p.Host).Any(x=>(x.Job.Id==p.JobId||x.Job.Id==p.NextJobId)&&ActiveTarget(x.Target)))return false;
  bool clean=p.RecoveryCheck47&&Confirmed067(p,now);
  if(!clean&&p.ReleaseAttempts063<3&&Until067(p,now)>now&&!PlanExpired44(p,now))return false;
  Retire067(p,now,clean?"По актуальному отчёту WSUS обновлений нет.":
   p.ReleaseAttempts063>=3?"Исчерпаны попытки освобождения. "+p.Detail:"Срок проверки готовности истёк. "+p.Detail);
  Event31(p.Host,"recovery067",p.PlanId37+"|"+p.StartedUtc,p.Phase,clean?"Info":"Warning",p.Detail);
  return true;
 }
 void ReconcileSaved067(){
  var now=DateTimeOffset.UtcNow;
  foreach(var p in maintenancePlans.Values.Where(p=>p.Done&&!p.Released37&&p.PlanId37.Length>0))Park068(p,now);
  foreach(var p in maintenancePlans.Values.Where(Recovering067).ToArray()){
   NormalizePlan44(p);
   if(!RetireIfDue067(p,now))Until067(p,now);
  }
  SaveMaintenance();
 }
 // A normal snapshot is the only wake-up for a retired plan. Never probe for it.
 void ObserveControl067(string host,RebootSnapshot snapshot){
  if(!snapshot.ControlRead37||!maintenancePlans.TryGetValue(host,out var p)||!p.Done||
    p.AwaitControl067==default||!DateTimeOffset.TryParse(snapshot.CollectedUtc,out var at)||
    at<p.AwaitControl067||at>DateTimeOffset.UtcNow.AddMinutes(1)||Active067(p))return;
  var c=snapshot.Control37;
  if(c==null||c.PlanId!=p.PlanId37){CompleteRelease068(p);return;}
  if(c.OwnerId!=RemoteService.ConsoleId37||c.JobIds.Any(id=>id!=p.JobId))return;
  var evidence=snapshot.BootUtc+"|"+c.UpdatedUtc+"|"+string.Join(",",snapshot.ExternalJobs37.Select(j=>j.Id+"/"+j.Status+"/"+j.Ended));
  if(evidence==p.ReleaseEvidence068)return;
  p.ReleaseEvidence068=evidence;
  Park068(p,at);SaveMaintenance();
 }
 static void ReserveAttempt067(MaintenancePlan p,DateTimeOffset now){
  p.ReleaseAttempts063++;
  p.Next=now+Limits234.Seconds("latePoll")*p.ReleaseAttempts063;
 }
 bool UnchangedFailure067(ComputerRow row){
  if(!reportCache.TryGetValue(row.Host,out var c)||!CacheMatches(c)||!c.Found||c.LookupError53.Length>0||
     !rebootSnapshots.TryGetValue(row.Host,out var snap)||!IdentityMatches061(c.Report,snap))return false;
  var pair=HostJobs39(row.Host).FirstOrDefault(x=>IsWsusJob(x.Job)&&x.Target.Status!="LaunchRejected");
  if(pair.Target?.State is not {} state||!CurrentEndpoint(pair.Target)||!CurrentIdentity(pair.Target)||
     !state.Error.Contains("0x80200010",StringComparison.OrdinalIgnoreCase)||!DateTimeOffset.TryParse(state.Ended,out var end)||
     !DateTimeOffset.TryParse(snap.BootUtc,out var boot)||boot>end||pair.Job.MicrosoftSource)return false;
  if(pair.Job.InstallScope209 is {} scope)return SameReview066(scope,c)&&scope.PolicyKey==snap.UpdatePolicy209?.Key;
  return state.ManagedSource54==true&&c.Report.RequiredComplete&&c.Report.RequiredListComplete&&
    c.Report.NeededCount==1&&c.Report.RequiredUpdates.Count==1&&c.Report.RequiredUpdates[0].State=="Failed"&&
    RepeatedPackage067(state,c.Report.RequiredUpdates[0].Id,c.Report.RequiredUpdates[0].Revision);
 }
 static bool RepeatedPackage067(RemoteState s,string id,int revision)=>
  Guid.TryParse(id,out var guid)&&guid!=Guid.Empty&&revision>0&&
  s.OfferedUpdates210?.Any(x=>Guid.TryParse(x.Id,out var prior)&&prior==guid&&x.Revision==revision)==true;
 static bool OldInterruption067(RemoteState s)=>s.Status=="InterventionRequired"&&s.HasUpdateSteps&&
   (s.Error.StartsWith("DC_INTERRUPTED46:",StringComparison.Ordinal)||
    s.Error.StartsWith("Компьютер перезагружен после начала задания",StringComparison.Ordinal));
}
