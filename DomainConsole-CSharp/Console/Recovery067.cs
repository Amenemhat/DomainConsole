using DomainConsole.Shared;
namespace DomainConsole;

public sealed partial class MaintenancePlan {
 public DateTimeOffset VerifyUntil067 {get;set;}
 public DateTimeOffset AwaitControl067 {get;set;}
 public bool VerifyOnly067 {get;set;}
}
public partial class MainWindow {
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
  return row!=null&&!row.Target.AdDisabled&&ConnectionStore.Capture(row.Target).ConnectionIdentity==p.Identity&&
   p.UpdateSource54=="Policy"&&reportCache.TryGetValue(p.Host,out var c)&&
   DateTimeOffset.TryParse(c.Report.LastReportedUtc,out var at)&&DateTimeOffset.TryParse(p.StartedUtc,out var start)&&at>start&&
   ReadBadge065(row,now).Kind=="WsusHealthy"&&
   rebootSnapshots.GetValueOrDefault(p.Host) is not ({Required:true} or {PreservedRequired:true});
 }
 // Pure local pass, including plans not selected in the UI and offline hosts.
 bool RetireIfDue067(MaintenancePlan p,DateTimeOffset now){
  if(!Recovering067(p)||plans234.Contains(p.Host)||releasing237.Contains(p.Host)||Active067(p))return false;
  bool clean=p.RecoveryCheck47&&Confirmed067(p,now);
  if(!clean&&p.ReleaseAttempts063<3&&Until067(p,now)>now&&!PlanExpired44(p,now))return false;
  Retire067(p,now,clean?"По актуальному отчёту WSUS обновлений нет.":
   p.ReleaseAttempts063>=3?"Исчерпаны попытки освобождения. "+p.Detail:"Срок проверки готовности истёк. "+p.Detail);
  Event31(p.Host,"recovery067",p.PlanId37+"|"+p.StartedUtc,p.Phase,clean?"Info":"Warning",p.Detail);
  return true;
 }
 void ReconcileSaved067(){
  var now=DateTimeOffset.UtcNow;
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
  if(c==null||c.PlanId!=p.PlanId37)p.Released37=true;
  else if(c.OwnerId!=RemoteService.ConsoleId37||snapshot.ExternalJobs37.Any(x=>x.Ended.Length==0&&x.Id!=p.JobId))return;
  p.AwaitControl067=default;p.Next=DateTimeOffset.UtcNow;SaveMaintenance();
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
