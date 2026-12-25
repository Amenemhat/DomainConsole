using System.Windows;
using System.Windows.Controls;
namespace DomainConsole;
public sealed class CacheChoice:Window {
 public string Mode {get;private set;}="Download";public bool Backup {get;private set;}public bool Catroot {get;private set;}public bool OldOnly {get;private set;}
 public CacheChoice(Window owner,string host=""){Owner=owner;Title="Очистка кэша обновлений"+(host.Length>0?" · "+host:"");Width=520;SizeToContent=SizeToContent.Height;WindowStartupLocation=WindowStartupLocation.CenterOwner;var panel=new StackPanel{Margin=new(18)};var mode=new ComboBox{SelectedIndex=0,Margin=new(0,8,0,12)};foreach(var text in new[]{"Минимальная: скачанные файлы (Download)","Очередь отчётности: EventCache / EventCache.v2","Полный сброс SoftwareDistribution"})mode.Items.Add(text);panel.Children.Add(mode);panel.Children.Add(new TextBlock{Text="Полный сброс удаляет локальную базу и отображаемую историю Windows Update; установленные обновления сохраняются. Очистка очереди удаляет неотправленные события. Перед очисткой проверяется занятость Windows Update. При включённом автообслуживании после сброса выполняются поиск и установка найденных обновлений; перезагрузка отдельно по разрешению.",TextWrapping=TextWrapping.Wrap});var backup=new CheckBox{Content="Сохранить резервную копию",Margin=new(0,12,0,6)};var catroot=new CheckBox{Content="Дополнительно сбросить catroot2",Margin=new(0,0,0,12),ToolTip="Кэш каталогов подписи; используйте только для соответствующих ошибок."};if(host.Length!=0)backup.IsChecked=true;panel.Children.Add(backup);panel.Children.Add(catroot);var old=new Button{Content="Удалить старые кэши",Margin=new(0,8,0,8),ToolTip="Удаление временных остатков без сброса действующего кэша, поиска обновлений и перезапуска служб. Резервные копии сохраняются."};old.Click+=(s,e)=>{OldOnly=true;DialogResult=true;};panel.Children.Add(old);var buttons=new WrapPanel();var ok=new Button{Content=host.Length==0?"Продолжить к выбору компьютеров":"Продолжить · "+host,Padding=new(10)};ok.Click+=(s,e)=>{Mode=mode.SelectedIndex==0?"Download":mode.SelectedIndex==1?"Queue":"Full";Backup=backup.IsChecked==true;Catroot=catroot.IsChecked==true;DialogResult=true;};buttons.Children.Add(ok);buttons.Children.Add(new Button{Content="Отмена",IsCancel=true,Padding=new(10)});panel.Children.Add(buttons);Content=panel;}
}
public static class CacheScripts {
 public static string Build(string mode,bool backup,bool catroot)=>"$mode='"+mode+"';$backup="+(backup?"$true":"$false")+";$catroot="+(catroot?"$true":"$false")+";"+Body;
 public const string ServiceJournal47="""
function Register-DcServiceRestore47([string]$name){
 if(!$dcServiceRecovery47){return}
 [IO.Directory]::CreateDirectory($dcServiceRecovery47)|Out-Null
 if([IO.File]::GetAttributes($dcServiceRecovery47) -band [IO.FileAttributes]::ReparsePoint){throw 'Каталог восстановления служб является ссылкой'}
 $path=Join-Path $dcServiceRecovery47 ($name+'.pending')
 if((Test-Path -LiteralPath $path) -and ((Get-Item -LiteralPath $path -Force -ErrorAction Stop).Attributes -band [IO.FileAttributes]::ReparsePoint)){throw 'Запись восстановления служб является ссылкой'}
 [IO.File]::WriteAllText($path,[DateTime]::UtcNow.ToString('o'))
}
function Complete-DcServiceRestore47([string]$name){
 if(!$dcServiceRecovery47){return}
 $path=Join-Path $dcServiceRecovery47 ($name+'.pending')
 if(Test-Path -LiteralPath $path){Remove-Item -LiteralPath $path -Force -ErrorAction Stop}
}
""";
 public const string Body=ServiceJournal47+"\n"+"""
$ErrorActionPreference='Stop';$ProgressPreference='SilentlyContinue'
if(!$dcAllowUpdateConflict -and (New-Object -ComObject Microsoft.Update.Installer).IsBusy){throw 'Установщик WUA занят. Очистка не начата.'}
$root=Join-Path $env:windir 'SoftwareDistribution'
$paths=if($mode -eq 'Download'){@(Join-Path $root 'Download')}elseif($mode -eq 'Queue'){@((Join-Path $root 'EventCache'),(Join-Path $root 'EventCache.v2'))}elseif($mode -eq 'Full'){@($root)}else{throw 'Неизвестный режим очистки'}
if($catroot){$paths+=Join-Path $env:windir 'System32\catroot2'}
$services=@('UsoSvc','wuauserv','bits','cryptsvc')
$services=@($services|Where-Object {Get-Service $_ -ErrorAction SilentlyContinue})
$stage='Проверка корневых путей';$currentPath='';$primary=$null;$restoreErrors=@();$detached=@();$restoreServices=New-Object 'System.Collections.Generic.List[string]'
function Assert-DcCachePath49([string]$path){
 # Validate every existing ancestor: Download can be ordinary while its parent is a junction.
 for($part=[IO.Path]::GetFullPath($path);$part;$part=[IO.Path]::GetDirectoryName($part)){
  if(Test-Path -LiteralPath $part){$entry=Get-Item -LiteralPath $part -Force -ErrorAction Stop
   if(!$entry.PSIsContainer){throw ('Путь кэша не является каталогом: '+$part)}
   if($entry.Attributes -band [IO.FileAttributes]::ReparsePoint){throw ('Ссылка в пути кэша: '+$part)}
  }
 }
}
function Register-OldCache34([string]$path){
 $manifest=Join-Path $env:ProgramData 'DomainConsoleCSharp\pending-cache-cleanup.jsonl'
 try{[IO.Directory]::CreateDirectory((Split-Path $manifest))|Out-Null;(@{Path=$path;CreatedUtc=[DateTime]::UtcNow.ToString('o')}|ConvertTo-Json -Compress)|Add-Content -LiteralPath $manifest -Encoding UTF8}
 catch{'WARNING: Не удалось зарегистрировать удаление; каталог будет обнаружен фоновой очисткой: '+$path+'; '+$_.Exception.Message}
}

try {
 foreach($p in $paths){$currentPath=$p;Assert-DcCachePath49 $p}
 $stage='Остановка служб';$currentPath=''
 foreach($name in $services){$currentPath=$name;Register-DcServiceRestore47 $name;$restoreServices.Add($name);Stop-Service $name -ErrorAction Stop;(Get-Service $name).WaitForStatus('Stopped',[TimeSpan]::FromSeconds(20))}
 foreach($p in $paths){$stage='Изоляция старого кэша';$currentPath=$p;Assert-DcCachePath49 $p
  if(Test-Path -LiteralPath $p){
   $suffix=if($backup){'.DomainConsoleBackup_'}else{'.DomainConsolePendingDelete_'}
   $dest=$p+$suffix+(Get-Date -Format 'yyyyMMdd_HHmmss')+'_'+[Guid]::NewGuid().ToString('N').Substring(0,6)
   try{[IO.Directory]::Move($p,$dest)}catch [IO.DirectoryNotFoundException]{if(!(Test-Path -LiteralPath $p) -and !(Test-Path -LiteralPath $dest)){'Каталог исчез до изоляции: '+$p;continue};throw}
   if((Test-Path -LiteralPath $p) -or !(Test-Path -LiteralPath $dest)){throw 'Перенос каталога не подтверждён'}
   $detached+=@{Original=$p;Detached=$dest;Backup=$backup};if(!$backup){Register-OldCache34 $dest}
   if($backup){'Резервная копия: '+$dest}else{'Старый кэш изолирован: '+$dest}
  }else{'Каталог отсутствует: '+$p}
 }
 if($mode -eq 'Full'){[IO.Directory]::CreateDirectory($root)|Out-Null}
} catch {
 $primary=$_
 'Этап сбоя: '+$stage;'Объект: '+$currentPath
 'Тип: '+$_.Exception.GetType().FullName;'HRESULT: 0x'+$_.Exception.HResult.ToString('X8')
 'ErrorId: '+$_.FullyQualifiedErrorId;'Target: '+$_.TargetObject
 'Позиция: '+$_.InvocationInfo.PositionMessage
 if($_.Exception.InnerException){'Вложенная ошибка: '+$_.Exception.InnerException.ToString()}
} finally {
 foreach($name in $restoreServices){try{Start-Service $name -ErrorAction Stop;(Get-Service $name).WaitForStatus('Running',[TimeSpan]::FromSeconds(20));Complete-DcServiceRestore47 $name}catch{$restoreErrors+=$name+': '+$_.Exception.Message}}
}

if($primary){if($restoreErrors.Count){'Дополнительный сбой восстановления служб: '+($restoreErrors -join '; ')};throw $primary}
if($restoreErrors.Count){throw ('Не восстановлены службы: '+($restoreErrors -join '; '))}
$cleanupStarted50=$false
if(@($detached|Where-Object {!$_.Backup}).Count){
 try{Start-ScheduledTask -TaskName 'DomainConsoleCSharp-Maintenance' -ErrorAction Stop;$cleanupStarted50=$true;'Фоновая очистка изолированных кэшей запущена.'}catch{'WARNING: Изоляция кэша выполнена, но запуск фоновой очистки не подтверждён: '+$_.Exception.Message+'; используйте «Удалить старые кэши».'}
}
# Logical reset is complete. Removing detached files is a separate, bounded cleanup task.
if($detached.Count){
 if($backup){'Кэш сброшен; службы запущены. Резервная копия сохранена.'}
 else{'Кэш сброшен; службы запущены. Старый кэш передан на отдельное удаление; резервная копия не создавалась.'}
}else{'Каталоги для изоляции отсутствуют; службы запущены. Данные кэша не переносились.'}
if($dcCacheResult50){
 $result50=@{Isolated=$detached.Count;Backups=@($detached|Where-Object {$_.Backup}).Count;PendingDelete=@($detached|Where-Object {!$_.Backup}).Count;CleanupStarted=$cleanupStarted50}
 [IO.File]::WriteAllText($dcCacheResult50,($result50|ConvertTo-Json -Compress),[Text.UTF8Encoding]::new($false))
}

""";
}

