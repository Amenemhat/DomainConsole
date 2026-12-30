using System.IO;
using System.Text.Json;
using DomainConsole.Shared;

namespace DomainConsole;
public partial class MainWindow {
 void VerifyBitsRecovery187(){
  CheckAdmission231();
  const string host="bits-resume.fixture.invalid";
  var endpoint=ConnectionStore.Capture(new TargetRecord{Host=host});
  var now=DateTimeOffset.UtcNow;
  var download=new BackgroundDownload{
   Id=Guid.NewGuid().ToString(),State="Queued",Received=20,Total=100,
   LocalName=@"C:\Temp\agent.cab",RemoteName="http://wsus.fixture.invalid:8530/Content/AA/package.cab",
   SystemOwned=true,Files=1,ModifiedUtc=now.ToString("o")
  };
  var live=new LiveUpdateActivity{UseWsus=true,PolicySource="http://wsus.fixture.invalid:8530",Downloads=new(){download}};
  void Sample(DateTimeOffset at){
   live.InstallerRead221=true;live.InstallerObservedUtc221=at.ToString("o");live.InstallationEvidence="TiWorker.exe";
   live.CollectedUtc=at.ToString("o");
   RememberBits(host,endpoint,live,at);
  }
  bool Eligible()=>CanResumeBits187(endpoint,download,live,10,now);
  bool ManualEligible()=>CanResumeBits187(endpoint,download,live,10,now,manual:true);
  try{
   Sample(now.AddMinutes(-15));
   Sample(now.AddMinutes(-14));
   Sample(now.AddMinutes(-4));
   if(CanResumeBits187(endpoint,download,live,10,now.AddMinutes(-4)))throw new Exception("A gap alone authorized resume");
   Sample(now.AddMinutes(-2));
   if(CanResumeBits187(endpoint,download,live,10,now.AddMinutes(-2)))throw new Exception("Two gaps proved movement incorrectly");
   Sample(now.AddMinutes(-1));
   if(CanResumeBits187(endpoint,download,live,10,now.AddMinutes(-1)))throw new Exception("Gap counted as verified inactivity");
   ForgetBits(host);
   Sample(now.AddMinutes(-10));
   if(Eligible())throw new Exception("A single queued sample was treated as a stalled download.");
   for(int n=9;n>=1;n--)Sample(now.AddMinutes(-n));
   Sample(now.AddSeconds(-1));
   if(Eligible())throw new Exception("BITS recovery was allowed at 9:59.");
   if(!BitsResumeBlock187(endpoint,download,live,10,now).Contains("без роста байтов подтверждено"))
    throw new Exception("An early manual BITS attempt did not explain why it was skipped.");
   Sample(now);
   if(!Eligible())throw new Exception("Ten minutes of fresh identical BITS byte counts were ignored.");
   if(!HasBitsActivity187(endpoint,live,now)||HasBitsActivity187(endpoint,live,now.AddSeconds(90)))
    throw new Exception("Manual BITS continuation did not distinguish current and stale activity.");
   live.Limitation="WUA · 0x80070005";
   if(HasBitsActivity187(endpoint,live,now)||!BitsResumeBlock187(endpoint,download,live,10,now).Contains("0x80070005"))
    throw new Exception("An incomplete activity read was hidden or reused for manual BITS continuation.");
   live.Limitation="";
   live.InstallerBusy=true;
   if(Eligible())throw new Exception("BITS recovery was allowed during installation.");
   live.InstallerBusy=false;
   var duplicate=Store.Clone(download);
   duplicate.Id=Guid.NewGuid().ToString();
   live.Downloads.Add(duplicate);
   if(Eligible())throw new Exception("BITS recovery was allowed for an ambiguous file.");
   if(!ManualEligible())throw new Exception("Explicit GUID unavailable for a duplicate");
   download.Priority="Foreground";duplicate.Priority="High";duplicate.Received=8;
   if(!Leader611(download,live)||Leader611(duplicate,live))throw new Exception("Stalled dominant BITS transfer was not isolated");
   duplicate.State="Transferring";
   if(Leader611(download,live))throw new Exception("Competing movement ignored");
   duplicate.State="Queued";duplicate.Received=download.Received;download.Priority=duplicate.Priority="";
   duplicate.LocalName+=".other";
   if(!Eligible())throw new Exception("A common URL blocked an independent target");
   duplicate.LocalName=download.LocalName;duplicate.RemoteName+=".other";
   if(!Eligible())throw new Exception("A common path was treated as a confirmed duplicate");
   live.Downloads.Remove(duplicate);
   foreach(var prio in new[]{"High","Normal","Low","Foreground"}){
    var cmd=PriorityScript(download.Id,false,live.PolicySource,download.RemoteName,download.LocalName,prio);
    if(!cmd.Contains("$selectedPaused=$false")||!cmd.Contains(download.Id)||!cmd.Contains("Set-BitsTransfer -Priority "+prio))throw new Exception("Priority target lost");
   }
   download.State="Suspended";
   if(!PriorityScript(download.Id,false,live.PolicySource,download.RemoteName,download.LocalName,"Low",download.State)
     .Contains("$selectedPaused=$true"))throw new Exception("Explicitly selected paused job lost its priority control");
   if(!Eligible())throw new Exception("Manual resume was refused for an identified paused job.");
   download.State="Transferring";
   if(Eligible())throw new Exception("Moving BITS transfer was presented as recoverable.");
   download.State="Queued";
   ForgetBits(host);
   Sample(now);
   if(Eligible())throw new Exception("A connection break retained the stall timer.");
   download.CreatedUtc=now.AddHours(-4).ToString("o");
   download.ModifiedUtc=now.AddMinutes(-12).ToString("o");
   download.CreatedUtc=now.AddDays(-4).ToString("o");
   if(!OldTransfer231(download,now)||Eligible())throw new Exception("Age should prioritize sampling but cannot prove a stall");
   download.CreatedUtc=now.AddHours(-4).ToString("o");
   if(!ManualEligible()||Eligible())throw new Exception("Old native Queued evidence must admit only the manual action after a gap.");
   live.InstallerBusy=true;
   if(ManualEligible())throw new Exception("Old native Queued evidence bypassed the installer guard.");
   live.InstallerBusy=false;
   foreach(var invalid in new[]{"",now.AddMinutes(1).ToString("o"),now.AddHours(-5).ToString("o"),now.AddSeconds(-599).ToString("o")}){
    download.ModifiedUtc=invalid;
    if(!ManualEligible()||Eligible())throw new Exception("Explicit resume must bypass the age delay without weakening automatic recovery.");
   }
   download.ModifiedUtc=now.AddMinutes(-10).ToString("o");
   if(!ManualEligible())throw new Exception("Manual Queued recovery ignored exactly ten minutes on the BITS clock.");
   live.CollectedUtc=now.AddMinutes(-2).ToString("o");
   if(ManualEligible())throw new Exception("An old BITS snapshot was used for a manual action.");
   var fixture=JsonSerializer.Serialize(new{
    download.Id,download.State,download.Received,download.Total,download.RemoteName,download.LocalName,download.ModifiedUtc,
    live.PolicySource,Automatic=false,ManualJobAgeMinutes=0
   });
   var system=RemoteService.BitsSystemScript187(fixture);
   if(!system.Contains("BitsControl187")||!system.Contains("IgnoreNew")||!system.Contains("SYSTEM"))
    throw new Exception("BITS continuation lost its bounded SYSTEM entry point.");
   var activitySystem=RemoteService.BitsActivitySystemScript187();
   if(!activitySystem.Contains("BitsControl187")||!activitySystem.Contains("Microsoft.Update.Installer")||
      !activitySystem.Contains("IgnoreNew")||!activitySystem.Contains("SYSTEM"))
    throw new Exception("BITS installer preflight did not reuse the bounded SYSTEM operation.");
   File.WriteAllText(Path.Combine(Path.GetTempPath(),"bits-activity187-system.ps1"),activitySystem,new System.Text.UTF8Encoding(true));
   File.WriteAllText(Path.Combine(Path.GetTempPath(),"bits-resume187-fixture.json"),fixture);
   File.WriteAllText(Path.Combine(Path.GetTempPath(),"bits-resume187-template.ps1"),RemoteService.BitsResumeScript187("{}"));
  }finally{ForgetBits(host);}
 }
}
