using System.Windows;
using System.Windows.Controls;
using DomainConsole.Shared;

namespace DomainConsole;

public partial class MainWindow {
 Window? scenarioWindow215;
 ComputerRow? scenarioWindowRow215;
 TextBlock? scenarioWindowSummary215;
 Button? scenarioPause215,scenarioRetry215;
 TabControl? scenarioTabs217;
 TabItem? scenarioQueueTab217;
 DataGrid? scenarioQueue217;
 CheckBox? scenarioAttention217;
 DateTimeOffset scenarioQueueUpdated217;
 sealed record ScenarioQueueEntry217(ComputerRow Row,string Computer,string Status,string Attempt,string Next,string Detail);

 static string ScenarioTime215(DateTimeOffset moment)=>Display36.Date(moment.ToString("o"));
 string ScenarioSummary215(ComputerRow row){
  var now=DateTimeOffset.UtcNow;
  string kind=ScenarioKind215(row,now);
  var run=scenarios215.GetValueOrDefault(row.Host);
  if(!Returning062(row.Host)&&LostObservation51(row.Host))return LinkCaption064(LinkKind(row.Host))+" · "+LinkSummary064(row);
  var active064=ActiveWork60(row.Host,true);
  if(preparing60.ContainsKey(PreparationKey60(row.Host,"WSUS"))||
     active064.Target!=null&&(active064.Job.Id!=run?.JobId||run?.Finished==true)||
     active064.Target==null&&maintenancePlans.GetValueOrDefault(row.Host) is {Done:false}){
   if(WorkState60(row,true) is {} current064)return current064.Text;
   return "Выполняется обслуживание";
  }
  if(run is {RetrySearch:true}&&kind is ("Error" or "SyncError" or "Warning" or "Stale"))kind=run.Kind;
  var rule=ScenarioRuleFor215(kind);
  if(Quiet259(row.Host,now)){
   string hold="Автоопрос приостановлен до "+ScenarioTime215(quiet259[row.Host]);
   if(run?.Paused==true)return hold+" · сценарий остаётся на ручной паузе";
   return hold+" · ручные команды доступны";
  }
  if(run?.Paused==true)return "Сценарий приостановлен для этого ПК";
  if(kind is "Success" or "WsusHealthy" or "AdDisabled")return rule.Explanation;
  if(ConnectionStore.Disconnected54(row.Host))return "Подключение отключено вручную";
  if(CurrentReportWait61(row.Host) is {} wait&&!ReportWaitExpired61(wait))
   return "Ждём отчёт WSUS · следующая проверка "+ScenarioTime215(wait.Next)+" · до "+ScenarioTime215(wait.Until);
  if(run is {JobId.Length:>0}){
   var target=HostJobs39(row.Host).FirstOrDefault(x=>x.Job.Id==run.JobId).Target;
   if(target!=null&&ActiveTarget(target)){
    var state=target.State;
    if(state?.StopStatus=="Unconfirmed230")return AbortSummary230(state,now);
    string stage=state?.Stage.Length>0?state.Stage:ComputerRow.StatusText(target.Status);
    if(state!=null&&DateTimeOffset.TryParse(state.SearchStarted225,out var started)&&
       DateTimeOffset.TryParse(state.SearchDeadline225,out var deadline)&&
       (stage.Contains(" · поиск обновлений",StringComparison.Ordinal)||stage=="WSUS · ожидание повторного поиска")){
     if(now>=deadline)return "Срок поиска истёк · ждём завершения операции Windows перед повтором";
     var caption=run.RetriedTimeout225?"Повторная проверка обновлений":"Проверяем применимость на клиенте";
     string attempt=state.SearchAttempt259>0&&stage.Contains(" · поиск обновлений")&&DateTimeOffset.TryParse(state.StageStarted,out var at)
       ?" · попытка "+state.SearchAttempt259+"/"+state.SearchLimit259+" · "+Age(now-at):"";
     return caption+attempt+" · с начала поиска "+Age(now-started)+" · срок "+ScenarioTime215(deadline);
    }
    var progress=state!=null&&StatusReceiptFresh(target)&&state.Progress>0?" · "+state.Progress+"%":"";
    return stage+progress;
   }
  }
  if(TransportBudget41.Paused)return "Сценарий на паузе · опрос выключен";
  if(!AutoServiceEnabled)return "Сценарий на паузе · «Авто» выключено";
  if(run is {Finished:true,Resolved217:false}&&run.Detail.Contains("Клиент недоступен")&&
     clientConnections.TryGetValue(row.Host,out var online068)&&online068.LastSuccess>run.Completed217)run=null;
  if(run is {Finished:true,Resolved217:false}&&run.RetrySeriesAt>now&&run.Scope==ScenarioScope215(row)&&kind is not ("Working" or "Reboot"))
   return "Серия "+run.Exhaustions+" завершена "+ScenarioTime215(run.Completed217)+" · попыток "+run.Attempts+
    " · повторная оценка "+ScenarioTime215(run.RetrySeriesAt)+" · "+run.Detail;
  if(kind=="Needed"&&run is {Finished:true,Resolved217:true}&&reportCache.TryGetValue(row.Host,out var cache613))
   return InstallWaitText209(row,cache613,RebootViewFor40(row),now);
  if(kind=="Reboot")return RebootPollSummary203(row,now);
  if(kind!="Working"&&BitsScenarioSummary219(row,now) is {Length:>0} bits)return bits;
  if(run!=null&&run.Scope==ScenarioScope215(row)&&
     (run.Kind==kind||!run.Finished&&run.Next>now&&kind!="Working"||
      run.Finished&&ScenarioExpired215(run,now)&&run.Kind is not ("Success" or "WsusHealthy"))){
   if(run.Finished)return run.Kind==kind&&run.RetrySeriesAt>now?run.Detail:rule.Explanation;
   int steps=ScenarioRuleFor215(run.Kind).Steps.Length;
   if(run.Stagnant060>0&&run.Next>now&&!steps234.Contains(row.Host))
    return run.Detail+" · следующая оценка "+ScenarioTime215(run.Next);
   string position=run.Step>=steps?"Проверяем итог":"Шаг "+(run.Step+1)+" из "+steps;
   if(run.Attempts>0)position+=" · неудачных попыток: "+run.Attempts;
   if(run.WaitingLane234.Length>0&&!steps234.Contains(row.Host)){
    var lane=run.WaitingLane234;
    var duration=run.WaitingSince234==default?"":" · "+Age(now-run.WaitingSince234);
    return position+" · "+(Free234(lane)?"Шаг готов к запуску":run.Detail+" · "+Used234(lane)+" из "+Limits234.Get(lane))+duration;
   }
   if(!steps234.Contains(row.Host)&&run.Next<=now)return position+" · срок наступил · активных шагов "+steps234.Count;
   return steps234.Contains(row.Host)?position+" · "+run.Detail:
    position+" · "+run.Detail+(run.Next>now?" · следующая проверка "+ScenarioTime215(run.Next):" · шаг готов");
  }
  if(kind=="Needed"){
   string reason=InstallWaitText209(row,reportCache.GetValueOrDefault(row.Host),RebootViewFor40(row),now);
   return reason.Length>0?"Ожидается установка · "+reason:rule.Explanation;
  }
  if(rule.Steps.Length==0)return kind=="Working"?row.OutcomeHint.Split('\n')[0]:rule.Explanation;
  if(kind=="Unknown"&&!reportCache.ContainsKey(row.Host)&&!clientConnections.ContainsKey(row.Host))
   return "Нужны первые данные WSUS или подтверждение подключения";
  return rule.Name+" · готов к проверке";
 }

 void PaintScenario215(ComputerRow? row){
  if(ScenarioBar215==null)return;
  bool selected=row!=null&&ComputerGrid.SelectedItem is ComputerRow current&&current.Host==row.Host;
  if(selected&&row!=null){
   ScenarioBar215.Visibility=Visibility.Visible;
   string kind=ScenarioKind215(row,DateTimeOffset.UtcNow);
   var summary=ScenarioSummary215(row);
   ScenarioState215.Text=ShowMore069?.IsChecked==true?summary:Summary069(row);
   ScenarioState215.ToolTip=summary;
  }else if(row==null)ScenarioBar215.Visibility=Visibility.Collapsed;
  if(scenarioWindowRow215 is {} opened){RefreshScenarioWindow215(opened);RefreshScenarioQueue217();}
 }

 void RefreshScenarioWindow215(ComputerRow row){
  if(scenarioWindowSummary215==null||scenarioPause215==null||scenarioRetry215==null)return;
  var run=scenarios215.GetValueOrDefault(row.Host);
  var kind=ScenarioKind215(row,DateTimeOffset.UtcNow);
  string steps=string.Join("\n",ScenarioRuleFor215(kind).Steps.Select((step,i)=>(i+1)+". "+ScenarioStepName215(step)));
  string detail=ScenarioSummary215(row);
  var active=HostJobs39(row.Host).FirstOrDefault(entry=>IsWsusJob(entry.Job)&&ActiveTarget(entry.Target));
  if(active.Job!=null)detail+="\n"+active.Job.Name+" · "+Display36.Date(active.Job.Created)+" · "+ComputerRow.StatusText(active.Target.Status);
  detail+="\nСрок поиска Windows Update · "+(active.Job?.SearchTimeoutMinutes37??Math.Clamp(Store.Read("search-minutes37.json",20),1,120))+" мин";
  if(run is {WaitingLane234.Length:>0}){
   var waiting=scenarios215.Values.Where(r=>!r.Paused&&!r.Finished&&r.WaitingLane234==run.WaitingLane234)
    .OrderBy(r=>r.WaitingSince234).ToList();
   if(waiting.Contains(run)&&!Free234(run.WaitingLane234))detail+="\nПозиция "+(waiting.IndexOf(run)+1)+" из "+waiting.Count+" · повтор "+ScenarioTime215(run.Next);
  }
  if(run!=null&&!run.Finished&&run.Scope==ScenarioScope215(row))
   detail+="\nВыполнено действий: "+run.Operations+" · срок до "+ScenarioTime215(run.Started+ScenarioLimit215);
  var last060=HostJobs39(row.Host).FirstOrDefault(x=>IsWsusJob(x.Job)&&CurrentEndpoint(x.Target)&&CurrentIdentity(x.Target)&&x.Target.State?.Results.Any(s=>s.Kind is "UpdateScan" or "Updates")==true);
  var summary060=Result060(last060.Target?.State,reportCache.GetValueOrDefault(row.Host)?.Report);
  if(summary060.Length>0)detail+="\n"+summary060;
  scenarioWindowSummary215.Text=row.OutcomeHint.Split('\n')[0]+"\n\n"+detail+(steps.Length>0?"\n\n"+steps:"");
  scenarioPause215.Content=run?.Paused==true?"Продолжить":"Приостановить";
  scenarioRetry215.IsEnabled=CanCheckScenarioNow223(row);
 }

 bool CanCheckScenarioNow223(ComputerRow row)=>!closing&&!App.RecoveryPending57&&!ConnectionStore.Disconnected54(row.Host)&&
  !row.Target.AdDisabled&&!ForeignControl37(row.Host)&&!IdentityConflict58(row.Host)&&
  HeaderRebootJob(row)==null&&RebootViewFor40(row).Required!=true;

 void ScenarioDetails215_Click(object s,RoutedEventArgs e){
  if(ComputerGrid.SelectedItem is not ComputerRow currentRow)return;
  if(scenarioWindow215!=null){
   if(scenarioWindowRow215?.Host==currentRow.Host){scenarioWindow215.Activate();return;}
   scenarioWindow215.Close();
  }
  var window=new Window{Owner=this,Title="Сценарии WSUS · "+currentRow.Name,Width=680,Height=510,MinWidth=480,MinHeight=320,
   WindowStartupLocation=WindowStartupLocation.CenterOwner,ShowInTaskbar=false};
  window.SetResourceReference(Window.BackgroundProperty,"PanelSurface");
  window.SetResourceReference(Window.ForegroundProperty,"TextPrimary");
  var tabs=new TabControl{Margin=new(12)};
  var overview=new DockPanel{Margin=new(12)};
  var buttons=new WrapPanel{Margin=new(0,8,0,0)};
  DockPanel.SetDock(buttons,Dock.Bottom);overview.Children.Add(buttons);
  scenarioPause215=new Button{MinWidth=115,Margin=new(0,0,6,0)};
  scenarioPause215.Click+=(_,_)=>{
   if(scenarioWindowRow215 is not {} row)return;
   if(!scenarios215.TryGetValue(row.Host,out var run))scenarios215[row.Host]=run=new(){Scope=ScenarioScope215(row),Started=DateTimeOffset.UtcNow};
   run.Paused=!run.Paused;
   if(run.Paused)CancelQueuedScenario215(row.Host);
   else if(!run.Finished)run.Next=DateTimeOffset.UtcNow;
   SaveScenarios215();PaintScenario215(row);if(!run.Paused)Wake234();
  };
  buttons.Children.Add(scenarioPause215);
  AddActions234(buttons,()=>scenarioWindowRow215);
  scenarioRetry215=new Button{Content="Проверить сейчас · возможна установка даже без «Авто»"};
  scenarioRetry215.Click+=async(_,_)=>await Guard(async()=>{
   if(scenarioWindowRow215 is not {} row)return;
   if(!CanCheckScenarioNow223(row))return;
   await WsusJob("UpdateScan",row);
   PaintScenario215(row);
  });
  buttons.Children.Add(scenarioRetry215);
  scenarioWindowSummary215=new TextBlock{TextWrapping=TextWrapping.Wrap};
  overview.Children.Add(new ScrollViewer{Content=scenarioWindowSummary215,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
  tabs.Items.Add(new TabItem{Header="Выбранный компьютер",Content=overview});
  var catalog=new StackPanel{Margin=new(12)};
  var cases=new[]{"Compare","Stale","SyncError","Warning","Unreachable","Reboot","IdentityConflict","Access","Needed","Working","AdDisabled","Success"};
  catalog.Children.Add(new TextBlock{Text="Первые повторы через 5, 15 и 30 минут. Затем ежечасно до суток и раз в три часа до 72 часов. Ожидание очереди не расходует попытки.",
   TextWrapping=TextWrapping.Wrap,Margin=new(0,0,0,8)});
  foreach(var key in cases){
   var rule=ScenarioRuleFor215(key);
   catalog.Children.Add(new TextBlock{Text=rule.Name,FontWeight=FontWeights.SemiBold});
   catalog.Children.Add(new TextBlock{Text=rule.Explanation+(rule.Steps.Length>0?"\n"+string.Join(" → ",rule.Steps.Select(ScenarioStepName215)):""),
    TextWrapping=TextWrapping.Wrap,Margin=new(0,2,0,8)});
  }
  tabs.Items.Add(new TabItem{Header="Правила",Content=new ScrollViewer{Content=catalog,VerticalScrollBarVisibility=ScrollBarVisibility.Auto}});
  scenarioTabs217=tabs;
  scenarioQueueTab217=BuildScenarioQueue217();
  tabs.Items.Add(scenarioQueueTab217);
  tabs.SelectionChanged+=(_,_)=>RefreshScenarioQueue217(true);
  window.Content=tabs;scenarioWindow215=window;scenarioWindowRow215=currentRow;
  window.Closed+=(_,_)=>{
   scenarioWindow215=null;scenarioWindowRow215=null;scenarioWindowSummary215=null;scenarioPause215=null;scenarioRetry215=null;
   scenarioTabs217=null;scenarioQueueTab217=null;scenarioQueue217=null;scenarioAttention217=null;
  };
  RefreshScenarioWindow215(currentRow);
  window.Show();
 }

 TabItem BuildScenarioQueue217(){
  var layout=new DockPanel{Margin=new(12)};
  var actions=new WrapPanel{Margin=new(0,0,0,6)};
  AddActions234(actions,()=>(scenarioQueue217?.SelectedItem as ScenarioQueueEntry217)?.Row);
  DockPanel.SetDock(actions,Dock.Top);layout.Children.Add(actions);
  scenarioAttention217=new CheckBox{Content="Нужно моё действие",Margin=new(0,0,0,8)};
  scenarioAttention217.Checked+=(_,_)=>RefreshScenarioQueue217(true);
  scenarioAttention217.Unchecked+=(_,_)=>RefreshScenarioQueue217(true);
  DockPanel.SetDock(scenarioAttention217,Dock.Top);
  layout.Children.Add(scenarioAttention217);
  scenarioQueue217=new DataGrid{AutoGenerateColumns=false,IsReadOnly=true,CanUserAddRows=false,
   EnableRowVirtualization=true,SelectionMode=DataGridSelectionMode.Single,
   SelectionUnit=DataGridSelectionUnit.FullRow,HeadersVisibility=DataGridHeadersVisibility.Column};
  foreach(var (label,property,width) in new[]{
   ("Компьютер","Computer",112),("Состояние","Status",146),("Попытка","Attempt",62),
   ("Следующая проверка","Next",122),("Шаг или причина","Detail",0)}){
   var column=new DataGridTextColumn{Header=label,Binding=new System.Windows.Data.Binding(property),
    Width=width==0?new DataGridLength(1,DataGridLengthUnitType.Star):new DataGridLength(width),MinWidth=width==0?135:0};
   var textStyle=new Style(typeof(TextBlock));
   textStyle.Setters.Add(new Setter(TextBlock.MarginProperty,new Thickness(5,3,5,3)));
   textStyle.Setters.Add(new Setter(TextBlock.TextWrappingProperty,TextWrapping.Wrap));
   column.ElementStyle=textStyle;
   scenarioQueue217.Columns.Add(column);
  }
  scenarioQueue217.MouseDoubleClick+=(_,_)=>{
   if(scenarioQueue217.SelectedItem is ScenarioQueueEntry217 entry){
    scenarioWindowRow215=entry.Row;
    ComputerGrid.SelectedItem=entry.Row;
    scenarioWindow215!.Title="Сценарии WSUS · "+entry.Computer;
    scenarioTabs217!.SelectedIndex=0;
    RefreshScenarioWindow215(entry.Row);
   }
  };
  layout.Children.Add(scenarioQueue217);
  return new(){Header="Очередь",Content=layout};
 }

 void RefreshScenarioQueue217(bool force=false){
  if(scenarioTabs217?.SelectedItem!=scenarioQueueTab217||scenarioQueue217==null)return;
  var now=DateTimeOffset.UtcNow;
  if(!force&&now-scenarioQueueUpdated217<TimeSpan.FromSeconds(3))return;
  scenarioQueueUpdated217=now;
  var selected=(scenarioQueue217.SelectedItem as ScenarioQueueEntry217)?.Row;
  var old=refreshJobs39;refreshJobs39??=IndexJobs39(History);
  try{
   var rows=Computers.Select(row=>(Row:row,Run:scenarios215.GetValueOrDefault(row.Host)))
    .Where(pair=>pair.Run!=null&&pair.Run.Scope==ScenarioScope215(pair.Row)&&!pair.Run.Resolved217&&
     !pair.Row.Target.AdDisabled&&(scenarioAttention217?.IsChecked!=true||pair.Run is {Finished:true,Paused:false}))
    .OrderByDescending(pair=>pair.Run!.Finished).ThenBy(pair=>pair.Run!.Next)
    .Select(pair=>{
     var (row,run)=pair;var wait=CurrentReportWait61(row.Host);
     var next=wait!=null&&!ReportWaitExpired61(wait)?wait.Next:run!.Next;
     return new ScenarioQueueEntry217(row,row.Name,run!.Paused?"Приостановлен":run.Finished?"Требуется действие":ScenarioRuleFor215(run.Kind).Name,
      run.Attempts.ToString(),run.Finished||run.Paused||next<=now?"":ScenarioTime215(next),ScenarioSummary215(row));
    }).ToArray();
   if(scenarioQueue217.ItemsSource is IEnumerable<ScenarioQueueEntry217> prior&&prior.SequenceEqual(rows))return;
   scenarioQueue217.ItemsSource=rows;
   if(selected!=null)scenarioQueue217.SelectedItem=rows.FirstOrDefault(entry=>ReferenceEquals(entry.Row,selected));
  }finally{refreshJobs39=old;}
 }

 void CancelQueuedScenario215(string host){
  var pending=queue.Where(x=>x.Target.Host==host&&x.Target.Status=="Queued"&&x.Job.InstallScope209 is {RequestReport215:true}).ToArray();
  if(pending.Length==0)return;
  foreach(var (job,target) in pending){
   target.Status="Cancelled";
   target.State=new(){Status="Cancelled",Ended=DateTimeOffset.UtcNow.ToString("o")};
   target.Output="Сценарий приостановлен до отправки задания.";
   Sync(job);
  }
  var remaining=queue.Where(x=>x.Target.Status=="Queued").ToArray();
  queue.Clear();foreach(var request in remaining)queue.Enqueue(request);
  Save();
 }
}
