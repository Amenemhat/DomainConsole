using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
using System.Management;
using DomainConsole.Shared;
namespace DomainConsole.Agent {
 internal static partial class Program {
  static string Root060=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),"DomainConsoleCSharp");
  static bool Real060(string path)=>!File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint);
  static int Maintenance060(){
   var root=Root060;
   if(!Directory.Exists(root)||!Real060(root))return 2;
   using(var gate=new Mutex(false,@"Global\DomainConsoleCSharp.Maintenance060")){
    try{if(!gate.WaitOne(0))return 0;}catch(AbandonedMutexException){}
    try{
     foreach(var dir in Directory.EnumerateDirectories(root)){
      if(!Guid.TryParseExact(Path.GetFileName(dir),"D",out var id)||!Real060(dir))continue;
      var marker=Path.Combine(dir,"restore060.flag");
      if(!File.Exists(marker))continue;
      try{
       if(!Real060(marker)||!File.Exists(Path.Combine(dir,"shared060.flag"))||
          !new[]{"job.json","status.json","original.json"}.All(x=>Real060(Path.Combine(dir,x))))continue;
       using(var q=new ManagementObjectSearcher("SELECT LastBootUpTime FROM Win32_OperatingSystem"))
       using(var rows=q.Get()){
        var boot=ManagementDateTimeConverter.ToDateTime((string)rows.Cast<ManagementObject>().Single()["LastBootUpTime"]);
        if(File.GetLastWriteTimeUtc(marker)>=boot.ToUniversalTime())continue;
       }
       Folder=dir;
       Job=Json.Deserialize<RemoteJob>(File.ReadAllText(FilePath("job.json")));
       State=Json.Deserialize<RemoteState>(DomainConsole.Shared.Readiness231.ReadText061(FilePath("status.json")));
       if(Job.Id!=id.ToString()||State.Id!=Job.Id||!Job.MicrosoftSource)continue;
       if(State.RestoreStatus=="Restored"){File.Delete(marker);continue;}
       if(State.RestoreStatus!="Pending"&&State.RestoreStatus!="InterventionRequired")continue;
       Restore();
      }catch(Exception e){Console.Error.WriteLine(e.Message);}
     }
     return ClientCleanup.Run(root);
    }finally{gate.ReleaseMutex();}
   }
  }
  // The scheduler accepts an opaque ID. Only the embedded BITS operation can run here.
  static dynamic Shell060(){
   var psType=Type.GetType("System.Management.Automation.PowerShell, System.Management.Automation, Version=3.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35",true);
   return psType.GetMethod("Create",Type.EmptyTypes).Invoke(null,null);
  }
  static int Snapshot060(string id){
   if(!Guid.TryParseExact(id,"D",out _))return 2;
   var dir=Path.Combine(Root060,"Snapshot41");
   if(!Real060(Root060)||!Real060(dir))return 2;
   var runFile=Path.Combine(dir,"run.json");
   if(!Real060(runFile)||DateTime.UtcNow-File.GetLastWriteTimeUtc(runFile)>TimeSpan.FromSeconds(45))return 2;
   var meta=Json.Deserialize<Dictionary<string,object>>(File.ReadAllText(runFile));
   if((string)meta["Id"]!=id||!(bool)meta["Dispatcher060"]||(bool)meta["Accounted"])return 2;
   using(var limit=new Timer(_=>Environment.Exit(124),null,60000,Timeout.Infinite)){
    var manifest=Json.Deserialize<Dictionary<string,object>>(File.ReadAllText(Path.Combine(dir,"package43.json")));
    string script;
    using(var reader=new StreamReader(typeof(Program).Assembly.GetManifestResourceStream("Compact060.ps1")))script=reader.ReadToEnd();
    script=script.Replace("$path=$PSScriptRoot","$path='"+dir.Replace("'","''")+"'");
    foreach(string part in new[]{"Reboot","Activity"}){
     var file=Path.Combine(dir,part+".ps1");
     if(!Real060(file))return 2;
     var code=File.ReadAllText(file);
     using(var sha=System.Security.Cryptography.SHA256.Create()){
      var hash=BitConverter.ToString(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(code))).Replace("-","");
      if(!hash.Equals((string)manifest[part],StringComparison.OrdinalIgnoreCase))return 2;
     }
    }
    dynamic ps=Shell060();
    try{ps.AddScript(script);ps.Invoke();return ps.HadErrors?1:0;}finally{ps.Dispose();}
   }
  }
  static int Bits060(string key){
   if(!Guid.TryParseExact(key,"N",out _))return 2;
   var dir=Path.Combine(Root060,"BitsControl187");
   var input=Path.Combine(dir,key+".request");
   var output=Path.Combine(dir,key+".reply");
   if(!Real060(Root060)||!Real060(dir)||!Real060(input)||File.Exists(output)||
      new FileInfo(input).Length>262144||DateTime.UtcNow-File.GetLastWriteTimeUtc(input)>TimeSpan.FromSeconds(45))return 2;
   using(var limit=new Timer(_=>Environment.Exit(124),null,40000,Timeout.Infinite)){
    try{
     string json=File.ReadAllText(input);File.Delete(input);
     string script;
     using(var reader=new StreamReader(typeof(Program).Assembly.GetManifestResourceStream("Bits060.ps1")))script=reader.ReadToEnd();
     dynamic ps=Shell060();
     try{
      ps.AddScript(Readiness231.SidScript+Readiness231.ServicingScript+"\n"+script.Replace("@@REQUEST@@","'"+json.Replace("'","''")+"'"));
      var result=ps.Invoke();
      if(result.Count!=1)throw new IOException("Операция BITS не вернула единственный ответ.");
      File.WriteAllText(output+".tmp",result[0].ToString());
      File.Move(output+".tmp",output);
     }finally{ps.Dispose();}
     return 0;
    }catch(Exception ex){File.WriteAllText(output+".error",ex.GetBaseException().Message);return 1;}
   }
  }
 }
}
