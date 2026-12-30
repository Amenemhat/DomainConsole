using System.Windows;
using System.Windows.Controls;
using System.Text.RegularExpressions;
using DomainConsole.Shared;
namespace DomainConsole;
public sealed class UpdateConflictChoice:Window {
 public string Choice {get;private set;}="cancel";
 bool modeless60;
 public Task<bool> Decide60(){modeless60=true;var result=new TaskCompletionSource<bool>();Closed+=(s,e)=>result.TrySetResult(Choice!="cancel");Show();return result.Task;}
 public UpdateConflictChoice(Window owner,string message,bool servicing){Owner=owner;Title="Windows Update · выбор действия";Width=620;SizeToContent=SizeToContent.Height;WindowStartupLocation=WindowStartupLocation.CenterOwner;var panel=new StackPanel{Margin=new(18)};Content=panel;panel.Children.Add(new TextBox{Text=message,IsReadOnly=true,TextWrapping=TextWrapping.Wrap,MaxHeight=220,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Margin=new(0,0,0,12)});Add("Выполнить сейчас — несмотря на предупреждение","now");Add("Дождаться завершения обновлений", "wait");Add("Остановить выбранное задание…", "stop");Add("Остановить все перечисленные задания…", "all");Add(servicing?"Запросить остановку обновлений и выполнить команду":"Остановить и повторить задание", "repeat");Add("Остановить и повторить с перезапуском выбранных служб…", "services");Add("Отмена", "cancel");void Add(string text,string value){var b=new Button{Content=text,Margin=new(0,3,0,3),Padding=new(9)};b.Click+=(s,e)=>{Choice=value;if(modeless60)Close();else DialogResult=value!="cancel";};panel.Children.Add(b);}}
}
public sealed class ServiceRestartChoice:Window {
 readonly Dictionary<string,CheckBox> boxes=new();readonly CheckBox all=new(){Content="Выбрать все службы",IsThreeState=true,Margin=new(0,12,0,4),ToolTip="Отметить все перечисленные службы Windows Update. Перезапуск начнётся после подтверждения."};bool selecting;
 public void SelectAll(bool selected){selecting=true;try{foreach(var box in boxes.Values)box.IsChecked=selected;all.IsChecked=selected;}finally{selecting=false;}}
 void UpdateAll(){if(selecting)return;int count=boxes.Values.Count(c=>c.IsChecked==true);all.IsChecked=count==0?false:count==boxes.Count?true:null;}
 public List<string> Services {get;}=new();public bool Force {get;private set;}
 public ServiceRestartChoice(Window owner){Owner=owner;Title="Перезапуск служб Windows Update";Width=520;SizeToContent=SizeToContent.Height;WindowStartupLocation=WindowStartupLocation.CenterOwner;var p=new StackPanel{Margin=new(18)};Content=p;p.Children.Add(new TextBlock{Text="Перезапуск прерывает работу выбранных служб. Кэш не очищается. Процессы TiWorker, TrustedInstaller и общий svchost не завершаются.",TextWrapping=TextWrapping.Wrap});p.Children.Add(all);all.Click+=(s,e)=>SelectAll(!boxes.Values.All(c=>c.IsChecked==true));foreach(var name in new[]{"UsoSvc","wuauserv","bits","cryptsvc"}){var c=new CheckBox{Content=name,IsChecked=name=="UsoSvc",Margin=new(0,8,0,0)};boxes[name]=c;c.Checked+=(s,e)=>UpdateAll();c.Unchecked+=(s,e)=>UpdateAll();p.Children.Add(c);}UpdateAll();var force=new CheckBox{Content="Принудительно: остановить зависимые службы",Margin=new(0,12,0,8),ToolTip="Stop-Service -Force. Операционная система всё равно может отказать или не остановить службу."};p.Children.Add(force);p.Children.Add(new TextBlock{Text="Перезапуск может прервать загрузки и обслуживание Windows. Проверьте выбор служб.",TextWrapping=TextWrapping.Wrap,Margin=new(0,4,0,10)});var b=new Button{Content="Перезапустить выбранные службы",Padding=new(8)};b.Click+=(s,e)=>{Services.Clear();Services.AddRange(boxes.Where(x=>x.Value.IsChecked==true).Select(x=>x.Key));if(Services.Count==0)return;Force=force.IsChecked==true;DialogResult=true;};p.Children.Add(b);}}
public partial class MainWindow {
 public static bool NeedsUpdateCheck(IEnumerable<CommandStep> steps,bool microsoft)=>microsoft||steps.Any(s=>s.TouchesUpdates||s.Kind is "Updates" or "UpdateScan" or "CacheCleanup" or "ReportRecovery"||Regex.IsMatch(s.Code,@"(?i)\b(sfc|dism|Repair-WindowsImage)\b|(?:Stop-Service|Restart-Service|net\s+stop)\s+(?:wuauserv|bits|UsoSvc|cryptsvc)"));
 async Task<string> StopUpdatesFor(ComputerRow row,bool all){var ids=backgroundUpdates.TryGetValue(row.Host,out var live)?live.Jobs:new List<string>();ids=ids.Concat(History.Where(IsWsusJob).Where(j=>j.Targets.Any(t=>t.Host.Equals(row.Host,StringComparison.OrdinalIgnoreCase)&&t.Status is "Running" or "Submitted")).Select(j=>j.Id)).Distinct().ToList();if(ids.Count==0)return "Нет доступного задания DomainConsole для отмены. Внешней операцией Windows нельзя управлять через чужой объект WUA.";if(!all&&ids.Count>1){
 var pick=new ComboBox{ItemsSource=ids,SelectedIndex=0,Margin=new(12)};
 var panel=new StackPanel();panel.Children.Add(pick);
 var w=new Window{Owner=this,Title="Остановить одно задание · "+row.Name,Content=panel,Width=480,SizeToContent=SizeToContent.Height,WindowStartupLocation=WindowStartupLocation.CenterOwner};
 var ok=new Button{Content="Остановить выбранное",Margin=new(12)};panel.Children.Add(ok);ok.Click+=(_,_)=>w.DialogResult=true;
 if(w.ShowDialog()!=true)return "Остановка отменена";
 ids=new(){(string)pick.SelectedItem};
 }else if(MessageBox.Show(this,string.Join("\n",ids),"Остановить на "+row.Name+"?",MessageBoxButton.YesNo,MessageBoxImage.Warning)!=MessageBoxResult.Yes)return "Остановка отменена";
 foreach(var id in ids.ToList()){var reply=await remote.Cancel(row.Target,id,"now");if(reply.Status=="Cancelled"){CompleteLocalCancellation(row.Host,id,reply.Message);ids.Remove(id);}}
 var until=DateTime.UtcNow.AddSeconds(30);
 while(ids.Count>0&&DateTime.UtcNow<until){
  foreach(var id in ids.ToArray()){
   var local=HostJobs39(row.Host).FirstOrDefault(x=>x.Job.Id==id).Target;
   if(local?.State is { } known&&known.Id==id&&!string.IsNullOrEmpty(known.Ended)&&!ActiveTarget(local)){
    ids.Remove(id);continue;
   }
   // The ordinary observer already reads active jobs. Only read an untracked or paused one here.
   if(local!=null&&ActiveTarget(local)&&!TransportBudget41.Paused)continue;
   var data=await remote.Poll(row.Target,id);
   if(!string.IsNullOrEmpty(data.State?.Ended)&&!data.AgentAlive)ids.Remove(id);
  }
  if(ids.Count>0)await Task.Delay(3000);
 }
 if(ids.Count==0)return "";
 return "Запрос остановки отправлен, но завершение за 30 секунд не подтверждено.";}
 async Task<(bool Accepted,bool Force,bool Wait)> PrepareUpdateAction(List<ComputerRow> rows,List<CommandStep> steps,bool microsoft,Capacity234? slots60=null){if(!NeedsUpdateCheck(steps,microsoft))return (true,false,false);if(slots60!=null)await slots60.WaitAsync();try{foreach(var row52 in rows){if(!await EnsureIpConnection52(row52)){Notify(row52.Name+": связь по IP не подтверждена; задание не отправлено. Повторная проверка доступна после короткой паузы; причина — в состоянии связи.");return (false,false,false);}}Notify("Проверка активности Windows Update…");await HasLiveWsus(rows);}finally{slots60?.Release();}var problems=rows.Where(r=>preflightErrors.ContainsKey(r.Host)||backgroundUpdates.TryGetValue(r.Host,out var live)&&!Admission231.Check(Action231.Maintenance,live,DateTimeOffset.UtcNow).Allowed).ToList();if(problems.Count==0)return (true,false,false);
  bool usesNativeUpdateFlow=!microsoft&&steps.All(s=>s.Kind is "Updates" or "UpdateScan");
  if(usesNativeUpdateFlow&&problems.All(row=>!preflightErrors.ContainsKey(row.Host)&&backgroundUpdates.TryGetValue(row.Host,out var activity)
   &&activity.Jobs.Count==0&&activity.Limitation.Length==0&&(activity.InstallerBusy||activity.Downloads.Count>0)
   &&!queue.Any(entry=>entry.Target.Host.Equals(row.Host,StringComparison.OrdinalIgnoreCase)&&IsWsusJob(entry.Job))))
   return (true,false,false);
  var message=string.Join("\n",problems.Select(r=>r.Name+": "+(preflightErrors.TryGetValue(r.Host,out var err)?"Состояние неизвестно: "+err:BackgroundText(r.Host,backgroundUpdates[r.Host])+"\n"+(backgroundUpdates[r.Host].Jobs.Count>0?"Есть активное задание DomainConsole.":""))))+"\n\nЕсли идёт установка, параллельное обслуживание может привести к ожиданию или ошибке занятости. Скачивание само по себе не означает установку. Ошибка диагностики не означает отказ подключения.";var dialog=new UpdateConflictChoice(this,message,steps.Any(s=>Regex.IsMatch(s.Code,@"(?i)\b(sfc|dism|Repair-WindowsImage)\b")));foreach(var r60 in problems)if(preparing60.TryGetValue(PreparationKey60(r60.Host,"WSUS"),out var p60))preparing60[PreparationKey60(r60.Host,"WSUS")]=(p60.Channel,"Ожидает решения · проверьте состояние Windows Update",p60.At);RefreshActivity();UpdateWsusStage();if(!await dialog.Decide60())return (false,false,false);if(dialog.Choice=="wait"){return (true,false,true);}if(dialog.Choice=="now"){return (true,true,false);}ServiceRestartChoice? restart=null;if(dialog.Choice=="services"){restart=new ServiceRestartChoice(this);if(restart.ShowDialog()!=true)return (false,false,false);}
 foreach(var row in problems){string issue;try{issue=await StopUpdatesFor(row,dialog.Choice=="all");}catch(Exception ex){issue="Остановка не подтверждена: "+ex.Message;}if(dialog.Choice is "stop" or "all"){Notify(row.Name+": "+(issue.Length>0?issue:"Задание завершилось после запроса остановки."));continue;}if(issue.Length>0&&MessageBox.Show(this,row.Name+": "+issue+"\nПродолжить выбранное действие несмотря на это?","Остановка не подтверждена",MessageBoxButton.YesNo,MessageBoxImage.Warning)!=MessageBoxResult.Yes)return (false,false,false);}if(dialog.Choice is "stop" or "all")return (false,false,false);if(restart!=null)steps.Insert(0,new(){Name="Перезапуск выбранных служб Windows Update",Kind="PowerShell",TouchesUpdates=true,Code=RestartServicesScript(restart.Services,restart.Force)});return (true,true,false);}
 static readonly HashSet<string> RestartableUpdateServices=new(StringComparer.OrdinalIgnoreCase){"UsoSvc","wuauserv","BITS","cryptsvc"};
 public static string RestartServicesScript(IEnumerable<string> services,bool force){
  var names=services.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
  if(names.Count==0||names.Any(n=>!RestartableUpdateServices.Contains(n)))throw new ArgumentException("Неизвестная служба");
  return "$ErrorActionPreference='Stop';Add-Type -AssemblyName System.ServiceProcess;$names=@("+
   string.Join(",",names.Select(PowerShellBridge.Literal))+");$withDependents="+(force?"$true":"$false")+";"+RestartBody;
 }
 public const string RestartBody="""
$restore=New-Object 'System.Collections.Generic.HashSet[string]'
function Save-Dependents($svc){foreach($dep in $svc.DependentServices){if($dep.Status -eq 'Running' -and $restore.Add($dep.ServiceName)){Save-Dependents $dep}}}
function Error-Detail($record){$ex=$record.Exception;$text=$ex.Message;while($ex.InnerException){$ex=$ex.InnerException;$text+='; '+$ex.Message};if($ex -is [ComponentModel.Win32Exception]){$text+='; Win32='+$ex.NativeErrorCode};$text}
if($withDependents){foreach($name in $names){Save-Dependents (Get-Service $name)}}
$stopError='';$restoreErrors=@()
try{
 foreach($name in $names){
  try{
   $svc=Get-Service $name
   if($svc.Status -eq 'Stopped'){Write-Output ('Служба уже остановлена: '+$name);continue}
   $message='Остановка уже началась: '
   if($svc.Status -ne 'StopPending'){
    if(!$withDependents -and @($svc.DependentServices|Where-Object {$_.Status -eq 'Running'}).Count){throw 'Есть работающие зависимые службы; включите их штатную остановку'}
    try{$svc.Stop();$message='Остановлена: '}
    catch{
     $svc=Get-Service $name
     if($svc.Status -notin 'Stopped','StopPending'){throw}
    }
   }
   $svc.WaitForStatus([ServiceProcess.ServiceControllerStatus]::Stopped,[TimeSpan]::FromSeconds(20))
   Write-Output ($message+$name)
  }catch{$stopError='Не удалось остановить '+$name+': '+(Error-Detail $_);break}
 }
}
finally{foreach($name in @($names)+@($restore)){try{Start-Service $name -ErrorAction Stop;$svc=Get-Service $name;$svc.WaitForStatus([ServiceProcess.ServiceControllerStatus]::Running,[TimeSpan]::FromSeconds(20));Write-Output ($name+': работает после восстановления')}catch{$restoreErrors+=($name+': '+(Error-Detail $_))}}}
if($stopError -or $restoreErrors.Count){throw (($stopError+$(if($restoreErrors.Count){'; Не восстановлены: '+($restoreErrors -join '; ')})).Trim('; '))}
Get-Service $names|Select-Object Name,Status|Format-Table
""";

 async void RestartServices_Click(object s,RoutedEventArgs e)=>await Guard(async()=>{var d=new ServiceRestartChoice(this);if(d.ShowDialog()!=true)return;MicrosoftBox.IsChecked=false;RebootBox.IsChecked=false;// An explicitly confirmed service action must not wait for the collector it is intended to recover.
  bool group066=!d.Force&&new HashSet<string>(d.Services,StringComparer.OrdinalIgnoreCase).SetEquals(RecoveryServices217);
  await Submit(new(){new(){Name="Перезапуск служб Windows Update",Kind=group066?"ServiceRepair066":"PowerShell",TouchesUpdates=true,
   Code=group066?AutomaticRestartScript217():RestartServicesScript(d.Services,d.Force)}},"Commands");});
}
