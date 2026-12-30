using DomainConsole.Shared;

namespace DomainConsole;

public partial class MainWindow {
 static void VerifyAutomaticScenarios215(){
  CheckScenarios060();
  var now=DateTimeOffset.UtcNow;
  var series=new ClientScenario215{Started=now,Attempts=4,Operations=7,LocalFailures217=3,Scope="test",Finished=true};
  foreach(var hours in new[]{6,12,24,24}){
   ScheduleSeries(series,now,"test");
   var due=series.RetrySeriesAt;
   ScheduleSeries(series,now.AddMinutes(1),"test");
   if(due!=series.RetrySeriesAt||due<now.AddHours(hours)||due>=now.AddHours(hours).AddMinutes(1))
    throw new Exception("Repeated or unbounded retry series");
   series=NextSeries(series,due);
   if(series.Finished||series.Attempts!=0||series.Operations!=0||series.LocalFailures217!=0||series.Scope!="test"||series.RetrySeriesAt!=default)
    throw new Exception("Retry retained previous counters");
  }
  var paused=new ClientScenario215{JobId="old",Paused=true,StepStarted=now,Attempts=3,Exhaustions=2,RetrySeriesAt=now.AddHours(12),Finished=true};
  var held=paused.AfterStop259();
  if(ReferenceEquals(held,paused)||!held.Paused||held.JobId!=""||held.StepStarted!=default||
     held.Attempts!=3||held.Exhaustions!=2||held.RetrySeriesAt!=paused.RetrySeriesAt||Limits234.Minutes("stopPause")!=TimeSpan.FromMinutes(15))
   throw new Exception("Stop lost the explicit pause or retry history");
  var deadline=now+ScenarioLimit215;
  foreach(var (elapsed,next) in new[]{(0,5),(5,15),(15,30),(30,60),(60,120),(23*60,24*60),(24*60,27*60),(69*60,72*60)}){
   if(RetryAt223(now,now.AddMinutes(elapsed),deadline,0)!=now.AddMinutes(next))
    throw new Exception("WSUS scenario retry did not retain the 72-hour schedule");
  }
  if(RetryAt223(now,now,deadline,31)!=now.AddMinutes(5).AddSeconds(31)||
     ScenarioExpired215(new(){Started=now,Operations=200},now.AddHours(71))||
     !ScenarioExpired215(new(){Started=now},deadline))
   throw new Exception("WSUS retry spread or episode limit is wrong");
  var postponed=new ClientScenario215{Started=now,Attempts=2,Operations=4};
  var busy=new PollWait42("Busy","Фоновое подключение уже выполняется",10);
  DeferScenario223(postponed,now,busy.Next,busy.Message);
  if(!TransientScenarioWait223(busy)||postponed.Attempts!=2||postponed.Operations!=4||postponed.Next!=busy.Next||postponed.Detail!=busy.Message)
   throw new Exception("Waiting for a busy WSUS connection consumed a check or concealed the next time");
  if(OfferReviewHeadline225(new(){Finished=true},true)!="Проверка применимости не завершена · требуется действие"||
     OfferReviewHeadline225(new(){RetriedTimeout225=true},true)!="Повтор проверки применимости в очереди"||
     OfferReviewHeadline225(null,true)!="Ожидает проверки применимости")
   throw new Exception("The headline represented queued or exhausted offer review as an active search");
  var queued=new TargetRecord{Status="InterventionRequired",State=new(){Deferred52=true}};
  if(!ScenarioWasDeferred223(queued)||ScenarioDidWork223(queued))throw new Exception("Installer admission was counted as a search");
  queued.Status="Failed";queued.State.Deferred52=false;queued.State.UpdateOperationStarted=true;
  if(ScenarioWasDeferred223(queued)||!ScenarioDidWork223(queued))throw new Exception("An actual failed search was counted as queue waiting");
  var older=new ClientScenario215{Started=now.AddDays(-1),Finished=true,Detail="Попытки исчерпаны. Очередь занята"};
  UpgradeScenario223(older,now);
  if(older.Finished||older.Started!=now||older.Next!=now||!older.Extended223)throw new Exception("Legacy retry exhaustion could not resume");

  var bitsTimeout=new TargetRecord{Status="InterventionRequired",State=new(){Ended=now.ToString("o"),
   ManagedSource54=true,UpdateOperationStarted=true,Results=new(){new(){Kind="UpdateScan",ExitCode=1,
    Error="Ожидание передачи BITS завершено. Проверьте последнее состояние."}}}};
  if(!RepeatBitsObservation223(bitsTimeout))throw new Exception("A settled BITS observation timeout abandoned automatic recovery");
  var previouslyStopped=new ClientScenario215{Started=now.AddHours(-2),Completed217=now,Finished=true,Step=1,Kind="Error",
   Detail="Завершение прежней операции не подтверждено · Ожидание передачи BITS завершено."};
  if(!ReopenBitsScenario223(previouslyStopped,bitsTimeout,now.AddSeconds(1))||previouslyStopped.Finished||previouslyStopped.Step!=0||
     previouslyStopped.Next!=now.AddSeconds(1)||ReopenBitsScenario223(previouslyStopped,bitsTimeout,now.AddSeconds(2)))
   throw new Exception("Recovery did not reopen an existing BITS scenario exactly once");
  var delayed237=new ClientScenario215{Started=now.AddHours(-2),Completed217=now,Finished=true,Kind="Error",
   PendingJob237="original",Detail="Завершение прежней операции не подтверждено"};
  bitsTimeout.State.Id="another";bitsTimeout.State.Ended=now.AddMinutes(2).ToString("o");
  if(ReopenBitsScenario223(delayed237,bitsTimeout,now.AddMinutes(3)))throw new Exception("Wrong delayed job accepted");
  bitsTimeout.State.Id="original";
  if(!ReopenBitsScenario223(delayed237,bitsTimeout,now.AddMinutes(3)))throw new Exception("Late terminal result ignored");
  var waiting237=new ClientScenario215{Started=now,WaitingSince234=now};
  if(!ScenarioExpired215(waiting237,now+ScenarioLimit215))throw new Exception("Client delay never expires");
  waiting237.WaitingLane234="search";
  if(ScenarioExpired215(waiting237,now+ScenarioLimit215))throw new Exception("Resource queue consumed episode");
  bitsTimeout.State.StopStatus="AwaitingSafePoint";
  if(RepeatBitsObservation223(bitsTimeout))throw new Exception("An unconfirmed WUA cancellation became repeatable");
  bitsTimeout.State.StopStatus="";
  bitsTimeout.State.Results[0].Error="Результат штатного обновления не подтверждён: проверка кэша Windows Update не завершилась.";
  if(RepeatBitsObservation223(bitsTimeout))throw new Exception("An unrelated observation failure became repeatable");
  bitsTimeout.State.ObserverClosed066=true;bitsTimeout.State.StopStatus="ObserverClosed237";
  bitsTimeout.State.Error="Localized message";
  if(!RepeatBitsObservation223(bitsTimeout))throw new Exception("Observer checkpoint depends on a localized message");
  if(!BitsPolicyBlocked219(new(){Code="0x8020003e"})||
     BitsPolicyBlocked219(new(){Code="0x80072EE2"}))
   throw new Exception("BITS policy hold was confused with a transfer or connection failure");

  var download=new TargetRecord{Status="Running",State=new(){ManagedSource54=true,UpdateOperationStarted=true,WaitPhase207=UpdateWaitPhase.Download}};
  var searching=new TargetRecord{Status="Running",State=new(){ManagedSource54=true,UpdateOperationStarted=true,Stage="Поиск обновлений"}};
  var installing=new TargetRecord{Status="Running",State=new(){WaitPhase207=UpdateWaitPhase.Install}};
  var fleet=Enumerable.Repeat((download,true),397).Append((installing,true)).Append((searching,false))
   .Append((new TargetRecord{Status="SubmissionUnknown"},true))
   .Append((new TargetRecord{Status="Running",State=new(){StopStatus="Unconfirmed230"}},true)).ToList();
  if(!HasScenarioSearchSlot223(fleet)||!HasScenarioSearchSlot223(fleet.Concat(Enumerable.Repeat((searching,true),4)))||
     HasScenarioSearchSlot223(fleet.Concat(Enumerable.Repeat((searching,true),5))))
   throw new Exception("Search reservations were not isolated from 401 unrelated targets");

  var discrepancy=ScenarioRuleFor215("Discrepancy").Steps;
  if(!discrepancy.SequenceEqual(new[]{ScenarioStep215.ServerReport,ScenarioStep215.ClientState,
    ScenarioStep215.EffectiveOffers,ScenarioStep215.ServerReport})||
     ScenarioRuleFor215("Reboot").Steps.Any(step=>step!=ScenarioStep215.ClientState)||
     ScenarioRuleFor215("Error").Steps.First()!=ScenarioStep215.SearchAndReport||
     !ScenarioRuleFor215("Needed").Steps.SequenceEqual(new[]{ScenarioStep215.EffectiveOffers,ScenarioStep215.ServerReport})||
     ScenarioRuleFor215("WsusHealthy").Steps.Length!=0)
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
  if(ShouldRestart217(recovery)||!ShouldRestart217(recovery,true))throw new Exception("Service recovery setting ignored");
  recovery.Restarted217=true;
  if(ShouldRestart217(recovery,true))throw new Exception("A scenario can restart the service group twice");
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
   Restarted217=true,ReportOnly217=true,SearchJob217="search-217",Extended223=true,RetrySince223=now.AddHours(-2)};
  var roundTrip=System.Text.Json.JsonSerializer.Deserialize<ClientScenario215>(
   System.Text.Json.JsonSerializer.Serialize(checkpoint,Store.Options),Store.Options);
  if(roundTrip==null||!roundTrip.RetrySearch||!roundTrip.Restarted217||!roundTrip.ReportOnly217||
     roundTrip.SearchJob217!=checkpoint.SearchJob217||roundTrip.JobId!=checkpoint.JobId||
     roundTrip.StepStarted!=checkpoint.StepStarted||roundTrip.Next!=checkpoint.Next||
     !roundTrip.Extended223||roundTrip.RetrySince223!=checkpoint.RetrySince223)
   throw new Exception("A queued scenario or retry would be lost after restarting the console");
 }
}
