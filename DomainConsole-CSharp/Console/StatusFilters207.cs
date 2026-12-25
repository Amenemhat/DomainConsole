using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using DomainConsole.Shared;

namespace DomainConsole;

public partial class MainWindow {
 const string Errors207="Errors",Warnings207="Warnings",DownloadWait207="DownloadWait",InstallWait207="InstallWait";
 static readonly (string Key,string Label,string Glyph,string Brush)[] QuickStatus207={
  (Errors207,"Ошибки","Error","ErrorText"),
  (Warnings207,"Предупреждения","Warning","AttentionIcon39"),
  ("Reboot","Нужна перезагрузка","Reboot","RebootText"),
  (DownloadWait207,"Ожидание скачивания","Download","InfoText"),
  (InstallWait207,"Ожидание установки","Install","InfoText"),
  ("Unreachable","Нет связи","Unreachable","TextMuted"),
  ("Access","Нет доступа","Access","WarningText")
 };
 readonly Dictionary<string,HashSet<string>> statusTags207=new(StringComparer.OrdinalIgnoreCase);
 readonly Dictionary<string,int> statusCounts207=new(StringComparer.OrdinalIgnoreCase);
 readonly HashSet<string> scopedHosts207=new(StringComparer.OrdinalIgnoreCase);
 readonly HashSet<string> visibleStatusHosts207=new(StringComparer.OrdinalIgnoreCase);
 readonly Dictionary<string,(ToggleButton Button,TextBlock Count)> statusButtons207=new(StringComparer.OrdinalIgnoreCase);
 readonly Dictionary<TreeViewItem,bool> statusExpansion207=new();
 bool changingStatusExpansion207;

 IEnumerable<string> StatusTags(ComputerRow row,string? primary=null,string? link=null,bool? identityConflict=null){
  bool conflict=identityConflict??IdentityConflict58(row.Host);
  if(conflict)yield return "IdentityConflict";
  if(row.Target.AdDisabled)yield return "AdDisabled";
  primary??=OverviewStatus(row).Kind;
  yield return primary;
  if(reportCache.TryGetValue(row.Host,out var cache)&&CacheMatches(cache)){
   if(!cache.Found&&primary!="NoWsus")yield return "NoWsus";
   if(cache.Found&&ReportPresentation35.Tone(cache.Report.LastReportedUtc,DateTimeOffset.UtcNow,ReportPresentation35.FreshHours)=="Success"&&
      (EffectiveUpdateViewFor210(row,cache,DateTimeOffset.UtcNow)?.Offers.Count??cache.Report.NeededCount)>0&&primary!="Needed")yield return "Needed";
  }
  if(primary!="Reboot"&&(HeaderRebootJob(row)!=null||RebootReason(row).Length>0))yield return "Reboot";
  link??=LinkKind(row.Host);
  if(!row.Target.AdDisabled&&!row.Booting064&&link is ("Connected" or "Unreachable" or "Access")&&link!=primary)yield return link;
  if(!row.Target.AdDisabled&&link is not ("Access" or "Unreachable" or "ManualOff")){
   if(primary is "Error" or "SyncError")yield return Errors207;
  }else if(!row.Target.AdDisabled&&cache is {Found:true,Report.FailedCount:>0}&&CacheMatches(cache)&&
    ReportPresentation35.Tone(cache.Report.LastReportedUtc,DateTimeOffset.UtcNow,ReportPresentation35.FreshHours)=="Success")yield return Errors207;
  if(conflict||primary is ("Warning" or "Discrepancy" or "WsusIncomplete" or "Stale" or "NoWsus"))yield return Warnings207;
  if(row.Target.AdDisabled||row.Hold064)yield break;
  var activity=AssessClient41(row).Activity221;
  var wait=activity==null?ReadWaitPhase207(row.Host):activity.WaitingForDownload?UpdateWaitPhase.Download:UpdateWaitPhase.None;
  if(wait==UpdateWaitPhase.Download)yield return DownloadWait207;
  if(wait==UpdateWaitPhase.Install)yield return InstallWait207;
 }

 UpdateWaitPhase ReadWaitPhase207(string host){
  var active=RelevantActive61(HostJobs39(host).Where(pair=>IsWsusJob(pair.Job)));
  var state=active.Target is {Status:"Running"} target&&ActivityConfirmed61(active.Job,target)?target.State:null;
  return ConfirmedWaitPhase207(state,backgroundUpdates.GetValueOrDefault(host),DateTimeOffset.UtcNow);
 }

 internal static UpdateWaitPhase ConfirmedWaitPhase207(RemoteState? state,LiveUpdateActivity? background,DateTimeOffset now){
  if(state?.WaitPhase207 is (UpdateWaitPhase.Download or UpdateWaitPhase.Install)&&FreshWaitSample207(state.Updated,now))
   return state.WaitPhase207;
  if(state?.ManagedBits187 is {State:"Queued"} bits&&FreshWaitSample207(bits.ObservedUtc,now))return UpdateWaitPhase.Download;
  if(state!=null&&(state.Stage.StartsWith("Установка",StringComparison.Ordinal)||
     state.Stage.StartsWith("Скачивание",StringComparison.Ordinal)||state.Stage.StartsWith("Скачивает",StringComparison.Ordinal)))
   return UpdateWaitPhase.None;
  if(background==null||background.InstallerBusy||!FreshWaitSample207(background.CollectedUtc,now))return UpdateWaitPhase.None;
  return background.Downloads.Any(d=>d.SystemOwned&&d.State=="Queued")&&
   !background.Downloads.Any(d=>d.State is "Connecting" or "Transferring")?UpdateWaitPhase.Download:UpdateWaitPhase.None;
 }
 static bool FreshWaitSample207(string stamp,DateTimeOffset now)=>
  DateTimeOffset.TryParse(stamp,out var at)&&at<=now&&now-at<TimeSpan.FromSeconds(90);

 IEnumerable<string> StatusForHost207(string host)=>statusTags207.TryGetValue(host,out var tags)?tags:Array.Empty<string>();
 bool MatchesSearch(ComputerRow row)=>(row.Name+" "+row.Host+" "+row.OS+ConnectionStore.Description(row.Host))
  .Contains(SearchBox.Text,StringComparison.OrdinalIgnoreCase);
 bool MatchesScope(ComputerRow row)=>statusScope=="manual-connections"?row.OU=="Ручные подключения":
  string.IsNullOrEmpty(statusScope)||row.OU.Equals(statusScope,StringComparison.OrdinalIgnoreCase)||row.OU.EndsWith(","+statusScope,StringComparison.OrdinalIgnoreCase);
 bool InStatusScope207(ComputerRow row)=>(overviewSettings.ShowDisabled||!row.Target.AdDisabled)&&MatchesSearch(row)&&MatchesScope(row);
 bool MatchesNavigation(ComputerRow row)=>InStatusScope207(row)&&(statusFilter.Count==0||StatusForHost207(row.Host).Any(statusFilter.Contains));
 List<ComputerRow> ScopedStatusRows()=>Computers.Where(MatchesNavigation).DistinctBy(r=>r.Host,StringComparer.OrdinalIgnoreCase).ToList();

 void RefreshStatusCounts(bool revealMatches=false){
  if(StatusIcons207==null||OuTree==null)return;
  statusCounts207.Clear();
  scopedHosts207.Clear();
  visibleStatusHosts207.Clear();
  foreach(var row in Computers){
   if(!InStatusScope207(row)||!scopedHosts207.Add(row.Host))continue;
   bool visible=statusFilter.Count==0;
   foreach(var tag in StatusForHost207(row.Host)){
    statusCounts207[tag]=statusCounts207.GetValueOrDefault(tag)+1;
    visible|=statusFilter.Contains(tag);
   }
   if(visible)visibleStatusHosts207.Add(row.Host);
  }
  foreach(var (key,label,glyph,brush) in QuickStatus207){
   if(!statusButtons207.TryGetValue(key,out var entry)){
    var icon=new StatusGlyph{Kind=glyph,Width=14,Height=14,StrokeWeight=2.1,Margin=new(0,0,3,0)};
    icon.SetResourceReference(StatusGlyph.TintProperty,brush);
    var count=new TextBlock{VerticalAlignment=VerticalAlignment.Center,FontSize=11,FontWeight=FontWeights.SemiBold};
    var content=new StackPanel{Orientation=Orientation.Horizontal};
    content.Children.Add(icon);content.Children.Add(count);
    var button=new ToggleButton{Content=content,Tag=key,Style=(Style)FindResource("StatusToggle207")};
    button.Click+=(s,e)=>SetStatusFilter207(key,button.IsChecked==true);
    StatusIcons207.Children.Add(button);
    entry=(button,count);statusButtons207.Add(key,entry);
   }
   var number=statusCounts207.GetValueOrDefault(key);
   entry.Count.Text=number.ToString(CultureInfo.CurrentCulture);
   entry.Button.IsChecked=statusFilter.Contains(key);
   var tooltip=label+" · "+number;
   entry.Button.ToolTip=tooltip;
   AutomationProperties.SetName(entry.Button,tooltip);
  }
  StatusFilterClear207.IsEnabled=statusFilter.Count>0;
  int more=statusFilter.Count(key=>!statusButtons207.ContainsKey(key));
  StatusFilterMore207.Content=more>0?"Ещё · "+more:"Ещё";
  string scopeLabel=statusScope=="manual-connections"?" · вручную":statusScope.Length>0?" · OU":"";
  string countLabel=statusFilter.Count==0?scopedHosts207.Count.ToString(CultureInfo.CurrentCulture):
   visibleStatusHosts207.Count+" / "+scopedHosts207.Count;
  StatusFilterSummary207.Text="ПК: "+countLabel+scopeLabel;
  StatusFilterSummary207.ToolTip="Область: "+(statusScope.Length==0?"весь список":statusScope=="manual-connections"?"ручные подключения":statusScope)+
   ". Счётчики учитывают текстовый поиск.";
  ApplyStatusVisibility207(revealMatches);
 }

 void RestoreStatusExpansion207(){
  changingStatusExpansion207=true;
  try{foreach(var (item,expanded) in statusExpansion207)item.IsExpanded=expanded;}
  finally{statusExpansion207.Clear();changingStatusExpansion207=false;}
 }

 void ApplyStatusVisibility207(bool revealMatches){
  bool filtered=statusFilter.Count>0||SearchBox.Text.Length>0||statusScope.Length>0;
  if(!filtered)RestoreStatusExpansion207();
  var first=OuTree.Items.Count>0?OuTree.Items[0]:null;
  bool Apply(TreeViewItem item){
   if(item.Tag is ComputerRow row){
    bool visible=visibleStatusHosts207.Contains(row.Host);
    item.Visibility=visible?Visibility.Visible:Visibility.Collapsed;
    return visible;
   }
   bool any=false;
   foreach(TreeViewItem child in item.Items)any|=Apply(child);
   item.Visibility=any||ReferenceEquals(item,first)?Visibility.Visible:Visibility.Collapsed;
   if(filtered&&revealMatches&&any&&!item.IsExpanded){
    statusExpansion207.TryAdd(item,item.IsExpanded);
    item.IsExpanded=true;
   }
   return any;
  }
  changingStatusExpansion207=true;
  try{foreach(TreeViewItem root in OuTree.Items)Apply(root);}
  finally{changingStatusExpansion207=false;}
 }

 void RefreshNavigationFilter207(){
  RefreshStatusCounts(revealMatches:true);
  RefreshRecent(navigationOnly:true);
 }
 void SetStatusFilter207(string? key,bool enabled=false){
  if(key==null)statusFilter.Clear();
  else if(enabled)statusFilter.Add(key);
  else statusFilter.Remove(key);
  RefreshNavigationFilter207();
 }
 void ClearStatusFilter207_Click(object sender,RoutedEventArgs e)=>SetStatusFilter207(null);

 void StatusFilter_Click(object sender,RoutedEventArgs e){
  var menu=new ContextMenu{PlacementTarget=StatusFilterMore207,Placement=PlacementMode.Bottom};
  var whole=new MenuItem{Header="Область: весь список",IsCheckable=true,IsChecked=statusScope.Length==0};
  whole.Click+=(a,b)=>{statusScope="";RefreshNavigationFilter207();};
  var branch=new MenuItem{Header="Область: текущее подразделение"+(ou.Length>0?" · "+ou:" (выберите ветку)"),
   IsEnabled=ou.Length>0,IsCheckable=true,IsChecked=statusScope.Length>0&&statusScope.Equals(ou,StringComparison.OrdinalIgnoreCase)};
  branch.Click+=(a,b)=>{statusScope=ou;RefreshNavigationFilter207();};
  var disabled=new MenuItem{Header="Показывать отключённые в AD",IsCheckable=true,IsChecked=overviewSettings.ShowDisabled};
  disabled.Click+=(s,a)=>{overviewSettings.ShowDisabled=disabled.IsChecked;Store.Write("overview-settings.json",overviewSettings);RefreshNavigationFilter207();};
  menu.Items.Add(whole);menu.Items.Add(branch);menu.Items.Add(disabled);menu.Items.Add(new Separator());
  foreach(var (key,label) in StatusCategories){
   if(statusButtons207.ContainsKey(key))continue;
   var item=new MenuItem{Header=label+" · "+statusCounts207.GetValueOrDefault(key),IsCheckable=true,IsChecked=statusFilter.Contains(key),StaysOpenOnClick=true};
   item.Click+=(s,a)=>SetStatusFilter207(key,item.IsChecked);
   menu.Items.Add(item);
  }
  menu.Items.Add(new Separator());
  void AddAction(string label,Action action){
   var item=new MenuItem{Header=label};item.Click+=(s,a)=>action();menu.Items.Add(item);
  }
  AddAction("Добавить показанные в работу…",()=>AddStatusRows(false));
  AddAction("Отметить показанные галочками…",()=>AddStatusRows(true));
  AddAction("Добавить все проблемы в работу…",()=>AddStatusRows(false,true));
  menu.IsOpen=true;
 }
}
