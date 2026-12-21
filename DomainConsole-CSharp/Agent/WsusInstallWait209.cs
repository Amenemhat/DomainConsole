using System;
using Microsoft.Win32;
using DomainConsole.Shared;

namespace DomainConsole.Agent {
 internal static partial class Program {
  static int? RegistryNumber209(RegistryKey key,string name)=>key?.GetValue(name) is int value?(int?)value:null;

  static void VerifyAutomaticInstall209(string source,bool reviewOnly=false){
   var scope=Job.InstallScope209;
   if(scope==null)return;
   if(Job.UpdateSource54!="WSUS"||Job.AutoReboot||Job.AllowUpdateConflict||
      !scope.ValidAction234(reviewOnly))
    throw new InvalidOperationException("Некорректный режим задания или список назначений WSUS.");
   if(!DateTimeOffset.TryParse(scope.ExpiresUtc,out var expires)||expires<=DateTimeOffset.UtcNow){
    State.RefreshScope234=true;
    throw new InvalidOperationException("Нужно обновить назначение WSUS перед продолжением. Скачанные данные сохранены.");
   }

   string reporting,installedId;
   WsusInstallPolicy209 policy;
   using(var wu=Registry.LocalMachine.OpenSubKey(WsusInstallPolicy209.RegistryPath))
   using(var au=wu?.OpenSubKey("AU"))
   using(var identity=Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate")){
    var everyWeek=RegistryNumber209(au,"ScheduledInstallEveryWeek");
    int mask=0;
    if(everyWeek!=1){
     for(int i=0;i<WsusInstallPolicy209.WeekKeys.Length;i++)
      if(RegistryNumber209(au,WsusInstallPolicy209.WeekKeys[i])==1)mask|=1<<i;
     if(everyWeek==0&&mask==0)mask=16;
    }
    policy=new WsusInstallPolicy209{
     AUOptions=RegistryNumber209(au,"AUOptions"),NoAutoUpdate=RegistryNumber209(au,"NoAutoUpdate"),
     Day=RegistryNumber209(au,"ScheduledInstallDay"),Hour=RegistryNumber209(au,"ScheduledInstallTime"),
     Maintenance=RegistryNumber209(au,"AutomaticMaintenanceEnabled"),WeekMask=mask,TimeZoneId=TimeZoneInfo.Local.Id
    };
    reporting=Convert.ToString(wu?.GetValue("WUStatusServer"));
    installedId=Convert.ToString(identity?.GetValue("SusClientId"));
    if(RegistryNumber209(au,"UseWUServer")!=1||
       !WsusInstallScope209.SameUri(source,Convert.ToString(wu?.GetValue("WUServer"))))
     throw new InvalidOperationException("Источник Windows Update изменился перед автоустановкой.");
   }
   if(!WsusInstallScope209.SameUri(scope.Server,source)||!WsusInstallScope209.SameUri(scope.StatusServer,reporting))
    throw new InvalidOperationException("Источник поиска или сервер отчётов WSUS изменился после проверки.");
   if(!Guid.TryParse(installedId,out var current)||!Guid.TryParse(scope.ClientId,out var expected)||current!=expected||current==Guid.Empty)
    throw new InvalidOperationException("Регистрация клиента WSUS изменилась после проверки.");
   if(scope.DownloadKeys223?.Count>0&&(!scope.RequestReport215||!reviewOnly||Job.AutoInstall54||!policy.AllowsBackgroundDownload223))
    throw new InvalidOperationException("Политика Windows не разрешает восстановление фоновой загрузки.");
   if((!reviewOnly&&policy.Disabled)||policy.Key!=scope.PolicyKey)
    throw new InvalidOperationException("Политика Windows Update изменилась после проверки.");
   if(RebootEvidence.Collect().Required!=false)
    throw new InvalidOperationException("Автоустановка отложена: требуется перезагрузка или её флаги не подтверждены.");
  }
 }
}
