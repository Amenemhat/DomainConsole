using System.Diagnostics;
using System.IO;
using System.Security;
using System.Text.Json;
using System.Runtime.InteropServices;
using DomainConsole;
using DomainConsole.Shared;

// Only used on the ephemeral test VM. Neither build gets a production client list.
if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true")throw new InvalidOperationException();
using var secret=new SecureString();
foreach(char c in Console.ReadLine()!)secret.AppendChar(c);
const string address="127.0.0.1";
ConnectionStore.SetCredential(address,false,args[0],secret);
var target=new TargetRecord{Host="sample.fixture.invalid",ConnectionSnapshot=true,ConnectionAddress=address,
 ConnectionIdentity=args[1],ConnectionName=Environment.MachineName,ConnectionAuth="Specific"};
var service=new RemoteService();
string log=Path.Combine(AppContext.BaseDirectory,"poll-network43.txt");
if(File.Exists(log))File.Delete(log);
Environment.SetEnvironmentVariable("DOMAINCONSOLE_PAUSE_SMOKE43","1");
var root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),"DomainConsoleCSharp","Snapshot41");
var workers=new Dictionary<int,(string name,long ticks,ulong io)>();
var ids=new HashSet<string>();
long peak=0;int peakPs=0,peakAgent=0,peakWsm=0;
void Sample(){
 long ram=0;int ps=0,agent=0,wsm=0;
 foreach(string name in new[]{"powershell","wsmprovhost","DomainConsole.Agent"}){
  foreach(var p in Process.GetProcessesByName(name)){
   using(p)try{
    if(name=="powershell")ps++;else if(name=="wsmprovhost")wsm++;else agent++;
    ram+=p.WorkingSet64;
    ulong io=Native.GetProcessIoCounters(p.Handle,out var v)?v.readBytes+v.writeBytes:0;
    workers[p.Id]=(name,p.TotalProcessorTime.Ticks,io);
   }catch(Exception ex) when(ex is InvalidOperationException or System.ComponentModel.Win32Exception){}
  }
 }
 peak=Math.Max(peak,ram);peakPs=Math.Max(peakPs,ps);peakWsm=Math.Max(peakWsm,wsm);peakAgent=Math.Max(peakAgent,agent);
 try{
  using var json=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"run.json")).TrimStart('\uFEFF'));
  var id=json.RootElement.GetProperty("Id").GetString();if(id!=args[2])ids.Add(id);
 }catch(Exception e) when(e is IOException or JsonException){}
}
Sample();
var initial=workers.ToDictionary(x=>x.Key,x=>x.Value);
using var cancel=new CancellationTokenSource(500);
var clock=Stopwatch.StartNew();
var first=service.LiveUpdates(target,cancel.Token);
var others=Enumerable.Range(0,12).Select(_=>service.LiveUpdates(target)).ToArray();
var group=Task.WhenAll(others);
while(!group.IsCompleted){Sample();await Task.Delay(150);}
var results=await group;
try{await first;throw new Exception("Test reader did not detach");}catch(OperationCanceledException){}
for(int i=0;i<12;i++){
 var cached=await service.LiveUpdates(target);
 if(cached.CollectedUtc!=results[0].CollectedUtc)throw new Exception("Cache miss during immediate reread");
}
Sample();
var count=File.ReadAllLines(log).Length;
if(results.Select(r=>r.CollectedUtc).Distinct().Count()!=1||results[0].CollectedUtc.Length==0||
 ids.Count!=1||peakAgent>0||count>5)throw new Exception($"Unexpected runs {ids.Count}, requests {count}, agents {peakAgent}");
var obj=new{version=typeof(RemoteService).Assembly.GetName().Version!.ToString(),readers=25,requests=count,runs=ids.Count,
 elapsedMs=clock.ElapsedMilliseconds,peakPs,peakAgent,peakWsm,peakMiB=peak/1048576,
 psStarts=workers.Count(x=>x.Value.name=="powershell"&&!initial.ContainsKey(x.Key)),
 cpuMs=workers.Sum(x=>Math.Max(0,x.Value.ticks-initial.GetValueOrDefault(x.Key).ticks))/10000,
 sampledIoBytes=workers.Sum(x=>Math.Max(0,(long)x.Value.io-(long)initial.GetValueOrDefault(x.Key).io)),
 limitation=results[0].Limitation};
Console.WriteLine(JsonSerializer.Serialize(obj));
File.WriteAllText(args[3],JsonSerializer.Serialize(obj));
static class Native {
 [StructLayout(LayoutKind.Sequential)] public struct IO {public ulong reads,writes,others,readBytes,writeBytes,otherBytes;}
 [DllImport("kernel32.dll")]public static extern bool GetProcessIoCounters(IntPtr process,out IO info);
}
