using System.IO;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using DomainConsole.Shared;
namespace DomainConsole;

public sealed class OverviewSettings {public bool Automatic {get;set;}=true;public int Hours {get;set;}=24;public bool ShowDisabled {get;set;}=true;}
public sealed class OverviewReply {public string Host {get;set;}="";public bool Found {get;set;}public WsusReport? Report {get;set;}public string Error {get;set;}="";}
public sealed record OverviewResult(string Kind,string Hint);
public partial class MainWindow {
 readonly List<string> workHosts=Store.Read("work-computers.json",new List<string>());
 readonly HashSet<string> statusFilter=new(Store.Read("status-filter.json",new List<string>()),StringComparer.OrdinalIgnoreCase);
 readonly Dictionary<string,string> overviewErrors=new(StringComparer.OrdinalIgnoreCase);
 OverviewSettings overviewSettings=Store.Read("overview-settings.json",new OverviewSettings());
 CancellationTokenSource? overviewCancel;bool overviewRunning,overviewPaused;DateTimeOffset nextOverview=Store.Read("overview-next43.json",DateTimeOffset.UtcNow.AddSeconds(3));
 readonly List<string> overviewPending45=Store.Read("overview-pending45.json",new List<string>());
 readonly Dictionary<string,DateTimeOffset> overviewDue45=Store.Read("overview-due45.json",new Dictionary<string,DateTimeOffset>());
 readonly Dictionary<string,int> overviewAttempts45=Store.Read("overview-attempts45.json",new Dictionary<string,int>());
 string treeAnchor="",recentAnchor="";string statusScope=Store.Read("status-scope.json","");
 static readonly (string Key,string Label)[] StatusCategories={
  ("IdentityConflict","Дубли / конфликты ID"),("Working","Выполняется операция"),("AdDisabled","Отключены в AD"),("Error","Ошибка установки / задания"),("SyncError","Последний поиск: ошибка"),("Warning","Требует внимания"),("Discrepancy","Расхождение клиента и WSUS"),("ReportPending","Ожидается подтверждение WSUS"),("Reboot","Нужна перезагрузка"),("Success","Последняя полная проверка успешна"),("WsusHealthy","Норма по свежему отчёту WSUS"),("WsusIncomplete","Неполные данные WSUS"),("Needed","Есть необходимые обновления"),("Stale","Отчёт устарел"),("NoWsus","Нет в WSUS"),("Unreachable","Нет связи WinRM"),("Access","Нет доступа"),("Connected","Связь подтверждена"),("Unknown","Нет данных")};
 string OverviewServer=>activeWsus.Host.Trim()+":"+activeWsus.Port;
 int source242;
 bool CacheMatches(CachedWsusReport cached)=>cached.Ssl242==activeWsus.Ssl&&cached.Server.Equals(OverviewServer,StringComparison.OrdinalIgnoreCase)&&(cached.Host41.Length==0||SavedEvidence55.Matches(cached.Endpoint41,new TargetRecord{Host=cached.Host41}));
 OverviewResult OverviewStatus(ComputerRow row){var status=AssessClient41(row);return new(status.Kind,status.Title+"\n"+status.Details);}

 static bool AccessError(string error)=>error.Contains("0x80070005",StringComparison.OrdinalIgnoreCase)||error.Contains("Access is denied",StringComparison.OrdinalIgnoreCase)||error.Contains("отказано в доступе",StringComparison.OrdinalIgnoreCase)||error.Contains("доступ запрещ",StringComparison.OrdinalIgnoreCase)||error.Contains("от имени администратора",StringComparison.OrdinalIgnoreCase);
 void AddStatusRows(bool mark,bool problems=false){var rows=problems?Computers.Where(r=>InStatusScope207(r)&&StatusForHost207(r.Host).Any(t=>t is "Error" or "SyncError" or "Warning" or "Reboot" or "NoWsus" or "Unreachable" or "Access")).ToList():ScopedStatusRows();
  if(rows.Count==0){Notify("По выбранным статусам компьютеров нет.");return;}
  var window=new Window{Owner=this,Title=mark?"Отметить компьютеры":"Добавить в работу",Width=490,Height=450,WindowStartupLocation=WindowStartupLocation.CenterOwner};var panel=new DockPanel{Margin=new(16)};window.Content=panel;var info=new TextBlock{Text="Компьютеров: "+rows.Count+". Область: "+(statusScope.Length>0?statusScope:"весь список")+"; с учётом поиска.\nСтатусы: "+(problems?"проблемы":statusFilter.Count==0?"все":string.Join(", ",StatusCategories.Concat(QuickStatus207.Select(status=>(status.Key,status.Label))).Where(c=>statusFilter.Contains(c.Key)).DistinctBy(c=>c.Key).Select(c=>c.Label)))+".\nЗадания не запускаются."+(mark?" Галочки остальных ПК сохранятся.":" Галочки не меняются."),TextWrapping=TextWrapping.Wrap,Margin=new(0,0,0,8)};DockPanel.SetDock(info,Dock.Top);panel.Children.Add(info);var buttons=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};DockPanel.SetDock(buttons,Dock.Bottom);panel.Children.Add(buttons);var yes=new Button{Content=mark?"Отметить":"Добавить",IsDefault=true};yes.Click+=(s,a)=>window.DialogResult=true;buttons.Children.Add(yes);buttons.Children.Add(new Button{Content="Отмена",IsCancel=true});panel.Children.Add(new ListBox{ItemsSource=rows.Select(r=>r.Host+" · "+r.OutcomeHint.Split('\n')[0]).ToList()});if(window.ShowDialog()!=true)return;
  if(mark){batchSelecting=true;try{foreach(var row in rows)row.Selected=!row.Target.AdDisabled;}finally{batchSelecting=false;}UpdateSelectionCount();}else{SetStatusFilter207(null);PromoteRecent(rows.Select(r=>r.Host),true);}Notify((mark?"Отмечено: ":"Добавлено в работу: ")+rows.Count);
 }
 void SetupOverview(){overviewSettings.Hours=Math.Clamp(overviewSettings.Hours,1,168);OverviewAutomatic.IsChecked=overviewSettings.Automatic;OverviewHours.Text=overviewSettings.Hours.ToString();Restore612();RequestOverviewSoon();RenderOverview61();}
 void RequestOverviewSoon(){if(nextOverview<=DateTimeOffset.UtcNow)nextOverview=DateTimeOffset.UtcNow.AddSeconds(3);}
 void OverviewTick(){RenderOverview61();if(!TransportBudget41.Paused&&!closing&&(manualPass611||overviewSettings.Automatic)&&!overviewPaused&&!overviewRunning&&(!overviewSettings.Automatic||DateTimeOffset.UtcNow<nextOverview))_=RetryFailedReports234();if(!TransportBudget41.Paused&&!closing&&overviewSettings.Automatic&&!overviewPaused&&!overviewRunning&&DateTimeOffset.UtcNow>=nextOverview&&!string.IsNullOrWhiteSpace(activeWsus.Host))_=RunOverview();}
 async void OverviewRefresh_Click(object sender,RoutedEventArgs e){if(overviewRunning||retryingReports234){overviewRun61.Stopped612=overviewPaused=true;overviewCancel?.Cancel();overviewRun61.Phase="Остановка обзора…";RenderOverview61();return;}overviewPaused=false;await RunOverview(true);}
 public static List<ComputerRow> OrderForOverview(IEnumerable<ComputerRow> computers,IEnumerable<string> work,IEnumerable<string> recent){var priority=work.Concat(recent).Distinct(StringComparer.OrdinalIgnoreCase).ToList();return computers.OrderBy(r=>{int i=priority.FindIndex(h=>h.Equals(r.Host,StringComparison.OrdinalIgnoreCase));return i<0?int.MaxValue:i;}).DistinctBy(r=>r.Host,StringComparer.OrdinalIgnoreCase).ToList();}
 static (int Attempts,DateTimeOffset? Next) OverviewRetryPolicy45(bool failed,bool deferred,int attempts,DateTimeOffset now,DateTimeOffset allowed){int count=attempts+(deferred?0:1);return (count,!failed||count>=3||allowed==DateTimeOffset.MaxValue?null:allowed>now.AddMinutes(2)?allowed:now.AddMinutes(2));}
 DateTimeOffset OverviewNext45()=>overviewPending45.Count==0?DateTimeOffset.UtcNow.AddHours(overviewSettings.Hours):overviewPending45.Select(h=>overviewDue45.GetValueOrDefault(h,DateTimeOffset.UtcNow.AddMinutes(2))).Min();
 static async Task<T> AwaitOverviewResult47<T>(Task<T> pending,CancellationToken token){var result=await pending;token.ThrowIfCancellationRequested();return result;}
 static bool IsCheckSource(object source){for(var d=source as DependencyObject;d!=null;d=d is Visual?VisualTreeHelper.GetParent(d):LogicalTreeHelper.GetParent(d)){if(d is CheckBox)return true;if(d is TreeViewItem or ListBoxItem)break;}return false;}
 List<ComputerRow> VisibleTreeRows(){var result=new List<ComputerRow>();void Walk(ItemsControl parent){foreach(TreeViewItem item in parent.Items){if(item.Visibility!=Visibility.Visible)continue;if(item.Tag is ComputerRow row)result.Add(row);if(item.IsExpanded)Walk(item);}}Walk(OuTree);return result;}
 void MarkRange(ComputerRow row,List<ComputerRow> visible,bool value,bool shift,bool recent){var anchor=recent?recentAnchor:treeAnchor;int a=visible.FindIndex(r=>r.Host.Equals(anchor,StringComparison.OrdinalIgnoreCase)),b=visible.IndexOf(row);batchSelecting=true;try{if(shift&&a>=0&&b>=0){foreach(var item in visible.Skip(Math.Min(a,b)).Take(Math.Abs(b-a)+1))item.Selected=value&&!item.Target.AdDisabled;}else{row.Selected=value;if(recent)recentAnchor=row.Host;else treeAnchor=row.Host;}}finally{batchSelecting=false;}}
 bool MarkRowFromClick(ComputerRow row,Func<List<ComputerRow>> visible,ModifierKeys modifiers,bool recent){
  bool shift=modifiers.HasFlag(ModifierKeys.Shift);
  if(!shift&&!modifiers.HasFlag(ModifierKeys.Control)){
   if(recent)recentAnchor=row.Host;else treeAnchor=row.Host;
   return false;
  }
  MarkRange(row,visible(),shift||!row.Selected,shift,recent);
  UpdateSelectionCount();
  return true;
 }
 void Recent_PreviewMouseDown(object sender,MouseButtonEventArgs e){
  if(Ancestor<DockPanel>(e.OriginalSource as DependencyObject)?.Tag as string=="ReadyDivider"){e.Handled=true;return;}
  if(Ancestor<Button>(e.OriginalSource as DependencyObject)?.Tag as string=="Needed37"||IsCheckSource(e.OriginalSource))return;
  var item=ItemsControl.ContainerFromElement(RecentList,e.OriginalSource as DependencyObject) as ListBoxItem;
  if(item?.DataContext is not ComputerRow row||!MarkRowFromClick(row,()=>RecentComputers.ToList(),Keyboard.Modifiers,true))return;
  ComputerGrid.SelectedItem=row;RecentList.SelectedItem=row;ShowCurrent();e.Handled=true;
 }
 void RefreshRebootHeader(){if(HeaderReboot==null)return;if(ComputerGrid.SelectedItem is not ComputerRow row){HeaderReboot.IsEnabled=false;HeaderAbortReboot.Visibility=Visibility.Collapsed;HeaderWsusStatus.Text="";return;}HeaderReboot.IsEnabled=true;PostRebootInfo.Visibility=rebootWatches.TryGetValue(row.Host,out var watched)&&!watched.Done?Visibility.Visible:Visibility.Collapsed;var status=OverviewStatus(row);var execution34=ExecutionRow(row,MainTabs.SelectedItem==WsusTab);bool active34=IsCurrentExecution(execution34.Target.Status);HeaderWsusStatus.Text="";HeaderWsusStatus.ToolTip=RebootReason(row).Length>0?RebootReason(row):status.Hint.Split('\n')[0];HeaderWsusStatus.Foreground=status.Kind switch {"Error"=>Theme.Tone("Error"),"Warning" or "Reboot"=>Theme.Tone(status.Kind),"Success"=>Theme.Tone("Success"),"Stale"=>Theme.Tone("Info"),_=>Theme.Brush("TextMuted")};var scheduled=HeaderRebootJob(row);HeaderAbortReboot.Visibility=scheduled!=null&&CanAbort061(row.Host,scheduled)?Visibility.Visible:Visibility.Collapsed;HeaderReboot.Content=UiIcon32.Create("reboot");HeaderReboot.SetResourceReference(Control.ForegroundProperty,status.Kind=="Reboot"||RebootReason(row).Length>0?"RebootText":"InfoText");HeaderReboot.ToolTip=RebootViewFor40(row).Title+"\n"+RebootViewFor40(row).Details+"\nПерезагрузка только текущего ПК: "+row.Host+". Задержка и сообщение выбираются в подтверждении.";}
 async void HeaderReboot_Click(object sender,RoutedEventArgs e)=>await Guard(async()=>{var row=Current();var previous=HeaderRebootJob(row);
  if(previous!=null&&(!RetryReboot067(row,previous))){Notify("Идёт передача или отсчёт перезагрузки. Сначала отмените назначение.");return;}
  string retry=previous?.Id??"";
  if(retry.Length==0&&rebootWatches.TryGetValue(row.Host,out var last)&&last.Done&&last.ReadyAfter==default&&last.DispatchExitCode is null or 0)retry=last.JobId;
  if(retry.Length>0&&MessageBox.Show(this,"Прежний запрос мог быть принят. Повторить перезагрузку "+row.Host+"? Действующий отсчёт повторён не будет.","Повторная отправка",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
  var endpoint=ConnectionStore.Capture(row.Target);var window=new Window{Owner=this,Title="Перезагрузка · "+row.Host,Width=540,SizeToContent=SizeToContent.Height,WindowStartupLocation=WindowStartupLocation.CenterOwner};var panel=new StackPanel{Margin=new(20)};window.Content=panel;panel.Children.Add(RebootDialogEvidence40(row));panel.Children.Add(new TextBlock{Text="Только текущий компьютер: "+row.Host,FontWeight=FontWeights.SemiBold});panel.Children.Add(new TextBlock{Text="Остальные галочки не влияют. Сохраните документы на клиенте.",TextWrapping=TextWrapping.Wrap});panel.Children.Add(new TextBlock{Text="Задержка в секундах (0–86400)"});var delay=new TextBox{Text="60"};panel.Children.Add(delay);var message=new TextBox{Text="Плановая перезагрузка. Сохраните документы.",MaxLength=400};panel.Children.Add(message);bool force=false;var scan=new CheckBox{Content="Проверить обновления после перезагрузки",IsChecked=true,ToolTip="После подтверждения новой загрузки выполняется один поиск. Установка зависит от переключателя Авто."};panel.Children.Add(scan);var actions=new WrapPanel();panel.Children.Add(actions);var run=new Button{Content="Перезагрузить",IsDefault=true};actions.Children.Add(run);
  var forced=new Button{Content="Принудительно перезагрузить"};actions.Children.Add(forced);
  actions.Children.Add(new Button{Content="Отмена",IsCancel=true});
  run.Click+=(s,a)=>Confirm(false);forced.Click+=(s,a)=>Confirm(true);
  void Confirm(bool destructive){
   if(destructive&&MessageBox.Show(window,"Принудительно закрыть приложения на "+row.Host+"? Несохранённые данные будут потеряны.","Подтвердите перезагрузку",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
   force=destructive;if(!int.TryParse(delay.Text,out var seconds)||seconds<0||seconds>86400){MessageBox.Show(window,"Укажите задержку 0–86400 секунд.");return;}window.DialogResult=true;};if(window.ShowDialog()!=true)return;
  // Windows shutdown /t > 0 implies /f. Delay in the agent script keeps force-close opt-in.
  if(!CurrentEndpoint(endpoint)||!CurrentIdentity(endpoint)){Notify("Цель подключения изменилась. Команда не передана.");return;}
  int wait=int.Parse(delay.Text);var code=HeaderRebootCode(wait,message.Text,force,retry);
  // Direct independent control lane, exactly the captured host, no second target picker.
  await SubmitHeaderReboot(row,code,wait,scan.IsChecked==true,previous);
 });
 public static string HeaderRebootCode(int wait,string message,bool force,string retry=""){
  if(wait<0||wait>86400)throw new ArgumentOutOfRangeException(nameof(wait));
  string text=message.Replace("\r"," ").Replace("\n"," ");
  return EnterRebootDispatch.Replace("{{PREVIOUS067}}",Guid.TryParse(retry,out var prior)?prior.ToString():"")+"\nWrite-Output "+PowerShellBridge.Literal("Перезагрузка через "+wait+" сек: "+text)+";"+
   "$dcPlanPath=Join-Path $env:ProgramData 'DomainConsoleCSharp\\{{REBOOT_JOB}}\\reboot-plan.json';$dcNow=[DateTime]::UtcNow;$dcOs=Get-CimInstance Win32_OperatingSystem -ErrorAction Stop;$dcPlan=@{RequestedUtc=$dcNow.ToString('o');DueUtc=$dcNow.AddSeconds("+wait+").ToString('o');BeforeBootUtc=$dcOs.LastBootUpTime.ToUniversalTime().ToString('o')};function Save-DcRebootPlan {$dcPlan|ConvertTo-Json -Compress|Set-Content -LiteralPath $dcPlanPath -Encoding UTF8};Save-DcRebootPlan;"+
   "$dcCancelPath=Join-Path $env:ProgramData 'DomainConsoleCSharp\\{{REBOOT_JOB}}\\reboot-cancel.flag';$dcDeadline=$dcNow.AddSeconds("+wait+");"+
   (wait>0?"try { & msg.exe * /time:"+Math.Min(wait,300)+" "+PowerShellBridge.Literal("Перезагрузка через "+wait+" секунд. "+text)+" 2>$null | Out-Null } catch { Write-Output 'Сообщение пользователю доставить не удалось.' };while([DateTime]::UtcNow -lt $dcDeadline){if(Test-Path -LiteralPath $dcCancelPath){$dcPlan.Cancelled=$true;Save-DcRebootPlan;Write-Output 'Перезагрузка отменена';exit 0};Start-Sleep -Milliseconds 200};":"")+
   "if(Test-Path -LiteralPath $dcCancelPath){$dcPlan.Cancelled=$true;Save-DcRebootPlan;Write-Output 'Перезагрузка отменена';exit 0};"+
   "$dcPlan.DispatchUtc=[DateTime]::UtcNow.ToString('o');Save-DcRebootPlan;try{& shutdown.exe /r /t 0 "+(force?"/f ":"")+"/c "+PowerShellBridge.Literal(text)+";$dcExit=$LASTEXITCODE;$dcPlan.DispatchExitCode=$dcExit;if($dcExit -ne 0){$dcPlan.DispatchError='shutdown: код '+$dcExit};Save-DcRebootPlan;if($dcExit -ne 0){exit $dcExit};Write-Output 'Команда перезагрузки принята Windows. Факт перезагрузки проверяется по времени загрузки.'}catch{$dcPlan.DispatchError=$_.Exception.Message;Save-DcRebootPlan;throw}"+LeaveRebootDispatch;
 }
 readonly Dictionary<string,RebootAdmission> rebootAdmissions=new(StringComparer.OrdinalIgnoreCase);
 static bool Independent234(RemoteJob job)=>job.IndependentControl||
  job.Manual56&&job.OutputChannel=="Commands"&&job.Steps.All(s=>!s.TouchesUpdates&&s.Kind is "PowerShell" or "CMD" or "Diagnostics" or "ClientDiagnostics");
 bool HoldForHeaderReboot(RemoteJob job,TargetRecord target)=>!target.Priority234&&!job.Recovery610&&!Independent234(job)&&rebootWatches.TryGetValue(target.Host,out var watch)&&!watch.Done&&watch.JobId!=job.Id&&watch.FollowupId!=job.Id&&History.Any(j=>j.Id==watch.JobId&&j.Name=="Перезагрузка текущего компьютера");
 void RetireQueuedAfterBoot(string host,RebootWatch watch){
  bool Retire(RemoteJob job,TargetRecord t)=>!Independent234(job)&&
   !(DateTimeOffset.TryParse(watch.LastBootUtc,out var boot)&&DateTimeOffset.TryParse(job.Created,out var created)&&created>=boot)&&job.Id!=watch.JobId&&job.Id!=watch.FollowupId&&t.Host.Equals(host,StringComparison.OrdinalIgnoreCase)&&t.Status=="Queued";
  var keep=queue.Where(x=>!Retire(x.Job,x.Target)).ToList();queue.Clear();foreach(var x in keep)queue.Enqueue(x);
  bool changed=false;
  foreach(var job in History){
   var targets=job.Targets.Where(t=>Retire(job,t)).ToList();if(targets.Count==0)continue;
   foreach(var target in targets){target.Status="InterventionRequired";target.Output="Клиент перезагрузился. Задание не передано. Проверьте его актуальность перед новым запуском.";}
   Sync(job);changed=true;
  }
  if(changed)Save();
 }
 RemoteJob? HeaderRebootJob(ComputerRow row){
  if(!rebootWatches.TryGetValue(row.Host,out var w))
   return HostJobs39(row.Host).FirstOrDefault(x=>x.Job.Name=="Перезагрузка текущего компьютера"&&
    x.Job.IndependentControl&&x.Target.Status=="Queued"&&x.Target.State==null).Job;
  if(w.Done||w.ReadyAfter!=default)return null;
  var pair=HostJobs39(row.Host).FirstOrDefault(x=>x.Job.Id==w.JobId&&x.Job.Name=="Перезагрузка текущего компьютера");
  if(pair.Target==null||pair.Target.Status is "Failed" or "Cancelled" or "LaunchRejected" or "AccessDenied")return null;
  return pair.Job;
 }
 bool CanAbort061(string host,RemoteJob job)=>!rebootWatches.TryGetValue(host,out var watch)?
  job.Targets.Any(t=>t.Host.Equals(host,StringComparison.OrdinalIgnoreCase)&&t.Status=="Queued"&&t.State==null):
  watch.JobId==job.Id&&
  !watch.Done&&watch.ReadyAfter==default&&watch.DispatchUtc.Length==0&&watch.DispatchExitCode==null&&
  (rebootAdmissions.TryGetValue(job.Id,out var admission061)&&admission061.Waiting061||watch.Delay061!=0&&watch.Confirmed&&watch.ExpectedUtc>DateTimeOffset.UtcNow);
 async void HeaderAbortReboot_Click(object sender,RoutedEventArgs e)=>await Guard(async()=>{var row=Current();var job=HeaderRebootJob(row);if(job==null||!CanAbort061(row.Host,job)){Notify("Нет назначенной этой кнопкой перезагрузки.");return;}if(MessageBox.Show(this,"Отменить перезагрузку "+row.Host+"?", "Перезагрузка",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;if(HeaderRebootJob(row)?.Id!=job.Id||!CanAbort061(row.Host,job)){Notify("Период отмены уже завершён.");return;}var target=job.Targets.First(t=>t.Host.Equals(row.Host,StringComparison.OrdinalIgnoreCase));if(rebootAdmissions.TryGetValue(job.Id,out var pending)&&pending.Cancel()){Notify("Отменено до передачи клиенту");return;}if(target.Status=="Queued"&&target.State==null){var keep=queue.Where(x=>x.Job!=job||x.Target!=target).ToList();queue.Clear();foreach(var item in keep)queue.Enqueue(item);target.Status="Cancelled";Save();RefreshOutcomes();}else{await remote.RequestRebootCancellation(target,job.Id);await Task.Delay(350);await Poll(new ComputerRow(target,job.Id));}Notify("Запрошена отмена назначенной перезагрузки. Проверьте результат задания.");});
 bool RetryReboot067(ComputerRow row,RemoteJob job)=>
  !rebootAdmissions.ContainsKey(job.Id)&&rebootWatches.TryGetValue(row.Host,out var watch)&&watch.JobId==job.Id&&
  !job.Targets.Any(t=>t.Status is "Queued" or "Sending")&&
  (watch.Confirmed?watch.ExpectedUtc<=DateTimeOffset.UtcNow:
    DateTimeOffset.TryParse(watch.RequestedUtc,out var at)&&at.AddSeconds(watch.Delay061??0)<=DateTimeOffset.UtcNow);
 async Task SubmitHeaderReboot(ComputerRow row,string code,int delaySeconds,bool scanAfter=false,RemoteJob? prior=null){
  if(!await EnsureEndpointCredentials(new(){row})){Notify("Назначение отменено до отправки");return;}
  if(HeaderRebootJob(row)!=prior||prior!=null&&!RetryReboot067(row,prior)){
   Notify("Состояние перезагрузки изменилось. Повтор не передан.");return;
  }
  historyViewId="";var job=new RemoteJob{Manual56=true,ScanAfterReboot=scanAfter,ExplicitRebootScan51=scanAfter,Name="Перезагрузка текущего компьютера",OutputChannel="Commands",IndependentControl=true,Steps=new(){new(){Name="Перезагрузка текущего компьютера",Kind="PowerShell",Code=code}},Targets=new(){new(){Name=row.Name,Host=row.Host,OU=row.OU,OS=row.OS,Status="Queued"}}};job.Targets[0]=ConnectionStore.Capture(row.Target);job.Targets[0].Status="Queued";job.Targets[0].State=null;job.Targets[0].Output="";job.Steps[0].Code=job.Steps[0].Code.Replace("{{REBOOT_JOB}}",job.Id);WatchReboot(job,row.Host,delaySeconds);History.Insert(0,job);job.Targets[0].Status="Sending";confirmedJobs.Add(job.Id+row.Host);RememberComputer(row.Host);Save();Sync(job);ShowCurrent();using var admission=new RebootAdmission();rebootAdmissions[job.Id]=admission;try{await SendOne(job,job.Targets[0],admission);}finally{rebootAdmissions.Remove(job.Id);}
 if(job.Targets[0].Status is "LaunchRejected" or "Failed" or "AccessDenied" or "Cancelled"){var watch=rebootWatches[row.Host];if(watch.JobId!=job.Id)return;watch.Done=true;watch.Phase="Перезагрузка не передана";watch.LastError=job.Targets[0].Output;QueueWrite236("reboot-watches.json",rebootWatches);RefreshOutcomes();}
}
}



