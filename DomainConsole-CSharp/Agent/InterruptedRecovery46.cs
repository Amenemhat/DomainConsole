using System;
using System.IO;
using System.Diagnostics;
using System.Management;
using DomainConsole.Shared;
namespace DomainConsole.Agent {
 internal static partial class Program {
  // Called only while Coordination37 is held. This reconciles bookkeeping, never
  // retries an update, kills a process, or treats a missing result as success.
  static bool RecoverInterrupted46(string file,RemoteState state){
   if(!controlHeld46||state==null||!string.IsNullOrEmpty(state.Ended)||state.Status!="Running"&&state.Status!="Queued"||state.RestoreStatus=="Pending"||state.RestoreStatus=="InterventionRequired")return false;
   DateTimeOffset started,updated;if(!DateTimeOffset.TryParse(state.Started,out started)||!DateTimeOffset.TryParse(state.Updated,out updated)||DateTimeOffset.UtcNow-updated<TimeSpan.FromMinutes(2))return false;
   try{
    DateTime boot=DateTime.MinValue;using(var q=new ManagementObjectSearcher("SELECT LastBootUpTime FROM Win32_OperatingSystem"))foreach(ManagementObject os in q.Get())boot=ManagementDateTimeConverter.ToDateTime((string)os["LastBootUpTime"]).ToUniversalTime();
    bool afterBoot=boot>started.UtcDateTime;
    bool diagnosis=state.DiagnosticStatus=="Pending"||state.DiagnosticStatus=="Running";
    if(diagnosis&&(!afterBoot||boot<=updated.UtcDateTime))return false;
    // Within the same boot, require a known executor identity and update operation
    // or an explicitly protected built-in service/cache step.
    // Unknown arbitrary scripts may have detached children and stay blocked.
    if(!afterBoot&&((!state.HasUpdateSteps&&!IsProtectedInterruptedStep47(Path.GetDirectoryName(file),state))||state.ExecutorPid37<=0||string.IsNullOrEmpty(state.ExecutorStarted37)))return false;
    if(state.ExecutorPid37>0){try{using(var executor=Process.GetProcessById(state.ExecutorPid37)){if(!executor.HasExited&&executor.StartTime.ToUniversalTime().ToString("o")==state.ExecutorStarted37)return false;}}catch(ArgumentException){}catch{return false;}}
    string folder=Path.GetDirectoryName(file);
    using(var q=new ManagementObjectSearcher("SELECT CommandLine FROM Win32_Process WHERE Name='DomainConsole.Agent.exe'"))foreach(ManagementObject p in q.Get()){var command=p["CommandLine"] as string;if(command==null||command.IndexOf(folder,StringComparison.OrdinalIgnoreCase)>=0)return false;}
    dynamic scheduler=Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service"));scheduler.Connect();dynamic root=scheduler.GetFolder("\\");if(TaskPresent063((object)scheduler,state.Id,true))return false;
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
