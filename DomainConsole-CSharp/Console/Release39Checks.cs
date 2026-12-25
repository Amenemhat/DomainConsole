using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Threading;
using DomainConsole.Shared;
namespace DomainConsole;
public partial class MainWindow {
 bool fixture236;
 async Task Measure236(List<ComputerRow> sample){
  var previous=ComputerGrid.SelectedItem;var paused=TransportBudget41.Paused;
  var timerInterval=timer.Interval;var rebootInterval=rebootTimer.Interval;
  bool enabled=rebootTimer.IsEnabled;
  var path=Path.Combine(Path.GetTempPath(),"ui-release39-performance.txt");
  try{
   fixture236=true;
   timer.Interval=TimeSpan.FromMilliseconds(225);rebootTimer.Interval=TimeSpan.FromMilliseconds(160);
   foreach(bool stop in new[]{false,true}){
    if(stop)PollingControl43.Pause();else PollingControl43.Resume();
    timer.Start();rebootTimer.Start();
    var paints=refreshCount236;var writes=writeCount236;
    var input=new List<double>();var selection=new List<double>();
    var slow=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    for(int i=0;i<12;i++){
     for(int k=0;k<10;k++){RefreshActivity();RefreshOutcomes();RefreshAttentionButton();}
     var index=i;
     await Task.Run(async()=>{
      await Task.Delay(45).ConfigureAwait(false);
      var elapsed=Stopwatch.StartNew();
      await Dispatcher.InvokeAsync(()=>{
       input.Add(elapsed.Elapsed.TotalMilliseconds);elapsed.Restart();
       ComputerGrid.SelectedItem=sample[index];
       selection.Add(elapsed.Elapsed.TotalMilliseconds);
      },DispatcherPriority.Input);
     });
    }
    slow.SetResult();await slow.Task;
    await Dispatcher.Yield(DispatcherPriority.Background);
    File.AppendAllText(path,$"Timer stress (mock I/O), polling={!stop}, refreshes={refreshCount236-paints}, writes={writeCount236-writes}, input p95/max ms={input.Order().ElementAt(10):F2}/{input.Max():F2}, selection p95/max ms={selection.Order().ElementAt(10):F2}/{selection.Max():F2}\n");
    if(refreshCount236==paints||refreshCount236-paints>=120||Math.Max(input.Max(),selection.Max())>3000)throw new Exception("Dispatcher response or coalescing failed under load");
   }
  }finally{
   timer.Stop();rebootTimer.Stop();paint236.Stop();timer.Interval=timerInterval;rebootTimer.Interval=rebootInterval;
   rows236=activity236=attention236=false;fixture236=false;
   if(paused)PollingControl43.Pause();else PollingControl43.Resume();
   ComputerGrid.SelectedItem=previous;if(enabled)rebootTimer.Start();
  }
 }
 void VerifyRelease39(){
  var tab=MainTabs.SelectedItem;var row=Current();int palette=Theme.Current;double width=Width,height=Height;var added=new List<ComputerRow>();var jobs=new List<RemoteJob>();bool running=timer.IsEnabled;timer.Stop();var originalMemory=memoryEvents32.GetValueOrDefault(row.Host);var oldUser=users37.GetValueOrDefault(row.Host);var oldConnection=clientConnections.GetValueOrDefault(row.Host);var oldReport=reportCache.GetValueOrDefault(row.Host);bool oldLive=liveReports.Contains(row.Host);bool oldLink61=liveConnections.Contains(row.Host);var oldBackground=backgroundUpdates.GetValueOrDefault(row.Host);
  try{
   var now=DateTimeOffset.UtcNow;users37[row.Host]=new(){Name="Анна Иванова",SeenUtc=now.ToString("o"),ReceivedUtc=now.ToString("o"),Current=true};clientConnections[row.Host]=new(){LastSuccess=now,LastAttempt=now};reportCache[row.Host]=new(){Found=true,Server=OverviewServer,ReceivedUtc=now.ToString("o"),Report=new(){NeededCount=2,RequiredComplete=true,LastReportedUtc=now.ToString("o"),LastSyncUtc=now.ToString("o"),LastSyncResult="Succeeded"}};liveReports.Add(row.Host);
   var operation=new RemoteJob{OutputChannel="WSUS",Targets=new(){new(){Host=row.Host,Name=row.Name,OS=row.OS,Status="Running",State=new(){Status="Running",Stage="Установка · Накопительное обновление Windows для систем на базе процессоров x64 (KB1234567)",Updated=now.ToString("o"),Started=now.AddMinutes(-3).ToString("o"),StageStarted=now.AddMinutes(-2).ToString("o"),Progress=63,UpdateTotal38=2,UpdateIndex38=2,InstalledCount38=1}}}};History.Insert(0,operation);jobs.Add(operation);confirmedJobs.Add(operation.Id+row.Host);liveConnections.Add(row.Host);historyViewId="";
   memoryEvents32[row.Host]=new(){new(){Kind="Info",Text="Установка обновления · 63%"},new(){Kind="Success",Text="Загрузка завершена"},new(){Kind="Warning",Text="Ожидается проверка отчётности",Details="Полный текст события переносится по ширине, не требует раскрытия и доступен для копирования."}};
   backgroundUpdates[row.Host]=new(){CollectedUtc=now.ToString("o"),Downloads=new(){new(){State="Queued"}}};EventHistoryGroup32.IsExpanded=true;
   foreach(int theme in new[]{0,1,2}){
    Theme.Apply(theme,false);foreach(var size in new[]{(1480d,940d),(1000d,640d)}){Width=size.Item1;Height=size.Item2;
     foreach(var mode in new[]{WsusTab,CommandsTab,HistoryTab,SettingsTab}){MainTabs.SelectedItem=mode;ShowCurrent();RefreshMode39();UpdateLayout();Dispatcher.Invoke(()=>{},DispatcherPriority.ContextIdle);UpdateLayout();
      bool wsus=mode==WsusTab;if(OperationCard38.IsVisible!=wsus||EventHistoryGroup32.IsVisible!=wsus||WsusActions39.IsVisible!=wsus||RunEditorButton.IsVisible!=(mode==CommandsTab)||HistoryActions39.IsVisible!=(mode==HistoryTab))throw new Exception("Mode surfaces/actions leaked: "+mode.Name);
      if(mode!=WsusTab&&MainTabs.TranslatePoint(new Point(),this).Y>CompactHeader32.TranslatePoint(new Point(0,CompactHeader32.ActualHeight),this).Y+12)throw new Exception("Workspace starts below obsolete WSUS panels");
      if(mode==CommandsTab){if(Editor.ActualHeight<70||OutputBox.ActualHeight<200)throw new Exception("Commands lost full workspace");if(Visual33<Expander>(CommandTools38).Any())throw new Exception("Command actions still collapsed");}
      var buttons=Visual33<Button>(mode==WsusTab?WsusActions39:mode==HistoryTab?HistoryActions39:CommandTools38).Where(b=>b.IsVisible&&ActionIcon38.GetKind(b).Length>0).ToList();double? glyphX=null,textX=null;
      foreach(var button in buttons){var grid=Visual33<Grid>(button).FirstOrDefault(g=>g.ColumnDefinitions.Count==2);if(grid==null)throw new Exception("Action template missing");var label=grid.Children.OfType<TextBlock>().Single();var glyph=grid.Children.OfType<ContentControl>().Single();double gx=glyph.TranslatePoint(new Point(),this).X,tx=label.TranslatePoint(new Point(),this).X;if(glyphX.HasValue&&(Math.Abs(gx-glyphX.Value)>1||Math.Abs(tx-textX!.Value)>1))throw new Exception("Action icons/text columns differ");if(label.FontWeight!=FontWeights.SemiBold||label.TextAlignment!=TextAlignment.Left)throw new Exception("Action label not bold/left");glyphX=gx;textX=tx;}
      CaptureContent38("release39-"+theme+"-"+mode.Name+"-"+(size.Item1>1000?"wide":"compact"),size.Item1,size.Item2);
     }
    }
   }
   MainTabs.SelectedItem=WsusTab;Theme.Apply(0,false);RefreshUser37(row);var runs=HeaderUser37.Inlines.OfType<Run>().ToList();if(runs.Count!=2||runs[0].FontWeight!=FontWeights.Bold||runs[1].FontWeight!=FontWeights.Normal||runs[1].Text.Contains('+'))throw new Exception("User name/time typography wrong");if(!HeaderTimes31.Text.Contains("< 1 мин"))throw new Exception("Compact response age missing");
   if(Theme.Brush("Accent").ToString()!="#FF0176E5"||Theme.Brush("ProgressFill38").ToString()!="#FF01B254")throw new Exception("Sampled palette changed");
   var device39=new ComputerRow(new(){OS="Windows Server"});device39.SetConnection("Connected","fresh");var colors39=new HashSet<string>();foreach(var outcome in new[]{"Unknown","Success","Warning","Error","Stale"}){device39.SetOutcome(outcome,outcome);colors39.Add(device39.DeviceBrush39.ToString());}if(colors39.Count!=4)throw new Exception("Device status palette: unknown and stale must share neutral gray");
   device39.SetConnection("Unreachable","offline");
   foreach(var outcome in new[]{"Unknown","Success","Warning","Error","Stale","Reboot","Needed"}){
    device39.SetOutcome(outcome,outcome);
    if(device39.DeviceBrush39.ToString()!=Theme.Brush("TextMuted").ToString()||device39.ResultVisibility064!=System.Windows.Visibility.Collapsed)
     throw new Exception("Stale result painted offline · "+outcome);
   }
   var disabled=new ComputerRow(new(){OS="Windows Server",AdDisabled=true});if(StatusGlyph.Shape(disabled.DeviceKind38)==StatusGlyph.Shape("Unreachable")||!disabled.DeviceKind38.Contains("Server"))throw new Exception("Disabled AD and connection icons confused");
   var pending=new RemoteState{Status="RebootObserved",Ended=now.AddMinutes(-10).ToString("o")};ReconcileRebootState(pending,new(){Required=false,CollectedUtc=now.ToString("o"),BootUtc=now.AddMinutes(-5).ToString("o")});if(pending.Status!="VerifiedAfterReboot")throw new Exception("Fresh proof did not resolve unknown flags");
   operation.Targets[0].Status="RebootObserved";operation.Targets[0].State!.Status="RebootObserved";UpdateWsusStage();if(OperationGlyph38.Kind=="Success"||!CurrentStage.Text.StartsWith("К установке:"))throw new Exception("Needed updates or unknown post-boot flags hidden by success");CaptureContent38("release39-reboot-partial",1480,940);operation.Targets[0].Status="Running";
   // A failed append is retried before the next append, not hidden by its success.
   const string retryHost39="write-retry39.fixture.invalid";string retryFolder39=EventFolder31(retryHost39);if(Directory.Exists(retryFolder39))Directory.Delete(retryFolder39,true);Directory.CreateDirectory(Path.GetDirectoryName(retryFolder39)!);File.WriteAllText(retryFolder39,"blocks directory creation");
   try{Event31(retryHost39,"write","1","Первая запись");AwaitUi39(eventWrites39[retryHost39]);if(!eventWriteErrors32.ContainsKey(retryHost39))throw new Exception("Write failure was hidden");File.Delete(retryFolder39);Event31(retryHost39,"write","2","Вторая запись");AwaitUi39(eventWrites39[retryHost39]);var saved39=ReadEvents31(retryHost39,10);if(saved39.Count!=2||eventWriteErrors32.ContainsKey(retryHost39)||pendingEvents32[retryHost39].Count!=0)throw new Exception("Deferred event was not persisted by next write");}finally{if(File.Exists(retryFolder39))File.Delete(retryFolder39);if(Directory.Exists(retryFolder39))Directory.Delete(retryFolder39,true);foreach(var key in eventSignatures31.Keys.Where(k=>k.StartsWith(retryHost39.ToUpperInvariant()+"|")).ToList())eventSignatures31.Remove(key);memoryEvents32.Remove(retryHost39);recentEvents31.Remove(retryHost39);pendingEvents32.Remove(retryHost39);}
   // Representative load: 400 additional devices, 1000 jobs × 8 targets, 10000 persisted events.
   for(int i=0;i<400;i++){var item=new ComputerRow(new(){Host="perf-"+i+".invalid",Name="PERF-"+i,OS="Windows test"});Computers.Add(item);added.Add(item);}
   for(int i=0;i<1000;i++){var j=new RemoteJob{OutputChannel=i%2==0?"WSUS":"Commands"};for(int k=0;k<8;k++)j.Targets.Add(new(){Host=added[(i+k)%400].Host,Status="Completed",State=new(){Status="Completed",Ended=now.ToString("o")}});History.Add(j);jobs.Add(j);}
   Tree();void ExpandTree39(ItemsControl parent){foreach(TreeViewItem item in parent.Items){item.IsExpanded=true;ExpandTree39(item);}}ExpandTree39(OuTree);UpdateLayout();diskEvents39[row.Host]=Enumerable.Range(0,10000).Select(i=>new ClientEvent31{At=now.AddSeconds(-i).ToString("o"),Text="Событие "+(i%40),Details="Справочная запись",Operation36="test"}).ToList();diskReadAt39[row.Host]=now;groupedEvents39.Remove(row.Host);
   RefreshOutcomes();RefreshEventHistory32(row.Host);var grouped=AllEvents32(row.Host);long reads=eventDiskReads39;int notifications=0;System.ComponentModel.PropertyChangedEventHandler handler=(s,e)=>notifications++;foreach(var item in added)item.PropertyChanged+=handler;
   var timings=new List<double>();for(int i=0;i<5;i++){RefreshOutcomes();timings.Add(lastRefreshMs39);RefreshEventHistory32(row.Host);}foreach(var item in added)item.PropertyChanged-=handler;
   if(notifications>100)throw new Exception("Unchanged rows still broadcast properties: "+notifications);if(eventDiskReads39!=reads||!ReferenceEquals(grouped,AllEvents32(row.Host)))throw new Exception("Repeated refresh re-read/re-grouped history");
   bool dispatched=false;Dispatcher.BeginInvoke(DispatcherPriority.Input,new Action(()=>dispatched=true));Dispatcher.Invoke(()=>{},DispatcherPriority.ContextIdle);if(!dispatched)throw new Exception("Input dispatcher starved");
   long retainedBefore52=GC.GetTotalMemory(true);var sustained52=Stopwatch.StartNew();
   for(int iteration52=0;iteration52<100;iteration52++){RefreshOutcomes();RefreshEventHistory32(row.Host);Dispatcher.Invoke(()=>{},DispatcherPriority.ContextIdle);}
   sustained52.Stop();long retainedDelta52=GC.GetTotalMemory(true)-retainedBefore52;
   if(retainedDelta52>16*1024*1024)throw new Exception("Unchanged refresh retained more than 16 MiB over 100 cycles: "+retainedDelta52);
   File.WriteAllText(Path.Combine(Path.GetTempPath(),"ui-memory52.txt"),"100 refresh cycles; elapsed ms="+sustained52.ElapsedMilliseconds+"; retained managed bytes delta="+retainedDelta52+"; test ceiling=16777216; no retained unbounded growth observed");
   File.WriteAllText(Path.Combine(Path.GetTempPath(),"ui-release39-performance.txt"),"Computers="+Computers.Count+"; jobs="+History.Count+"; persisted events=10000\nRefreshOutcomes ms: "+string.Join(", ",timings.Select(x=>x.ToString("F2",System.Globalization.CultureInfo.InvariantCulture)))+"\nUnchanged row property notifications="+notifications+"\nDisk reads during repeated refresh="+(eventDiskReads39-reads)+"\nGrouping cache reused=True\nInput dispatcher serviced=True\n");
   AwaitUi39(Measure236(added));
  }finally{foreach(var j in jobs){History.Remove(j);foreach(var t in j.Targets)confirmedJobs.Remove(j.Id+t.Host);}if(!oldLink61)liveConnections.Remove(row.Host);foreach(var item in added)Computers.Remove(item);Tree();if(originalMemory==null)memoryEvents32.Remove(row.Host);else memoryEvents32[row.Host]=originalMemory;diskEvents39.Remove(row.Host);diskReadAt39.Remove(row.Host);groupedEvents39.Remove(row.Host);if(oldUser==null)users37.Remove(row.Host);else users37[row.Host]=oldUser;if(oldConnection==null)clientConnections.Remove(row.Host);else clientConnections[row.Host]=oldConnection;if(oldReport==null)reportCache.Remove(row.Host);else reportCache[row.Host]=oldReport;if(!oldLive)liveReports.Remove(row.Host);if(oldBackground==null)backgroundUpdates.Remove(row.Host);else backgroundUpdates[row.Host]=oldBackground;Theme.Apply(palette,false);Width=width;Height=height;MainTabs.SelectedItem=tab;RefreshOutcomes();ShowCurrent();if(running)timer.Start();}
 }
}
