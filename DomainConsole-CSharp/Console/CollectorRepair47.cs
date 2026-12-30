using System.Collections.Concurrent;
using System.IO;
using System.Text.Json;
using System.Windows;
using DomainConsole.Shared;
namespace DomainConsole;
public sealed partial class RemoteService {
 internal static void StopSnapshot259(TargetRecord target){
  if(snapshotCancellation47.TryGetValue(TransportBudget41.Key(target),out var source))Sample255.Cancel(source,"Остановлено оператором");
 }
 static readonly ConcurrentDictionary<string,Lazy<Task<string>>> collectorRepairs47=new();
 static readonly ConcurrentDictionary<string,CancellationTokenSource> snapshotCancellation47=new();
 public Task<string> RepairCollector47(TargetRecord target){
  if(PollingControl43.BackgroundPaused56)throw new OperationCanceledException("Опрос выключен; включите его перед восстановлением сборщика.");
  var frozen=ConnectionStore.Capture(target);string key=TransportBudget41.Key(frozen);
  var flight=collectorRepairs47.GetOrAdd(key,_=>new Lazy<Task<string>>(()=>RepairCore47(frozen,key),LazyThreadSafetyMode.ExecutionAndPublication));
  _=flight.Value.ContinueWith(_=>collectorRepairs47.TryRemove(new KeyValuePair<string,Lazy<Task<string>>>(key,flight)),TaskScheduler.Default);
  return flight.Value;
 }
 public static string RepairScript48()=>Resource42("repair48.ps1").Replace("@@REMOVE@@",RemoveCollectorScript43("Remove",true)).Replace("@@ENABLE@@",RemoveCollectorScript43("Enable",true)).Replace("@@GET@@",SnapshotScript42("Shared",internalRepair:true,fresh259:true)).Replace("@@READ@@",SnapshotScript42("Read",internalRepair:true));
 async Task<string> RepairCore47(TargetRecord target,string key){
  using var read=PollingControl43.Read();
  using var deadline=CancellationTokenSource.CreateLinkedTokenSource(PollingControl43.Token);deadline.CancelAfter(Limits234.Seconds("repairTime"));
  try{
  if(snapshotCancellation47.TryGetValue(key,out var oldCancel)){Sample255.Cancel(oldCancel,"Запрошено восстановление сборщика");}
  if(snapshotFlights42.TryGetValue(key,out var old)&&old.IsValueCreated){try{await old.Value.WaitAsync(TimeSpan.FromSeconds(15),deadline.Token);}catch(TimeoutException){throw new PollWait42("RepairPending610","Предыдущее подключение завершается",30);}catch(OperationCanceledException) when(!deadline.IsCancellationRequested){}catch(PollWait42){}catch(Exception) when(old.Value.IsCompleted&&!deadline.IsCancellationRequested){} }
  string bundle;
  {
   deadline.Token.ThrowIfCancellationRequested();
   try{
    string raw;
    if(Local(target))raw=await PowerShellBridge.Execute("# DC-MANUAL41\n"+Invoke(target,RepairScript48()),deadline.Token);
    else{
     var agent=Path.Combine(AppContext.BaseDirectory,"Agent","DomainConsole.Agent.exe");
     var hash=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(agent))).ToLowerInvariant();
     string repair=SharedRegistration060(hash,Store.Read("retention.json",new RetentionSettings()))+";\n"+RepairScript48();
     raw=await DeployAgent47(target,agent,hash,repair,deadline.Token,dispatcherOnly060:true,repair060:true);
    }
    using var reply=JsonDocument.Parse(raw);var status=reply.RootElement.GetProperty("Status").GetString();
    if(status=="Busy")throw new PollWait42("RepairPending610","Восстановление уже выполняется. Ожидается результат.",45);
    if(status!="Recovered")throw new IOException("Восстановление сборщика не подтверждено");
    bundle=reply.RootElement.GetProperty("Snapshot").GetRawText();
   }catch(PollWait42 busy) when(busy.Kind=="Busy"){throw new IOException("Канал клиента занят. Повторите вручную после освобождения.",busy);}
  }
  using var parsed=JsonDocument.Parse(bundle);
  if(!parsed.RootElement.GetProperty("Healthy").GetBoolean()||!parsed.RootElement.GetProperty("Complete").GetBoolean())throw new IOException("Сборщик установлен, но полный свежий результат не получен.");
  var stamp=parsed.RootElement.GetProperty("CollectedUtc").GetDateTimeOffset();
  snapshotWait42.TryRemove(key,out _);snapshotCache42[key]=(bundle,CacheUntil255(stamp,DateTimeOffset.UtcNow));networkFailures42.TryRemove(key,out _);
  return "Сборщик восстановлен · свежий снимок получен: "+Display36.Date(parsed.RootElement.GetProperty("CollectedUtc").GetString()??"");
  }catch(Exception ex) when(ex is PollWait42||ex.InnerException is PollWait42||ex.Message.Contains("DC_PREPARE062|")){
   snapshotWait42[key]=new PollWait42("RepairPending610",MainWindow.ShortConnectionError(ex.Message),45);
   throw snapshotWait42[key];
  }catch(Exception ex){snapshotCache42.TryRemove(key,out _);snapshotWait42[key]=new PollWait42("RepairFailed","Восстановление не подтверждено: "+MainWindow.ShortConnectionError(ex.Message),Math.Max(1,Limits234.Get("back1")));throw;}
 }
}
public partial class MainWindow {
 readonly HashSet<string> repairingCollectors47=new(StringComparer.OrdinalIgnoreCase);
 static bool EventMatches47(ClientEvent31 item,int filter)=>filter switch{1=>item.Kind is "Error" or "Warning",2=>ServiceEvent50(item),3=>true,_=>!ServiceEvent50(item)};
 async Task<bool> CompleteCollectorRepair47(TargetRecord target,CancellationToken generation,Task<string> repair,Func<Task> refresh,Action<string> publish){
  bool Current()=>!closing&&!PollingControl43.BackgroundPaused56&&!generation.IsCancellationRequested&&CurrentEndpoint(target);
  var result=await repair;if(!Current())return false;
  await refresh();if(!Current())return false;
  publish(result);return true;
 }
 async void CollectorRepair47_Click(object sender,RoutedEventArgs e)=>await Guard(()=>RepairNow234(Current()));
 async Task RepairNow234(ComputerRow row){
  using var manual56=PollingControl43.Manual56("control");if(PollingControl43.BackgroundPaused56){Notify("Для восстановления включите опрос.");return;}
  var target=ConnectionStore.Capture(row.Target);var generation=PollingControl43.Token;var started=DateTimeOffset.UtcNow;
  if(!repairingCollectors47.Add(row.Host))return;
  try{RefreshCollector44(row.Host);Event31(row.Host,"collector-repair47",DateTimeOffset.UtcNow.ToString("o"),"Восстановление сборщика","Info","Останавливается только собственный сборщик. Установки обновлений продолжаются.");
   await CompleteCollectorRepair47(target,generation,remote.RepairCollector47(target),async()=>{
    // The previous UI read may still be unwinding after the remote repair
    // cancelled its collector. Do not join that obsolete null result and publish success.
    if(statusReads.TryGetValue(row.Host,out var previous51))await previous51.WaitAsync(TimeSpan.FromSeconds(15),generation);
    repairs234.Remove(row.Host);AllowStatusRetry53(row.Host);
    var snapshot51=await ReadClientStatus(row,force:true);
    if(snapshot51==null)throw new IOException("Сборщик восстановлен на клиенте, но свежий снимок не применён в консоли. Требуется повторная проверка состояния.");
    ReadSucceeded34(row.Host,"фоновая активность");
   },result=>{ReleasePreparation062(row.Host);Event31(row.Host,"collector-repair47",DateTimeOffset.UtcNow.ToString("o"),"Сборщик восстановлен","Success",result);if(CurrentHost(row.Host))Notify(result);});
  }catch(Exception ex){if(closing||generation.IsCancellationRequested||!CurrentEndpoint(target)||!CurrentIdentity(target))return;if(ex.Message.Contains("Этап WinRM/аутентификации",StringComparison.OrdinalIgnoreCase))ConnectionFailed(row.Host,ex.Message,started);Event31(row.Host,"collector-repair47",DateTimeOffset.UtcNow.ToString("o"),"Восстановление сборщика не подтверждено","Warning",ShortConnectionError(ex.Message));throw;}
  finally{repairingCollectors47.Remove(row.Host);if(CurrentHost(row.Host)){RefreshCollector44(row.Host);ShowCurrent();}}
 }
}
