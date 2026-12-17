using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Input;
using DomainConsole.Shared;
namespace DomainConsole;
public partial class MainWindow {
 void VerifyRelease25(){
  File.WriteAllText(Path.Combine(Path.GetTempPath(),"manual-reboot59.ps1"),RemoteService.ManualRebootScript59,new UTF8Encoding(true));
  File.WriteAllText(Path.Combine(Path.GetTempPath(),"identity-server58.ps1"),RemoteService.IdentityServerScript58,new UTF8Encoding(true));
  File.WriteAllText(Path.Combine(Path.GetTempPath(),"wsus-snapshot58.ps1"),RemoteService.SnapshotScript58,new UTF8Encoding(true));
  File.WriteAllText(Path.Combine(Path.GetTempPath(),"wsus-details58.ps1"),RemoteService.DetailsScript58,new UTF8Encoding(true));
  File.WriteAllText(Path.Combine(Path.GetTempPath(),"wsus-effective-updates210.ps1"),RemoteService.EffectiveUpdatesScript210,new UTF8Encoding(true));
  File.WriteAllText(Path.Combine(Path.GetTempPath(),"identity-repair58.ps1"),RemoteService.IdentityRepairScript58(new(){Name="fixture.invalid",Machine="11111111-1111-1111-1111-111111111111",SusClientId="22222222-2222-2222-2222-222222222222",Server="http://wsus.invalid:8530"}),new UTF8Encoding(true));

  var row=Computers.Last();var savedCache=reportCache.GetValueOrDefault(row.Host);var savedReportText=serverReports.GetValueOrDefault(row.Host);var savedSeverity=reportSeverity.GetValueOrDefault(row.Host);var savedConnection=clientConnections.GetValueOrDefault(row.Host);bool wasLive=liveReports.Contains(row.Host);var originalSelected=Computers.Select(r=>r.Selected).ToList();var originalRecentAnchor=recentAnchor;var originalTreeAnchor=treeAnchor;RemoteJob? evidenceJob=null;var savedPlan41=maintenancePlans.GetValueOrDefault(row.Host);var savedRecovery41=reportRecoveries.GetValueOrDefault(row.Host);var savedActivity41=backgroundUpdates.GetValueOrDefault(row.Host);var savedJobs41=History.ToList();
  try {
   clientConnections.Remove(row.Host);overviewErrors.Remove(row.Host);maintenancePlans.Remove(row.Host);reportRecoveries.Remove(row.Host);backgroundUpdates.Remove(row.Host);foreach(var existing41 in History.Where(j=>j.Targets.Any(t=>t.Host.Equals(row.Host,StringComparison.OrdinalIgnoreCase))).ToList())History.Remove(existing41);
   var report=new WsusReport{NeededCount=0,RequiredComplete=true,FullDomainName=row.Host,LastReportedUtc=DateTimeOffset.UtcNow.ToString("o"),LastSyncResult="Succeeded"};reportCache[row.Host]=new(){Report=report,Server=OverviewServer,ReceivedUtc=DateTimeOffset.UtcNow.ToString("o")};liveReports.Remove(row.Host);
   if(OverviewStatus(row).Kind!="WsusHealthy")throw new Exception("A still-fresh restored WSUS report lost its server-only status");liveReports.Add(row.Host);
   if(OverviewStatus(row).Kind!="WsusHealthy"||NeedsRebootRead53(row)||readyProofs43.ContainsKey(row.Host))throw new Exception("A healthy WSUS report should avoid a client probe without proving local readiness");
   report.LastSyncResult="Unknown";if(report.Severity("")!="Unknown")throw new Exception("Unknown sync result falsely marked failed");report.LastSyncResult="Succeeded";
   ApplyOverviewReply53(row,new(){Found=false},OverviewServer,false);
   if(OverviewStatus(row).Kind!="NoWsus"||!ReferenceEquals(reportCache[row.Host].Report,report))throw new Exception("A confirmed missing WSUS record was hidden by the previous normal report");
   ApplyOverviewReply53(row,new(){Found=true,Report=report},OverviewServer,false);
   if(OverviewStatus(row).Kind!="WsusHealthy")throw new Exception("A new report did not resolve a prior missing WSUS record");
   report.LastReportedUtc=DateTimeOffset.UtcNow.AddDays(-2).ToString("o");if(OverviewStatus(row).Kind!="Stale")throw new Exception("Old success incorrectly requests intervention");
   report.FailedCount=1;liveReports.Remove(row.Host);if(OverviewStatus(row).Kind!="Error")throw new Exception("Old known failure hidden by freshness");report.FailedCount=0;report.InstalledPendingRebootCount=1;if(OverviewStatus(row).Kind is not ("Warning" or "Stale")||RebootViewFor40(row).Fresh)throw new Exception("Old server-only reboot request treated as current confirmation");report.InstalledPendingRebootCount=0;
   overviewErrors[row.Host]="Server timeout";if(OverviewStatus(row).Kind!="Stale")throw new Exception("Failed WSUS read replaced saved health");overviewErrors.Remove(row.Host);
   reportCache[row.Host].Found=false;
   if(OverviewStatus(row).Kind!="Stale")throw new Exception("Saved missing identity presented as current absence");
   overviewErrors[row.Host]="Server timeout";if(OverviewStatus(row).Kind!="Warning")throw new Exception("Failed read presented as confirmed absence");overviewErrors.Remove(row.Host);
   ApplyOverviewReply53(row,new(){Found=false},OverviewServer,false);if(OverviewStatus(row).Kind!="NoWsus")throw new Exception("Fresh missing WSUS identity not distinguished");
   clientConnections[row.Host]=new(){Error="Access is denied",LastAttempt=DateTimeOffset.UtcNow};if(LinkKind(row.Host)!="Access"||!StatusTags(row).Contains("NoWsus"))throw new Exception("Access denied confused with offline or server absence");
   clientConnections[row.Host].Error="WinRM timeout";clientConnections[row.Host].Lost38=true;if(LinkKind(row.Host)!="Unreachable")throw new Exception("Unreachable has no dedicated state");clientConnections.Remove(row.Host);
   reportCache[row.Host].Found=true;
   evidenceJob=new(){OutputChannel="WSUS",Targets=new(){new(){Host=row.Host,Name=row.Name,Status="Failed",State=new(){Status="Failed",Ended=DateTimeOffset.UtcNow.ToString("o")}}}};History.Insert(0,evidenceJob);
   if(OverviewStatus(row).Kind!="Error")throw new Exception("Fresh query of old server report hides newer task failure");History.Remove(evidenceJob);
   reportCache[row.Host].Found=false;evidenceJob=new(){Name="Перезагрузка текущего компьютера",IndependentControl=true,OutputChannel="Commands",Targets=new(){new(){Host=row.Host,Name=row.Name,Status="Queued"}}};History.Insert(0,evidenceJob);
   if(OverviewStatus(row).Kind!="Reboot"||!StatusTags(row).Contains("Reboot"))throw new Exception("Scheduled reboot missing outside WSUS jobs");History.Remove(evidenceJob);evidenceJob=null;
   if(AccessError("Сервер недоступен"))throw new Exception("Network failure mistaken for access denied");
   var rebootCode=HeaderRebootCode(60,"Сохраните 'документы'",false);if(!rebootCode.Contains("AddSeconds(60)")||!rebootCode.Contains("reboot-cancel.flag")||!rebootCode.Contains("shutdown.exe /r /t 0")||rebootCode.Contains("/f ")||!rebootCode.Contains("''документы''"))throw new Exception("Reboot forces apps or loses quoted message");
   File.WriteAllText(Path.Combine(Path.GetTempPath(),"header-reboot.ps1"),rebootCode.Replace("{{REBOOT_JOB}}","00000000-0000-0000-0000-000000000025"),new UTF8Encoding(true));
   var visible=Computers.Take(4).ToList();foreach(var item in visible)item.Selected=false;
   MarkRange(visible[0],visible,true,false,false);MarkRange(visible[2],visible,true,true,false);if(!visible.Take(3).All(r=>r.Selected)||visible[3].Selected)throw new Exception("Shift checkbox range invalid");
   MarkRange(visible[1],visible,false,false,false);if(!visible[0].Selected||visible[1].Selected||!visible[2].Selected)throw new Exception("Ctrl toggle cleared other targets");
   MarkRange(visible[3],new(){visible[0],visible[3]},false,true,false);if(!visible[0].Selected||!visible[2].Selected)throw new Exception("Hidden anchor changed hidden range");
   foreach(bool recent in new[]{false,true}){
    foreach(var item in visible)item.Selected=false;
    if(MarkRowFromClick(visible[0],()=>visible,ModifierKeys.None,recent)||visible[0].Selected)throw new Exception("Ordinary row click marked a computer");
    if(!MarkRowFromClick(visible[2],()=>visible,ModifierKeys.Shift,recent)||!visible.Take(3).All(r=>r.Selected)||visible[3].Selected)throw new Exception("Shift row click did not mark the visible range");
    if(!MarkRowFromClick(visible[1],()=>visible,ModifierKeys.Control,recent)||visible[1].Selected||!visible[0].Selected||!visible[2].Selected)throw new Exception("Ctrl row click did not toggle a single target");
   }
   statusFilter.Add("NoWsus");statusFilter.Add("Stale");RefreshStatusCounts();var union=ScopedStatusRows();if(!union.Contains(row)||union.DistinctBy(r=>r.Host,StringComparer.OrdinalIgnoreCase).Count()!=union.Count)throw new Exception("Status union loses clients or duplicates them");
   if(!StatusFilterButton.Content.ToString()!.Contains("ПК:"))throw new Exception("Filter count missing");statusFilter.Clear();RefreshStatusCounts();
   File.WriteAllText(Path.Combine(Path.GetTempPath(),"wsus-overview.ps1"),RemoteService.OverviewScript(new(){Host="wsus.invalid",Port=8530},new(){"alpha.invalid","missing.invalid","alpha.other.invalid","broken.invalid","duplicate.invalid"}),new UTF8Encoding(true));
  }finally{History.Clear();foreach(var savedJob41 in savedJobs41)History.Add(savedJob41);if(savedPlan41!=null)maintenancePlans[row.Host]=savedPlan41;if(savedRecovery41!=null)reportRecoveries[row.Host]=savedRecovery41;if(savedActivity41!=null)backgroundUpdates[row.Host]=savedActivity41;if(evidenceJob!=null)History.Remove(evidenceJob);if(savedCache==null)reportCache.Remove(row.Host);else reportCache[row.Host]=savedCache;if(savedReportText==null)serverReports.Remove(row.Host);else serverReports[row.Host]=savedReportText;if(savedSeverity==null)reportSeverity.Remove(row.Host);else reportSeverity[row.Host]=savedSeverity;if(savedConnection==null)clientConnections.Remove(row.Host);else clientConnections[row.Host]=savedConnection;if(wasLive)liveReports.Add(row.Host);else liveReports.Remove(row.Host);overviewErrors.Remove(row.Host);statusFilter.Clear();for(int i=0;i<Computers.Count;i++)Computers[i].Selected=originalSelected[i];recentAnchor=originalRecentAnchor;treeAnchor=originalTreeAnchor;RefreshOutcomes();UpdateSelectionCount();}
 }
}

