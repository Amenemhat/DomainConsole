using System;
using System.IO;
using System.Diagnostics;
using System.Management;
using DomainConsole.Shared;
namespace DomainConsole.Agent {
 internal static partial class Program {
  // Called only while Coordination37 is held. This reconciles bookkeeping, never
  // retries an update, kills a process, or treats a missing result as success.
  static bool DiagnosticsOpen068(RemoteState s)=>s.DiagnosticStatus=="Pending"||s.DiagnosticStatus=="Running"||s.DiagnosticStatus=="LegacyRunning";
  static bool RecoverInterrupted46(string file,RemoteState state){
   if(!controlHeld46||state==null||state.RestoreStatus=="Running"||state.RestoreStatus=="Pending"||state.RestoreStatus=="InterventionRequired")return false;
   bool ended=!string.IsNullOrEmpty(state.Ended);
   if(ended?(!DiagnosticsOpen068(state)||!string.IsNullOrEmpty(state.ServiceRecoveryError47)):state.Status!="Running"&&state.Status!="Queued")return false;
   DateTimeOffset started,updated;if(!DateTimeOffset.TryParse(state.Started,out started)||!DateTimeOffset.TryParse(state.Updated,out updated)||DateTimeOffset.UtcNow-updated<TimeSpan.FromMinutes(2))return false;
   try{
    DateTime boot=DateTime.MinValue;using(var q=new ManagementObjectSearcher("SELECT LastBootUpTime FROM Win32_OperatingSystem"))foreach(ManagementObject os in q.Get())boot=ManagementDateTimeConverter.ToDateTime((string)os["LastBootUpTime"]).ToUniversalTime();
    bool afterBoot=boot>started.UtcDateTime;
    bool diagnosis=DiagnosticsOpen068(state);
    if(ended&&(!DateTimeOffset.TryParse(state.Ended,out var end)||end.UtcDateTime>=boot||
       (!string.IsNullOrEmpty(state.DiagnosticStarted)&&(!DateTimeOffset.TryParse(state.DiagnosticStarted,out var diag)||diag.UtcDateTime>=boot))))return false;
    if(diagnosis&&(!afterBoot||boot<=updated.UtcDateTime))return false;
    // Within the same boot, require a known executor identity and update operation
    // or an explicitly protected built-in service/cache step.
    // Unknown arbitrary scripts may have detached children and stay blocked.
    if(!afterBoot&&((!state.HasUpdateSteps&&!IsProtectedInterruptedStep47(Path.GetDirectoryName(file),state))||state.ExecutorPid37<=0||string.IsNullOrEmpty(state.ExecutorStarted37)))return false;
    if(state.ExecutorPid37>0){try{using(var executor=Process.GetProcessById(state.ExecutorPid37)){if(!executor.HasExited&&executor.StartTime.ToUniversalTime().ToString("o")==state.ExecutorStarted37)return false;}}catch(ArgumentException){}catch{return false;}}
    string folder=Path.GetDirectoryName(file);
    using(var q=new ManagementObjectSearcher("SELECT CommandLine FROM Win32_Process WHERE Name='DomainConsole.Agent.exe'"))foreach(ManagementObject p in q.Get()){var command=p["CommandLine"] as string;if(command==null||command.IndexOf(folder,StringComparison.OrdinalIgnoreCase)>=0)return false;}
    dynamic scheduler=Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service"));scheduler.Connect();dynamic root=scheduler.GetFolder("\\");if(TaskPresent063((object)scheduler,state.Id,true))return false;
    if(ended){
     if(File.Exists(Path.Combine(folder,"restore060.flag"))||File.Exists(Path.Combine(folder,"service-original.json"))||
        (File.GetAttributes(file)&FileAttributes.ReparsePoint)!=0)return false;
     var snapshot=File.ReadAllText(file);
     var current=Json.Deserialize<RemoteState>(snapshot);
     var spec=Json.Deserialize<RemoteJob>(File.ReadAllText(Path.Combine(folder,"job.json")));
     var owner=ReadControl37();
     if(!owner.JobIds.Contains(state.Id)||spec.Id!=state.Id||spec.ConsoleId37!=owner.OwnerId||spec.PlanId37!=owner.PlanId||
        Job.ConsoleId37!=owner.OwnerId||Json.Serialize(current)!=Json.Serialize(state))return false;
     current.DiagnosticStatus="Failed";current.DiagnosticEnded=DateTime.UtcNow.ToString("o");
     current.DiagnosticError="Диагностика прервана перезагрузкой Windows";
     var staging=file+"."+Guid.NewGuid()+".tmp";
     try{
      File.WriteAllText(staging,Json.Serialize(current));
      if(File.ReadAllText(file)!=snapshot)return false;
      File.Replace(staging,file,file+".before-diagnostic-"+Guid.NewGuid()+".bak");
     }finally{if(File.Exists(staging))File.Delete(staging);}
     return true;
    }
    if(InstallerBusy37())return false;
    if(!RecoverInterruptedServices47(folder))return false;
    string original=File.ReadAllText(file),backup=file+".interrupted46.bak";
    if((File.GetAttributes(file)&FileAttributes.ReparsePoint)!=0)return false;
    if(File.Exists(backup)){
     if((File.GetAttributes(backup)&FileAttributes.ReparsePoint)!=0||File.ReadAllText(backup)!=original)return false;
    }else{
     string backupTemp=backup+"."+Guid.NewGuid()+".tmp";
     try{File.WriteAllText(backupTemp,original);File.Move(backupTemp,backup);}finally{if(File.Exists(backupTemp))File.Delete(backupTemp);}
    }
    var confirmed=Json.Deserialize<RemoteState>(original);
    if(confirmed.Id!=state.Id||confirmed.Updated!=state.Updated||confirmed.Status!=state.Status||!string.IsNullOrEmpty(confirmed.Ended)||
       confirmed.RestoreStatus!=state.RestoreStatus||confirmed.DiagnosticStatus!=state.DiagnosticStatus||File.ReadAllText(file)!=original)return false;
    state=confirmed;
    if(diagnosis){state.DiagnosticStatus="Failed";state.DiagnosticError="Сбор прерван перезагрузкой";}
    state.Status="InterventionRequired";state.Ended=DateTime.UtcNow.ToString("o");state.Updated=state.Ended;state.StageEnded=state.Ended;
    state.Error="DC_INTERRUPTED46: "+(afterBoot?"Исполнитель прерван до новой загрузки Windows.":"Исполнитель отсутствует, задача не выполняется, конечный результат не сохранён.")+" Результат операции неизвестен; повторная установка автоматически не запускается. Выполните свежую проверку результата.";
    string temp=file+"."+Guid.NewGuid()+".tmp";try{File.WriteAllText(temp,Json.Serialize(state));File.Replace(temp,file,null);}finally{if(File.Exists(temp))File.Delete(temp);}return true;
   }catch{return false;}
  }
 }
}
