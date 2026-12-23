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
var password=Console.ReadLine()!;
foreach(char c in password)secret.AppendChar(c);
const string address="127.0.0.1";
ConnectionStore.SetCredential(address,false,args[0],secret);
var target=new TargetRecord{Host="sample.fixture.invalid",ConnectionSnapshot=true,ConnectionAddress=address,
 ConnectionIdentity=args[1],ConnectionName=Environment.MachineName,ConnectionAuth="Specific"};
var service=new RemoteService();
string log=Path.Combine(AppContext.BaseDirectory,"poll-network43.txt");
bool slow=args.Length>4&&args[4]=="slow";
if(args.Length>4&&args[4]=="peer"){
 target.Host="alias.fixture.invalid";
 var peer=await service.LiveUpdates(target);
 File.WriteAllText(args[3],peer.CollectedUtc);
 return;
}
if(File.Exists(log))File.Delete(log);
Environment.SetEnvironmentVariable("DOMAINCONSOLE_PAUSE_SMOKE43","1");
var root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),"DomainConsoleCSharp","Snapshot41");
if(args.Length>4&&args[4]=="clean"){
 // Fresh machine: no SYSTEM task exists. Positive reboot flags remain valid,
 // missing WUA access cannot be reported as a negative or trigger auto-installation.
 var live=await service.LiveUpdates(target);
 using var fresh=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"result.json")).TrimStart('\uFEFF'));
 var record=fresh.RootElement;
 if(!record.GetProperty("Complete").GetBoolean()){
  var error=record.GetProperty("Error").GetString()!;
  if(!error.Contains("80070005")||!record.GetProperty("Reboot").GetProperty("BootUtc").GetString()!.Any()||
    record.GetProperty("Reboot").GetProperty("Required").ValueKind==JsonValueKind.False||!live.Limitation.Contains("80070005"))
   throw new Exception("Unexplained partial data: "+error);
 }
 if(File.ReadAllLines(log).Length!=1)throw new Exception("Fresh read retried unexpectedly");
 Console.WriteLine("CLEAN remote read requests=1 complete="+record.GetProperty("Complete"));
 return;
}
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
var marker=Path.Combine(root,"fixture-counts.txt");
var net=System.Net.NetworkInformation.IPGlobalProperties.GetIPGlobalProperties();
long startSegments=net.GetTcpIPv4Statistics().SegmentsSent;
Sample();
long baselineMiB=peak/1048576;
var initial=workers.ToDictionary(x=>x.Key,x=>x.Value);
if(slow){
 // Prime one existing run with slow real worker commands. The two independent readers use the production Get/Read path.
 if(File.Exists(marker))File.Delete(marker);
 string Measured(string script,int delay){
  string Prefix(string name,string cmd)=>"[IO.File]::AppendAllText('"+marker+"','"+name+"');"+cmd;
  return "Start-Sleep -Seconds "+delay+";"+script
   .Replace("$os=Get-CimInstance Win32_OperatingSystem",Prefix("M","$os=Get-CimInstance Win32_OperatingSystem"))
   .Replace("$install=@(Get-CimInstance Win32_Process",Prefix("M","$install=@(Get-CimInstance Win32_Process"))
   .Replace("foreach($proc in @(Get-CimInstance Win32_Process",Prefix("M","foreach($proc in @(Get-CimInstance Win32_Process"))
   .Replace("$installerBusy=[bool](New-Object -ComObject Microsoft.Update.Installer)",Prefix("U","$installerBusy=[bool](New-Object -ComObject Microsoft.Update.Installer)"))
   .Replace("if((New-Object -ComObject Microsoft.Update.SystemInfo)",Prefix("U","if((New-Object -ComObject Microsoft.Update.SystemInfo)"))
   .Replace("foreach($b in @(Get-BitsTransfer",Prefix("B","foreach($b in @(Get-BitsTransfer"));
 }
 string script=RemoteService.SnapshotScript42("Get",Measured(RemoteService.RebootStateScript,9),Measured(RemoteService.LiveUpdateScript,7));
 var response=await PowerShellBridge.Execute(RemoteService.SessionCode(target)+"try{Invoke-Command -Session $s -ScriptBlock {\n"+script+"\n}}finally{Remove-PSSession $s}");
 if(!response.Contains("Busy"))throw new Exception("Could not start slow collector");
}
using var cancel=new CancellationTokenSource(500);
var clock=Stopwatch.StartNew();
var first=service.LiveUpdates(target,cancel.Token);
var others=Enumerable.Range(0,12).Select(_=>service.LiveUpdates(target)).ToArray();
var group=Task.WhenAll(others);
Process? alias=null;
int partial=0;
void OnPartial(TargetRecord t,string part){if(JsonDocument.Parse(part).RootElement.GetProperty("CollectedUtc").GetString()!.Length>0)partial++;}
var hook=typeof(RemoteService).GetEvent("Partial255",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
hook?.GetAddMethod(true)!.Invoke(service,new object[]{(Action<TargetRecord,string>)OnPartial});
while(!group.IsCompleted){
 Sample();
 if(slow&&alias==null&&clock.ElapsedMilliseconds>=4300){
  var launch=new ProcessStartInfo(Environment.ProcessPath!){UseShellExecute=false,RedirectStandardInput=true};
  foreach(var a in new[]{args[0],args[1],args[2],args[3]+".peer","peer"})launch.ArgumentList.Add(a);
  alias=Process.Start(launch)!;
  alias.StandardInput.WriteLine(password);alias.StandardInput.Close();
 }
 await Task.Delay(150);
}
var results=await group;
try{await first;throw new Exception("Test reader did not detach");}catch(OperationCanceledException){}
for(int i=0;i<12;i++){
 var cached=await service.LiveUpdates(target);
 if(cached.CollectedUtc!=results[0].CollectedUtc)throw new Exception("Cache miss during immediate reread");
}
if(slow){
 if(alias==null||clock.Elapsed.TotalSeconds<18||!alias.WaitForExit(35000)||alias.ExitCode!=0||
   File.ReadAllText(args[3]+".peer")!=results[0].CollectedUtc)throw new Exception("Slow cross-console join failed");
 if(hook!=null&&partial!=1)throw new Exception("Missing or repeated early result: "+partial);
}
Sample();
var count=File.ReadAllLines(log).Length;
if(results.Select(r=>r.CollectedUtc).Distinct().Count()!=1||results[0].CollectedUtc.Length==0||
 ids.Count!=1||peakAgent>0||count>(slow?9:5))throw new Exception($"Unexpected runs {ids.Count}, requests {count}, agents {peakAgent}");
var calls=slow?File.ReadAllText(marker):"";
var obj=new{slow,partial,calls,baselineMiB,segments=net.GetTcpIPv4Statistics().SegmentsSent-startSegments,
 getBytes=System.Text.Encoding.UTF8.GetByteCount(RemoteService.SnapshotScript42(typeof(RemoteService).Assembly.GetName().Version!.Build>=9?"Shared":"Get")),
 readBytes=System.Text.Encoding.UTF8.GetByteCount(RemoteService.SnapshotScript42("Read")),
 files=Directory.GetFiles(root).Length,version=typeof(RemoteService).Assembly.GetName().Version!.ToString(),readers=25,requests=count,runs=ids.Count,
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
