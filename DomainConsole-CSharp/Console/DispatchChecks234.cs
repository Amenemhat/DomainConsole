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
  }finally{Theme.Apply(theme,false);Store.Write(Limits234.FileName,original);Limits234.Apply(original);}
 }
}
