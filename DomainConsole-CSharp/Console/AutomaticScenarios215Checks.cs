using DomainConsole.Shared;

namespace DomainConsole;

public partial class MainWindow {
 static void VerifyAutomaticScenarios215(){
  var now=DateTimeOffset.UtcNow;
  foreach(var (attempt,minutes) in new[]{(1,2),(2,5),(3,15)}){
   if(RetryAt215(attempt,now)!=now.AddMinutes(minutes))
    throw new Exception("WSUS scenario retry did not retain the correct deadline");
  }
  if(RetryAt215(4,now)!=null||ScenarioExpired215(new(){Started=now,Operations=11},now)||
     !ScenarioExpired215(new(){Started=now,Operations=12},now)||
     !ScenarioExpired215(new(){Started=now.AddHours(-1)},now))
   throw new Exception("WSUS scenario escaped its retry or episode limit");

  var discrepancy=ScenarioRuleFor215("Discrepancy").Steps;
  if(!discrepancy.SequenceEqual(new[]{ScenarioStep215.ServerReport,ScenarioStep215.ClientState,
    ScenarioStep215.EffectiveOffers,ScenarioStep215.ServerReport})||
     ScenarioRuleFor215("Reboot").Steps.Any(step=>step!=ScenarioStep215.ClientState)||
     ScenarioRuleFor215("Needed").Steps.Length!=0||ScenarioRuleFor215("WsusHealthy").Steps.Length!=0)
   throw new Exception("A WSUS status was mapped to an unsafe or incomplete workflow");

  var search=new TargetRecord{Status="Failed",State=new(){Ended=now.ToString("o"),
   Error="Превышен срок поиска. Завершение операции WUA подтверждено."}};
  if(!CanRepeatSearch215(search))throw new Exception("A settled WUA search timeout lost automatic retry");
  search.Status="Running";
  if(CanRepeatSearch215(search))throw new Exception("Retry accepted while WUA remains active");
  search.Status="Failed";search.State.Error="WUA не принял отмену";
  if(CanRepeatSearch215(search))throw new Exception("Retry accepted an unconfirmed WUA timeout");

  string requested=now.ToString("o");
  const string server="wsus.fixture.invalid:8530";
  if(!NeedsScenarioReportWait215("run-215",requested,null,server)||
     NeedsScenarioReportWait215("run-215","",null,server))
   throw new Exception("Interrupted report tracking did not require a recorded request");
  var newerWait=new ReportWait30{Id="newer",Server54=server,Requested54=now.AddMinutes(1)};
  var stoppedWait=new ReportWait30{Id="run-215",Server54=server,Stopped=true,Requested54=now};
  if(NeedsScenarioReportWait215("run-215",requested,newerWait,server)||
     NeedsScenarioReportWait215("run-215",requested,stoppedWait,server))
   throw new Exception("Restored scenario overwrote a newer or manually stopped report wait");

  var recovery=new ClientScenario215{LocalFailures217=1};
  if(ShouldRestart217(recovery))throw new Exception("The first local failure forced a service restart");
  recovery.LocalFailures217=2;
  if(!ShouldRestart217(recovery))throw new Exception("Repeated local failure did not admit group recovery");
  recovery.Restarted217=true;
  if(ShouldRestart217(recovery))throw new Exception("A scenario can restart the service group twice");
  if(!ScenarioRuleFor215("Unknown").Steps.Contains(ScenarioStep215.SearchAndReport)||
     !ScenarioRuleFor215("Error").Steps.Contains(ScenarioStep215.SearchAndReport))
   throw new Exception("An unclassified failure has no control search");
  var id=Guid.NewGuid();
  var state=new RemoteState{ManagedSource54=true,SearchCompleted217=true,ReportRequestedUtc54=now.ToString("o")};
  var report=new WsusReport{ComputerTargetId209=id.ToString(),NeededCount=2,LastReportedUtc=now.AddMinutes(-1).ToString("o")};
  if(!CompletedScenarioSearch217(state)||FreshScenarioReport217(report,state,id,now))
   throw new Exception("An old report completed a successful control search");
  report.LastReportedUtc=now.ToString("o");
  if(!FreshScenarioReport217(report,state,id,now)||FreshScenarioReport217(report,state,Guid.NewGuid(),now))
   throw new Exception("Fresh report receipt was not bound to the same WSUS client");
  state.SearchCompleted217=false;
  state.Results.Add(new(){Kind=ReportStep217,ExitCode=0});
  if(CompletedScenarioSearch217(state))throw new Exception("A report request alone was mistaken for a search");
  var script=AutomaticRestartScript217();
  if(RecoveryServices217.Length!=4||RecoveryServices217.Any(service=>!script.Contains("'"+service+"'"))||
     script.Contains("Stop-Process",StringComparison.Ordinal)||script.Contains("Set-Service",StringComparison.Ordinal))
   throw new Exception("Grouped restart left its allowlist or changes client configuration");
  System.IO.File.WriteAllText(System.IO.Path.Combine(System.IO.Path.GetTempPath(),"restart-group217.ps1"),
   script,new System.Text.UTF8Encoding(true));

  var checkpoint=new ClientScenario215{Kind="Compare",Step=2,Attempts=1,Operations=3,
   Next=now.AddMinutes(2),Started=now,RetrySearch=true,StepStarted=now,JobId="run-215",
   Restarted217=true,ReportOnly217=true,SearchJob217="search-217"};
  var roundTrip=System.Text.Json.JsonSerializer.Deserialize<ClientScenario215>(
   System.Text.Json.JsonSerializer.Serialize(checkpoint,Store.Options),Store.Options);
  if(roundTrip==null||!roundTrip.RetrySearch||!roundTrip.Restarted217||!roundTrip.ReportOnly217||
     roundTrip.SearchJob217!=checkpoint.SearchJob217||roundTrip.JobId!=checkpoint.JobId||
     roundTrip.StepStarted!=checkpoint.StepStarted||roundTrip.Next!=checkpoint.Next)
   throw new Exception("A queued scenario or retry would be lost after restarting the console");
 }
}
