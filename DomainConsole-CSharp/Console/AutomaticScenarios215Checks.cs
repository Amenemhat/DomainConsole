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

  var checkpoint=new ClientScenario215{Kind="Compare",Step=2,Attempts=1,Operations=3,
   Next=now.AddMinutes(2),Started=now,RetrySearch=true,StepStarted=now,JobId="run-215"};
  var roundTrip=System.Text.Json.JsonSerializer.Deserialize<ClientScenario215>(
   System.Text.Json.JsonSerializer.Serialize(checkpoint,Store.Options),Store.Options);
  if(roundTrip==null||!roundTrip.RetrySearch||roundTrip.JobId!=checkpoint.JobId||
     roundTrip.StepStarted!=checkpoint.StepStarted||roundTrip.Next!=checkpoint.Next)
   throw new Exception("A queued scenario or retry would be lost after restarting the console");
 }
}
