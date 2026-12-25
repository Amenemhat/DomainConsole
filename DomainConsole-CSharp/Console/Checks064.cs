using System.Windows;
using DomainConsole.Shared;
namespace DomainConsole;
public partial class MainWindow {
 static void Verify064(){
  var now=DateTimeOffset.UtcNow;
  var link=new ClientConnectionState();
  const string wire="Этап WinRM/аутентификации: WinRM недоступен";
  link.Observe38(true,"",now.AddHours(-20),now.AddHours(-20));
  if(link.Observe38(false,"Канал занят",now,now)||link.Failures38!=0)throw new Exception("Local contention changed link");
  link.Observe38(false,wire,now,now);
  if(!link.Lost38||link.NextLink064<=now||link.Kind38(now)!="Unreachable"||
     link.Observe38(true,"",now.AddMinutes(-1),now.AddSeconds(1)))throw new Exception("Stale evidence restored lost connection");
  var row=new ComputerRow(new TargetRecord{Host="offline064"});
  foreach(string kind in new[]{"Access","Unreachable","Recovering","Delayed","ManualOff","Unknown","SavedConnected"}){
   row.SetConnection(kind,"fixture");
   if(row.ResultVisibility064!=Visibility.Collapsed||row.NeededVisibility37!=Visibility.Collapsed)
    throw new Exception("Stale result visible · "+kind);
  }
  row.SetConnection("Connected","ok");
  if(row.ResultVisibility064!=Visibility.Visible)throw new Exception("Confirmed link hides result");
  if(!ReportTimeout064(new(){Requested54=now,Until=now.AddMinutes(17)}).Contains("17"))throw new Exception("Report timeout ignored");
  var read=RemoteService.UpgradeRead064(RemoteService.SnapshotScript42("Shared"),"fixture.exe",new string('a',64),new RetentionSettings());
  if(read.Contains("New-PSSession")||read.Contains("@@HASH@@")||!read.Contains("Upgrade064")||
     !read.Contains("Assert-Idle063")||!read.Contains("Confirmed064")||read.Contains("BeginSearch"))throw new Exception("Inline upgrade contract");
 }
}
