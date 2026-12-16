using System.Windows;
using System.Windows.Controls;
using DomainConsole.Shared;

namespace DomainConsole;

public partial class MainWindow {
 Window? scenarioWindow215;
 ComputerRow? scenarioWindowRow215;
 TextBlock? scenarioWindowSummary215;
 Button? scenarioPause215,scenarioRetry215;

 static string ScenarioTime215(DateTimeOffset moment)=>Display36.Date(moment.ToString("o"));
 string ScenarioSummary215(ComputerRow row){
  var now=DateTimeOffset.UtcNow;
  string kind=ScenarioKind215(row,now);
  var run=scenarios215.GetValueOrDefault(row.Host);
  if(run is {RetrySearch:true}&&kind is ("Error" or "SyncError" or "Warning" or "Stale"))kind=run.Kind;
  var rule=ScenarioRuleFor215(kind);
  if(run?.Paused==true)return "Сценарий приостановлен для этого ПК";
  if(kind is "Success" or "WsusHealthy" or "AdDisabled")return rule.Explanation;
  if(ConnectionStore.Disconnected54(row.Host))return "Подключение отключено вручную";
  if(CurrentReportWait61(row.Host) is {} wait&&!ReportWaitExpired61(wait))
   return "Ждём отчёт WSUS · следующая проверка "+ScenarioTime215(wait.Next)+" · до "+ScenarioTime215(wait.Until);
  if(run is {JobId.Length:>0}){
   var target=HostJobs39(row.Host).FirstOrDefault(x=>x.Job.Id==run.JobId).Target;
   if(target!=null&&ActiveTarget(target)){
    var state=target.State;
    string stage=state?.Stage.Length>0?state.Stage:ComputerRow.StatusText(target.Status);
    var progress=state!=null&&StatusReceiptFresh(target)&&state.Progress>0?" · "+state.Progress+"%":"";
    return "Контрольный поиск · "+stage+progress;
   }
  }
  if(kind=="Reboot"&&RebootViewFor40(row).Fresh)return "Ждём перезагрузку Windows · режим и время определяет действующее задание или политика";
  if(TransportBudget41.Paused)return "Сценарий на паузе · опрос выключен";
  if(!AutoServiceEnabled)return "Сценарий на паузе · «Авто» выключено";
  if(run!=null&&run.Scope==ScenarioScope215(row)&&
     (run.Kind==kind||run.Finished&&ScenarioExpired215(run,now)&&run.Kind is not ("Success" or "WsusHealthy"))){
   if(run.Finished)return run.Detail;
   string position=run.Step>=rule.Steps.Length?"Проверяем итог":"Шаг "+(run.Step+1)+" из "+rule.Steps.Length;
   if(run.Attempts>0)position+=" · повтор "+run.Attempts+" из "+ScenarioRetries215.Length;
   return activeScenarioHost215==row.Host?position+" · "+run.Detail:
    position+" · "+run.Detail+(run.Next>now?" · следующая попытка "+ScenarioTime215(run.Next):" · ожидает свободного места в очереди");
  }
  if(rule.Steps.Length==0)return kind is "Working" or "Needed"?row.OutcomeHint.Split('\n')[0]:rule.Explanation;
  if(kind=="Unknown"&&!reportCache.ContainsKey(row.Host)&&!clientConnections.ContainsKey(row.Host))
   return "Нужны первые данные WSUS или подтверждение подключения";
  return rule.Name+" · в очереди";
 }

 void PaintScenario215(ComputerRow? row){
  if(ScenarioBar215==null)return;
  bool selected=row!=null&&ComputerGrid.SelectedItem is ComputerRow current&&current.Host==row.Host;
  if(selected&&row!=null){
   ScenarioBar215.Visibility=Visibility.Visible;
   string kind=ScenarioKind215(row,DateTimeOffset.UtcNow);
   var summary=ScenarioSummary215(row);
   ScenarioState215.Text=kind is "Success" or "WsusHealthy"?"":summary;
   ScenarioState215.ToolTip=summary;
  }else if(row==null)ScenarioBar215.Visibility=Visibility.Collapsed;
  if(scenarioWindowRow215 is {} opened)RefreshScenarioWindow215(opened);
 }

 void RefreshScenarioWindow215(ComputerRow row){
  if(scenarioWindowSummary215==null||scenarioPause215==null||scenarioRetry215==null)return;
  var run=scenarios215.GetValueOrDefault(row.Host);
  var kind=ScenarioKind215(row,DateTimeOffset.UtcNow);
  string steps=string.Join("\n",ScenarioRuleFor215(kind).Steps.Select((step,i)=>(i+1)+". "+ScenarioStepName215(step)));
  string detail=ScenarioSummary215(row);
  if(run is { Operations:>0 }&&!run.Finished&&run.Scope==ScenarioScope215(row))
   detail+="\nДействий: "+run.Operations+" из "+ScenarioOperationLimit215+" · срок до "+ScenarioTime215(run.Started+ScenarioLimit215);
  scenarioWindowSummary215.Text=row.OutcomeHint.Split('\n')[0]+"\n\n"+detail+(steps.Length>0?"\n\n"+steps:"");
  scenarioPause215.Content=run?.Paused==true?"Продолжить":"Приостановить";
  scenarioRetry215.IsEnabled=AutoInstallAllowed209()&&run?.Paused!=true&&!ConnectionStore.Disconnected54(row.Host)&&
   !row.Target.AdDisabled&&!HostJobs39(row.Host).Any(x=>IsWsusJob(x.Job)&&ActiveTarget(x.Target))&&
   ScenarioRuleFor215(kind).Steps.Length>0;
 }

 void ScenarioDetails215_Click(object s,RoutedEventArgs e){
  if(ComputerGrid.SelectedItem is not ComputerRow row)return;
  if(scenarioWindow215!=null){
   if(scenarioWindowRow215?.Host==row.Host){scenarioWindow215.Activate();return;}
   scenarioWindow215.Close();
  }
  var window=new Window{Owner=this,Title="Сценарии WSUS · "+row.Name,Width=680,Height=510,MinWidth=480,MinHeight=320,
   WindowStartupLocation=WindowStartupLocation.CenterOwner,ShowInTaskbar=false};
  window.SetResourceReference(Window.BackgroundProperty,"PanelSurface");
  window.SetResourceReference(Window.ForegroundProperty,"TextPrimary");
  var tabs=new TabControl{Margin=new(12)};
  var overview=new DockPanel{Margin=new(12)};
  var buttons=new WrapPanel{Margin=new(0,8,0,0)};
  DockPanel.SetDock(buttons,Dock.Bottom);overview.Children.Add(buttons);
  scenarioPause215=new Button{MinWidth=115,Margin=new(0,0,6,0)};
  scenarioPause215.Click+=(_,_)=>{
   if(!scenarios215.TryGetValue(row.Host,out var run))scenarios215[row.Host]=run=new(){Scope=ScenarioScope215(row),Started=DateTimeOffset.UtcNow};
   run.Paused=!run.Paused;
   if(run.Paused)CancelQueuedScenario215(row.Host);
   else if(!run.Finished)run.Next=DateTimeOffset.UtcNow;
   SaveScenarios215();PaintScenario215(row);
  };
  buttons.Children.Add(scenarioPause215);
  scenarioRetry215=new Button{Content="Проверить сейчас"};
  scenarioRetry215.Click+=async(_,_)=>await Guard(async()=>{
   var run=scenarios215.GetValueOrDefault(row.Host);
   if(run?.Paused==true||!AutoInstallAllowed209())return;
   if(run?.Finished==true)scenarios215.Remove(row.Host);
   else if(run!=null)run.Next=DateTimeOffset.UtcNow;
   SaveScenarios215();PaintScenario215(row);
   await AdvanceScenarios215(row);
  });
  buttons.Children.Add(scenarioRetry215);
  scenarioWindowSummary215=new TextBlock{TextWrapping=TextWrapping.Wrap};
  overview.Children.Add(new ScrollViewer{Content=scenarioWindowSummary215,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
  tabs.Items.Add(new TabItem{Header="Выбранный компьютер",Content=overview});
  var catalog=new StackPanel{Margin=new(12)};
  var cases=new[]{"Compare","Stale","SyncError","Warning","Unreachable","Reboot","IdentityConflict","Access","Needed","Working","AdDisabled","Success"};
  catalog.Children.Add(new TextBlock{Text="Повторы шага через 2, 5 и 15 минут. На одну цепочку отводится до 12 действий и одного часа.",
   TextWrapping=TextWrapping.Wrap,Margin=new(0,0,0,8)});
  foreach(var key in cases){
   var rule=ScenarioRuleFor215(key);
   catalog.Children.Add(new TextBlock{Text=rule.Name,FontWeight=FontWeights.SemiBold});
   catalog.Children.Add(new TextBlock{Text=rule.Explanation+(rule.Steps.Length>0?"\n"+string.Join(" → ",rule.Steps.Select(ScenarioStepName215)):""),
    TextWrapping=TextWrapping.Wrap,Margin=new(0,2,0,8)});
  }
  tabs.Items.Add(new TabItem{Header="Правила",Content=new ScrollViewer{Content=catalog,VerticalScrollBarVisibility=ScrollBarVisibility.Auto}});
  window.Content=tabs;scenarioWindow215=window;scenarioWindowRow215=row;
  window.Closed+=(_,_)=>{scenarioWindow215=null;scenarioWindowRow215=null;scenarioWindowSummary215=null;scenarioPause215=null;scenarioRetry215=null;};
  RefreshScenarioWindow215(row);
  window.Show();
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
