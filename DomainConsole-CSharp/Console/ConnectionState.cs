using System.Windows;
namespace DomainConsole;
public sealed class ClientConnectionState {
 public DateTimeOffset FailureObservedSince {get;set;}public DateTimeOffset LastSuccess {get;set;}public DateTimeOffset LastAttempt {get;set;}public string Error {get;set;}="";
 public DateTimeOffset EvidenceStarted38 {get;set;}public DateTimeOffset LastFailureCounted38 {get;set;}public DateTimeOffset LastRecoveryCounted38 {get;set;}
 public int Failures38 {get;set;}public int Recovery38 {get;set;}public bool Lost38 {get;set;}
 public DateTimeOffset LastRestoredUtc {get;set;}
 public DateTimeOffset LossConfirmedUtc {get;set;}
 public DateTimeOffset NextLink064 {get;set;}
 public DateTimeOffset WinRmAfter064 {get;set;}
 public string Probe069 {get;set;}="";public DateTimeOffset ProbeAt069 {get;set;}
 public string ReportHint064 {get;set;}="";
 public static TimeSpan Interval064(int failures,TimeSpan elapsed)=>elapsed>=TimeSpan.FromHours(8)?Limits234.Minutes("linkLong"):
  elapsed>=TimeSpan.FromHours(1)?Limits234.Minutes("linkHour"):
  failures<=1?Limits234.Seconds("linkFirst"):TimeSpan.FromSeconds(Limits234.Back(failures-1));
 public int RecoveryChecks {get;set;}
 public bool InLinkGrace(DateTimeOffset now)=>LossConfirmedUtc!=default&&Lost38&&Error.Length>0&&!MainWindow.AccessError38(Error)&&now>=LossConfirmedUtc&&now-LossConfirmedUtc<TimeSpan.FromMinutes(15);
 public bool RecoveryDue(DateTimeOffset now){
  if(!InLinkGrace(now)||RecoveryChecks>=3)return false;
  return now-LossConfirmedUtc>=TimeSpan.FromSeconds(RecoveryChecks switch{0=>30,1=>90,_=>210})&&(RecoveryChecks==0||now-LastAttempt>=TimeSpan.FromSeconds(RecoveryChecks==1?60:120));
 }
 public static bool LocalFailure246(string error)=>error.Contains("canceled",StringComparison.OrdinalIgnoreCase)||
  error.Contains("cancelled",StringComparison.OrdinalIgnoreCase)||error.Contains("Превышено время операции подключения или чтения")||
  error.Contains("фоновое подключение к этому ПК")||error.Contains("Канал занят")||error.Contains("Опрос выключен")||
  error.Contains("DC_PROBE_PAUSED:")||error.Contains("повтор не создан")||error.Contains("Ожидание отменено");
 public void Restore246(){
  if(!LocalFailure246(Error))return;
  Lost38=false;Failures38=Recovery38=RecoveryChecks=0;Error="";
  WinRmAfter064=NextLink064=FailureObservedSince=LossConfirmedUtc=LastFailureCounted38=LastRecoveryCounted38=default;
 }
 public bool Observe38(bool success,string error,DateTimeOffset started,DateTimeOffset now){
  if(!success&&LocalFailure246(error))return false;
  if(started<EvidenceStarted38)return false;EvidenceStarted38=started;LastAttempt=now;
  if(success){WinRmAfter064=NextLink064=default;LastFailureCounted38=default;if(LossConfirmedUtc!=default)LastRestoredUtc=now;LossConfirmedUtc=default;RecoveryChecks=0;LastSuccess=now;Error="";Failures38=0;FailureObservedSince=default;if(Lost38){if(LastRecoveryCounted38==default||now-LastRecoveryCounted38>=TimeSpan.FromSeconds(10)){Recovery38++;LastRecoveryCounted38=now;}if(Recovery38>=2){Lost38=false;Recovery38=0;LastRecoveryCounted38=default;}}return true;}
  Error=error;Recovery38=0;LastRecoveryCounted38=default;if(FailureObservedSince==default)FailureObservedSince=now;
  bool wire=ClientWire064.IsNetwork(error);
  if(wire&&LastFailureCounted38!=now||LastFailureCounted38==default||now-LastFailureCounted38>=TimeSpan.FromSeconds(10)){Failures38++;LastFailureCounted38=now;}
  bool confirmed=wire&&(Failures38>=2||LastSuccess!=default&&now-LastSuccess>=TimeSpan.FromMinutes(5));
  var interval=Interval064(confirmed?Math.Max(2,Failures38):Failures38,now-FailureObservedSince);
  NextLink064=now+interval;
  if(wire&&error.StartsWith("Этап WinRM/"))WinRmAfter064=NextLink064;
  if(confirmed||Failures38>=3&&now-FailureObservedSince>=TimeSpan.FromSeconds(60)){if(!Lost38||LossConfirmedUtc==default&&LastSuccess!=default&&LastSuccess<=FailureObservedSince&&now-LastSuccess<TimeSpan.FromMinutes(15)){LossConfirmedUtc=now;RecoveryChecks=0;}Lost38=true;}
  return true;
 }
 public string Kind38(DateTimeOffset now){if(Error.Contains("введите учётные",StringComparison.OrdinalIgnoreCase))return "Unknown";if(MainWindow.AccessError38(Error))return "Access";if(Lost38)return LastSuccess!=default&&Error.Length==0?"Delayed":"Unreachable";if(Error.Length>0){if(ClientWire064.IsNetwork(Error))return "Delayed";if(LastSuccess!=default&&now-LastSuccess<TimeSpan.FromSeconds(60)&&now-FailureObservedSince<TimeSpan.FromSeconds(30))return "Connected";return "Delayed";}return LastSuccess==default||LastSuccess>now?"Unknown":now-LastSuccess<TimeSpan.FromSeconds(90)?"Connected":"SavedConnected";}
}
public partial class MainWindow {
 readonly HashSet<string> liveConnections=new(StringComparer.OrdinalIgnoreCase);
 readonly Dictionary<string,ClientConnectionState> clientConnections=new(Store.Read("client-connections.json",new Dictionary<string,ClientConnectionState>()),StringComparer.OrdinalIgnoreCase);
 public static bool AccessError38(string text)=>text.Length>0&&AccessError(text);
 static bool StateFresh(DomainConsole.Shared.RemoteState? state)=>state!=null&&DateTimeOffset.TryParse(state.Updated,out var at)&&at<=DateTimeOffset.UtcNow&&DateTimeOffset.UtcNow-at<TimeSpan.FromSeconds(90);
 bool ConnectionFresh(string host)=>clientConnections.TryGetValue(host,out var value)&&liveConnections.Contains(host)&&!value.Lost38&&value.Error.Length==0&&value.LastSuccess<=DateTimeOffset.UtcNow&&DateTimeOffset.UtcNow-value.LastSuccess<TimeSpan.FromSeconds(90);
 void ConnectionSucceeded(string host,DateTimeOffset started=default,bool verifiedEndpoint52=false){var now=DateTimeOffset.UtcNow;var value=clientConnections.GetValueOrDefault(host)??new();var previousSuccess52=value.LastSuccess;bool returning52=value.Error.Length>0||value.Lost38;bool wasLost50=value.Lost38;bool wasAccess50=value.Kind38(now)=="Access";if(!value.Observe38(true,"",started==default?now:started,now))return;if(verifiedEndpoint52){value.Lost38=false;value.Recovery38=0;value.LastRecoveryCounted38=default;if(statusLimitations.GetValueOrDefault(host,"").StartsWith("Нет учётных",StringComparison.Ordinal))statusLimitations.Remove(host);}clientConnections[host]=value;
  if(!returning52&&liveConnections.Contains(host)&&now-previousSuccess52<TimeSpan.FromSeconds(30))return;
  if(returning52&&!value.Lost38)ResumeConnection52(host,previousSuccess52,now);RecordConnectionTransition50(host,wasLost50,wasAccess50,value);Event31(host,"link","connected","Связь WinRM подтверждена","Success");liveConnections.Add(host);QueueWrite236("client-connections.json",clientConnections);RefreshOutcomes();}
 void ConnectionFailed(string host,string message,DateTimeOffset started=default){if(ClientConnectionState.LocalFailure246(message)){
  statusLimitations[host]=ConnectionBrief31(message);
  Event31(host,"read-link246",message,"Проверка связи не завершена","Warning",message);return;
 }
 if(!ClientWire064.IsNetwork(message)&&!Returning062(host)&&
    (message.Contains("WUA",StringComparison.OrdinalIgnoreCase)||message.Contains("SYSTEM",StringComparison.Ordinal)||
     message.Contains("файл",StringComparison.OrdinalIgnoreCase)||message.Contains("сборщик",StringComparison.OrdinalIgnoreCase))){
  statusLimitations[host]=ShortConnectionError(message);return;
 }
 if(message.Contains("повтор не создан",StringComparison.Ordinal)){statusLimitations[host]="Фоновое чтение уже выполняется; прежняя доступность сохранена";return;}if(message.Contains("DC_PROBE_PAUSED:",StringComparison.Ordinal)){statusLimitations[host]="Опрос приостановлен; прежняя доступность сохранена";return;}var now=DateTimeOffset.UtcNow;var value=clientConnections.GetValueOrDefault(host)??new();bool wasLost50=value.Lost38;bool wasAccess50=value.Kind38(now)=="Access";if(started!=default&&started<=value.EvidenceStarted38&&message==value.Error)return;if(!value.Observe38(false,message,started==default?now:started,now))return;if(reportCache.TryGetValue(host,out var report064))value.ReportHint064=report064.Report.LastReportedUtc;
  if(!value.Lost38&&value.NextLink064>now.AddSeconds(30))value.NextLink064=now+Limits234.Seconds("linkFirst");
  if(value.Failures38>=4)value.NextLink064=value.NextLink064.AddSeconds((uint)StringComparer.OrdinalIgnoreCase.GetHashCode(host)%20);
  clientConnections[host]=value;RecordConnectionTransition50(host,wasLost50,wasAccess50,value);Event31(host,"link",message,ConnectionBrief31(message),"Warning",message);liveConnections.Add(host);QueueWrite236("client-connections.json",clientConnections);RefreshOutcomes();}
 string ConnectionDescription(string host){var row=Computers.FirstOrDefault(r=>r.Host.Equals(host,StringComparison.OrdinalIgnoreCase))??new(new(){Host=host});return LinkHint(row).Split('\n')[0]+(clientConnections.TryGetValue(host,out var c)&&c.LastSuccess!=default?" · ответ "+Age(DateTimeOffset.UtcNow-c.LastSuccess)+" назад":"");}
}
