using System.IO;
using System.Collections.Concurrent;
using System.Net.Sockets;
using DomainConsole.Shared;
namespace DomainConsole;

// The event belongs to the physical invocation, not to the consumers of its snapshot.
internal static class ClientWire064 {
 internal static readonly ConcurrentDictionary<string,TargetRecord> Targets=new();
 internal static void Remember(TargetRecord source){
  var target=new TargetRecord{Host=source.Host,ConnectionSnapshot=source.ConnectionSnapshot,ConnectionGeneration54=source.ConnectionGeneration54,
   ConnectionAddress=source.ConnectionAddress,ConnectionSsl=source.ConnectionSsl,ConnectionIdentity=source.ConnectionIdentity,
   ConnectionName=source.ConnectionName,ConnectionAuth=source.ConnectionAuth,AdDisabled=source.AdDisabled};
  Targets[TransportBudget41.Key(source)]=target;
  if(Targets.Count>2048)foreach(var entry in Targets.Where(p=>p.Value.Host==source.Host&&p.Value.ConnectionGeneration54!=target.ConnectionGeneration54).ToArray())Targets.TryRemove(entry);
 }
 internal static MainWindow? Window;
 internal static readonly AsyncLocal<bool> Recovery=new(),ShortProbe069=new();
 internal static async Task<string> Send(string key,string code,bool manual,CancellationToken token,Func<CancellationToken,Task<string>> execute){
  var window=Window;
  if(window==null||!Targets.TryGetValue(key,out var target)||code.StartsWith("# DC-REPORT252",StringComparison.Ordinal))
   return await execute(token);
  bool recovery=Recovery.Value;
  async Task<T> Ui<T>(Func<T> read)=>window.Dispatcher.CheckAccess()?read():await window.Dispatcher.InvokeAsync(read);
  var started=DateTimeOffset.UtcNow;
  var mode=await Ui(()=>window.Admit064(target,manual,recovery));
  if(mode<0)throw new PollWait42("NotSent","Клиент недоступен. Ожидается общая проверка связи.",30);
  try{
   if(mode>0||ShortProbe069.Value){
    var address=ConnectionStore.Address(target);
    using var tcp=new TcpClient();
    using var deadline=CancellationTokenSource.CreateLinkedTokenSource(token);
    deadline.CancelAfter(TimeSpan.FromSeconds(3));
    int port=address.Length>0&&ConnectionStore.Ssl(target)?5986:5985;
    try{await tcp.ConnectAsync(address.Length>0?address:target.Host,port,deadline.Token);}
    catch(OperationCanceledException) when(!token.IsCancellationRequested){throw new IOException("TCP WinRM · порт "+port+" не ответил вовремя");}
    catch(SocketException e){throw new IOException("TCP WinRM · "+e.SocketErrorCode+" · "+e.Message,e);}
    await Ui(()=>window.Confirming064(target,true));
   }
   token.ThrowIfCancellationRequested();
   string result=await execute(token);
   await Ui(()=>window.Evidence064(target,started,""));
   return result;
  }catch(Exception e) when(!token.IsCancellationRequested&&IsNetwork(e.Message)){
   await Ui(()=>window.Evidence064(target,started,e.Message));
   throw;
  }finally{if(mode>0||ShortProbe069.Value)await Ui(()=>window.Confirming064(target,false));}
 }
 internal static bool IsNetwork(string message)=>message.StartsWith("TCP WinRM ·",StringComparison.Ordinal)||
  message.StartsWith("Этап WinRM/аутентификации:",StringComparison.Ordinal);
}

public partial class MainWindow {
 readonly HashSet<string> confirming064=new(StringComparer.OrdinalIgnoreCase);
 internal bool Confirming064(TargetRecord target,bool active){
  if(active)confirming064.Add(target.Host);else confirming064.Remove(target.Host);
  return true;
 }
 internal int Admit064(TargetRecord target,bool manual,bool recovery){
  if(closing||target.AdDisabled||!CurrentEndpoint(target)||!CurrentIdentity(target))return -1;
  if(!LostObservation51(target.Host)||Returning062(target.Host))return 0;
  if(!manual&&(!recovery||clientConnections.GetValueOrDefault(target.Host)?.Kind38(DateTimeOffset.UtcNow)=="Access"))return -1;
  return 1;
 }
 internal bool Evidence064(TargetRecord target,DateTimeOffset started,string error){
  if(closing||!CurrentEndpoint(target)||!CurrentIdentity(target)||Returning062(target.Host))return false;
  var host=target.Host;
  if(error.Length>0)ConnectionFailed(host,error,started);
  else{
   if(LostObservation51(host))RemoteService.ForgetTransportWait064(target);
   ConnectionSucceeded(host,started,true);
  }
  return true;
 }
 static string LinkCaption064(string kind)=>kind switch {
  "Connected"=>"Связь есть","SavedConnected"=>"Был доступен","ManualOff"=>"Отключено вручную",
  "Delayed"=>"Уточнение связи","Recovering"=>"Связь восстанавливается","Access"=>"Нет доступа",
  "Unreachable"=>"Нет связи",_=>"Связь не проверена"};
 string LinkSummary064(ComputerRow row){
  if(!clientConnections.TryGetValue(row.Host,out var c))return LinkCaption064(LinkKind(row.Host));
  var text=c.LastSuccess==default?"Успешного ответа ещё не было":"Последний ответ "+ScenarioTime215(c.LastSuccess);
  if(c.LastAttempt!=default)text+=" · попытка "+ScenarioTime215(c.LastAttempt);
  if(c.Error.Length>0)text+=" · "+(c.Error.Contains("HostNotFound")||c.Error.Contains("разрешить имя")?"DNS · имя не найдено":c.Error.StartsWith("TCP WinRM")?c.Error:ConnectionBrief31(c.Error));
  if(c.Kind38(DateTimeOffset.UtcNow)=="Access")return text+" · проверьте учётную запись WinRM";
  if(TransportBudget41.Paused||!automaticLinks064)return text+" · автоматическая проверка выключена";
  return text+(c.NextLink064>DateTimeOffset.UtcNow?" · проверка "+ScenarioTime215(c.NextLink064):" · ожидается проверка связи");
 }
 string ProbeDetail069(ComputerRow row){
  string host=row.Host;
  var link=clientConnections.GetValueOrDefault(host);
  string reason=row.Target.AdDisabled?"Отключён в AD":
   ConnectionStore.Disconnected54(host)?"Подключение отключено вручную":
   Held259(host)?"Пауза после остановки":
   !ConnectionStore.CanConnect(row.Target)?"Требуется настройка подключения":
   connectionReads.ContainsKey(TransportBudget41.Key(ConnectionStore.Capture(row.Target)))?"Проверка уже выполняется":
   LostObservation51(host)?LinkSummary064(row):LinkCaption064(LinkKind(host))+
   (link?.LastSuccess>default(DateTimeOffset)?" · ответ "+ScenarioTime215(link.LastSuccess):"");
  var op=OperationRow38(row);
  if(!LostObservation51(host)&&readFailures34.TryGetValue(ResultKey069(op),out var f))
   reason+="\n"+(NeedsLink069(op,f)?"Проверка связи вместо чтения":"Чтение результата")+" · "+ScenarioTime215(f.Next)+" · сбоев "+f.Count;
  if(link?.ProbeAt069>default(DateTimeOffset))reason+="\n"+link.Probe069+" · "+ScenarioTime215(link.ProbeAt069);
  return reason;
 }
 bool automaticLinks064=true;
 string SavedHint064(ComputerRow row){
  string text="";
  if(reportCache.TryGetValue(row.Host,out var cache)&&CacheMatches(cache)&&cache.Found)
   text+="\nСохранённый отчёт WSUS · "+Display36.Date(cache.Report.LastReportedUtc)+" · к установке "+(cache.Report.RequiredComplete?cache.Report.NeededCount.ToString():"неизвестно");
  if(rebootSnapshots.TryGetValue(row.Host,out var snap))
   text+="\nПерезагрузка по снимку "+Display36.Date(snap.CollectedUtc)+" · "+(snap.Required==true?"требовалась":snap.Required==false?"не требовалась":"не подтверждена");
  return text;
 }
}

public sealed partial class RemoteService {
 internal static void ForgetTransportWait064(TargetRecord target){
  var key=TransportBudget41.Key(target);
  if(snapshotWait42.TryGetValue(key,out var wait)&&wait.Kind is "Unreachable" or "AccessDenied" or "ReadTimeout"){
   snapshotWait42.TryRemove(new KeyValuePair<string,PollWait42>(key,wait));
   networkFailures42.TryRemove(key,out _);
  }
 }
}
