using System.Windows;
using System.Windows.Media;
using DomainConsole.Shared;
namespace DomainConsole;
public partial class MainWindow {
 public static bool RecommendationRelevant(RemoteState? state,string status)=>state!=null&&state.Recommendation.Length>0&&(status is "Failed" or "CompletedWithErrors" or "InterventionRequired");
 public static bool IsCurrentExecution(string status)=>status is "Sending" or "SubmissionUnknown" or "Submitted" or "Running";
 public static string BackgroundLabel(LiveUpdateActivity live){if(!FreshActivity(live))return "Фоновая очередь · текущая активность не подтверждена · подробности";int moving=live.Downloads.Count(d=>d.State=="Transferring");int waiting=live.Downloads.Count(d=>d.State is "Queued" or "Connecting");int paused=live.Downloads.Count(d=>d.State=="Suspended");int errors=live.Downloads.Count(d=>d.State is "Error" or "TransientError");return "Отдельная активность клиента · "+(live.InstallerBusy?"установщик занят; ":"")+(moving>0?"BITS сообщает передачу: "+moving:"передача BITS не подтверждена")+" · в очереди: "+waiting+"; приостановлено: "+paused+"; ошибок: "+errors;}
 public static string DownloadSource(BackgroundDownload download,LiveUpdateActivity live)=>Uri.TryCreate(download.RemoteName,UriKind.Absolute,out var source)&&Uri.TryCreate(live.PolicySource,UriKind.Absolute,out var policy)&&source.Scheme==policy.Scheme&&source.Host.Equals(policy.Host,StringComparison.OrdinalIgnoreCase)&&source.Port==policy.Port&&source.AbsolutePath.StartsWith("/Content/",StringComparison.OrdinalIgnoreCase)?"Источник совпадает с WSUS из политики клиента":"Связь источника с настроенным WSUS не установлена";
 void UpdateWsusStage(){LinkCheck064.Visibility=RestoreCache064.Visibility=Visibility.Collapsed;OperationDetail38.ToolTip=null;if(ComputerGrid.SelectedItem is not ComputerRow selected){PaintScenario215(null);CurrentStage.Text="Выберите компьютер.";CurrentProgress.Visibility=Visibility.Collapsed;BackgroundGroup.Visibility=Visibility.Collapsed;RecommendationButton.Visibility=Visibility.Collapsed;return;}
  PaintScenario215(selected);
  var row=OperationRow38(selected);var state=row.Target.State;bool active=IsCurrentExecution(row.Target.Status);bool fresh=ConnectionFresh(row.Host)&&StatusReceiptFresh(row.Target);bool terminal=state!=null&&!active;
  OperationDetail38.SetResourceReference(System.Windows.Controls.TextBlock.ForegroundProperty,"TextMuted");
  RefreshCollector44(selected.Host);RefreshObservation51(selected);
  RefreshControl37(selected);RefreshUser37(selected);CurrentComputer.Text=row.Name;CurrentDetails.Text=row.OS;CurrentDetails.ToolTip=row.OS+"\n"+row.Host+ConnectionStore.Description(row.Host);

  CurrentStage.Text=StageText34(row,state,active,fresh);if(readFailures34.TryGetValue(ResultKey069(row),out var readFailure))CurrentStage.Text+="\nСтатус не обновлён · повтор после "+readFailure.Next.ToLocalTime().ToString("HH:mm:ss");
  if(!active&&rebootSnapshots.TryGetValue(row.Host,out var observed37)&&DateTimeOffset.TryParse(observed37.CollectedUtc,out var observedAt40)&&DateTimeOffset.UtcNow-observedAt40<TimeSpan.FromMinutes(5)&&observed37.ControlRead37&&observed37.ExternalJobs37.Any(x=>x.Ended.Length==0)){var external=observed37.ExternalJobs37.LastOrDefault(x=>x.Ended.Length==0);CurrentStage.Text="Наблюдение · "+ControlText37(row.Host)+(external!=null?"\n"+external.Stage+(external.Progress.HasValue?" · "+external.Progress+"%":"")+"\nСнимок: "+Display36.Date(external.Updated,true):"\n"+observed37.Control37?.Operation);}
  bool reboot35=!active&&RebootReason(selected).Length>0;
  if(reboot35)CurrentStage.Text="Нужна перезагрузка"+(row.Target.Status is "Failed" or "CompletedWithErrors"?" · неудачная попытка сохранена в журнале":"");
  var readiness=state==null?null:ResultPresentation36.IdentityReadiness(state.Error);
  if(readiness!=null&&!reboot35)CurrentStage.Text=readiness;
  bool failed=readiness==null&&(row.Target.Status is "Failed" or "CompletedWithErrors" or "InterventionRequired");CurrentStage.Foreground=reboot35?Theme.Tone("Reboot"):readiness!=null?Theme.Tone("Warning"):failed?Theme.Tone("Error"):active?Theme.Tone("Info"):Theme.Brush("TextPrimary");CurrentStage.ToolTip=state?.Stage.Length>0?state.Stage+"\n"+CurrentStage.Text:CurrentStage.Text;

  if(RebootReason(selected).Length>0)RecommendationButton.Visibility=Visibility.Collapsed;
  bool progress47=active&&!LostObservation51(row.Host)&&!ObservationStopped51(row)&&(state?.Progress!=null||state?.Stage.StartsWith("Установка",StringComparison.Ordinal)==true||state?.Stage.StartsWith("Скачивание",StringComparison.Ordinal)==true||state?.Stage.Contains("поиск обновлений",StringComparison.OrdinalIgnoreCase)==true);
  CurrentProgress.Visibility=progress47?Visibility.Visible:Visibility.Collapsed;CurrentProgress.IsIndeterminate=progress47&&fresh&&state?.Progress==null;CurrentProgress.Value=state?.Progress??0;CurrentProgress.ToolTip="Ход выполнения задания";WsusProgress.IsIndeterminate=CurrentProgress.IsIndeterminate;WsusStage.Text=CurrentStage.Text;
  RecommendationButton.Visibility=Visibility.Collapsed;RecommendationButton.SetResourceReference(System.Windows.Controls.Control.BackgroundProperty,"ButtonSurface");RecommendationButton.SetResourceReference(System.Windows.Controls.Control.ForegroundProperty,"WarningText");RecommendationButton.ToolTip=state?.Recommendation;
  DiagnosticStage.Text=PendingExit240(state)?"Выход исполнителя не подтверждён · "+state!.Error:state==null?"":"Диагностика: "+DiagnosticLabel(state);DiagnosticStage.Visibility=PendingExit240(state)||state!=null&&(state.DiagnosticStatus is "Pending" or "Running" or "LegacyRunning")?Visibility.Visible:Visibility.Collapsed;
  BackgroundGroup.Visibility=Visibility.Visible;BackgroundProgress.Visibility=Visibility.Collapsed;DownloadPriorityButton.Visibility=Visibility.Collapsed;
  bool bitsAvailable=!selected.Target.AdDisabled&&!bitsPending187.Contains(row.Host);
  ContinueBits187.IsEnabled=bitsAvailable;RestartBits187.IsEnabled=!selected.Target.AdDisabled;BitsDiagnostics187.IsEnabled=!selected.Target.AdDisabled;
  BackgroundSummary.Text="Фоновая активность клиента";BackgroundRelation.SetResourceReference(System.Windows.Controls.TextBlock.ForegroundProperty,"TextPrimary");
  BackgroundRelation.Text="Состояние загрузок можно проверить в управлении BITS.";
  BackgroundSummary.ToolTip=null;
  var downloadReceipt=bitsReceipts187.GetValueOrDefault(row.Host);
  if(downloadReceipt?.Endpoint!=Identity40.EndpointKey(ConnectionStore.Capture(selected.Target)))downloadReceipt=null;
  var original612=backgroundUpdates.GetValueOrDefault(row.Host);
  var live=DisplayBits612(row.Host,original612,out var note612);
  if(live==null||live.Downloads.Count==0)
   BackgroundRelation.Text=backgroundReading.ContainsKey(row.Host)?"Обновляем снимок BITS…":live==null?"Снимок BITS ещё не получен":live.Limitation.Length>0?"Снимок неполный · "+live.Limitation:"Заданий Windows Update в BITS нет · "+Display36.Date(live.CollectedUtc);
  if(live==null||!FreshActivity(live)||selected.Hold064||active&&state!=null&&!state.Stage.Contains("Скачивание",StringComparison.OrdinalIgnoreCase)||
     downloadReceipt!=null&&!live.Downloads.Any(d=>d.Id==downloadReceipt.Id))downloadReceipt=null;
  if(downloadReceipt!=null||live!=null&&(live.Downloads.Count>0||live.InstallerBusy||live.InstallationEvidence.Length>0||live.Limitation.Length>0)){
   live??=new();
   BackgroundGroup.Visibility=Visibility.Visible;BackgroundSummary.Text="Фоновая активность клиента";BackgroundSummary.ToolTip=BackgroundLabel(live);BackgroundRelation.Text="Это отдельный снимок клиента, не результат выбранного задания. Связь записей BITS с этим запуском не установлена.";
   if(downloadReceipt!=null)BackgroundRelation.Text=downloadReceipt.Text;
   var details=BackgroundText(row.Host,live)+"\n\n"+string.Join("\n\n",live.Downloads.Select(d=>"Задание: "+d.Id+"\nФайл: "+d.LocalName+"\nИсточник: "+d.RemoteName+"\n"+DownloadSource(d,live)+"\nИзменено: "+LocalDateConverter.Format(d.ModifiedUtc)))+(live.Limitation.Length>0?"\nОшибка дополнительного опроса не меняет итог основного задания.":"");
   if(BackgroundDetails.Text!=details)BackgroundDetails.Text=details;
   var download=live.Downloads.FirstOrDefault(d=>d.State=="Transferring");
   if(!selected.Hold064&&FreshActivity(live)&&download!=null){BackgroundProgress.Visibility=Visibility.Visible;BackgroundProgress.IsIndeterminate=!download.Total.HasValue||download.Total<=0||download.Received>download.Total;BackgroundProgress.Value=download.Total>0?Math.Clamp((double)download.Received*100/download.Total.Value,0,100):0;}
   DownloadPriorityButton.Visibility=!selected.Hold064&&FreshActivity(live)&&live.Downloads.Count>0?Visibility.Visible:Visibility.Collapsed;
  }else if(BackgroundDetails.Text.Length>0)BackgroundDetails.Text="";
  var pieces38=CurrentStage.Text.Split(new[]{'\n'},2);CurrentStage.Text=pieces38[0];OperationDetail38.Text=pieces38.Length>1?pieces38[1]:"";OperationDetail38.Visibility=OperationDetail38.Text.Length>0?Visibility.Visible:Visibility.Collapsed;
  ApplyTerminalTone39(row,active,reboot35,failed);
  OperationGlyph38.Kind=active?"Working":failed?"Error":reboot35?"Reboot":readiness!=null||row.Target.Status=="RebootObserved"?"Warning":row.Target.Status is "Completed" or "VerifiedAfterReboot"?"Success":"Info";OperationGlyph38.Tint=row.Target.Status=="RebootObserved"?Theme.Tone("Warning"):CurrentStage.Foreground;ApplyStatus40(selected,active);
  if(active&&((TransportBudget41.Paused&&!ManualJob56(row.JobId))||(DateTimeOffset.TryParse(state?.Updated,out var observed46)&&DateTimeOffset.UtcNow-observed46>TimeSpan.FromSeconds(90))||clientConnections.GetValueOrDefault(row.Host)?.Lost38==true)){
   string observation=(TransportBudget41.Paused&&!ManualJob56(row.JobId))?"Опрос выключен · сохранённый результат":row.Target.Status=="SubmissionUnknown"?"Передача задания не подтверждена":clientConnections.GetValueOrDefault(row.Host)?.Lost38==true?"Связь потеряна · состояние установки неизвестно":ConnectionFresh(row.Host)?"Клиент доступен; состояние задания уточняется":"Нет свежего статуса задания";
   OperationGlyph38.Kind=clientConnections.GetValueOrDefault(row.Host)?.Lost38==true?"Unreachable":"Stale";OperationGlyph38.Tint=Theme.Tone((TransportBudget41.Paused&&!ManualJob56(row.JobId))?"Stale":"Warning");CurrentStage.Foreground=OperationGlyph38.Tint;
   CurrentStage.Text=observation;OperationDetail38.Text="Последний этап: "+(state?.Stage??row.Target.Status)+" · "+Display36.Date(state?.Updated??"");OperationDetail38.Visibility=Visibility.Visible;CurrentProgress.IsIndeterminate=false;CurrentProgress.Visibility=Visibility.Collapsed;
   bool observingResult=!(TransportBudget41.Paused&&!ManualJob56(row.JobId))&&!ObservationStopped51(row)&&clientConnections.GetValueOrDefault(row.Host)?.Lost38!=true&&row.Target.Status!="SubmissionUnknown";
   if(observingResult){
    bool readingResult=polling.Contains(row.JobId+row.Host);
    CurrentStage.Text=readingResult?"Обслуживание · получаем результат задания":"Обслуживание · ожидаем следующего опроса результата";
    CurrentStage.Foreground=Theme.Tone("Info");OperationGlyph38.Kind=readingResult?"Working":"Stale";OperationGlyph38.Tint=Theme.Tone("Info");
    OperationDetail38.Text+="\nТекущее выполнение задания не подтверждено; индикатор относится к чтению результата.";
    if(readFailures34.TryGetValue(ResultKey069(row),out var retry))OperationDetail38.Text+="\nПовтор чтения: "+Display36.Date(retry.Next.ToString("o"));
    CurrentProgress.Visibility=readingResult?Visibility.Visible:Visibility.Collapsed;CurrentProgress.IsIndeterminate=readingResult;CurrentProgress.ToolTip="Получение результата задания; это не прогресс установки";
   }
   WsusStage.Text=CurrentStage.Text;WsusProgress.IsIndeterminate=CurrentProgress.IsIndeterminate;
  }
  if(active&&OperationGlyph38.Kind=="Working")OperationGlyph38.Kind=StatusGlyph.ForOperation50(CurrentStage.Text);
  RenderWork60(selected);
  bool offline064=selected.Hold064&&!selected.Working&&!Returning062(selected.Host)&&!selected.Target.AdDisabled;
  if(!offline064&&preparing60.TryGetValue(PreparationKey60(selected.Host,"WSUS"),out var preparing064)){
   CurrentStage.Text=preparing064.Stage+" · "+Age(DateTimeOffset.UtcNow-preparing064.At);
   CurrentStage.Foreground=Theme.Tone("Info");OperationGlyph38.Kind="Working";OperationGlyph38.Tint=CurrentStage.Foreground;
   OperationDetail38.Visibility=DiagnosticStage.Visibility=RecommendationButton.Visibility=Visibility.Collapsed;
  }
  else if(offline064||ResolvedSystem064(row)&&!active&&WorkState60(selected,true)==null){
   CurrentStage.Text=offline064?LinkCaption064(selected.LinkKind):"Агент SYSTEM готов";
   OperationDetail38.Text=offline064?LinkSummary064(selected)+(selected.Report065.Kind!=null?"\n"+selected.Report065.Hint:""):"Предыдущий отказ подготовки сохранён в истории.";
   OperationDetail38.Visibility=Visibility.Visible;
   CurrentStage.Foreground=Theme.Tone(offline064?"Warning":"Info");
   OperationGlyph38.Kind=offline064?"Warning":"Info";OperationGlyph38.Tint=CurrentStage.Foreground;
   CurrentProgress.IsIndeterminate=false;
   CurrentProgress.Visibility=CurrentProgressMotion.Visibility=WsusProgress.Visibility=Visibility.Collapsed;
   DiagnosticStage.Visibility=RecommendationButton.Visibility=Visibility.Collapsed;
   if(offline064&&selected.LinkKind!="ManualOff")LinkCheck064.Visibility=Visibility.Visible;
  }
  var phase613=AssessClient41(selected);
  if(!offline064&&phase613.StageGlyph613!=null&&!preparing60.ContainsKey(PreparationKey60(selected.Host,"WSUS"))){
   OperationGlyph38.Kind=phase613.Glyph;
   OperationGlyph38.Tint=Theme.Tone(phase613.Glyph=="Stale"?"Stale":"Info");
  }
  PaintActions064(selected);
  Compact069(selected,row,active,live);
  if(note612!=""){
   BackgroundRelation.Text=note612;BackgroundRelation.ToolTip=note612;
   if(original612!=null&&live!=original612)
    BackgroundDetails.Text=note612+"\nИсходный снимок BITS · "+Display36.Date(original612.CollectedUtc)+"\n"+
     string.Join("\n",original612.Downloads.Select(x=>x.Id+" · "+x.Label));
   if(live?.Downloads.Count==0){BackgroundProgress.Visibility=Visibility.Collapsed;BackgroundSummary.Text="Фоновая активность · скачивание завершено";}
  }
  if(active&&state!=null&&state.Id==row.JobId&&StepOwner612(state) is {Length:>0} owner612){
   BackgroundRelation.Text=owner612+" · "+BackgroundRelation.Text;
   BackgroundRelation.ToolTip=BackgroundRelation.Text;
  }
  RefreshMode39();
  RefreshHeader31(selected);
 }
}

