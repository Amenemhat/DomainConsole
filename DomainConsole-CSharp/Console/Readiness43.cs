using System.Windows;
using DomainConsole.Shared;
namespace DomainConsole;
public sealed class ReadyProof43 {public string Key{get;set;}="";public string Job{get;set;}="";public string Boot{get;set;}="";public string At{get;set;}="";public string Report{get;set;}="";public string Scan{get;set;}="";public string Reboot{get;set;}="";}
public partial class MainWindow {
 readonly Dictionary<string,ReadyProof43> readyProofs43=new(Store.Read("ready-proofs43.json",new Dictionary<string,ReadyProof43>()),StringComparer.OrdinalIgnoreCase);
 readonly Capacity234 pollQueue43=Capacity234.For("results");
 readonly Capacity234 manualPollQueue56=Capacity234.For("manualResults");
 readonly HashSet<string> scheduledPoll46=new(StringComparer.OrdinalIgnoreCase);
 bool ManualJob56(string id)=>History.Any(j=>j.Id==id&&(j.Manual56||j.OutputChannel=="Commands"&&!j.AutomaticChild31));
 Task PollRows43(){
  var generation=PollingControl43.Token;
  foreach(var row in ActivePollRows().Where(r=>!Returning062(r.Host)).Where(r=>!Held259(r.Host)||!commandStops195.ContainsKey(StopKey195(r.JobId,r.Host))&&ManualJob56(r.JobId)).Where(r=>!TransportBudget41.Paused||ManualJob56(r.JobId)).Where(JobPollDue42).Where(r=>ReadDue34(ResultKey069(r))).OrderByDescending(IsCurrent).ToList()){
   string key=row.JobId+"|"+row.Host;if(!scheduledPoll46.Add(key))continue;
   _=PollOne46(row,key,ManualJob56(row.JobId)?CancellationToken.None:generation);
  }
  return Task.CompletedTask;
 }
 async Task PollOne46(ComputerRow row,string key,CancellationToken generation){
  var epoch=epoch259.GetValueOrDefault(row.Host);
  var lane56=ManualJob56(row.JobId)?manualPollQueue56:pollQueue43;bool entered=false;try{generation.ThrowIfCancellationRequested();if(await SubstituteLink069(row))return;await lane56.WaitAsync(generation);entered=true;
   if(TransportBudget41.Paused&&!ManualJob56(row.JobId))return;await Task.Yield();
   if(epoch==epoch259.GetValueOrDefault(row.Host)&&(!TransportBudget41.Paused||ManualJob56(row.JobId)))await Poll(row);
  }catch(OperationCanceledException) when(generation.IsCancellationRequested){}
  catch(Exception ex){ReadFailed34(row.Host,"результат задания",ex,row.JobId);}
  finally{if(entered)lane56.Release();scheduledPoll46.Remove(key);}
 }

 void PollActivity43(string key,string label){if(closing)return;bool manual56=PollingControl43.IsManual56;var generation48=PollingControl43.Token;Dispatcher.BeginInvoke(()=>{if(closing||generation48.IsCancellationRequested)return;foreach(var row in Computers)if(TransportBudget41.Key(ConnectionStore.Capture(row.Target))==key)row.SetService43(TransportBudget41.Paused&&!manual56?"":label);});}
 ClientAssessment41 PreserveReady43(ComputerRow row,ClientAssessment41 assessment,bool active,RemoteState? state,CachedWsusReport? cache,RebootView40 reboot,string scan){
  string key=Identity40.EndpointKey(ConnectionStore.Capture(row.Target))+"|"+OverviewServer+"|ssl="+(activeWsus.Ssl)+"|"+row.Target.DirectoryId;
  string job=HostJobs39(row.Host).FirstOrDefault(x=>IsWsusJob(x.Job)&&CurrentIdentity(x.Target)).Job?.Id??"";
  string boot=rebootSnapshots.GetValueOrDefault(row.Host)?.BootUtc??"";
  if(assessment.Kind=="Success"){
   var proof=new ReadyProof43{Key=key,Job=job,Boot=boot,At=DateTimeOffset.UtcNow.ToString("o"),Report=cache?.Report.LastReportedUtc??"",Scan=scan,Reboot=reboot.Stamp};
   if(!readyProofs43.TryGetValue(row.Host,out var previous)||previous.Key!=key||previous.Job!=job||previous.Report!=proof.Report||previous.Scan!=scan||previous.Reboot!=proof.Reboot){readyProofs43[row.Host]=proof;Store.Write("ready-proofs43.json",readyProofs43);}
   return assessment;
  }
  if(!readyProofs43.TryGetValue(row.Host,out var saved))return assessment;
  bool contradiction=reboot.Expired&&reboot.PreviouslyRequired||InstallerChanged53(row,saved.Reboot)||active||row.Target.AdDisabled||!SavedEvidence55.Matches(saved.Key,ConnectionStore.Capture(row.Target),"|"+OverviewServer+"|ssl="+(activeWsus.Ssl)+"|"+row.Target.DirectoryId)||saved.Job!=job||(boot.Length>0&&saved.Boot!=boot)||assessment.Kind is "Error" or "SyncError" or "Reboot" or "Needed" or "Discrepancy" or "ReportPending" or "NoWsus" or "Working"||reboot.Required==true||cache?.Found==false||cache?.Report.NeededCount>0||cache?.Report.FailedCount>0||cache?.Report.ApprovedUnknownCount>0||cache?.Report.LastSyncResult is "Failed" or "FailedWithErrors";
  // Keep the historical proof through transient reads and active work.
  // The contradiction still takes precedence; it never paints a current failure green.
  // A historical full check cannot replace a newer server observation.
  if(contradiction||assessment.Kind=="WsusHealthy"&&cache?.Report.LastReportedUtc!=saved.Report)return assessment;
  return new("Success","Последняя полная проверка успешна","Последняя полная проверка: "+Display36.Date(saved.At)+"\nПерезагрузка не требовалась · отчёт WSUS подтверждён: "+Display36.Date(saved.Report)+"\nСледующая проверка — по расписанию или вручную");
 }
}

