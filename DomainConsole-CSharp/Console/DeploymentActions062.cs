using DomainConsole.Shared;
namespace DomainConsole;
public partial class MainWindow {
 async Task InspectActions062(){
  var row=Current();
  if(!reportCache.TryGetValue(row.Host,out var cache)||!CacheMatches(cache)||!cache.Found||
     cache.LookupError53.Length!=0||cache.LookupMissing53||!cache.Report.RequiredListComplete||
     !rebootSnapshots.TryGetValue(row.Host,out var snapshot)||!IdentityMatches061(cache.Report,snapshot)||
     snapshot.Identity58 is not {UseWUServer:1} identity||
     !SearchCompatible061(row.Host,new RemoteState{ManagedSource54=true,UpdateSource54="WSUS",Selection061=1,Server061=identity.Server}))
   throw new InvalidOperationException("Нужны полный список WSUS и совпадение источника и идентификатора ПК. Обновите отчёт и состояние клиента.");
  var script=ActionScript062(cache.Report,identity.Server);
  MicrosoftBox.IsChecked=false;
  RebootBox.IsChecked=false;
  await Submit(new(){new(){Name="Назначения WUA · локальный каталог",Kind="PowerShell",Code=script}},"Commands",focusOnly:true,explicitTarget223:row);
 }
 static string ActionScript062(WsusReport report,string server){
  var keys=report.RequiredUpdates.Where(u=>u.Superseded54!=true&&!u.PriorRevision210&&u.Revision>0&&
   Guid.TryParse(u.Id,out var id)&&id!=Guid.Empty).Select(u=>Guid.Parse(u.Id).ToString("D")+":"+u.Revision).Distinct().Take(17).ToArray();
  if(keys.Length==0||keys.Length>16)throw new InvalidOperationException("Для проверки нужно от 1 до 16 назначений без подтверждённой замены.");
  var client=Guid.Parse(report.ComputerTargetId209);
  var source=Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(server.TrimEnd('/')));
  return $$"""
$ErrorActionPreference='Stop'
if(![Security.Principal.WindowsIdentity]::GetCurrent().IsSystem){throw 'Диагностика доступна только локальному исполнителю SYSTEM'}
$wu=Get-ItemProperty 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate'
$au=Get-ItemProperty 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU'
$target=(Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate').SusClientId
if($au.UseWUServer -ne 1 -or ([string]$wu.WUServer).TrimEnd('/') -ne [Text.Encoding]::UTF8.GetString([Convert]::FromBase64String('{{source}}')) -or [guid]$target -ne [guid]'{{client:D}}'){throw 'Источник или идентификатор ПК изменился. Обновите отчёт WSUS.'}
$keys=@('{{string.Join("','",keys)}}')
$filter=($keys|ForEach-Object {"(UpdateID='$($_.Split(':')[0])' and DeploymentAction=*)"}) -join ' or '
$s=(New-Object -ComObject Microsoft.Update.Session).CreateUpdateSearcher()
$s.ServerSelection=1
$s.Online=$false
$s.IncludePotentiallySupersededUpdates=$true
$r=$s.Search($filter)
"Локальный каталог WUA · $(Get-Date -Format 'dd.MM.yyyy HH:mm') · $($wu.WUServer) · без загрузки и установки"
if($r.ResultCode -ne 2 -or $r.Warnings.Count){throw "Неполный ответ WUA · код $($r.ResultCode) · предупреждений $($r.Warnings.Count)"}
$items=@{}
foreach($u in $r.Updates){$items[($u.Identity.UpdateID+':'+$u.Identity.RevisionNumber)]=$u}
foreach($key in $keys){
 $u=$items[$key]
 if(!$u){"$key · эта ревизия не найдена. Причина расхождения пока не установлена.";continue}
 $action=switch([int]$u.DeploymentAction){
  1 {'Windows видит назначение на установку'}
  3 {'WSUS одобрил установку · Windows видит пакет только для проверки применимости. Проверьте назначение и локальное хранилище.'}
  4 {'Необязательная установка'}
  2 {'Удаление'}
  default {'Назначение на установку не подтверждено'}
 }
 "$($u.Title) · $key · DeploymentAction=$($u.DeploymentAction) · $action · установлено=$($u.IsInstalled) · скрыто=$($u.IsHidden)"
}
""";
 }
}
