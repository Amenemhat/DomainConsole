using System.IO;
using System.Windows;
using DomainConsole.Shared;
namespace DomainConsole;

public partial class MainWindow {
 void VerifyReports065(ComputerRow[] rows){
  var now=DateTimeOffset.UtcNow;
  string fresh=now.AddMinutes(-20).ToString("o");
  var originalTab=MainTabs.SelectedItem;
  var recent=recentHosts.ToArray();
  var work=workHosts.ToArray();
  bool expanded=RecentGroup.IsExpanded;
  var due=now.AddMinutes(50);
  var sample=rows[2];
  try{
   statusFilter.Clear();statusScope="";
   recentHosts.Clear();workHosts.Clear();
   recentHosts.AddRange(rows.Take(4).Select(r=>r.Host));
   RecentGroup.IsExpanded=true;
   int index=0;
   foreach(var row in rows){
    row.Target.Name=$"PC-{index++:000}";
    row.Target.OS=row==sample?"Windows Server 2019":"Windows 10";
    reportCache[row.Host]=new(){Server=OverviewServer,Ssl242=activeWsus.Ssl,ReceivedUtc=now.ToString("o"),
     Report=new(){FullDomainName=row.Host,LastSyncResult="Succeeded",LastReportedUtc=fresh,NeededCount=0,RequiredComplete=true}};
   }
   clientConnections[rows[1].Host]=new(){LastSuccess=now.AddDays(-7)};
   clientConnections[sample.Host]=new(){Lost38=true,Error="offline",NextLink064=due,LastSuccess=now.AddDays(-7)};
   clientConnections[rows[3].Host]=new(){Error="Access is denied"};
   clientConnections[rows[4].Host]=new(){LastSuccess=now};
   Tree();RefreshOutcomes();RefreshRecent();MainTabs.SelectedItem=WsusTab;ShowCurrent();UpdateLayout();
   foreach(var row in rows)
    if(row.DisplayOutcome51!="Success"||row.ResultVisibility064!=Visibility.Visible||!row.NavigationOutcomeHint.Contains("По данным WSUS"))
     throw new Exception($"Missing fresh WSUS evidence {row.Host} {row.LinkKind} {row.Outcome} {row.Report065.Kind}");
   if(!rows[1].RecentHint.StartsWith("WSUS · ")||rows[0].LinkVisibility064!=Visibility.Collapsed||rows[1].LinkVisibility064!=Visibility.Collapsed||
      rows[3].LinkKind!="Access"||rows[4].LinkKind!="Connected")throw new Exception("Connection proof changed");
   var cache=reportCache[sample.Host];var report=cache.Report;
   void Expect(string kind){
    RefreshOutcomes();RefreshRecent();
    RecentList.ScrollIntoView(sample);UpdateLayout();
    computerNodes[sample.Host].BringIntoView();UpdateLayout();
    if(sample.NavigationKind065!=kind||sample.LinkKind!="Unreachable"||clientConnections[sample.Host].NextLink064!=due)
     throw new Exception($"Expected {kind} with independent offline state, got {sample.NavigationKind065} {sample.LinkKind}");
    foreach(FrameworkElement view in new FrameworkElement[]{OuTree,RecentList}){
     var glyphs=Visual33<StatusGlyph>(view).Where(g=>g.DataContext==sample&&g.Visibility==Visibility.Visible).ToArray();
     if(!glyphs.Any(g=>g.Kind==sample.DisplayOutcome51&&g.Tint.ToString()==sample.OutcomeBrush.ToString())||
        !glyphs.Any(g=>g.Kind=="Unreachable")||sample.DeviceBrush39.ToString()!=Theme.Brush("TextMuted").ToString())
      throw new Exception(view.Name+" missing "+kind+" or broken plug: "+string.Join(",",glyphs.Select(g=>g.Kind)));
    }
   }
   Expect("WsusHealthy");
   report.FailedCount=1;Expect("Error");
   if(!statusTags207[sample.Host].IsSupersetOf(new[]{"Unreachable",Errors207}))throw new Exception("Missing concurrent error and offline tags");
   report.FailedCount=0;report.NeededCount=2;Expect("Needed");
   if(sample.CountLabel065!="2"||statusTags207[sample.Host].Contains(Errors207))throw new Exception("Old error or wrong count");
   report.NeededCount=0;report.InstalledPendingRebootCount=1;Expect("Reboot");
   report.InstalledPendingRebootCount=0;report.LastReportedUtc=now.AddDays(-35).ToString("o");Expect("Stale");
   report.LastReportedUtc="";Expect("WsusIncomplete");
   report.LastReportedUtc=fresh;report.RequiredComplete=false;Expect("WsusIncomplete");
   report.RequiredComplete=true;report.FullDomainName=rows[3].Host;Expect("Warning");
   report.FullDomainName=sample.Host;cache.Ssl242=!activeWsus.Ssl;
   if(ReadBadge065(sample,now).Kind!=null)throw new Exception("Foreign WSUS source accepted");
   cache.Ssl242=activeWsus.Ssl;sample.Target.AdDisabled=true;
   if(ReadBadge065(sample,now).Kind!=null||sample.ResultVisibility064!=Visibility.Collapsed)throw new Exception("AD disabled");
   sample.Target.AdDisabled=false;
   reportCache[rows[3].Host].Report.FailedCount=1;
   reportCache[rows[4].Host].Report.NeededCount=2;
   foreach(int color in new[]{0,1,2}){
    Theme.Apply(color,false);
    foreach(var row in rows)row.Refresh();
    Expect("WsusHealthy");
    if(sample.OutcomeBrush.ToString()!=Theme.Brush("SuccessText").ToString())throw new Exception("Offline check tint");
    foreach(var size in new[]{(1000d,800d),(1920d,1080d)})
     CaptureContent38("wsus065-"+color+"-"+size.Item1,size.Item1,size.Item2);
   }
   File.WriteAllText(Path.Combine(Path.GetTempPath(),"ui-wsus065.txt"),
    "PASS 450 cached reports, link independent. Tree and recent glyphs: offline healthy, error, needed, reboot, stale, incomplete, foreign, healthy. Access, AD, SSL and retry deadline checked. Three themes.");
  }finally{
   foreach(var row in rows){
    reportCache.Remove(row.Host);reportSeverity.Remove(row.Host);clientConnections.Remove(row.Host);
   }
   MainTabs.SelectedItem=originalTab;
   recentHosts.Clear();recentHosts.AddRange(recent);
   workHosts.Clear();workHosts.AddRange(work);RecentGroup.IsExpanded=expanded;
  }
 }
}
