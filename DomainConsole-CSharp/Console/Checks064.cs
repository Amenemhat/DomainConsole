using System.Windows;
using DomainConsole.Shared;
namespace DomainConsole;
public partial class MainWindow {
 static void Verify064(){
  var now=DateTimeOffset.UtcNow;
  if(!Enumerable.Range(1,8).Select(n=>(int)ResultPause069(n).TotalSeconds).SequenceEqual(new[]{30,60,120,240,900,1800,3600,3600}))
   throw new Exception("Result retry budget changed");
  int calls069=0;var next069=now;
  for(var clock=now;clock<now.AddMinutes(773);clock=clock.AddSeconds(1)){
   if(clock<next069)continue;
   calls069++;next069=clock.AddSeconds(20)+ResultPause069(calls069);
  }
  if(calls069!=18)throw new Exception("Overnight reading budget · "+calls069);
  var sample069=new RemoteState{Status="InterventionRequired",Ended=now.AddMinutes(-2).ToString("o"),
   Error="Результат штатного обновления не подтверждён: выбранная ревизия больше не видна однозначно."};
  string at069=now.AddMinutes(-1).ToString("o");
  if(!ObservationResolved069(sample069,at069)||ObservationResolved069(sample069,sample069.Ended))throw new Exception("WSUS observation ordering");
  sample069.RebootRequired=true;
  if(ObservationResolved069(sample069,at069))throw new Exception("Masked reboot");
  sample069.RebootRequired=false;sample069.Error="Ошибка установки";
  if(ObservationResolved069(sample069,at069))throw new Exception("Masked failure");
  if(Title069("Скачивание · Накопительное обновление для Windows 10 Version 21H2 для систем x64, 2026 12 (KB5143583) · 1 мин")!="Скачивание · Windows 10, 2026 12 · KB5143583")
   throw new Exception("Unexpected package title");
  foreach(int width069 in new[]{190,290,330,640})
   if(!FitTitle069("Скачивание · Windows 10, 2026 12 · KB5143583",width069).Contains("KB5143583"))throw new Exception("KB hidden on narrow card");
  if(RemoteService.Compatible069.Contains("Register-ScheduledTask")||!RemoteService.Compatible069.Contains("DC_BITS_NOT_SENT069|"))
   throw new Exception("BITS control must not install a dispatcher");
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
