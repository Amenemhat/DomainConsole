using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Management;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using DomainConsole.Shared;
namespace DomainConsole.Agent {
 internal sealed class ClientCleanup {
  static readonly JavaScriptSerializer Json=new JavaScriptSerializer();
  public static bool Finished(RemoteState state){return state!=null&&DateTimeOffset.TryParse(state.Ended,out _)&&new[]{"Completed","CompletedWithErrors","Failed","Cancelled","VerifiedAfterReboot","InterventionRequired"}.Contains(state.Status)&&state.DiagnosticStatus!="Pending"&&state.DiagnosticStatus!="Running"&&state.DiagnosticStatus!="LegacyRunning"&&state.RestoreStatus!="Pending"&&state.RestoreStatus!="InterventionRequired"&&!state.RebootRequired;}
  static string Hash(string path){using(var sha=System.Security.Cryptography.SHA256.Create())using(var input=File.Open(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))return BitConverter.ToString(sha.ComputeHash(input)).Replace("-","");}
  static bool NoLinks(string path){foreach(var item in Directory.GetFileSystemEntries(path)){if(!Safe(item))return false;if(Directory.Exists(item)&&!NoLinks(item))return false;}return true;}
  static bool Safe(string path)=>!File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint);
  // Keep the idle fallback until this exact registered binary has returned a complete SYSTEM snapshot.
  static bool ConfirmedMigration062(string dir,Dictionary<string,string> refs){
   try{
    string registered;
    if(!refs.TryGetValue("DomainConsoleCSharp-Maintenance",out registered)||!Safe(dir))return false;
    string file=Path.Combine(dir,"result.json"),run=Path.Combine(dir,"run.json");
    if(!File.Exists(file)||!File.Exists(run)||!Safe(file)||!Safe(run)||new FileInfo(file).Length>2097152)return false;
    var bundle=Json.Deserialize<Dictionary<string,object>>(File.ReadAllText(file));
    var meta=Json.Deserialize<Dictionary<string,object>>(File.ReadAllText(run));
    return (bool)meta["Dispatcher060"]&&(string)bundle["Id"]==(string)meta["Id"]&&(bool)bundle["Complete"]&&
     (bool)bundle["Healthy"]&&(string)bundle["PrincipalSid061"]=="S-1-5-18"&&
     string.Equals((string)bundle["Executor062"],registered,StringComparison.OrdinalIgnoreCase);
   }catch{return false;}
  }
  public static int Run(string root){root=Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar);if(!Directory.Exists(root)||!Safe(root))return 2;var report=new List<string>();
   try{CacheCleanup31.Run(root);bool unknown060=false;var active=new List<string>();var binaries=new HashSet<string>(StringComparer.OrdinalIgnoreCase);using(var query=new ManagementObjectSearcher("SELECT ExecutablePath,CommandLine FROM Win32_Process WHERE Name='DomainConsole.Agent.exe'"))using(var processes=query.Get()){foreach(ManagementObject process in processes){active.Add((string)process["CommandLine"]??"");var exe=(string)process["ExecutablePath"];if(!string.IsNullOrEmpty(exe))binaries.Add(exe);else unknown060=true;if(string.IsNullOrWhiteSpace((string)process["CommandLine"]))unknown060=true;}}
    dynamic scheduler=Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service"));scheduler.Connect();dynamic folder=scheduler.GetFolder("\\");dynamic tasks=folder.GetTasks(1);var refs=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);var running=new HashSet<string>(StringComparer.OrdinalIgnoreCase);for(int i=1;i<=tasks.Count;i++){dynamic task=tasks.Item(i);string name=task.Name;try{dynamic action=task.Definition.Actions.Item(1);string exe=action.Path;string args=action.Arguments;if(exe!=null&&Path.GetFullPath(exe).StartsWith(root+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)&&Path.GetFileName(exe).Equals("DomainConsole.Agent.exe",StringComparison.OrdinalIgnoreCase)){refs[name]=exe;if((int)task.State==4)running.Add(name);}}catch{if(name.StartsWith("DomainConsoleCSharp-",StringComparison.Ordinal))throw;}}
    foreach(var legacyName in new[]{"Snapshot41","ManualReboot59","BitsControl187"}){
     var name="DomainConsoleCSharp-"+legacyName;
     if(!Path.GetFullPath(root).Equals(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),"DomainConsoleCSharp"),StringComparison.OrdinalIgnoreCase))continue;
     try{
      dynamic task=folder.GetTask(name);
      var dir=Path.Combine(root,legacyName);
      if(legacyName=="Snapshot41"&&!ConfirmedMigration062(dir,refs))continue;
      if(!Directory.Exists(dir)||!Safe(dir)||!Safe(root)||Directory.EnumerateFileSystemEntries(dir).Any(item=>!Safe(item))||task.Definition.Actions.Count!=1||task.Definition.Triggers.Count!=0||
         (int)task.State!=3||task.GetInstances(0).Count!=0)continue;
      dynamic action=task.Definition.Actions.Item(1);
      string user=task.Definition.Principal.UserId;
      if(!Readiness231.IsSystem061(user))continue;
      var args="-NoLogo -NoProfile -NonInteractive -ExecutionPolicy Bypass -File \""+Path.Combine(dir,"collect.ps1")+"\"";
      if(!string.Equals((string)action.Arguments,args,StringComparison.OrdinalIgnoreCase)||
         !string.Equals((string)action.Path,Path.Combine(Environment.SystemDirectory,@"WindowsPowerShell\v1.0\powershell.exe"),StringComparison.OrdinalIgnoreCase))continue;
      using(var gate=File.Open(Path.Combine(dir,"admission.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None)){
       if((int)task.State==3&&task.GetInstances(0).Count==0){folder.DeleteTask(name,0);report.Add("Удалено прежнее задание "+name);}
      }
     }catch(FileNotFoundException){}catch(System.Security.Principal.IdentityNotMappedException){report.Add(name+" · не удалось определить SID владельца");}catch(ArgumentException){report.Add(name+" · неверный SID владельца");}catch(System.Runtime.InteropServices.COMException){}catch(IOException){}
    }
    var controlFile=Path.Combine(root,"control37.json");if(File.Exists(controlFile)){var control=Json.Deserialize<ControlRecord37>(File.ReadAllText(controlFile));if(control!=null&&control.OwnerId.Length>0&&control.AgentPath37.Length>0)binaries.Add(control.AgentPath37);}
    int copiedDays=7,uncopiedDays=30;var config=Path.Combine(root,"retention.json");if(File.Exists(config)){dynamic values=Json.DeserializeObject(File.ReadAllText(config));copiedDays=Math.Max(1,Math.Min(365,(int)values["CopiedDays"]));uncopiedDays=Math.Max(copiedDays,Math.Min(365,(int)values["UncopiedDays"]));}
    using(var controlGate=new System.Threading.Mutex(false,@"Global\DomainConsoleCSharp.Coordination37")){bool owns=false;try{try{owns=controlGate.WaitOne(1000);}catch(System.Threading.AbandonedMutexException){owns=true;}if(owns&&!unknown060&&File.Exists(controlFile)){var control=Json.Deserialize<ControlRecord37>(File.ReadAllText(controlFile));if(control.PlanId.Length==0&&control.JobIds.Count>0&&control.JobIds.All(id=>{var path=Path.Combine(root,id,"status.json");return File.Exists(path)&&Finished(Json.Deserialize<RemoteState>(File.ReadAllText(path)))&&!active.Any(cmd=>cmd.IndexOf(Path.Combine(root,id),StringComparison.OrdinalIgnoreCase)>=0);})){File.WriteAllText(controlFile,Json.Serialize(new ControlRecord37()));}}}finally{if(owns)controlGate.ReleaseMutex();}}
    var held060=File.Exists(controlFile)?new HashSet<string>(Json.Deserialize<ControlRecord37>(File.ReadAllText(controlFile)).JobIds,StringComparer.OrdinalIgnoreCase):new HashSet<string>();
    if(!unknown060)foreach(var path in Directory.GetDirectories(root)){Guid id;if(!Guid.TryParseExact(Path.GetFileName(path),"D",out id)||!Safe(path))continue;try{var statePath=Path.Combine(path,"status.json");var jobPath=Path.Combine(path,"job.json");if(!File.Exists(statePath)||!File.Exists(jobPath))continue;var state=Json.Deserialize<RemoteState>(Readiness231.ReadText061(statePath));var job=Json.Deserialize<RemoteJob>(File.ReadAllText(jobPath));if(!Safe(statePath)||!Safe(jobPath)||File.Exists(Path.Combine(path,"restore060.flag"))||state.Id!=id.ToString()||job.Id!=id.ToString()||!Finished(state)||active.Any(s=>s.IndexOf(path,StringComparison.OrdinalIgnoreCase)>=0))continue;var main="DomainConsoleCSharp-"+id;var recovery=new[]{"DomainConsoleCSharp-Restore-"+id,"DomainConsoleCSharp-Verify-"+id};if(recovery.Any(refs.ContainsKey)||running.Contains(main))continue;     DateTimeOffset ended;if(!DateTimeOffset.TryParse(state.Ended,out ended))continue;bool validAck=false;int days=uncopiedDays;var ack=Path.Combine(path,"archived.json");if(File.Exists(ack)){var values=Json.Deserialize<Dictionary<string,string>>(File.ReadAllText(ack));DateTimeOffset saved;if(values.ContainsKey("StateHash")&&values["StateHash"]==Hash(statePath)&&values.ContainsKey("SavedUtc")&&DateTimeOffset.TryParse(values["SavedUtc"],out saved)){validAck=true;ended=saved;days=copiedDays;}}
     if(held060.Contains(state.Id))continue;
     if(state.Status=="InterventionRequired"&&(!validAck||!string.IsNullOrEmpty(state.ServiceRecoveryError47)||
       Json.Deserialize<Dictionary<string,string>>(File.ReadAllText(ack))["StateHash"]!=Hash(statePath)||
       File.Exists(controlFile)&&Json.Deserialize<ControlRecord37>(File.ReadAllText(controlFile)).JobIds.Contains(state.Id))){
       report.Add("Защищён результат для разбора "+state.Id+" · байт "+new FileInfo(statePath).Length);continue;
     }
if(refs.ContainsKey(main)){
      dynamic legacyTask=folder.GetTask(main);
      if(legacyTask.Definition.Actions.Count!=1||legacyTask.GetInstances(0).Count!=0||
        !string.Equals((string)legacyTask.Definition.Actions.Item(1).Arguments,"run \""+path+"\"",StringComparison.OrdinalIgnoreCase)||
        !Readiness231.IsSystem061((string)legacyTask.Definition.Principal.UserId))continue;
      folder.DeleteTask(main,0);refs.Remove(main);report.Add("Удалено завершённое задание "+id);}
     var legacy=Path.Combine(path,"DomainConsole.Agent.exe");if(File.Exists(legacy)&&!binaries.Contains(legacy)&&!refs.Values.Contains(legacy,StringComparer.OrdinalIgnoreCase)){File.Delete(legacy);report.Add("Удалена лишняя копия агента "+id);}
     if(DateTimeOffset.UtcNow-ended>TimeSpan.FromDays(days)){// refuse any nested reparse points, including files
      if(!NoLinks(path)){report.Add("Пропущена папка с ссылками "+id);continue;}Directory.Delete(path,true);report.Add("Удалены истёкшие журналы "+id);}
    }catch(Exception ex){report.Add(Path.GetFileName(path)+": "+ex.Message);}}
    var cache=Path.Combine(root,"Agent");if(!unknown060&&Directory.Exists(cache)&&Safe(cache)){foreach(var path in Directory.GetDirectories(cache)){if(!Regex.IsMatch(Path.GetFileName(path),"^[0-9a-f]{64}$")||!Safe(path))continue;var exe=Path.Combine(path,"DomainConsole.Agent.exe");
      foreach(var item in Directory.EnumerateFiles(path,"DomainConsole.Agent.exe.*.tmp")){
       if(Regex.IsMatch(Path.GetFileName(item),@"^DomainConsole\.Agent\.exe\.[0-9a-f-]{36}\.tmp$")&&Safe(item)&&File.GetLastWriteTimeUtc(item)<DateTime.UtcNow.AddDays(-2)){
        using(var free=File.Open(item,FileMode.Open,FileAccess.Read,FileShare.None)){}
        File.Delete(item);
       }
      }
      if(!Directory.EnumerateFileSystemEntries(path).Any()&&Directory.GetLastWriteTimeUtc(path)<DateTime.UtcNow.AddDays(-2)){
       Directory.Delete(path,false);continue;
      }
      if(binaries.Contains(exe)||refs.Values.Contains(exe,StringComparer.OrdinalIgnoreCase))continue;if(!File.Exists(exe)||!Safe(exe)||Directory.GetFileSystemEntries(path).Length!=1||
       File.GetLastWriteTimeUtc(exe)>DateTime.UtcNow.AddMinutes(-10)||!Hash(exe).Equals(Path.GetFileName(path),StringComparison.OrdinalIgnoreCase))continue;
      File.Delete(exe);Directory.Delete(path,false);report.Add("Удалена неиспользуемая версия агента "+Path.GetFileName(path));}}
    var bits=Path.Combine(root,"BitsControl187");
    if(Directory.Exists(bits)&&Safe(bits))foreach(var path in Directory.EnumerateFiles(bits).Where(x=>Regex.IsMatch(Path.GetFileName(x),@"^[0-9a-f]{32}\.(request|reply(\.error|\.tmp)?)$")).Take(128)){
     if(Safe(path)&&File.GetLastWriteTimeUtc(path)<DateTime.UtcNow.AddDays(-1))File.Delete(path);
    }
    File.WriteAllText(Path.Combine(root,"cleanup-last.log"),DateTimeOffset.UtcNow.ToString("o")+Environment.NewLine+string.Join(Environment.NewLine,report));return 0;
   }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
  }
  public static int Smoke(string root){Directory.CreateDirectory(root);var ids=new List<string>();Func<string,int,string,string,string> create=(status,days,diagnostic,restore)=>{var id=Guid.NewGuid().ToString();ids.Add(id);var folder=Path.Combine(root,id);Directory.CreateDirectory(folder);File.WriteAllText(Path.Combine(folder,"job.json"),Json.Serialize(new RemoteJob{Id=id}));File.WriteAllText(Path.Combine(folder,"status.json"),Json.Serialize(new RemoteState{Id=id,Status=status,Ended=DateTime.UtcNow.AddDays(-days).ToString("o"),DiagnosticStatus=diagnostic,RestoreStatus=restore}));File.WriteAllText(Path.Combine(folder,"result.out"),"PRESERVE_RESULT");File.WriteAllText(Path.Combine(folder,"DomainConsole.Agent.exe"),"legacy");return folder;};
   var expired=create("Completed",40,"Completed","NotRequested");var fresh=create("Completed",1,"NotRequested","NotRequested");var active=create("Running",40,"NotRequested","NotRequested");var diagnostic=create("Completed",40,"Running","NotRequested");var recovery=create("Completed",40,"Completed","Pending");var reboot=create("AwaitingReboot",40,"Completed","NotRequested");var copied=create("Failed",2,"Completed","NotRequested");File.WriteAllText(Path.Combine(copied,"archived.json"),Json.Serialize(new Dictionary<string,string>{{"SavedUtc",DateTime.UtcNow.AddDays(-10).ToString("o")},{"StateHash",Hash(Path.Combine(copied,"status.json"))}}));var outside=Path.Combine(root,"outside");Directory.CreateDirectory(outside);File.WriteAllText(Path.Combine(outside,"sentinel"),"KEEP");var linked=create("Completed",40,"Completed","NotRequested");using(var process=ProcessStart("cmd.exe","/c mklink /J \""+Path.Combine(linked,"link")+"\" \""+outside+"\"")){process.WaitForExit();if(process.ExitCode!=0)throw new Exception("Cannot create junction fixture");}
   var review=create("InterventionRequired",40,"NotRequested","NotRequested");
   var archivedReview=create("InterventionRequired",40,"NotRequested","NotRequested");
   File.WriteAllText(Path.Combine(archivedReview,"archived.json"),Json.Serialize(new Dictionary<string,string>{{"SavedUtc",DateTime.UtcNow.AddDays(-15).ToString("o")},{"StateHash",Hash(Path.Combine(archivedReview,"status.json"))}}));
   var cache060=Path.Combine(root,"Agent");
   Directory.CreateDirectory(cache060);
   string Copy060(string label){
    var stage=Path.Combine(cache060,Guid.NewGuid().ToString("N"));
    File.WriteAllText(stage,label);
    var dir=Path.Combine(cache060,Hash(stage).ToLowerInvariant());Directory.CreateDirectory(dir);
    var file=Path.Combine(dir,"DomainConsole.Agent.exe");File.Move(stage,file);
    File.SetLastWriteTimeUtc(file,DateTime.UtcNow.AddDays(-3));
    return file;
   }
   string retired060=Copy060("retired"),protected060=Copy060("protected"),bad060=Copy060("bad");
   File.WriteAllText(Path.Combine(Path.GetDirectoryName(protected060),"local.txt"),"KEEP");
   File.AppendAllText(bad060,"changed");File.SetLastWriteTimeUtc(bad060,DateTime.UtcNow.AddDays(-3));
   if(Run(root)!=0)throw new Exception("Cleanup failed");
   if(File.Exists(retired060)||!File.Exists(protected060)||!File.Exists(bad060))throw new Exception("Agent version cleanup guard failed");
   if(!Directory.Exists(review)||Directory.Exists(archivedReview))throw new Exception("Intervention archive protection failed");if(Directory.Exists(expired)||Directory.Exists(copied)||!Directory.Exists(fresh)||File.Exists(Path.Combine(fresh,"DomainConsole.Agent.exe"))||!File.Exists(Path.Combine(fresh,"result.out"))||!Directory.Exists(active)||!Directory.Exists(diagnostic)||!Directory.Exists(recovery)||!Directory.Exists(reboot)||!Directory.Exists(linked)||!File.Exists(Path.Combine(outside,"sentinel")))throw new Exception("Retention/active/recovery/junction protection failed");Console.WriteLine("Cleanup age, archives, legacy binaries, active diagnostics, reboot/recovery and junction protection passed.");return 0;
  }
  static System.Diagnostics.Process ProcessStart(string exe,string arguments){return System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(exe,arguments){UseShellExecute=false,CreateNoWindow=true});}
  public static void RemoveLaunchTask(string id){try{dynamic scheduler=Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service"));scheduler.Connect();scheduler.GetFolder("\\").DeleteTask("DomainConsoleCSharp-"+id,0);}catch{}}
 }
}

