using System.Diagnostics;
using System.IO;
using System.Text.Json;
using DomainConsole.Shared;
namespace DomainConsole;

// The lifetime of the collection belongs to Collect42, never to the first reader.
public sealed partial class RemoteService {
 internal event Action<TargetRecord,string>? Partial255;
 readonly System.Collections.Concurrent.ConcurrentDictionary<string,byte> lightweight611=new();
 internal static DateTimeOffset CacheUntil255(DateTimeOffset stamp,DateTimeOffset now)=>
  stamp>now.AddMinutes(1)?now:(stamp>now?now:stamp)+Limits234.Seconds("cache");
 internal async Task<LiveUpdateActivity> ObserveActivity255(TargetRecord target,CancellationToken token,string owner){
  var previous=Sample255.Request.Value;
  Sample255.Request.Value=owner;
  try{
   var refresh=owner=="BITS · наблюдение"&&SnapshotDue42(target)&&
    (!snapshotCache42.TryGetValue(TransportBudget41.Key(target),out var cache610)||
      cache610.Until-Limits234.Seconds("cache")<=DateTimeOffset.UtcNow.AddSeconds(-30));
   if(owner!="BITS · наблюдение")return await LiveUpdates(target,token,refresh);
   // The BITS subscriber owns one total budget, including joins, busy
   // replies and follow-up reads. Other consumers retain their own lifetime.
   using var budget=CancellationTokenSource.CreateLinkedTokenSource(token);
   budget.CancelAfter(Limits234.Seconds("probe"));
   var watch=Stopwatch.StartNew();
   try{
   var key=TransportBudget41.Key(target);
   if(lightweight611.TryRemove(key,out _)&&!Collecting255(target)&&!HasCache255(target)&&
      !networkFailures42.ContainsKey(key)&&!TransportBudget41.Paused&&
      (!snapshotWait42.TryGetValue(key,out var wait)||DateTimeOffset.UtcNow>=wait.Next)){
    using var read=PollingControl43.Read();
    using var timeout=CancellationTokenSource.CreateLinkedTokenSource(budget.Token);
    timeout.CancelAfter(Limits234.Seconds("bitsRead"));
    var json=await Dispatch611(target,new{Verb611="Observe"},timeout.Token);
    return ParseData34<LiveUpdateActivity>(json,"очередь BITS");
   }
   try{
    var data=await LiveUpdates(target,budget.Token,refresh);
    if(data.Downloads.Count==0&&data.Limitation.Length>0)lightweight611[key]=1;
    return data;
   }catch(Exception ex) when(!token.IsCancellationRequested&&
      (ex.Message.Contains("Reboot")||ex.Message.Contains("Сборщик завершился"))){
    lightweight611[key]=1;throw;
   }
   }catch(OperationCanceledException) when(budget.IsCancellationRequested&&!token.IsCancellationRequested){
    throw new PollWait42("ReadTimeout","BITS · истёк общий срок наблюдения "+Limits234.Get("probe")+" с · ожидание "+watch.ElapsedMilliseconds+" мс",Math.Max(1,Limits234.Get("back1")));
   }
  }
  finally{Sample255.Request.Value=previous;}
 }
 internal static bool HasCache255(TargetRecord t)=>snapshotCache42.TryGetValue(TransportBudget41.Key(t),out var cached)&&DateTimeOffset.UtcNow<cached.Until;
 internal static bool Collecting255(TargetRecord target)=>snapshotFlights42.ContainsKey(TransportBudget41.Key(target));
}

internal sealed class Sample255(string key,string? operation=null) {
 internal static readonly AsyncLocal<Sample255?> Active=new();
 internal static readonly AsyncLocal<string?> Request=new();
 readonly string source=operation??Request.Value??"Состояние клиента";
 readonly Stopwatch clock=Stopwatch.StartNew();
 readonly Dictionary<string,long> ms=new();
 readonly string id=Guid.NewGuid().ToString("N");
 bool flags;
 int sends;
 internal string Stage="Очередь";
 internal string? CancelCause;
 internal static readonly System.Collections.Concurrent.ConcurrentDictionary<CancellationTokenSource,Sample255> Running=new();
 internal static void Cancel(CancellationTokenSource source,string cause){
  if(Running.TryGetValue(source,out var sample))Interlocked.CompareExchange(ref sample.CancelCause,cause,null);
  try{source.Cancel();}catch(ObjectDisposedException){}
 }
 internal bool FirstFlags(){if(flags)return false;flags=true;return true;}
 sealed class Scope(Sample255? prior):IDisposable{public void Dispose()=>Active.Value=prior;}
 internal IDisposable Attach(){var old=Active.Value;Active.Value=this;return new Scope(old);}
 internal CancellationTokenSource? ReadDeadline;
 internal bool WasSent=>sends>0;
 internal void Sent(long queue){
  if(sends==0)ReadDeadline?.CancelAfter(Limits234.Seconds("read"));
  ms["Очередь"]=ms.GetValueOrDefault("Очередь")+queue;sends++;Stage="Запрос PowerShell";
 }
 internal long Begin612()=>clock.ElapsedMilliseconds;
 internal void Measure612(string name,long start)=>ms[name+" "+sends]=clock.ElapsedMilliseconds-start;
 internal void Record(JsonElement root){
  void Add(JsonElement obj,string name,string caption){
   if(obj.ValueKind==JsonValueKind.Object&&obj.TryGetProperty(name,out var v)&&v.ValueKind==JsonValueKind.Number&&v.TryGetInt64(out var n))
    ms[caption]=ms.GetValueOrDefault(caption)+n;
  }
  Add(root,"ConnectMs255","WinRM");
  if(root.TryGetProperty("Snapshot",out var snap)&&snap.ValueKind==JsonValueKind.Object){
   Add(snap,"CollectMs255","Сбор");
   if(snap.TryGetProperty("Reboot",out var reboot)){
    Add(reboot,"WmiMs255","WMI");Add(reboot,"WuaMs255","WUA");
   }
   if(snap.TryGetProperty("Activity",out var activity)){
    Add(activity,"WmiMs255","WMI");Add(activity,"WuaMs255","WUA");Add(activity,"BitsMs255","BITS");
   }
  }
  Stage="Ожидание готовности";
 }
 internal void Poll067(PollResult data){
  if(data.ConnectMs069 is long connect)ms["WinRM"]=connect;
  ms["Чтение состояния"]=data.StateMs067;
  ms["Дополнительные данные"]=data.ExtrasMs067;
  ms["Передача и запуск"]=Math.Max(0,clock.ElapsedMilliseconds-ms.Where(p=>!p.Key.StartsWith("PowerShell ")).Sum(p=>p.Value));
 }
 internal string Finish(string result){
  var text=$"{result} · {source} · {Stage} · {clock.ElapsedMilliseconds} мс · запросов передано в PowerShell {sends}";
  if(result is not ("Получен снимок" or "Получен результат")||clock.Elapsed>=Limits234.Seconds("activity")){
   var data=new{Id=id,ConfirmedConnections=ms.ContainsKey("WinRM")?1:0,Replies=result is "Получен снимок" or "Получен результат"?1:0,
    ReadTimeout=ReadDeadline?.IsCancellationRequested==true&&sends>0&&!PollingControl43.Cancelled,At=DateTimeOffset.UtcNow,Source=source,Result=result,Stage,Requests=sends,ElapsedMs=clock.ElapsedMilliseconds,
    ReadSeconds=Limits234.Get("read"),SnapshotSeconds=Limits234.Get("snapshot"),ProbeSeconds=Limits234.Get("probe"),SlowSeconds=Limits234.Get("activity"),Milliseconds=new Dictionary<string,long>(ms)};
   try{Directory.CreateDirectory(Path.Combine(Store.Root,"Diagnostics"));Store.Write("Diagnostics/timing-"+key+".json",data);}catch(IOException){}catch(UnauthorizedAccessException){}
  }
  return text+(ms.Count==0?"":" · "+string.Join(", ",ms.Select(p=>p.Key+" "+p.Value+" мс")));
 }
}

public partial class MainWindow {
 bool ActivityDue255(string host,TargetRecord target)=>!Returning062(host)&&RemoteService.SnapshotDue42(target)&&
   (PollingControl43.IsManual56||RemoteService.Collecting255(target)||ReadDue34(host+"|фоновая активность"));
 bool RoutineReportOnly255(ComputerRow row)=>!PollingControl43.IsManual56&&
  reportCache.TryGetValue(row.Host,out var cache)&&CacheMatches(cache)&&cache.Found&&
  cache.Report.RequiredComplete&&cache.Report.NeededCount==0&&cache.Report.FailedCount==0&&
  ReportPresentation35.Tone(cache.Report.LastReportedUtc,DateTimeOffset.UtcNow,ReportPresentation35.FreshHours)=="Success"&&
  !HostJobs39(row.Host).Any(e=>ActiveTarget(e.Target))&&!observedBits219.ContainsKey(row.Host)&&
  !NeedsRoutineClientDiagnosis(row,AssessClient41(row).Kind);
 void AcceptEarlyFlags255(TargetRecord target,string json){
  if(closing||!Dispatcher.CheckAccess()||PollingControl43.BackgroundPaused56||PollingControl43.Cancelled||
     !CurrentIdentity(target)||!CurrentEndpoint(target))return;
  RebootSnapshot? flags;
  try{flags=JsonSerializer.Deserialize<RebootSnapshot>(json,Store.Options);}catch(JsonException){return;}
  if(flags==null||flags.Error.Length>0||!RebootSnapshotPolicy.Coherent255(flags)||
   !DateTimeOffset.TryParse(flags.CollectedUtc,out var at)||at>DateTimeOffset.UtcNow.AddMinutes(1)||
   DateTimeOffset.UtcNow-at>TimeSpan.FromSeconds(90))return;
  if(rebootSnapshots.TryGetValue(target.Host,out var saved)&&DateTimeOffset.TryParse(saved.CollectedUtc,out var prior)&&at<=prior)return;
  ApplyClientSnapshot(target.Host,flags);RefreshOutcomes();
  if(CurrentHost(target.Host))UpdateWsusStage();
 }
}

public partial class MainWindow {
 static bool AutomaticSearch249(RemoteJob job)=>!job.Manual56&&!job.Immediate234&&
  job.InstallScope209 is {RequestReport215:true}&&job.Steps.Any(s=>s.Kind=="UpdateScan"||s.Kind==ReportStep217);
 bool DeferBusy249(RemoteJob job,TargetRecord target,PollWait42 wait){
  // Only local admission can produce Busy before the payload was sent.
  bool priority=job.Manual56||target.Priority234||job.Recovery610;
  if((priority?wait.Kind is not ("ManualBusy" or "Busy"):wait.Kind!="Busy"||!AutomaticSearch249(job))||target.Status!="Sending"||
     target.State!=null||closing||!priority&&!AutoServiceEnabled||!CurrentEndpoint(target)||!CurrentIdentity(target)||
     cancelDuring237.Contains(StopKey195(job.Id,target.Host))||stoppingJobs.Contains(StopKey195(job.Id,target.Host)))return false;
  target.RetryDelivery249=wait.Next>DateTimeOffset.UtcNow?wait.Next:DateTimeOffset.UtcNow.AddSeconds(Math.Max(1,Limits234.Get("busy")));
  target.Status="Queued";
  target.Output="Передача не началась · "+wait.Message+" · повтор "+Display36.Date(target.RetryDelivery249.ToString("o"));
  if(!queue.Contains((job,target)))queue.Enqueue((job,target));
  Event31(target.Host,"wait249",job.Id,"Ожидание отправки","Warning",target.Output,scope:job.Id);
  return true;
 }
 bool CanSend249(RemoteJob job,TargetRecord target,string explicitId)=>
   target.RetryDelivery249==default||job.Id==explicitId||
   (DateTimeOffset.UtcNow>=target.RetryDelivery249&&CurrentEndpoint(target)&&CurrentIdentity(target)&&
    (job.Manual56||target.Priority234||scenarios215.GetValueOrDefault(target.Host)?.Paused!=true));
 void RestoreDeferred249(){
  foreach(var job in History.Where(j=>AutomaticSearch249(j)||j.Manual56||j.Recovery610))
   foreach(var target in job.Targets.Where(t=>t.Status=="Queued"&&t.State==null&&(t.RetryDelivery249!=default||job.Manual56)&&CurrentEndpoint(t)&&CurrentIdentity(t)&&!t.AdDisabled)){
    if(job.AutomaticChild31&&job.PlanId37.Length>0&&(!maintenancePlans.TryGetValue(target.Host,out var p)||
       p.Done||p.PlanId37!=job.PlanId37||PlanExpired44(p,DateTimeOffset.UtcNow)||(p.JobId!=job.Id&&p.NextJobId!=job.Id)))continue;
    if(!queue.Contains((job,target)))queue.Enqueue((job,target));
   }
  ExpireQueuedWsus();
 }
}
