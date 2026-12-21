using DomainConsole.Shared;

namespace DomainConsole;

public partial class MainWindow {
 async Task VerifyDispatch234(){
  var original=Limits234.Fields.ToDictionary(f=>f.Key,f=>Limits234.Get(f.Key));
  try{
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
   var batch=new CollectorBatch48(3);
   var held=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
   var visits=new HashSet<int>();
   var elapsed=System.Diagnostics.Stopwatch.StartNew();
   var running=batch.Run(Enumerable.Range(0,401).ToList(),()=>true,i=>{
    if(!visits.Add(i))throw new Exception("Duplicate dispatch");
    return i==0?held.Task:Task.CompletedTask;
   });
   if(visits.Count!=401||batch.Finished!=400||running.IsCompleted)throw new Exception("A blocked collector stalled another target");
   Console.WriteLine($"401 collector targets, 400 independent completions in {elapsed.ElapsedMilliseconds} ms");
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
  }finally{Limits234.Apply(original);}
 }
}
