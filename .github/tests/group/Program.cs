using DomainConsole;
using DomainConsole.Shared;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Diagnostics;
using System.Collections.Concurrent;
using System.Text.Json;
using System.IO;
if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true")throw new Exception();
bool candidate=typeof(RemoteService).Assembly.GetName().Version!.Build==8;
PollingControl43.Resume();
static TargetRecord Host(int index)=>new(){Host=$"queue{index}.fixture.invalid"};
static string Code(int i)=>"# DC-ENDPOINT41:"+TransportBudget41.Key(Host(i))+"\n";
var service=new RemoteService();
// No DNS requests for synthetic endpoints: route all collection factories to an in-process transport.
var flights=(ConcurrentDictionary<string,Lazy<Task<string>>>)typeof(RemoteService).GetField("snapshotFlights42",BindingFlags.NonPublic|BindingFlags.Static)!.GetValue(null)!;
long peak=0;int sends=0,current=0;int waits=0;
long started=Stopwatch.GetTimestamp();
for(int epoch=0;epoch<12;epoch++){
 var all=new List<Task<LiveUpdateActivity>>();
 var release=new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
 for(int j=0;j<401;j++){
  int i=j;
  var t=Host(i);
  var joined=new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
  flights[TransportBudget41.Key(t)]=new Lazy<Task<string>>(()=>TransportBudget41.Run(Code(i),CancellationToken.None,async ct=>{
   Interlocked.Increment(ref sends);
   int n=Interlocked.Increment(ref current);
   lock(flights)peak=Math.Max(peak,n);
   await joined.Task;
   if(i==0)await release.Task;
   await Task.Delay(12,ct);
   Interlocked.Decrement(ref current);
   return JsonSerializer.Serialize(new{Activity=new {CollectedUtc=DateTime.UtcNow.ToString("o"),InstallerRead221=true}});
  }));
  using var detach=new CancellationTokenSource();
  var removed=service.LiveUpdates(t,detach.Token);
  for(int k=0;k<6;k++)all.Add(service.LiveUpdates(t));
  detach.Cancel();joined.SetResult(true);
  try{await removed;}catch(OperationCanceledException){waits++;}
 }
 await Task.WhenAll(all.Skip(6)).WaitAsync(TimeSpan.FromSeconds(15));
 if(all[0].IsCompleted)throw new Exception("Slow client not held");
 release.TrySetResult(true);
 if((await Task.WhenAll(all)).Any(a=>!a.InstallerRead221))throw new Exception("No installer sample");
 await Task.Delay(40);
 if(sends!=(epoch+1)*401||current!=0||peak>10||flights.Count!=0)throw new Exception($"Fan out, leaked capacity or flights: {sends}/{current}/{peak}/{flights.Count}");
}
Console.WriteLine($"PASS 12 rounds of 401 logical targets, six readers + detach. {sends} admissions, {waits} detached, peak {peak}, {current} remaining, {flights.Count} flights, wall {Stopwatch.GetElapsedTime(started).TotalMilliseconds:F0} ms");
int entered=0;
var hold=new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
var occupied=new List<Task<string>>();
using(PollingControl43.Read()){
 for(int i=0;i<10;i++)occupied.Add(TransportBudget41.Run(Code(i),CancellationToken.None,t=>{entered++;return hold.Task;}));
 if(entered!=10)throw new Exception("Pool not saturated");
 using var limited=new CancellationTokenSource(250);
 var waiting=TransportBudget41.Run(Code(500),limited.Token,_=>throw new Exception("Cancelled queue sent payload"));
 try{await waiting;throw new Exception("Cancellation missed");}catch(OperationCanceledException){}
 foreach(string lane in new[]{"now-probe","now-install","now-result","control","stop195-fixture"}){
  using var manual=PollingControl43.Manual56(lane);
  var clock=Stopwatch.StartNew();
  var result=await TransportBudget41.Run(Code(0),CancellationToken.None,t=>Task.FromResult(clock.Elapsed.TotalMilliseconds.ToString("F3"))).WaitAsync(TimeSpan.FromSeconds(2));
  Console.WriteLine($"PASS {lane} local handoff {result} ms with 10/10 occupied, no wait for background");
 }
}
hold.SetResult("done");await Task.WhenAll(occupied);
using(PollingControl43.Read()){
 var until=new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
 var active=TransportBudget41.Run(Code(0),CancellationToken.None,_=>until.Task);
 int delivered=0;
 for(int i=0;i<14;i++){
  try{await TransportBudget41.Run(Code(0),CancellationToken.None,_=>{delivered++;return Task.FromResult("unexpected");});throw new Exception("Duplicate sent");}
  catch(PollWait42 busy)when(busy.Kind=="Busy"){}
 }
 until.SetResult("done");await active;
 await TransportBudget41.Run(Code(0),CancellationToken.None,_=>{delivered++;return Task.FromResult("sent");});
 if(delivered!=1)throw new Exception();
 Console.WriteLine("PASS 14 busy responses, no delivery until release, one afterwards");
}
if(!candidate)return;
var target=Host(0);
foreach(string why in new[]{"operator","disconnected","pause"}){
 using var r=PollingControl43.Read();
 var sent=new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
 var task=TransportBudget41.Run(Code(0),PollingControl43.Token,async t=>{sent.SetResult(true);await Task.Delay(8000,t);return "unexpected";});
 await sent.Task;
 if(why=="operator")TransportBudget41.CancelBackground56(target);
 if(why=="disconnected")TransportBudget41.CancelEndpoint54(target);
 if(why=="pause")PollingControl43.Pause();
 try{await task;throw new Exception("Cancellation failed: "+why);}catch(OperationCanceledException){}
 Console.WriteLine("PASS separate cancellation "+why);
}
try{await service.LiveUpdates(target);throw new Exception("Background read resumed");}catch(OperationCanceledException){}
PollingControl43.Resume();
var link=new ClientConnectionState();var at=DateTimeOffset.UtcNow;
link.Observe38(true,"",at,at);
foreach(var d in new[]{25,106,188})link.Observe38(false,d==106?"The operation was canceled.":"A task was canceled.",at.AddSeconds(d),at.AddSeconds(d));
if(link.Lost38||link.Failures38!=0||link.LastSuccess!=at)throw new Exception("Cancellation damaged link");
var listener=new TcpListener(IPAddress.Loopback,0);
listener.Start();var ep=(IPEndPoint)listener.LocalEndpoint;listener.Stop();
foreach(int d in new[]{200,232,264}){
 using var c=new TcpClient();
 try{await c.ConnectAsync(ep);throw new Exception("Unexpected external listener");}catch(SocketException ex){link.Observe38(false,ex.Message,at.AddSeconds(d),at.AddSeconds(d));}
}
if(!link.Lost38)throw new Exception("Real refusal ignored");
listener=new TcpListener(ep);listener.Start();
try{
 foreach(int d in new[]{280,300}){
  using var c=new TcpClient();await c.ConnectAsync(ep);using var accepted=await listener.AcceptTcpClientAsync();
  link.Observe38(true,"",at.AddSeconds(d),at.AddSeconds(d));
 }
}finally{listener.Stop();}
if(link.Lost38||link.Observe38(false,"stale",at,at.AddSeconds(400)))throw new Exception("Recovery or late reply failure");
Console.WriteLine("PASS loopback refusal and recovery, three cancellations, stale result, simulated event timestamps");

var flags=BindingFlags.NonPublic|BindingFlags.Static;
var copyFn=typeof(MainWindow).GetMethod("EventCopyText36",flags)!;
string Copy(IEnumerable<ClientEvent31> list)=>(string)copyFn.Invoke(null,new object[]{list})!;
var events=new List<ClientEvent31>();
foreach(string reason in new[]{"A task was canceled.","Превышено время операции подключения или чтения.","Канал занят. Команда не передана.","0x80070005 Access is denied"}){
 var ev=new ClientEvent31{Operation36="link",Kind="Warning",Text=reason,Details=""};
 if(!Copy(new[]{ev}).Contains(reason))throw new Exception("Lost original error");
 if(ev.VisibleTitle40.Contains("доступе")!=reason.Contains("80070005"))throw new Exception("Incorrect access classification");
 events.Add(ev);
}
var stored=Store.Clone(events);
var groupEvent=new ClientEvent31{Text="Группа",Kind="Warning",Repeats=4,Occurrences36=stored};
var excerpt=Copy(stored.Take(2));var grouped=Copy(new[]{groupEvent});
if(stored.Any(e=>!grouped.Contains(e.Text)||!Copy(stored).Contains(e.Text))||excerpt.Contains("80070005"))throw new Exception("Selection or grouping lost context");
var filter=typeof(MainWindow).GetMethod("EventMatches47",flags)!;
if(stored.Count(e=>(bool)filter.Invoke(null,new object[]{e,2})!)!=4||stored.Any(e=>(bool)filter.Invoke(null,new object[]{e,0})!))throw new Exception("Filtered service events mismatch");
Console.WriteLine("PASS empty Details, four cause types, round trip, selected/all/grouped/service filter output");
var classify=typeof(MainWindow).GetMethod("IsReadFailure34",flags)!;
void LogShells(){
 foreach(var child in Process.GetProcessesByName("powershell")){
  using(child)try{Console.WriteLine($"Shell present: pid {child.Id}, start {child.StartTime.ToUniversalTime():o}, working set {child.WorkingSet64}");}catch(InvalidOperationException){}
 }
}
LogShells();
var owned=new HashSet<int>();
var countBefore=Process.GetProcessesByName("powershell").Length;
for(int attempt=0;attempt<3;attempt++){
 using var read=PollingControl43.Read();
 using var deadline=new CancellationTokenSource(20000);
 var clock=Stopwatch.StartNew();
 string file=Path.Combine(AppContext.BaseDirectory,"fixture-"+attempt+".txt");
 try{await PowerShellBridge.Execute(Code(0)+"[IO.File]::WriteAllText("+PowerShellBridge.Literal(file)+",[string]$PID);Start-Sleep -Seconds 90",deadline.Token);throw new Exception("No timeout");}
 catch(TimeoutException ex){
  if(!(bool)classify.Invoke(null,new object[]{ex})!)throw new Exception("Timeout became a connection error");
  var pid=int.Parse(File.ReadAllText(file));owned.Add(pid);Console.WriteLine($"Timed out PID {pid}");LogShells();
  Console.WriteLine($"PASS timeout {attempt+1}, {clock.ElapsedMilliseconds} ms, read failure only");
 }
}
await Task.Delay(1500);LogShells();
foreach(var child in Process.GetProcessesByName("powershell")){
 using(child)if(owned.Contains(child.Id)&&!child.HasExited)throw new Exception("Orphaned owned shell "+child.Id);
}
if(owned.Count!=3)throw new Exception("Missing fixture launch");
var good=await PowerShellBridge.Execute(Code(0)+"Write-Output 'recovered'");
if(good.Trim()!="recovered")throw new Exception("Retry blocked");
Console.WriteLine("PASS three local 20s timeout cases, no remaining shells, successful next read");
