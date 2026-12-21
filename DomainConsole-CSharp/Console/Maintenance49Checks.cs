using DomainConsole.Shared;
namespace DomainConsole;
public partial class MainWindow {
 async Task VerifyMaintenance49(){
  var savedPlans=maintenancePlans.ToList();var savedJobs=History.ToList();var savedQueue=queue.ToList();
  bool auto=AutoServiceEnabled,tick=timer.IsEnabled,paused=TransportBudget41.Paused;timer.Stop();
  var row=new ComputerRow(new(){Host="maintenance49.fixture.invalid",Name="Maintenance fixture"});Computers.Add(row);
  try{
   PollingControl43.Pause();bool endpointBlocked49=false,endpointProgress49=false;
   try{await remote.ProbeEndpoint(new(){Host="paused49.invalid"},_=>endpointProgress49=true);}catch(OperationCanceledException){endpointBlocked49=true;}
   if(!endpointBlocked49||endpointProgress49)throw new Exception("Endpoint setup probe bypassed master OFF");
   PollingControl43.Resume();await VerifyEndpointDiagnostics49();
   PollingControl43.Resume();AutoServiceEnabled=true;
   if(!ForcedServiceActivity49(new(){InstallerBusy=true,CollectedUtc=DateTimeOffset.UtcNow.ToString("o")}).Contains("есть признаки установки")||!ForcedServiceActivity49(null).Contains("не подтверждена"))throw new Exception("Forced-service confirmation hid known/unknown installation activity");
   var candidate=new ServiceProcessCandidate{Pid=99999,CreatedUtc=DateTimeOffset.UtcNow.ToString("o"),Path="fixture",Services=new(){"bits"}};
   if(ForcedServiceSteps36(new[]{candidate,Store.Clone(candidate)}).Count!=1)throw new Exception("Same process was scheduled twice");
   var changed=Store.Clone(candidate);changed.Services.Add("wuauserv");bool rejected=false;
   try{ForcedServiceSteps36(new[]{candidate,changed});}catch(InvalidOperationException){rejected=true;}
   if(!rejected)throw new Exception("Conflicting process snapshots were silently merged");
   await VerifyIndependentPlans234();
   foreach(bool boot230 in new[]{false,true}){
    maintenancePlans.Clear();History.Clear();queue.Clear();
    var target=ConnectionStore.Capture(row.Target);target.Status="Failed";
    target.State=new(){Status="Failed",Ended=DateTimeOffset.UtcNow.AddMinutes(-2).ToString("o"),
     SearchSettled230=true,RebootEvidence=new(){Required=boot230}};
    var job=new RemoteJob{OutputChannel="WSUS",Targets=new(){target},Steps=new(){new(){Kind="UpdateScan"}}};
    History.Add(job);BeginMaintenance(job);
    var result=new PollResult{State=target.State,BootUtc=DateTimeOffset.UtcNow.AddDays(-1).ToString("o")};
    ReconcilePlan44(row.Host,job.Id,result);
    var plan=Store.Clone(maintenancePlans[row.Host]);maintenancePlans[row.Host]=plan;
    Task<RebootSnapshot?> Snapshot230(ComputerRow _)=>Task.FromResult<RebootSnapshot?>(new(){
     BootUtc=boot230?DateTimeOffset.UtcNow.AddMinutes(-1).ToString("o"):result.BootUtc,
     Required=false,CollectedUtc=DateTimeOffset.UtcNow.ToString("o")});
    for(int pass=0;pass<4;pass++){
     plan.Next=default;plan.ReadyAfter=default;
     await AdvanceMaintenance(Snapshot230,_=>Task.FromResult(ReadyFixture231()),false);
     ReconcilePlan44(row.Host,job.Id,result);
    }
    if(queue.Count!=1||queue.Peek().Job.AutoInstall54||queue.Peek().Job.AutoReboot||
       queue.Peek().Job.Steps.Single().Kind!="UpdateScan"||queue.Peek().Job.Id!=plan.RecoveryJob230)
     throw new Exception("Expected exactly one safe control scan after WUA settlement or boot");
   }
   foreach(bool? required in new bool?[]{true,false,null}){
    maintenancePlans.Clear();History.Clear();queue.Clear();
    var target=ConnectionStore.Capture(row.Target);target.Status="Completed";target.State=new(){Status="Completed",Ended=DateTimeOffset.UtcNow.AddHours(-1).ToString("o"),UpdatesRemaining=1};
    var job=new RemoteJob{OutputChannel="WSUS",Targets=new(){target},Steps=new(){new(){Kind="Updates"}}};History.Add(job);BeginMaintenance(job);
    var plan=maintenancePlans[row.Host];plan.Cycles=required==false?3:1;plan.Phase="Ожидается перезагрузка";plan.BootUtc=DateTimeOffset.UtcNow.AddDays(-1).ToString("o");
    var boot=DateTimeOffset.UtcNow.AddMinutes(-10).ToString("o");
    Task<RebootSnapshot?> Snapshot(ComputerRow _)=>Task.FromResult<RebootSnapshot?>(new(){Required=required,BootUtc=boot,CollectedUtc=DateTimeOffset.UtcNow.ToString("o")});
    await AdvanceMaintenance(Snapshot,_=>Task.FromResult(ReadyFixture231()),false);
    if(!plan.SearchAfterBoot49||queue.Count!=0)throw new Exception("New boot bypassed readiness/search checkpoint");
    // Simulate restart with the actual serialized continuation intent.
    plan=Store.Clone(plan);maintenancePlans[row.Host]=plan;plan.ReadyAfter=default;plan.Next=default;
    await AdvanceMaintenance(Snapshot,_=>Task.FromResult(new LiveUpdateActivity{InstallerBusy=true}),false);
    if(queue.Count!=0||!plan.SearchAfterBoot49||plan.Done)throw new Exception("Busy WUA consumed post-boot checkpoint");
    plan.Next=default;await AdvanceMaintenance(Snapshot,_=>Task.FromResult(ReadyFixture231()),false);
    if(queue.Count!=1||queue.Peek().Job.Steps.Single().Kind!="UpdateScan"||plan.SearchAfterBoot49||plan.Cycles!=(required==false?3:1))throw new Exception("Post-boot recovery did not perform one diagnostic search for true/false/unknown flags");
    plan.Next=default;await AdvanceMaintenance(Snapshot,_=>throw new Exception("Duplicate readiness call"),false);
    if(queue.Count!=1)throw new Exception("Post-boot search duplicated");
    if(required==false){
     var checkpoint=Store.Clone(plan);var scan=History.Single(j=>j.Id==plan.JobId);queue.Clear();
     foreach(int remaining in new[]{0,1}){
      plan=Store.Clone(checkpoint);maintenancePlans[row.Host]=plan;plan.Next=default;
      scan.Targets[0].Status="Completed";scan.Targets[0].State=new(){Status="Completed",Ended=DateTimeOffset.UtcNow.ToString("o"),UpdatesRemaining=remaining};
      await AdvanceMaintenance(Snapshot,_=>throw new Exception("Fourth installation readiness should not run"),false);
      if(!plan.Done||queue.Count!=0||(remaining==0?plan.Phase!="Обслуживание завершено":!plan.Detail.Contains("3 цикла")))throw new Exception("Final verification after third installation lost its result or started a fourth attempt");
     }
    }
   }
   maintenancePlans.Clear();History.Clear();queue.Clear();
   var cutoff49=DateTimeOffset.UtcNow;
   var captured49=ConnectionStore.Capture(row.Target);
   var expired49=new MaintenancePlan{
    Host=row.Host,Identity=captured49.ConnectionIdentity,Phase=PostBootReadinessPhase,
    ReadyAfter=cutoff49.AddMinutes(-10),Detail="Проверка готовности не удалась",Install=true,Next=cutoff49.AddHours(1)
   };
   var active49=new RemoteJob{OutputChannel="WSUS",Targets=new(){new(){Host=row.Host,Status="Running"}}};
   expired49.JobId=active49.Id;maintenancePlans[row.Host]=expired49;History.Add(active49);
   ExpirePlans44(cutoff49.AddSeconds(-1));
   ExpirePlans44(cutoff49);
   if(expired49.Done||queue.Count!=0||active49.Targets[0].Status!="Running")
    throw new Exception("Readiness fallback interrupted live work");
   active49.Targets[0].Status="Completed";
   ExpirePlans44(cutoff49.AddSeconds(-1));
   if(queue.Count!=0)throw new Exception("Readiness fallback began before deadline");
   PollingControl43.Pause();
   ExpirePlans44(cutoff49);
   if(queue.Count!=0||expired49.Done)throw new Exception("Readiness fallback bypassed pause");
   PollingControl43.Resume();
   ReconcilePlan44(row.Host,active49.Id,new(){State=new(){Status="Completed"}});
   ExpirePlans44(cutoff49);
   var fallback49=queue.Single().Job;
   if(fallback49.Id!=expired49.PostBootFallbackJobId||fallback49.Steps.Single().Kind!="UpdateScan"||
      fallback49.AutoInstall54||fallback49.AutoReboot||expired49.Phase=="Требуется действие")
    throw new Exception("Expired readiness did not queue a single search-only job");
   var checkpointBeforeQueue49=Store.Clone(expired49);
   checkpointBeforeQueue49.JobId=active49.Id;checkpointBeforeQueue49.NextJobId=fallback49.Id;
   checkpointBeforeQueue49.ReadyAfter=cutoff49.AddMinutes(-10);checkpointBeforeQueue49.Phase=PostBootReadinessPhase;
   maintenancePlans[row.Host]=checkpointBeforeQueue49;
   queue.Clear();RestoreMaintenanceQueues();ExpirePlans44(cutoff49);
   ReconcilePlan44(row.Host,active49.Id,new(){State=new(){Status="Failed"}});
   if(History.Count!=2||queue.Count!=1||checkpointBeforeQueue49.Done)
    throw new Exception("Restart or late readiness response changed the fallback job");
   fallback49.Targets[0].Status="Completed";
   queue.Clear();
   ReconcilePlan44(row.Host,fallback49.Id,new(){State=new(){Status="Completed",HasUpdateSteps=true,UpdatesRemaining=1}});
   ExpirePlans44(cutoff49.AddMinutes(1));
   if(!checkpointBeforeQueue49.Done||checkpointBeforeQueue49.Phase!="Контрольный поиск завершён"||queue.Count!=0)
    throw new Exception("Fallback search incorrectly continued to installation");
   maintenancePlans.Clear();History.Clear();queue.Clear();
   var incompatible49=new RemoteJob{Steps=new(){new(){Kind="Updates"}},Targets=new(){new(){Host=row.Host,Status="Queued"}}};History.Add(incompatible49);
   var checkpoint49=new MaintenancePlan{Host=row.Host,Install=true,SearchAfterBoot49=true,NextJobId=incompatible49.Id};maintenancePlans[row.Host]=checkpoint49;
   QueueMaintenanceJob(checkpoint49,ConnectionStore.Capture(row.Target));
   if(queue.Count!=0||!checkpoint49.Done||!checkpoint49.Detail.Contains("контрольной точке"))throw new Exception("Post-boot checkpoint reused a saved installation instead of a search");
   var savedWatches49=rebootWatches.ToList();var toggle49=AutoServiceToggle.IsChecked;
   try{
    rebootWatches.Clear();rebootWatches[row.Host]=new(){Scan=true,Done=false};rebootWatches[row.Host+".old"]=new(){Scan=true,Done=true};
    AutoServiceToggle.IsChecked=false;AutoService_Changed(AutoServiceToggle,new System.Windows.RoutedEventArgs());
    var persisted49=Store.Read("reboot-watches.json",new Dictionary<string,RebootWatch>());
    if(persisted49.Count!=2||persisted49.Values.Any(w=>w.Scan))throw new Exception("Auto OFF lost reboot cancellation across restart");
   }finally{rebootWatches.Clear();foreach(var w in savedWatches49)rebootWatches[w.Key]=w.Value;Store.Write("reboot-watches.json",rebootWatches);AutoServiceToggle.IsChecked=toggle49;}
   var preservedWatches49=rebootWatches.ToList();
   try{
    foreach(string change in new[]{"disabled","replaced","generation","none"}){
     maintenancePlans.Clear();History.Clear();queue.Clear();AutoServiceEnabled=false;PollingControl43.Resume();
     var watch49=new RebootWatch{Scan=true};rebootWatches[row.Host]=watch49;
     var ready49=new TaskCompletionSource<LiveUpdateActivity>(TaskCreationOptions.RunContinuationsAsynchronously);
     var pending49=ContinueAfterReboot(row.Host,watch49,ConnectionStore.Capture(row.Target),_=>ready49.Task);
     if(change=="disabled")watch49.Scan=false;
     if(change=="replaced")rebootWatches[row.Host]=new(){Scan=true};
     if(change=="generation"){PollingControl43.Pause();PollingControl43.Resume();}
     ready49.SetResult(ReadyFixture231());await pending49;
     if(queue.Count!=(change=="none"?1:0))throw new Exception("Obsolete reboot readiness dispatched follow-up: "+change);
    }
   }finally{rebootWatches.Clear();foreach(var w in preservedWatches49)rebootWatches[w.Key]=w.Value;Store.Write("reboot-watches.json",rebootWatches);}
   foreach(string change in new[]{"auto","endpoint","generation","plan","none"}){
    maintenancePlans.Clear();History.Clear();queue.Clear();AutoServiceEnabled=true;PollingControl43.Resume();ConnectionStore.Profiles.Remove(row.Host);
    var target=ConnectionStore.Capture(row.Target);target.Status="Completed";target.State=new(){Status="Completed",Ended=DateTimeOffset.UtcNow.ToString("o"),UpdatesRemaining=1};
    var job=new RemoteJob{OutputChannel="WSUS",Targets=new(){target}};History.Add(job);BeginMaintenance(job);
    var plan=maintenancePlans[row.Host];var gate=new TaskCompletionSource<LiveUpdateActivity>();bool entered=false;
    var pending=AdvanceMaintenance(_=>Task.FromResult<RebootSnapshot?>(new(){Required=false,BootUtc=DateTimeOffset.UtcNow.AddDays(-1).ToString("o"),CollectedUtc=DateTimeOffset.UtcNow.ToString("o")}),_=>{entered=true;return gate.Task;},false);
    if(!entered)throw new Exception("Maintenance race fixture did not reach readiness");
    if(change=="auto")AutoServiceEnabled=false;
    if(change=="endpoint")ConnectionStore.Profiles[row.Host]=new(){Address="192.0.2.49",AuthMode="Current"};
    if(change=="generation"){PollingControl43.Pause();PollingControl43.Resume();}
    if(change=="plan")maintenancePlans[row.Host]=Store.Clone(plan);
    gate.SetResult(ReadyFixture231());await pending;
    if(queue.Count!=(change=="none"?1:0))throw new Exception("Obsolete maintenance response queued work: "+change);
   }
  }finally{
   ConnectionStore.Profiles.Remove(row.Host);Computers.Remove(row);maintenancePlans.Clear();foreach(var p in savedPlans)maintenancePlans[p.Key]=p.Value;
   History.Clear();foreach(var j in savedJobs)History.Add(j);queue.Clear();foreach(var q in savedQueue)queue.Enqueue(q);
   AutoServiceEnabled=auto;if(paused)PollingControl43.Pause();else PollingControl43.Resume();SaveMaintenance();Save();if(tick)timer.Start();
  }
 }
}
