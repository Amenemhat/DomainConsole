using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using DomainConsole.Shared;
namespace DomainConsole.Agent {
 public sealed class FakeSearchJob {
  public volatile bool Completed=true;
  public volatile bool Aborted;
  public bool IsCompleted=>Completed;
  public int Cleanups;
  public void RequestAbort(){Aborted=true;}
  public void CleanUp(){Cleanups++;}
 }
 public sealed class FakeSearcher {
  public int Calls,Starts;
  public int Failures=2;
  public FakeSearchJob Last;
  public Func<int,FakeSearchJob> CreateJob;
  public object BeginSearch(string criteria,object callback,object state){Starts++;Last=CreateJob?.Invoke(Starts)??new FakeSearchJob();return Last;}
  public object EndSearch(object job){Calls++;if(Calls<=Failures)throw new COMException("fixture trips",unchecked((int)0x80244010));return new FakeSearchResult();}
 }
 public sealed class FakeSearchResult {public int ResultCode=>2;}
 public sealed class FakeProgress {public int PercentComplete {get;set;}public string TotalBytesDownloaded {get;set;}="0";public string TotalBytesToDownload {get;set;}="1000";}
 public sealed class FakeOperation {public volatile bool completed;public bool IsCompleted=>completed;public volatile bool Aborted;public FakeProgress Progress=new FakeProgress();public object GetProgress()=>Progress;public void RequestAbort(){Aborted=true;}}
 internal static partial class Program {
  static void RegistrationSearchSmoke157(){
   var first=new FakeSearchJob{Completed=false};
   var search=new FakeSearcher{Failures=0,CreateJob=number=>{
    if(number==1){searchDeadline37=DateTime.UtcNow.AddSeconds(-1);return first;}
    if(first.Cleanups!=1)throw new Exception("Registration restarted before releasing the first search");
    return new FakeSearchJob();
   }};
   int checks=0,waits=0;
   var run=Task.Run(()=>SearchForRegistration157(search,()=>checks++,()=>waits++));
   try{
    if(!SpinWait.SpinUntil(()=>first.Aborted,5000)||run.IsCompleted||search.Starts!=1)
     throw new Exception("Registration retried before WUA confirmed completion");
   }finally{first.Completed=true;}
   if(!run.Wait(5000)||search.Starts!=2||search.Calls!=2||checks!=2||waits!=1||search.Last.Cleanups!=1)
    throw new Exception("Registration did not perform one safe retry");
  }
  static void UnconfirmedSearchSmoke230(){
   var operation=new FakeOperation();
   searchDeadline37=DateTime.UtcNow.AddSeconds(-1);
   var run=Task.Run(()=>WaitUpdate(operation,"Поиск",null,TimeSpan.Zero,()=>"Требуется перезагрузка"));
   try{
    if(!SpinWait.SpinUntil(()=>State.NextObservation230.Length>0,5000)||!operation.Aborted||
       State.StopStatus!="Unconfirmed230"||run.IsCompleted||State.SearchSettled230||
       State.Progress.HasValue||!State.ActivityMessage.Contains("перезагрузка"))
     throw new Exception("Unconfirmed abort lost ownership or presented active progress");
   }finally{operation.completed=true;}
   try{run.GetAwaiter().GetResult();throw new Exception("Timeout missing");}
   catch(SearchTimeout37){
    if(!State.SearchSettled230||State.NextObservation230.Length>0||State.StopStatus.Length>0)
     throw new Exception("Confirmed WUA timeout not reconciled");
   }finally{searchDeadline37=default(DateTime);}
   var item=new ExistingUpdateTransfer{SystemOwned=true,Files=1,Id=Guid.NewGuid().ToString("N"),State="Queued",Bytes=42};
   var checkpoints=Directory.CreateDirectory(Path.Combine(Folder,"BitsResume"));
   var checkpoint=Path.Combine(checkpoints.FullName,item.Id+".attempt");
   File.WriteAllText(checkpoint,"42,3");
   var stamp=File.GetLastWriteTimeUtc(checkpoint);
   if(StalledAfterResume231(item,Folder,stamp.AddSeconds(179))||!StalledAfterResume231(item,Folder,stamp.AddSeconds(180)))
    throw new Exception("Recovery did not honor the three-minute observation interval.");
   item.Bytes++;
   if(StalledAfterResume231(item,Folder,stamp.AddMinutes(4)))throw new Exception("Growth triggered a service check.");
   File.Delete(checkpoint);
   Console.WriteLine("PASS 231: observed BITS recovery deadline and byte growth");
   Console.WriteLine("PASS 230: delayed WUA cancellation, exclusive ownership, observation and settlement");
  }
  static void ScopedDownloadStallSmoke223(){
   var original=Job.InstallScope209;
   Job.InstallScope209=new WsusInstallScope209{RequestReport215=true};
   Job.InstallScope209.DownloadKeys223.Add(Guid.NewGuid().ToString("D")+":3");
   Stage("Скачивание · scoped fixture");
   State.StopStatus="";State.StopMessage="";
   var operation=new FakeOperation();
   var run=Task.Run(()=>WaitUpdate(operation,"Скачивание",TimeSpan.Zero));
   try{
    if(!SpinWait.SpinUntil(()=>operation.Aborted,5000)||run.IsCompleted)
     throw new Exception("A stalled automatic download must request cancellation and remain active until WUA settles");
   }finally{operation.completed=true;}
   try{
    if(!run.Wait(5000))throw new Exception("WUA completion did not unblock the failed automatic download");
    throw new Exception("A stalled automatic download was reported as successful");
   }catch(AggregateException ex) when(ex.GetBaseException() is DownloadProgressTimeout223){
    if(State.StopStatus.Length!=0)throw new Exception("Confirmed WUA completion retained a pending cancellation");
   }finally{Job.InstallScope209=original;}
  }
  static int UpdateSmoke(string folder){Directory.CreateDirectory(folder);Folder=folder;Job=new RemoteJob{OutputChannel="WSUS",Steps=new System.Collections.Generic.List<CommandStep>{new CommandStep{Kind="UpdateScan"}}};State=new RemoteState{Status="Running"};Stage("Скачивание · fixture");var callback=new UpdateCallback();foreach(var type in new[]{typeof(ISearchDone),typeof(IDownloadDone),typeof(IInstallDone),typeof(IDownloadChanged),typeof(IInstallChanged)}){IntPtr ptr=Marshal.GetComInterfaceForObject(callback,type);Marshal.Release(ptr);}var fake=new FakeOperation();var worker=Task.Run(()=>WaitUpdate(fake,"Скачивание"));Thread.Sleep(1200);fake.Progress.PercentComplete=30;fake.Progress.TotalBytesDownloaded="300";Thread.Sleep(1200);File.WriteAllText(FilePath("stop-now.flag"),"");Thread.Sleep(1500);if(!fake.Aborted||State.StopStatus!="AbortRequested"||worker.IsCompleted)throw new Exception("Cancellation incorrectly reported operation completed");fake.completed=true;if(!worker.Wait(5000))throw new Exception("Operation completion not observed");if(State.Progress!=30||!State.TransferText.Contains("МБ")||string.IsNullOrEmpty(State.LastMovementUtc))throw new Exception("Download progress missing");File.Delete(FilePath("stop-now.flag"));if(!ExecutionLane().EndsWith("WSUS"))throw new Exception("WSUS lane missing");Job.OutputChannel="Commands";Job.Steps[0].Kind="CMD";if(!ExecutionLane().EndsWith("Commands"))throw new Exception("Separate command lane missing");Job.AllowUpdateConflict=true;if(!ExecutionLane().Contains("Override."+Job.Id))throw new Exception("Forced choice still serialized behind WSUS");Job.AllowUpdateConflict=false;ApplyRecommendation("0x80240034");if(State.RecommendationAction!="Download")throw new Exception("Download recommendation missing");
   Stage("Status sharing fixture");var path=FilePath("status.json");string original=File.ReadAllText(path);using(var reader=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read)){State.Stage="locked write";Save();if(!statusWritePending||File.ReadAllText(path)!=original)throw new Exception("Locked status aborted or destroyed prior state");}nextStatusWrite=DateTime.MinValue;Save();if(statusWritePending||!File.ReadAllText(path).Contains("locked write"))throw new Exception("Status recovery lost pending state");
   var delays=(int[])Job.SearchWait237.Clone();try{Job.SearchWait237[0]=3;var waitingSearch=new FakeSearcher{Failures=99};var waitingTask=Task.Run(()=>SearchWithRetry(waitingSearch));var ready=System.Diagnostics.Stopwatch.StartNew();while(waitingSearch.Calls==0&&!waitingTask.IsCompleted&&ready.ElapsedMilliseconds<5000)Thread.Sleep(20);if(waitingSearch.Calls==0)throw new Exception("Search fixture did not enter operation");File.WriteAllText(FilePath("cancel.flag"),"");try{if(!waitingTask.Wait(5000))throw new Exception("Retry countdown ignored cancellation");throw new Exception("Retry cancellation falsely succeeded");}catch(AggregateException ex){if(!(ex.GetBaseException() is OperationCanceledException)||waitingSearch.Calls!=1)throw;}finally{File.Delete(FilePath("cancel.flag"));}for(int i=0;i<Job.SearchWait237.Length;i++)Job.SearchWait237[i]=0;var search=new FakeSearcher();SearchWithRetry(search);if(search.Calls!=3||search.Last.Cleanups!=1)throw new Exception("Search retry or COM cleanup failed");search=new FakeSearcher{Failures=99};try{SearchWithRetry(search);throw new Exception("Search retry limit missing");}catch(COMException){if(search.Calls!=6)throw new Exception("Expected initial plus five retries");}File.WriteAllText(FilePath("cancel.flag"),"");try{SearchWithRetry(new FakeSearcher());throw new Exception("Search cancellation missing");}catch(OperationCanceledException){}finally{File.Delete(FilePath("cancel.flag"));}}finally{Array.Copy(delays,Job.SearchWait237,delays.Length);}
   Stage("Transfer retry fixture");fake=new FakeOperation();fake.Progress.PercentComplete=103;fake.Progress.TotalBytesDownloaded="1100";fake.Progress.TotalBytesToDownload="1000";var overflow=Task.Run(()=>WaitUpdate(fake,"Скачивание"));Thread.Sleep(1200);fake.completed=true;if(!overflow.Wait(5000)||State.Progress.HasValue||!State.TransferText.Contains("уточняется"))throw new Exception("Inconsistent WUA transfer displayed as completion");
   CheckRecovery068();ScopedDownloadStallSmoke223();SearchTimeoutSmoke37();State.SearchSettled230=false;UnconfirmedSearchSmoke230();RegistrationSearchSmoke157();UpdateFlow54Smoke();
   Console.WriteLine("Status lock recovery, six-attempt search limit, cancellation and transfer overflow verified.");Console.WriteLine("WUA callbacks, download progress, cancellation acknowledgement and execution lanes verified");return 0;}
 }
}


