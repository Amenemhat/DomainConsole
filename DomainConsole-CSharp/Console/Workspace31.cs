using System.IO;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using DomainConsole.Shared;
namespace DomainConsole;
public sealed class ClientEvent31 {
 [System.Text.Json.Serialization.JsonIgnore] public List<ClientEvent31> Occurrences36 {get;set;}=new();
 public string Operation36 {get;set;}="";
 [System.Text.Json.Serialization.JsonIgnore] public bool Selected36 {get;set;}
 [System.Text.Json.Serialization.JsonIgnore] public string OccurrenceText36=>Repeats<=1?"":string.Join(Environment.NewLine,Occurrences36.Select(e=>Display36.Date(e.At,true)+" · "+e.VisibleTitle40+(e.Technical253.Length>0?"\n"+e.Technical253:"")));
 [System.Text.Json.Serialization.JsonIgnore] public string Time38=>DateTimeOffset.TryParse(At,out var time)?time.ToLocalTime().Date==DateTime.Now.Date?time.ToLocalTime().ToString("HH:mm"):time.ToLocalTime().ToString("dd.MM HH:mm"):"—";
 [System.Text.Json.Serialization.JsonIgnore] public Brush GlyphBrush39=>Kind=="Warning"?Theme.Brush("AttentionIcon39"):Brush;
 [System.Text.Json.Serialization.JsonIgnore] public string Glyph38=>Kind switch {"Success"=>"Success","Warning"=>"Warning","Error"=>"Error",_=>"Info"};
 [System.Text.Json.Serialization.JsonIgnore] public bool PausedProbe41=>Kind is "Error" or "Warning"&&Details.Contains("DC_PROBE_PAUSED:",StringComparison.Ordinal);
 [System.Text.Json.Serialization.JsonIgnore] public bool ShortTransport40=>PausedProbe41||(Operation36.StartsWith("read-",StringComparison.Ordinal)||Operation36=="poll42")&&(Kind is "Error" or "Warning")&&(Details.Contains("WinRM",StringComparison.OrdinalIgnoreCase)||Details.Contains("WSMan",StringComparison.OrdinalIgnoreCase))||Operation36=="link"&&Kind is "Error" or "Warning"||Text.StartsWith("Этап WinRM/аутентификации:")||Text.StartsWith("Ошибка WinRM/аутентификации");
 [System.Text.Json.Serialization.JsonIgnore] public string VisibleTitle40=>PausedProbe41?"Служебный опрос приостановлен":ShortTransport40?MainWindow.ConnectionBrief31(Details.Length>0?Details:Text):Safe253(Text);
 [System.Text.Json.Serialization.JsonIgnore] public string Body38=>Display36.Text(VisibleTitle40)+(Technical253.Length>0?"\n"+Technical253:"")+(Repeats>1?" · повторов: "+Repeats+" · с "+Display36.Date(FirstAt):"");
 [System.Text.Json.Serialization.JsonIgnore] public string Technical253 {
  get{
   var raw=Details.Length>0?Details:Text;
   if(Details.Length>0&&Text.Length>0&&Text!=VisibleTitle40&&!Details.Contains(Text))raw=Text+"\n"+Details;
   if(raw.Length==0||raw==VisibleTitle40)return "";
   return Safe253(raw);
  }
 }
 internal static string Safe253(string raw)=>System.Text.RegularExpressions.Regex.Replace(raw,
  @"(?im)(password|пароль|secret|access_token|authorization|credential|bearer)(\s*[:=]\s*|\s+)[^\r\n]+","$1$2[скрыто]");
 public int Repeats {get;set;}=1;public string FirstAt {get;set;}="";public string At {get;set;}=DateTime.UtcNow.ToString("o");public string Kind {get;set;}="Info";public string Text {get;set;}="";public string Details {get;set;}="";
 [System.Text.Json.Serialization.JsonIgnore] public string Display=>Display36.Date(At)+"  "+VisibleTitle40+(Repeats>1?" · повторов: "+Repeats+" · с "+Display36.Date(FirstAt):"");
 [System.Text.Json.Serialization.JsonIgnore] public Brush Brush=>Theme.Tone(Kind);
}
public partial class MainWindow {
 bool AutoServiceEnabled=Store.Read("auto-service31.json",true);
 readonly Dictionary<string,string> eventSignatures31=Store.Read("event-signatures31.json",new Dictionary<string,string>());
 readonly Dictionary<string,List<ClientEvent31>> recentEvents31=new(StringComparer.OrdinalIgnoreCase);
 readonly HashSet<string> manualLinkReads31=new(StringComparer.OrdinalIgnoreCase);
 int LinkMinutes31=>Math.Clamp(Store.Read("link-interval31.json",15),1,1440);
 static string EventFolder31(string host)=>Path.Combine(Store.Root,"Events",Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(host.ToUpperInvariant()))));
 void Event31(string host,string category,string signature,string text,string kind="Info",string details="",string at="",string scope=""){
  var key=host.ToUpperInvariant()+"|"+category+(scope.Length>0?"|"+scope:"");if(eventSignatures31.GetValueOrDefault(key)==signature)return;eventSignatures31[key]=signature;
  var entry=new ClientEvent31{Operation36=scope.Length>0?category+"|"+scope:category=="job"?category+"|"+signature.Split('|')[0]:category,Kind=kind,Text=text,Details=details==text?"":details,At=DateTimeOffset.TryParse(at,out var observed)?observed.ToUniversalTime().ToString("o"):DateTime.UtcNow.ToString("o")};if(!recentEvents31.TryGetValue(host,out var list)){list=SafeEvents32(host,3);recentEvents31[host]=list;}list=CompactEvents34(list.Concat(memoryEvents32.GetValueOrDefault(host)??new()).Append(entry));recentEvents31[host]=list;list.Sort((a,b)=>string.CompareOrdinal(b.At,a.At));if(list.Count>3)list.RemoveRange(3,list.Count-3);
  if(!memoryEvents32.TryGetValue(host,out var memory)){memory=new();memoryEvents32[host]=memory;}groupedEvents39.Remove(host);memory.Insert(0,entry);if(memory.Count>500)memory.RemoveRange(500,memory.Count-500);
  if(!pendingEvents32.TryGetValue(host,out var pending)){pending=new();pendingEvents32[host]=pending;}pending.Add(entry);
  var batch=pending.ToList();pending.Clear();eventWrites39[host]=WriteEvents39(host,batch,eventWrites39.GetValueOrDefault(host)??Task.CompletedTask,Math.Clamp(Store.Read("event-days31.json",30),1,365));

 }
 static List<ClientEvent31> ReadEvents31(string host,int limit){var result=new List<ClientEvent31>();var folder=EventFolder31(host);if(!Directory.Exists(folder))return result;foreach(var file in Directory.GetFiles(folder,"*.jsonl").OrderByDescending(f=>Path.GetFileName(f))){foreach(var line in File.ReadLines(file).TakeLast(limit).Reverse()){try{var e=JsonSerializer.Deserialize<ClientEvent31>(line);if(e!=null){if(e.Details==e.Text)e.Details="";result.Add(e);}}catch(JsonException){}if(result.Count>=limit)return result;}}return result;}

 public static string ConnectionBrief31(string error){
  if(string.IsNullOrWhiteSpace(error))return "Причина не получена";
  if(error.Contains("DC_PROBE_PAUSED:"))return "Служебный опрос приостановлен";
  if(AccessError(error))return "Отказано в доступе WinRM";
  if(ClientConnectionState.LocalFailure246(error)){
   if(error.Contains("Превышено время"))return "Истекло время подключения или чтения";
   if(error.Contains("занят")||error.Contains("фоновое подключение"))return "Канал занят · запрос не отправлен";
   return "Ожидание отменено · выполнение задания этим не отменено";
  }
  if(error.Contains("timeout",StringComparison.OrdinalIgnoreCase)||error.Contains("вовремя"))return "Превышено время ожидания ответа";
  if(error.Contains("WinRM",StringComparison.OrdinalIgnoreCase)||error.Contains("WSMan",StringComparison.OrdinalIgnoreCase))return "Ошибка подключения WinRM";
  if(error.Contains("CLIXML"))return "Ошибка PowerShell";
  var first=ClientEvent31.Safe253(error).Split('\r','\n')[0];return first.Length>140?first[..140]+"…":first;
 }
 readonly Dictionary<string,Task<bool>> connectionReads=new(StringComparer.OrdinalIgnoreCase);
 readonly HashSet<string> joined069=new();
 async Task<bool> CheckConnectionObserved47(ComputerRow row,Func<TargetRecord,Task<string>>? check=null,bool shortProbe=false){
  string key=TransportBudget41.Key(ConnectionStore.Capture(row.Target));
  if(connectionReads.TryGetValue(key,out var pending)){joined069.Add(key);return await pending;}
  var completion=new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
  connectionReads.Add(key,completion.Task);
  var oldRecovery=ClientWire064.Recovery.Value;ClientWire064.Recovery.Value=true;
  bool manual=PollingControl43.IsManual56;
  var oldShort=ClientWire064.ShortProbe069.Value;ClientWire064.ShortProbe069.Value=shortProbe;
  try{bool ok=await ReadConnectionObserved(row,check);completion.TrySetResult(ok);
   if(!closing&&CurrentEndpoint(row.Target)&&CurrentIdentity(row.Target)){
    var who=joined069.Remove(key)?"Совместная":manual?"Ручная":"Автоматическая";
    var result=ok?"WinRM подтверждён":LinkCaption064(LinkKind(row.Host));
    var cause=shortProbe?" · после тайм-аутов чтения":"";
    if(clientConnections.TryGetValue(row.Host,out var checkedLink069)){
     checkedLink069.ProbeAt069=DateTimeOffset.UtcNow;
     checkedLink069.Probe069=who+" проверка · "+result+cause;
     QueueWrite236("client-connections.json",clientConnections);
    }
    Event31(row.Host,"probe069",who+result+cause,who+" проверка связи · "+result,ok?"Success":"Warning",cause.Trim(' ','·'));
   }
   return ok;}
  catch(Exception ex){completion.TrySetException(ex);throw;}
  finally{joined069.Remove(key);ClientWire064.ShortProbe069.Value=oldShort;ClientWire064.Recovery.Value=oldRecovery;connectionReads.Remove(key);}
 }
 async Task<bool> ReadConnectionObserved(ComputerRow row,Func<TargetRecord,Task<string>>? check){
  var target=ConnectionStore.Capture(row.Target);var generation=PollingControl43.Token;var started=DateTimeOffset.UtcNow;
  bool Current47()=>!closing&&!PollingControl43.BackgroundPaused56&&!generation.IsCancellationRequested&&CurrentEndpoint(target);
  if(!Current47())return false;
  var link=clientConnections.GetValueOrDefault(row.Host);
  var prior=LostObservation51(row.Host)?RelevantActive61(HostJobs39(row.Host)):default;
  try{
   await (check??remote.CheckConnection)(target);if(!Current47())return false;
   ReadSucceeded34(row.Host,"проверка связи");ConnectionSucceeded(row.Host,started,true);if(LostObservation51(row.Host))return false;
   if(prior.Target!=null&&ActiveTarget(prior.Target)&&CurrentIdentity(prior.Target)&&CurrentEndpoint(prior.Target)){
    var original=new ComputerRow(prior.Target,prior.Job.Id);
    if(!stopping259.ContainsKey(row.Host)&&!ObservationStopped51(original)&&!ObservationExpired51(original)){
     var saved069=ClientWire064.ShortProbe069.Value;
     ClientWire064.ShortProbe069.Value=false;
     try{
      await Poll(original,afterLink:true);
      if(Current47()&&CurrentIdentity(prior.Target)&&CurrentEndpoint(prior.Target)&&!stopping259.ContainsKey(row.Host)){
       string decision=readFailures34.ContainsKey(ResultKey069(original))?"Чтение отложено по расписанию":
         ActiveTarget(prior.Target)?"Продолжается наблюдение за прежним заданием":"Получен итог прежнего задания";
       Event31(row.Host,"reconnect069",prior.Job.Id,decision,"Info","После восстановления связи · "+prior.Job.Id+" · повторный запуск не создавался",scope:prior.Job.Id);
      }
     }finally{ClientWire064.ShortProbe069.Value=saved069;}
    }
   }
   return true;
  }
  catch(Exception ex){
   if(Current47()){
    if(IsReadFailure34(ex))ReadFailed34(row.Host,"проверка связи",ex);
    else ConnectionFailed(row.Host,ex.Message,started);
   }
   return false;
  }
 }
 async void HeaderLink_Click(object sender,RoutedEventArgs e){using var manual56=PollingControl43.Manual56("control");if(PollingControl43.BackgroundPaused56){Notify("Опрос выключен. Включите его рядом с настройками.");return;}if(ComputerGrid.SelectedItem is not ComputerRow row||!manualLinkReads31.Add(row.Host))return;var generation=PollingControl43.Token;LinkBusy60.Visibility=Visibility.Visible;HeaderLinkText.Text="Проверка…";try{if(!await EnsureEndpointCredentials(new(){row})||generation.IsCancellationRequested||PollingControl43.BackgroundPaused56)return;await CheckConnectionObserved47(row);}catch(OperationCanceledException) when(generation.IsCancellationRequested||PollingControl43.BackgroundPaused56){return;}catch(Exception ex){if(!generation.IsCancellationRequested&&CurrentHost(row.Host))Notify(ShortConnectionError(ex.Message));}finally{manualLinkReads31.Remove(row.Host);LinkBusy60.Visibility=Visibility.Hidden;HeaderLink.IsEnabled=true;RefreshOutcomes();if(IsCurrent(row))UpdateWsusStage();}}
 async void HeaderAddress_Click(object sender,RoutedEventArgs e){if(ComputerGrid.SelectedItem is ComputerRow row)await EditConnection(row,"");}
 async Task PollBackgroundLinks31(){if(TransportBudget41.Paused||closing||!(automaticLinks064=Store.Read("link-automatic31.json",true)))return;var generation=PollingControl43.Token;
  async Task Check234(ComputerRow row){
   if(!links234.Add(row.Host))return;
   if(clientConnections.TryGetValue(row.Host,out var checked069)&&reportCache.TryGetValue(row.Host,out var report069)&&CacheMatches(report069))
    checked069.ReportHint064=report069.Report.LastReportedUtc;
   try{await CheckConnectionObserved47(row);}finally{links234.Remove(row.Host);}
  }
  int available=Math.Max(0,Limits234.Batch("links",Computers.Count)-links234.Count);if(available==0)return;
  var now=DateTimeOffset.UtcNow;
  bool Eligible(ComputerRow row){
   var link=clientConnections.GetValueOrDefault(row.Host);
   if(link?.Kind38(now)=="Access"||!ConnectionStore.CanConnect(row.Target)||!ReadDue34(row.Host+"|проверка связи")||link?.RecoveryDue(now)!=true||link.WinRmAfter064>now)return false;
   var active=RelevantActive61(HostJobs39(row.Host));
   if(active.Target==null||!CurrentIdentity(active.Target)||!CurrentEndpoint(active.Target))return false;
   var observed=new ComputerRow(active.Target,active.Job.Id);
   return TransferStage(active.Target.State)&&!ObservationStopped51(observed)&&!ObservationExpired51(observed)&&TransferObservedAtLoss(link,active.Target.State,active.Target.OutputReceivedUtc58);
  }
  var fast=Computers.Where(r=>!Returning062(r.Host)&&!stopping259.ContainsKey(r.Host)&&!links234.Contains(r.Host)&&!r.Target.AdDisabled&&!ConnectionStore.Disconnected54(r.Host)&&Eligible(r)).OrderBy(r=>clientConnections[r.Host].LastAttempt).Take(available).ToList();
  var checks=new List<Task>();
  foreach(var row in fast){
   if(closing||TransportBudget41.Paused||generation.IsCancellationRequested)return;
   if(!clientConnections[row.Host].RecoveryDue(DateTimeOffset.UtcNow)||connectionReads.ContainsKey(TransportBudget41.Key(ConnectionStore.Capture(row.Target))))continue;
   clientConnections[row.Host].RecoveryChecks++;QueueWrite236("client-connections.json",clientConnections);
   checks.Add(Check234(row));
  }
  int minutes=LinkMinutes31;
  bool Due064(ComputerRow row){
   var host=row.Host;
   if(Returning062(host)||stopping259.ContainsKey(host)||AgentActive259(host)&&!LostObservation51(host)||links234.Contains(host)||
      connectionReads.Count>0&&connectionReads.ContainsKey(TransportBudget41.Key(row.Target))||fast.Contains(row)||row.Target.AdDisabled||
      ConnectionStore.Disconnected54(host)||!ConnectionStore.CanConnect(row.Target)||!ReadDue34(host+"|проверка связи"))return false;
   var c=clientConnections.GetValueOrDefault(host);
   if(c!=null&&LostObservation51(host)){
    if(c.Kind38(now)=="Access"||c.WinRmAfter064>now||Eligible(row))return false;
    if(c.InLinkGrace(now)&&c.RecoveryChecks>=3)return false;
    if(c.NextLink064<=now)return true;
    if(reportCache.TryGetValue(host,out var cache)&&CacheMatches(cache)&&cache.Found&&!cache.LookupMissing53&&
       !row.IdentityConflict58&&DateTimeOffset.TryParse(cache.Report.LastReportedUtc,out var at)&&at>c.LastAttempt&&at<=now&&
       c.ReportHint064!=cache.Report.LastReportedUtc&&rebootSnapshots.TryGetValue(host,out var snapshot)&&IdentityMatches061(cache.Report,snapshot)){
     return true;
    }
    return false;
   }
   return (c==null||now-c.LastSuccess>=TimeSpan.FromMinutes(2)&&now-c.LastAttempt>TimeSpan.FromMinutes(minutes))&&NeedsRoutineClientDiagnosis(row,AssessClient41(row).Kind);
  }
  foreach(var row in Computers.Where(Due064).OrderBy(r=>clientConnections.GetValueOrDefault(r.Host)?.LastAttempt??DateTimeOffset.MinValue).Take(available-fast.Count).ToList()){
   if(closing||TransportBudget41.Paused||generation.IsCancellationRequested)return;
   checks.Add(Check234(row));
  }
  if(checks.Count>0){await Task.WhenAll(checks);RefreshOutcomes();}}
 void AutoService_Changed(object sender,RoutedEventArgs e){if(!IsLoaded)return;AutoServiceEnabled=AutoServiceToggle.IsChecked==true;Store.Write("auto-service31.json",AutoServiceEnabled);if(!AutoServiceEnabled){foreach(var p in maintenancePlans.Values.Where(p=>!p.Done)){p.Done=true;p.Phase="Автоматическое продолжение выключено";foreach(var id in new[]{p.JobId,p.NextJobId}){var job=History.FirstOrDefault(j=>j.Id==id&&j.AutomaticChild31);if(job==null)continue;foreach(var t in job.Targets.Where(t=>t.Status=="Queued"&&t.State==null))t.Status="Cancelled";}}var keep=queue.Where(q=>q.Target.Status!="Cancelled").ToList();queue.Clear();foreach(var q in keep)queue.Enqueue(q);foreach(var w in rebootWatches.Values){if(w.ExplicitScan51)continue;w.Scan=false;var origin=History.FirstOrDefault(j=>j.Id==w.JobId);if(origin!=null)origin.ScanAfterReboot=false;var followup=History.FirstOrDefault(j=>j.Id==w.FollowupId);if(followup!=null)foreach(var t in followup.Targets.Where(t=>t.Status=="Queued"&&t.State==null))t.Status="Cancelled";}var watchKeep49=queue.Where(q=>q.Target.Status!="Cancelled").ToList();queue.Clear();foreach(var q in watchKeep49)queue.Enqueue(q);QueueWrite236("reboot-watches.json",rebootWatches);SaveMaintenance();Save();}RefreshAttentionButton();Notify(AutoServiceEnabled?"Автообслуживание включено для новых действий WSUS":"Будущие автоматические шаги выключены. Начатые операции продолжаются.");}
 void RestoreAutoMaintenance31(){if(!AutoServiceEnabled)return;foreach(var entry in rebootWatches.Where(x=>x.Value.Done&&x.Value.Scan&&x.Value.FollowupId.Length>0)){if(maintenancePlans.ContainsKey(entry.Key))continue;var job=History.FirstOrDefault(j=>j.Id==entry.Value.FollowupId);var target=job?.Targets.FirstOrDefault(t=>t.Host.Equals(entry.Key,StringComparison.OrdinalIgnoreCase));if(target?.State?.UpdatesRemaining>0&&target.Status=="Completed"&&DateTimeOffset.TryParse(target.State.Ended,out var ended)&&DateTimeOffset.UtcNow-ended<TimeSpan.FromDays(2)&&History.FirstOrDefault(j=>IsWsusJob(j)&&j.Targets.Any(t=>t.Host.Equals(entry.Key,StringComparison.OrdinalIgnoreCase)))?.Id==job!.Id)BeginMaintenance(job);}}
 void RefreshHeader31(ComputerRow row){PaintAgent069(row);RefreshPlan44(row.Host);RefreshIdentity58(row.Host);
  RefreshRebootHeader();RefreshAddress40(row);HeaderAddress40.Text=row.Address40;HeaderAddress40.ToolTip=row.AddressHint40;HeaderAddress40.Visibility=row.AddressVisibility40;
  CurrentDetails.Text=row.OS;CurrentDetails.ToolTip=row.OS+"\n"+row.Host+ConnectionStore.Description(row.Host);
  HeaderLinkGlyph.Visibility=LinkKind(row.Host) is "Unknown" or "SavedConnected"?Visibility.Hidden:Visibility.Visible;HeaderLinkGlyph.Kind=LinkKind(row.Host);HeaderLinkGlyph.Tint=LinkKind(row.Host)=="Connected"?Theme.Tone("Success"):LinkKind(row.Host) is "Access" or "Delayed" or "Recovering"?Theme.Tone("Warning"):Theme.Brush("TextMuted");
  HeaderLinkText.Text=Returning062(row.Host)?"Перезагрузка":LinkCaption064(LinkKind(row.Host));HeaderLink.ToolTip=LinkHint(row);
  HeaderTimes31.Text=(clientConnections.TryGetValue(row.Host,out var link)&&link.LastSuccess!=default?"Ответ: "+Age(DateTimeOffset.UtcNow-link.LastSuccess)+(DateTimeOffset.UtcNow-link.LastSuccess<TimeSpan.FromMinutes(1)?"  ·  ":" назад  ·  "):"")+UptimeText(row.Host);HeaderTimes31.ToolTip=UptimeHint(row.Host);
  RefreshClientReport35(row);
  HeaderUpdateCount31.Text=UpdateCountText31(row.Host);HeaderUpdateCount31.Foreground=UpdateCountBrush31(row.Host);
  var job=ChannelJob(row,MainTabs.SelectedItem==WsusTab);var t=job?.Targets.FirstOrDefault(t=>t.Host.Equals(row.Host,StringComparison.OrdinalIgnoreCase));
  RefreshServiceBadge34(row);QueueLayout39();
  if(!recentEvents31.TryGetValue(row.Host,out var list)){list=SafeEvents32(row.Host,3);recentEvents31[row.Host]=list;}var key=string.Join("|",list.Select(x=>x.At+x.Text));if(headerEventsKey32!=row.Host+key){bool animate=headerEventsHost32==row.Host;headerEventsHost32=row.Host;headerEventsKey32=row.Host+key;HeaderRecent31.ItemsSource=list.ToList();if(animate){HeaderRecent31.RenderTransform=new TranslateTransform();HeaderRecent31.RenderTransform.BeginAnimation(TranslateTransform.YProperty,new System.Windows.Media.Animation.DoubleAnimation(-5,0,TimeSpan.FromMilliseconds(160)));HeaderRecent31.BeginAnimation(OpacityProperty,new System.Windows.Media.Animation.DoubleAnimation(0.5,1,TimeSpan.FromMilliseconds(160)));}}
  if(MainTabs.SelectedItem==WsusTab&&EventHistoryGroup32.IsExpanded)RefreshEventHistory32(row.Host);else EventHeader46.Text="История событий";HeaderRecent31.Visibility=Visibility.Collapsed;
  EventStorageError32.Text=EventErrors39(row.Host);EventStorageError32.Visibility=EventStorageError32.Text.Length>0?Visibility.Visible:Visibility.Collapsed;if(EventStorageError32.Text.Length>0){EventHeader46.Text="История событий · ошибка сохранения";EventHistoryGroup32.ToolTip=EventStorageError32.Text;}else EventHistoryGroup32.ToolTip="Показать предыдущие события выбранного компьютера";
 }
 readonly Dictionary<string,List<ClientEvent31>> memoryEvents32=new(StringComparer.OrdinalIgnoreCase),pendingEvents32=new(Store.Read("event-retry39.json",new Dictionary<string,List<ClientEvent31>>()),StringComparer.OrdinalIgnoreCase);
 readonly Dictionary<string,string> eventWriteErrors32=new(StringComparer.OrdinalIgnoreCase);
 string headerEventsKey32="",headerEventsHost32="",historyEventsKey32="";
 List<ClientEvent31> SafeEvents32(string host,int limit){if(!diskReadAt39.TryGetValue(host,out var at)||DateTimeOffset.UtcNow-at>TimeSpan.FromMinutes(1))_=LoadEvents39(host);return diskEvents39.GetValueOrDefault(host)?.Take(limit).ToList()??new();}
 static string EventKey32(ClientEvent31 item)=>item.At+"|"+item.Kind+"|"+item.Text+"|"+item.Details;
 List<ClientEvent31> AllEvents32(string host){if(!diskReadAt39.TryGetValue(host,out var read39)||DateTimeOffset.UtcNow-read39>TimeSpan.FromMinutes(1))_=LoadEvents39(host);var disk=diskEvents39.GetValueOrDefault(host);var memory=memoryEvents32.GetValueOrDefault(host);var recent=recentEvents31.GetValueOrDefault(host);int count=memory?.Count??0;if(groupedEvents39.TryGetValue(host,out var old)&&ReferenceEquals(old.Disk,disk)&&ReferenceEquals(old.Memory,memory)&&ReferenceEquals(old.Recent,recent)&&old.Count==count)return old.Result;var result=CompactEvents34((disk??new()).Concat(memory??new()).Concat(recent??new()).DistinctBy(e=>EventKey32(e)+"|"+e.Operation36));groupedEvents39[host]=(disk,memory,recent,count,result);return result;}
 static string EventGroupKey36(ClientEvent31 e)=>e.FirstAt+"|"+e.Kind+"|"+e.Operation36+"|"+e.Text+"|"+e.Details;
 bool historyReset35=true;string historyHost35="";List<ClientEvent31>? historyPending35;
 void RefreshEventHistory32(string host){RefreshCollector44(host);
  var all=AllEvents32(host);
  var selected36=EventList32.SelectedItems.Cast<ClientEvent31>().Select(EventGroupKey36).ToHashSet();
  var items=all.Where(x=>EventMatches47(x,EventFilter47.SelectedIndex)).ToList();EventHeader46.Text="История событий · "+items.Count;
  foreach(var item in items)item.Selected36=selected36.Contains(EventGroupKey36(item));
  var key=host+EventFilter47.SelectedIndex+string.Join("|",items.Select(x=>EventKey32(x)+"|"+x.Repeats));bool reset=historyReset35||historyHost35!=host;if(key==historyEventsKey32&&!reset)return;
 var viewer=Visual33<ScrollViewer>(EventList32).FirstOrDefault();
  if(!reset&&viewer?.VerticalOffset>1){historyPending35=items;var previous=EventList32.Items.Cast<ClientEvent31>().Select(EventKey32).ToHashSet();int count=items.Count(x=>!previous.Contains(EventKey32(x)));NewEvents35.Content=count>0?"Новых событий: "+count+" ↑":"События обновлены ↑";NewEvents35.Visibility=Visibility.Visible;return;}
  historyEventsKey32=key;historyHost35=host;historyReset35=false;historyPending35=null;NewEvents35.Visibility=Visibility.Collapsed;EventList32.ItemsSource=items;foreach(var item in items.Where(x=>x.Selected36))EventList32.SelectedItems.Add(item);EventSelection36_Changed(this,new RoutedEventArgs());
  Dispatcher.BeginInvoke(new Action(()=>Visual33<ScrollViewer>(EventList32).FirstOrDefault()?.ScrollToTop()),System.Windows.Threading.DispatcherPriority.Loaded);
 }
 void NewEvents35_Click(object sender,RoutedEventArgs e){historyReset35=true;if(ComputerGrid.SelectedItem is ComputerRow row)RefreshEventHistory32(row.Host);}
 void EventScroll35_Changed(object sender,ScrollChangedEventArgs e){if(e.VerticalOffset<=1&&historyPending35!=null&&IsLoaded&&ComputerGrid.SelectedItem is ComputerRow row){historyReset35=true;RefreshEventHistory32(row.Host);}}
 void EventCopy35_KeyDown(object sender,System.Windows.Input.KeyEventArgs e){if(e.Key==System.Windows.Input.Key.A&&System.Windows.Input.Keyboard.Modifiers.HasFlag(System.Windows.Input.ModifierKeys.Control)){EventList32.SelectAll();e.Handled=true;return;}if(e.Key==System.Windows.Input.Key.C&&System.Windows.Input.Keyboard.Modifiers.HasFlag(System.Windows.Input.ModifierKeys.Control)&&!(System.Windows.Input.Keyboard.FocusedElement is TextBox text54&&text54.SelectionLength>0)){CopyEvents32_Click(sender,new RoutedEventArgs());e.Handled=true;}}
 void EventHistory_Click(object sender,RoutedEventArgs e)=>EventHistoryGroup32.IsExpanded=!EventHistoryGroup32.IsExpanded;
 void EventHistory32_Changed(object sender,RoutedEventArgs e){if(!IsLoaded||e.OriginalSource!=EventHistoryGroup32)return;Store.Write("event-history-expanded38.json",EventHistoryGroup32.IsExpanded);ArrangeIdentity34();HeaderRecent31.Visibility=Visibility.Collapsed;historyReset35=true;if(ComputerGrid.SelectedItem is ComputerRow row)RefreshEventHistory32(row.Host);}
 void EventFilter32_Changed(object sender,RoutedEventArgs e){if(IsLoaded)Store.Write("event-filter50.json",Math.Clamp(EventFilter47.SelectedIndex,0,3));if(IsLoaded&&ComputerGrid.SelectedItem is ComputerRow row){historyEventsKey32="";historyReset35=true;RefreshEventHistory32(row.Host);}}
 static string EventCopyText36(IEnumerable<ClientEvent31> items)=>string.Join(Environment.NewLine+Environment.NewLine,items.Select(x=>Display36.Text(x.Display)+(x.Technical253.Length>0?"\n"+x.Technical253:"")+(x.Repeats>1?"\nПовторения:\n"+x.OccurrenceText36:"")));
 void EventSelection36_Changed(object sender,RoutedEventArgs e){if(EventCopySelected36==null)return;int count=EventList32.SelectedItems.Count;EventCopySelected36.ToolTip="Копировать выбранные события ("+count+")";EventCopySelected36.IsEnabled=count>0;}

 void EventSelect36_Mouse(object sender,System.Windows.Input.MouseButtonEventArgs e){var element=e.OriginalSource as DependencyObject;while(element!=null&&element!=EventList32){if(element is FrameworkElement f&&f.DataContext is ClientEvent31 item){EventList32.SelectedItem=item;break;}element=VisualTreeHelper.GetParent(element);}}
 void EventCurrent36_Changed(object sender,SelectionChangedEventArgs e){EventSelection36_Changed(sender,e);if(EventCopyOne36!=null)EventCopyOne36.IsEnabled=EventList32.SelectedItem!=null;}
 void CopyEventOne36_Click(object sender,RoutedEventArgs e){if(EventList32.SelectedItem is ClientEvent31 item)Clipboard.SetText(EventCopyText36(new[]{item}));}
 void CopyEventSelected36_Click(object sender,RoutedEventArgs e){var items=EventList32.SelectedItems.Cast<ClientEvent31>().ToList();if(items.Count>0)Clipboard.SetText(EventCopyText36(items));}
 async void CopyEventAll36_Click(object sender,RoutedEventArgs e)=>await Guard(CopyAllEvents39);
 async Task CopyAllEvents39(){if(ComputerGrid.SelectedItem is ComputerRow row){int filter47=EventFilter47.SelectedIndex;if(eventWrites39.TryGetValue(row.Host,out var write))await write;await LoadEvents39(row.Host);Clipboard.SetText(EventCopyText36(AllEvents32(row.Host).Where(x=>EventMatches47(x,filter47))));}}
 void CopyEvents32_Click(object sender,RoutedEventArgs e){var selected=EventList32.SelectedItems.Cast<ClientEvent31>().ToList();if(selected.Count>0)Clipboard.SetText(EventCopyText36(selected));else CopyEventAll36_Click(sender,e);}
}

