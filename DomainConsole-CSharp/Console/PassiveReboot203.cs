namespace DomainConsole;

public partial class MainWindow {
 const string RebootPollFile203="reboot-polls203.json";
 readonly Dictionary<string,DateTimeOffset> rebootPolls203=new(
  Store.Read(RebootPollFile203,new Dictionary<string,DateTimeOffset>()),StringComparer.OrdinalIgnoreCase);
 readonly Dictionary<string,DateTimeOffset> lastRebootProbe203=new(StringComparer.OrdinalIgnoreCase);
 bool probingReboot203;

 bool WaitingForUnplannedReboot203(ComputerRow row){
  if(row.Target.AdDisabled||ConnectionStore.Disconnected54(row.Host)||ForeignControl37(row.Host)||
     rebootWatches.GetValueOrDefault(row.Host) is {Done:false}||
     maintenancePlans.GetValueOrDefault(row.Host) is {Done:false})return false;
  return row.Outcome=="Reboot"||rebootSnapshots.GetValueOrDefault(row.Host) is {Required:true} or {PreservedRequired:true}||
   reportCache.GetValueOrDefault(row.Host) is {Found:true,Report.InstalledPendingRebootCount:>0} cache&&CacheMatches(cache)&&
    (!DateTimeOffset.TryParse(rebootSnapshots.GetValueOrDefault(row.Host)?.CollectedUtc,out var at)||
     Criteria45.Newer(cache.Report.LastReportedUtc,at.ToString("o")));
 }

 DateTimeOffset RebootPollDue203(ComputerRow row,DateTimeOffset now){
  var scheduled=rebootPolls203.GetValueOrDefault(row.Host);
  if(clientConnections.TryGetValue(row.Host,out var link)&&link.LastRestoredUtc>now.AddMinutes(-5)&&
     link.LastRestoredUtc>lastRebootProbe203.GetValueOrDefault(row.Host)&&
     (!DateTimeOffset.TryParse(rebootSnapshots.GetValueOrDefault(row.Host)?.CollectedUtc,out var at)||at<link.LastRestoredUtc))
   return now;
  return scheduled;
 }

 async Task PollUnplannedReboots203(){
  if(probingReboot203||!AutoInstallAllowed209())return;
  var now=DateTimeOffset.UtcNow;
  var row=Computers.Where(r=>!Returning062(r.Host)&&!Held259(r.Host)&&!AgentActive259(r.Host)).Where(WaitingForUnplannedReboot203)
   .Select(candidate=>(Row:candidate,Due:RebootPollDue203(candidate,now)))
   .Where(candidate=>candidate.Due<=now).OrderBy(candidate=>candidate.Due)
   .Select(candidate=>candidate.Row).FirstOrDefault();
  if(row==null)return;
  probingReboot203=true;
  lastRebootProbe203[row.Host]=now;
  rebootPolls203[row.Host]=now.AddMinutes(5);
  try{
   if(LostObservation51(row.Host)&&!await CheckConnectionObserved47(row))return;
   if(!AutoInstallAllowed209())return;
   var snapshot=await ReadClientStatus(row,PollingControl43.Token);
   if(snapshot?.Required==true&&DateTimeOffset.TryParse(snapshot.CollectedUtc,out var at))
    rebootPolls203[row.Host]=at.AddMinutes(55)>now?at.AddMinutes(55):now.AddMinutes(5);
  }finally{
   probingReboot203=false;
   Store.Write(RebootPollFile203,rebootPolls203);
   if(CurrentHost(row.Host))ShowCurrent();
  }
 }

 string RebootPollSummary203(ComputerRow row,DateTimeOffset now){
  if(!WaitingForUnplannedReboot203(row))return "Ждём перезагрузку Windows · продолжение в действующем плане";
  var next=RebootPollDue203(row,now);
  var reason=LostObservation51(row.Host)?"Клиент пока недоступен":"Ожидается перезагрузка Windows";
  return reason+(next>now?" · следующий опрос "+ScenarioTime215(next):" · проверка в очереди");
 }
}
