using System.Text.Json;
using DomainConsole.Shared;

namespace DomainConsole;

public partial class MainWindow {
 static void VerifyClientActivity221(){
  var now=DateTimeOffset.UtcNow;
  var observed=now.AddSeconds(-5);
  var failed=now.AddMinutes(-4);
  var download=new BackgroundDownload{
   Id="c5af42a2-e43e-4e8d-92ea-e74edb6578a6",SystemOwned=true,State="Queued",Received=241,Total=1000,
   CreatedUtc=now.AddHours(-2).ToString("o"),ModifiedUtc=now.AddSeconds(-30).ToString("o")
  };
  var live=new LiveUpdateActivity{
   CollectedUtc=observed.ToString("o"),InstallerObservedUtc221=observed.ToString("o"),InstallerRead221=true,
   Downloads=new(){download},InstallationEvidence="TiWorker.exe присутствует"
  };
  ClientActivity221? Status(DateTimeOffset cpu=default,DateTimeOffset failure=default,Func<BackgroundDownload,bool>? stalled=null)=>
   ClassifyActivity221(live,cpu,now,failure==default?failed:failure,stalled);

  if(Status() is not {Busy:false,WaitingForDownload:true,Glyph:"DownloadWait"}||Status()?.Title.Contains("24")!=true)
   throw new Exception("A queued BITS job should show its current partial download without claiming that the transfer is running");
  live.InstallerBusy=true;
  live.Limitation="Очередь BITS не прочитана";
  if(Status() is not {Busy:true,Glyph:"Install",WaitingForDownload:false})
   throw new Exception("A fresh WUA observation must survive an unavailable BITS queue");
  live.InstallerObservedUtc221=now.AddMinutes(-3).ToString("o");
  if(Status()?.Glyph=="Install"||Status(failure:now.AddSeconds(-1))!=null)
   throw new Exception("Stale WUA evidence or an older snapshot replaced a newer failure");
  live.InstallerBusy=false;
  live.Limitation="";
  download.State="Transferring";
  if(Status() is not {Busy:true,Glyph:"Download"}||Status(stalled:_=>true) is not {Busy:false,Glyph:"Warning"})
   throw new Exception("An advancing and a stalled BITS transfer must have different status");
  download.State="Transferred";
  download.Received=1000;
  if(Status() is not {Busy:false,Glyph:"Info"}||Status()?.Title!= "BITS · данные переданы · установка уточняется")
   throw new Exception("A completed BITS transfer does not prove installation");
  if(Status(cpu:observed) is not {Busy:true,Glyph:"Working"})
   throw new Exception("Measured servicing activity must be distinguished from completed BITS transfer");
  download.ModifiedUtc=now.AddMinutes(-15).ToString("o");
  if(Status() is not {Busy:false,Glyph:"Info"}||Status()?.Title.Contains("процессы")!=true)
   throw new Exception("Process presence alone or an old completed transfer cannot prove installation");
  live.Downloads.Clear();
  live.InstallationEvidence="";
  live.BitsService221="StopPending";
  if(Status() is not {Busy:false,Glyph:"Warning"})throw new Exception("A pending BITS service should be visible before the old failure");
  live.CollectedUtc=now.AddMinutes(-2).ToString("o");
  if(Status()!=null)throw new Exception("An expired activity snapshot hid the last failure");
  if(!ActivityReadDue221(default,now)||!ActivityReadDue221(now.AddSeconds(-50),now)||ActivityReadDue221(now.AddSeconds(-15),now))
   throw new Exception("A regular activity check must allow the initial read and pace subsequent reads");
  using var bundle=JsonDocument.Parse("""
{"Reboot":{"Required":false},"Activity":{"InstallerRead221":true,"InstallerBusy":true}}
""");
  if(RemoteService.ReadBundledActivity221(bundle.RootElement) is not {InstallerRead221:true,InstallerBusy:true})
   throw new Exception("Normal client snapshot discarded existing installer evidence");
  using var partial=JsonDocument.Parse("""
{"Reboot":{"Required":false},"Activity":[]}
""");
  if(RemoteService.ReadBundledActivity221(partial.RootElement).Limitation.Length==0)
   throw new Exception("Malformed activity must be isolated from the reboot response");
 }

 void VerifyActivityPresentation221(){
  var target=ConnectionStore.Capture(new TargetRecord{Host="activity-fixture.invalid"});
  var row=new ComputerRow(target,"");
  var now=DateTimeOffset.UtcNow;
  var failed=now.AddMinutes(-12);
  var previous=new ClientAssessment41("Error","Прежний таймаут BITS","");
  var state=new RemoteState{Status="Failed",Ended=failed.ToString("o")};
  try{
   RememberActivity221(row.Host,target,new(){CollectedUtc=now.AddSeconds(-55).ToString("o"),InstallerObservedUtc221=now.AddSeconds(-55).ToString("o"),
    Servicing221=new(){new(123,"process-start",1)}});
   RememberActivity221(row.Host,target,new(){CollectedUtc=now.AddSeconds(-2).ToString("o"),InstallerObservedUtc221=now.AddSeconds(-2).ToString("o"),
    Servicing221=new(){new(123,"process-start",TimeSpan.TicksPerSecond)}});
   var assessment=ApplyActivity221(row,previous,state);
   if(assessment.Kind!="Working"||assessment.Glyph!="Working"||!assessment.Details.Contains(previous.Title))
    throw new Exception("The live servicing status should supersede the headline and retain the operation error");
   var healthy=new ClientAssessment41("WsusHealthy","По отчёту WSUS необходимых обновлений нет","");
   if(ApplyActivity221(row,healthy,null).Kind!="Working")
    throw new Exception("Servicing observed during a normal check was discarded without a previous error");
   RememberActivity221(row.Host,target,new(){CollectedUtc=now.AddSeconds(-1).ToString("o"),InstallerObservedUtc221=now.AddSeconds(-1).ToString("o"),
    InstallerRead221=true,Downloads=new(){new(){Id="df90723e-b1a3-4c57-b413-3d342da0db12",SystemOwned=true,State="Transferring",Received=10,Total=1000}}});
   if(ApplyActivity221(row,healthy,null) is not {Kind:"Working",Glyph:"Download"})
    throw new Exception("An actual transfer did not take priority during routine status evaluation");
   var complete=new RemoteState{Status="Completed",Ended=now.ToString("o")};
   if(ApplyActivity221(row,healthy,complete)!=healthy)
    throw new Exception("A transfer from before completion still overrode the successful operation");
   RememberActivity221(row.Host,target,new(){CollectedUtc=now.ToString("o"),InstallerObservedUtc221=now.ToString("o"),InstallerRead221=true});
   if(ApplyActivity221(row,previous,state) is not {Kind:"Error",Activity221:{Glyph:"Warning"}} quiet||
      quiet.Title==previous.Title||!quiet.Details.Contains(previous.Title))
    throw new Exception("The last failure kept the headline after a normal idle snapshot or lost its failure context");
   if(ApplyActivity221(row,healthy,null)!=healthy)throw new Exception("An idle client should retain valid WSUS readiness");
   var reboot=new ClientAssessment41("Reboot","Требуется перезагрузка","");
   if(ApplyActivity221(row,reboot,state)!=reboot)throw new Exception("Background activity hid a confirmed required reboot");
   target.AdDisabled=true;
   if(ApplyActivity221(row,previous,state)!=previous)throw new Exception("Background activity overrode disabled AD state");
  }finally{backgroundUpdates.Remove(row.Host);activityContext221.Remove(row.Host);}
 }
}
