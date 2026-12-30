using System.Windows.Media;
using DomainConsole.Shared;
using System.Windows;
using System.Windows.Controls;
using System.IO;
using System.Windows.Media.Imaging;

namespace DomainConsole;

public partial class MainWindow {
 async Task VerifyDispatch234(){
  var original=Limits234.Fields.ToDictionary(f=>f.Key,f=>Limits234.Get(f.Key));
  int theme=Theme.Current;
  try{
   foreach(int color in new[]{0,1,2}){
    Theme.Apply(color,false);
    Exception? failure=null;
    ShowSettings234((window,inputs)=>{
     try{
      if(inputs.Count!=original.Count||inputs.Any(pair=>pair.Value.Text!=original[pair.Key].ToString()))throw new Exception("Settings mismatch");
      var view=(FrameworkElement)window.Content;
      foreach(int width in new[]{510,800}){
       window.Width=width;window.UpdateLayout();
       Dispatcher.Invoke(()=>{},System.Windows.Threading.DispatcherPriority.ContextIdle);
       var shot=new RenderTargetBitmap((int)Math.Ceiling(view.ActualWidth),(int)Math.Ceiling(view.ActualHeight),96,96,PixelFormats.Pbgra32);
       shot.Render(view);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(shot));
       using var snapshot=File.Create(Path.Combine(Path.GetTempPath(),$"ui-dispatch-{color}-{width}.png"));png.Save(snapshot);
      }
      inputs["search"].Text=color==0?"0":"7";
      Visual33<Button>(window).Single(b=>b.Content as string=="Сохранить").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
     }catch(Exception ex){failure=ex;window.Close();}
    });
    if(failure!=null)throw failure;
    var restored=Store.Read(Limits234.FileName,new Dictionary<string,int>());
    if(restored.Count!=original.Count||restored["search"]!=(color==0?0:7)||Limits234.Get("search")!=restored["search"])throw new Exception("Limits not applied or persisted");
    Store.Write(Limits234.FileName,original);Limits234.Apply(original);
   }
   Limits234.Apply(new(original){["manual"]=1,["total"]=1});
   var code="# DC-ENDPOINT41:"+TransportBudget41.Key(new TargetRecord{Host="full.fixture.invalid"});
   var release=new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
   using(var manual=PollingControl43.Manual56()){
    var blocked=TransportBudget41.Run(code,CancellationToken.None,_=>release.Task);
    try{
     using var now=PollingControl43.Manual56("now-selected");
     using var timeout=new CancellationTokenSource(2000);
     if(await TransportBudget41.Run(code,timeout.Token,_=>Task.FromResult("sent"))!="sent"||blocked.IsCompleted)
      throw new Exception("Explicit request waited for a saturated pool");
    }finally{release.SetResult("done");await blocked;}
   }
   var actual063=code+"\nNew-PSSession";
   var hold063=new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
   var running063=TransportBudget41.Run(actual063,CancellationToken.None,_=>hold063.Task);
   try{
    using var timeout063=new CancellationTokenSource(3000);
    using var now063=PollingControl43.Manual56("now-selected");
    var second063=TransportBudget41.Run(actual063,timeout063.Token,_=>Task.FromResult("second"));
    if(await second063!="second"||running063.IsCompleted)throw new Exception("Priority command blocked by ordinary WinRM");
    if(!Due610(now610(),now610().AddSeconds(-31),true,true)||Due610(now610(),now610().AddSeconds(-31),false,true)||
       !Due610(now610(),now610().AddSeconds(-61),false,true)||Due610(now610(),default,false,false))throw new Exception("Wrong BITS cadence");
    static DateTimeOffset now610()=>DateTimeOffset.UtcNow;
    using(var stop063=PollingControl43.Manual56("stop195-test"))
     if(await TransportBudget41.Run(actual063,timeout063.Token,_=>Task.FromResult("stop"))!="stop"||running063.IsCompleted)throw new Exception("Stop reserve unavailable");
    hold063.TrySetResult("first");await running063;
    if(await second063!="second")throw new Exception("Endpoint did not reopen");
   }finally{hold063.TrySetResult("first");}
   var pool=Capacity234.For("group");
   Limits234.Apply(new(original){["group"]=1});
   await pool.WaitAsync();
   using var cancel=new CancellationTokenSource();
   var cancelled=pool.WaitAsync(cancel.Token);
   var next=pool.WaitAsync();
   if(next.IsCompleted||cancelled.IsCompleted)throw new Exception("Capacity ignored");
   cancel.Cancel();
   try{await cancelled;throw new Exception("Pending request survived cancellation");}catch(OperationCanceledException){}
   Limits234.Apply(new(original){["group"]=2});
   await next.WaitAsync(TimeSpan.FromSeconds(2));
   Limits234.Apply(new(original){["group"]=1});
   var third=pool.WaitAsync();
   pool.Release();
   if(third.IsCompleted)throw new Exception("Lower limit displaced live work");
   Limits234.Apply(new(original){["group"]=0});
   await third.WaitAsync(TimeSpan.FromSeconds(2));
   pool.Release();pool.Release();
   var pausedReports=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
   var sample=Enumerable.Range(1,20).Select(i=>new ComputerRow(new TargetRecord{Host=$"report-{i}.fixture.invalid"})).ToList();
   Limits234.Apply(new(original){["reports"]=1});
   using(var stop=new CancellationTokenSource()){
    int reads=0,explicitReads=0;
    var group=ReadReportGroup234(sample,row=>{reads++;return pausedReports.Task;},stop.Token);
    await ReadReportGroup234(sample.Take(1),row=>{explicitReads++;return Task.CompletedTask;},singleManual:true);
    if(reads!=1||explicitReads!=1||group.IsCompleted)throw new Exception("Single report waited for group");
    stop.Cancel();pausedReports.SetResult();
    try{await group;}catch(OperationCanceledException){}
    if(reads!=1)throw new Exception("Cancelled report group continued");
   }
   if(CacheMatches(new(){Server=OverviewServer,Ssl242=!activeWsus.Ssl}))throw new Exception("Changed SSL accepted old report");
   var unknown=new RemoteState{Id=Guid.NewGuid().ToString(),Status="InterventionRequired",DiagnosticStatus="NotRequested",Error="Ожидание передачи BITS завершено.",Stage="Скачивание Windows Update · BITS",HasUpdateSteps=true};
   Reconcile(new(){State=unknown,AgentAlive=true,TaskState="Running"});
   if(unknown.DiagnosticStatus!="NotRequested"||!ObserverTimeout237(unknown))throw new Exception("Fictitious legacy diagnostic");
   var watched=new RemoteJob{Id=unknown.Id,Created=DateTime.UtcNow.AddDays(-1).ToString("o"),OutputChannel="WSUS",Targets=new(){new(){Host=sample[0].Host,Status=unknown.Status,State=unknown}}};
   var later=new RemoteJob{OutputChannel="WSUS",Targets=new(){new(){Host=sample[0].Host,Status="LaunchRejected"}}};
   History.Insert(0,watched);History.Insert(0,later);
   try{
    if(!ActivePollRows().Any(r=>r.JobId==watched.Id))throw new Exception("Late result hidden by rejected launch");
    unknown.Ended=DateTime.UtcNow.ToString("o");
    if(ActivePollRows().Any(r=>r.JobId==watched.Id))throw new Exception("Settled operation still active");
   }finally{History.Remove(watched);History.Remove(later);}
   foreach(int count in new[]{1,10,0}){
    Limits234.Apply(new(original){["bits"]=count});
    var eligible=TakeEligible241(sample,row=>sample.IndexOf(row)>=10,Limits234.Batch("bits",sample.Count)).ToArray();
    if(eligible.Length!=(count==1?1:10)||eligible[0]!=sample[10])throw new Exception("BITS selection starved");
   }
   Limits234.Apply(original);
   var batch=new CollectorBatch48(3);
   var held=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
   var visits=new HashSet<int>();
   var elapsed=System.Diagnostics.Stopwatch.StartNew();
   var running=batch.Run(Enumerable.Range(0,401).ToList(),()=>true,i=>{
    if(!visits.Add(i))throw new Exception("Duplicate dispatch");
    return i==0?held.Task:Task.CompletedTask;
   });
   if(visits.Count!=401||batch.Finished!=400||running.IsCompleted)throw new Exception("A blocked collector stalled another target");
   File.WriteAllText(Path.Combine(Path.GetTempPath(),"ui-dispatch-234.txt"),
    $"401 simulated collectors · 400 finished in {elapsed.ElapsedMilliseconds} ms while 1 remained blocked.\n");
   held.SetResult();await running;
   var key=WsusInstallScope209.UpdateKey(Guid.NewGuid().ToString(),2);
   var scope=new WsusInstallScope209{Updates=new(){key},InstallKeys210=new(){key},RequestReport215=true};
   if(!scope.ValidAction234(false))throw new Exception("An installation cannot report");
   scope.InstallKeys210.Clear();
   if(scope.ValidAction234(false)||!scope.ValidAction234(true))throw new Exception("A review can install");
   var target=new TargetRecord{Host="manual.fixture.invalid",Priority234=true};
   var other=new TargetRecord{Host="auto.fixture.invalid"};
   var job=new RemoteJob{Targets=new(){other,target}};
   if(SelectReadySubmission(new[]{(job,other),(job,target)},"",_=>true).Target!=target)
    throw new Exception("Manual choice escaped the selected endpoint");
  }finally{Theme.Apply(theme,false);Store.Write(Limits234.FileName,original);Limits234.Apply(original);}
 }

 // Use the real plan selector and queue, with isolated snapshot and delivery callbacks.
 async Task VerifyIndependentPlans234(){
  var clients=Enumerable.Range(1,5).Select(i=>new ComputerRow(new TargetRecord{Host=$"plan-{i}.fixture.invalid",Name=$"Plan {i}"})).ToArray();
  var hold=new TaskCompletionSource<RebootSnapshot?>(TaskCreationOptions.RunContinuationsAsynchronously);
  var started=System.Diagnostics.Stopwatch.StartNew();
  var seen=new HashSet<string>();
  var healthy=new RebootSnapshot{Required=false,BootUtc=DateTimeOffset.UtcNow.AddDays(-1).ToString("o"),CollectedUtc=DateTimeOffset.UtcNow.ToString("o")};
  Task<RebootSnapshot?> Read(ComputerRow client){
   if(!seen.Add(client.Host))throw new Exception("Plan was admitted twice");
   return client==clients[3]||client==clients[4]?Task.FromResult<RebootSnapshot?>(healthy):hold.Task;
  }
  maintenancePlans.Clear();History.Clear();queue.Clear();
  try{
   foreach(var client in clients){
    Computers.Add(client);
    var target=ConnectionStore.Capture(client.Target);target.Status="Completed";
    target.State=new(){Status="Completed",Ended=DateTimeOffset.UtcNow.AddHours(-1).ToString("o"),UpdatesRemaining=1};
    var job=new RemoteJob{OutputChannel="WSUS",Targets=new(){target},Steps=new(){new(){Kind="Updates"}}};
    History.Add(job);BeginMaintenance(job);
    maintenancePlans[client.Host].Next=client==clients[4]?DateTimeOffset.UtcNow.AddHours(1):default;
   }
   started.Restart();
   var pending=AdvanceMaintenance(Read,_=>Task.FromResult(ReadyFixture231()),false);
   try{
    if(pending.IsCompleted||queue.Count!=1||queue.Peek().Target.Host!=clients[3].Host||seen.Count!=4)
     throw new Exception("Three delayed plan reads blocked an unrelated scheduled action");
    var scheduled=started.ElapsedMilliseconds;
    var selected=maintenancePlans[clients[4].Host];
    PollingControl43.Pause();
    try{
     using var manual=PollingControl43.Manual56("now-selected");
     started.Restart();
     await AdvanceMaintenance(Read,_=>Task.FromResult(ReadyFixture231()),false,runNow234:selected);
     if(!TransportBudget41.Paused||queue.Count!=2||queue.Last().Target.Host!=selected.Host||!queue.Last().Job.Immediate234)
      throw new Exception("One-off plan ignored its target or changed master pause");
     var accepted=started.ElapsedMilliseconds;
     var now=queue.Last();
     queue.Clear();
     int sends=0;long sent=0;
     await SendOne(now.Job,now.Target,deploy:(_,_)=>{sends++;sent=started.ElapsedMilliseconds;return Task.CompletedTask;});
     if(sends!=1||now.Target.Status!="Submitted"||hold.Task.IsCompleted)throw new Exception("One-off plan did not dispatch independently");
     File.AppendAllText(Path.Combine(Path.GetTempPath(),"ui-dispatch-234.txt"),
      $"Three pending plan reads. Fourth due to queue {scheduled} ms, selected fifth to queue {accepted} ms, selected to simulated deployment {sent} ms, sends={sends}, master paused.\n");
    }finally{PollingControl43.Resume();}
   }finally{hold.TrySetResult(null);await pending;}
  }finally{
   maintenancePlans.Clear();History.Clear();queue.Clear();
   foreach(var client in clients)Computers.Remove(client);
  }
 }
}
