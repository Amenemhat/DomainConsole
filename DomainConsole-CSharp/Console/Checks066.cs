using DomainConsole.Shared;
namespace DomainConsole;
public partial class MainWindow {
 static HashSet<string> IndependentKeys066(WsusReport report){
  var ready=EligibleUpdates209(report).ToHashSet(StringComparer.OrdinalIgnoreCase);
  foreach(var u in report.RequiredUpdates.Where(u=>u.Superseded54!=false||u.State=="Failed")){
   ready.Remove(WsusInstallScope209.UpdateKey(u.Id,u.Revision));
   foreach(var replacement in u.Replacements061??new()){
    foreach(var field in replacement.Split('·')){
     if(Guid.TryParse(field.Trim(),out var bound))ready.RemoveWhere(k=>k.StartsWith(bound.ToString("D")+":",StringComparison.OrdinalIgnoreCase));
    }
   }
  }
  return ready;
 }
 static bool Independent066(WsusReport report)=>report.ApprovedFailedCount==0||
  report.RequiredUpdates.Count(u=>u.State=="Failed"&&u.Superseded54==true)==report.ApprovedFailedCount&&
  report.RequiredUpdates.All(u=>u.State!="Failed"||u.Superseded54==true)&&IndependentKeys066(report).Count>0;

 // Reporting a failed attempt changes the badge, but not the scope of a completed search.
 // This key is never used to authorize an installation.
 static string ReviewKey066(WsusReport report)=>report.RequiredComplete&&report.RequiredListComplete&&
  report.RequiredError.Length==0&&report.ApprovedUnknownCount==0&&report.NeededCount==report.RequiredUpdates.Count&&
  report.RequiredUpdates.All(u=>WsusInstallScope209.UpdateKey(u.Id,u.Revision).Length>0)?
  string.Join(",",report.RequiredUpdates.Select(u=>WsusInstallScope209.UpdateKey(u.Id,u.Revision)+":"+u.Superseded54+":"+u.PriorRevision210+":"+u.Publication54+":"+u.Content062+":"+u.AssignedRevision210)
   .OrderBy(k=>k,StringComparer.OrdinalIgnoreCase)):"";
 static bool SameReview066(WsusInstallScope209 scope,CachedWsusReport cache){
  if(scope.ReportKey210==ApprovalReportKey210(cache))return true;
  return scope.ReviewKey066.Length>0&&scope.ReviewKey066==ReviewKey066(cache.Report)&&
    (scope.Updates.Count==0||EligibleUpdates209(cache.Report).All(k=>scope.Updates.Contains(k,StringComparer.OrdinalIgnoreCase)));
 }
 static bool RecentScan066(RemoteState? state,string boot,DateTimeOffset now)=>
  state is {Status:"Completed",SearchCompleted217:true,ReportRequested:true,InstalledCount38:0,ManagedSource54:true,SearchMode062:"Scan"}&&
  DateTimeOffset.TryParse(state.Ended,out var end)&&end<=now&&now-end<TimeSpan.FromMinutes(15)&&
  DateTimeOffset.TryParse(boot,out var started)&&DateTimeOffset.TryParse(state.Started,out var begin)&&started<=begin&&begin<=end;

 string? ReusableScan066(ComputerRow row,DateTimeOffset now){
  if(!reportCache.TryGetValue(row.Host,out var cache)||!CacheMatches(cache)||!cache.Found||cache.LookupError53.Length>0||
    !cache.Report.RequiredListComplete||!cache.Report.RequiredComplete||!FreshInstallReport209(cache.Report,now)||
    !rebootSnapshots.TryGetValue(row.Host,out var snap)||!IdentityMatches061(cache.Report,snap)||snap.Required!=false)return null;
  var pair=HostJobs39(row.Host).FirstOrDefault(x=>IsWsusJob(x.Job)&&x.Target.Status!="LaunchRejected");
  if(pair.Target==null||!CurrentEndpoint(pair.Target)||!CurrentIdentity(pair.Target)||!TerminalSuccess(pair.Target)||
     pair.Job.InstallScope209 is not {RequestReport215:true} scope||scope.ReportServer!=OverviewServer+"|"+activeWsus.Ssl||
     scope.PolicyKey!=snap.UpdatePolicy209?.Key||snap.Identity58 is not {} id||
     !WsusInstallScope209.SameUri(scope.StatusServer,id.StatusServer)||!WsusInstallScope209.SameUri(scope.Server,id.Server)||
     !string.Equals(scope.ClientId,id.SusClientId,StringComparison.OrdinalIgnoreCase)||!SameReview066(scope,cache)||
     !RecentScan066(pair.Target.State,snap.BootUtc,now)||!SearchCompatible061(row.Host,pair.Target.State!))return null;
  return pair.Job.Id;
 }

 static bool ManualInstall066(RemoteJob job)=>job.Manual56&&job.OutputChannel=="WSUS"&&job.AutoInstall54&&
  job.InstallScope209==null&&job.Steps.Count==1&&job.Steps[0].Kind is ("UpdateScan" or "Updates");
 static bool SameIntent066(RemoteJob a,RemoteJob b)=>a.Manual56&&b.Manual56&&a.Steps.Count==1&&b.Steps.Count==1&&
  (a.Steps[0].Kind==b.Steps[0].Kind||ManualInstall066(a)&&ManualInstall066(b))&&
  a.UpdateSource54==b.UpdateSource54&&a.MicrosoftSource==b.MicrosoftSource&&
  a.AutoInstall54==b.AutoInstall54&&a.AutoReboot==b.AutoReboot&&a.ScanAfterReboot==b.ScanAfterReboot&&
  a.InstallScope209==null&&b.InstallScope209==null&&a.OutputChannel==b.OutputChannel;
 bool FollowExisting066(RemoteJob template,ComputerRow row){
  if(!CurrentEndpoint(row.Target)||!CurrentIdentity(row.Target)||ForeignControl37(row.Host)||stopping259.ContainsKey(row.Host))return false;
  foreach(var entry in HostJobs39(row.Host)){
   if(!ActiveTarget(entry.Target)||!CurrentEndpoint(entry.Target)||!CurrentIdentity(entry.Target)||!SameIntent066(template,entry.Job))continue;
   Notify(row.Name+" · следим за существующим заданием "+entry.Job.Id+" · повторный запуск не нужен");return true;
  }
  return false;
 }
 static void Check066(){
  var report=new WsusReport{RequiredComplete=true,RequiredListComplete=true,NeededCount=2,ApprovedFailedCount=1,RequiredUpdates=new(){
    new(){Id=Guid.NewGuid().ToString(),Revision=200,State="Failed",Superseded54=true,Publication54="Published"},
    new(){Id=Guid.NewGuid().ToString(),Revision=200,State="NotInstalled",Superseded54=false,Publication54="Published"}}};
  if(!Independent066(report)||IndependentKeys066(report).Count!=1)throw new Exception("Unrelated failure blocked independent update");
  report.RequiredUpdates[0].Replacements061.Add("KB · "+report.RequiredUpdates[1].Id+" · рев. 200");
  if(Independent066(report))throw new Exception("A linked replacement was classified as independent");
  report.RequiredUpdates[0].Replacements061.Clear();
  var key066=ReviewKey066(report);
  report.RequiredUpdates[0].State="NotInstalled";report.ApprovedFailedCount=0;
  if(key066.Length==0||key066!=ReviewKey066(report))throw new Exception("Reporting alone invalidated the WUA scan");
  report.RequiredUpdates[0].Revision++;
  if(key066==ReviewKey066(report))throw new Exception("A new revision retained an old scan");
  report.RequiredUpdates[0].State="Failed";report.ApprovedFailedCount=1;
  report.RequiredUpdates[0].Superseded54=null;
  if(Independent066(report))throw new Exception("Unknown replacement allowed");
  var now=DateTimeOffset.UtcNow;
  var s=new RemoteState{Status="Completed",SearchCompleted217=true,ReportRequested=true,ManagedSource54=true,SearchMode062="Scan",Started=now.AddMinutes(-4).ToString("o"),Ended=now.AddMinutes(-3).ToString("o")};
  if(!RecentScan066(s,now.AddHours(-1).ToString("o"),now)||RecentScan066(s,now.ToString("o"),now)||
     RecentScan066(s,now.AddHours(-1).ToString("o"),now.AddMinutes(13)))throw new Exception("Scan epoch invalid");
  var job=new RemoteJob{Manual56=true,Steps=new(){new(){Kind="UpdateScan"}}};
  var copy=Store.Clone(job);
  if(!SameIntent066(job,copy))throw new Exception("Identical click rejected");
  copy.AutoInstall54=true;
  if(SameIntent066(job,copy))throw new Exception("Different intent merged");
  job.OutputChannel=copy.OutputChannel="WSUS";
  copy.Steps[0].Kind="Updates";
  if(SameIntent066(job,copy))throw new Exception("Read-only scan escalated");
  job.AutoInstall54=true;
  if(!SameIntent066(job,copy)||!SameIntent066(copy,job))throw new Exception("Compatible scan and installation not shared");
  copy.Manual56=false;
  if(SameIntent066(job,copy))throw new Exception("Background intent escalated");
  copy.Manual56=true;copy.AutoReboot=!job.AutoReboot;
  if(SameIntent066(job,copy))throw new Exception("Reboot permissions merged");
  copy.AutoReboot=job.AutoReboot;copy.UpdateSource54="Another";
  if(SameIntent066(job,copy))throw new Exception("Update sources merged");
  copy.UpdateSource54=job.UpdateSource54;copy.InstallScope209=new();
  if(SameIntent066(job,copy))throw new Exception("Scoped installation widened");
 }
}
