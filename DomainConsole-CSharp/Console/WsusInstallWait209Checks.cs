using DomainConsole.Shared;

namespace DomainConsole;

public partial class MainWindow {
 void VerifyWsusInstallWait209(){
  var now=new DateTimeOffset(2026,1,7,12,0,0,TimeSpan.Zero);
  var policy=new WsusInstallPolicy209{AUOptions=4,Day=0,Hour=3,TimeZoneId=TimeZoneInfo.Utc.Id};
  if(!policy.Windows(now,out var prior,out var next)||prior!=new DateTimeOffset(2026,1,7,3,0,0,TimeSpan.Zero)||next!=prior.AddDays(1)||
     WsusInstallPolicy209.Missed(prior,prior.AddHours(-1),prior.AddMinutes(119),now)||
     WsusInstallPolicy209.Missed(prior,prior.AddSeconds(1),now,now)||
     !WsusInstallPolicy209.Missed(prior,prior.AddHours(-1),prior.AddHours(2),now))
   throw new Exception("Routine automation ignored the scheduled window or the timestamps of WSUS evidence.");
  policy.Day=4;policy.WeekMask=1;
  if(!policy.Windows(now,out prior,out next)||next!=new DateTimeOffset(2026,2,4,3,0,0,TimeSpan.Zero))
   throw new Exception("Monthly schedule was not resolved in the client's time zone.");
  policy.Maintenance=1;
  if(policy.Windows(now,out _,out _))throw new Exception("Automatic maintenance was reported as having a fixed start.");
  foreach(int mode in new[]{2,3,7}){
   policy.AUOptions=mode;
   if(!policy.ManualInstall)throw new Exception("A configured notification mode was not recognized.");
  }
  policy.NoAutoUpdate=1;
  if(policy.ManualInstall)throw new Exception("Disabled automatic updates authorized fallback.");

  var old=new WsusRequiredUpdate37{Id=Guid.NewGuid().ToString(),Revision=200,Superseded54=true,State="NotInstalled",Publication54="Published"};
  var current=new WsusRequiredUpdate37{Id=Guid.NewGuid().ToString(),Revision=201,Superseded54=false,State="Downloaded",Publication54="Published"};
  var report=new WsusReport{NeededCount=1,RequiredComplete=true,RequiredListComplete=true,LastReportedUtc=now.AddMinutes(-1).ToString("o"),
   RequiredUpdates=new(){old}};
  var cache=new CachedWsusReport{Found=true,Report=report};
  var row=new ComputerRow(new TargetRecord{Host="wsus-install-wait209.invalid"});
  var reboot=new RebootView40(false,true,now.ToString("o"),Array.Empty<string>(),"");
  if(!ReplacedOnly209(report)||EligibleUpdates209(report).Count!=0||
     !InstallWaitText209(row,cache,reboot,now).Contains("заменённый пакет")||
     !InstallWaitText209(row,cache,reboot with{Required=true},now).Contains("перезагрузка"))
   throw new Exception("A superseded update or reboot was presented as eligible for installation.");
  report.NeededCount=2;report.RequiredUpdates.Add(current);
  var scope=new WsusInstallScope209{Updates=EligibleUpdates209(report)};
  if(scope.Updates.Count!=1||scope.Includes(old.Id,old.Revision)||scope.Includes(current.Id,current.Revision-1)||
     !scope.Includes(current.Id,current.Revision)||scope.Includes(Guid.NewGuid().ToString(),current.Revision))
   throw new Exception("Fallback can target a different package or revision than WSUS authorized.");
  report.RequiredListComplete=false;
  if(EligibleUpdates209(report).Count!=0)throw new Exception("An incomplete WSUS report allowed automatic installation.");
 }
}
