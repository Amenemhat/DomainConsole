using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using DomainConsole.Shared;
namespace DomainConsole;
public sealed partial class RemoteService {
 static string GuardJobControl56(string id,string body){
   var jobId=PowerShellBridge.Literal(id);
   var check="$jobRoot195=Join-Path (Join-Path $env:ProgramData 'DomainConsoleCSharp') "+jobId+";$manualJob56=Join-Path $jobRoot195 'job.json';"+
    "if(!(Test-Path -LiteralPath $manualJob56) -and !(Test-Path -LiteralPath (Join-Path $jobRoot195 'status.json')) -and "+
    "!(Get-ScheduledTask -TaskName ('DomainConsoleCSharp-'+ "+jobId+") -ErrorAction SilentlyContinue)){"+
    "@{Message='Задание ещё не найдено на клиенте; отмена пока не подтверждена.';Status='NotSubmitted'}|ConvertTo-Json -Compress;return};"+
    "$ownsManual56=$false;if(Test-Path -LiteralPath $manualJob56){$j56=Get-Content -LiteralPath $manualJob56 -Raw -Encoding UTF8|ConvertFrom-Json -ErrorAction Stop;$ownsManual56=$j56.Manual56 -and $j56.OutputChannel -eq 'Commands' -and $j56.ConsoleId37 -eq "+PowerShellBridge.Literal(ConsoleId37)+"};if($ownsManual56){\n"+body+"\n}else{\n"+GuardControlScript37(body)+"\n}";
  return check;
 }
 public static string ControlScript56(bool repair=false)=>Resource42("control56.ps1").Replace("@@REPAIR@@",repair?"$true":"$false");
 public async Task<string> InspectControl56(TargetRecord target,bool repair=false,bool preparing259=false,string selected068=""){using var manual=PollingControl43.Manual56(preparing259?"prepare":"control");using var read=preparing259?PollingControl43.Read():null;using var timeout=new CancellationTokenSource(Limits234.Seconds("controlTime"));return await PowerShellBridge.Execute(Invoke(ConnectionStore.Capture(target),repair?GuardControlScript37("$owner068="+PowerShellBridge.Literal(ConsoleId37)+";$pick068="+PowerShellBridge.Literal(selected068)+";\n"+ControlScript56(true)):ControlScript56(false)),timeout.Token);}
}
public partial class MainWindow {
 async void ManualResult56_Click(object sender,RoutedEventArgs e)=>await Guard(async()=>{
  CollectorPopup54.IsOpen=false;var row=Current();var active=OperationRow38(row);
  if(active.JobId.Length==0){Notify("Нет выбранного задания. Откройте «Задания и блокировки» для чтения записей клиента.");return;}
  await Poll(active,true);
 });
 void CancelRead56_Click(object sender,RoutedEventArgs e){TransportBudget41.CancelBackground56(ConnectionStore.Capture(Current().Target));Notify("Запрошена отмена фонового подключения. Клиентские команды и установки продолжаются.");}
 async void ManualConnection56_Click(object sender,RoutedEventArgs e)=>await Guard(async()=>{CollectorPopup54.IsOpen=false;using var manual=PollingControl43.Manual56("control");await EditConnection(Current(),"");});
 readonly Dictionary<string,string> blocked238=new(StringComparer.OrdinalIgnoreCase);
 async void ManualJobs56_Click(object sender,RoutedEventArgs e)=>await Guard(async()=>{await ShowManualJobs56(Current());});
 async Task<Window> ShowManualJobs56(ComputerRow row,Func<bool,Task<string>>? inspect56=null){
  CollectorPopup54.IsOpen=false;var target=ConnectionStore.Capture(row.Target);
  var window=new Window{Owner=this,Title="Задания и блокировки · "+row.Name,Width=760,Height=540,WindowStartupLocation=WindowStartupLocation.CenterOwner};
  var panel=new DockPanel{Margin=new(12)};window.Content=panel;
  var buttons=new WrapPanel();DockPanel.SetDock(buttons,Dock.Bottom);panel.Children.Add(buttons);
  var choose=new ComboBox{Margin=new(0,0,0,8)};DockPanel.SetDock(choose,Dock.Top);panel.Children.Add(choose);
  var log=new LogViewer{ShellMode="Report",Text="Чтение записей клиента…"};panel.Children.Add(log);
  var refresh=new Button{Content="Прочитать сейчас"};var release=new Button{Content="Проверить и снять зависшие блокировки"};var stop=new Button{Content="Остановить выбранное"};var force=new Button{Content="Завершить исполнитель…"};
  foreach(var button in new[]{refresh,release,stop,force})buttons.Children.Add(button);
  bool cancelling=false;int generation=0;
  void EnableStop(){force.IsEnabled=stop.IsEnabled=!cancelling&&choose.SelectedItem is string;}
  choose.SelectionChanged+=(_,_)=>EnableStop();EnableStop();
  bool busy=false;
  async Task Read(bool repair=false){int ticket=++generation;using var manual56=PollingControl43.Manual56("control");var raw=await (inspect56!=null?inspect56(repair):remote.InspectControl56(target,repair,selected068:choose.SelectedItem as string??""));if(ticket!=generation||!window.IsVisible||!CurrentIdentity(target)||!CurrentEndpoint(target))return;using var doc=JsonDocument.Parse(raw);var root=doc.RootElement;var previous=choose.SelectedItem as string??blocked238.GetValueOrDefault(row.Host);choose.Items.Clear();var lines=new List<string>{root.GetProperty("Message").GetString()??""};
   if(root.TryGetProperty("Owner",out var owner))lines.Add("Владелец: "+owner.GetString());
   foreach(var item in root.GetProperty("Rows").EnumerateArray()){string id=item.GetProperty("Id").GetString()!;string Field(string name)=>item.TryGetProperty(name,out var v)?v.ToString():"";
    choose.Items.Add(id);lines.Add("\nЗадание: "+id+"\nВерсия исполнителя: "+(Field("AgentVersion060").Length>0?Field("AgentVersion060"):"не сообщена")+"\n"+item.GetProperty("Status").GetString()+" · "+item.GetProperty("Stage").GetString()+(Field("Delivery").Length>0?"\nПередача: "+Field("Delivery"):"")+"\nНачало: "+Display36.Date(Field("Started"))+" · "+(Field("Ended").Length==0?"завершение не подтверждено":"завершено "+Display36.Date(Field("Ended")))+"\nПоследний статус: "+Display36.Date(item.GetProperty("Updated").GetString()??"")+"\nДиагностика: "+item.GetProperty("Diagnostics").GetString()+"; восстановление: "+item.GetProperty("Restore").GetString()+"\nЗадач: "+item.GetProperty("Tasks").GetArrayLength()+"; исполнителей: "+item.GetProperty("Processes").GetArrayLength()+(Field("Error").Length>0?"\nПричина: "+Field("Error"):"")+(Field("StopMessage").Length>0?"\nОстановка: "+Field("StopMessage"):"")+"\n"+(item.GetProperty("CanRelease").GetBoolean()?"Можно снять резервацию":"Снятие требует проверки завершения"));}
   if(previous!=null&&choose.Items.Contains(previous))choose.SelectedItem=previous;else if(choose.Items.Count>0)choose.SelectedIndex=0;
   if(root.TryGetProperty("Backup",out var backup)&&backup.GetString()?.Length>0)lines.Add("Резервная копия: "+backup.GetString());log.Text=string.Join("\n",lines);
   if(repair)ApplyReconciled60(row.Host,root);
   if(repair)Event31(row.Host,"orphan-repair56",DateTime.UtcNow.ToString("o"),root.GetProperty("Message").GetString()??"Проверка резерваций","Info",log.Text);
  }
  async Task Run(Func<Task> action){if(busy)return;busy=true;foreach(var b in new[]{refresh,release})b.IsEnabled=false;try{await action();}catch(Exception ex){log.Text="Действие не подтверждено\n"+ex.Message;}finally{busy=false;foreach(var b in new[]{refresh,release})b.IsEnabled=true;}}
  refresh.Click+=async(s,a)=>await Run(()=>Read());release.Click+=async(s,a)=>await Run(async()=>{
   Settlement237? result=null;
   if(inspect56==null&&choose.SelectedItem is string id&&Guid.TryParseExact(id,"D",out _)){
    try{result=await Reconcile237(target,id,true);}catch(Exception ex){result=new("Held",ex.Message);}
    if(result.Kind=="Released"&&History.FirstOrDefault(x=>x.Id==id)?.Targets.FirstOrDefault(x=>x.Host==target.Host) is {} prior)
     await Poll(new ComputerRow(prior,id),true);
   }
   await Read(result?.Kind!="Released"&&result?.Kind!="Gone");if(result!=null&&(result.Kind!="Held"||choose.Items.Count>0))log.Text=result.Message+"\n"+log.Text;
  });
  async Task Cancel(string mode){if(choose.SelectedItem is not string id)return;if(mode=="executor"&&MessageBox.Show(window,"Принудительно завершить исполнитель задания "+id+"? Результат прерванной операции может остаться неизвестным.","Завершение исполнителя",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;if(cancelling||!CurrentEndpoint(target)||!CurrentIdentity(target))return;
   var key=StopKey195(id,target.Host);if(!stoppingJobs.Add(key))return;
   cancelling=true;EnableStop();generation++;
   try{
    log.Text="Запрашиваем остановку выбранного задания…";
    var job=History.FirstOrDefault(j=>j.Id==id);
    var prior=job?.Targets.FirstOrDefault(t=>t.Host.Equals(target.Host,StringComparison.OrdinalIgnoreCase));
    if(prior?.Status=="Sending")cancelDuring237.Add(key);
    PauseForStop238(target.Host,id);
    var result=job!=null&&prior!=null&&CurrentEndpoint(prior)&&CurrentIdentity(prior)?
     await RequestStop195(job,prior,mode,remote.Cancel):await remote.Cancel(target,id,mode);
    if(!CurrentEndpoint(target)||!CurrentIdentity(target))return;
    Event31(target.Host,"control-stop238",id+mode,"Остановка выбранного задания",result.Status=="Cancelled"?"Info":"Warning",result.Message,scope:id);
    if(result.Status=="Cancelled")CompleteLocalCancellation(row.Host,id,result.Message);
    if(prior!=null&&CurrentEndpoint(prior)&&CurrentIdentity(prior))await Poll(new ComputerRow(prior,id),true);
    if(window.IsVisible){
     log.Text=result.Message;
     try{await Read();log.Text=result.Message+"\n\n"+log.Text;}
     catch(Exception readError){log.Text=result.Message+"\nСтатус после остановки пока не обновлён. "+readError.Message;}
    }
   }finally{stoppingJobs.Remove(key);cancelling=false;EnableStop();RefreshActivity();}
  }
  stop.Click+=async(s,a)=>await Guard(()=>Cancel("now"));force.Click+=async(s,a)=>await Guard(()=>Cancel("executor"));
  window.Show();await Run(()=>Read());return window;
 }
}
