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
  if(EligibleUpdates209(report).Count!=1||
     !InstallWaitText209(row,cache,reboot with{Required=true},now).Contains("перезагрузка"))
   throw new Exception("A supersession marker excluded an approved package or indicated the wrong step before reboot.");
  report.NeededCount=2;report.RequiredUpdates.Add(current);
  var scope=new WsusInstallScope209{Updates=new(){WsusInstallScope209.UpdateKey(current.Id,current.Revision)}};
  if(scope.Includes(old.Id,old.Revision)||scope.Includes(current.Id,current.Revision-1)||
     !scope.CanInstall(current.Id,current.Revision)||scope.Includes(Guid.NewGuid().ToString(),current.Revision))
   throw new Exception("Fallback can target a different package or revision than WSUS authorized.");
  scope.InstallKeys210=new();
  if(!scope.Includes(current.Id,current.Revision)||scope.CanInstall(current.Id,current.Revision))
   throw new Exception("An applicability scan was permitted to install a package.");
  report.RequiredListComplete=false;
  if(EligibleUpdates209(report).Count!=0)throw new Exception("An incomplete report was treated as positive evidence of a missed window.");

  var mismatch=new ClientAssessment41("Discrepancy","Расхождение","");
  var empty=new EffectiveUpdateView210("Необходимых обновлений нет",Array.Empty<InstalledUpdate45>());
  var available=new EffectiveUpdateView210("Доступно к установке: 1",new[]{new InstalledUpdate45{Id=current.Id,Revision=current.Revision,Title="Approved replacement"}});
  if(ApplyOfferAssessment210(mismatch,null).Title!="Уточняется список обновлений клиента"||
     ApplyOfferAssessment210(mismatch,empty).Kind!="Discrepancy"||
     ApplyOfferAssessment210(mismatch,available).Title!=available.Caption||
     ApplyOfferAssessment210(new ClientAssessment41("Error","Ошибка установки",""),empty).Kind!="Error"||
     ApplyOfferAssessment210(new ClientAssessment41("Reboot","Перезагрузка",""),empty).Kind!="Reboot"||
     ApplyOfferAssessment210(new ClientAssessment41("ReportPending","Счётчики относятся к разному времени",""),empty).Kind!="ReportPending")
   throw new Exception("An obsolete approval discrepancy hid precise evidence or a different condition.");
  old.Title="Previous packet";
  var currentText=report.Format("fixture.invalid","",available.Offers,available.Caption);
  var emptyText=report.Format("fixture.invalid","",empty.Offers,empty.Caption);
  if(!currentText.Contains("Approved replacement")||!currentText.Contains("По последнему серверному отчёту к установке: 2")||
     !currentText.Contains("## Исходный отчёт WSUS · 2")||!currentText.Contains(old.Title)||
     currentText.Split("## Исходный отчёт WSUS")[0].Contains(old.Title)||emptyText.Contains("## Необходимые обновления"))
   throw new Exception("The WSUS card showed an obsolete package as needed after verifying current offers.");
 }
}
