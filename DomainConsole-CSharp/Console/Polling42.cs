using System.Collections.Concurrent;
using System.Text.Json;
using System.IO;
using DomainConsole.Shared;
namespace DomainConsole;
public sealed class PollWait42:IOException {
 public readonly string Request062=Guid.NewGuid().ToString("N"); public string Kind{get;} public DateTimeOffset Next{get;}
 public PollWait42(string kind,string reason,int seconds):base(reason){Kind=kind;Next=seconds<=0?DateTimeOffset.MaxValue:DateTimeOffset.UtcNow.AddSeconds(seconds);}
}
public sealed partial class RemoteService {
 static readonly ConcurrentDictionary<string,Lazy<Task<string>>> snapshotFlights42=new();
 static readonly ConcurrentDictionary<string,(string Json,DateTimeOffset Until)> snapshotCache42=new();
 static readonly ConcurrentDictionary<string,PollWait42> snapshotWait42=new();
 static readonly ConcurrentDictionary<string,int> networkFailures42=new();
 static string Resource42(string name){using var stream=typeof(RemoteService).Assembly.GetManifestResourceStream("DomainConsole.Polling42."+name)??throw new IOException("Не найден сценарий опроса "+name);using var reader=new StreamReader(stream);return reader.ReadToEnd();}
 static string Worker42(string part,string body)=>"$ErrorActionPreference='Stop';$ProgressPreference='SilentlyContinue';Start-Sleep -Milliseconds 200;$ps=[PowerShell]::Create();try{$null=$ps.AddScript("+PowerShellBridge.Literal("$ErrorActionPreference='Stop';$ProgressPreference='SilentlyContinue';"+body)+");$pending=$ps.BeginInvoke();$stopping=$false;while(!$pending.IsCompleted){if(!$stopping -and ((Test-Path (Join-Path $PSScriptRoot 'cancel.flag')) -or (Test-Path (Join-Path $PSScriptRoot '"+part+".cancel')))){$null=$ps.BeginStop($null,$null);$stopping=$true};Start-Sleep -Milliseconds 100};$data=$ps.EndInvoke($pending);$data|Set-Content -LiteralPath (Join-Path $PSScriptRoot '"+part+".json') -Encoding UTF8}catch{[IO.File]::WriteAllText((Join-Path $PSScriptRoot '"+part+".error'),$_.Exception.Message);exit 1}finally{$ps.Dispose()}";

 public static string SnapshotScript42(string mode="Get",string? reboot=null,string? activity=null,string? supervisor=null,bool internalRepair=false,bool fresh259=false){
  string collect=supervisor??Resource42("collector.ps1"),r=Worker42("Reboot",reboot??RebootStateScript),a=Worker42("Activity",activity??LiveUpdateScript);
  if(mode is "Direct" or "Shared"){
   collect=Resource42("compact259.ps1");
   const string setup="$ErrorActionPreference='Stop';$ProgressPreference='SilentlyContinue';\n";
   r=setup+(reboot??RebootStateScript);a=setup+(activity??LiveUpdateScript);
  }
  string Hash(string v)=>Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(v))).ToLowerInvariant();
  string package=JsonSerializer.Serialize(new{Version=47,Protocol=1,Collector=Hash(collect),Reboot=Hash(r),Activity=Hash(a)});
  string admission=Resource42("admission.ps1");
  if(mode=="Shared"){
   const string failureMarker="  if($run -and [int]$run.Failures";
   admission=admission.Replace(failureMarker,"  if($mode -eq 'Shared' -and $task.State -eq 'Ready' -and $run.Dispatcher060 -and [int]$run.Failures -ge @@FAILURES@@){\n   $run.Failures=1;$run.NextUtc='';Save-Run\n  }\n"+failureMarker);
  }
  if(mode is "Direct" or "Shared"){
   const string marker="  # No live instance";
   admission=admission.Replace("@@REBOOT@@","$reboot259").Replace("@@ACTIVITY@@","$activity259").Replace(marker,Readiness231.SidScript+Resource42("direct259.ps1")+"\n"+marker)
    .Replace("($mode -eq 'Read' -or !$upgrade)","($mode -in @('Read','Direct','Shared') -or !$upgrade)");
   // Neither path has permission to create or re-register a task.
   int first=admission.IndexOf("  if(!$task -or $seconds -ne 60)",StringComparison.Ordinal);
   int last=admission.IndexOf("  Start-ScheduledTask",first,StringComparison.Ordinal);
   admission=admission.Remove(first,last-first)
    .Replace("Version=[int]$package.Version};Save-Run","Version=[int]$package.Version;Dispatcher060=[bool]$dispatch060};Save-Run")
    .Replace("  Start-ScheduledTask -TaskName $name -TaskPath '\\'","  if($dispatch060){$null=$dispatch060.Run('snapshot060-'+$run.Id)}else{Start-ScheduledTask -TaskName $name -TaskPath '\\'}");
  }
  if(mode=="Read"){
   // Read always returns before installation. Keep manifest verification, omit all three payloads.
   int first=admission.IndexOf("  # No live instance",StringComparison.Ordinal);
   int last=admission.LastIndexOf(" }finally{if($execution)",StringComparison.Ordinal);
   admission=admission.Remove(first,last-first);
   // An in-flight result cannot install code. Validate the manifest protocol and
   // result ID here, leave file hashes and package content to the launch path.
   first=admission.IndexOf("  $upgrade=(",StringComparison.Ordinal);
   last=admission.IndexOf("  if(($mode -eq 'Read' -or !$upgrade)",first,StringComparison.Ordinal);
   admission=admission.Remove(first,last-first).Replace("$package=@@PACKAGE@@","")
    .Replace("  if($upgrade -and $mode -eq 'Get' -and $run){$run.Failures=0;$run.NextUtc='';$run.Error='';Save-Run}","");
   // Do not ship the Stop/Reset command branches to result-only readers.
   // Preserve the collector's own 45/65 second limits.
   admission=admission.Replace("$mode -in @('Stop','Reset') -or $age -ge 45","$age -ge 45")
    .Replace("$(if($mode -in @('Stop','Reset')){'Stopping'}else{'Busy'})","'Busy'")
    .Replace("if($mode -in @('Stop','Reset')){'Запрошено штатное завершение сборщика'}elseif","if")
    .Replace("if($mode -in @('Stop','Reset')){[IO.File]::WriteAllText((Join-Path $path 'cancel.flag'),'cancel')}","")
    .Replace("($mode -eq 'Read' -or !$upgrade) -and ","");
   collect=r=a="";
  }
  if(mode is "Shared" or "Direct" or "Read"){
   // These modes cannot inspect or reset. Do not send the management-only branches on every read.
   int from=admission.IndexOf("  if($mode -eq 'Inspect'){Reply 'Inspected'",StringComparison.Ordinal);
   int to=admission.IndexOf("  if($run -and !$run.Accounted -and",from,StringComparison.Ordinal);
   admission=admission.Remove(from,to-from);
   admission=string.Join("\n",admission.Split('\n').Where(line=>!line.TrimStart().StartsWith("#")&&
    !line.TrimStart().StartsWith("if($mode -eq 'Inspect'){@{Status=")).Select(line=>mode=="Read"?line.Trim():line.TrimEnd()));
  }
  return admission.Replace("@@FAILURES@@",Limits234.Get("failures").ToString())
   .Replace("@@BACK1@@",Limits234.Get("back1").ToString()).Replace("@@BACK2@@",Limits234.Get("back2").ToString())
   .Replace("@@BACK3@@",Limits234.Get("back3").ToString()).Replace("@@CACHE@@",fresh259?"0":Math.Max(1,Limits234.Get("cache")).ToString()).Replace("@@MODE@@",mode).Replace("@@INTERNAL_REPAIR@@",internalRepair?"$true":"$false").Replace("@@PACKAGE@@","("+PowerShellBridge.Literal(package)+"|ConvertFrom-Json)").Replace("@@COLLECTOR@@",PowerShellBridge.Literal(collect)).Replace("@@REBOOT@@",PowerShellBridge.Literal(r)).Replace("@@ACTIVITY@@",PowerShellBridge.Literal(a));
 }

 public static PollWait42? SnapshotWait42(TargetRecord target)=>snapshotWait42.GetValueOrDefault(TransportBudget41.Key(target));
 public static bool SnapshotDue42(TargetRecord target)=>!snapshotWait42.TryGetValue(TransportBudget41.Key(target),out var wait)||DateTimeOffset.UtcNow>=wait.Next;
 string Read42(TargetRecord t,string script,bool shared064){
  if(pending068.TryGetValue(t.Host,out var pending)&&pending.Identity==t.ConnectionIdentity&&
     (shared064||Local(t))&&pending068.TryRemove(new KeyValuePair<string,Release068>(t.Host,pending))){
   script="try{"+Inline068(pending)+"}catch{Write-Verbose $_.Exception.Message}\n"+script;
  }
  if(Local(t))return "# DC-READ42\n"+Invoke(t,script);
  ConnectionStore.EnsureCurrent54(t);
  return "# DC-READ42\n"+SessionCode(ConnectionStore.Capture(t))+(shared064&&File.Exists(AgentFile064)?UpgradeRead064(script,AgentFile064,AgentId064.Value,new RetentionSettings()):ReadPipeline060("param($connectMs255)\n"+script,true));
 }
 public async Task<string> SnapshotPart42(TargetRecord target,string part,CancellationToken token=default,bool fresh259=false){
  using var json=JsonDocument.Parse(await SnapshotBundle42(target,token,fresh259));
  return json.RootElement.GetProperty(part).GetRawText();
 }
 static readonly object joinGate060=new();
 static readonly Dictionary<Lazy<Task<string>>,int> subscribers060=new();
 async Task<string> SnapshotBundle42(TargetRecord target,CancellationToken token,bool fresh259=false){
  token.ThrowIfCancellationRequested();
  var key=TransportBudget41.Key(target);
  // The repair task can finish before its cleanup continuation removes the entry.
  if(collectorRepairs47.TryGetValue(key,out var repair)&&(!repair.IsValueCreated||!repair.Value.IsCompleted))
   throw new PollWait42("Repairing","Выполняется адресное восстановление сборщика",10);
  if(!fresh259&&snapshotCache42.TryGetValue(key,out var cached)&&DateTimeOffset.UtcNow<cached.Until)return cached.Json;
  if(!fresh259&&snapshotWait42.TryGetValue(key,out var waiting)&&DateTimeOffset.UtcNow<waiting.Next)throw waiting;
  Lazy<Task<string>> flight;
  lock(joinGate060){
   flight=snapshotFlights42.GetOrAdd(key,_=>new Lazy<Task<string>>(()=>Collect42(target,key,fresh259:fresh259),LazyThreadSafetyMode.ExecutionAndPublication));
   subscribers060[flight]=subscribers060.GetValueOrDefault(flight)+1;
  }
  try{return await flight.Value.WaitAsync(token);}
  finally{
   CancellationTokenSource? last=null;
   lock(joinGate060){
    if(--subscribers060[flight]==0){
     subscribers060.Remove(flight);
     if(snapshotFlights42.TryRemove(new KeyValuePair<string,Lazy<Task<string>>>(key,flight))&&
        token.IsCancellationRequested&&flight.IsValueCreated&&!flight.Value.IsCompleted)
       snapshotCancellation47.TryGetValue(key,out last);
    }
   }
   if(last!=null)Sample255.Cancel(last,"Нет ожидающих читателей");
  }
 }
 async Task<string> Collect42(TargetRecord target,string key,CancellationToken repairToken=default,bool fresh259=false){
  using var deadline=CancellationTokenSource.CreateLinkedTokenSource(PollingControl43.Token,repairToken);deadline.CancelAfter(Limits234.Seconds("snapshot"));string initial=Local(target)?"Direct":"Shared";string mode=initial;bool retried=false;
  var trace=new Sample255(key);Sample255.Running[deadline]=trace;snapshotCancellation47[key]=deadline;
  using var timing=trace.Attach();
  try{while(true){trace.Stage="Очередь · "+mode;using var request=CancellationTokenSource.CreateLinkedTokenSource(deadline.Token);request.CancelAfter(Limits234.Seconds("probe"));var start064=DateTimeOffset.UtcNow;var raw=await PowerShellBridge.Execute(Read42(target,SnapshotScript42(mode,activity:mode==initial&&!retried?SharedActivity068(target):null,fresh259:fresh259&&mode==initial),mode=="Shared"),request.Token);trace.Stage="Разбор ответа";using var doc=JsonDocument.Parse(raw);var root=doc.RootElement;
    if(root.TryGetProperty("Reason069",out var reason069)&&reason069.GetString() is {Length:>0} why069&&ClientWire064.Window is {} window069)
     await window069.Dispatcher.InvokeAsync(()=>window069.RememberAgent069(target,start064,root.GetProperty("Version069").GetString()??"",root.GetProperty("Id069").GetString()??"",why069,root.GetProperty("Confirmed064").GetBoolean()));
    if(root.TryGetProperty("Confirmed064",out var confirmed064)&&confirmed064.ValueKind==JsonValueKind.True&&ClientWire064.Window is {} window064)
     await window064.Dispatcher.InvokeAsync(()=>window064.ConfirmAgent064(target,start064));
    if(root.TryGetProperty("PartialBits611",out var early611)&&early611.ValueKind==JsonValueKind.Object&&
       !deadline.IsCancellationRequested&&ClientWire064.Window is {} window611){
     var json611=early611.GetRawText();
     await window611.Dispatcher.InvokeAsync(()=>window611.EarlyActivity611(target,json611));
    }
    trace.Record(root);if(root.GetProperty("Status").GetString()=="Busy"&&root.TryGetProperty("PartialReboot255",out var partial)&&partial.ValueKind==JsonValueKind.Object&&trace.FirstFlags()&&!deadline.IsCancellationRequested) Partial255?.Invoke(target,partial.GetRawText());var status=root.GetProperty("Status").GetString()??"Unknown";var reason=root.GetProperty("Reason").GetString()??"Причина не получена";
    if(status=="Ready") {deadline.Token.ThrowIfCancellationRequested();string bundle=root.GetProperty("Snapshot").GetRawText();using var parsed=JsonDocument.Parse(bundle);var stamp=parsed.RootElement.GetProperty("CollectedUtc").GetDateTimeOffset();snapshotCache42[key]=(bundle,CacheUntil255(stamp,DateTimeOffset.UtcNow));trace.Stage="Ответ обработан";trace.Finish("Получен снимок");snapshotWait42.TryRemove(key,out _);networkFailures42.TryRemove(key,out _);return bundle;}
    if(status is "Busy" or "Stopping"){ObserveCollector53(key,root,status,reason);mode="Read";
     int retry066=root.TryGetProperty("RetrySeconds",out var suggested066)&&suggested066.TryGetInt32(out var seconds066)?seconds066:Limits234.Get("busy");
     await Task.Delay(TimeSpan.FromSeconds(Math.Clamp(retry066,1,10)),deadline.Token);continue;}
    if(status=="Idle"&&mode=="Read"&&!retried){retried=true;mode=initial;continue;}
    var wait=new PollWait42(status,reason,status=="Idle"?Math.Max(1,Limits234.Get("back1")):root.GetProperty("RetrySeconds").GetInt32());snapshotWait42[key]=wait;throw wait;
   }}catch(PollWait42 wait53){trace.Finish(wait53.Kind);snapshotWait42[key]=wait53;throw;}catch(OperationCanceledException) when(PollingControl43.BackgroundPaused56||PollingControl43.Cancelled){trace.Finish("Опрос выключен");throw;}
  catch(Exception ex) when((ex is OperationCanceledException or TimeoutException)&&trace.CancelCause is ("Остановлено оператором" or "Нет ожидающих читателей")){
   trace.Finish(trace.CancelCause);throw new OperationCanceledException(trace.CancelCause,ex,deadline.Token);
  }
  catch(Exception ex) when(deadline.IsCancellationRequested||ex is OperationCanceledException or TimeoutException){
   string reason=trace.CancelCause??(deadline.IsCancellationRequested?"Истёк срок общего сбора "+Limits234.Get("snapshot")+" с":"Истёк срок запроса "+Limits234.Get("probe")+" с");
   var detail=trace.Finish(reason);
   var transient=new PollWait42("ReadTimeout",detail+" · "+ex.Message,Math.Max(1,Limits234.Get("back1")));
   snapshotWait42[key]=transient;throw transient;
  }catch(Exception ex){trace.Finish("Ошибка");int failures=networkFailures42.AddOrUpdate(key,1,(_,n)=>Math.Min(3,n+1));var wait=CollectorFailure48(ex,failures);snapshotWait42[key]=wait;throw wait;}finally{Sample255.Running.TryRemove(deadline,out _);collectorActivity53.TryRemove(key,out _);snapshotCancellation47.TryRemove(new KeyValuePair<string,CancellationTokenSource>(key,deadline));}

 }
 internal static PollWait42 CollectorFailure48(Exception ex,int failures){
  bool access=MainWindow.AccessError38(ex.Message);
  bool format=ex is JsonException or KeyNotFoundException or InvalidOperationException or FormatException;
  int delay=Math.Max(1,Limits234.Back(failures));
  return new PollWait42(format?"InvalidResult":access?"AccessDenied":"Unreachable",format?"Сборщик вернул некорректный результат; нужна диагностика или восстановление":access?"Нет прав для опроса: "+MainWindow.ShortConnectionError(ex.Message):"Опрос не завершён: "+MainWindow.ShortConnectionError(ex.Message)+". Следующая попытка через "+(delay/60)+" мин",(access||format)?0:delay);
 }
 public async Task<string> InspectSnapshot42(TargetRecord target,string mode="Inspect") {if(mode=="Recover")return "## Опрос клиента\n"+await RepairCollector47(target)+"\nСостояние: Recovered";using var read48=mode=="Inspect"?PollingControl43.Read():null;using var timeout=CancellationTokenSource.CreateLinkedTokenSource(mode=="Inspect"?PollingControl43.Token:CancellationToken.None);timeout.CancelAfter(Limits234.Seconds("probe"));var text=await PowerShellBridge.Execute("# DC-MANUAL41\n"+Invoke(target,SnapshotScript42(mode)),timeout.Token);using var doc=JsonDocument.Parse(text);var root=doc.RootElement;var status=root.GetProperty("Status").GetString();if(mode=="Recover"&&status=="Recovered"){snapshotWait42.TryRemove(TransportBudget41.Key(target),out _);snapshotCache42.TryRemove(TransportBudget41.Key(target),out _);networkFailures42.TryRemove(TransportBudget41.Key(target),out _);TransportBudget41.Reset(target);}return "## Опрос клиента\n"+root.GetProperty("Reason").GetString()+"\nСостояние: "+status+"\n\n## Технические сведения опроса\n"+JsonSerializer.Serialize(root,Store.Options);}
}

public partial class MainWindow {
 readonly Dictionary<string,string> pollEventKeys42=new(StringComparer.OrdinalIgnoreCase);
 void RecordPollWait42(string host,string operation,PollWait42 wait){
  if(Returning062(host)&&wait.Kind is ("ReadTimeout" or "Unreachable" or "Busy" or "Cooldown"))return;
  bool common062=wait.Kind=="ReadTimeout"&&operation is ("флаги и аптайм" or "фоновая активность");
  if(common062)operation="снимок клиента (флаги, аптайм и активность)";
  string key=host+"|"+operation;
  var now=DateTimeOffset.UtcNow;
  var failure=readFailures34.GetValueOrDefault(key)??new(){First=now};
  if(failure.First==default)failure.First=now;
  if(failure.Next!=wait.Next||failure.Count==0){failure.Count++;failure.Last=now;}
  failure.Next=wait.Next;failure.Error=wait.Message;readFailures34[key]=failure;
  string title=wait.Kind switch{"Busy"=>"Опрос уже выполняется","Cooldown"=>"Опрос ожидает повторной проверки","Blocked"=>"Состояние клиента не обновлено","Unknown"=>"Проверяется завершение прежнего опроса",_=>"Состояние клиента не обновлено"};
  string details=operation+" · сохранены предыдущие данные. "+wait.Message+(wait.Next==DateTimeOffset.MaxValue?" · автоматический повтор остановлен":" · следующая проверка: "+Display36.Date(wait.Next.ToString("o")));
  statusLimitations[host]=details;string signature=wait.Kind+"|"+(common062?wait.Request062:wait.Message);
  string eventKey43=host+"|collector";if(pollEventKeys42.GetValueOrDefault(eventKey43)!=signature){pollEventKeys42[eventKey43]=signature;Event31(host,"poll42",signature,title,"Warning",details);}
  if(wait.Kind=="Blocked")Event31(host,"poll-state51","blocked","Опрос клиента приостановлен после повторных сбоев","Warning","Предыдущие данные сохранены. Состояние опроса и восстановление доступны в шапке.");
  var folder=Path.Combine(Store.Root,"Diagnostics");Directory.CreateDirectory(folder);string name=TransportBudget41.Key(new(){Host=host});Store.Write("Diagnostics/poll42-"+name+".json",new{Operation=operation,Kind=wait.Kind,Error=wait.Message,Next=wait.Next,failure.First,failure.Last,failure.Count});
 }
}
public partial class MainWindow {
 readonly Dictionary<string,(DateTimeOffset Next,string Signature)> jobPoll42=new();
 bool JobPollDue42(ComputerRow row)=>!ObservationStopped51(row)&&!LostObservation51(row.Host)&&(!IsCurrentExecution(row.Target.Status)||!ObservationExpired51(row))&&(!jobPoll42.TryGetValue(row.JobId+row.Host,out var value)||DateTimeOffset.UtcNow>=value.Next);
 void JobPollObserved42(ComputerRow row,PollResult data,TimeSpan elapsed){string key=row.JobId+row.Host;string signature=data.State==null?"":data.State.Status+"|"+data.State.Stage+"|"+data.State.Progress;int seconds=row.Target.Status is "AwaitingReboot" or "RebootScheduled"?120:row.Target.State?.Ended.Length>0?120:elapsed.TotalSeconds>5?30:jobPoll42.TryGetValue(key,out var old)&&old.Signature==signature?20:10;if(IsCurrent(row)&&IsCurrentExecution(data.State?.Status??"")&&History.FirstOrDefault(j=>j.Id==row.JobId)?.OutputChannel=="Commands")seconds=Limits234.Get("activePoll");else if(seconds==120)seconds=Limits234.Get("latePoll");
  else seconds=Math.Max(Limits234.Get("poll"),seconds==10?0:seconds);
  jobPoll42[key]=(DateTimeOffset.UtcNow.AddSeconds(seconds),signature);}
}
