using DomainConsole.Shared;
namespace DomainConsole;

public partial class MainWindow {
 // All callers enter on the console dispatcher. Waiting readers own no PowerShell or WinRM permit.
 sealed class Lane062 {
  public bool Busy;
  public int Priority;
  public TaskCompletionSource Pulse=new(TaskCreationOptions.RunContinuationsAsynchronously);
  public void Wake(){var old=Pulse;Pulse=new(TaskCreationOptions.RunContinuationsAsynchronously);old.TrySetResult();}
 }
 readonly Dictionary<string,Lane062> lanes062=new(StringComparer.OrdinalIgnoreCase);
 readonly Dictionary<string,(string Key,TaskCompletionSource<ReportRead201> Result)> batchReads062=new(StringComparer.OrdinalIgnoreCase);

 readonly List<OverviewRun61> runs062=Store.Read("overview-history062.json",new List<OverviewRun61>());
 string ChannelKey062(WsusSettings settings)=>TransportBudget41.Key(ConnectionStore.Capture(new TargetRecord{Host=settings.Host.Trim()}))+"|"+settings.Port+"|"+settings.Ssl;
 string ReportKey062(ComputerRow row){
  var client=ConnectionStore.Capture(row.Target);
  var server=ConnectionStore.Capture(new TargetRecord{Host=activeWsus.Host.Trim()});
  return TransportBudget41.Key(server)+"|"+OverviewServer+"|"+activeWsus.Ssl+"|"+ConnectionStore.WsusName(row.Host)+"|"+client.DirectoryId+"|"+TransportBudget41.Key(client)+"|"+source242;
 }
 async Task<T> ReportChannel062<T>(WsusSettings settings,bool priority,CancellationToken token,Func<Task<T>> read){
  string key=ChannelKey062(settings);
  if(!lanes062.TryGetValue(key,out var lane))lanes062[key]=lane=new();
  var limit=DateTimeOffset.UtcNow+Limits234.Seconds("wsusRead");
  int busy066=0;
  if(priority)lane.Priority++;
  try{
   while(true){
    token.ThrowIfCancellationRequested();
    if(closing||key!=ChannelKey062(activeWsus))throw new OperationCanceledException();
    var left=limit-DateTimeOffset.UtcNow;
    if(left<=TimeSpan.Zero)throw new TimeoutException("Истёк срок ожидания канала WSUS");
    if(lane.Busy||!priority&&lane.Priority>0){
     await lane.Pulse.Task.WaitAsync(left,token);continue;
    }
    lane.Busy=true;
    try{return await read();}
    catch(PollWait42 wait) when(wait.Kind is "Busy" or "ManualBusy" or "NotSent"){}
    finally{lane.Busy=false;lane.Wake();}
    await Task.Delay(TimeSpan.FromMilliseconds(Math.Min(left.TotalMilliseconds,Math.Min(4000,500*(1<<Math.Min(3,busy066++))))),token);
   }
  }finally{if(priority){lane.Priority--;lane.Wake();}}
 }
 static bool Temporary062(string error)=>!System.Text.RegularExpressions.Regex.IsMatch(error,
  @"(?i)0x80070005|access.*denied|отказано в доступе|аутентификац|не найден|не подтверждено имя|идентичност|неоднознач");
 async Task<Dictionary<string,OverviewReply>> Details062(WsusSettings settings,ComputerRow[] rows,WsusServerSnapshot58 snapshot,OverviewRun61 run,CancellationToken token,bool retry){
  var keys=rows.ToDictionary(x=>x.Host,ReportKey062,StringComparer.OrdinalIgnoreCase);
  var map=new Dictionary<string,OverviewReply>(StringComparer.OrdinalIgnoreCase);
  var owned=new Dictionary<string,TaskCompletionSource<ReportRead201>>(StringComparer.OrdinalIgnoreCase);
  try{
   foreach(var row in rows){
    if(reportFlights234.TryGetValue(keys[row.Host],out var one)){await one.Task.WaitAsync(token);continue;}
    var completion=new TaskCompletionSource<ReportRead201>(TaskCreationOptions.RunContinuationsAsynchronously);
    owned[row.Host]=completion;batchReads062[row.Host]=(keys[row.Host],completion);
   }
   await ReportChannel062(settings,false,token,async ()=>{
    if(run!=overviewRun61||retry&&overviewPaused)throw new OperationCanceledException();
    var pending=new List<ComputerRow>();
    foreach(var row in rows){
     if(keys[row.Host]!=ReportKey062(row))continue;
     if(reportCache.TryGetValue(row.Host,out var cache)&&CacheMatches(cache)&&cache.Found&&Complete612(cache.Report)&&cache.LookupError53.Length==0&&
        DateTimeOffset.TryParse(cache.ReceivedUtc,out var at)&&DateTimeOffset.TryParse(run.Started,out var since)&&at>=since&&
        snapshot.Find(ConnectionStore.WsusName(row.Host)).SingleOrDefault()?.Id.Equals(cache.Report.ComputerTargetId209,StringComparison.OrdinalIgnoreCase)==true){
      map[row.Host]=new(){Host=row.Host,Found=true,Report=cache.Report};continue;
     }
     pending.Add(row);
    }
    if(pending.Count==0)return true;
    var groups=pending.GroupBy(x=>snapshot.Find(ConnectionStore.WsusName(x.Host)).Single().Id,StringComparer.OrdinalIgnoreCase).ToList();
    var distinct=groups.Select(g=>g.First()).ToList();
    List<OverviewReply> response;
    try{response=await remote.ReadWsusDetails58(settings,distinct,snapshot,token);}
    catch(PollWait42){throw;}
    catch{run.Batches062++;if(retry)run.Retries062++;throw;}
    run.Batches062++;if(retry)run.Retries062++;
    foreach(var group in groups){
     var reply=response.FirstOrDefault(x=>x.Host.Equals(group.First().Host,StringComparison.OrdinalIgnoreCase));
     if(reply==null)continue;
     foreach(var row in group)if(keys[row.Host]==ReportKey062(row))map[row.Host]=row==group.First()?reply:
      new(){Host=row.Host,Found=reply.Found,Error=reply.Error,Report=reply.Report==null?null:Store.Clone(reply.Report)};
    }
    return true;
   });
   return map;
  }finally{
   foreach(var pair in owned){
    if(batchReads062.TryGetValue(pair.Key,out var item)&&ReferenceEquals(pair.Value,item.Result))batchReads062.Remove(pair.Key);
    bool ok=run==overviewRun61&&!token.IsCancellationRequested&&map.GetValueOrDefault(pair.Key) is {Found:true,Report:not null,Error:""};
    pair.Value.TrySetResult(new(ok,ok?"Отчёт получен в общем обзоре":"Нет результата общего обзора"));
   }
  }
 }
 void Archive062(){
  runs062.RemoveAll(x=>x.Started==overviewRun61.Started||!DateTimeOffset.TryParse(x.Started,out var at)||at<DateTimeOffset.UtcNow.AddDays(-30));
  var copy=Store.Clone(overviewRun61);copy.Lines612.Clear();copy.Unmapped612.Clear();
  if(copy.Error.Length>400)copy.Error=copy.Error[..400];
  runs062.Insert(0,copy);
  if(runs062.Count>24)runs062.RemoveRange(24,runs062.Count-24);
  QueueWrite236("overview-history062.json",runs062);
 }
 string History062()=>"\n\nПоследние обзоры\n"+string.Join("\n",runs062.Select(x=>
  $"{Display36.Date(x.Started)} · {x.Server} · {(x.Ssl062?"HTTPS":"HTTP")} · {x.Phase} · исходно {x.Initial062}, восстановлено {x.Recovered062}, отчётов {x.ReportsRead}/{(x.Snapshot612.Length>0?x.Matched612:x.Total)}, отсутствуют {x.Missing}, ошибок {x.Errors}, отложено {x.Pending062} · пакетов {x.Batches062} по ≤ {x.BatchSize062}, повторных {x.Retries062} · {x.Error}"));
}
