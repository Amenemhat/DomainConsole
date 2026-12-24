using System;
using System.IO;
using System.Threading;
using System.Diagnostics;
using DomainConsole.Shared;
namespace DomainConsole.Agent {
 internal static partial class Program {
  // Only admission/readiness waiting is bounded here. This never kills an installer.
  static bool DeferWait52(TimeSpan elapsed,string reason,int? budget=null){
   if(elapsed.TotalSeconds<Math.Max(1,Math.Min(10000,budget??Job.WaitBudgetSeconds52)))return false;
   State.Deferred52=true;State.Status="InterventionRequired";State.Stage="Ожидание отложено; исполнитель завершён";
   State.ActivityMessage=reason+" превысило предел. Контрольная точка сохранена; действующая установка не остановлена.";
   State.Error=State.ActivityMessage;State.Ended=DateTime.UtcNow.ToString("o");Save();WriteJson("status.json",State);Log(State.ActivityMessage);return true;
  }
  static bool WaitForNativeInstaller208(TimeSpan already=default(TimeSpan)){
   var elapsed=Stopwatch.StartNew();
   int limit=Math.Min(Math.Max(1,Job.WaitBudgetSeconds52),Job.InstallerSeconds234>0?Job.InstallerSeconds234:int.MaxValue);
   bool waiting=false;
   while(true){
    if(Cancelled()){State.Status="Cancelled";return false;}
    if((waiting||already.TotalSeconds>=limit)&&DeferWait52(already+elapsed.Elapsed,"Ожидание установщика Windows Update",limit))return false;
    if(!InstallerBusy37())return true;
    if(!waiting){
     Stage("Ожидание установщика Windows Update");
     State.ActivityMessage="Установщик занят. Осталось до "+Math.Max(0,limit-(int)(already+elapsed.Elapsed).TotalSeconds)+" с. Доступна остановка ожидания.";
     Save();
     waiting=true;
    }
    for(int tick=0;tick<10&&!Cancelled()&&(already+elapsed.Elapsed).TotalSeconds<limit;tick++)Thread.Sleep(500);
   }
  }

  static int WaitingSmoke52(string root){
   Directory.CreateDirectory(root);var id=Guid.NewGuid().ToString();Folder=Path.Combine(root,id);Directory.CreateDirectory(Folder);
   Job=new RemoteJob{Id=id,WaitBudgetSeconds52=1,Steps=new System.Collections.Generic.List<CommandStep>{new CommandStep{Kind="CMD",Code="echo SHOULD_NOT_EXECUTE52",Name="Deferred fixture"}}};
   File.WriteAllText(FilePath("job.json"),Json.Serialize(Job));
   using(var lane=new Mutex(false,ExecutionLane())){
    if(!lane.WaitOne(0))throw new Exception("Fixture lane unexpectedly occupied");
    try{using(var p=Process.Start(new ProcessStartInfo(typeof(Program).Assembly.Location,"run "+Quote(Folder)){UseShellExecute=false,CreateNoWindow=true})){
     if(!p.WaitForExit(15000)){p.Kill();throw new Exception("Waiting agent did not terminate");}
     if(p.ExitCode!=0)throw new Exception("Waiting agent failed unexpectedly");
    }}finally{lane.ReleaseMutex();}
   }
   var result=Json.Deserialize<RemoteState>(File.ReadAllText(FilePath("status.json")));
   if(!result.Deferred52||result.Ended.Length==0||result.Results.Count!=0||result.Status!="InterventionRequired")throw new Exception("Waiting checkpoint missing or command executed");
   // A repeated scheduler invocation reads the terminal checkpoint and cannot replay it.
   using(var p=Process.Start(new ProcessStartInfo(typeof(Program).Assembly.Location,"run "+Quote(Folder)){UseShellExecute=false,CreateNoWindow=true})){if(!p.WaitForExit(10000)){p.Kill();throw new Exception("Deferred agent restarted work");}}
   if(File.Exists(FilePath("step-1.out")))throw new Exception("Deferred job replayed after lane freed");
   // Explicit cancellation wins over automatic deferral and cannot become a resumable checkpoint.
   Folder=Path.Combine(root,Guid.NewGuid().ToString());Directory.CreateDirectory(Folder);Job.Id=Path.GetFileName(Folder);
   File.WriteAllText(FilePath("job.json"),Json.Serialize(Job));File.WriteAllText(FilePath("cancel.flag"),"cancel");
   using(var lane=new Mutex(false,ExecutionLane())){if(!lane.WaitOne(0))throw new Exception("Cancellation fixture lane occupied");
    try{using(var p=Process.Start(new ProcessStartInfo(typeof(Program).Assembly.Location,"run "+Quote(Folder)){UseShellExecute=false,CreateNoWindow=true})){
     if(!p.WaitForExit(15000)){p.Kill();throw new Exception("Cancelled waiting agent did not exit");}
    }}finally{lane.ReleaseMutex();}
   }
   result=Json.Deserialize<RemoteState>(File.ReadAllText(FilePath("status.json")));
   if(result.Status!="Cancelled"||result.Deferred52||result.Results.Count!=0)throw new Exception("Explicit cancel was converted into deferred work");
   VerifyNativeInstallerWait208(root);
   Console.WriteLine("Waiting52: explicit cancellation retained; owned agent exited at admission deadline; no command/installer started; persisted checkpoint prevents scheduler replay.");
   return 0;
  }
  static void VerifyNativeInstallerWait208(string root){
   Folder=Path.Combine(root,Guid.NewGuid().ToString());
   Directory.CreateDirectory(Folder);
   Job.Id=Path.GetFileName(Folder);
   var busy=InstallerBusy37;
   try{
    Job.WaitBudgetSeconds52=10;
    State=new RemoteState{Id=Job.Id,Status="Running"};
    int checks=0;
    InstallerBusy37=()=>++checks==1;
    if(!WaitForNativeInstaller208()||checks!=2||State.Deferred52||State.Results.Count!=0)
     throw new Exception("Routine WSUS did not wait for the installer to become idle.");
    Job.WaitBudgetSeconds52=1;
    State=new RemoteState{Id=Job.Id,Status="Running"};
    InstallerBusy37=()=>true;
    if(WaitForNativeInstaller208()||!State.Deferred52||State.Status!="InterventionRequired"||State.Results.Count!=0)
     throw new Exception("Busy installer did not produce a bounded terminal result.");
    File.WriteAllText(FilePath("cancel.flag"),"cancel");
    State=new RemoteState{Id=Job.Id,Status="Running"};
    InstallerBusy37=()=>throw new Exception("An installer probe ran after cancellation.");
    if(WaitForNativeInstaller208()||State.Status!="Cancelled"||State.Deferred52)
     throw new Exception("Routine installer wait ignored cancellation.");
   }finally{InstallerBusy37=busy;}
  }
 }
}
