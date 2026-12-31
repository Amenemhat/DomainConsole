using DomainConsole.Shared;

namespace DomainConsole;

public partial class MainWindow {
 void VerifyWsusInstallWait209(){
  VerifyProjection611();Verify613();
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
  old.Content062="NotReady";
  old.AssignedRevision210=true;
  old.Replacements061.Add("New package · "+current.Id+" · рев. 201 · не одобрена");
  var waitingKey=ApprovalReportKey210(cache);
  var waitingReview=ReviewKey066(report);
  if(!OnlyServerWait210(report)||EligibleUpdates209(report).Count!=0||
     !report.Format("fixture","").Contains("не одобрена"))
   throw new Exception("Server content wait was treated as a client action");
  old.Content062="Ready";
  if(OnlyServerWait210(report)||PackageReason060(report)!=""||waitingKey==ApprovalReportKey210(cache)||
     waitingReview==ReviewKey066(report)||EligibleUpdates209(report).Single()!=WsusInstallScope209.UpdateKey(old.Id,200))
   throw new Exception("An unapproved successor displaced the approved deployment or retained an empty scan");
  cache.ReceivedUtc=now.ToString("o");
  if(!PublishedContent210(cache,now.AddSeconds(-1),waitingKey,ApprovalReportKey210(cache))||
     PublishedContent210(cache,now,waitingKey,ApprovalReportKey210(cache)))
   throw new Exception("Content readiness must use fresh server evidence without waiting for a client report");
  old.PriorRevision210=true;
  if(EligibleUpdates209(report).Count!=1)throw new Exception("Confirmed previous revision was dropped");
  old.AssignedRevision210=false;
  if(EligibleUpdates209(report).Count!=0)throw new Exception("Old cache granted approval for the latest revision");
  old.PriorRevision210=false;
  old.Content062="NotReady";old.State="Downloaded";
  if(OnlyServerWait210(report)||EligibleUpdates209(report).Count!=1)throw new Exception("Local download was ignored");
  old.State="NotInstalled";old.Replacements061.Clear();
  report.NeededCount=2;report.RequiredUpdates.Add(current);
  if(OnlyServerWait210(report)||EligibleUpdates209(report).Single()!=WsusInstallScope209.UpdateKey(current.Id,201))
   throw new Exception("Unrelated package blocked by pending server content");
  old.Content062="Ready";
  var scope=new WsusInstallScope209{Updates=new(){WsusInstallScope209.UpdateKey(current.Id,current.Revision)}};
  if(scope.Includes(old.Id,old.Revision)||scope.Includes(current.Id,current.Revision-1)||
     !scope.CanInstall(current.Id,current.Revision)||scope.Includes(Guid.NewGuid().ToString(),current.Revision))
   throw new Exception("Fallback can target a different package or revision than WSUS authorized.");
  var audit062=new RemoteState{SearchMode062="Scan",Raw061=1,Matched061=0,Allowed061=0,Scoped061=true};
  if(scope.Match062(current.Id,200,audit062)||audit062.RevisionMismatch062!=1||
     !Counts061(audit062).Contains("отличается ревизия")||!Counts061(audit062).Contains("только проверка")||
     !scope.Match062(current.Id,201,audit062)||scope.Match062(old.Id,200,audit062)||audit062.OutsideIds062!=1)
   throw new Exception("WUA revision and scope reasons changed install eligibility");
  foreach(var pair062 in new[]{("Ready","готово"),("NotReady","ещё не готово"),("Failed","ошибка, проверьте файлы"),("","не проверено")}){
   old.Content062=pair062.Item1;
   if(!report.Format("fixture","").Contains("WSUS · "+pair062.Item2))throw new Exception("WSUS and client state merged");
  }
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
