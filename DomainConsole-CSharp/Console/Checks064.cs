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
  var paused=new ClientConnectionState{Lost38=true,Error=wire,FailureObservedSince=now,LossConfirmedUtc=now};
  var stage=new RemoteState{Stage="Установка · KB fixture",Progress=24,Updated=now.ToString("o")};
  if(InterruptedTransfer(paused,stage,now.AddMinutes(14)) is not {Busy:true,Interrupted:true,Percent:24}||
     InterruptedTransfer(paused,stage,now.AddMinutes(15)) is not {Busy:false})throw new Exception("Stale transfer after grace");
  stage.Stage="Поиск обновлений";
  if(InterruptedTransfer(paused,stage,now.AddMinutes(1))?.Busy!=false)throw new Exception("Search shown as active during loss");
  var row=new ComputerRow(new TargetRecord{Host="offline064"});
  var health=new ReportBadge065("WsusHealthy","По данным WSUS · к установке 0",0);
  foreach(string kind in new[]{"Access","Unreachable","Recovering","Delayed","ManualOff","Unknown","SavedConnected"}){
   row.SetOutcome("Success","historical");row.SetConnection(kind,"fixture");
   if(row.ResultVisibility064!=Visibility.Collapsed||row.NeededVisibility37!=Visibility.Collapsed)
    throw new Exception("Stale result visible · "+kind);
   row.SetOutcome("WsusHealthy","fresh",health);
   if(row.ResultVisibility064!=Visibility.Visible||row.DisplayOutcome51!="Success"||row.OutcomeBrush.ToString()!=Theme.Brush("SuccessText").ToString())
    throw new Exception("Fresh report was hidden by "+kind);
  }
  row.SetConnection("Connected","ok");
  if(row.ResultVisibility064!=Visibility.Visible)throw new Exception("Confirmed link hides result");
  if(!ReportTimeout064(new(){Requested54=now,Until=now.AddMinutes(17)}).Contains("17"))throw new Exception("Report timeout ignored");
  var read=RemoteService.UpgradeRead064(RemoteService.SnapshotScript42("Shared"),"fixture.exe",new string('a',64),new RetentionSettings());
  if(read.Contains("New-PSSession")||read.Contains("@@HASH@@")||!read.Contains("Upgrade064")||
     !read.Contains("Assert-Idle063")||!read.Contains("Confirmed064")||read.Contains("BeginSearch"))throw new Exception("Inline upgrade contract");
 }
}
