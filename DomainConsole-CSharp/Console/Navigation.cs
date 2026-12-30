using System.Windows.Input;
using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using DomainConsole.Shared;
namespace DomainConsole;
public sealed class CachedWsusReport {public string Job061 {get;set;}="";public string Comparison061 {get;set;}="";public bool Ssl242 {get;set;} public string LookupError53 {get;set;}="";public string LookupUtc53 {get;set;}="";public bool LookupMissing53 {get;set;}public string Host41 {get;set;}="";public string Endpoint41 {get;set;}="";public WsusReport Report {get;set;}=new();public bool Found {get;set;}=true;public string Server {get;set;}="";public string ReceivedUtc {get;set;}="";public string Started {get;set;}="";}
public partial class MainWindow {
 public ObservableCollection<ComputerRow> RecentComputers {get;}=new();
 readonly List<string> recentHosts=Store.Read("recent-computers.json",new List<string>());
 readonly Dictionary<string,CachedWsusReport> reportCache=new(Store.Read("wsus-report-cache.json",new Dictionary<string,CachedWsusReport>()),StringComparer.OrdinalIgnoreCase);
 readonly HashSet<string> liveReports=new(StringComparer.OrdinalIgnoreCase);
 readonly HashSet<string> confirmedJobs=new(StringComparer.OrdinalIgnoreCase);
 bool updatingRecent;int recentLimit=Store.Read("recent-limit.json",20);
 void RestoreNavigation(){recentLimit=Math.Clamp(recentLimit,5,200);RecentLimitBox.Text=recentLimit.ToString();limit=Math.Max(0,Store.Read("parallel-limit.json",0));LimitBox.Text=limit.ToString();RecentGroup.IsExpanded=viewState.RecentExpanded;TreeGroup.IsExpanded=viewState.TreeExpanded;ApplyNavigationLayout();foreach(var entry in reportCache){if(entry.Value.LookupError53.Length>0)overviewErrors[entry.Key]=entry.Value.LookupError53;serverReports[entry.Key]=CachedReportText(entry.Value);reportSeverity[entry.Key]=entry.Value.Report.Severity(entry.Value.Started);}if(recentHosts.Count==0)foreach(var host in History.SelectMany(j=>j.Targets.Select(t=>t.Host)).Distinct(StringComparer.OrdinalIgnoreCase).Take(recentLimit))recentHosts.Add(host);}
 static string CachedReportText(CachedWsusReport cached)=>!cached.Found?
  "Сохранённые данные WSUS: компьютер не найден. Получены: "+LocalDateConverter.Format(cached.ReceivedUtc)+". Доступность клиента не проверялась.":
  ReportLookupWarning61(cached.Report.Format(cached.Server,cached.Started),cached)+
  (cached.LookupError53.Length==0?"\n\n## Актуальность снимка\nСохранённые данные. Текущее состояние после получения снимка не проверялось.":"");
 static string ReportLookupWarning61(string text,CachedWsusReport cached){
  if(cached.LookupError53.Length==0)return text;
  const string heading="## Требуется клиенту\n";
  string warning="Не удалось обновить данные WSUS: "+cached.LookupError53+" · "+Display36.Date(cached.LookupUtc53)+". Показаны сохранённые данные.\n";
  return text.StartsWith(heading,StringComparison.Ordinal)?heading+warning+text[heading.Length..]:warning+text;
 }
 void RememberComputer(string host)=>PromoteRecent(new[]{host},false);
 void PromoteRecent(IEnumerable<string> requested,bool reveal){
  var order=requested.Distinct(StringComparer.OrdinalIgnoreCase).ToList();if(order.Count==0)return;
  var moved=order.ToHashSet(StringComparer.OrdinalIgnoreCase);
  recentHosts.RemoveAll(moved.Contains);recentHosts.InsertRange(0,order);
  if(recentHosts.Count>200)recentHosts.RemoveRange(200,recentHosts.Count-200);
  Store.Write("recent-computers.json",recentHosts);RefreshRecent();
  if(reveal&&RecentComputers.FirstOrDefault(r=>moved.Contains(r.Host)) is { } first){RecentGroup.IsExpanded=true;RecentList.ScrollIntoView(first);}
 }
 HashSet<string> recentActive207=new(StringComparer.OrdinalIgnoreCase);
 void RefreshRecent(bool navigationOnly=false){
 if(RecentList==null||updatingRecent)return;
 var active=navigationOnly?recentActive207:ActiveRecent61();
 if(!navigationOnly){
  recentActive207=active;
  int activeCount=active.Count;
  foreach(var branch in branches.Values)branch.Refresh(active);
  RecentGroup.Header="Последние в работе"+(activeCount>0?" · активно: "+activeCount:"");
  TreeLabel32.Text="Дерево AD"+(activeCount>0?" · активно: "+activeCount:"");
 }
 updatingRecent=true;
 try{var extra=new HashSet<string>(workHosts,StringComparer.OrdinalIgnoreCase);extra.UnionWith(active);
 var ordinary=recentHosts.Where(h=>!extra.Contains(h)).Take(recentLimit).ToHashSet(StringComparer.OrdinalIgnoreCase);
 var hosts=recentHosts.Where(h=>extra.Contains(h)||ordinary.Contains(h)).Concat(workHosts).Concat(active.OrderBy(h=>h,StringComparer.OrdinalIgnoreCase)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();var wanted=new List<ComputerRow>();foreach(var host in hosts){var row=Computers.FirstOrDefault(r=>r.Host.Equals(host,StringComparison.OrdinalIgnoreCase));if(row==null&&!navigationOnly){var identity=History.SelectMany(j=>j.Targets).FirstOrDefault(t=>t.Host.Equals(host,StringComparison.OrdinalIgnoreCase));if(identity!=null){row=WithHistory(identity);Computers.Add(row);}}if(row!=null){row.SetRecentReason61((workHosts.Contains(host,StringComparer.OrdinalIgnoreCase)?"Закреплён вручную":"")+(active.Contains(host)?(workHosts.Contains(host,StringComparer.OrdinalIgnoreCase)?" · ":"")+"Активная операция":""));if(MatchesNavigation(row))wanted.Add(row);}}int Group064(ComputerRow row){
  if(active.Contains(row.Host))return 0;
  if(row.Target.AdDisabled||row.Hold064||row.IdentityConflict58)return 1;
  if(row.NavigationKind065=="Reboot")return 2;
  return row.NavigationKind065 is "Success" or "WsusHealthy"?3:1;
 }
 wanted=wanted.OrderBy(Group064).ToList();
 var ready064=wanted.FirstOrDefault(r=>Group064(r)==3);
 var reboot064=wanted.FirstOrDefault(r=>Group064(r)==2);
 foreach(var row in wanted){row.MarkReadyDivider(row==ready064);row.MarkRestart064(row==reboot064);}
 if(!RecentComputers.SequenceEqual(wanted)){var scroll47=Visual33<ScrollViewer>(RecentList).FirstOrDefault();scroll47?.UpdateLayout();double offset47=scroll47?.VerticalOffset??0;var anchor47=offset47>0?RecentComputers.ElementAtOrDefault((int)offset47):null;for(int i=RecentComputers.Count-1;i>=0;i--)if(!wanted.Contains(RecentComputers[i]))RecentComputers.RemoveAt(i);for(int i=0;i<wanted.Count;i++){int existing=RecentComputers.IndexOf(wanted[i]);if(existing<0)RecentComputers.Insert(i,wanted[i]);else if(existing!=i)RecentComputers.Move(existing,i);}if(anchor47!=null&&RecentComputers.Contains(anchor47)){scroll47?.ScrollToVerticalOffset(RecentComputers.IndexOf(anchor47)+offset47-Math.Floor(offset47));scroll47?.UpdateLayout();}}if(ComputerGrid.SelectedItem is ComputerRow selected)RecentList.SelectedItem=RecentComputers.FirstOrDefault(r=>r.Host.Equals(selected.Host,StringComparison.OrdinalIgnoreCase));}finally{updatingRecent=false;}}
 (RemoteJob Job,TargetRecord Target) RelevantActive61(IEnumerable<(RemoteJob Job,TargetRecord Target)> pairs){
  var latest=new HashSet<bool>();
  foreach(var pair in pairs){
   if(pair.Target.Status=="LaunchRejected")continue;
   bool first=latest.Add(IsWsusJob(pair.Job));
   if(ActiveTarget(pair.Target)&&(first||ActivityConfirmed61(pair.Job,pair.Target)))return pair;
  }
  return default;
 }
 bool ActivityConfirmed61(RemoteJob job,TargetRecord target){
  if(!CurrentIdentity(target)||!CurrentEndpoint(target))return false;
  if(deploying.Contains(job.Id+target.Host))return true;
  if(queue.Any(q=>q.Job.Id==job.Id&&q.Target.Host.Equals(target.Host,StringComparison.OrdinalIgnoreCase)))return true;
  var row=new ComputerRow(target,job.Id);
  if(ObservationStopped51(row)||LostObservation51(target.Host)||IsCurrentExecution(target.Status)&&ObservationExpired51(job.Created,DateTimeOffset.UtcNow))return false;
  return confirmedJobs.Contains(job.Id+target.Host)&&ConnectionFresh(target.Host)&&StatusReceiptFresh(target);
 }
 bool StatusReceiptFresh(TargetRecord target){
  var link=clientConnections.GetValueOrDefault(target.Host);
  bool received=DateTimeOffset.TryParse(target.OutputReceivedUtc58,out var receipt);
  if(link?.LastRestoredUtc>receipt)return false;
  return received?receipt<=DateTimeOffset.UtcNow&&DateTimeOffset.UtcNow-receipt<TimeSpan.FromSeconds(90):StateFresh(target.State);
 }
 HashSet<string> ActiveRecent61(){
  var active=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  var now=DateTimeOffset.UtcNow;
  foreach(var job in History)foreach(var target in job.Targets){
   if(active.Contains(target.Host))continue;
   bool operating=ActiveTarget(target);
   if((operating||target.State?.DiagnosticStatus is "Pending" or "Running" or "LegacyRunning")&&ActivityConfirmed61(job,target)
     ||operating&&ObservationGap60(job,target,now)?.Busy==true)active.Add(target.Host);
  }
  foreach(var row in Computers)if(preparing60.Keys.Any(k=>k==PreparationKey60(row.Host,"Commands")||k==PreparationKey60(row.Host,"WSUS")))active.Add(row.Host);
  foreach(var row in Computers)if(!TransportBudget41.Paused&&!LostObservation51(row.Host)&&CurrentReportWait61(row.Host) is { } wait&&!ReportWaitExpired61(wait))active.Add(row.Host);
  active.RemoveWhere(h=>LostObservation51(h)&&clientConnections.GetValueOrDefault(h)?.InLinkGrace(now)!=true&&!preparing60.Keys.Any(k=>k==PreparationKey60(h,"Commands")||k==PreparationKey60(h,"WSUS")));return active;
 }
 void RecentMenu61(object sender,ContextMenuEventArgs e){
  var item=ItemsControl.ContainerFromElement(RecentList,e.OriginalSource as DependencyObject) as ListBoxItem;
  if((item?.DataContext??RecentList.SelectedItem) is not ComputerRow row)return;
  var menu=new ContextMenu();AddNow234(menu,row);bool pinned=workHosts.Contains(row.Host,StringComparer.OrdinalIgnoreCase);
  var pin=new MenuItem{Header=pinned?"Открепить · вернуть в обычную очередь":"Закрепить в списке"};
  pin.Click+=(s,a)=>{if(pinned){workHosts.RemoveAll(h=>h.Equals(row.Host,StringComparison.OrdinalIgnoreCase));if(!recentHosts.Contains(row.Host,StringComparer.OrdinalIgnoreCase))RememberComputer(row.Host);}else workHosts.Insert(0,row.Host);Store.Write("work-computers.json",workHosts);RefreshRecent();};menu.Items.Add(pin);
  var remove=new MenuItem{Header="Убрать из последних / закреплённых",ToolTip="История и AD сохраняются. Выполняющаяся операция остаётся видна до завершения."};
  remove.Click+=(s,a)=>{recentHosts.RemoveAll(h=>h.Equals(row.Host,StringComparison.OrdinalIgnoreCase));workHosts.RemoveAll(h=>h.Equals(row.Host,StringComparison.OrdinalIgnoreCase));Store.Write("recent-computers.json",recentHosts);Store.Write("work-computers.json",workHosts);RefreshRecent();};menu.Items.Add(remove);menu.PlacementTarget=RecentList;menu.IsOpen=true;e.Handled=true;
 }
 void RecentCheck_Click(object sender,RoutedEventArgs e){if(sender is CheckBox check&&check.DataContext is ComputerRow row)MarkRange(row,RecentComputers.ToList(),check.IsChecked==true,Keyboard.Modifiers.HasFlag(ModifierKeys.Shift),true);UpdateSelectionCount();}
 void Recent_Changed(object sender,SelectionChangedEventArgs e){if(!loadingRows&&!updatingRecent&&RecentList.SelectedItem is ComputerRow row){historyViewId="";ComputerGrid.SelectedItem=row;ShowCurrent();RefreshOutcomes();}}
 void NavigationGroup_Changed(object sender,RoutedEventArgs e){if(e.Source!=sender||RecentGroup==null||TreeGroup==null||RecentRow==null)return;ApplyNavigationLayout();if(IsLoaded){viewState.RecentExpanded=RecentGroup.IsExpanded;viewState.TreeExpanded=TreeGroup.IsExpanded;Store.Write("view-state.json",viewState);}}
 void ApplyNavigationLayout(){double ratio=Math.Clamp(viewState.RecentRatio,0.15,0.85);RecentRow.Height=RecentGroup.IsExpanded?new GridLength(ratio,GridUnitType.Star):GridLength.Auto;TreeRow.Height=TreeGroup.IsExpanded?new GridLength(1-ratio,GridUnitType.Star):GridLength.Auto;NavigationSplitter.Visibility=RecentGroup.IsExpanded&&TreeGroup.IsExpanded?Visibility.Visible:Visibility.Collapsed;}
 void NavigationSplit_Changed(object sender,DragCompletedEventArgs e){double sum=RecentRow.Height.Value+TreeRow.Height.Value;if(sum>0)viewState.RecentRatio=RecentRow.Height.Value/sum;Store.Write("view-state.json",viewState);}
 void RefreshActivity(){if(Batch236&&!painting236){activity236=true;Invalidate236();return;}var index=refreshJobs39??IndexJobs39(History);string focused=(ComputerGrid.SelectedItem as ComputerRow)?.Host??"";bool wsus=true;
 foreach(var row in Computers){var pairs=index.GetValueOrDefault(row.Host)??new();var current=RelevantActive61(pairs);if(current.Target==null)current=pairs.FirstOrDefault(x=>(x.Target.State?.DiagnosticStatus is "Pending" or "Running" or "LegacyRunning")&&ActivityConfirmed61(x.Job,x.Target));wsus=current.Target!=null?IsWsusJob(current.Job):!preparing60.ContainsKey(PreparationKey60(row.Host,"Commands"));var active=current.Target;var latest=pairs.FirstOrDefault(x=>IsWsusJob(x.Job)==wsus&&x.Target.Status!="LaunchRejected").Target;string stamp=latest?.State is {Ended.Length:>0} end?end.Ended:latest?.State?.Updated??"";bool confirmed=current.Job!=null&&ActivityConfirmed61(current.Job,current.Target);var work60=WorkState60(row,wsus,pairs);
  if(!wsus&&current.Target!=null&&IsWsusJob(current.Job)&&ObservationGap60(current.Job,current.Target,DateTimeOffset.UtcNow) is { } gap60)work60=gap60;
  if(work60!=null)row.SetActivity(work60.Busy,work60.Percent,work60.Text,row.Host.Equals(focused,StringComparison.OrdinalIgnoreCase),work60.Interrupted,work60.Fast);else row.SetActivity(active!=null&&confirmed,active?.State?.Progress,active!=null?(confirmed?"● "+ComputerRow.StatusText(active.Status):"Состояние требует проверки"):DateTimeOffset.TryParse(stamp,out var at)?at.ToLocalTime().ToString("dd.MM HH:mm")+" · "+ComputerRow.StatusText(latest!.Status):"Не проверен",row.Host.Equals(focused,StringComparison.OrdinalIgnoreCase));
 }
  RefreshRecent();if(ComputerGrid.SelectedItem is ComputerRow selected){WsusStopButton.IsEnabled=CanStop060(selected);StopButton.IsEnabled=WsusStopButton.IsEnabled&&ActiveWork60(selected.Host,false).Target!=null;}else WsusStopButton.IsEnabled=StopButton.IsEnabled=false;
 }
 void SaveReportCache(string host,WsusReport report,string server,string started,bool remember=true,bool persist58=true){report.Project611(backgroundUpdates.GetValueOrDefault(host));report.ReceivedUtc41=DateTimeOffset.UtcNow.ToString("o");if(reportCache.TryGetValue(host,out var previous41)&&CacheMatches(previous41)&&previous41.Found&&DateTimeOffset.TryParse(previous41.Report.LastReportedUtc,out var prior41)&&prior41<=DateTimeOffset.UtcNow.AddMinutes(1)&&DateTimeOffset.TryParse(report.LastReportedUtc,out var incoming41)&&incoming41<prior41)throw new RemoteDataException("Запоздалый снимок WSUS пропущен; более новый отчёт сохранён");if(!reportCache.TryGetValue(host,out var before234)||before234.Report.LastReportedUtc!=report.LastReportedUtc||
     ApprovalReportKey210(before234)!=ApprovalReportKey210(new(){Report=report,Server=server})){
   if(before234?.Report is {} previous611&&report.RequiredComplete&&report.RequiredListComplete&&report.RequiredError.Length==0&&
      before234.Server==server&&previous611.ComputerTargetId209==report.ComputerTargetId209){
    var current611=report.Raw611??report.RequiredUpdates;
    report.Removed611=(previous611.Raw611??previous611.RequiredUpdates)
     .Where(u=>u.AssignedRevision210&&!current611.Any(x=>x.Id==u.Id&&x.Revision==u.Revision))
     .Select(u=>u.Id+" · рев. "+u.Revision+" · "+u.Title+" · больше нет в перечне необходимых назначений WSUS").ToList();
    noApprovals210.Remove(host);
    installReadLimits209.Remove(host);
    if(report.NeededCount==0&&installWatches209.Remove(host))QueueWrite236(InstallWatchFile209,installWatches209);
   }
   nextInstallRead209.Remove(host);
   if(scenarios215.TryGetValue(host,out var pending234)&&!pending234.Paused&&!pending234.Finished)pending234.Next=DateTimeOffset.UtcNow;
   Wake234();
  }
  if(report.RequiredUpdates.Any(u=>u.Ready611&&u.Definition611()!=null)&&
     Computers.FirstOrDefault(x=>x.Host==host) is {} client611)
   remote.defender611[Identity40.EndpointKey(ConnectionStore.Capture(client611.Target))]=DateTimeOffset.UtcNow.AddHours(4);
  RecordReportReceipt54(host,report,server);AddClientSearch31(host,report);report.TaskEndedUtc=History.SelectMany(j=>j.Targets).FirstOrDefault(t=>t.Host.Equals(host,StringComparison.OrdinalIgnoreCase)&&t.State?.Started==started)?.State?.Ended??"";wsusFailureDetails.Remove(host);manualReportFeedback201.Remove(host);reportCache[host]=new(){Ssl242=activeWsus.Ssl,Host41=host,Endpoint41=Identity40.EndpointKey(new TargetRecord{Host=host}),Report=report,Server=server,Started=started,ReceivedUtc=DateTime.UtcNow.ToString("o")};LinkSearch061(host,previous41,reportCache[host]);Receipt612(host,report);liveReports.Add(host);if(persist58)PersistReportCache58();if(remember)RememberComputer(host);}
 void VerifyNavigation(){bool restart=Environment.GetEnvironmentVariable("DOMAINCONSOLE_EXPECT_HISTORY")=="1";if(restart&&(!reportCache.ContainsKey("test-1.invalid")||!serverReports["test-1.invalid"].Contains("Сохранённые данные")))throw new Exception("WSUS snapshot not restored");if(restart&&(!recentHosts.Contains("test-1.invalid")||viewState.RecentExpanded))throw new Exception("Recent navigation not restored");SaveReportCache("test-1.invalid",new(){LastReportedUtc=DateTime.UtcNow.ToString("o"),LastSyncResult="Succeeded"},"wsus.invalid:8530","");RecentGroup.IsExpanded=false;NavigationGroup_Changed(RecentGroup,new RoutedEventArgs(Expander.CollapsedEvent,RecentGroup));if(new LocalDateConverter().Convert(DateTime.UtcNow.ToString("o"),typeof(string),"Short",System.Globalization.CultureInfo.InvariantCulture).ToString()!.Contains("+"))throw new Exception("History timezone still shown");var original=new RemoteJob{Steps=new(){new(){Code="hostname\nipconfig",Kind="CMD"}}};var details=new HistoryDetails(this,original);details.Editors[0].Text="EDITED";if(original.Steps[0].Code.Contains("EDITED")||!original.CommandPreview.Contains("ipconfig"))throw new Exception("History editing changed original commands");if(LogViewer.LineTone("Ошибок: 0")!="Success"||LogViewer.LineTone("Ошибка: 0x80070005")!="Error")throw new Exception("Log highlighting misclassifies results");}
}

