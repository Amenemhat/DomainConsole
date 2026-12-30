using System.Text.Json;
using DomainConsole.Shared;
namespace DomainConsole;
public sealed partial class RemoteService {
 internal async Task VerifyShared255(){
  var original=Limits234.Fields.ToDictionary(x=>x.Key,x=>Limits234.Get(x.Key));
  var completions=new List<(TargetRecord Target,TaskCompletionSource<string> Source)>();
  int starts=0;
  try{
   Limits234.Apply(new(original){["activity"]=1});
   for(int i=0;i<24;i++){
    var target=new TargetRecord{Host=$"group{i}.fixture.invalid"};
    var source=new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
    completions.Add((target,source));
    snapshotFlights42[TransportBudget41.Key(target)]=new Lazy<Task<string>>(()=>{starts++;return source.Task;});
   }
   using var detach=new CancellationTokenSource();
   var first=completions[0].Target;
   var abandoned=LiveUpdates(first,detach.Token);
   var all=completions.SelectMany(pair=>Enumerable.Range(0,6).Select(i=>ObserveActivity255(pair.Target,CancellationToken.None,i==0?"BITS":i==1?"Сценарий WSUS":"Карточка"))).ToArray();
   detach.Cancel();
   try{await abandoned;throw new Exception("Reader cancellation ignored");}catch(OperationCanceledException){}
   var json=JsonSerializer.Serialize(new{Activity=new {CollectedUtc=DateTime.UtcNow.ToString("o"),InstallerRead221=true}});
   foreach(var pair in completions.Skip(1))pair.Source.SetResult(json);
   await Task.WhenAll(all.Skip(6)).WaitAsync(TimeSpan.FromSeconds(4));
   await Task.Delay(1200);
   foreach(string path259 in new[]{"Direct","Shared","Read"}){
    string body259=SnapshotScript42(path259);
    if(body259.Contains("Register-ScheduledTask")||body259.Contains("ProcessStartInfo")||body259.Contains("@@REBOOT@@"))
     throw new Exception("Scheduled registration or child process in snapshot path "+path259);
   }
   string read060=SnapshotScript42("Read");
   if(read060.Contains("Start-ScheduledTask")||!read060.Contains("if($mode -eq 'Read'){Reply 'Idle'")||
      !SnapshotScript42("Shared").Contains("$dispatch060.Run('snapshot060-'"))throw new Exception("Unexpected polling dispatch");
   if(SnapshotScript42("Read").Length>=SnapshotScript42("Get").Length||SnapshotScript42("Read").Contains("BeginInvoke()"))throw new Exception("Redundant collector payload during read");
   if(all.Take(6).Any(t=>t.IsCompleted)||starts!=24)throw new Exception("Slow client aborted or duplicated a shared read");
   completions[0].Source.SetResult(json);
   if((await Task.WhenAll(all)).Any(a=>!a.InstallerRead221))throw new Exception("Partial delivery lost");
  }finally{
   Limits234.Apply(original);
   foreach(var pair in completions){
    pair.Source.TrySetCanceled();snapshotFlights42.TryRemove(TransportBudget41.Key(pair.Target),out _);
   }
  }
 }
}
public partial class MainWindow {
 async Task VerifyPolling255(){
  var now=DateTimeOffset.UtcNow;
  var c=new ClientConnectionState{Lost38=true,Failures38=3,LastSuccess=now,Error="A task was canceled."};
  c.Restore246();
  foreach(var cause in new[]{"The operation was canceled.","A task was canceled.","Превышено время операции подключения или чтения.","Канал занят"})
   c.Observe38(false,cause,now,now.AddSeconds(90));
  if(c.Lost38||c.Failures38!=0||c.LastSuccess!=now)throw new Exception("Local cancellation changed confirmed link");
  foreach(int i in new[]{1,31,61})c.Observe38(false,"WinRM connection refused",now.AddSeconds(i),now.AddSeconds(i));
  if(!c.Lost38)throw new Exception("Transport outage suppressed");
  if(!IsReadFailure34(new TaskCanceledException())||!IsReadFailure34(new TimeoutException()))throw new Exception("Read timeout counted as outage");
  var early=new RebootSnapshot{BootUtc="2026-01-02T07:08:00+03:00",CollectedUtc="2026-01-02T06:17:00+03:00"};
  if(RebootSnapshotPolicy.Coherent255(early))throw new Exception("Accepted snapshot before startup");
  early.CollectedUtc="2026-01-02T04:09:00Z";
  if(!RebootSnapshotPolicy.Coherent255(early))throw new Exception("Offset mishandled");
  early.CollectedUtc="";
  if(RebootSnapshotPolicy.Coherent255(early))throw new Exception("Missing collection timestamp confirmed a boot");
  early.BootUtc="2026-01-02T23:59:00+03:00";early.CollectedUtc="2026-01-03T00:02:00+03:00";
  early.ClientUtc="2026-01-02T21:02:00Z";early.UptimeSeconds=180;early.ProbeVersion=2;
  if(!RebootSnapshotPolicy.Coherent255(early)||RebootSnapshotPolicy.NewBoot(early,Store.Clone(early)))throw new Exception("Duplicate boot at midnight");
  early.UptimeReceivedUtc="2026-01-02T18:00:00Z";
  if(RebootSnapshotPolicy.Coherent255(early))throw new Exception("Boot after receipt");
  var test=new ClientEvent31{Operation36="link",Kind="Warning",Text="A task was canceled.",Details="A task was canceled. password=private255"};
  var copy=EventCopyText36(new[]{test});
  if(copy.Contains("private255")||!copy.Contains("A task was canceled."))throw new Exception("Cause missing or secret copied");
  bool paused=TransportBudget41.Paused,auto=AutoServiceEnabled;
  var target=new TargetRecord{Host="retry.fixture.invalid",Status="Sending"};
  var job=new RemoteJob{OutputChannel="WSUS",InstallScope209=new(){RequestReport215=true},Steps=new(){new(){Kind="UpdateScan"}},Targets=new(){target}};
  var before=queue.ToArray();
  try{
   if(paused)PollingControl43.Resume();
   AutoServiceEnabled=true;
   var wait=new PollWait42("Busy","fixture busy",10);
   for(int i=0;i<14;i++){
    target.Status="Sending";
    if(!DeferBusy249(job,target,wait)||CanSend249(job,target,"")||!CanSend249(job,target,job.Id))throw new Exception("Incorrect busy retry");
   }
   if(queue.Count!=before.Length+1||Store.Clone(target).RetryDelivery249!=wait.Next)throw new Exception("Duplicate queue or lost retry");
   queue.Clear();foreach(var prior in before)queue.Enqueue(prior);
   job.Manual56=true;target.Status="Sending";
   var manual610=new PollWait42("ManualBusy","SYSTEM занят",60);
   if(!DeferBusy249(job,target,manual610)||queue.Count!=before.Length+1||queue.Last().Job.Id!=job.Id||
      target.Status!="Queued"||target.RetryDelivery249!=manual610.Next)throw new Exception("Manual deferral lost command identity");
   queue.Clear();foreach(var prior in before)queue.Enqueue(prior);
   readFailures34[target.Host+"|фоновая активность"]=new(){Next=now.AddSeconds(120)};
   if(ActivityDue255(target.Host,target))throw new Exception("BITS ignored shared backoff");
   await remote.VerifyShared255();
  }finally{
   queue.Clear();foreach(var prior in before)queue.Enqueue(prior);
   readFailures34.Remove(target.Host+"|фоновая активность");AutoServiceEnabled=auto;
   if(paused)PollingControl43.Pause();
  }
 }
}
