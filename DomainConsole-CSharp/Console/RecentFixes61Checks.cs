using System.IO;
using System.Windows;
using DomainConsole.Shared;
namespace DomainConsole;
public partial class MainWindow {
 void VerifyReportWaitReceipt170(){
  const string host="report-wait-fixture.invalid";
  var requested=DateTimeOffset.UtcNow.AddMinutes(-2);
  var search=new StepResult{Kind="UpdateScan",UpdatesFound50=0,Started=requested.AddSeconds(-30).ToString("o"),Ended=requested.AddSeconds(1).ToString("o")};
  var state=new RemoteState{Status="Completed",ManagedSource54=true,ReportRequested=true,Results=new(){search}};
  var target=new TargetRecord{Host=host,Status="Completed",State=state};
  var job=new RemoteJob{OutputChannel="WSUS",Targets=new(){target}};
  var row=new ComputerRow(target,job.Id);
  var report=new WsusReport{LastReportedUtc=requested.AddSeconds(-5).ToString("o"),NeededCount=0,RequiredComplete=true,LastSyncResult="Succeeded"};
  History.Insert(0,job);
  try{
   if(RegisterReportWait54(host,job.Id,requested.ToString("o")))throw new Exception("A wait without a report was confirmed");
   RecordReportReceipt54(host,report,"other.invalid:8530");
   var older=Store.Clone(report);older.LastReportedUtc=requested.AddMinutes(-1).ToString("o");
   RecordReportReceipt54(host,older,OverviewServer);
   if(!reportWaiting.ContainsKey(host))throw new Exception("An early report from another server or before the search confirmed the wait");

   search.UpdatesFound50=1;
   RecordReportReceipt54(host,report,OverviewServer);
   if(!reportWaiting.ContainsKey(host))throw new Exception("A pre-request report confirmed a search with installation candidates");
   search.UpdatesFound50=0;
   var incomplete=Store.Clone(report);incomplete.RequiredComplete=false;
   RecordReportReceipt54(host,incomplete,OverviewServer);
   if(!reportWaiting.ContainsKey(host))throw new Exception("An incomplete early report confirmed the wait");

   ApplyOverviewReply53(row,new(){Found=true,Report=report},OverviewServer,false);
   if(WorkState60(row,true)!=null||AssessClientCore41(row).Kind is not ("Success" or "WsusHealthy"))
    throw new Exception("A healthy report during the empty search left the active wait or warning");
   report.TaskEndedUtc=search.Ended;
   if(report.Freshness(search.Started).Contains("ещё не подтверждён"))
    throw new Exception("The confirmed report contradicts the readiness status in technical details");
   if(!RegisterReportWait54(host,job.Id,requested.ToString("o"))||reportWaiting.ContainsKey(host))
    throw new Exception("A matching report already in the cache would require another WSUS read");

   var restored=NewReportWait54(job.Id,requested.ToString("o"),OverviewServer);
   restored.Until=requested.AddSeconds(30);
   reportWaiting[host]=Store.Clone(restored);
   if(!ReconcileSavedReportWaits54()||reportWaiting.ContainsKey(host))
    throw new Exception("A saved warning survived reconciliation with the saved report");
  }finally{
   History.Remove(job);reportWaiting.Remove(host);reportCache.Remove(host);liveReports.Remove(host);
   serverReports.Remove(host);reportSeverity.Remove(host);overviewErrors.Remove(host);
   Store.Write("report-waits.json",reportWaiting);
  }
 }
 void VerifyReportAfterReboot203(){
  const string host="reboot-report.fixture.invalid";
  var now=DateTimeOffset.UtcNow;
  string ended=now.AddMinutes(-11).ToString("o");
  var state=new RemoteState{SchemaVersion=28,ManagedSource54=true,ReportRequested=true,Ended=ended,
   Status="AwaitingReboot",RebootRequired=true,InstalledCount38=1};
  var target=new TargetRecord{Host=host,Status=state.Status,State=state};
  var install=new RemoteJob{OutputChannel="WSUS",Targets=new(){target},Steps=new(){new(){Kind="Updates"}}};
  var row=new ComputerRow(target,install.Id);
  History.Insert(0,install);
  try{
   reportWaiting[host]=NewReportWait54(install.Id,ended,OverviewServer);
   if(ShouldWaitReport(state,install)||CurrentReportWait61(host)!=null||CanTriggerReportRecovery(install,host))
    throw new Exception("Pre-reboot request retained a report wait or triggered automatic recovery");
   var report=new WsusReport{LastReportedUtc=now.ToString("o")};
   if(CompleteReportWait54(host,report,OverviewServer,now,now))
    throw new Exception("A report before reboot confirmed the installation");
   ExpireReportWaits61();
   if(reportWaiting.ContainsKey(host))throw new Exception("Pre-reboot wait was not retired on an ordinary tick");
   reportWaiting[host]=NewReportWait54(install.Id,ended,OverviewServer);
   if(!ReconcileSavedReportWaits54()||reportWaiting.ContainsKey(host))
    throw new Exception("Restored pre-reboot wait survived startup reconciliation");

   maintenancePlans[host]=new(){Host=host,JobId=install.Id};
   var bootBefore=now.AddHours(-2).ToString("o");
   ReconcilePlan44(host,install.Id,new(){State=state,BootUtc=bootBefore});
   var work=WorkState60(row,true);
   if(work is not {Reboot:true,Busy:false}||maintenancePlans[host].BootUtc!=bootBefore)
    throw new Exception("The reboot stage lost its visual priority or boot baseline");
   Criterion45 ReportCriterion()=>Criteria45.Build(new("Reboot","",""),report,new(true,true,ended,new[]{"WUA"},""),
    state,false,"",1,false,"",bootBefore)[1];
   var overview=ReportCriterion();
   if(overview.Tone!="Info"||!overview.Text.Contains("после перезагрузки"))
    throw new Exception("Report criterion does not explain the deferral");
   report.FailedCount=1;
   var failedReport=ReportCriterion();
   if(failedReport.Tone!="Error"||!failedReport.Text.Contains("после перезагрузки"))
    throw new Exception("Deferred reporting hid a confirmed WSUS error");
   report.FailedCount=0;
   ReconcileRebootState(state,new(){BootUtc=bootBefore,Required=false,CollectedUtc=now.ToString("o")});
   if(state.Status!="AwaitingReboot")throw new Exception("Same-boot flags completed an installation that required a reboot");
   ObserveRebootCheckpoint51(host,new(){BootUtc=now.AddMinutes(-15).ToString("o"),Required=false,CollectedUtc=now.ToString("o")});
   if(maintenancePlans[host].Phase!="Ожидается перезагрузка")
    throw new Exception("A boot before installation was accepted as the post-install restart");
   var afterBoot=new RebootSnapshot{BootUtc=now.AddMinutes(-2).ToString("o"),Required=false,CollectedUtc=now.ToString("o")};
   ReconcileRebootState(state,afterBoot);
   ObserveRebootCheckpoint51(host,afterBoot);
   if(maintenancePlans[host].Phase!=PostBootReadinessPhase||!maintenancePlans[host].SearchAfterBoot49)
    throw new Exception("The confirmed restart did not reach the post-boot readiness checkpoint");
   if(state.Status!="VerifiedAfterReboot"||ShouldWaitReport(state,install))
    throw new Exception("Old installation report reopened when a new boot was verified");

   var scan=new RemoteJob{OutputChannel="WSUS",Steps=new(){new(){Kind="UpdateScan"}}};
   var scanState=new RemoteState{SchemaVersion=28,ManagedSource54=true,ReportRequested=true,Status="Completed"};
   var scanTarget=new TargetRecord{Host=host,Status=scanState.Status,State=scanState};
   scan.Targets.Add(scanTarget);
   History.Insert(0,scan);
   try{
    if(!ShouldWaitReport(scanState,scan)||RegisterReportWait54(host,scan.Id,now.ToString("o"))||
       CurrentReportWait61(host)?.Id!=scan.Id||!CompleteReportWait54(host,report,OverviewServer,now,now))
     throw new Exception("The post-boot control search lost its own report wait");
   }finally{History.Remove(scan);}
  }finally{
   History.Remove(install);reportWaiting.Remove(host);maintenancePlans.Remove(host);SaveMaintenance();
   Store.Write("report-waits.json",reportWaiting);
  }
 }
 void VerifyRecentFixes61(){
  VerifyReportWaitReceipt170();VerifyReportAfterReboot203();VerifyReportOutput213();
  var branchRow61=new ComputerRow(new(){Host="branch61.invalid"});var branch61=new OuBranchState("fixture","fixture",new(){branchRow61});int branchChanges61=0;branch61.PropertyChanged+=(s,e)=>branchChanges61++;
  branch61.Refresh(new());branch61.Refresh(new());if(branchChanges61!=0)throw new Exception("Unchanged branch broadcasts repaint notifications");
  branchRow61.Selected=true;branch61.Refresh(new(){branchRow61.Host});if(branch61.Selected!=true||!branch61.Busy||branchChanges61==0)throw new Exception("Branch selection/activity change not announced");
  string waitId61=Guid.NewGuid().ToString();
  var parts=new List<(string Title,string Body)>{("Главное","Результат"),("Требуется клиенту","К установке: 0"),("Технические сведения · источник и актуальность","WSUS: server"),("Техническая статистика · все обновления","Установлено: 5"),("Актуальность снимка","Сохранено вчера"),("Последнее чтение WSUS","Клиент не найден")};
  foreach(bool omit in new[]{false,true}){
   var compact=LogViewer.CompactSections61(parts,omit);
   if(compact.Count(p=>p.Title=="Технические подробности")!=1||compact.Any(p=>p.Title=="Актуальность снимка")||compact.Any(p=>p.Title=="Главное")==omit||!compact.Last().Body.Contains("Клиент не найден"))throw new Exception("Compact metadata differs across viewers");
   var viewer=new LogViewer{OmitMain46=omit,Text=string.Join("\n\n",parts.Select(p=>"## "+p.Title+"\n"+p.Body))};viewer.SetExpanded("Технические подробности",true);
   if(!viewer.VisibleText().Contains("Клиент не найден")||!viewer.VisibleText().Contains("WSUS: server"))throw new Exception("Compacted metadata lost copyable content");
   var output=new List<(string Title,string Body)>{("Вывод команды","one line"),("Сбор диагностики","diagnostic"),
    ("Технический журнал · преобразование ETL","etl"),("Технические подробности · вывод операции","raw"),
    ("Предыдущее обслуживание","previous"),("Технические сведения",new string('x',5000))};
   var visible=LogViewer.CompactSections61(output,omit);
   if(visible.Count!=4||!visible.Take(3).SequenceEqual(new[]{output[0],("Вывод операции","raw"),output[4]})||
      visible[^1].Title!="Технические подробности"||!visible[^1].Body.Contains(output[^1].Body)||
      !visible[^1].Body.Contains("Сбор диагностики\ndiagnostic")||
      !visible[^1].Body.Contains("Технический журнал · преобразование ETL\netl"))
    throw new Exception("Raw output changed or long metadata produced a separate group");
  }
  var separate=new List<(string Title,string Body)>{("Технические сведения","source A"),("Вывод команды","A"),("Технические сведения","source B")};
  var separateSources=LogViewer.CompactSections61(separate,false);
  if(separateSources.Count!=2||separateSources[0]!=("Вывод команды","A")||
     separateSources[1]!=("Технические подробности","Технические сведения\nsource A\n\nТехнические сведения\nsource B"))
   throw new Exception("Technical summaries lost the boundaries between sources");
  var cache=new CachedWsusReport{Found=true,Report=new(){LastSyncResult="Succeeded",NeededCount=0},LookupError53="Клиент не найден при последнем чтении",LookupUtc53=DateTimeOffset.UtcNow.ToString("o")};
  string report=CachedReportText(cache);
  int warningPosition=report.IndexOf(cache.LookupError53,StringComparison.Ordinal);
  int cachedCountPosition=report.IndexOf("К установке по отчёту без подтверждённой даты: ≥ 0",StringComparison.Ordinal);
  if(warningPosition<0||cachedCountPosition<=warningPosition||warningPosition!=report.LastIndexOf(cache.LookupError53,StringComparison.Ordinal))
   throw new Exception("Cached zero hides latest lookup warning");
  var selected=ComputerGrid.SelectedItem;var tab=MainTabs.SelectedItem;var recent=recentHosts.ToList();var pinned=workHosts.ToList();int oldLimit=recentLimit;var overview=overviewRun61;bool running=overviewRunning;int theme=Theme.Current;
  var rows=Enumerable.Range(0,8).Select(i=>new ComputerRow(new(){Host="recent61-"+i+".invalid",Name="RECENT61-"+i})).ToList();
  var stale=new RemoteJob{Targets=new(){new(){Host=rows[7].Host,Status="Running",State=new(){Status="Running",Updated=DateTimeOffset.UtcNow.AddDays(-2).ToString("o")}}}};
  foreach(var row in rows)Computers.Add(row);History.Insert(0,stale);
  try{
   recentHosts.Clear();recentHosts.AddRange(rows.Take(6).Select(r=>r.Host));workHosts.Clear();recentLimit=5;
   RefreshRecent();if(RecentComputers.Count(r=>rows.Contains(r))!=5||RecentComputers.Contains(rows[7]))throw new Exception("Historical running target bypassed recent limit");
   stale.Targets[0].State!.Updated=DateTimeOffset.UtcNow.ToString("o");if(WorkState60(rows[7],false)?.Busy!=false||ActiveRecent61().Contains(rows[7].Host))throw new Exception("Unconfirmed restored state animates as live");
   var completed61=new RemoteJob{OutputChannel=stale.OutputChannel,Targets=new(){new(){Host=rows[7].Host,Status="Completed",State=new(){Status="Completed"}}}};History.Insert(0,completed61);try{if(WorkState60(rows[7],false)!=null)throw new Exception("Old unknown Running overrides newer completion");}finally{History.Remove(completed61);}
   workHosts.Add(rows[6].Host);RefreshRecent();if(!RecentComputers.Contains(rows[6])||rows[6].RecentReason61!="Закреплён вручную")throw new Exception("Pinned exception is not explicit");
   reportWaiting[rows[0].Host]=new(){Id=waitId61,Server54=OverviewServer,Next=DateTimeOffset.UtcNow.AddHours(1),Until=DateTimeOffset.UtcNow.AddSeconds(-1)};
   var criterion=new Criterion45("report","old","Success","Success",new());
   var expired=QueueCriterion52(rows[0],criterion,null);
   if(expired.Tone!="Warning"||!expired.Text.Contains("задерживается")||WorkState60(rows[0],true)?.Busy!=false)throw new Exception("Deadline needs a background tick to expire");
   bool paused=TransportBudget41.Paused;try{TransportBudget41.Paused=true;ExpireReportWaits61();ExpireReportWaits61();if(!reportWaiting[rows[0].Host].TimeoutRecorded61||AllEvents32(rows[0].Host).Count(e=>e.Operation36=="report-delay54|"+waitId61&&e.Text=="Отчёт WSUS задерживается")!=1)throw new Exception("Paused deadline missing or repeated in history");if(WorkState60(rows[0],true)?.Text.Contains("не получен за 10 минут")!=true)throw new Exception("Pause hides expired deadline");}finally{TransportBudget41.Paused=paused;}
   if(AssessClientCore41(rows[0]).Kind!="Warning")throw new Exception("Expired wait did not reach shared status");
   reportWaiting[rows[0].Host].Requested54=DateTimeOffset.UtcNow.AddMinutes(-10);
   RecordReportReceipt54(rows[0].Host,new(){LastReportedUtc=DateTimeOffset.UtcNow.AddMinutes(-20).ToString("o")},OverviewServer);
   if(!reportWaiting.ContainsKey(rows[0].Host))throw new Exception("Reading an old report now completed waiting");
   RecordReportReceipt54(rows[0].Host,new(){LastReportedUtc=DateTimeOffset.UtcNow.ToString("o")},OverviewServer);
   if(reportWaiting.ContainsKey(rows[0].Host)||!AllEvents32(rows[0].Host).Any(e=>e.Operation36=="report-late61|"+waitId61&&e.Text=="Получен отчёт WSUS после срока ожидания"))throw new Exception("Late report did not close waiting with a distinct event");
   reportWaiting[rows[0].Host]=new(){Id=waitId61,Server54=OverviewServer,Next=DateTimeOffset.UtcNow.AddHours(1),Until=DateTimeOffset.UtcNow.AddMinutes(5)};
   if(AssessClientCore41(rows[0]).Kind!="ReportPending")throw new Exception("Report waiting is presented as full success");
   reportCache[rows[0].Host]=cache;cache.Server=OverviewServer;liveReports.Add(rows[0].Host);
   if(!CurrentReportText41(rows[0]).Contains("Клиент не найден при последнем чтении"))throw new Exception("Live cache hides failed later lookup");
   overviewRun61=new(){Server=OverviewServer,Phase="WSUS: уточнение одобрений",Total=400,Processed=120,Missing=3,Errors=2};overviewRunning=true;RenderOverview61();
   if(!OverviewBusy61.IsIndeterminate||OverviewBusy61.Visibility!=Visibility.Visible||!OverviewProgress.Text.Contains("120 / 400")||!OverviewDetailsText61().Contains("не найдено: 3"))throw new Exception("Overview progress/counts missing");
   OverviewDetails61_Click(this,new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));var detailsWindow61=overviewWindow61;
   try{OverviewDetails61_Click(this,new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));if(overviewWindow61!=detailsWindow61)throw new Exception("Overview click duplicates windows");overviewRun61.Processed=130;RenderOverview61();if(overviewText61?.Text.Contains("Обработано: 130 из 400")!=true)throw new Exception("Open overview details stopped updating");}finally{detailsWindow61?.Close();}
   ComputerGrid.SelectedItem=rows[0];MainTabs.SelectedItem=WsusTab;ShowCurrent();
   Needed37_Click(new System.Windows.Controls.Button{DataContext=rows[0]},new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
   if(!WsusServerOutput.Text.Contains("Клиент не найден при последнем чтении"))throw new Exception("Opening required updates hides failed last lookup");
   WsusServerOutput.SetExpanded("Технические подробности",true);
   UpdateLayout();Dispatcher.Invoke(()=>{},System.Windows.Threading.DispatcherPriority.ContextIdle);UpdateLayout();
   foreach(int color in new[]{0,1,2}){Theme.Apply(color,false);foreach(var size in new[]{(1000d,640d),(1920d,1080d)})CaptureContent38("recent61-"+color+"-"+size.Item1,size.Item1,size.Item2);}
   overviewRunning=false;RenderOverview61();if(OverviewBusy61.IsIndeterminate||OverviewBusy61.Visibility!=Visibility.Collapsed)throw new Exception("Completed overview still animates");
   File.WriteAllText(Path.Combine(Path.GetTempPath(),"ui-recent61.txt"),"PASS metadata in all viewers; preserve raw logs; failed last lookup; stale recent exclusion and pin; deadline without background tick; overview busy/completion; three themes/two sizes");
  }finally{
   reportWaiting.Remove(rows[0].Host);reportCache.Remove(rows[0].Host);liveReports.Remove(rows[0].Host);History.Remove(stale);foreach(var row in rows){Computers.Remove(row);criteria45.Remove(row.Host);}recentHosts.Clear();recentHosts.AddRange(recent);workHosts.Clear();workHosts.AddRange(pinned);recentLimit=oldLimit;overviewRun61=overview;overviewRunning=running;RenderOverview61();Theme.Apply(theme,false);ComputerGrid.SelectedItem=selected;MainTabs.SelectedItem=tab;RefreshRecent();ShowCurrent();
  }
 }
 void VerifyReportOutput213(){
  const string jobId="report213";
  const string first="Платформа Defender KB4052623";
  const string second="Сигнатуры Defender KB2267602";
  var state=new RemoteState{Started="2026-01-03T11:23:00Z",Ended="2026-01-03T11:33:00Z",Status="AwaitingReboot",HasUpdateSteps=true,
   UpdateOperationStarted=true,ReportDeferredForReboot203=true,RebootEvidence=new(){Required=true,Sources=new(){"Windows Update API","RebootPending (CBS)"}},
   Results=new(){new(){Name="WSUS · проверка и запрос отчёта",Kind="UpdateScan"}}};
  var data=new PollResult{State=state,Updates=new(){new(){Title=first,ResultCode=2},new(){Title=second,ResultCode=2}},
   Files=new(){new(){Name="runner.log",Body="x Этап завершён: Установка · "+first+"; секунд: 124\nx Этап завершён: Не удалось обновить снимок BITS · "+second+"; секунд: 316"},
    new(){Name="step-1-bits-observation.out",Body="[]\n[]"}}};
  var present=PresentResult("output213.fixture.invalid",data)+MaintenanceText(new(){JobId=jobId,Phase="Ожидается перезагрузка",
   Detail="Связь восстановлена; проверяем результат прежнего задания.",Install=true},jobId,state.Status,true)+
   ReportRecoveryText(new(){Done=true,TriggerId=jobId,Phase="Автоматическая очистка не запущена"},jobId,true);
  var compact=LogViewer.CompactSections61(LogViewer.Sections(ResultPresentation36.Format(present)),true);
  if(compact.Count!=2||compact[0].Title!="Результаты обновлений"||compact[1].Title!="Технические подробности"||
     !compact[0].Body.Contains(first)||!compact[0].Body.Contains(second)||!compact[0].Body.Contains("RebootPending (CBS)")||
     !compact[1].Body.Contains("316 сек · не получен")||!compact[1].Body.Contains("0x00000000")||
     compact.Any(section=>section.Body.Contains("[]")||section.Body.Contains("проверяем результат прежнего задания")||section.Body.Contains("циклов: 0")))
   throw new Exception("The WSUS install report hid current results or retained duplicate and empty technical entries");
  var viewer=new LogViewer{Text=present,OmitMain46=true};
  viewer.SetExpanded("Технические подробности",true);
  string copied=viewer.VisibleText();
  if(!copied.Contains(first)||!copied.Contains("Результаты шагов")||copied.Contains("[step-1-bits-observation.out]"))
   throw new Exception("Technical notes or update outcomes were missing from copyable output");

  const string legacyJournals="## Технический журнал · преобразование ETL\nwinupdate.etl: 12 записей"+
   "\n\n## План обслуживания\nОжидается отчёт WSUS"+
   "\n\n## Технический журнал · локальные события отчётности\nReportingEvents.log: 5 записей"+
   "\n\n## Технический журнал · WSUS и HTTPERR\nHTTPERR: 2 записи"+
   "\n\n## Технические подробности · преобразование ETL\nwinupdate.etl: 12 записей"+
   "\n\n## Технический журнал\nВремя диагностики: 20:57";
  var legacyViewer=new LogViewer{Text=legacyJournals};
  legacyViewer.SetExpanded("Технические подробности",true);
  string legacyCopy=legacyViewer.VisibleText();
  var legacy=LogViewer.CompactSections61(LogViewer.Sections(legacyJournals),false);
  if(!legacy.Select(section=>section.Title).SequenceEqual(new[]{"План обслуживания","Технические подробности"})||
     !legacy[^1].Body.Contains("Преобразование ETL\nwinupdate.etl: 12 записей")||
     legacy[^1].Body.Split("winupdate.etl: 12 записей").Length!=2||
     !legacyCopy.Contains("ReportingEvents.log: 5 записей")||!legacyCopy.Contains("HTTPERR: 2 записи")||
     !legacyCopy.Contains("Время диагностики: 20:57"))
   throw new Exception("Legacy ETL and delivery diagnostics escaped or duplicated the unified technical section");

  var outputs=LogViewer.CompactSections61(LogViewer.Sections(
   "## Вывод команды\n[step-1-bits-observation.out]\n[]\n[step-1.out] · Шаг 1 · stdout\n[]\n[]\n"+
   "[step-2-bits-observation.out]\n[{\"State\":\"TransientError\"}]\n[step-2-bits-observation.err]\n0x80070020"),false);
  if(outputs.Count!=2||outputs[0].Body!="[step-1.out] · Шаг 1 · stdout\n[]\n[]"||
     !outputs[^1].Body.Contains("TransientError")||!outputs[^1].Body.Contains("0x80070020"))
   throw new Exception("Empty BITS suppression damaged real diagnostics or literal command output");

  var reboot=new ClientAssessment41("Reboot","Установка успешна","");
  if(SeparateWsusOutcome213("Нужна перезагрузка · WSUS · проверка и запрос отчёта",reboot).Length>0||
     SeparateWsusOutcome213("Нужна перезагрузка\nПроверьте ошибку выполнения",reboot)!="Проверьте ошибку выполнения"||
     SeparateWsusOutcome213("Ошибка · 0x80070020",reboot)!="Ошибка · 0x80070020")
   throw new Exception("Repeated reboot summary suppressed an independent error or recommendation");

  var server=new WsusReport{NeededCount=1,RequiredComplete=true,RequiredListComplete=true,LastSyncResult="Succeeded",
   RequiredUpdates=new(){new(){Title=first,Id="package-213",Revision=200,State="NotInstalled"}}};
  var report=LogViewer.CompactSections61(LogViewer.Sections(server.Format("fixture.invalid","")),false);
  if(report[^1].Title!="Технические подробности"||!report[^1].Body.Contains("package-213")||
     report.Take(report.Count-1).Any(section=>section.Body.Contains("package-213")||section.Body.Contains("скачано: 0"))||
     report.Any(section=>section.Body.Contains("Клиент: \n")))
   throw new Exception("The separate WSUS report placed package metadata or empty counters in its summary");
 }

}
