using DomainConsole.Shared;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;

namespace DomainConsole;
public sealed partial class RemoteService {
 internal async Task<string> Content611(WsusSettings settings,string action,WsusRequiredUpdate37? update){
  using var lane=PollingControl43.Manual56("control");
  using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(60));
  var args=JsonSerializer.Serialize(new{settings.Port,settings.Ssl,Action=action,update?.Id,update?.Revision});
  var script="$arg611="+PowerShellBridge.Literal(args)+"|ConvertFrom-Json\n"+"""
$ErrorActionPreference='Stop'
[void][Reflection.Assembly]::LoadWithPartialName('Microsoft.UpdateServices.Administration')
$s=[Microsoft.UpdateServices.Administration.AdminProxy]::GetUpdateServer($env:COMPUTERNAME,[bool]$arg611.Ssl,[int]$arg611.Port)
if($arg611.Action -eq 'Sync'){
 $sub=$s.GetSubscription()
 if([string]$sub.GetSynchronizationStatus() -ne 'NotProcessing'){'Синхронизация уже выполняется';return}
 $sub.StartSynchronization()
 'Запрошена синхронизация WSUS. Результат ещё не подтверждён.'
 return
}
if($arg611.Action -eq 'Summary'){
 $s.GetContentDownloadProgress()|Format-List *|Out-String -Width 240
 return
}
$revision=New-Object Microsoft.UpdateServices.Administration.UpdateRevisionId ([guid]$arg611.Id),([int]$arg611.Revision)
$u=$s.GetUpdate($revision)
if($u.Id.UpdateId -ne [guid]$arg611.Id -or $u.Id.RevisionNumber -ne $arg611.Revision){throw 'Ревизия изменилась'}
if($arg611.Action -eq 'Resume'){
 if($u.IsDeclined -or !$u.IsApproved -or [string]$u.PublicationState -ne 'Published' -or
    !@($u.GetUpdateApprovals()|Where-Object {$_.Action -eq 'Install' -and $_.UpdateId.RevisionNumber -eq $arg611.Revision}).Count){
  throw 'Действующее одобрение Install для ревизии не подтверждено'
 }
 if($u.State -eq 'Ready'){'Уже готово к раздаче';return}
 $u.ResumeDownload()
 'Докачка ревизии запрошена. Рост байтов и готовность ещё не подтверждены.'
 return
}
$root=(Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Update Services\Server\Setup').ContentDir
$folder=Join-Path $root 'WsusContent'
if(!(Test-Path -LiteralPath $folder -PathType Container)){throw 'Каталог WsusContent недоступен'}
"Состояние WSUS · $($u.State)"
$count=0
foreach($item in $u.GetInstallableItems()){
 foreach($file in $item.Files){
  $count++
  $uri=[uri]$file.FileUri
  if(!$uri -or !$uri.IsAbsoluteUri -or $uri.AbsolutePath -notmatch '/Content/([a-f0-9]{2}/[a-f0-9]{32,64}\.[a-z0-9]+)$'){
   "Путь не подтверждён · $($file.OriginUri)";continue
  }
  $path=Join-Path $folder $Matches[1]
  if(!(Test-Path -LiteralPath $path -PathType Leaf)){"Файл отсутствует · $path"}
  elseif($file.TotalBytes -and (Get-Item -LiteralPath $path).Length -ne $file.TotalBytes){"Размер не совпадает · $path"}
  else{"Файл найден · $path"}
 }
}
if(!$count){'WSUS не вернул файлов для этой ревизии'}
""";
  return await PowerShellBridge.Execute(Invoke(settings.Host,"& {\n"+script+"\n}|Out-String -Width 240"),timeout.Token);
 }
}
public partial class MainWindow {
 void ServerActions611(Window owner){
  var server=OverviewServer;var settings=ReadWsus();var ticket=source242;
  var target=ConnectionStore.Capture(new TargetRecord{Host=settings.Host});
  var updates=reportCache.Values.Where(c=>CacheMatches(c)&&c.Found)
   .SelectMany(c=>c.Report.Raw611??c.Report.RequiredUpdates).Where(u=>Guid.TryParse(u.Id,out _)&&u.Revision>0)
   .GroupBy(u=>(u.Id,u.Revision)).Select(g=>g.First()).OrderBy(x=>x.Title).ToList();
  var window=new Window{Owner=owner,Title="Команды WSUS · "+server,Width=790,Height=510,WindowStartupLocation=WindowStartupLocation.CenterOwner};
  var body=new DockPanel{Margin=new(12)};var top=new StackPanel();
  DockPanel.SetDock(top,Dock.Top);body.Children.Add(top);
  var output=new TextBox{IsReadOnly=true,TextWrapping=TextWrapping.Wrap,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Text="Выберите действие. Запросы выполняются только на "+server};
  body.Children.Add(output);window.Content=body;
  ComboBox Choice(string title){
   top.Children.Add(new TextBlock{Text=title});
   var box=new ComboBox{Margin=new(0,4,0,6)};top.Children.Add(box);return box;
  }
  var package=Choice("Обновление из отчётов WSUS");
  foreach(var u in updates)package.Items.Add(u.Id+" · "+u.Revision+" · "+u.Title);
  var job=Choice("Передача BITS на сервере · список доступен после проверки загрузок");
  var jobs=new List<BackgroundDownload>();
  var buttons=new WrapPanel();top.Children.Add(buttons);
  foreach(var (label,verb) in new[]{("Проверить загрузки","Summary"),("Файлы обновления","Files"),("Ошибки BITS","Errors"),
    ("Докачать ревизию…","Resume"),("Возобновить GUID…","Job"),("Синхронизировать сервер…","Sync")}){
   var button=new Button{Content=label,Margin=new(2,2,4,6)};buttons.Children.Add(button);
   button.Click+=async(_,_)=>{
    if(server!=OverviewServer||ticket!=source242){output.Text="Выбран другой сервер. Откройте команды заново.";return;}
    var selected=updates.ElementAtOrDefault(package.SelectedIndex);var j=jobs.ElementAtOrDefault(job.SelectedIndex);
    if(verb is "Resume" or "Files"&&selected==null){output.Text="Выберите UpdateID и ревизию.";return;}
    if(verb=="Job"&&j==null){output.Text="Выберите конкретную передачу BITS.";return;}
    var description=server+"\n"+label+"\n"+(verb=="Job"?job.SelectedItem:verb=="Resume"?package.SelectedItem:"Весь сервер WSUS");
    if(verb is "Job" or "Resume" or "Sync"&&MessageBox.Show(window,description,"Подтверждение",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
    top.IsEnabled=false;output.Text=server+"\n";
    try{
     if(verb is "Summary" or "Errors"){
      job.Items.Clear();jobs.Clear();
      if(verb=="Summary")output.AppendText(await remote.Content611(settings,verb,null));
      if(!window.IsVisible||ticket!=source242)return;
      var raw=await remote.CommandBits610(target,new{Verb611=verb=="Errors"?"ServerErrors":"ServerJobs"});
      jobs=JsonSerializer.Deserialize<List<BackgroundDownload>>(raw,Store.Options)??new();
      foreach(var entry in jobs){
       var line=entry.Id+" · "+entry.State+" · "+entry.Received+" байт · "+entry.RemoteName+" → "+entry.LocalName;
       job.Items.Add(line);output.AppendText("\n"+line+"\n"+entry.Error);
      }
      output.AppendText("\nСвязь с ревизией по имени задания не подтверждается. Выбирайте GUID по файлу.");
     }else if(verb=="Job"&&j!=null){
      output.AppendText(await remote.CommandBits610(target,new{Verb611="ServerResume",Confirmed=true,j.Id,j.Priority,j.State,j.Received,j.Total,j.RemoteName,j.LocalName}));
     }else output.AppendText(await remote.Content611(settings,verb,selected));
    }catch(Exception ex){output.AppendText("\n"+ex.GetBaseException().Message);}
    finally{top.IsEnabled=true;}
   };
  }
  window.Show();
 }
}
