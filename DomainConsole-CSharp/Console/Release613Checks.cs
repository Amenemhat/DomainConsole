using DomainConsole.Shared;
namespace DomainConsole;

public partial class MainWindow {
 void Verify613(){
  static void Require(bool ok,string reason){if(!ok)throw new InvalidOperationException("0.60.13 · "+reason);}
  var start=new DateTimeOffset(2026,12,31,7,45,0,TimeSpan.FromHours(3));
  var now=start.AddMinutes(29);
  var policy=new WsusInstallPolicy209{AUOptions=4,Maintenance=1};
  Require(Flexible613(policy,now)&&!Flexible613(null,now),"unknown policy or maintenance window");
  policy.NoAutoUpdate=1;
  Require(!Flexible613(policy,now),"disabled policy");
  policy.NoAutoUpdate=0;policy.Maintenance=0;policy.Day=0;policy.Hour=1;policy.TimeZoneId=TimeZoneInfo.Utc.Id;
  Require(!Flexible613(policy,now),"fixed window");
  var watch=new WsusInstallWatch209();
  var id=Guid.NewGuid().ToString();
  var a=WsusInstallScope209.UpdateKey(id,200);
  var b=WsusInstallScope209.UpdateKey(id,201);
  var c=WsusInstallScope209.UpdateKey(Guid.NewGuid().ToString(),200);
  Require(Reconcile613(watch,"source",new(){a,c},new[]{a},start,now)&&watch.ReadySince613.Count==1,"only matched approvals");
  watch=Store.Clone(watch);
  Require(!Reconcile613(watch,"source",new(){c,a},new[]{a},now,now),"clock reset on retry");
  Reconcile613(watch,"source",new(){a,c},new[]{a,c},now,now);
  Require(Due613(watch.ReadySince613[a],"")==start.AddMinutes(30)&&Due613(watch.ReadySince613[c],"")==now.AddMinutes(30)&&
   Due613(start,start.AddMinutes(8).ToString("o"))==start.AddMinutes(8),"per revision wait or deadline");
  Reconcile613(watch,"source",new(){b},new[]{a,b},now,now);
  Require(watch.ReadySince613.Count==1&&watch.ReadySince613[b]==now,"withdrawal or revision change");
  Reconcile613(watch,"other",new(){b},null,default,now);
  Require(watch.ReadySince613.Count==0,"source changed");
  var item=new WsusRequiredUpdate37{Id=id,Revision=200,State="Downloaded",AssignedRevision210=true,Publication54="Published",Content062="Ready"};
  var report=new WsusReport{RequiredComplete=true,RequiredListComplete=true,NeededCount=1,RequiredUpdates=new(){item},LastReportedUtc=start.ToString("o")};
  Require(Downloaded613(report,null),"downloaded package");
  var offer=new InstalledUpdate45{Id=id,Revision=200,Downloaded613=false};
  var state=new RemoteState{SearchEnd061=now.ToString("o"),OfferedUpdates210=new(){offer}};
  Require(!Downloaded613(report,state),"newer WUA disagrees");
  offer.Downloaded613=true;item.State="NotInstalled";
  Require(Downloaded613(report,state)&&!Downloaded613(report,null),"WUA download evidence");
  offer.Revision++;
  Require(!Downloaded613(report,state),"wrong revision");
  var row=new ComputerRow(new TargetRecord{Host="phase613.invalid",Status="Completed"});
  row.SetConnection("Connected","ok");row.SetNeeded37(1,true,"WSUS");
  var target=row.Target;
  var job=new RemoteJob{OutputChannel="WSUS",InstallScope209=new()};
  Require(Automatic613(job,target)&&Green613("Success")&&Green613("WsusHealthy")&&!Green613("Needed"),"scope");
  job.Manual56=true;Require(!Automatic613(job,target),"manual priority");
  job.Manual56=false;target.Priority234=true;Require(!Automatic613(job,target),"run now");
  target.Priority234=false;
  var manualJob=new RemoteJob{Manual56=true,OutputChannel="WSUS",Steps=new(){new(){Kind="Updates"}}};
  var command=new TargetRecord{Host=row.Host,Status="Submitted"};
  Require(ManualUpdate613(manualJob,command),"competing manual install");
  command.Status="Completed";Require(!ManualUpdate613(manualJob,command),"completed manual command");
  command.Status="Running";manualJob.Steps[0].Kind="Diagnostics";
  Require(!ManualUpdate613(manualJob,command),"independent diagnostics");
  foreach(var pair in new[]{("Queued","DownloadWait"),("Connecting","DownloadWait"),("Transferring","Download"),
     ("Suspended","Pause"),("TransientError","Warning"),("Error","Error")}){
   var live=new LiveUpdateActivity{CollectedUtc=now.ToString("o"),Downloads=new(){new(){Id=id,SystemOwned=true,State=pair.Item1,Received=651,Total=1000}}};
   var activity=ClassifyActivity221(live,default,now,start)!;
   row.SetOutcome(activity.Busy?"Working":"Needed",activity.Title,new("Needed","WSUS",1),activity.Glyph);
   Require(row.DisplayOutcome51==pair.Item2&&row.CountLabel065=="1"&&row.NavigationOutcomeHint.Contains(activity.Title),"navigation "+pair.Item1);
   Require(ClassifyActivity221(live,default,now.AddSeconds(91),start)==null,"expired snapshot");
  }
  row.SetOutcome("Needed","Скачано, ожидается установка",new("Needed","WSUS",1),"InstallWait");
  Require(row.DisplayOutcome51=="InstallWait"&&row.CountLabel065=="1"&&StatusGlyph.Shape("Needed")!=StatusGlyph.Shape("Download"),"passive badge");
  row.SetOutcome("Working","Установка",new("Needed","WSUS",1),"Install");
  Require(row.DisplayOutcome51=="Install","installation did not replace stale transfer");
  row.SetOutcome("WsusHealthy","готово",new("WsusHealthy","WSUS",0));
  Require(row.DisplayOutcome51=="Success"&&row.CountLabel065=="","green transition");
 }
}
