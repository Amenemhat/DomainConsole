using DomainConsole.Shared;
namespace DomainConsole;
public partial class MainWindow {
 WsusInstallScope209? ActionScope064(TargetRecord target,WsusInstallScope209? scope){
  if(!reportCache.TryGetValue(target.Host,out var cache)||!CacheMatches(cache)||!cache.Found||cache.LookupError53.Length!=0||cache.LookupMissing53||
     !FreshInstallReport209(cache.Report,DateTimeOffset.UtcNow)||!rebootSnapshots.TryGetValue(target.Host,out var snap)||
     !IdentityMatches061(cache.Report,snap)||snap.Identity58 is not {UseWUServer:1} id||
     !SearchCompatible061(target.Host,new RemoteState{ManagedSource54=true,Selection061=1,Server061=id.Server,UpdateSource54="WSUS"}))return null;
  var eligible=EligibleUpdates209(cache.Report);
  var keys=cache.Report.RequiredUpdates.Where(u=>u.Superseded54!=true).Select(u=>WsusInstallScope209.UpdateKey(u.Id,u.Revision))
   .Where(k=>eligible.Contains(k)&&(scope==null||scope.Updates.Count==0||scope.Updates.Contains(k,StringComparer.OrdinalIgnoreCase))).Distinct().ToList();
  return keys.Count==0?null:new(){Server=id.Server,ClientId=id.SusClientId,ReportKey210=ApprovalReportKey210(cache),Updates=keys};
 }
 RemoteState? SavedActions064(ComputerRow row){
  if(!reportCache.TryGetValue(row.Host,out var cache)||!CacheMatches(cache)||!cache.Found||cache.LookupError53.Length!=0||cache.LookupMissing53||
     !cache.Report.RequiredListComplete||!rebootSnapshots.TryGetValue(row.Host,out var snap)||!IdentityMatches061(cache.Report,snap))return null;
  var entry=HostJobs39(row.Host).FirstOrDefault(x=>CurrentIdentity(x.Target)&&CurrentEndpoint(x.Target)&&
   x.Target.Status!="LaunchRejected"&&x.Job.Steps.Any(s=>s.Kind is "UpdateScan" or "Updates" or "CacheCleanup"||s.Name=="Назначения WUA · локальный каталог"));
  if(entry.Target?.Status is not ("Completed" or "VerifiedAfterReboot")||
     entry.Target.State is not {ActionSummary064.Length:>0,SearchCompleted217:true,InstalledCount38:0} state||
     state.ActionReport064!=ApprovalReportKey210(cache)||!SearchCompatible061(row.Host,state))return null;
  return state;
 }
 const string DetectionText064="WSUS одобрил установку. Windows видит пакет только для проверки применимости. Установка сейчас недоступна.";
 void PaintActions064(ComputerRow row){
  if(row.Hold064||row.Target.AdDisabled||row.Working||ActiveWork60(row.Host,true).Target!=null||
     preparing60.ContainsKey(PreparationKey60(row.Host,"WSUS"))||Returning062(row.Host)||maintenancePlans.GetValueOrDefault(row.Host) is {Done:false}||
     SavedActions064(row) is not {} saved)return;
  if(saved.Detection064){
   if(saved.EmptyOffers064&&RebootReason(row).Length==0){
    CurrentStage.Text="Назначения WSUS · Windows сообщает Detection";
    CurrentStage.Foreground=Theme.Tone("Warning");OperationGlyph38.Kind="Warning";OperationGlyph38.Tint=CurrentStage.Foreground;
   }
   RestoreCache064.Visibility=System.Windows.Visibility.Visible;
   RestoreCache064.ToolTip="Detection сам по себе не доказывает повреждение кэша. Восстановление требует подтверждения.";
  }
  OperationDetail38.Text=(saved.Detection064?DetectionText064+"\n":"")+string.Join("\n",saved.ActionSummary064.Split('\n').Take(2));
  OperationDetail38.ToolTip=saved.ActionSummary064;OperationDetail38.Visibility=System.Windows.Visibility.Visible;
 }
 async Task InspectActions062(){
  var row=Current();
  if(SavedActions064(row) is {} prior){System.Windows.MessageBox.Show(this,prior.ActionSummary064,"Сохранённые назначения WUA");return;}
  if(ActiveWork60(row.Host,true).Target!=null||HostJobs39(row.Host).Any(x=>ActiveTarget(x.Target)&&x.Job.Steps.Any(s=>s.Name=="Назначения WUA · локальный каталог")))
   throw new InvalidOperationException("Проверка уже выполняется. Дождитесь результата.");
  if(!reportCache.TryGetValue(row.Host,out var cache)||!CacheMatches(cache)||!cache.Found||cache.LookupError53.Length!=0||cache.LookupMissing53)
   throw new InvalidOperationException("Нет действующего отчёта выбранного сервера WSUS.");
  if(!cache.Report.RequiredListComplete)throw new InvalidOperationException("Список назначений WSUS неполный.");
  if(!rebootSnapshots.TryGetValue(row.Host,out var snapshot)||snapshot.Identity58==null)throw new InvalidOperationException("В сохранённом снимке нет идентификатора клиента.");
  if(!IdentityMatches061(cache.Report,snapshot))throw new InvalidOperationException("Имя или SusClientId клиента не совпадает с отчётом WSUS.");
  if(snapshot.Identity58 is not {UseWUServer:1} identity||!SearchCompatible061(row.Host,new RemoteState{ManagedSource54=true,UpdateSource54="WSUS",Selection061=1,Server061=identity.Server}))
   throw new InvalidOperationException("Не подтверждено совпадение источника из политики клиента с выбранным сервером WSUS.");
  var script=ActionScript062(cache.Report,identity.Server);
  MicrosoftBox.IsChecked=false;
  RebootBox.IsChecked=false;
  await Submit(new(){new(){Name="Назначения WUA · локальный каталог",Kind="PowerShell",Code=script}},"Commands",focusOnly:true,explicitTarget223:row);
 }
 static string ActionScript062(WsusReport report,string server){
  var keys=report.RequiredUpdates.Where(u=>u.Superseded54!=true&&!u.PriorRevision210&&u.Revision>0&&
   Guid.TryParse(u.Id,out var id)&&id!=Guid.Empty).Select(u=>Guid.Parse(u.Id).ToString("D")+":"+u.Revision).Distinct().ToArray();
  if(keys.Length==0)throw new InvalidOperationException("Нет назначений для проверки.");
  int total066=keys.Length;keys=keys.Take(16).ToArray();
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
if($keys.Count -lt {{total066}}){Write-Output 'Неполная проверка · выбрано {{keys.Length}} из {{total066}} назначений'}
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
