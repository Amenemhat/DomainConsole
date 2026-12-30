using DomainConsole.Shared;
namespace DomainConsole;

// A server result describes updates only. It never grants access to the
// transport, changes a job, or refreshes a reboot/connection observation.
internal readonly record struct ReportBadge065(string Kind,string Hint,int? Count=null,string Stamp=""){
 public bool Error=>Kind is "Error" or "SyncError";
 public static ReportBadge065 Read(CachedWsusReport? cache,DateTimeOffset now,int hours,bool conflict){
  if(conflict)return new("Warning","Сверьте идентификатор клиента WSUS");
  if(cache==null||!cache.Found)return default;
  if(cache.LookupMissing53||cache.LookupError53.StartsWith("Клиент не найден при последнем чтении WSUS",StringComparison.Ordinal))
   return new("NoWsus","Запись клиента не найдена при последнем чтении WSUS");
  var r=cache.Report;
  var stamp=Display36.Date(r.LastReportedUtc);
  var tone=ReportPresentation35.Tone(r.LastReportedUtc,now,hours);
  bool complete=r.RequiredComplete&&r.RequiredError.Length==0&&r.ApprovedUnknownCount==0&&r.NeededCount>=0;
  string summary="к установке "+(complete?r.NeededCount.ToString():"неизвестно")+" · ошибок "+Math.Max(r.FailedCount,r.ApprovedFailedCount);
  if(tone=="Stale")return new("Stale","Прежний отчёт WSUS · "+stamp+" · "+summary);
  if(tone!="Success")return new("WsusIncomplete","Дата отчёта WSUS не подтверждена · "+stamp);
  string hint="По данным WSUS · "+stamp+" · "+summary;
  int? count=complete?r.NeededCount:null;
  if(r.FailedCount>0||r.ApprovedFailedCount>0)return new("Error",hint,count);
  if(r.LastSyncResult is "Failed" or "FailedWithErrors")return new("SyncError",hint+" · ошибка синхронизации",count);
  if(r.InstalledPendingRebootCount>0)return new("Reboot",hint+" · ожидается перезагрузка",count);
  if(!complete||count==0&&r.LastSyncResult!="Succeeded")return new("WsusIncomplete",hint+" · неполные данные");
  return new(count==0?"WsusHealthy":"Needed",hint,count);
 }
}
public partial class MainWindow {
 ReportBadge065 ReadBadge065(ComputerRow row,DateTimeOffset now){
  if(row.Target.AdDisabled)return default;
  if(row.IdentityConflict58)return ReportBadge065.Read(null,now,0,true);
  if(!reportCache.TryGetValue(row.Host,out var cache)||!CacheMatches(cache)||!cache.Found)return default;
  var report=cache.Report;
  var name=report.FullDomainName.TrimEnd('.');
  var host=row.Host.TrimEnd('.');
  bool foreign=cache.Host41.Length!=0&&!cache.Host41.Equals(row.Host,StringComparison.OrdinalIgnoreCase);
  if(name.Length>0&&!System.Net.IPAddress.TryParse(host,out _)&&!name.Equals(host,StringComparison.OrdinalIgnoreCase)&&
     (host.Contains('.')||!name.StartsWith(host+".",StringComparison.OrdinalIgnoreCase)))foreign=true;
  // Do not require a collector snapshot. If both sides have IDs, a mismatch
  // is evidence against attributing this report to the selected computer.
  if(Guid.TryParse(report.ComputerTargetId209,out var id)&&id!=Guid.Empty&&
     Guid.TryParse(rebootSnapshots.GetValueOrDefault(row.Host)?.Identity58?.SusClientId,out var client)&&
     client!=Guid.Empty&&client!=id)foreign=true;
  var badge=ReportBadge065.Read(cache,now,ReportPresentation35.FreshHours,foreign);
  if(!foreign&&badge.Kind is "Needed" or "WsusHealthy"){
   var plan=PlanView612(row,cache);
   if(plan!=null)badge=new(plan.Offers.Count>0?"Needed":"WsusHealthy",plan.Caption,plan.Offers.Count);
   else if(WaitingForContent210(cache,now))badge=new("WsusHealthy",ContentWait210,0);
   else if(EffectiveUpdateViewFor210(row,cache,now) is {} view&&view.Offers.Count>0)
    badge=new("Needed",view.Caption,view.Offers.Count);
  }
  if(badge.Kind is "WsusHealthy" or "Error" or "SyncError" or "Needed" or "Reboot")
   badge=badge with{Stamp=Display36.Date(report.LastReportedUtc)};
  if(badge.Kind=="Reboot"&&rebootSnapshots.TryGetValue(row.Host,out var boot)&&
      (Criteria45.Newer(boot.BootUtc,report.LastReportedUtc)||
       boot.Required==false&&Criteria45.Newer(boot.CollectedUtc,report.LastReportedUtc)))
   return new("ReportPending","Отчёт WSUS предшествует подтверждению состояния перезагрузки");
  return badge;
 }
}
