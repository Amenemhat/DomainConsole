using System.Runtime.InteropServices;
using System.Windows;
using DomainConsole.Shared;

namespace DomainConsole;

public partial class MainWindow {
 void VerifyRelease057(){
  var now=DateTimeOffset.UtcNow;
  var connection=new ClientConnectionState();
  foreach(var offset in new[]{0,30,60})connection.Observe38(false,"WinRM timeout",now.AddSeconds(offset),now.AddSeconds(offset));
  var loss=now.AddSeconds(60);
  var stage=new RemoteState{Stage="Установка · тест",Progress=24,Updated=now.AddHours(-1).ToString("o")};
  if(!connection.InLinkGrace(loss)||connection.RecoveryDue(loss.AddSeconds(29))||!connection.RecoveryDue(loss.AddSeconds(30)))throw new Exception("Link recovery schedule");
  if(InterruptedTransfer(connection,stage,loss.AddMinutes(15).AddTicks(-1),now.ToString("o")) is not {Busy:true,Percent:24}||InterruptedTransfer(connection,stage,loss.AddMinutes(15)) is not {Busy:false,Percent:null})throw new Exception("Grace boundary or stage changed");
  if(InterruptedTransfer(connection,stage,loss.AddMinutes(2)) is not {Busy:false})throw new Exception("Historical transfer was treated as recently confirmed");
  var lastTransfer=InterruptedTransfer(connection,stage,loss.AddMinutes(15))!;
  var offlineRow=new ComputerRow(new(){Host="offline.invalid"});
  offlineRow.SetConnection("Unreachable","Последний ответ: 12:00");
  offlineRow.SetActivity(lastTransfer.Busy,lastTransfer.Percent,lastTransfer.Text,false,lastTransfer.Interrupted);
  if(offlineRow.Working||offlineRow.ActivityVisibility!=Visibility.Collapsed||!offlineRow.RecentHint.Contains("24%")||!offlineRow.RecentHint.Contains("последн",StringComparison.OrdinalIgnoreCase)||offlineRow.NavigationOutcomeHint!=lastTransfer.Text)
   throw new Exception("Historical transfer is missing from offline navigation");
  connection.Observe38(true,"",loss.AddMinutes(16),loss.AddMinutes(16));
  if(InterruptedTransfer(connection,stage,loss.AddMinutes(17))!=null)throw new Exception("Reachable stationary installer treated as disconnected");
  var steady=new TargetRecord{Host="stationary-transfer.invalid",State=stage,OutputReceivedUtc58=DateTimeOffset.UtcNow.ToString("o")};
  if(!StatusReceiptFresh(steady))throw new Exception("A fresh reading of one hour at 24% lost the current stage");
  var old=new RebootView40(true,true,now.ToString("o"),new[]{"CBS"},"");
  if(ExpireUnavailableProof(old,now.AddHours(24).AddTicks(-1)).Required!=true||ExpireUnavailableProof(old,now.AddHours(24)) is not {Required:null,Fresh:false} expired||expired.Sources.Length!=1)throw new Exception("Reboot evidence expiry");
  var row=new ComputerRow(new(){AdDisabled=true,OS="Windows Server"});row.SetConnection("Connected","fixture");row.SetNeeded37(6,true,"fixture");row.SetIdentityConflict58(true);
  if(row.DisplayOutcome51!="AdDisabled"||row.DeviceKind38!="Server"||row.OperationalVisibility!=Visibility.Collapsed||row.NeededVisibility37!=Visibility.Collapsed||row.IdentityVisibility58!=Visibility.Collapsed||!Equals(row.NameBrush,row.DeviceBrush39)||!Equals(row.NameBrush,row.OutcomeBrush))throw new Exception("Disabled AD navigation appearance");
  if(!App.IsRenderFailure(new Exception("wrapped",new COMException("render",unchecked((int)0x88980406))))||App.IsRenderFailure(new InvalidOperationException("test")))throw new Exception("Render failure classification");
  using(var before=new RebootAdmission()){
   if(!before.Cancel())throw new Exception("Cancellation before reboot admission failed");
   try{before.Enter();throw new Exception("Cancelled reboot entered transport");}catch(OperationCanceledException){}
  }
  using(var sent=new RebootAdmission()){sent.Enter();if(sent.Cancel())throw new Exception("Admitted request was cancelled locally");}
  var freshReport=new WsusReport{NeededCount=6,RequiredComplete=true,LastReportedUtc=now.ToString("o"),LastSyncResult="Succeeded"};
  var staleScan=ClientReadiness41.Evaluate(freshReport,false,true,old with {Required=null},null,false,true,0,now.AddDays(-7).ToString("o"),"",now,24);
  if(staleScan.Kind!="Needed")throw new Exception("Old scan overrode fresh server-only count");
  VerifyRecentOrder057();
  AwaitUi39(VerifySurvey057());
  AwaitUi39(VerifyLateIdentityReport58());
  VerifyStopQueuedIdentityRepair58();
  var group=Enumerable.Range(0,5).Select(i=>new ClientIdentity58{Machine=Guid.NewGuid().ToString(),SusClientId="11111111-2222-3333-4444-555555555555",Server="http://example.invalid",UseWUServer=1,Name="test-"+i,At=now.ToString("o")}).ToList();
  group.Add(group[0]);if(!IdentityPolicy58.Confirmed(group,group[0],now)||IdentityPolicy58.Participants(group,group[0],now).Count!=5)throw new Exception("WSUS identity group or alias");
  var alias=Store.Clone(group[0]);alias.Server="http://alias.invalid";alias.VerifiedSource=group[0].Server;
  if(alias.Key==group[0].Key)throw new Exception("Unverified WSUS alias combined distinct sources");
  alias.ServerId=Guid.NewGuid().ToString();
  if(alias.Key!=group[0].Key)throw new Exception("Verified alias of the same WSUS server was split");
  var ambiguous=Store.Clone(group[0]);ambiguous.Name="different-fqdn";group.Add(ambiguous);
  if(IdentityPolicy58.Participants(group,group[0],now).Count!=4)throw new Exception("Ambiguous hardware ID admitted to repair");
  group[0].InstallationId=Guid.NewGuid().ToString();
  ambiguous.InstallationId=Guid.NewGuid().ToString();
  if(IdentityPolicy58.Participants(group,group[0],now).Count!=6)throw new Exception("Shared hardware UUID hid independently verified Windows installations");
  var original=Store.Clone(ambiguous);
  ambiguous.InstallationId=group[0].InstallationId;
  if(IdentityPolicy58.SameApprovedDevice(original,ambiguous,now)||IdentityPolicy58.Participants(group,group[0],now).Count!=4)throw new Exception("Duplicated or changed Windows installation ID was accepted");
  group[0].DirectoryId=Guid.NewGuid().ToString();group[0].AdapterMac="001122334455";
  ambiguous.DirectoryId=Guid.NewGuid().ToString();ambiguous.AdapterMac="001122334466";
  if(IdentityPolicy58.Participants(group,group[0],now,manual:true).Count!=6||IdentityPolicy58.Participants(group,group[0],now).Count!=4)
   throw new Exception("Different AD and physical adapter identities should distinguish clones only in the manual scope");
  if(IdentityRepairDeviceKey(ambiguous,true)==IdentityRepairDeviceKey(group[0],true))throw new Exception("Manually confirmed clones share a repair record");
  var approved=Store.Clone(ambiguous);
  ambiguous.AdapterMac=group[0].AdapterMac;
  if(IdentityPolicy58.SameApprovedDevice(approved,ambiguous,now)||IdentityPolicy58.Participants(group,group[0],now,manual:true).Count!=4)
   throw new Exception("Changed or duplicated adapter was treated as separate client evidence");
  ambiguous.AdapterMac=approved.AdapterMac;ambiguous.DirectoryId=group[0].DirectoryId;
  if(IdentityPolicy58.Participants(group,group[0],now,manual:true).Count!=4||IdentityPolicy58.SameApprovedDevice(approved,ambiguous,now))
   throw new Exception("Adapter MAC alone was treated as consent for a different AD object");
  if(IdentityPolicy58.Confirmed(group,group[0],now.AddMinutes(10)))throw new Exception("Stale WSUS identity");
 }
 void VerifyStopQueuedIdentityRepair58(){
  var oldQueue=queue.ToArray();
  var id=Guid.NewGuid().ToString("D");
  var key="http://cancel.survey.invalid:8530|"+id;
  RemoteJob Job(string host,string status)=>new(){OutputChannel="WSUS",Targets=new(){new(){Host=host,Status=status}}};
  var first=Job("queued.cancel.survey.invalid","Queued");
  var sending=Job("sending.cancel.survey.invalid","Sending");
  var received=Job("received.cancel.survey.invalid","Submitted");
  var other=Job("other.cancel.survey.invalid","Queued");
  var jobs=new[]{first,sending,received,other};
  var attempts=jobs.Take(3).Select(job=>new IdentityRepairAttempt58{
   Key=key+"|"+Guid.NewGuid().ToString("D"),OldId=id,Host=job.Targets[0].Host,JobId=job.Id,
   At=DateTimeOffset.UtcNow.ToString("o"),Manual=true
  }).ToArray();
  try{
   foreach(var job in jobs)History.Insert(0,job);
   foreach(var attempt in attempts)identityRepairs58.Add(attempt.Key,attempt);
   manualIdentityScopes[key]=attempts.Select(a=>a.Host).ToList();
   foreach(var job in new[]{first,other})queue.Enqueue((job,job.Targets[0]));
   confirmedJobs.Add(first.Id+first.Targets[0].Host);
   if(QueuedIdentityRepairs58(IdentityRepairGroupKey58(first.Targets[0].Host)).Count!=1)
    throw new Exception("Queued group was unavailable after preparation finished");
   StopIdentityRepair58(first.Targets[0].Host);
   var saved=Store.Read("history.json",new List<RemoteJob>()).Single(job=>job.Id==first.Id).Targets[0];
   if(!IdentityRepairNotStarted(saved)||saved.Status!="Cancelled"||queue.Any(q=>q.Job==first)||confirmedJobs.Contains(first.Id+saved.Host)||
      !queue.Any(q=>q.Job==other)||manualIdentityScopes[key].Count!=0||sending.Targets[0].Status!="Sending"||received.Targets[0].Status!="Submitted")
    throw new Exception("Group cancellation did not persist, removed another job, or interrupted client work");
  }finally{
   queue.Clear();foreach(var item in oldQueue)queue.Enqueue(item);
   foreach(var job in jobs)History.Remove(job);
   foreach(var attempt in attempts)identityRepairs58.Remove(attempt.Key);
   manualIdentityScopes.Remove(key);confirmedJobs.Remove(first.Id+first.Targets[0].Host);
   Save();Store.Write("identity-repairs58.json",identityRepairs58);Store.Write("identity-scope-approvals.json",manualIdentityScopes);
  }
 }
 async Task VerifySurvey057(){
  var before=survey;bool enabled=AutoServiceEnabled;var oldWindow=refreshSurvey;var jobCount=History.Count;
  var rows=Enumerable.Range(0,5).Select(i=>new ComputerRow(new(){Name="clone-"+i,Host="clone-"+i+".survey.invalid",OU="OU=Lab"+i})).ToList();
  var id=Guid.NewGuid().ToString();string key="http://wsus.survey.invalid:8530|"+id;
  var reports=rows.Select((r,i)=>new ClientIdentity58{Host=r.Host,Name=r.Host,Machine=Guid.NewGuid().ToString(),SusClientId=id,Server="http://wsus.survey.invalid:8530",UseWUServer=1,At=DateTimeOffset.UtcNow.ToString("o")}).ToList();
  var reads=new List<string>();
  var delayed=new TaskCompletionSource<ClientIdentity58>(TaskCreationOptions.RunContinuationsAsynchronously);
  Task<ClientIdentity58> Client(TargetRecord t,CancellationToken token){reads.Add(t.Host);return t.Host==rows[0].Host?delayed.Task:Task.FromResult(reports.Single(r=>r.Host==t.Host));}
  Task<IdentityServerReply58> Server(WsusSettings _,string expected,CancellationToken token)=>Task.FromResult(new IdentityServerReply58{Id=expected,Name=rows[1].Host});
  try{
   AutoServiceEnabled=true;refreshSurvey=null;
   foreach(var row in rows)Computers.Add(row);
   foreach(var previous in reports.Skip(2))identities58[previous.Host]=Store.Clone(previous);
   var run=RunIdentitySurvey(rows[0],false,false,Client,Server);
   await RunIdentitySurvey(rows[0],false,false,Client,Server);
   if(reads.Count!=1)throw new Exception("Repeated identity click did not join");
   delayed.SetResult(reports[0]);await run;
   if(survey.Results.Count!=5||survey.Hosts.Count!=5||reads.Distinct().Count()!=5||reads.Count!=5||History.Count!=jobCount||!manualIdentityScopes.TryGetValue(key,out var allowed)||allowed.Count!=0)throw new Exception("Scoped WSUS identity survey lost candidates or authorized a write");
   if(!IdentityPolicy58.Confirmed(identities58.Values,reports[0],DateTimeOffset.UtcNow))throw new Exception("Five fresh identities not confirmed");
   var summary=DescribeSurveyResult(rows[0],reports,0,false);
   if(!reports.All(r=>summary.Contains(r.Name,StringComparison.OrdinalIgnoreCase))||!DescribeSurveyResult(rows[0],Array.Empty<ClientIdentity58>(),0,false).Contains("переименование"))throw new Exception("Identity summary lost confirmed members or competing server name");
   var dialog=IdentityWindow58(rows[0]);
   var repairButton=((System.Windows.Controls.DockPanel)dialog.Content).Children.OfType<System.Windows.Controls.Button>()
    .FirstOrDefault(b=>Equals(b.Content,"Сбросить SusClientId · 5 ПК"));
   dialog.Close();
   if(repairButton?.IsEnabled!=true)throw new Exception("Verified WSUS group did not expose the bulk reset action");
   var repairKey=key+"|"+reports[0].Machine;
   var established=new IdentityRepairAttempt58{Key=repairKey,Host=reports[0].Host,OldId=id,JobId="lab-proof"};
   try{
    manualIdentityScopes[key]=reports.Take(4).Select(MemberIdentity).ToList();
    identityRepairs58[repairKey]=established;
    foreach(var repaired in reports.Take(4)){var after=Store.Clone(repaired);after.SusClientId=Guid.NewGuid().ToString();identities58[repaired.Host]=after;}
    if(RepairAnchor58(rows[0].Host)?.Host!=rows[4].Host||RepairCandidates58(reports[4],false).Count!=0||RepairCandidates58(reports[4],true).Count!=1)throw new Exception("Returning clone was lost or silently authorized");
    var replacement=Store.Clone(reports[4]);replacement.SusClientId=identities58[reports[0].Host].SusClientId;
    if(IdentityPolicy58.IndependentNewId(identities58.Values,replacement,DateTimeOffset.UtcNow))throw new Exception("Another member already uses the replacement ID");
   }finally{identityRepairs58.Remove(repairKey);}
   var checkpoint=Store.Read("identity-survey.json",new IdentitySurvey());
   if(checkpoint.Owner!=rows[0].Host||checkpoint.Results.Count!=5||checkpoint.ServerName!=rows[1].Host)throw new Exception("Survey checkpoint not restored");
  }finally{
   AutoServiceEnabled=enabled;refreshSurvey=oldWindow;survey=before;
   foreach(var row in rows){Computers.Remove(row);identities58.Remove(row.Host);clientConnections.Remove(row.Host);liveConnections.Remove(row.Host);}
   manualIdentityScopes.Remove(key);compromisedIds58.Remove(key);
   Store.Write("client-identities58.json",identities58);Store.Write("identity-survey.json",survey);Store.Write("identity-scope-approvals.json",manualIdentityScopes);Store.Write("compromised-ids58.json",compromisedIds58.ToList());Store.Write("client-connections.json",clientConnections);
  }
 }
 async Task VerifyLateIdentityReport58(){
  var before=survey;var oldSnapshot=serverSnapshot58;var previousWsus=activeWsus;
  var now=DateTimeOffset.UtcNow;
  string ago=now.AddHours(-15).ToString("o"),late=now.AddHours(-3).ToString("o"),early=now.AddHours(-16).ToString("o");
  const string wsus="reports.survey.invalid";
  string shared=Guid.NewGuid().ToString(),prefix="http://"+wsus+":8530|"+shared+"|";
  var rows=Enumerable.Range(0,3).Select(i=>new ComputerRow(new(){Host=$"returning-{i}.survey.invalid"})).ToArray();
  var readings=rows.Select(r=>new ClientIdentity58{Host=r.Host,Name=r.Host,Machine=Guid.NewGuid().ToString(),SusClientId=Guid.NewGuid().ToString(),
   Server="http://"+wsus+":8530",UseWUServer=1,At=now.ToString("o")}).ToArray();
  var failed=new RemoteJob{Targets=new(){new(){Host=rows[0].Host,Status="Failed",State=new(){Status="Failed",Step=1,Ended=ago,Error="0x80240439"}}}};
  var attempts=readings.Select((r,i)=>new IdentityRepairAttempt58{Key=prefix+r.Machine,Host=r.Host,OldId=shared,
   JobId=i==2?"":failed.Id,At=ago,StartedUtc=i==2?"":ago,DeadlineUtc=now.AddHours(-14).ToString("o"),Phase="Старая ошибка"}).ToArray();
  var reads=new List<string>();bool stillOld=true;
  Task<ClientIdentity58> Client(TargetRecord t,CancellationToken _)=>Task.FromResult(Store.Clone(readings.Single(r=>r.Host==t.Host)));
  Task<IdentityServerReply58> Server(WsusSettings _,string id,CancellationToken token){
   reads.Add(id);var r=readings.Single(r=>r.SusClientId==id);
   return Task.FromResult(new IdentityServerReply58{Id=id,Name=r.Name,Groups=new(){"All Computers"},ReportedUtc=stillOld&&r==readings[1]?early:late});
  }
  try{
   activeWsus=new(){Host=wsus};
   History.Add(failed);
   foreach(var row in rows)Computers.Add(row);
   foreach(var attempt in attempts)identityRepairs58[attempt.Key]=attempt;
   await RunIdentitySurvey(rows[0],false,readClient:Client,readServer:Server);
   if(reads.Count!=3||reads.Distinct().Count()!=3||attempts[0].Phase!="Подтверждено"||attempts[2].Phase!="Подтверждено"||
      !IdentityConflict58(rows[1].Host)||attempts[1].Phase.Contains("ошибкой")||failed.Targets[0].State?.Error!="0x80240439")
    throw new Exception("A normal identity survey lost a late registration, duplicated a read, or hid an unconfirmed/outdated report");
   if(IdentityConflict58(rows[0].Host)||IdentityConflict58(rows[2].Host)||attempts[2].StartedUtc!=ago)
    throw new Exception("Late registration warnings survived or changed the legacy evidence boundary");
   stillOld=false;reads.Clear();
   await ConfirmRegistrationFromReport157(rows[1].Host,rows[1].Host,late,CancellationToken.None,Server);
   if(reads.Count!=1||IdentityConflict58(rows[1].Host)||attempts[1].Phase!="Подтверждено")
    throw new Exception("A fresh WSUS report did not clear a late registration without rereading completed registrations");
   var recovery=new IdentityRepairAttempt58{JobId=failed.Id,DeadlineUtc=now.AddMinutes(-1).ToString("o")};
   var reset=failed.Targets[0];
   reset.State.Error="После сброса ID управляемый поиск не завершён: 0x80240439";
   if(!RegistrationNeedsSearch157(recovery,reset,now))throw new Exception("Post-reset search failure lost its recovery window");
   reset.Status="Running";
   if(RegistrationNeedsSearch157(recovery,reset,now))throw new Exception("Recovery allowed parallel WUA searches");
   reset.Status="Failed";recovery.DeadlineUtc=now.AddMinutes(-11).ToString("o");
   if(RegistrationNeedsSearch157(recovery,reset,now))throw new Exception("Recovery resumed after its observation window expired");
   recovery.DeadlineUtc=now.AddMinutes(-1).ToString("o");recovery.ReportSearchJobId157="issued";
   if(RegistrationNeedsSearch157(recovery,reset,now))throw new Exception("Recovery resubmitted an issued search");
   var search=BuildRegistrationSearch157(readings[0],20,true);
   if(search.AutoInstall54||search.AutoReboot||search.UpdateSource54!="WSUS"||search.Steps.Single().Kind!="UpdateScan"||
      search.ExpectedRegistrationId157!=Guid.Parse(readings[0].SusClientId))
    throw new Exception("Registration recovery did not bind the scan-only job to the new ID");
   var old=new WsusServerRecord58{Id=shared,Name=rows[0].Host,Summary=new(){LastReportedUtc=early}};
   serverSnapshot58=new(){Server=OverviewServer+"|http",Records=new(){old,new(){Id=readings[0].SusClientId,Name=rows[0].Host,Summary=new(){LastReportedUtc=late}}}};
   if(DuplicateRecords58(rows[0].Host))throw new Exception("A historical WSUS row kept the warning after exact verification");
   old.Summary!.LastReportedUtc=now.ToString("o");
   if(!DuplicateRecords58(rows[0].Host))throw new Exception("A renewed report on the retired ID was ignored");
  }finally{
   History.Remove(failed);serverSnapshot58=oldSnapshot;survey=before;activeWsus=previousWsus;
   foreach(var row in rows){Computers.Remove(row);identities58.Remove(row.Host);clientConnections.Remove(row.Host);liveConnections.Remove(row.Host);}
   foreach(var attempt in attempts){identityRepairs58.Remove(attempt.Key);manualIdentityScopes.Remove(readings.Single(r=>r.Host==attempt.Host).Key);}
   Store.Write("identity-repairs58.json",identityRepairs58);Store.Write("client-identities58.json",identities58);
   Store.Write("identity-survey.json",survey);Store.Write("identity-scope-approvals.json",manualIdentityScopes);Store.Write("client-connections.json",clientConnections);
  }
 }
 void VerifyRecentOrder057(){
  var saved=recentHosts.ToList();var pins=workHosts.ToList();int limit=recentLimit;int color=Theme.Current;bool expanded=RecentGroup.IsExpanded;
  var rows=Enumerable.Range(0,8).Select(i=>new ComputerRow(new(){Name="Lab-"+i,Host="recent057-"+i+".invalid",OS=i==4?"Windows Server":"Windows",AdDisabled=i==3||i==4})).ToList();
  foreach(var item in rows)Computers.Add(item);
  var ready=rows[1];var now=DateTimeOffset.UtcNow;
  var job=new RemoteJob{OutputChannel="WSUS",Steps=new(){new(){Kind="UpdateScan"}},Targets=new(){new(){Name=ready.Name,Host=ready.Host,Status="Completed",State=new(){Status="Completed",Started=now.AddMinutes(-3).ToString("o"),Ended=now.ToString("o"),UpdatesRemaining=0,ReportRequested=true,Results=new(){new(){Kind="UpdateScan",ExitCode=0,Ended=now.AddMinutes(-2).ToString("o")}}}}}};
  try{
   recentLimit=5;recentHosts.Clear();workHosts.Clear();
   rows[0].SetOutcome("Error","fixture");rows[0].SetConnection("Unreachable","fixture");rows[1].SetOutcome("Success","fixture");
   rows[4].SetConnection("Connected","fixture");rows[4].SetNeeded37(6,true,"fixture");
   PromoteRecent(new[]{rows[0].Host},false);PromoteRecent(rows.Skip(1).Take(5).Select(r=>r.Host),false);
   if(RecentComputers.Contains(rows[0])||RecentComputers.Count(r=>rows.Contains(r))!=5||!rows[1].StartsReady)throw new Exception("Bulk rotation or shared ready limit");
   workHosts.Add(rows[0].Host);
   foreach(var r in rows.Skip(6)){preparing60[PreparationKey60(r.Host,"WSUS")]=("WSUS","Подготовка",DateTimeOffset.UtcNow);PromoteRecent(new[]{r.Host},true);}
   if(RecentComputers[0]!=rows[7]||RecentComputers[1]!=rows[6]||!RecentComputers.Contains(rows[0])||RecentComputers.Distinct().Count()!=RecentComputers.Count)throw new Exception("Preparation order or pin lost");
   History.Insert(0,job);liveReports.Add(ready.Host);
   reportCache[ready.Host]=new(){Found=true,Server=OverviewServer,ReceivedUtc=now.ToString("o"),Report=new(){NeededCount=0,RequiredComplete=true,LastReportedUtc=now.ToString("o"),LastSyncUtc=now.ToString("o"),LastSyncResult="Succeeded"}};
   rebootSnapshots[ready.Host]=new(){Required=false,CollectedUtc=now.ToString("o")};
   workHosts.Clear();recentHosts.Clear();recentHosts.AddRange(new[]{rows[7].Host,rows[6].Host,rows[3].Host,rows[4].Host,ready.Host});
   Tree();RefreshOutcomes();RefreshRecent();RecentList.ScrollIntoView(rows[7]);
   foreach(int theme in new[]{0,1,2}){
    Theme.Apply(theme,false);RefreshOutcomes();RefreshRecent();UpdateLayout();
    if(!ready.StartsReady||RecentComputers.Last()!=ready||RecentComputers.Count(x=>x.StartsReady)!=1)throw new Exception("Ready divider missing from rendered list");
    foreach(var disabled in rows.Where(r=>r.Target.AdDisabled)){
     var glyph=Visual33<StatusGlyph>(RecentList).FirstOrDefault(g=>g.DataContext==disabled&&g.Kind=="AdDisabled"&&g.IsVisible);
     if(glyph==null||System.Windows.Automation.Peers.UIElementAutomationPeer.CreatePeerForElement(glyph)?.GetName()!="Учётная запись отключена в AD")throw new Exception("AD mark missing from the visible row or the accessibility tree");
    }
    foreach(var size in new[]{(1000d,800d),(1920d,1080d)})
     foreach(double dpi in new[]{96d,120d,144d})CaptureContent38($"priority57-navigation-{theme}-{size.Item1}-{dpi}",size.Item1,size.Item2,dpi:dpi);
   }
  }finally{
   History.Remove(job);liveReports.Remove(ready.Host);reportCache.Remove(ready.Host);rebootSnapshots.Remove(ready.Host);readyProofs43.Remove(ready.Host);
   foreach(var r in rows){preparing60.Remove(PreparationKey60(r.Host,"WSUS"));Computers.Remove(r);}
   recentHosts.Clear();recentHosts.AddRange(saved);workHosts.Clear();workHosts.AddRange(pins);recentLimit=limit;Store.Write("recent-computers.json",recentHosts);RecentGroup.IsExpanded=expanded;Theme.Apply(color,false);Tree();RefreshRecent();
  }
 }
}
