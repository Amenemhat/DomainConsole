using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls.Primitives;
using DomainConsole.Shared;

namespace DomainConsole;

public partial class MainWindow {
 void VerifyQuickStatusFilters207(){
  Verify064();
  var now=DateTimeOffset.UtcNow;
  string Stamp(int seconds)=>now.AddSeconds(seconds).ToString("o");
  var waiting=new RemoteState{WaitPhase207=UpdateWaitPhase.Install,Updated=Stamp(-10)};
  if(ConfirmedWaitPhase207(waiting,null,now)!=UpdateWaitPhase.Install)
   throw new Exception("Confirmed installer wait was not classified");
  waiting.Updated=Stamp(-91);
  if(ConfirmedWaitPhase207(waiting,null,now)!=UpdateWaitPhase.None)
   throw new Exception("An expired installer wait remained active");
  waiting=new(){Stage="Ожидание установщика Windows Update",Updated=Stamp(-10)};
  if(ConfirmedWaitPhase207(waiting,null,now)!=UpdateWaitPhase.None)
   throw new Exception("The generic installer wait was treated as a downloaded package");
  var bits=new LiveUpdateActivity{CollectedUtc=Stamp(-10),Downloads=new(){new(){SystemOwned=true,State="Queued"}}};
  if(ConfirmedWaitPhase207(null,bits,now)!=UpdateWaitPhase.Download)
   throw new Exception("A confirmed queued BITS download was omitted");
  bits.Downloads.Add(new(){SystemOwned=true,State="Transferring"});
  if(ConfirmedWaitPhase207(null,bits,now)!=UpdateWaitPhase.None)
   throw new Exception("An active transfer was treated as a queue");
  bits.Downloads.RemoveAt(1);
  if(ConfirmedWaitPhase207(new(){Stage="Скачивание · fixture"},bits,now)!=UpdateWaitPhase.None)
   throw new Exception("An active agent download was treated as a queue");
  bits.CollectedUtc=Stamp(-91);
  if(ConfirmedWaitPhase207(null,bits,now)!=UpdateWaitPhase.None)
   throw new Exception("An expired Background Transfer sample was counted");

  string savedSearch=SearchBox.Text,savedScope=statusScope;
  var savedFilter=statusFilter.ToArray();
  var savedSelection=ComputerGrid.SelectedItem;
  bool treeExpanded=TreeGroup.IsExpanded;
  var theme=Theme.Current;
  var west="OU=West,DC=filter207,DC=invalid";
  var rows=Enumerable.Range(0,450).Select(i=>new ComputerRow(new TargetRecord{
   Name=$"quick-filter-207-{i:000}",Host=$"quick-filter-207-{i:000}.invalid",
   OU=i<225?west:"OU=East,DC=filter207,DC=invalid"
  })).ToArray();
  try{
   statusFilter.Clear();
   statusScope="";
   SearchBox.Text="quick-filter-207";
   foreach(var row in rows)Computers.Add(row);
   TreeGroup.IsExpanded=true;
   Tree();
   rows[6].Selected=true;
   ComputerGrid.SelectedItem=rows[0];
   void Tags(int index,params string[] tags)=>statusTags207[rows[index].Host]=tags.ToHashSet(StringComparer.OrdinalIgnoreCase);
   Tags(0,Errors207,Warnings207);Tags(1,Warnings207);Tags(2,"Reboot");
   Tags(3,DownloadWait207);Tags(4,InstallWait207);Tags(225,Errors207);Tags(5,"Unreachable");Tags(6,"Access");
   RefreshNavigationFilter207();
   if(scopedHosts207.Count!=450||statusCounts207.GetValueOrDefault(Errors207)!=2||
      statusCounts207.GetValueOrDefault(Warnings207)!=2||StatusIcons207.Children.Count!=7)
    throw new Exception("The dashboard did not count each scoped status once across 450 rows");
   statusScope=west;
   RefreshNavigationFilter207();
   if(scopedHosts207.Count!=225||QuickStatus207.Any(item=>statusCounts207.GetValueOrDefault(item.Key)!=(item.Key==Warnings207?2:1)))
    throw new Exception("A status badge counted rows outside the scoped OU");
   int jobs=History.Count,queued=queue.Count;
   long count064=System.Threading.Interlocked.Read(ref PowerShellBridge.Requests064);
   var clock=Stopwatch.StartNew();
   void Click(string key){
    var button=statusButtons207[key].Button;
    button.IsChecked=button.IsChecked!=true;
    button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
   }
   Click("Unreachable");Click("Access");
   if(!visibleStatusHosts207.SetEquals(new[]{rows[5].Host,rows[6].Host})||History.Count!=jobs||queue.Count!=queued)
    throw new Exception("Unavailable / access filters started work or lost a client");
   Click("Unreachable");Click("Access");
   Click(Errors207);
   Click(Warnings207);
   clock.Stop();
   if(visibleStatusHosts207.Count!=2||VisibleTreeRows().Count!=2||ScopedStatusRows().Count!=2||
      statusCounts207.GetValueOrDefault(InstallWait207)!=1||!rows[6].Selected||
      !ReferenceEquals(ComputerGrid.SelectedItem,rows[0])||History.Count!=jobs||queue.Count!=queued)
    throw new Exception("Quick filters duplicated a row, recalculated its tags, or affected the selection or job queue");
   Click(Errors207);Click(Warnings207);
   Click(DownloadWait207);Click(InstallWait207);
   if(VisibleTreeRows().Count!=2||!visibleStatusHosts207.SetEquals(new[]{rows[3].Host,rows[4].Host}))
    throw new Exception("Queued downloads and installs did not filter the tree");
   StatusFilterClear207.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
   if(statusFilter.Count!=0||visibleStatusHosts207.Count!=225||SearchBox.Text!="quick-filter-207"||statusScope!=west||!rows[6].Selected)
    throw new Exception("Clearing the status filter changed the search, scope, or selection");
   Click(Errors207);
   foreach(int color in new[]{0,1,2}){
    Theme.Apply(color,false);
    foreach(var size in new[]{(1000d,640d),(1920d,1080d)})
     CaptureContent38("status-filters207-"+color+"-"+size.Item1,size.Item1,size.Item2);
   }
   var tab064=MainTabs.SelectedItem;
   try{
    foreach(var tab in new[]{CommandsTab,WsusTab,HistoryTab,WsusTab}){
     MainTabs.SelectedItem=tab;
     foreach(int i in new[]{0,5,6,2,225}){
      ComputerGrid.SelectedItem=rows[i];
      _=LinkHint(rows[i]);RefreshRecent();UpdateWsusStage();
     }
    }
   }finally{MainTabs.SelectedItem=tab064;ComputerGrid.SelectedItem=rows[0];}
   VerifyReports065(rows);
   if(System.Threading.Interlocked.Read(ref PowerShellBridge.Requests064)!=count064||History.Count!=jobs||queue.Count!=queued)
    throw new Exception("UI navigation started transport or work");
   File.WriteAllText(Path.Combine(Path.GetTempPath(),"ui-status-filters207.txt"),
    $"PASS 450 hosts; scope, seven counters, union, selection, clear and WUA evidence. Zero transport requests while filtering and navigating. Four filter clicks: {clock.Elapsed.TotalMilliseconds:F1} ms.");
  }finally{
   statusFilter.Clear();statusFilter.UnionWith(savedFilter);
   statusScope=savedScope;SearchBox.Text=savedSearch;
   foreach(var row in rows)Computers.Remove(row);
   TreeGroup.IsExpanded=treeExpanded;ComputerGrid.SelectedItem=savedSelection;
   Theme.Apply(theme,false);
   Tree();RefreshRecent();
  }
 }
}
