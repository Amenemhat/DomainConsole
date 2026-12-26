using System.Windows;
using System.Windows.Controls;
using DomainConsole.Shared;
namespace DomainConsole;
public partial class MainWindow {
 async void RestoreCache064_Click(object sender,RoutedEventArgs e)=>await Guard(async()=>{
  var row=Current();var saved=SavedActions064(row);if(saved?.Detection064!=true)return;
  var dialog=new CacheChoice(this,row.Host);
  if(dialog.ShowDialog()!=true||Current()!=row||SavedActions064(row)!=saved||row.Hold064)return;
  if(dialog.OldOnly){await Submit(new(){new(){Name="Удаление старых временных кэшей",Kind="CacheResidueCleanup"}},"Commands",focusOnly:true,explicitTarget223:row);return;}
  if(MessageBox.Show(this,"Применить выбранный режим "+dialog.Mode+" на "+row.Host+"? После очистки начнётся поиск Windows Update. При включённом автообслуживании возможна установка.","Восстановление кэша",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
  if(Current()!=row||SavedActions064(row)!=saved||row.Hold064)return;
  MicrosoftBox.IsChecked=false;RebootBox.IsChecked=false;
  await Submit(new(){new(){Name="Очистка кэша · "+dialog.Mode,Kind="CacheCleanup",Code=CacheScripts.Build(dialog.Mode,dialog.Backup,dialog.Catroot)},new(){Name="WSUS · поиск после очистки кэша",Kind="UpdateScan"}},"WSUS",focusOnly:true,explicitTarget223:row);
 });
 async void CacheCleanup_Click(object sender,RoutedEventArgs e)=>await Guard(async()=>{var dialog=new CacheChoice(this);if(dialog.ShowDialog()!=true)return;if(dialog.OldOnly){await Submit(new(){new(){Name="Удаление старых временных кэшей",Kind="CacheResidueCleanup"}},"Commands");return;}MicrosoftBox.IsChecked=false;RebootBox.IsChecked=false;await Submit(new(){new(){Name="Очистка кэша: "+dialog.Mode+(dialog.Backup?" · резервная копия":""),Kind="CacheCleanup",Code=CacheScripts.Build(dialog.Mode,dialog.Backup,dialog.Catroot)},new(){Name="WSUS · поиск после очистки кэша",Kind="UpdateScan"}},"WSUS");});
 async void WaitingDiagnostics_Click(object sender,RoutedEventArgs e)=>await Guard(async()=>{MicrosoftBox.IsChecked=false;RebootBox.IsChecked=false;await Submit(new(){new(){Name="Диагностика долгого выполнения",Kind="PowerShell",Code=DownloadDiagnosticScript}},"Commands");});
 async void BitsDiagnostics187_Click(object sender,RoutedEventArgs e)=>await Guard(async()=>{
  var row=Current();
  if(row.Target.AdDisabled)return;
  var endpoint=ConnectionStore.Capture(row.Target);
  var live=backgroundUpdates.GetValueOrDefault(row.Host);
  var ids=live!=null&&HasBitsActivity187(endpoint,live,DateTimeOffset.UtcNow)?live.Downloads.Where(d=>Guid.TryParse(d.Id,out _)).ToList():new List<BackgroundDownload>();
  string id=ids.Count==1?ids[0].Id:"";
  if(ids.Count>1){
   var panel=new StackPanel{Margin=new(16)};
   var selection=new ComboBox{ItemsSource=ids,DisplayMemberPath="Label",SelectedIndex=0,Margin=new(0,0,0,8)};
   panel.Children.Add(selection);
   var button=new Button{Content="Проверить",IsDefault=true};panel.Children.Add(button);
   var dialog=new Window{Owner=this,Title="Диагностика BITS · "+row.Name,Width=540,Content=panel,SizeToContent=SizeToContent.Height,WindowStartupLocation=WindowStartupLocation.CenterOwner};
   button.Click+=(s,a)=>dialog.DialogResult=true;
   if(dialog.ShowDialog()!=true||selection.SelectedItem is not BackgroundDownload download)return;
   id=download.Id;
  }
  if(!CurrentHost(row.Host)||!CurrentEndpoint(endpoint)||!CurrentIdentity(endpoint))return;
  MicrosoftBox.IsChecked=false;RebootBox.IsChecked=false;
  string saved066="";
  if(Guid.TryParse(id,out var guid066)&&bits187.TryGetValue(BitsKey187(row.Host,guid066),out var point066)&&
     point066.Endpoint==Identity40.EndpointKey(endpoint)&&point066.PreviousBytes066>=0&&point066.Seen-point066.PreviousAt066>=TimeSpan.FromSeconds(10)&&
     DateTimeOffset.UtcNow-point066.Seen<TimeSpan.FromSeconds(30)&&DateTimeOffset.UtcNow>=point066.Seen){
   saved066="$dcRecent066="+PowerShellBridge.Literal(id)+";$dcAt066="+PowerShellBridge.Literal(point066.Seen.ToString("o"))+
    ";$dcReceived066="+point066.Bytes+";$dcDelta066="+(point066.Bytes-point066.PreviousBytes066)+";\n";
  }
  var code=saved066+"$dcBitsDiagnostics187=$true;$dcSelectedBits187="+PowerShellBridge.Literal(id)+";\n"+DownloadDiagnosticScript;
  await Submit(new(){new(){Name="Диагностика BITS · замеры, события и источник",Kind="PowerShell",Code=code}},"Commands",true);
 });
 async void RestartBits187_Click(object sender,RoutedEventArgs e)=>await Guard(async()=>{
  var row=Current();
  if(row.Target.AdDisabled){Notify(row.Name+" · перезапуск BITS недоступен: компьютер отключён в AD.");return;}
  if(bitsPending187.Contains(row.Host)){Notify(row.Name+" · уже выполняется восстановление загрузки BITS.");return;}
  MicrosoftBox.IsChecked=false;RebootBox.IsChecked=false;
  await Submit(new(){new(){Name="Перезапуск службы BITS",Kind="PowerShell",TouchesUpdates=true,
   Code=RestartBitsPreflight187+RestartServicesScript(new[]{"BITS"},false)}},"Commands",focusOnly:true);
 });
 const string RestartBitsPreflight187=DomainConsole.Shared.Readiness231.SidScript+Readiness231.ServicingScript+"""
$ErrorActionPreference='Stop'
$key='HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate'
$policy=[uri](Get-ItemProperty -LiteralPath $key).WUServer
if(!$policy.IsAbsoluteUri -or $policy.Scheme -notin 'http','https' -or
   (Get-ItemProperty -LiteralPath (Join-Path $key 'AU')).UseWUServer -ne 1){throw 'Перезапуск отложен: источник WSUS не подтверждён.'}
Import-Module BitsTransfer -ErrorAction Stop
$active=@(Get-BitsTransfer -AllUsers -ErrorAction Stop|Where-Object JobState -notin 'Acknowledged','Cancelled')
if($active.Count -ne 1){throw 'Перезапуск отложен: единственная передача BITS не подтверждена.'}
$job=$active[0]
$files=@($job.FileList)
if($job.DisplayName -ne 'WU Client Download' -or $files.Count -ne 1 -or $job.JobState -notin 'Queued','Connecting','Transferring','Suspended','TransientError','Error' -or
   !(Test-DcSystem061 $job.OwnerAccount)){
 throw 'Перезапуск отложен: принадлежность передачи Windows Update не подтверждена.'
}
$file=[uri]$files[0].RemoteName
if(!$file.IsAbsoluteUri -or $file.Scheme -ne $policy.Scheme -or $file.Host -ne $policy.Host -or $file.Port -ne $policy.Port -or
   !$file.AbsolutePath.StartsWith('/Content/',[StringComparison]::OrdinalIgnoreCase)){throw 'Перезапуск отложен: файл не относится к настроенному WSUS.'}
if ((New-Object -ComObject Microsoft.Update.SystemInfo).RebootRequired -or
    (Test-Path -LiteralPath 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Component Based Servicing\RebootPending')){
 throw 'Перезапуск BITS отложен до перезагрузки Windows.'
}
if((New-Object -ComObject Microsoft.Update.Installer).IsBusy -or (Test-DcServicing231)){
 throw 'Перезапуск отложен: обнаружена установка или обслуживание Windows.'
}

""";
 public const string DownloadDiagnosticScript="""
$dcReadOnly37=$true
$ProgressPreference='SilentlyContinue'
Get-Service bits,wuauserv,UsoSvc|Select-Object Name,Status,StartType|Format-Table -AutoSize
try {Import-Module BitsTransfer -ErrorAction Stop;$jobs=@(Get-BitsTransfer -AllUsers -ErrorAction Stop|Where-Object {$_.DisplayName -eq 'WU Client Download' -and (!$dcSelectedBits187 -or $_.JobId -eq $dcSelectedBits187)}|Select-Object -First 8)}catch{Write-Output ('Снимок BITS недоступен: '+$_.Exception.Message);$jobs=@()}
if($dcSelectedBits187){$jobs=@($jobs|Where-Object JobId -eq $dcSelectedBits187)}
if(!$jobs.Count){'Заданий BITS Windows Update не найдено.'}
$before=@{}
foreach($j in $jobs){$before[[string]$j.JobId]=[decimal]$j.BytesTransferred;'BITS '+$j.JobId+'; состояние: '+$j.JobState+'; приоритет: '+$j.Priority+'; получено: '+$j.BytesTransferred+'; размер: '+$(if($j.BytesTotal -eq [uint64]::MaxValue){'неизвестен'}else{$j.BytesTotal});'Создано: '+$j.CreationTime+'; изменено: '+$j.ModificationTime+'; политика стоимости: '+$j.TransferPolicy;if($j.ErrorDescription){'Ошибка BITS: '+$j.ErrorDescription};$j.FileList|Select-Object -First 1|ForEach-Object {'Источник: '+$_.RemoteName;'Файл: '+$_.LocalName}}
if($dcRecent066 -and $jobs.Count -eq 1 -and $jobs[0].JobId -eq $dcRecent066 -and
   $jobs[0].BytesTransferred -eq $dcReceived066 -and [DateTimeOffset]::Parse($dcAt066) -ge [DateTimeOffset]::UtcNow.AddSeconds(-30)){
 'По двум последним снимкам BITS · прирост '+$dcDelta066+' байт · '+$dcAt066
}elseif($jobs.Count){Start-Sleep -Seconds 10;try{$after=@(Get-BitsTransfer -AllUsers -ErrorAction Stop)}catch{'Второй снимок BITS не получен: '+$_.Exception.Message;$after=$null};if($null -ne $after){foreach($j in $jobs){$fresh=$after|Where-Object JobId -eq $j.JobId;if($fresh){$change=[decimal]$fresh.BytesTransferred-$before[[string]$j.JobId];'Повторный снимок '+$j.JobId+' · '+$fresh.JobState+' · прирост '+$change+' байт';if($fresh.ErrorDescription){'Ошибка BITS: '+$fresh.ErrorDescription};if($fresh.Error){'Код ошибки BITS: 0x'+([int]$fresh.Error.ErrorCode).ToString('X8')}}else{'Задание '+$j.JobId+' больше не найдено; результат проверяется в Windows Update.'}}}}
if($dcBitsDiagnostics187){
 '## Политика BITS и диск'
 Get-ItemProperty 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\BITS' -ErrorAction SilentlyContinue|Select-Object EnableBITSMaxBandwidth,MaxTransferRateOnSchedule,MaxTransferRateOffSchedule,MaxBandwidthValidFrom,MaxBandwidthValidTo,UseSystemMaximum,MaxDownloadTime|Format-List|Out-String
 Get-CimInstance Win32_LogicalDisk -Filter ('DeviceID="'+$env:SystemDrive+'"')|Select-Object DeviceID,FreeSpace,Size|Format-List|Out-String
 '## События BITS и Windows Update'
 foreach($log in 'Microsoft-Windows-Bits-Client/Operational','Microsoft-Windows-WindowsUpdateClient/Operational'){
  try{Get-WinEvent -FilterHashtable @{LogName=$log;StartTime=(Get-Date).AddHours(-2)} -MaxEvents 40 -ErrorAction Stop|Where-Object {!$dcSelectedBits187 -or $log -like '*WindowsUpdateClient*' -or ($_.ToXml()).Contains([string]$dcSelectedBits187)}|Select-Object -First 10 TimeCreated,Id,Message|Format-List|Out-String}catch{'События не получены · '+$log+' · '+$_.Exception.Message}
 }
 if($jobs.Count -eq 1){
  '## Источник WSUS · проба диапазона'
  try{
   $uri=[uri]($jobs[0].FileList|Select-Object -First 1).RemoteName
   $key='HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate'
   $policy=[uri](Get-ItemProperty -LiteralPath $key -ErrorAction Stop).WUServer
   if((Get-ItemProperty -LiteralPath (Join-Path $key 'AU') -ErrorAction Stop).UseWUServer -ne 1 -or !$uri.IsAbsoluteUri -or !$policy.IsAbsoluteUri -or $uri.Scheme -notin 'http','https' -or $uri.UserInfo -or $uri.Scheme -ne $policy.Scheme -or $uri.Host -ne $policy.Host -or $uri.Port -ne $policy.Port -or !$uri.AbsolutePath.StartsWith('/Content/',[StringComparison]::OrdinalIgnoreCase)){throw 'URL выбранного файла не принадлежит действующему WSUS'}
   $request=[Net.HttpWebRequest]::Create($uri);$request.AllowAutoRedirect=$false;$request.Timeout=5000;$request.ReadWriteTimeout=5000;$request.AddRange(0,65535)
   $watch=[Diagnostics.Stopwatch]::StartNew();$response=$request.GetResponse()
   try{'HTTP '+[int]$response.StatusCode+' · Content-Range '+$response.Headers['Content-Range']+' · ответ за '+$watch.ElapsedMilliseconds+' мс'}finally{$response.Close();$request.Abort()}
  }catch{'Проба HTTP: '+$_.Exception.Message}
  'Проба читает заголовки в контексте диагностической команды; прокси и скорость BITS проверяются отдельно.'
 }
}
'Сравните этот замер с последней точкой штатного наблюдения перед выбором восстановления.'
try{'Установщик WUA занят: '+(New-Object -ComObject Microsoft.Update.Installer).IsBusy}catch{'Состояние установщика неизвестно: '+$_.Exception.Message}
Get-CimInstance Win32_Process -Filter "Name='MRT.exe' OR Name='MsMpEng.exe' OR Name='TiWorker.exe'"|Select-Object Name,ProcessId,ParentProcessId,CreationDate|Format-Table -AutoSize
Get-WinEvent -FilterHashtable @{LogName='System';Id=7031,7034;StartTime=(Get-Date).AddHours(-2)} -MaxEvents 10 -ErrorAction SilentlyContinue|Format-List TimeCreated,Message
$p=Join-Path $env:windir 'debug\mrt.log';if(Test-Path $p){Get-Content $p -Tail 30}
""";
 static bool Maintenance(List<CommandStep> steps,bool microsoft)=>NeedsUpdateCheck(steps,microsoft);
 async void Recommendation_Click(object sender,RoutedEventArgs e){var r=ActiveRow();string action=r.Target.State?.RecommendationAction??"";if(action=="Memory")MemoryDiagnostics_Click(sender,e);else if(action=="Download")CacheCleanup_Click(sender,e);else if(action=="Defender")Defender_Click(sender,e);else if(action=="Queue")RecoverReport_Click(sender,e);else WaitingDiagnostics_Click(sender,e);}
}

