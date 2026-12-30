using DomainConsole.Shared;
using System.Text.Json;
namespace DomainConsole;
public partial class MainWindow {
 Catalog612? Assignments612(TargetRecord target,string job,string? after=null){
  if(!CurrentIdentity(target)||!CurrentEndpoint(target)||!reportCache.TryGetValue(target.Host,out var cache)||
     !CacheMatches(cache)||!cache.Found||cache.LookupMissing53||cache.LookupError53.Length>0||
     !DateTimeOffset.TryParse(cache.ReceivedUtc,out var at)||at<DateTimeOffset.UtcNow.AddHours(-4)||
     at>DateTimeOffset.UtcNow.AddMinutes(1)||after!=null&&!Criteria45.Newer(cache.ReceivedUtc,after))return null;
  var r=cache.Report;
  var source=r.Raw611??r.RequiredUpdates;
  if(!Complete612(r)||!r.RequiredComplete||r.ApprovedUnknownCount>0||
     !Guid.TryParse(r.ComputerTargetId209,out var id)||id==Guid.Empty||
     source.Any(x=>!x.AssignedRevision210||x.Revision<1||!Guid.TryParse(x.Id,out _))||
     r.Raw611==null&&source.Count!=r.NeededCount||after==null&&source.Count==0)return null;
  var result=new Catalog612{Job=job,Target=id.ToString(),Received=cache.ReceivedUtc};
  foreach(var x in source){
   var fact=new PlanItem612{Id=x.Id,Revision=x.Revision,Phase=x.Ready611?"Ready":x.Withdrawn611?"Withdrawn":"Unavailable",
    Reason=x.Ready611?"":x.Withdrawn611?"Одобрение отозвано":x.Content062=="NotReady"?"Файлы ещё не готовы на WSUS":"Не подтверждена готовность WSUS"};
   if(x.LinkError611.Length==0)foreach(var link in x.Links611.Where(l=>!l.Declined&&l.Publication=="Published"))
    fact.Successors.Add(WsusInstallScope209.UpdateKey(link.Id,link.Revision));
   result.Items.Add(fact);
  }
  return result;
 }
 Catalog612? Changed612(TargetRecord target,string id){
  if(target.State is not {ManagedSource54:true,Plan612.Count:>0,Ended:""} state||state.Id!=id||
     !History.Any(x=>x.Id==id&&x.Targets.Any(t=>t.Host==target.Host&&ActiveTarget(t))))return null;
  return Assignments612(target,id,state.CatalogStamp612.Length>0?state.CatalogStamp612:state.SearchEnd061);
 }
 static string StepOwner612(RemoteState s){
  var item=s.UpdateIndex38>0?s.Plan612?.FirstOrDefault(x=>x.Order==s.UpdateIndex38):null;
  if(item==null||item.Phase is "Ожидает" or "Отложено")return "";
  return "Шаг "+item.Order+" · "+item.Phase+" · "+item.Owner+
   (item.DownloadOwner!=""&&item.Phase!="Скачивание"?" · скачивание · "+item.DownloadOwner:"");
 }
 static string PlanText612(RemoteState s){
  if(s.Plan612==null)return "";
  return "\nПлан установки · поиск "+Display36.Date(s.SearchEnd061)+" · выбрано "+s.Plan612.Count(x=>x.Order>0)+
   (s.CatalogStamp612.Length>0?" · назначения WSUS прочитаны "+Display36.Date(s.CatalogStamp612):" · по результату WUA")+
   string.Concat(s.Plan612.OrderBy(x=>x.Order==0?int.MaxValue:x.Order).Select(x=>
    "\n"+(x.Order>0?x.Order+". ":"— ")+x.Title+" · "+x.Phase+" · "+x.Reason+" · "+x.Owner+(x.DownloadOwner.Length>0?" · скачивание · "+x.DownloadOwner:"")+
    (x.Deadline==""?" · срок не подтверждён":" · срок "+Display36.Date(x.Deadline))+" · "+x.Key()));
 }
 EffectiveUpdateView210? PlanView612(ComputerRow row,CachedWsusReport cache){
  if(row.IdentityConflict58||row.Target.AdDisabled||cache.LookupMissing53||!CacheMatches(cache))return null;
  var entry=HostJobs39(row.Host).FirstOrDefault(x=>IsWsusJob(x.Job)&&x.Target.Status!="LaunchRejected"&&CurrentIdentity(x.Target)&&CurrentEndpoint(x.Target));
  if(entry.Target?.State is not {SearchCompleted217:true,ManagedSource54:true,Plan612.Count:>0} s||s.Id!=entry.Job.Id||
    s.StopStatus.Length>0||s.Status=="Cancelled"||s.UpdateSource54=="WindowsUpdate"||
    (s.CatalogStamp612.Length==0&&!SearchCompatible061(row.Host,s)&&!SameServer(s.Server061,activeWsus))||
    (s.CatalogStamp612.Length>0&&!Same612(s.Target612,cache.Report.ComputerTargetId209))||
    Criteria45.Newer(rebootSnapshots.GetValueOrDefault(row.Host)?.BootUtc??"",s.SearchEnd061)||
    (!ActiveTarget(entry.Target)&&(Criteria45.Newer(cache.Report.LastReportedUtc,s.Updated)||
      Criteria45.Newer(cache.ReceivedUtc,s.Updated)&&cache.Report.RequiredUpdates.Any(x=>x.Ready611&&
       !s.Plan612.Any(y=>y.Key()==WsusInstallScope209.UpdateKey(x.Id,x.Revision)))))||
    !DateTimeOffset.TryParse(s.SearchEnd061,out var at)||at>DateTimeOffset.UtcNow.AddMinutes(2)||
    !ActiveTarget(entry.Target)&&at<DateTimeOffset.UtcNow.AddHours(-4))return null;
  var ordered=s.Plan612.Where(x=>x.Order>0&&x.Phase is not ("Установлено" or "Пропущено")).OrderBy(x=>x.Order).ToList();
  var offers=ordered.Select(x=>new InstalledUpdate45{Title="Шаг "+x.Order+" · "+x.Phase+" · "+x.Title,Id=x.Id,Revision=x.Revision}).ToList();
  if(s.Scoped061){
   var seen=s.Plan612.Where(x=>x.Order>0).Select(x=>x.Key()).ToHashSet();
   foreach(var x in cache.Report.RequiredUpdates.Where(x=>x.Ready611&&!seen.Contains(WsusInstallScope209.UpdateKey(x.Id,x.Revision))))
    offers.Add(new(){Id=x.Id,Revision=x.Revision,Title="WSUS · вне подтверждённого плана · "+x.Title});
  }
  if(s.Plan612.All(x=>x.Order==0))return null;
  return new("К установке "+offers.Count+" · план SYSTEM по WUA · "+Display36.Date(s.SearchEnd061)+
   (s.Scoped061?" · проверена часть назначений":"")+" · установлено "+s.InstalledCount38+" из "+s.UpdateTotal38,offers);
 }
 static bool Finished612(PlanItem612 item,BackgroundDownload d,string stamp)=>
  (item.StartedInstall||item.Phase is "Установка" or "Установлено")&&item.Order>0&&item.Key()!=""&&
  Same612(item.Transfer,d.Id)&&item.File.Length>0&&item.Url.Length>0&&
  item.File.Equals(d.LocalName,StringComparison.OrdinalIgnoreCase)&&item.Url==d.RemoteName&&
  DateTimeOffset.TryParse(stamp,out var observed)&&DateTimeOffset.TryParse(item.At,out var changed)&&changed>=observed;
 LiveUpdateActivity? DisplayBits612(string host,LiveUpdateActivity? raw,out string note){
  note="";
  if(raw==null||raw.Downloads.Count==0)return raw;
  var pair=HostJobs39(host).FirstOrDefault(x=>IsWsusJob(x.Job)&&CurrentIdentity(x.Target)&&CurrentEndpoint(x.Target));
  if(pair.Target?.State is not {Plan612.Count:>0} state||state.Id!=pair.Job.Id)return raw;
  var left=raw.Downloads.Where(d=>!state.Plan612.Any(x=>Finished612(x,d,raw.CollectedUtc))).ToList();
  if(left.Count==raw.Downloads.Count){
   if(state.Plan612.Any(x=>x.Phase=="Установка"&&x.Transfer.Length==0))
    note="Агент подтвердил установку. Связь с отдельными заданиями BITS не установлена.";
   return raw;
  }
  var completed=state.Plan612.First(x=>raw.Downloads.Any(d=>Finished612(x,d,raw.CollectedUtc)));
  note="Скачивание завершено · подтверждено агентом · "+Display36.Date(completed.At)+" · установка · "+completed.Owner+
   (completed.DownloadOwner!=""?" · скачивание · "+completed.DownloadOwner:"");
  return raw.WithDownloads612(left);
 }
}
public sealed partial class RemoteService {
 static string Supply612(Catalog612? catalog){
  if(catalog==null)return "";
  var json=JsonSerializer.Serialize(catalog);
  if(json.Length>48000)return "";
  return "$catalog612="+PowerShellBridge.Literal(json)+";";
 }
}
