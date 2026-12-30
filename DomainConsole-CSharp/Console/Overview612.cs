using DomainConsole.Shared;
namespace DomainConsole;

// The active run owns one row per endpoint. Retry is a property of that row,
// never a second outcome. Archived runs only need the aggregate counters.
public sealed class ReportLine612 {
 public string Host {get;set;}="";
 public string Id {get;set;}="";
 public string Endpoint {get;set;}="";
 public string Name {get;set;}="";
 public string State {get;set;}="Unsent";
 public string Reason {get;set;}="";
 public string Directory {get;set;}="";
 public DateTimeOffset Due {get;set;}
 public DateTimeOffset Last {get;set;}
 public int Attempts {get;set;}
 public bool Reused {get;set;}
 public bool Summary {get;set;}
 public bool Pending=>Due!=default&&State is "Error" or "Unsent";
 public void Failure(string reason,bool sent,DateTimeOffset now,bool transient=true){
  if(State=="Read")return;
  if(sent){Last=now;Attempts++;State="Error";}
  Reason=reason;
  int quick=Limits234.Get("reportAttempts");
  Due=transient&&quick>0 ? now.AddMinutes(Math.Min(120,Math.Max(1,Limits234.Get("reportRetry"))*
   Math.Pow(2,Math.Clamp(Attempts-quick,0,6)))):default;
 }
}
public sealed partial class OverviewRun61 {
 public List<ReportLine612> Lines612 {get;set;}=new();
 public List<string> Unmapped612 {get;set;}=new();
 public int Registered612 {get;set;}
 public int Matched612 {get;set;}
 public int Newer612 {get;set;}
 public string Snapshot612 {get;set;}="";
 public bool Manual612 {get;set;}
 public bool Stopped612 {get;set;}
 public List<ReportLine612> Due612(bool manual,DateTimeOffset now)=>Lines612.Where(x=>
  (x.State is "Unsent" or "Error")&&(manual||x.Pending&&x.Due<=now)).OrderByDescending(x=>x.State=="Unsent").ToList();
 public void Count612(){
  if(Lines612.Count==0)return;
  Total=Lines612.Count;
  Unsent611=Lines612.Count(x=>x.State=="Unsent");
  Processed=Total-Unsent611;
  ReportsRead=Lines612.Count(x=>x.State=="Read");
  Newer612=Lines612.Count(x=>x.Reused);
  Ambiguous611=Lines612.Count(x=>x.State=="Conflict");
  Missing=Lines612.Count(x=>x.State=="Missing");
  Errors=Lines612.Count(x=>x.State=="Error")+Ambiguous611;
  Pending062=Lines612.Count(x=>x.Pending);
  Error=Lines612.FirstOrDefault(x=>x.State is "Error" or "Conflict" or "Unsent")?.Reason??"";
  if(Ended.Length==0)return;
  if(Stopped612){Phase="Обзор WSUS остановлен";return;}
  if(Errors+Unsent611==0){
   Phase=Recovered062>0?"Обзор WSUS восстановлен":"Обзор WSUS завершён";
   LastFull=Ended;
  }else{Phase="Обзор WSUS завершён частично";LastPartial=Ended;}
 }
 public string Totals612()=>Lines612.Count==0?"":$" / {Matched612} · отсутствуют в WSUS {Missing}";
 public string Details612(){
  if(Lines612.Count==0)return "";
  var due=Lines612.Where(x=>x.Pending).Select(x=>x.Due).DefaultIfEmpty().Min();
  return $"\nСписок консоли {Total} · на WSUS {Registered612} · сопоставлено {Matched612} · только на сервере или без соответствия {Math.Max(0,Registered612-Matched612)}"+
    $"\nПрочитано {ReportsRead-Newer612} · учтено более свежих {Newer612}"+
    (due==default||Stopped612?"":"\nБлижайшее дочитывание · "+Display36.Date(due.ToString("o")))+
    (Unmapped612.Count>0?"\nЗаписи WSUS без однозначной пары\n"+string.Join("\n",Unmapped612):"")+
    string.Concat(Lines612.Where(x=>x.State!="Read").OrderBy(x=>x.State).ThenBy(x=>x.Host).Select(x=>
     "\n"+x.Host+" · "+x.Directory+" · "+(x.Reason.Length>0?x.Reason:"не отправлено")+
     (x.Last==default?"":" · попыток "+x.Attempts+" · "+Display36.Date(x.Last.ToString("o")))+
     (x.Pending&&!Stopped612?" · повтор "+Display36.Date(x.Due.ToString("o")):" · без автоповтора")));
 }
}
public partial class MainWindow {
 static string Endpoint612(ComputerRow row)=>Identity40.EndpointKey(ConnectionStore.Capture(row.Target))+"|"+row.Target.DirectoryId;
 static bool Complete612(WsusReport r)=>r.RequiredError.Length==0&&r.RequiredListError.Length==0&&r.RequiredListComplete&&
    (r.RequiredComplete||r.ApprovedUnknownCount>0);
 static bool Same612(string a,string b)=>Guid.TryParse(a,out var id)&&id!=Guid.Empty&&Guid.TryParse(b,out var other)&&id==other;
 bool Current612(ReportLine612 line,ComputerRow row)=>line.Endpoint==Endpoint612(row)&&!row.IdentityConflict58&&
   (!Guid.TryParse(rebootSnapshots.GetValueOrDefault(row.Host)?.Identity58?.SusClientId,out var proof)||proof==Guid.Empty||Same612(line.Id,proof.ToString()))&&
   ConnectionStore.WsusName(row.Host).Equals(line.Name,StringComparison.OrdinalIgnoreCase);
 void Restore612(){
  var r=overviewRun61;
  if(r.Lines612.Count==0||r.Server!=OverviewServer||r.Ssl062!=activeWsus.Ssl)return;
  overviewPaused=r.Stopped612;manualPass611=r.Manual612;
  if(r.Ended.Length==0){
   r.Ended=DateTimeOffset.UtcNow.ToString("o");
   foreach(var x in r.Lines612.Where(x=>x.State=="Unsent"&&!x.Pending))x.Due=DateTimeOffset.UtcNow;
   r.Initial062=r.Lines612.Count(x=>x.State=="Read");
  }
  r.Count612();
 }
 void Persist612(OverviewRun61 run,bool archive=true){
  if(run!=overviewRun61)return;
  run.Count612();
  QueueWrite236("overview-run61.json",run);
  if(archive)Archive062();
  RenderOverview61();
 }
 bool InBatch612;
 void Receipt612(string host,WsusReport report){
  var run=overviewRun61;
  if(InBatch612||run.Stopped612||run.Server!=OverviewServer||run.Ssl062!=activeWsus.Ssl||!Complete612(report))return;
  var line=run.Lines612.FirstOrDefault(x=>x.State is "Error" or "Unsent"&&x.Host.Equals(host,StringComparison.OrdinalIgnoreCase));
  if(line==null||!Same612(line.Id,report.ComputerTargetId209)||
     Computers.FirstOrDefault(x=>x.Host.Equals(host,StringComparison.OrdinalIgnoreCase)) is not {} row||!Current612(line,row))return;
  Accept612(run,line,true,run.Ended.Length>0,false);
  Persist612(run,run.Ended.Length>0);
 }
 static void Accept612(OverviewRun61 run,ReportLine612 line,bool reused,bool retry,bool sent){
  if(line.State=="Read")return;
  if(sent){line.Attempts++;line.Last=DateTimeOffset.UtcNow;}
  line.State="Read";line.Reason="";line.Due=default;line.Reused=reused;
  if(retry){run.Recovered062++;run.Ended=DateTimeOffset.UtcNow.ToString("o");}
 }
 void Apply612(OverviewRun61 run,ComputerRow row,ReportLine612 line,OverviewReply? reply,bool sent,bool retry){
  if(line.State=="Read")return;
  try{
   if(!Current612(line,row)){line.Failure("Изменилось подключение · требуется новый обзор",sent,DateTimeOffset.UtcNow,false);line.State="Conflict";return;}
   if(reply is not {Found:true,Error:"",Report:{} r})throw new InvalidOperationException(
      reply?.Error.Length>0?reply.Error:"Нет ответа WSUS для клиента");
   if(!Same612(r.ComputerTargetId209,line.Id)){line.State="Conflict";line.Reason="Не совпадает идентификатор WSUS";line.Due=default;return;}
   if(reportCache.TryGetValue(row.Host,out var cache)&&CacheMatches(cache)&&cache.Found&&
      Same612(cache.Report.ComputerTargetId209,line.Id)&&Complete612(cache.Report)&&
      (ReferenceEquals(cache.Report,r)||DateTimeOffset.TryParse(cache.Report.LastReportedUtc,out var at)&&at<=DateTimeOffset.UtcNow.AddMinutes(1)&&
       DateTimeOffset.TryParse(r.LastReportedUtc,out var incoming)&&at>incoming)){
    cache.LookupError53="";cache.LookupMissing53=false;overviewErrors.Remove(row.Host);
    Accept612(run,line,true,retry,sent);return;
   }
   if(!Complete612(r))throw new InvalidOperationException(r.RequiredError.Length>0?r.RequiredError:
       r.RequiredListError.Length>0?r.RequiredListError:"Неполный ответ назначений WSUS");
   InBatch612=true;
   if(ApplyOverviewReply53(row,reply,run.Server,false))Accept612(run,line,false,retry,sent);
   else line.Failure("Не удалось применить ответ WSUS",sent,DateTimeOffset.UtcNow);
  }catch(Exception e){
   line.Failure(e.Message,sent,DateTimeOffset.UtcNow,Temporary062(e.Message));
   overviewErrors[row.Host]=e.Message;
  }finally{InBatch612=false;}
 }
 void Index612(OverviewRun61 run,List<ComputerRow> rows,WsusServerSnapshot58 snapshot){
  run.Registered612=snapshot.Records.Select(x=>x.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count();
  run.Snapshot612=snapshot.CollectedUtc;
  var selected=new Dictionary<string,ReportLine612>(StringComparer.OrdinalIgnoreCase);
  foreach(var row in rows){
   var name=ConnectionStore.WsusName(row.Host);
   var x=new ReportLine612{Host=row.Host,Name=name,Endpoint=Endpoint612(row),
    Directory=row.Target.AdDisabled?"отключён в AD":row.Target.DirectoryId.Length>0?"включён в AD":"AD не подтверждён"};
   run.Lines612.Add(x);
   var hits=snapshot.Find(name);
   var proof=rebootSnapshots.GetValueOrDefault(row.Host)?.Identity58?.SusClientId??"";
   if(name.Length==0){x.State="Conflict";x.Reason="Имя клиента ещё не подтверждено для WSUS";}
   else if(hits.Count==0&&name.Contains('.')){
    var candidates=snapshot.Short612(name);
    if(candidates.Count==1&&Same612(proof,candidates[0].Id)&&!row.IdentityConflict58){
     snapshot.Bind612(name,candidates[0]);hits=snapshot.Find(name);
    }else if(candidates.Count>0){x.State="Conflict";x.Reason="Совпадает короткое имя, идентичность не подтверждена";}
   }
   if(x.State!="Conflict"){
    if(hits.Count==0){x.State="Missing";x.Reason="Запись не найдена в WSUS";}
    else if(hits.Count!=1||row.IdentityConflict58||Guid.TryParse(proof,out var pid)&&pid!=Guid.Empty&&!Same612(proof,hits[0].Id)){
     x.State="Conflict";x.Reason="Неоднозначное соответствие WSUS";
    }else{
     x.Id=hits[0].Id;
     if(!selected.TryAdd(x.Id,x)){
      var first=selected[x.Id];first.State=x.State="Conflict";first.Reason=x.Reason="Несколько ПК с одним ID WSUS";
     }else{x.Summary=hits[0].Summary==null;continue;}
    }
   }
   ApplyOverviewReply53(row,new(){Found=false,Error=x.State=="Missing"?"":x.Reason},run.Server,false);
  }
  var matched=run.Lines612.Where(x=>x.State=="Unsent").Select(x=>x.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
  run.Matched612=matched.Count;
  run.Unmapped612=snapshot.Records.Where(x=>!matched.Contains(x.Id)).Select(x=>x.Name+" · "+x.Id).Order().ToList();
  run.Count612();
 }
}
public partial class MainWindow {
 bool retryingReports234,manualPass611;
 async Task RetryFailedReports234(bool manual=false){
  var run=overviewRun61;
  if(retryingReports234||overviewRunning||run.Server!=OverviewServer||run.Ssl062!=activeWsus.Ssl||
     run.Lines612.Count==0||closing||(!manual&&run.Pending062==0))return;
  var now=DateTimeOffset.UtcNow;
  var due=run.Due612(manual,now);
  if(due.Count==0){if(manual)Notify("Нет непрочитанных отчётов для повтора.");return;}
  using var priority=manual?PollingControl43.Manual56("wsus-overview"):null;
  if(PollingControl43.BackgroundPaused56)return;
  retryingReports234=true;
  using var cancel=CancellationTokenSource.CreateLinkedTokenSource(PollingControl43.Token);
  overviewCancel=cancel;SetOverviewAction33(true);
  try{
   var settings=ReadWsus();
   if(manual){overviewPaused=run.Stopped612=false;manualPass611=run.Manual612=true;}
   if(!SnapshotMatches58||serverSnapshot58.CollectedUtc!=run.Snapshot612){
    run.Error="Для дочитывания требуется актуальный снимок WSUS";nextOverview=DateTimeOffset.UtcNow;
    foreach(var line in due)line.Due=default;
    Notify(run.Error);return;
   }
   await ReadLines612(run,settings,serverSnapshot58,due,true,cancel.Token);
  }catch(OperationCanceledException){}catch(Exception ex){
   foreach(var x in due.Where(x=>x.State!="Read"&&x.State!="Conflict"&&x.Due<=now))
    x.Failure(ex.Message,false,DateTimeOffset.UtcNow,Temporary062(ex.Message));
  }finally{
   retryingReports234=false;overviewCancel=null;SetOverviewAction33(false);
   if(run==overviewRun61){run.Ended=DateTimeOffset.UtcNow.ToString("o");Persist612(run);RefreshOutcomes();}
  }
 }
 async Task ReadLines612(OverviewRun61 run,WsusSettings settings,WsusServerSnapshot58 snapshot,List<ReportLine612> lines,bool retry,CancellationToken token){
  var rows=Computers.ToDictionary(x=>x.Host,StringComparer.OrdinalIgnoreCase);
  foreach(var chunk in lines.Chunk(Math.Max(1,Limits234.Get("batch")))){
   token.ThrowIfCancellationRequested();if(run!=overviewRun61)return;
   var valid=new List<ComputerRow>();
   foreach(var x in chunk){
    if(x.State=="Read")continue;
    if(rows.TryGetValue(x.Host,out var row)&&Current612(x,row)){
     var hits=snapshot.Find(x.Name);
     if(hits.Count==0&&snapshot.Short612(x.Name) is [var alias]&&Same612(alias.Id,x.Id)&&
        Same612(rebootSnapshots.GetValueOrDefault(x.Host)?.Identity58?.SusClientId??"",x.Id)){
      snapshot.Bind612(x.Name,alias);hits=snapshot.Find(x.Name);
     }
     if(hits.Count==1&&Same612(x.Id,hits[0].Id)){valid.Add(row);continue;}
    }
    x.State="Conflict";x.Reason="Изменилась идентичность · нужен новый обзор";x.Due=default;
   }
   if(valid.Count==0)continue;
   var before=run.Batches062;
   var stamp=DateTimeOffset.UtcNow;
   try{
    var replies=await Details062(settings,valid.ToArray(),snapshot,run,token,retry);
    token.ThrowIfCancellationRequested();if(run!=overviewRun61)return;
    foreach(var x in chunk.Where(x=>x.State is "Unsent" or "Error")){
     var reply=replies.GetValueOrDefault(x.Host);
     Apply612(run,rows[x.Host],x,reply,run.Batches062>before&&!ReferenceEquals(reply?.Report,reportCache.GetValueOrDefault(x.Host)?.Report),retry);
    }
   }catch(OperationCanceledException) when(token.IsCancellationRequested||run!=overviewRun61){throw;}
   catch(Exception ex){
    if(run!=overviewRun61)return;
    bool sent=run.Batches062>before;
    foreach(var x in chunk.Where(x=>x.State is "Unsent" or "Error"))
     x.Failure(ex.Message,sent,DateTimeOffset.UtcNow,Temporary062(ex.Message));
    if(!sent){
     foreach(var x in lines.Where(x=>x.State is "Error" or "Unsent"&&x.Due<=stamp&&x.Reason.Length==0||x.Pending&&x.Due<=stamp))
      x.Failure("Канал WSUS занят · отправка отложена",false,DateTimeOffset.UtcNow);
     break;
    }
   }
   Persist612(run,false);
   await PersistReportCacheAsync58();if(run!=overviewRun61)return;
   RefreshOutcomes();if(ComputerGrid.SelectedItem is ComputerRow focused&&valid.Contains(focused))ShowCurrent();
  }
 }
 async Task RunOverview(bool manual45=false){
  using var manual58=manual45?PollingControl43.Manual56("wsus-overview"):null;
  if(PollingControl43.BackgroundPaused56||overviewRunning||retryingReports234||closing)return;
  WsusSettings settings;try{settings=ReadWsus();}catch(Exception ex){Notify(ex.Message);return;}
  var server=OverviewServer;var ssl=activeWsus.Ssl;var ticket=source242;
  var rows=OrderForOverview(Computers,workHosts,recentHosts);
  manualPass611=manual45;overviewRunning=true;
  using var cancellation=CancellationTokenSource.CreateLinkedTokenSource(PollingControl43.Token);
  overviewCancel=cancellation;SetOverviewAction33(true);
  bool Current()=>ticket==source242&&!closing&&!cancellation.IsCancellationRequested&&server==OverviewServer&&ssl==activeWsus.Ssl;
  var run=overviewRun61=new(){Server=server,Ssl062=ssl,Manual612=manual45,BatchSize062=Math.Max(1,Limits234.Get("batch")),
   Started=DateTimeOffset.UtcNow.ToString("o"),Total=rows.Count,ReportsRead=0,
   LastPartial=overviewRun61.Server==server?overviewRun61.LastPartial:"",LastFull=overviewRun61.Server==server?overviewRun61.LastFull:""};
  try{
   run.Phase="WSUS: чтение записей и сводок…";RenderOverview61();
   var snapshot=await ReportChannel062(settings,false,cancellation.Token,()=>remote.ReadWsusSnapshot58(settings,cancellation.Token));
   if(!Current())throw new OperationCanceledException();
   serverSnapshot58=snapshot;await Task.Run(()=>Store.Write("wsus-server-snapshot58.json",snapshot));
   if(!Current())throw new OperationCanceledException();
   await CheckRegistrationsInSnapshot157(snapshot,cancellation.Token);
   if(!Current())throw new OperationCanceledException();
   Index612(run,rows,snapshot);
   run.Phase="WSUS: уточнение одобрений";Persist612(run,false);
   await PersistReportCacheAsync58();if(!Current())throw new OperationCanceledException();
   await ReadLines612(run,settings,snapshot,run.Lines612.Where(x=>x.State=="Unsent").ToList(),false,cancellation.Token);
   overviewPending45.Clear();overviewAttempts45.Clear();overviewDue45.Clear();
  }catch(OperationCanceledException){run.Stopped612=overviewPaused;run.Phase="Обзор WSUS остановлен";}
  catch(Exception ex){
   run.Phase="Обзор WSUS завершён частично";run.Error=ex.Message;run.Errors=rows.Count;
   foreach(var x in run.Lines612.Where(x=>x.State=="Unsent"))x.Failure(ex.Message,false,DateTimeOffset.UtcNow);
   if(Current()){serverSnapshot58.LastError=ex.Message;serverSnapshot58.ErrorUtc=DateTimeOffset.UtcNow.ToString("o");}
  }finally{
   overviewRunning=false;overviewCancel=null;SetOverviewAction33(false);
   if(ticket==source242&&run==overviewRun61){
    nextOverview=DateTimeOffset.UtcNow.AddHours(overviewSettings.Hours);
    if(run.Lines612.Count==0&&run.Errors>0&&Temporary062(run.Error))nextOverview=DateTimeOffset.UtcNow+Limits234.Minutes("reportRetry");
    if(!run.Stopped612)foreach(var x in run.Lines612.Where(x=>x.State=="Unsent"&&x.Reason.Length==0))x.Due=DateTimeOffset.UtcNow+Limits234.Minutes("reportRetry");
    Store.Write("overview-next43.json",nextOverview);
    run.Ended=DateTimeOffset.UtcNow.ToString("o");run.Count612();run.Initial062=run.ReportsRead??0;
    Persist612(run);
    if(!closing){RefreshOutcomes();if(ComputerGrid.SelectedItem is ComputerRow)ShowCurrent();}
   }
  }
 }
}
