using System.Windows;
using System.Windows.Controls;
using DomainConsole.Shared;
namespace DomainConsole;
public sealed class DownloadSettings {public bool AutomaticRecovery {get;set;}=true;public int NoMovementMinutes {get;set;}=5;}
public partial class MainWindow {
 public static string PriorityScript(string id,bool restore){if(!Guid.TryParse(id,out _))throw new ArgumentException("Неверный ID BITS");return "$ErrorActionPreference='Stop';$id=[guid]"+PowerShellBridge.Literal(id)+";$j=Get-BitsTransfer -AllUsers|Where-Object {$_.JobId -eq $id -and $_.DisplayName -eq 'WU Client Download' -and $_.OwnerAccount -match '(?i)(SYSTEM|СИСТЕМА)$'};if(!$j){throw 'Задание Windows Update уже отсутствует; обновите снимок'};$root=Join-Path $env:ProgramData 'DomainConsoleCSharp\\Controls';New-Item $root -ItemType Directory -Force|Out-Null;$path=Join-Path $root ('priority-'+$id+'.json');"+(restore?"if(!(Test-Path $path)){throw 'Исходный приоритет не сохранён'};$saved=Get-Content $path -Raw|ConvertFrom-Json;$j|Set-BitsTransfer -Priority $saved.Priority|Out-Null;Remove-Item $path -Force;'Исходный приоритет восстановлен: '+$saved.Priority":"if(!(Test-Path $path)){@{Id=[string]$id;Priority=[string]$j.Priority;ChangedUtc=[DateTime]::UtcNow.ToString('o')}|ConvertTo-Json|Set-Content $path -Encoding UTF8};$j|Set-BitsTransfer -Priority Foreground|Out-Null;'Ускоренный режим Foreground включён для выбранного задания. Ограничения сервера и сети сохраняются.'");}
 async void DownloadPriority_Click(object sender,RoutedEventArgs e)=>await Guard(async()=>{
  var row=Current();
  var endpoint=ConnectionStore.Capture(row.Target);
  if(!backgroundUpdates.TryGetValue(row.Host,out var live)||!FreshActivity(live)){
   await RefreshBackground();
   live=backgroundUpdates.GetValueOrDefault(row.Host);
  }
  if(!CurrentHost(row.Host))return;
  if(live==null||!FreshActivity(live)||live.Downloads.Count==0)
   throw new InvalidOperationException("Нужен свежий снимок BITS выбранного компьютера.");

  var panel=new StackPanel{Margin=new(16)};
  var list=new ComboBox{
   ItemsSource=live.Downloads.Where(d=>d.Accelerated||d.State is "Queued" or "Connecting" or "Transferring").ToList(),
   DisplayMemberPath="Label",SelectedIndex=0,Margin=new(0,8,0,8)
  };
  panel.Children.Add(new TextBlock{
   Text="Выберите задание BITS. Foreground может занять доступную полосу, включая ограниченный 3G. Смена приоритета не меняет политику стоимости и не гарантирует ускорение.",
   TextWrapping=TextWrapping.Wrap
  });
  panel.Children.Add(list);
  bool restore=false;
  var dialog=new Window{Owner=this,Title="Скорость загрузки · "+row.Name,Width=500,
   SizeToContent=SizeToContent.Height,Content=panel,WindowStartupLocation=WindowStartupLocation.CenterOwner};
  foreach(var choice in new[]{("Ускорить выбранное задание",false),("Вернуть исходный приоритет",true)}){
   var button=new Button{Content=choice.Item1,Margin=new(0,3,0,3)};
   button.Click+=(s,a)=>{restore=choice.Item2;dialog.DialogResult=true;};
   panel.Children.Add(button);
  }
  if(dialog.ShowDialog()!=true||list.SelectedItem is not BackgroundDownload download)return;
  if(!CurrentHost(row.Host)||!CurrentEndpoint(endpoint)||!CurrentIdentity(endpoint))return;
  MicrosoftBox.IsChecked=false;
  RebootBox.IsChecked=false;
  await Submit(new(){new(){Name=restore?"Возврат скорости BITS":"Ускорение BITS",
   Kind="PowerShell",Code=PriorityScript(download.Id,restore)}},"Commands",focusOnly:true);
 });
}
