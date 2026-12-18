using System.IO;
using System.Text;
using System.Text.Json;
using DomainConsole.Shared;
namespace DomainConsole;
public partial class MainWindow {
 void VerifyDevelopment30(){
  var wait=new ReportWait30{Id="report-job",Until=DateTimeOffset.UtcNow.AddMinutes(2),Next=DateTimeOffset.UtcNow};var restoredWait=Store.Clone(wait);if(restoredWait.Id!=wait.Id||restoredWait.Until!=wait.Until)throw new Exception("Pending report receipt was lost on restart");
  const string before="2026-10-16T03:38:46Z",boot="2026-10-17T20:37:36Z",oldAt="2026-10-17T20:19:47Z",now="2026-10-17T21:15:46Z";
  var old=new RebootSnapshot{BootUtc=before,Required=true,CollectedUtc=oldAt};var fresh=new RebootSnapshot{BootUtc=boot,Required=null,CollectedUtc=now,Error="WUA: 0x80070005"};RebootSnapshotPolicy.Merge(old,fresh);if(fresh.PreservedRequired.HasValue||!RebootSnapshotPolicy.NewBoot(old,fresh))throw new Exception("Prior boot reboot evidence survived a new boot");
  if(!RebootSnapshotPolicy.SupersedesPositive(new(){Required=true,CollectedUtc=oldAt},fresh))throw new Exception("Legacy positive timestamp did not confirm a later reboot");
  var same=new RebootSnapshot{BootUtc=before,Required=null,CollectedUtc=now};RebootSnapshotPolicy.Merge(old,same);if(same.PreservedRequired!=true)throw new Exception("Same-boot partial read discarded valid evidence");
  var clear=new RebootSnapshot{BootUtc=before,Required=false,CollectedUtc=now,PreservedRequired=true,PreservedUtc=oldAt};RebootSnapshotPolicy.Merge(old,clear);if(clear.PreservedRequired.HasValue||clear.Required!=false)throw new Exception("Fresh negative probe did not clear cached positive");
  var unknownBoot=new RebootSnapshot{CollectedUtc=now};RebootSnapshotPolicy.Merge(old,unknownBoot);if(unknownBoot.PreservedRequired!=true)throw new Exception("Missing boot discarded positive evidence without proving reboot");
  var awaiting=new RemoteState{Status="AwaitingReboot",Ended=oldAt,RebootRequired=true};ReconcileRebootState(awaiting,fresh);if(awaiting.Status!="RebootObserved"||awaiting.RebootRequired)throw new Exception("New boot retains old AwaitingReboot state");
  awaiting=new(){Status="AwaitingReboot",Ended=oldAt,RebootRequired=true};ReconcileRebootState(awaiting,clear);if(awaiting.Status!="Completed"||awaiting.RebootRequired)throw new Exception("Fresh negative snapshot retains old AwaitingReboot state");
  awaiting=new(){Status="AwaitingReboot",Ended=oldAt,RebootRequired=true};ReconcileRebootState(awaiting,new(){BootUtc=boot,CollectedUtc=now,Required=true});if(awaiting.Status!="AwaitingReboot")throw new Exception("New positive reboot indication was cleared");
  var row=Computers.Last();var proof=rebootSnapshots.GetValueOrDefault(row.Host);var cached=reportCache.GetValueOrDefault(row.Host);var diagnostic=statusDiagnostics.GetValueOrDefault(row.Host);var limitation=statusLimitations.GetValueOrDefault(row.Host);var plan=maintenancePlans.GetValueOrDefault(row.Host);var queueBefore=queue.ToList();var jobsBefore=History.ToList();var returns=new Dictionary<string,string>(observedReturns,StringComparer.OrdinalIgnoreCase);bool disabled=row.Target.AdDisabled;
  try{
   reportCache.Remove(row.Host);rebootSnapshots[row.Host]=new(){BootUtc=boot,Required=null,PreservedRequired=true,PreservedUtc=oldAt,CollectedUtc=now};if(RebootReason(row).Length>0)throw new Exception("Legacy poisoned snapshot is still a current reboot request");
   RecordStatusDiagnostic(row.Host,fresh);RecordStatusDiagnostic(row.Host,fresh);if(statusDiagnostics.Count(d=>d.Key==row.Host)!=1||StatusDiagnosticText(row.Host).Split("WUA: 0x80070005").Length!=2)throw new Exception("Duplicate status error details");statusLimitations[row.Host]=fresh.Error;if(LinkHint(row).Contains("WUA")||LinkHint(row).Contains("80070005"))throw new Exception("WUA diagnostic leaks into network tooltip");RecordStatusDiagnostic(row.Host,new(){CollectedUtc=now});if(!statusDiagnostics[row.Host].Resolved)throw new Exception("Successful probe did not resolve warning");
   if(!DirectoryReader.IsDisabled("4098")||DirectoryReader.IsDisabled("4096")||DirectoryReader.IsDisabled(""))throw new Exception("AD account disable flag incorrect");row.Target.AdDisabled=true;if(OverviewStatus(row).Kind!="AdDisabled"||TargetConfirmation.ResolveTargets(row,new[]{row},true).Count!=0||TargetConfirmation.ResolveTargets(row,new[]{row},false).Count!=1)throw new Exception("AD disabled bulk/manual semantics incorrect");var enabled=new ComputerRow(new(){Host="eligible.invalid"});enabled.Selected=true;var branch=new OuBranchState("test","test",new(){row,enabled});if(branch.Selected!=true)throw new Exception("Disabled member prevents OU checkbox from being fully checked");row.Target.AdDisabled=false;
   var pendingId=Guid.NewGuid().ToString();var p=new MaintenancePlan{Host=row.Host,Install=true,NextJobId=pendingId};maintenancePlans[row.Host]=p;QueueMaintenanceJob(p,new(){Host=row.Host});var first=History.Single(j=>j.Id==pendingId);if(first.AutoReboot||first.Steps.Single().Kind!="Updates"||p.JobId!=pendingId)throw new Exception("Full service missing install or silently enables reboot");
   // Crash window: history committed, plan still points at the pending id. Reuse, do not add/deploy twice.
   p.NextJobId=pendingId;QueueMaintenanceJob(p,new(){Host=row.Host});RestoreMaintenanceQueues();if(p.Cycles!=1||History.Count(j=>j.Id==pendingId)!=1||queue.Count(q=>q.Job.Id==pendingId)!=1)throw new Exception("Restart created duplicate continuation");
   var round=JsonSerializer.Deserialize<MaintenancePlan>(JsonSerializer.Serialize(p,Store.Options),Store.Options)!;if(round.JobId!=pendingId||!round.Install)throw new Exception("Maintenance restart lost authorization/job identity");
   // Exercise the background state machine with read-only probes substituted; no network, installation or reboot.
   var plansBefore=maintenancePlans.ToDictionary(e=>e.Key,e=>e.Value,StringComparer.OrdinalIgnoreCase);var scenarioHistory=History.ToList();var scenarioQueue=queue.ToList();try{
    maintenancePlans.Clear();History.Clear();queue.Clear();var update=new RemoteJob{OutputChannel="WSUS",Steps=new(){new(){Kind="Updates"}}};var machine=ConnectionStore.Capture(row.Target);machine.Status="AwaitingReboot";machine.State=new(){Status="AwaitingReboot",Ended=oldAt,RebootRequired=true,UpdatesRemaining=0};update.Targets.Add(machine);History.Insert(0,update);
    var flow=new MaintenancePlan{Host=row.Host,Identity=machine.ConnectionIdentity,Install=true,JobId=update.Id,Cycles=1,Phase="Ожидается перезагрузка",BootUtc=before};maintenancePlans[row.Host]=flow;
    Task<RebootSnapshot?> Probe(ComputerRow _)=>Task.FromResult<RebootSnapshot?>(new(){BootUtc=boot,CollectedUtc=now,Required=false});
    Task<LiveUpdateActivity> Ready(TargetRecord _)=>Task.FromResult(new LiveUpdateActivity());
    AdvanceMaintenance(Probe,Ready,false).GetAwaiter().GetResult();if(flow.Phase!="После перезагрузки: ожидание готовности")throw new Exception("Confirmed return did not advance scenario");flow.Next=default;flow.ReadyAfter=default;
    AdvanceMaintenance(Probe,Ready,false).GetAwaiter().GetResult();if(flow.JobId==update.Id||History.First(j=>j.Id==flow.JobId).Steps.Single().Kind!="UpdateScan")throw new Exception("Full scenario failed to continue without selected computer");
    var follow=History.First(j=>j.Id==flow.JobId).Targets.Single();follow.Status="Completed";follow.State=new(){Status="Completed",Ended=now,UpdatesRemaining=0};flow.Next=default;
    AdvanceMaintenance(Probe,Ready,false).GetAwaiter().GetResult();if(!flow.Done||flow.Phase!="Обслуживание завершено")throw new Exception("Scenario loops after successful zero-remaining install");
    flow.Done=false;flow.Next=default;follow.Status="Failed";var count=History.Count;AdvanceMaintenance(Probe,Ready,false).GetAwaiter().GetResult();if(!flow.Done||flow.Phase!="Требуется действие"||History.Count!=count)throw new Exception("Failed scenario repeats installation");
   }finally{maintenancePlans.Clear();foreach(var entry in plansBefore)maintenancePlans[entry.Key]=entry.Value;History.Clear();foreach(var j in scenarioHistory)History.Add(j);queue.Clear();foreach(var q in scenarioQueue)queue.Enqueue(q);}
   var actual=DateTimeOffset.UtcNow;
   maintenancePlans.Remove(row.Host);observedReturns.Remove(row.Host);
   var previous=new RebootSnapshot{Required=true,BootUtc=actual.AddHours(-2).ToString("o"),CollectedUtc=actual.AddMinutes(-20).ToString("o")};
   var observed=new RebootSnapshot{Required=false,BootUtc=actual.AddMinutes(-5).ToString("o"),CollectedUtc=actual.ToString("o")};
   ObserveUnplannedReturn(row.Host,previous,observed);
   if(maintenancePlans.GetValueOrDefault(row.Host) is not {ObservedReboot203:true,SearchAfterBoot49:true} scan)
    throw new Exception("A reboot without a console command did not schedule post-boot verification");
   ObserveUnplannedReturn(row.Host,previous,observed);
   if(!ReferenceEquals(maintenancePlans[row.Host],scan))
    throw new Exception("Repeated observation created a second post-boot plan");
   QueueMaintenanceJob(scan,new(){Host=row.Host});
   var scanJob=History.First(j=>j.Id==scan.JobId);
   if(scanJob.Steps.Single().Kind!="UpdateScan"||scanJob.AutoInstall54||scanJob.AutoReboot)
    throw new Exception("Passive reboot observation scheduled an operation other than one control search");
   maintenancePlans.Remove(row.Host);observedReturns.Remove(row.Host);
   ObserveUnplannedReturn(row.Host,new(){Required=true,CollectedUtc=actual.AddMinutes(-2).ToString("o")},observed);
   if(maintenancePlans.GetValueOrDefault(row.Host) is not {RebootFlagsOnly203:true,ObservedReboot203:true})
    throw new Exception("Cleared positive flags without a boot baseline did not schedule an accurately labelled check");
  }finally{row.Target.AdDisabled=disabled;History.Clear();foreach(var j in jobsBefore)History.Add(j);queue.Clear();foreach(var q in queueBefore)queue.Enqueue(q);if(proof==null)rebootSnapshots.Remove(row.Host);else rebootSnapshots[row.Host]=proof;if(cached!=null)reportCache[row.Host]=cached;if(diagnostic==null)statusDiagnostics.Remove(row.Host);else statusDiagnostics[row.Host]=diagnostic;if(limitation==null)statusLimitations.Remove(row.Host);else statusLimitations[row.Host]=limitation;if(plan==null)maintenancePlans.Remove(row.Host);else maintenancePlans[row.Host]=plan;observedReturns.Clear();foreach(var entry in returns)observedReturns[entry.Key]=entry.Value;Save();SaveMaintenance();Store.Write("reboot-snapshots.json",rebootSnapshots);Store.Write("status-diagnostics.json",statusDiagnostics);}
  // Actual PowerShell parsing is exercised by the Windows workflow; cleanup execution uses disposable fixture paths/services.
  File.WriteAllText(Path.Combine(Path.GetTempPath(),"cache-cleanup-30.ps1"),CacheScripts.Build("Download",false,false),new UTF8Encoding(true));
  File.WriteAllText(Path.Combine(Path.GetTempPath(),"reboot-system-30.ps1"),RemoteService.LiveProbeWrapper(RemoteService.RebootStateScript),new UTF8Encoding(true));
 }
}

