using System.Net;
using System.Net.Sockets;
using System.Windows;
using System.Windows.Controls;
using DomainConsole.Shared;
namespace DomainConsole;
public sealed record ClientAssessment41(string Kind,string Title,string Details){
 public UpdateWaitPhase Wait613 {get;init;}
 public string? StageGlyph613 {get;init;}
 public ClientActivity221? Activity221 {get;init;}
 public bool InstallationSucceeded51 {get;init;}
 public string HeadlineTone51=>InstallationSucceeded51?"Success":Activity221 is {Glyph:"Error"}?"Error":Activity221 is {Glyph:"Warning" or "Pause"}?"Warning":Activity221!=null?"Info":Tone;
 public string Tone=>Kind switch{"Success" or "WsusHealthy"=>"Success","Reboot"=>"Reboot","Error" or "SyncError"=>"Error","Needed" or "Working" or "ReportPending"=>"Info","Stale"=>"Stale","Unknown" or "WsusIncomplete"=>"Unknown",_=>"Warning"};
 public string Glyph=>StageGlyph613??Activity221?.Glyph??(Kind switch{"Success" or "WsusHealthy"=>"Success","Error" or "SyncError"=>"Error","Reboot"=>"Reboot","Working"=>"Working","Needed" or "ReportPending"=>"Info","Stale"=>"Stale","Unknown" or "WsusIncomplete"=>"Unknown",_=>"Warning"});
}
public static class ClientReadiness41 {
 public static string IPv4(string value){if(!IPAddress.TryParse(value,out var ip))return "";if(ip.IsIPv4MappedToIPv6)ip=ip.MapToIPv4();return ip.AddressFamily==AddressFamily.InterNetwork?ip.ToString():"";}
 public static bool NeedsClientDiagnosis(string kind)=>kind is "Error" or "SyncError" or "Reboot" or "Discrepancy" or "NoWsus" or "Stale";
 public static ClientAssessment41 Evaluate(WsusReport? report,bool saved,bool found,RebootView40 reboot,RemoteState? state,bool active,bool searched,int? remaining,string searchAt,string error,DateTimeOffset now,int hours,string boot=""){
  string dates=report==null?"":"Отчёт WSUS: "+Display36.Date(report.LastReportedUtc)+" · "+ReportPresentation35.AgeAt41(report.LastReportedUtc,now);
  ClientAssessment41 Result(string k,string title,string detail)=>new(k,title,detail+(dates.Length>0?"\n"+dates:""));
  if(active){string concern=report?.FailedCount>0?"Ошибок по отчёту WSUS: "+report.FailedCount:report!=null&&ReportPresentation35.Tone(report.LastReportedUtc,now,hours)!="Success"?"Отчёт WSUS устарел":"";if(reboot.Required==true)concern+=(concern.Length>0?"\n":"")+"Требуется перезагрузка";return Result("Working",state?.Stage.Length>0?state.Stage:"Выполняется задание",concern);}
  if(reboot.Required==true){
   bool installed45=(state?.Status is "Completed" or "AwaitingReboot" or "RebootScheduled" or "VerifiedAfterReboot")&&state.Results.Any(x=>(x.Kind=="Updates"||x.Kind=="UpdateScan"&&state.InstalledCount38>0)&&x.ExitCode==0&&DateTimeOffset.TryParse(x.Ended,out _))==true&&state.InstalledCount38>0;
   return Result("Reboot",installed45?"Установка успешна":reboot.Title,reboot.Details+(report?.FailedCount>0?"\nОшибок по сохранённому отчёту WSUS: "+report.FailedCount:"")+(state?.Status is "Failed" or "CompletedWithErrors" or "InterventionRequired"?"\nЕсть ошибка задания; подробности в критерии обновлений":"")) with {InstallationSucceeded51=installed45};
  }
  if(report!=null&&Criteria45.Resolved45(report,state)&&state?.Status is "Completed" or "VerifiedAfterReboot")return Result("Warning","Ожидается отчёт WSUS после успешной установки","Прежняя ошибка сопоставлена с успешной установкой того же обновления; серверное подтверждение ещё не получено");
  if(state?.Status=="Failed"&&ResultPresentation36.IdentityReadiness(state.Error) is string readiness)return Result("Warning",readiness,"Перерегистрацию можно повторить после устранения указанной причины");
  if(state is {StopStatus:"Forced",Ended.Length:>0})
   return Result("Error","Исполнитель завершён принудительно · результат Windows Update неизвестен",
    "Последний этап · "+state.Stage+" · "+Display36.Date(state.Ended));
  if(state?.Status is "Failed" or "CompletedWithErrors" or "InterventionRequired" or "SubmissionUnknown")return Result("Error","Ошибка · "+ResultPresentation36.BriefFailure(state.Error.Length>0?state.Error:ComputerRow.StatusText(state.Status)),"Проверьте причину в журнале задания"+(reboot.Required==true?"\nТребуется перезагрузка · "+reboot.Details:""));
  if(report!=null&&found&&ReportPresentation35.Tone(report.LastReportedUtc,now,hours)!="Success"&&reboot.Expired)return Result("Unknown","Текущее состояние не подтверждено",reboot.Details+"\nПо прежнему отчёту к установке: "+(report.NeededCount?.ToString()??"?"));
  if(report?.FailedCount>0)return Result("Error","Ошибок по отчёту WSUS: "+report.FailedCount,"Откройте причины в отчёте WSUS"+(reboot.Required==true?"\nТребуется перезагрузка · "+reboot.Details:""));
  if(report?.LastSyncResult is "Failed" or "FailedWithErrors")return Result("SyncError","Последний поиск WSUS завершился с ошибкой","Поиск: "+Display36.Date(report.LastSyncUtc)+" · выполните диагностику связи с WSUS");
  if(reboot.Required==true)return Result("Reboot",reboot.Title,reboot.Details+(report==null?"\nОтчёт WSUS не получен":ReportPresentation35.Tone(report.LastReportedUtc,now,hours)!="Success"?"\nОтчёт WSUS устарел":""));
  if(report==null)return Result("Unknown","Отчёт WSUS не получен","Прочитайте данные сервера WSUS");
  if(!found)return Result("NoWsus","Клиент не найден в WSUS","Проверьте регистрацию клиента");
  if(ReportPresentation35.Tone(report.LastReportedUtc,now,hours)!="Success")return Result("Stale","Отчёт WSUS устарел или время некорректно","Проверьте дату отчёта и доставку отчётности");
  if(report.InstalledPendingRebootCount>0&&
     !Criteria45.Newer(boot,report.LastReportedUtc)&&
     !(reboot.Required==false&&Criteria45.Newer(reboot.Stamp,report.LastReportedUtc)))
   return Result("Reboot","По отчёту WSUS ожидается перезагрузка","Проверьте флаги на клиенте перед перезагрузкой");
  bool comparable=searched&&report.RequiredComplete&&report.RequiredError.Length==0&&report.ApprovedUnknownCount==0&&DateTimeOffset.TryParse(searchAt,out var scanTime)&&scanTime<=now.AddMinutes(1)&&now-scanTime<=TimeSpan.FromHours(hours)&&(!DateTimeOffset.TryParse(boot,out var bootTime)||scanTime>=bootTime);
  if(comparable&&remaining.HasValue&&remaining!=report.NeededCount){if(Criteria45.Newer(searchAt,report.LastReportedUtc))return Result("ReportPending","Поиск клиента: "+remaining+" · ожидается подтверждение WSUS","Серверный счётчик "+report.NeededCount+" относится к более раннему отчёту; поиск клиента: "+Display36.Date(searchAt));return Result("Discrepancy","Данные клиента и WSUS расходятся","Поиск клиента: "+remaining+" · "+Display36.Date(searchAt)+"; WSUS: "+report.NeededCount+". Требуется сверка применимости конкретных обновлений");}
  if(report.NeededCount>0)return Result("Needed","К установке: "+(report.RequiredComplete?"":"≥ ")+report.NeededCount,"Одобрены и применимы · ожидается установка по настройкам Windows Update");
  if(report.LastSyncResult!="Succeeded")return Result("WsusIncomplete","Результат поиска WSUS неизвестен","Последнее соединение: "+Display36.Date(report.LastSyncUtc));
  if(report.NeededCount!=0||!report.RequiredComplete||report.RequiredError.Length>0||report.ApprovedUnknownCount>0)return Result("WsusIncomplete","WSUS не подтвердил применимость обновлений","В отчёте недостаточно данных об одобренных обновлениях");
  bool reportAfterBoot=!Criteria45.Newer(boot,report.LastReportedUtc);
  if(saved||error.Length>0||!comparable||remaining!=0||!reboot.Fresh||reboot.Required!=false||!reportAfterBoot)
   return Result("WsusHealthy","По отчёту WSUS необходимых обновлений нет","Поиск и флаги на ПК учитываются отдельно."+
    (error.Length>0?"\nПоследнее чтение WSUS не обновило этот отчёт.":""));
  return Result("Success","Проверено · необходимых обновлений нет","Отчёт WSUS свежий · перезагрузка не требуется\nПоиск клиента: "+Display36.Date(searchAt)+" · флаги: "+Display36.Date(reboot.Stamp));
 }
}
public partial class MainWindow {
 Dictionary<string,ClientAssessment41>? refreshClientStatus41;
 bool NeedsRoutineClientDiagnosis(ComputerRow row,string kind)=>
  ClientReadiness41.NeedsClientDiagnosis(kind)||kind=="Unknown"&&
  reportCache.TryGetValue(row.Host,out var cache)&&CacheMatches(cache)&&cache.Found&&
  ReportPresentation35.Tone(cache.Report.LastReportedUtc,DateTimeOffset.UtcNow,ReportPresentation35.FreshHours)=="Stale";

 ClientAssessment41 AssessClient41(ComputerRow row){if(refreshClientStatus41!=null&&refreshClientStatus41.TryGetValue(row.Host,out var cached))return cached;var result=AssessClientCore41(row);if(refreshClientStatus41!=null)refreshClientStatus41[row.Host]=result;return result;}
 ClientAssessment41 AssessClientCore41(ComputerRow row){
  var jobs=HostJobs39(row.Host).Where(x=>CurrentIdentity(x.Target)).ToList();var operation=RelevantActive61(jobs);
  var wsus=jobs.FirstOrDefault(x=>IsWsusJob(x.Job));var target=operation.Target??wsus.Target;var state=target?.State;
  if(state!=null&&state.Status!=target!.Status){state=Store.Clone(state);state.Status=target.Status;}
  reportCache.TryGetValue(row.Host,out var cache);if(cache!=null&&!CacheMatches(cache))cache=null;
  // Only reconcile observation failures. The historical operation remains unchanged.
  bool reconciled069=operation.Target==null&&wsus.Job!=null&&!wsus.Job.MicrosoftSource&&wsus.Job.UpdateSource54!="WindowsUpdate"&&
   cache is {Found:true,LookupError53:""}&&ObservationResolved069(state,cache.Report.LastReportedUtc)&&
   ReadBadge065(row,DateTimeOffset.UtcNow).Kind=="WsusHealthy"&&CurrentEndpoint(wsus.Target);
  if(reconciled069)state=null;
  if(state?.Status is "Failed" or "CompletedWithErrors" or "InterventionRequired"&&cache?.Found==true&&DateTimeOffset.TryParse(state.Ended,out var e)&&DateTimeOffset.TryParse(cache.Report.LastReportedUtc,out var reportAt)&&reportAt>e&&cache.Report.FailedCount==0){var newer=jobs.FirstOrDefault(x=>IsWsusJob(x.Job)&&x.Target.Status is "Completed" or "VerifiedAfterReboot"&&DateTimeOffset.TryParse(x.Target.State?.Ended,out var finish)&&finish>e);if(newer.Target!=null)state=newer.Target.State;
  }
  var scan=jobs.Where(x=>IsWsusJob(x.Job)&&!x.Job.MicrosoftSource&&x.Job.UpdateSource54!="WindowsUpdate"&&x.Target.Status is "Completed" or "VerifiedAfterReboot" or "AwaitingReboot"&&x.Target.State!=null&&x.Target.State.ManagedSource54!=false).Select(x=>(State:x.Target.State!,Step:x.Target.State!.Results.LastOrDefault(r=>(r.Kind=="UpdateScan"||r.Kind=="Updates")&&r.ExitCode==0))).Where(x=>x.Step!=null).OrderByDescending(x=>x.Step!.Ended).FirstOrDefault();
  var lastInstall=jobs.SelectMany(x=>x.Target.State?.Results??new List<StepResult>()).Where(x=>x.Kind=="Updates").Select(x=>x.Ended).OrderByDescending(x=>x).FirstOrDefault();
  if(scan.Step!=null&&DateTimeOffset.TryParse(lastInstall,out var installed)&&DateTimeOffset.TryParse(scan.Step.Ended,out var scanned)&&scanned<installed)scan=default;
  bool active=operation.Target!=null;var proof=RebootViewFor40(row);
  var assessment=ClientReadiness41.Evaluate(cache?.Found==true?cache.Report:null,cache!=null&&!liveReports.Contains(row.Host),cache?.Found??false,proof,state,active,scan.Step!=null,scan.State?.UpdatesRemaining,scan.Step?.Ended??"",overviewErrors.GetValueOrDefault(row.Host,""),DateTimeOffset.UtcNow,ReportPresentation35.FreshHours,rebootSnapshots.GetValueOrDefault(row.Host)?.BootUtc??"");
  if(!active&&cache?.Found==true&&assessment.Kind is ("Success" or "WsusHealthy" or "Needed")&&
     (cache.LookupMissing53||cache.LookupError53.StartsWith("Клиент не найден при последнем чтении WSUS",StringComparison.Ordinal)))
   assessment=new("NoWsus","Клиент не найден при последнем чтении WSUS","Сохранённый отчёт: "+Display36.Date(cache.Report.LastReportedUtc));
  if(!active&&cache?.Found==false&&assessment.Kind is not ("Error" or "SyncError" or "Reboot"))assessment=overviewErrors.GetValueOrDefault(row.Host,"").Length>0?new("Warning","Не удалось обновить данные WSUS","Прежний результат: клиент не найден · "+Display36.Date(cache.ReceivedUtc)):!liveReports.Contains(row.Host)?new("Stale","Сохранённый результат: клиент не найден в WSUS","Получен: "+Display36.Date(cache.ReceivedUtc)+" · требуется чтение сервера"):new("NoWsus","Клиент не найден в WSUS","Проверьте регистрацию клиента");
  if(HeaderRebootJob(row)!=null&&assessment.Kind is not ("Error" or "SyncError"))assessment=new("Reboot","Перезагрузка назначена",assessment.Title+"\n"+assessment.Details);
  assessment=PreserveReady43(row,assessment,active,state,cache,proof,scan.Step?.Ended??"");if(assessment.Kind=="Success"&&rebootWatches.TryGetValue(row.Host,out var watch43)&&!watch43.Done&&!watch43.Scan&&rebootSnapshots.TryGetValue(row.Host,out var snap43)&&RebootReturned(watch43,snap43)&&ObservedAfter(snap43,watch43.RequestedUtc)&&snap43.Required==false){FinishBoot061(row.Host,watch43,"Перезагрузка и готовность подтверждены");}
  var effective=!active?EffectiveUpdateViewFor210(row,cache,DateTimeOffset.UtcNow):null;
  if(!active&&CurrentReportWait61(row.Host)==null){
   bool review=cache is {Found:true}&&cache.Report.LastSyncResult=="Succeeded"&&NeedsOfferReview210(row,cache.Report);
   assessment=ApplyOfferAssessment210(assessment,effective,review);
  }
  var observation=operation.Target!=null&&operation.Job!=null&&HeaderRebootJob(row)==null?ObservationGap60(operation.Job,operation.Target,DateTimeOffset.UtcNow):null;
  var observed51=operation.Target!=null?new ComputerRow(operation.Target,operation.Job?.Id??""):new ComputerRow(target??row.Target,wsus.Job?.Id??"");
  var transfer=observation;
  assessment=ExplainAssessment45(row,assessment,cache,proof,state,active,scan.Step?.Ended??"",scan.State?.UpdatesRemaining,operation.Target,transfer,effective);
  assessment=ApplySourceResult54(row,assessment,active);
  if(!active&&rebootWatches.TryGetValue(row.Host,out var observing51)&&!observing51.Done)assessment=new(HeaderRebootJob(row)!=null||observing51.ReadyAfter==default?"Reboot":"Working",RebootHeadline51(observing51,DateTimeOffset.UtcNow),assessment.Title+"\n"+assessment.Details);
  if(active&&(LostObservation51(row.Host)||ObservationExpired51(observed51)||(stoppedObservations51.Count>0&&ObservationStopped51(observed51)))){assessment=new("Unknown",IsCurrentExecution(observed51.Target.Status)?ObservationExpired51(observed51)||ObservationStopped51(observed51)?"Ожидание завершено · результат операции неизвестен":"Связь потеряна · результат операции неизвестен":"Связь потеряна · текущее состояние неизвестно",assessment.Title+"\nПоследнее состояние: "+Display36.Date(observed51.Target.State?.Updated??""));}
  if(transfer!=null)
   assessment=new(transfer.Busy?"Working":"Unknown",transfer.Text,assessment.Details);
  if(!active&&assessment.Kind is not ("Error" or "SyncError" or "Reboot" or "Working")&&CurrentReportWait61(row.Host) is { } pending61){
   bool expired=ReportWaitExpired61(pending61);
   assessment=new(expired?"Warning":"ReportPending",expired?"Отчёт WSUS задерживается · срок ожидания истёк":"Клиентская часть завершена · ожидается подтверждение WSUS", "Результат клиентской операции сохранён. Срок ожидания: "+Display36.Date(pending61.Until.ToString("o"))+".\n"+assessment.Details);
  }
  if(!active&&cache is {Found:true}&&effective==null&&assessment.Kind is ("Needed" or "Discrepancy" or "WsusIncomplete")){
   var reason=ReviewReason060(row,cache.Report);
   if(reason.Length>0)assessment=assessment with {Title="Сверка обновлений · "+reason,Details=reason+"\n"+assessment.Details};
  }
  if(!active)assessment=ApplyActivity221(row,assessment,state);
  if(!active&&assessment.Activity221==null&&assessment.Kind is ("Needed" or "Discrepancy" or "WsusHealthy" or "Success" or "WsusIncomplete")&&
     cache!=null&&ReuseEmpty062(row,cache,DateTimeOffset.UtcNow))
   assessment=new("Discrepancy",ComparedText061(cache.Report),"Поиск завершён. Причина расхождения не установлена. Повтор при изменении данных или плановой переоценке.");
  if(!active&&cache?.Report.NeededCount>0&&effective is {Offers.Count:0}&&assessment.Activity221==null&&
     assessment.Kind is ("Success" or "WsusHealthy" or "Needed" or "Discrepancy"))
   assessment=new("Discrepancy",effective.Caption,"Проверьте действие WUA и назначение WSUS. Повторный поиск автоматически не требуется.");
  if(!active&&assessment.Kind=="Needed"&&assessment.Activity221==null&&
     assessment.Title.StartsWith("Уточняется список обновлений клиента",StringComparison.Ordinal)){
   var run=scenarios215.GetValueOrDefault(row.Host);
   if(run!=null&&(run.Scope!=ScenarioScope215(row)||NeedsNewRun217(row,run)))run=null;
   assessment=assessment with{Title=OfferReviewHeadline225(run,AutoInstallAllowed209())};
  }
  if(!active&&assessment.Activity221==null&&assessment.Kind is ("Needed" or "Discrepancy" or "WsusIncomplete")&&
     WaitingForContent210(cache,DateTimeOffset.UtcNow))
   assessment=new("WsusHealthy","По данным WSUS всё установлено","Готовых назначений к установке нет.");
  if(cache?.Found==true&&DateTimeOffset.TryParse(cache.Report.LastReportedUtc,out var reported259)&&
     DateTimeOffset.TryParse(rebootSnapshots.GetValueOrDefault(row.Host)?.BootUtc,out var boot259)&&reported259<boot259)
   assessment=assessment with{Details="Отчёт WSUS получен до последней загрузки Windows.\n"+assessment.Details};
  if(reconciled069&&cache!=null&&proof.Required!=true&&assessment.Activity221==null&&
     assessment.Kind is not ("Reboot" or "Working" or "Discrepancy" or "ReportPending" or "SyncError")&&
     !BlockReplay062(row.Host)&&CurrentReportWait61(row.Host)==null&&HeaderRebootJob(row)==null&&
     !(scan.State?.UpdatesRemaining>0&&Criteria45.Newer(scan.Step?.Ended??"",cache.Report.LastReportedUtc)))
   assessment=new("WsusHealthy",Healthy069,ReadBadge065(row,DateTimeOffset.UtcNow).Hint+"\nИсход прежней операции сохранён в истории.");
  if(!active&&assessment.Activity221==null&&cache?.Found==true&&proof.Required!=true&&
     assessment.Kind is ("Success" or "WsusHealthy" or "Needed")&&PlanView612(row,cache) is {} planned612)
   assessment=planned612.Offers.Count==0?new("WsusHealthy","План установки выполнен",planned612.Caption):
    new("Needed","К установке "+planned612.Offers.Count,planned612.Caption);
  assessment=Phase613(row,assessment,cache,state,active,observation!=null);
  return row.Target.AdDisabled?new("AdDisabled","Учётная запись компьютера отключена в AD",assessment.Title+"\n"+assessment.Details):assessment;
 }
 const string Healthy069="По данным WSUS необходимых обновлений нет";
 static bool ObservationResolved069(RemoteState? state,string reported){
  if(state==null||state.Status is not ("Failed" or "InterventionRequired" or "CompletedWithErrors")||
    state.ManagedSource54==false||state.RebootRequired||state.ServiceRecoveryError47.Length>0||
    state.RestoreStatus is not ("NotRequested" or "Completed" or "Succeeded" or "")||
    state.DiagnosticStatus is "Running" or "Pending" or "Failed"||
    state.UpdateIntents54.Any(x=>x.ResultCode is 4 or 5||x.RebootRequired)||
    !DateTimeOffset.TryParse(state.Ended,out var end)||!DateTimeOffset.TryParse(reported,out var at)||at<=end||at>DateTimeOffset.UtcNow)return false;
  return OldInterruption067(state)||state.Error.StartsWith("Результат штатного обновления не подтверждён",StringComparison.Ordinal)||
    state.Error.StartsWith("Прогресс фоновой загрузки WSUS не подтверждён",StringComparison.Ordinal)||
    state.Error.StartsWith("Истекло время ожидания Windows Update. Результат не подтверждён",StringComparison.Ordinal);
 }
 static string OfferReviewHeadline225(ClientScenario215? run,bool automatic)=>
  run?.Paused==true?"Проверка применимости приостановлена":
  run is {Finished:true,Resolved217:false}?"Проверка применимости не завершена · требуется действие":
  !automatic?"Требуется проверка применимости · автоматическая проверка выключена":
  run?.RetriedTimeout225==true?"Повтор проверки применимости в очереди":"Ожидает проверки применимости";
 string CurrentReportText41(ComputerRow row){
  if(reportCache.TryGetValue(row.Host,out var cache)&&!CacheMatches(cache))return "Ожидается отчёт выбранного источника WSUS";
  if(cache==null||!cache.Found)
   return serverReports.GetValueOrDefault(row.Host,"Отчёт выбранного компьютера можно прочитать кнопкой «Отчёт WSUS».");
  cache.Report.ReceivedUtc41=cache.ReceivedUtc;
  var recent061=HostJobs39(row.Host).FirstOrDefault(x=>IsWsusJob(x.Job)&&CurrentIdentity(x.Target)&&CurrentEndpoint(x.Target));
  cache.Report.Search061=recent061.Target?.State is {SearchCompleted217:true} fact?Counts061(fact)+PlanText612(fact):"";
  if(PlanView612(row,cache) is {} plan)return cache.Report.Format(cache.Server,cache.Started,plan.Offers,plan.Caption);
  if(WaitingForContent210(cache,DateTimeOffset.UtcNow))return cache.Report.Format(cache.Server,cache.Started,Array.Empty<InstalledUpdate45>(),ContentWait210);
  if(ReuseEmpty062(row,cache,DateTimeOffset.UtcNow))return cache.Report.Format(cache.Server,cache.Started,Array.Empty<InstalledUpdate45>(),ComparedText061(cache.Report));
  var effective=EffectiveUpdateViewFor210(row,cache,DateTimeOffset.UtcNow);
  if(effective!=null)return cache.Report.Format(cache.Server,cache.Started,effective.Offers,effective.Caption);
  if(liveReports.Contains(row.Host)&&cache.LookupError53.Length==0)
   return cache.Report.Format(cache.Server,cache.Started,reviewing:FreshInstallReport209(cache.Report,DateTimeOffset.UtcNow)&&
    cache.Report.LastSyncResult=="Succeeded"&&NeedsOfferReview210(row,cache.Report));
  return CachedReportText(cache);
 }
 string reportMinute41="";
 void RefreshReportAge41(){if(ComputerGrid.SelectedItem is not ComputerRow row||MainTabs.SelectedItem!=WsusTab)return;var stamp=reportCache.GetValueOrDefault(row.Host)?.Report.LastReportedUtc??"";string minute=DateTime.Now.ToString("yyyyMMdd")+"|"+row.Host+"|"+stamp+"|"+ReportPresentation35.Age(stamp)+"|"+ReportPresentation35.Tone(stamp,DateTimeOffset.UtcNow,ReportPresentation35.FreshHours);if(reportMinute41==minute)return;reportMinute41=minute;WsusServerOutput.Text=CurrentReportText41(row);PaintReport(row.Host);}
 async void ProbeTools41_Click(object sender,RoutedEventArgs e)=>await Guard(async()=>{
  using var manual56=PollingControl43.Manual56("control");var row=Current();var window=new Window{Owner=this,Title="Сборщик состояния · "+row.Name,Width=800,Height=540,WindowStartupLocation=WindowStartupLocation.CenterOwner};var panel=new DockPanel{Margin=new(12)};window.Content=panel;var buttons=new WrapPanel();DockPanel.SetDock(buttons,Dock.Bottom);panel.Children.Add(buttons);
  var inspect=new Button{Content="Проверить состояние"};var stop=new Button{Content="Остановить опрос"};var resume=new Button{Content="Проверить и восстановить"};var preview=new Button{Content="Остатки Probe"};var clean=new Button{Content="Очистить остатки",IsEnabled=false};foreach(var button in new[]{inspect,stop,resume,preview,clean})buttons.Children.Add(button);var manage43=new Button{Content="Удаление / включение…"};manage43.Click+=(s,args)=>CollectorCleanup43_Click(s!,args);buttons.Children.Add(manage43);buttons.Children.Add(new Button{Content="Закрыть",IsCancel=true});var text=new LogViewer{Text="Прочитайте состояние сборщика. Рабочие задания обновлений не останавливаются.",ShellMode="Report"};text.CopyRequested+=(s,args)=>Clipboard.SetText(text.VisibleText());panel.Children.Add(text);
  bool busy=false;async Task Run(Func<Task<string>> action){using var manual56=PollingControl43.Manual56("control");if(busy)return;busy=true;foreach(var button in new[]{inspect,stop,resume,preview,clean})button.IsEnabled=false;try{text.Text=await action();}catch(Exception ex){text.Text="Не удалось прочитать состояние опроса\n"+ex.Message;}finally{busy=false;foreach(var button in new[]{inspect,stop,resume,preview,clean})button.IsEnabled=true;}}
  inspect.Click+=async(s,args)=>await Run(()=>remote.InspectSnapshot42(row.Target));
  stop.Click+=async(s,args)=>await Run(()=>remote.InspectSnapshot42(row.Target,"Stop"));
  resume.Click+=async(s,args)=>await Run(async()=>{
   var target=ConnectionStore.Capture(row.Target);var generation=PollingControl43.Token;
   string result="Ответ восстановления устарел: профиль или режим опроса изменился. Повторный запуск не создавался.";
   await CompleteCollectorRepair47(target,generation,remote.RepairCollector47(target),()=>{
    ReadSucceeded34(row.Host,"флаги и аптайм");ReadSucceeded34(row.Host,"фоновая активность");return Task.CompletedTask;
   },value=>result=value);return result;
  });
  preview.Click+=async(s,args)=>await Run(async()=>ProbeInventoryText41(await remote.ProbeInventory41(row.Target)));
  clean.Click+=async(s,args)=>{if(MessageBox.Show(window,"Удалить подтверждённые завершённые старые Probe? Рабочие задания сохраняются.","Очистка Probe",MessageBoxButton.YesNo)==MessageBoxResult.Yes)await Run(async()=>ProbeInventoryText41(await remote.ProbeInventory41(row.Target,true)));};window.ShowDialog();
 });

 static string ProbeInventoryText41(string json){using var doc=System.Text.Json.JsonDocument.Parse(json);var root=doc.RootElement;var rows=root.GetProperty("Rows").EnumerateArray().ToList();int removed=rows.Count(x=>x.GetProperty("Result").GetString()=="Удалено"),eligible=rows.Count(x=>x.GetProperty("Result").GetString()=="Можно удалить"),skipped=rows.Count-removed-eligible;return "## Главное\nОстатки Probe: "+root.GetProperty("Total").GetInt32()+" · проверено: "+root.GetProperty("Inspected").GetInt32()+"\nУдалено: "+removed+" · можно удалить: "+eligible+" · пропущено: "+skipped+"\nЗакройте старые экземпляры консоли перед очисткой. Действующие и неизвестные задачи сохраняются.\n\n## Результаты проверки\n"+string.Join("\n",rows.Select(x=>x.GetProperty("Task").GetString()+" · "+x.GetProperty("State").GetString()+" · "+x.GetProperty("Result").GetString()+"\n"+x.GetProperty("Reason").GetString()+" · "+Display36.Date(x.GetProperty("RegisteredUtc").GetString()??"",true)))+"\n\n## Область очистки\n"+root.GetProperty("Note").GetString();}
 void PausePolling41_Click(object sender,RoutedEventArgs e){if(TransportBudget41.Paused)PollingControl43.Resume();else{PollingControl43.Pause();overviewCancel?.Cancel();foreach(var r43 in Computers)r43.SetService43("");}Store.Write("poll-paused41.json",TransportBudget41.Paused);RefreshPollButton41();Notify(TransportBudget41.Paused?"Фоновый опрос приостановлен. Ручные команды и получение их результатов продолжаются.":"Служебные подключения разрешены; блокировки отдельных клиентов сохраняются.");}
 void RefreshPollButton41(){if(PausePolling41!=null)PausePolling41.IsChecked=!TransportBudget41.Paused;}
}

