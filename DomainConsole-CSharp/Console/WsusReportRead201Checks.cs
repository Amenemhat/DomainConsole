using System.Text.Json;
using System.Windows;

namespace DomainConsole;

public partial class MainWindow {
 async Task VerifyWsusReportRead201(){
  var originalSelection=ComputerGrid.SelectedItem;
  var originalTab=MainTabs.SelectedItem;
  var originalWsus=activeWsus;
  string originalHostInput=WsusHost.Text;
  var paused=TransportBudget41.Paused;
  var first=new ComputerRow(new(){Host="report-201-first.fixture.invalid",Name="First"});
  var second=new ComputerRow(new(){Host="report-201-second.fixture.invalid",Name="Second"});
  try{
   PollingControl43.Resume();
   activeWsus=new(){Host="report-201.fixture.invalid",Port=8530,Ssl=false};
   WsusHost.Text="unsaved-report-201.fixture.invalid";
   Computers.Add(first);Computers.Add(second);
   ComputerGrid.SelectedItem=first;
   MainTabs.SelectedItem=WsusTab;
   var report=new WsusReport{LastReportedUtc=DateTimeOffset.UtcNow.AddDays(-40).ToString("o"),LastSyncResult="Succeeded",NeededCount=0,RequiredComplete=true};
   var firstRead=new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
   var reading=ReadWsusReports201(new[]{first},(settings,_)=>{
    if(settings.Host!=activeWsus.Host)throw new Exception("Unsaved server used for WSUS report read");
    return firstRead.Task;
   });
   if(WsusReportTitle.Visibility!=Visibility.Visible||!WsusReportTitle.Text.Contains("Читаем отчёт")||reading.IsCompleted)
    throw new Exception("Manual WSUS read does not show progress before the server replies");
   firstRead.SetResult(JsonSerializer.Serialize(report));
   await reading;
   var count=LogViewer.Sections(WsusServerOutput.Text)[0].Body.Split('\n')[0];
   if(!WsusServerOutput.Caption.StartsWith("Устаревший отчёт WSUS")||WsusServerOutput.ReportTone!="Stale"||
      !count.Contains("по прежнему отчёту: 0")||LogViewer.LineTone(count)!="Stale"||!WsusReportTitle.Text.Contains("прочитан"))
    throw new Exception("The old WSUS count is presented as current or completion is hidden");

   var repeated=new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
   var ongoing=FetchWsusReport(first,(_,_)=>repeated.Task,operatorRead201:true);
   if(!CanCheckScenarioNow223(first))throw new Exception("A running server read disabled the ordinary check on the scenario card");
   var joined=ReadWsusReports201(new[]{first},(_,_)=>throw new Exception("Manual WSUS read duplicated an in-flight request"));
   if(!WsusReportTitle.Text.Contains("уже выполняется")||joined.IsCompleted)
    throw new Exception("Manual request did not join the in-flight WSUS read");
   repeated.SetResult(JsonSerializer.Serialize(report));
   await ongoing;
   await joined;
   if(!WsusReportTitle.Text.Contains("дата отчёта без изменений"))
    throw new Exception("Reading an unchanged report has no explicit result");

   report.LastReportedUtc=DateTimeOffset.UtcNow.AddSeconds(-5).ToString("o");
   await ReadWsusReports201(new[]{first,second},(_,name)=>name==ConnectionStore.WsusName(first.Host)
    ?Task.FromResult(JsonSerializer.Serialize(report))
    :Task.FromException<string>(new InvalidOperationException("WSUS unavailable fixture")));
   if(WsusServerOutput.ReportTone!="Success"||reportCache[first.Host].Report.LastReportedUtc!=report.LastReportedUtc||
      !manualReportFeedback201[second.Host].Text.Contains("WSUS unavailable fixture")||ToastText.Text!="Отчёты WSUS · прочитано: 1 из 2 · не прочитано: 1")
    throw new Exception("Batch results do not distinguish fresh confirmation from a failed read");

   var busy=new PollWait42("Busy","Фоновое подключение уже выполняется",10);
   var deferred=await FetchWsusReport(first,(_,_)=>Task.FromException<string>(busy),scenarioRead215:true);
   if(deferred.Success||deferred.DeferredUntil!=busy.Next||reportCache[first.Host].LookupError53.Length!=0)
    throw new Exception("A busy report transport changed a valid report into an error");

   await ReadWsusReports201(new[]{first},(_,_)=>Task.FromException<string>(new InvalidOperationException("WSUS access denied fixture")));
   if(WsusServerOutput.ReportTone!="Warning"||!WsusReportTitle.Text.Contains("WSUS access denied fixture")||
      reportCache[first.Host].Report.LastReportedUtc!=report.LastReportedUtc)
    throw new Exception("A failed read hides the cause or replaces the prior report");

   PollingControl43.Pause();
   bool readWhilePaused=false;
   await ReadWsusReports201(new[]{first},(_,_)=>{readWhilePaused=true;return Task.FromResult(JsonSerializer.Serialize(report));});
   if(!readWhilePaused||!TransportBudget41.Paused||!WsusReportTitle.Text.Contains("прочитан"))throw new Exception("Explicit read must work without resuming automation");
  }finally{
   if(paused)PollingControl43.Pause();else PollingControl43.Resume();
   activeWsus=originalWsus;
   WsusHost.Text=originalHostInput;
   foreach(var row in new[]{first,second}){
    Computers.Remove(row);reportCache.Remove(row.Host);serverReports.Remove(row.Host);
    overviewErrors.Remove(row.Host);liveReports.Remove(row.Host);reportSeverity.Remove(row.Host);
   }
   manualReportFeedback201.Clear();
   PersistReportCache58();
   ComputerGrid.SelectedItem=originalSelection;
   MainTabs.SelectedItem=originalTab;
   ShowCurrent();
  }
 }
}
