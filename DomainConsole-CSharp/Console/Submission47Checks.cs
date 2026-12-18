using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Threading;
using DomainConsole.Shared;
namespace DomainConsole;
public partial class MainWindow {
 async Task VerifySubmission47(){
  var rows=Computers.Take(3).ToList();
  foreach(string kind in new[]{"Updates","UpdateScan"}){
   var native=new CommandStep{Kind=kind};
   if(!RoutineWsus208("WSUS",new[]{native},false)||
      RoutineWsus208("Commands",new[]{native},false)||
      RoutineWsus208("WSUS",new[]{native},true)||
      RoutineWsus208("WSUS",new[]{native,new CommandStep{Kind="CacheCleanup"}},false))
    throw new Exception("Routine WSUS launch used the wrong preparation.");
  }
  var disabled=new ComputerRow(new TargetRecord{Host="disabled-208.invalid",AdDisabled=true});
  if(TargetConfirmation.DirectTargets(null,Array.Empty<ComputerRow>()) is not {Count:0}||
     TargetConfirmation.DirectTargets(rows[0],Array.Empty<ComputerRow>())?.Single()!=rows[0]||
     TargetConfirmation.DirectTargets(rows[0],new[]{rows[1]})?.Single()!=rows[1]||
     TargetConfirmation.DirectTargets(null,new[]{rows[1]})?.Single()!=rows[1]||
     TargetConfirmation.DirectTargets(rows[0],new[]{rows[1],rows[2]})!=null||
     TargetConfirmation.DirectTargets(null,new[]{rows[1],rows[2]})!=null||
     TargetConfirmation.ResolveTargets(rows[0],new[]{rows[1],disabled},true).Single()!=rows[1])
   throw new Exception("Action target scope did not match the focused or marked computers.");
  var oldRow=ComputerGrid.SelectedItem;var oldTab=MainTabs.SelectedItem;
  var text=Editor.Text;int selectionStart=Editor.SelectionStart,selectionLength=Editor.SelectionLength;
  var recent=recentHosts.ToList();var work=workHosts.ToList();int oldLimit=recentLimit;bool expanded=RecentGroup.IsExpanded;var oldHistory=historyViewId;var microsoft=MicrosoftBox.IsChecked;var reboot=RebootBox.IsChecked;
  var saved=rows.Select(r=>(Row:r,Job:r.JobId,Target:Store.Clone(r.Target),Marked:r.Selected)).ToList();
  bool ticking=timer.IsEnabled;timer.Stop();var jobs=new List<RemoteJob>();
  try{
   var gates=new[]{new TaskCompletionSource<(bool Accepted,bool Force,bool Wait)>(),new TaskCompletionSource<(bool Accepted,bool Force,bool Wait)>()};
   var calls=new List<Task<bool>>();
   for(int i=0;i<2;i++){
    ComputerGrid.SelectedItem=rows[i];MainTabs.SelectedItem=WsusTab;
    var job=new RemoteJob{OutputChannel="Commands",Steps=new(){new(){Kind="CMD",Code="echo navigation fixture"}},MicrosoftSource=false,AutoReboot=false};jobs.Add(job);
    var frozen=new ComputerRow(ConnectionStore.Capture(rows[i].Target));frozen.Target.ConnectionAddress="192.0.2."+(i+1);
    int index=i;calls.Add(CompletePreparedSubmission47(job,new(){rows[i]},new(){frozen},()=>gates[index].Task,false));
    frozen.Target.ConnectionAddress="192.0.2.99";
   }
   ComputerGrid.SelectedItem=rows[2];MainTabs.SelectedItem=CommandsTab;rows[2].Selected=true;
   Editor.Text="Keep my editor and selection";Editor.Select(5,9);Editor.Focus();historyViewId="";
   MicrosoftBox.IsChecked=true;RebootBox.IsChecked=true;
   recentLimit=200;workHosts.Clear();recentHosts.Clear();recentHosts.AddRange(Computers.Reverse().Select(r=>r.Host));RecentGroup.IsExpanded=true;RefreshRecent();
   UpdateLayout();Dispatcher.Invoke(()=>{},DispatcherPriority.ContextIdle);
   var viewer=Visual33<ScrollViewer>(RecentList).First();viewer.ScrollToVerticalOffset(10);UpdateLayout();Dispatcher.Invoke(()=>{},DispatcherPriority.ContextIdle);
   if(viewer.VerticalOffset<1)throw new Exception("Navigation fixture failed to scroll");
   var anchor=RecentComputers[(int)viewer.VerticalOffset];
   Editor.Focus();var focus=Keyboard.FocusedElement;
   gates[1].SetResult((true,false,true));await calls[1];
   if(calls[0].IsCompleted||!queue.Any(q=>q.Job.Id==jobs[1].Id))throw new Exception("Ready target waited for unresolved peer decision");
   gates[0].SetResult((true,true,false));await calls[0];
   UpdateLayout();Dispatcher.Invoke(()=>{},DispatcherPriority.ContextIdle);
   if(RecentComputers[(int)viewer.VerticalOffset]!=anchor)throw new Exception("Background submissions moved the recent-list reading anchor");
   if(ComputerGrid.SelectedItem!=rows[2]||MainTabs.SelectedItem!=CommandsTab||Editor.Text!="Keep my editor and selection"||Editor.SelectedText!="my editor"||Keyboard.FocusedElement!=focus||!rows[2].Selected)throw new Exception("Delayed A/B completion stole C navigation/editor/focus/marks");
   if(jobs[0].QueueAfterWsus||!jobs[0].AllowUpdateConflict||!jobs[1].QueueAfterWsus||jobs[1].AllowUpdateConflict)throw new Exception("Parallel submissions shared conflict decisions");
   for(int i=0;i<2;i++)if(jobs[i].MicrosoftSource||jobs[i].AutoReboot||jobs[i].Targets.Single().Host!=rows[i].Host||jobs[i].Targets.Single().ConnectionAddress!="192.0.2."+(i+1)||queue.Count(q=>q.Job.Id==jobs[i].Id)!=1)throw new Exception("Confirmed options/target changed or duplicate queued");
   var rejected=new RemoteJob{Steps=new(){new(){Kind="CMD",Code="echo rejected"}}};jobs.Add(rejected);
   if(await CompletePreparedSubmission47(rejected,new(){rows[0]},new(){new ComputerRow(ConnectionStore.Capture(rows[0].Target))},()=>Task.FromResult((false,false,false)),false)||History.Contains(rejected)||queue.Any(q=>q.Job.Id==rejected.Id))throw new Exception("Cancelled preparation still queued work");
   var restart=new RemoteJob{Manual56=true,OutputChannel="Commands",Steps=new(){new(){
    Kind="PowerShell",TouchesUpdates=true,Code=RestartBitsPreflight187+RestartServicesScript(new[]{"BITS"},false)}}};
   jobs.Add(restart);
   var restartTarget=new ComputerRow(ConnectionStore.Capture(rows[0].Target));
   if(!await CompletePreparedSubmission47(restart,new(){rows[0]},new(){restartTarget},
    ()=>throw new InvalidOperationException("Manual service restart entered WSUS preparation"),false)||
    restart.ExclusiveMaintenance||queue.Count(q=>q.Job.Id==restart.Id)!=1)
    throw new Exception("Confirmed manual service restart did not dispatch independently");
   await VerifyRoutineWsusDispatch208();
  }finally{
   var ids=jobs.Select(j=>j.Id).ToHashSet();var pending=queue.Where(q=>!ids.Contains(q.Job.Id)).ToList();queue.Clear();foreach(var q in pending)queue.Enqueue(q);
   foreach(var j in jobs){History.Remove(j);foreach(var t in j.Targets)confirmedJobs.Remove(j.Id+t.Host);}
   foreach(var s in saved){s.Row.JobId=s.Job;s.Row.Target.Status=s.Target.Status;s.Row.Target.State=s.Target.State;s.Row.Target.Output=s.Target.Output;s.Row.Selected=s.Marked;}
   recentLimit=oldLimit;workHosts.Clear();workHosts.AddRange(work);RecentGroup.IsExpanded=expanded;recentHosts.Clear();recentHosts.AddRange(recent);Store.Write("recent-computers.json",recentHosts);RefreshRecent();
   MicrosoftBox.IsChecked=microsoft;RebootBox.IsChecked=reboot;ComputerGrid.SelectedItem=oldRow;MainTabs.SelectedItem=oldTab;historyViewId=oldHistory;
   Editor.Text=text;Editor.Select(selectionStart,selectionLength);Save();ShowCurrent();if(ticking)timer.Start();
  }
 }
 async Task VerifyRoutineWsusDispatch208(){
  var prior=ComputerGrid.SelectedItem;
  var recent=recentHosts.ToList();
  var work=workHosts.ToList();
  var rows=Enumerable.Range(1,3).Select(i=>new ComputerRow(new TargetRecord{
   Name="WSUS fixture "+i,Host="routine-wsus-"+i+".invalid"
  })).ToArray();
  var hosts=rows.Select(row=>row.Host).ToHashSet();
  var inspections=rows.ToDictionary(row=>row.Host,_=>new TaskCompletionSource<string>());
  var started=new HashSet<string>();
  var sent=new List<string>();
  const string clear="{\"Removed\":[]}";
  foreach(var row in rows)Computers.Add(row);
  var template=new RemoteJob{Manual56=true,OutputChannel="WSUS",WaitForInstaller208=true,AutoInstall54=true,
   UpdateSource54="WSUS",Steps=new(){new(){Kind="UpdateScan"}}};
  Task<string> Inspect(TargetRecord target){
   if(!started.Add(target.Host))throw new Exception("A repeated WSUS click duplicated preparation.");
   return inspections[target.Host].Task;
  }
  Task Dispatch(string id){
   sent.Add(History.Single(job=>job.Id==id).Targets.Single().Host);
   return Task.CompletedTask;
  }
  Task Start(ComputerRow row)=>SubmitTargets60(template,new(){row},
   new(){new ComputerRow(ConnectionStore.Capture(row.Target))},false,Inspect,Dispatch);
  Task[] pending=Array.Empty<Task>();
  try{
   pending=rows.Select(Start).ToArray();
   if(started.Count!=3||sent.Count!=0)throw new Exception("Routine WSUS did not prepare three targets independently.");
   await Start(rows[0]);
   if(pending[0].IsCompleted||sent.Count!=0)throw new Exception("Repeated launch displaced the pending request.");
   ComputerGrid.SelectedItem=rows[2];
   inspections[rows[1].Host].SetResult(clear);
   await pending[1];
   inspections[rows[2].Host].SetException(new InvalidOperationException("Fixture unavailable"));
   await pending[2];
   if(!sent.SequenceEqual(new[]{rows[1].Host})||pending[0].IsCompleted||
      !History.Any(job=>job.Targets.Any(t=>t.Host==rows[2].Host&&t.Status=="LaunchRejected"&&t.Output.Contains("Fixture unavailable"))))
    throw new Exception("A late or failed WSUS preparation prevented independent dispatch or was not recorded.");
   inspections[rows[0].Host].SetResult(clear);
   await pending[0];
   var released=queue.Where(item=>hosts.Contains(item.Target.Host)).ToArray();
   if(!sent.SequenceEqual(new[]{rows[1].Host,rows[0].Host})||ComputerGrid.SelectedItem!=rows[2]||
      released.Length!=2||released.Any(item=>item.Job.UpdateSource54!="WSUS"||!item.Job.WaitForInstaller208||
      item.Job.AllowUpdateConflict||item.Job.QueueAfterWsus||item.Job.AutoReboot))
    throw new Exception("Routine WSUS preparation altered navigation or the approved update options.");
  }finally{
   foreach(var inspection in inspections.Values)inspection.TrySetResult(clear);
   await Task.WhenAll(pending);
   var keep=queue.Where(item=>!hosts.Contains(item.Target.Host)).ToList();
   queue.Clear();
   foreach(var item in keep)queue.Enqueue(item);
   foreach(var job in History.Where(job=>job.Targets.Any(t=>hosts.Contains(t.Host))).ToArray()){
    History.Remove(job);
    foreach(var target in job.Targets)confirmedJobs.Remove(job.Id+target.Host);
   }
   foreach(var row in rows)Computers.Remove(row);
   recentHosts.Clear();recentHosts.AddRange(recent);
   workHosts.Clear();workHosts.AddRange(work);
   ComputerGrid.SelectedItem=prior;
   RefreshRecent();
  }
 }

}
