using DomainConsole.Shared;
namespace DomainConsole;
public sealed partial class WsusRequiredUpdate37 {public string Content062 {get;set;}="";public List<string> Replacements061 {get;set;}=new();public bool? Superseded54 {get;set;}public bool AssignedRevision210 {get;set;}public bool PriorRevision210 {get;set;}public string Publication54 {get;set;}="";public string Id {get;set;}="";public int Revision {get;set;}public string Title {get;set;}="";public string KB {get;set;}="";public string State {get;set;}="";}
public sealed partial class WsusReport {
 [System.Text.Json.Serialization.JsonIgnore] public string Search061 {get;set;}="";
 public string ComputerTargetId209 {get;set;}="";
 public List<WsusRequiredUpdate37> RequiredUpdates {get;set;}=new();public bool RequiredListComplete {get;set;}public string RequiredListError {get;set;}="";
 public int? ClientSearchCount31 {get;set;}public string ClientSearchUtc31 {get;set;}="";
 public int? NeededCount {get;set;}public int ApprovedUnknownCount {get;set;}public int ApprovedDownloadedCount {get;set;}public int ApprovedFailedCount {get;set;}public bool RequiredComplete {get;set;}public string RequiredError {get;set;}="";
 public string ReceivedUtc41 {get;set;}="";
 public string TaskEndedUtc {get;set;}="";
 public List<WsusFailedUpdate> FailedUpdates {get;set;}=new();public string FailureSummary {get;set;}="";public string FailureContext {get;set;}="";public string FailureDetailsError {get;set;}="";public string FullDomainName {get;set;}="";public string LastReportedUtc {get;set;}="";public string LastSyncUtc {get;set;}="";public string LastSyncResult {get;set;}="";
 public int UnknownCount {get;set;}public int NotApplicableCount {get;set;}public int NotInstalledCount {get;set;}public int DownloadedCount {get;set;}public int InstalledCount {get;set;}public int InstalledPendingRebootCount {get;set;}public int FailedCount {get;set;}
 public bool Fresh(string started)=>DateTimeOffset.TryParse(DateTimeOffset.TryParse(TaskEndedUtc,out _)?TaskEndedUtc:started,out var begin)&&DateTimeOffset.TryParse(LastReportedUtc,out var at)&&at>=begin;
 public string Freshness(string started){if(DateTimeOffset.TryParse(TaskEndedUtc,out var ended)&&DateTimeOffset.TryParse(LastReportedUtc,out var reported))return reported<ended?"Серверный отчёт предшествует завершению задания. Связь с результатом проверки оценивается по данным клиента и WSUS.":"Отчёт сервера обновлён после завершения задания. Точная связь с запросом не устанавливается.";return string.IsNullOrWhiteSpace(started)?"Свежесть относительно задания не проверялась.":Fresh(started)?"Свежий отчёт получен сервером после начала задания. Точная связь с запросом не устанавливается.":"Свежий отчёт после начала задания не подтверждён.";}
 public string Severity(string started){
  if(FailedCount>0)return "Error";
  if(LastSyncResult is "Failed" or "FailedWithErrors")return "SyncError";
  if(InstalledPendingRebootCount>0)return "Reboot";
  if(LastSyncResult!="Succeeded")return "Unknown";
  if(!DateTimeOffset.TryParse(LastReportedUtc,out var at)||at.Year<2000)return "Unknown";
  if(ReportPresentation35.Tone(LastReportedUtc,DateTimeOffset.UtcNow,ReportPresentation35.FreshHours)!="Success")return "Stale";
  return NeededCount>0?"Needed":NeededCount==0&&RequiredComplete?"Success":"Unknown";
 }
 public static string SyncLabel(string value)=>value switch {"Succeeded"=>"успешно", "Failed" or "FailedWithErrors"=>"неудача", "Canceled" or "Cancelled"=>"отменено", "NotPerformed"=>"не выполнялось",_=>"неизвестно ("+value+")"};
 public string SyncExplanation=>LastSyncResult is "Failed" or "FailedWithErrors"?"Последний поиск клиента с WSUS завершился неудачей. Это сохранённый результат, не проверка текущей доступности. Код причины в LastSyncResult отсутствует. Выполните новый поиск; при повторении соберите клиентский журнал вокруг времени сбоя.":"";
 public string Format(string server,string started,IReadOnlyList<InstalledUpdate45>? offers=null,string offerCaption="",bool reviewing=false){
  string Date(string value)=>ReportPresentation35.Date(value);
  string countLabel=ReportPresentation35.Tone(LastReportedUtc,DateTimeOffset.UtcNow,ReportPresentation35.FreshHours) switch{
   "Success"=>"К установке: ",
   "Stale"=>"К установке по прежнему отчёту: ",
   _=>"К установке по отчёту без подтверждённой даты: "
  };
  var lines=new List<string>{"## Требуется клиенту",offers!=null?offerCaption:reviewing?"Назначения WSUS и предложения Windows требуют сверки":NeededCount.HasValue?countLabel+(RequiredComplete?"":"≥ ")+NeededCount+(RequiredComplete?" — одобрены по данным WSUS":" — одобрены; подсчёт применимости неполный"):countLabel+"— · количество пока не определено",
   "Последний отчёт клиента: "+Date(LastReportedUtc)+" · "+ReportPresentation35.Age(LastReportedUtc)};
  if(LastSyncUtc.Length>0||LastSyncResult.Length>0)
   lines.Add("Последняя синхронизация с WSUS: "+Date(LastSyncUtc)+(LastSyncResult.Length>0?" · "+SyncLabel(LastSyncResult):""));
  if(DateTimeOffset.TryParse(LastSyncUtc,out var sync)&&DateTimeOffset.TryParse(LastReportedUtc,out var report)&&sync>report)
   lines.Add("После последней синхронизации новый отчёт пока не получен.");
  if(FailedCount>0)lines.Add("Ошибок по отчёту WSUS: "+FailedCount);
  if(InstalledPendingRebootCount>0)lines.Add("Требуют перезагрузки по отчёту WSUS: "+InstalledPendingRebootCount);
  if(offers==null&&!reviewing&&ApprovedDownloadedCount>0)lines.Add("Из них скачано: "+ApprovedDownloadedCount);
  if(offers==null&&!reviewing&&ApprovedFailedCount>0&&ApprovedFailedCount!=FailedCount)
   lines.Add("С неудачей последней попытки: "+ApprovedFailedCount);
  var packageDetails=new List<string>();
  if(Raw611!=null)foreach(var excluded in Raw611.Where(x=>x.Reason611.Length>0))
   packageDetails.Add(excluded.Title+" · "+excluded.Id+" · рев. "+excluded.Revision+" · "+excluded.Content062+" · "+excluded.Reason611);
  packageDetails.AddRange(Removed611);
  if(SignatureNote611.Length>0)packageDetails.Add(SignatureNote611);
  foreach(var item in RequiredUpdates.Where(x=>x.LinkError611.Length>0))packageDetails.Add("Связи замен не прочитаны · "+item.LinkError611);

  if(offers is {Count:>0}){
   lines.Add("## Необходимые обновления · "+offers.Count);
   int number=0;
   foreach(var update in offers){
    lines.Add((++number)+". "+update.Title);
    packageDetails.Add("Пакет "+number+" · UpdateID: "+update.Id+" · ревизия: "+update.Revision);
   }
  }
  var raw612=Raw611!=null&&Raw611.Count!=NeededCount;
  var count612=raw612?Raw611!.Count:NeededCount;
  if(count612>0){
   var updates=(raw612?Raw611!:RequiredUpdates).GroupBy(u=>(u.Id.ToUpperInvariant(),u.Revision)).Select(g=>g.First()).OrderBy(u=>u.Superseded54==false?0:u.Superseded54==true?1:2).ToList();
   if(raw612&&offers==null&&!reviewing&&NeededCount>0){
    lines.Add("## Необходимые обновления · "+NeededCount);
    lines.AddRange(RequiredUpdates.Select((x,i)=>(i+1)+". "+x.Title));
   }
   lines.Add(offers==null&&!reviewing&&!raw612?"## Необходимые обновления · "+NeededCount:"## Исходный отчёт WSUS · "+count612);
   lines.Add("Без отметки о замене "+updates.Count(u=>u.Superseded54==false)+" · есть замена "+updates.Count(u=>u.Superseded54==true)+
    " · нет данных "+(updates.Count(u=>u.Superseded54==null)+Math.Max(0,count612.Value-updates.Count)));
   lines.Add("К установке учитываются только назначения этого ПК. Наличие замены не отменяет одобрение.");
   int number=0;
   foreach(var update in updates){
    string title=update.Title.Length>0?update.Title:"Название не получено";
    string kb=update.KB.Length>0?"KB"+update.KB.Replace("KB","",StringComparison.OrdinalIgnoreCase):"";
    if(kb.Length>0&&!title.Contains(kb,StringComparison.OrdinalIgnoreCase))title=kb+" — "+title;
    string state=update.State switch{"Downloaded"=>"скачано","Failed"=>"ошибка последней попытки","NotInstalled"=>"не установлено",_=>"не проверено"};
    string content=update.Content062 switch{
     "Ready"=>"готово","NotReady"=>"ещё не готово","Failed"=>"ошибка, проверьте файлы на WSUS",
     "Canceled" or "Cancelled"=>"загрузка отменена",null or ""=>"не проверено",_=>update.Content062};
    lines.Add((++number)+". "+title+" · назначено к установке · WSUS · "+content+" · на ПК · "+state+(update.Superseded54 switch{true=>" · есть замена, одобрение сохранено",false=>" · без отметки о замене",_=>" · замена неизвестна"})+
     (update.PriorRevision210?" · одобрена предыдущая ревизия":""));
    if(update.Superseded54==true)packageDetails.Add("Замена для "+title+" · "+
     (update.Replacements061 is {Count:>0}?string.Join(" / ",update.Replacements061):"связанные пакеты не получены"));
    if(update.Id.Length>0)packageDetails.Add("Позиция WSUS "+number+" · UpdateID: "+update.Id+
     (update.Revision>0?" · ревизия: "+update.Revision:"")+
     (update.Publication54.Length>0?" · "+update.Publication54:""));
   }
   if(updates.Count==0)lines.Add("Список обновлений не получен");
   else if(!RequiredListComplete||updates.Count!=count612)lines.Add("Получено названий: "+updates.Count+" из "+count612+" · список неполный");
   if(!RequiredComplete)lines.Add("Применимость части одобренных обновлений пока не определена");
   if(RequiredListError.Length>0)lines.Add("Ограничение списка: "+MainWindow.ConnectionBrief31(RequiredListError));
  }
  if(offers==null&&!reviewing&&ApprovedUnknownCount>0)lines.Add("Одобрены, применимость не определена: "+ApprovedUnknownCount);
  if(offers==null&&RequiredError.Length>0)lines.Add("Подсчёт неполный: "+MainWindow.ConnectionBrief31(RequiredError));
  if(SyncExplanation.Length>0)lines.Add(SyncExplanation);
  lines.Add("## Технические сведения · источник и актуальность");
  lines.Add("Сервер WSUS: "+server);
  if(FullDomainName.Length>0)lines.Add("Клиент: "+FullDomainName);
  if(ReceivedUtc41.Length>0)lines.Add("Консоль прочитала данные WSUS · "+Date(ReceivedUtc41));
  if(Search061.Length>0)lines.Add(Search061);
  if(started.Length>0||TaskEndedUtc.Length>0)lines.Add(Freshness(started));
  if(ClientSearchCount31.HasValue)lines.Add("Последний успешный поиск на клиенте: найдено "+ClientSearchCount31+" · "+Date(ClientSearchUtc31)+". Отдельный источник; одобрения WSUS не подсчитывает.");
  if((offers!=null||reviewing)&&NeededCount.HasValue)lines.Add("По последнему серверному отчёту к установке: "+NeededCount);

  if(FailedCount>0){lines.Add("## Сохранённые неудачи WSUS");foreach(var f in FailedUpdates){var code=f.Events.Where(e=>e.IsError&&e.ErrorCode.HasValue&&e.ErrorCode!=0).OrderByDescending(e=>e.Date).FirstOrDefault();lines.Add("KB "+f.KB+(code==null?" · код причины не получен":" · "+DomainConsole.Shared.ExecutionDiagnosis.Code(unchecked((int)code.ErrorCode!.Value))+" · "+DomainConsole.Shared.ExecutionDiagnosis.Explain(unchecked((int)code.ErrorCode.Value))));}if(FailedUpdates.Count==0)lines.Add("Подробности ошибок не получены.");}
  if(packageDetails.Count>0){
   lines.Add("## Технические подробности · пакеты обновлений");
   lines.AddRange(packageDetails);
  }
  var statistics=new[]{("Установлено",InstalledCount),("Скачано",DownloadedCount),("Не установлено",NotInstalledCount),
   ("Статус неизвестен",UnknownCount),("Неприменимо",NotApplicableCount)};
  var totals=statistics.Where(item=>item.Item2>0).Select(item=>item.Item1+": "+item.Item2).ToList();
  if(FailureDetailsError.Length>0)totals.Add(FailureDetailsError);
  if(FailureSummary.Length>0&&!FailureSummary.Contains("см. в разделе"))totals.Add(FailureSummary);
  if(totals.Count>0){
   lines.Add("## Техническая статистика · все обновления");
   lines.AddRange(totals);
  }
  return string.Join("\n",lines);
 }
}
