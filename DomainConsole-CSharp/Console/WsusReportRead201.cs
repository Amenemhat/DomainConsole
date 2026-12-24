using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using DomainConsole.Shared;

namespace DomainConsole;

public partial class MainWindow {
 sealed record ReportRead201(bool Success,string Text,DateTimeOffset? DeferredUntil=null);
 readonly Dictionary<string,TaskCompletionSource<ReportRead201>> reportReading=new(StringComparer.OrdinalIgnoreCase);
 readonly Dictionary<string,(string Text,string Tone)> manualReportFeedback201=new(StringComparer.OrdinalIgnoreCase);
 readonly Dictionary<string,TaskCompletionSource<ReportRead201>> reportFlights234=new();
 async Task ReadReportGroup234(IEnumerable<ComputerRow> rows,Func<ComputerRow,Task> read,CancellationToken token=default,bool singleManual=false){
  var queue=new Queue<ComputerRow>(rows);
  var ticket=source242;
  async Task Worker(){
   while(ticket==source242&&!closing&&queue.TryDequeue(out var row)){
    token.ThrowIfCancellationRequested();
    if(singleManual){await read(row);return;}
    var pool=Capacity234.For("reports");
    await pool.WaitAsync(token);
    try{if(ticket==source242&&!token.IsCancellationRequested&&!closing)await read(row);}finally{pool.Release();}
   }
  }
  await Worker();
 }
 internal static string ReportCaption(CachedWsusReport? cache){
  if(cache?.Found!=true)return "Отчёт WSUS · нет отчёта клиента";
  var date=cache.Report.LastReportedUtc;
  var now=DateTimeOffset.UtcNow;
  if(!ReportPresentation35.HasReportTime(date,now))return "Отчёт WSUS · время последнего отчёта неизвестно";
  string title=ReportPresentation35.Tone(date,now,ReportPresentation35.FreshHours)=="Stale"
   ?"Устаревший отчёт WSUS":"Последний отчёт клиента в WSUS";
  return title+" · "+ReportPresentation35.Date(date);
 }
 void PaintReport(string host){
  var cache=reportCache.TryGetValue(host,out var saved)&&CacheMatches(saved)?saved:null;
  WsusServerOutput.ReportTone=cache?.LookupError53.Length>0?"Warning":cache?.Report.Severity("")??"Unknown";
  if(WsusServerOutput.ReportTone=="Success"&&!liveReports.Contains(host))WsusServerOutput.ReportTone="Stale";
  WsusServerOutput.Caption=ReportCaption(cache);
  bool hasFeedback=manualReportFeedback201.TryGetValue(host,out var feedback);
  WsusReportTitle.Visibility=hasFeedback?Visibility.Visible:Visibility.Collapsed;
  if(hasFeedback){
   WsusReportTitle.Text=feedback.Text;
   WsusReportTitle.TextWrapping=TextWrapping.Wrap;
   WsusReportTitle.Foreground=Theme.Tone(feedback.Tone);
  }
 }

 async void Wsus_Click(object sender,RoutedEventArgs args)=>await Guard(async()=>{
  var current=ComputerGrid.SelectedItem as ComputerRow;
  var marked=Selected();
  var targets=TargetConfirmation.DirectTargets(current,marked);
  if(targets==null){
   var dialog=new TargetConfirmation(this,current,marked,"Чтение отчётов с сервера WSUS.",serverRead:true);
   if(dialog.ShowDialog()!=true)return;
   targets=dialog.Result!;
  }
  if(targets.Count==0)throw new InvalidOperationException("Выберите компьютер или отметьте цели.");
  PromoteRecent(targets.Select(row=>row.Host),true);
  await ReadWsusReports201(targets);
 });

 async Task ReadWsusReports201(IReadOnlyList<ComputerRow> rows,Func<WsusSettings,string,Task<string>>? read=null){
  if(rows.Count==0)return;
  using var lane=PollingControl43.Manual56("reports");
  foreach(var row in rows)manualReportFeedback201[row.Host]=("Отчёт WSUS · ожидает чтения","Info");
  if(ComputerGrid.SelectedItem is ComputerRow selected)PaintReport(selected.Host);
  Notify(rows.Count==1?rows[0].Name+" · чтение отчёта WSUS":"Чтение отчётов WSUS · компьютеров: "+rows.Count);
  int succeeded=0;var ticket=source242;
  string last="";
  await ReadReportGroup234(rows,async row=>{
    manualReportFeedback201[row.Host]=(reportReading.ContainsKey(row.Host)?"Отчёт WSUS · чтение уже выполняется":"Читаем отчёт с сервера WSUS…","Info");
    if(IsCurrent(row))PaintReport(row.Host);
    var result=await FetchWsusReport(row,read,operatorRead201:true);
    if(ticket!=source242)return;
    if(result.Success)succeeded++;
    last=result.Text;
    manualReportFeedback201[row.Host]=(last,result.Success?"Info":"Warning");
    if(IsCurrent(row))PaintReport(row.Host);
   },singleManual:rows.Count==1);
   if(ticket!=source242)return;
   Notify(rows.Count==1?rows[0].Name+" · "+last:"Отчёты WSUS · прочитано: "+succeeded+" из "+rows.Count+" · не прочитано: "+(rows.Count-succeeded));

 }

 async Task<ReportRead201> FetchWsusReport(ComputerRow row,Func<WsusSettings,string,Task<string>>? reportOverride47=null,bool operatorRead201=false,bool scenarioRead215=false){
  using var manual=operatorRead201?PollingControl43.Manual56("report-"+TransportBudget41.Key(row.Target)):null;
  if(PollingControl43.BackgroundPaused56){
   const string paused="Чтение WSUS недоступно · опрос выключен";
   if(!operatorRead201)Notify(paused);
   return new(false,paused);
  }

  using var read43=PollingControl43.Read();
  int ticket=source242;string server=OverviewServer;
  var ssl=activeWsus.Ssl;
  var generation=PollingControl43.Token;
  var serverTarget=ConnectionStore.Capture(new TargetRecord{Host=activeWsus.Host.Trim()});
  var clientTarget=ConnectionStore.Capture(row.Target);
  var lookupName=ConnectionStore.WsusName(row.Host);
  string? BlockReason(){
   if(closing)return "Чтение WSUS отменено · консоль закрывается";
   if(PollingControl43.BackgroundPaused56||generation.IsCancellationRequested)return "Чтение WSUS отменено · опрос остановлен";
   if(ticket!=source242||server!=OverviewServer||ssl!=activeWsus.Ssl||!CurrentEndpoint(serverTarget))return "Чтение WSUS отменено · сервер или его подключение изменились";
   // Read WSUS even with direct access disabled, but never apply the reply to a changed profile.
   var currentProfile=ConnectionStore.Capture(new TargetRecord{Host=row.Host});
   bool currentClient=Identity40.EndpointKey(currentProfile)==Identity40.EndpointKey(clientTarget)&&CurrentIdentity(clientTarget)&&lookupName.Equals(ConnectionStore.WsusName(row.Host),StringComparison.OrdinalIgnoreCase)&&clientTarget.DirectoryId==row.Target.DirectoryId;
   return currentClient?null:"Чтение WSUS отменено · подключение или имя клиента изменилось";
  }
  var outcome=new ReportRead201(false,"Не удалось прочитать отчёт WSUS");
  var completion=new TaskCompletionSource<ReportRead201>(TaskCreationOptions.RunContinuationsAsynchronously);
  var flight=TransportBudget41.Key(serverTarget)+"|"+server+"|"+ssl+"|"+lookupName+"|"+clientTarget.DirectoryId+"|"+TransportBudget41.Key(clientTarget)+"|"+ticket;
  if(reportOverride47==null&&batchReads062.TryGetValue(row.Host,out var shared)&&shared.Key==flight){
   var joined=await shared.Result.Task;
   if(BlockReason() is {} blockedBatch)return new(false,blockedBatch);
   if(joined.Success||!operatorRead201)return joined;
  }
  if(reportFlights234.TryGetValue(flight,out var running)){
   var joined=await running.Task;
   if(BlockReason() is {} blockedJoin)return new(false,blockedJoin);
   if(operatorRead201&&!joined.Success&&joined.Text.StartsWith("Чтение WSUS отменено"))return await FetchWsusReport(row,reportOverride47,true,scenarioRead215);
   return joined;
  }
  reportFlights234.Add(flight,completion);
  reportReading[row.Host]=completion;
  try{
   if(BlockReason() is {} blocked)return outcome=new(false,blocked);
   var settings=ReadWsus();
   var raw=reportOverride47!=null?await reportOverride47(settings,lookupName):
    await ReportChannel062(settings,operatorRead201,generation,()=>remote.Wsus(settings.Host,settings.Port,settings.Ssl,lookupName));
   if(BlockReason() is {} outdated)return outcome=new(false,outdated);
   var report=JsonSerializer.Deserialize<WsusReport>(raw,Store.Options)??throw new InvalidOperationException("Сервер вернул пустой отчёт");
   var previous=reportCache.TryGetValue(row.Host,out var cached)&&CacheMatches(cached)&&cached.Found?cached.Report.LastReportedUtc:"";
   var context=ExecutionRow(row,true).Target.State;
   var started=CurrentReportWait61(row.Host) is {} pending?ReportWaitTarget54(row.Host,pending)?.State?.Started??"":context?.Started??"";
   if(context?.SchemaVersion>=28&&!context.UpdateOperationStarted&&!context.ReportRequested)started="";
   overviewErrors.Remove(row.Host);
   SaveReportCache(row.Host,report,settings.Host+":"+settings.Port,started,false);
   serverReports[row.Host]=report.Format(settings.Host+":"+settings.Port,started);
   reportSeverity[row.Host]=report.Severity(started);
   outcome=new(true,ReportReadSummary201(previous,report.LastReportedUtc));
   RefreshOutcomes();
   if(IsCurrent(row))ShowCurrent();
   completion.TrySetResult(outcome);
   if(!operatorRead201&&!scenarioRead215){
    await CheckOldReport(row,report);
    if(BlockReason()==null)await ExplainServerFailures(row,report);
   }
   return outcome;
  }catch(PollWait42 wait) when(scenarioRead215&&wait.Kind is "Busy" or "ManualBusy" or "Repairing" or "Cooldown"){
   return outcome=new(false,wait.Message,wait.Next);
  }catch(Exception ex){
   if(outcome.Success)throw;
   if(BlockReason() is {} cancelled)return outcome=new(false,cancelled);
   ApplyOverviewReply53(row,new(){Error="Сервер WSUS "+server+" · "+ex.Message},OverviewServer);
   PersistReportCache58();
   if(!serverReports.ContainsKey(row.Host))serverReports[row.Host]="Не удалось прочитать данные сервера WSUS: "+ex.Message;
   RefreshOutcomes();
   return outcome=new(false,"Не удалось прочитать отчёт WSUS · "+ShortConnectionError(ex.Message));
  }finally{
   completion.TrySetResult(outcome);
   reportFlights234.Remove(flight);
   if(ReferenceEquals(reportReading.GetValueOrDefault(row.Host),completion))reportReading.Remove(row.Host);
   if(IsCurrent(row))ShowCurrent();
  }
 }

 static string ReportReadSummary201(string previous,string current){
  if(!ReportPresentation35.HasReportTime(current,DateTimeOffset.UtcNow))return "Данные WSUS прочитаны · дата отчёта неизвестна";
  string headline="Отчёт WSUS прочитан";
  if(DateTimeOffset.TryParse(previous,out var before)&&DateTimeOffset.TryParse(current,out var after))
   headline=before==after?"Данные WSUS прочитаны · дата отчёта без изменений":"Получен новый отчёт клиента в WSUS";
  return headline+" · "+ReportPresentation35.Date(current);
 }
}
