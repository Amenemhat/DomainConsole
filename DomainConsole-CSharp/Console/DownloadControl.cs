using System.Windows;
using System.Windows.Controls;
using DomainConsole.Shared;
namespace DomainConsole;
public sealed class DownloadSettings {public bool RepairServices610 {get;set;}public bool AutomaticRecovery {get;set;}=true;public int NoMovementMinutes {get;set;}=5;}
public partial class MainWindow {
 DownloadSettings downloadSettings231=Store.Read("download-settings.json",new DownloadSettings());
 public static string PriorityScript(string id,bool restore,string source,string remoteName,string localName,string priority="Foreground",string selectedState="Queued"){if(priority is not ("Foreground" or "Normal" or "Low" or "High"))throw new ArgumentException("Неверный приоритет");if(!Guid.TryParse(id,out _))throw new ArgumentException("Неверный ID BITS");var verify=restore?"":"""
$policyKey='HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate'
$files=@($j.FileList)
if (($j.JobState -eq 'Suspended' -and !$selectedPaused) -or $j.JobState -notin 'Queued','Connecting','Transferring','TransientError','Suspended','Error' -or
    $j.BytesTransferred -ge $j.BytesTotal -or $files.Count -ne 1 -or
    $files[0].RemoteName -cne $expectedUrl -or $files[0].LocalName -ne $expectedFile -or
    (Get-ItemProperty -LiteralPath (Join-Path $policyKey 'AU')).UseWUServer -ne 1 -or
    (Get-ItemProperty -LiteralPath $policyKey).WUServer -ne $expectedSource) {
    throw 'Пакет, источник или состояние загрузки изменились. Приоритет сохранён.'
}

""";
 return DomainConsole.Shared.Readiness231.SidScript+"$ErrorActionPreference='Stop';$selectedPaused="+(selectedState=="Suspended"?"$true":"$false")+";$expectedSource="+PowerShellBridge.Literal(source)+";$expectedUrl="+PowerShellBridge.Literal(remoteName)+";$expectedFile="+PowerShellBridge.Literal(localName)+";$id=[guid]"+PowerShellBridge.Literal(id)+";$j=Get-BitsTransfer -AllUsers|Where-Object {$_.JobId -eq $id -and $_.DisplayName -eq 'WU Client Download' -and (Test-DcSystem061 $_.OwnerAccount)};if(!$j){throw 'Задание Windows Update уже отсутствует; обновите снимок'};"+verify+"$root=Join-Path $env:ProgramData 'DomainConsoleCSharp\\Controls';New-Item $root -ItemType Directory -Force|Out-Null;$path=Join-Path $root ('priority-'+$id+'.json');"+(restore?"if(!(Test-Path $path)){throw 'Исходный приоритет не сохранён'};$saved=Get-Content $path -Raw|ConvertFrom-Json;$j|Set-BitsTransfer -Priority $saved.Priority|Out-Null;Remove-Item $path -Force;'Исходный приоритет восстановлен: '+$saved.Priority":"if(!(Test-Path $path)){@{Id=[string]$id;Priority=[string]$j.Priority;ChangedUtc=[DateTime]::UtcNow.ToString('o')}|ConvertTo-Json|Set-Content $path -Encoding UTF8};$j|Set-BitsTransfer -Priority "+priority+"|Out-Null;'Приоритет "+priority+" установлен для выбранного задания. Ограничения сервера и сети сохраняются.'");}
 async void DownloadPriority_Click(object sender,RoutedEventArgs e)=>await Guard(async()=>{
  await ManageDownload610(Current(),"");
 });
 async Task ManageDownload610(ComputerRow row,string id){
  CheckTarget234(row);
  using var lane=PollingControl43.Manual56("control");
  var endpoint=ConnectionStore.Capture(row.Target);
  if(!backgroundUpdates.TryGetValue(row.Host,out var live)||!FreshActivity(live)){
   live=await remote.ReadBitsActivity187(endpoint);
   if(!CurrentEndpoint(endpoint)||!CurrentIdentity(endpoint))return;
   AcceptActivity221(row,endpoint,live);
  }
  if(!CurrentHost(row.Host))return;
  if(live==null||!FreshActivity(live)||live.Downloads.Count==0)
   throw new InvalidOperationException("Нужен свежий снимок BITS выбранного компьютера.");

  var panel=new StackPanel{Margin=new(16)};
  var list=new ComboBox{
   ItemsSource=live.Downloads.ToList(),
   DisplayMemberPath="Label",SelectedIndex=0,Margin=new(0,8,0,8)
  };
  panel.Children.Add(new TextBlock{
   Text="Выберите задание BITS. Foreground может занять доступную полосу, включая ограниченный 3G. Смена приоритета не меняет политику стоимости и не гарантирует ускорение.",
   TextWrapping=TextWrapping.Wrap
  });
  if(id.Length>0){
   list.SelectedItem=live.Downloads.FirstOrDefault(x=>x.Id==id);
   if(list.SelectedItem==null){Notify("Задание BITS уже отсутствует.");return;}
  }
  panel.Children.Add(list);
  var priority=new ComboBox{ItemsSource=new[]{"High","Normal","Low","Foreground"},SelectedIndex=0,Margin=new(0,3,0,8)};
  panel.Children.Add(priority);
  bool restore=false,remove=false;
  var dialog=new Window{Owner=this,Title="Скорость загрузки · "+row.Name,Width=500,
   SizeToContent=SizeToContent.Height,Content=panel,WindowStartupLocation=WindowStartupLocation.CenterOwner};
  foreach(var choice in new[]{("Применить приоритет",false),("Вернуть исходный приоритет",true)}){
   var button=new Button{Content=choice.Item1,Margin=new(0,3,0,3)};
   button.Click+=(s,a)=>{restore=choice.Item2;dialog.DialogResult=true;};
   panel.Children.Add(button);
  }
  var delete=new Button{Content="Удалить выбранное задание BITS…",Margin=new(0,4,0,0)};
  delete.Click+=(_,_)=>{remove=true;dialog.DialogResult=true;};panel.Children.Add(delete);
  if(dialog.ShowDialog()!=true||list.SelectedItem is not BackgroundDownload download)return;
  if(!CurrentHost(row.Host)||!CurrentEndpoint(endpoint)||!CurrentIdentity(endpoint))return;
  if(!restore&&!WsusBits187(download,live,true))throw new InvalidOperationException("Источник выбранного задания WSUS не подтверждён.");
  string script;
  if(remove){
   if(!Guid.TryParse(download.Id,out _)||MessageBox.Show(this,row.Name+" · "+download.Id+"\n"+download.LocalName+
     "\nУдалить только эту передачу и её временные данные ("+download.Received+" байт)? Windows Update может начать загрузку заново.",
     "Удаление задания BITS",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
   script=Readiness231.SidScript+"\n$r="+PowerShellBridge.Literal(System.Text.Json.JsonSerializer.Serialize(download))+"|ConvertFrom-Json\n"+"""
$ErrorActionPreference='Stop'
$j=@(Get-BitsTransfer -AllUsers|Where-Object JobId -eq ([guid]$r.Id))
if($j.Count -ne 1){throw 'Задание уже отсутствует'}
$j=$j[0]
$f=@($j.FileList)
if($j.DisplayName -ne 'WU Client Download' -or !(Test-DcSystem061 $j.OwnerAccount) -or $f.Count -ne 1 -or
   $f[0].RemoteName -cne $r.RemoteName -or $f[0].LocalName -ne $r.LocalName -or
   $j.JobState -ne $r.State -or $j.BytesTransferred -ne $r.Received){throw 'Передача изменилась. Удаление отменено.'}
Remove-BitsTransfer -BitsJob $j -Confirm:$false -ErrorAction Stop
'Удалено задание BITS '+$r.Id
""";
  }else script=PriorityScript(download.Id,restore,live.PolicySource,download.RemoteName,download.LocalName,(string)priority.SelectedItem,download.State);
  if(!CurrentEndpoint(endpoint)||!CurrentIdentity(endpoint))return;
  var result=await remote.CommandBits610(endpoint,script);
  Event31(row.Host,"bits610",DateTimeOffset.UtcNow.ToString("o"),"Управление BITS","Info",result,scope:download.Id);
  if(CurrentEndpoint(endpoint)&&CurrentIdentity(endpoint)){
   backgroundUpdates.Remove(row.Host);backgroundReads.Remove(row.Host);
   await WatchTransfers610();
  }
  Notify(result);
 }
}
