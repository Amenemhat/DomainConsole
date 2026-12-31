using DomainConsole.Shared;
using System.Windows;

namespace DomainConsole;
public partial class MainWindow {
 async void ReleaseWua610_Click(object sender,RoutedEventArgs e)=>await Guard(async()=>{
  var row=Current();CheckTarget234(row);
  var active=HostJobs39(row.Host).Where(p=>IsWsusJob(p.Job)&&p.Target.Status=="Running"&&
    p.Target.State?.Stage.StartsWith("Скачивание ·",StringComparison.Ordinal)==true).ToArray();
  if(active.Length!=1){Notify("Нужен один подтверждённый вызов скачивания WUA. Для выбора операции откройте историю.");return;}
  var (job,target)=active[0];
  var start=target.State!.StageStarted;
  if(string.IsNullOrEmpty(start)||!Guid.TryParse(job.Id,out _))return;
  if(MessageBox.Show(this,row.Name+" · "+job.Id+"\n"+target.State.Stage+
    "\nЗапросить отмену этого вызова WUA? Консоль продолжит наблюдение за BITS. Сохранение загрузки зависит от Windows Update.",
    "Остановить ожидание WUA",MessageBoxButton.YesNo,MessageBoxImage.Warning)!=MessageBoxResult.Yes)return;
  if(!CurrentIdentity(target)||!CurrentEndpoint(target)||target.Status!="Running"||target.State?.StageStarted!=start)return;
  var result=await remote.ReleaseWua610(target,job.Id,start,job.PlanId37);
  PauseForStop238(target.Host,job.Id);
  if(maintenancePlans.TryGetValue(target.Host,out var plan)&&!plan.Done&&plan.JobId==job.Id)FinishPlan44(target.Host);
  Event31(row.Host,"release610",job.Id,"Ожидание WUA","Info",result,scope:job.Id);
  Notify(result);
 });
 bool RecoveryWaiting610(ComputerRow row,string endpoint,Guid id,long bytes,DateTimeOffset at){
  if(!bitsAutoRequests187.TryGetValue(row.Host+"|"+id,out var prior)||prior.Id!=id||prior.Bytes!=bytes||prior.Endpoint!=endpoint)return false;
  if(at-prior.Sent<TimeSpan.FromMinutes(prior.Count==0?2:15))return true;
  if(prior.Count<2)return false;
  if(!prior.Final&&ScheduleRepair610(row,true)!=null){
   bitsAutoRequests187[row.Host+"|"+id]=prior with {Final=true,Sent=at};SaveBits069();
  }
  return true;
 }
 RemoteJob? ScheduleRepair610(ComputerRow row,bool bitsOnly){
  var host=row.Host;
  if(!downloadSettings231.RepairServices610||!AutoInstallAllowed209()||stopping259.ContainsKey(host)||
     ForeignControl37(host)||ManualPreparationPending(host)||scenarios215.GetValueOrDefault(host)?.Paused==true||
     HostJobs39(host).Any(x=>ActiveTarget(x.Target)&&(x.Job.Manual56||x.Job.Recovery610)))return null;
  var t=ConnectionStore.Capture(row.Target);
  if(t.AdDisabled||!CurrentEndpoint(t)||!CurrentIdentity(t))return null;
  t=Store.Clone(t);t.State=null;t.Status="Queued";t.Output="";
  var name=bitsOnly?"Авто · восстановление службы BITS":"Авто · восстановление служб Windows Update";
  var job=new RemoteJob{Name=name,OutputChannel="Commands",Recovery610=true,IndependentControl=true,
   AutoInstall54=false,AutoReboot=false,Targets=new(){t},Steps=new(){new(){Name=name,Kind="ServiceRepair066",TouchesUpdates=true,
    Code=bitsOnly?RestartServicesScript(new[]{"BITS"},false):AutomaticRestartScript217()}}};
  History.Insert(0,job);queue.Enqueue((job,t));Save();
  Event31(host,"repair610",job.Id,name,"Info","Причина подтверждена · приоритетное восстановление",scope:job.Id);
  return job;
 }

 internal static bool Due610(DateTimeOffset now,DateTimeOffset last,bool visible,bool known)=>
  (visible||known)&&(last==default||now-last>=TimeSpan.FromSeconds(visible?30:60));

 bool Visible610(ComputerRow row)=>IsCurrent(row)&&MainTabs.SelectedItem==WsusTab&&BackgroundGroup.IsExpanded&&BackgroundGroup.IsVisible;
 bool Watching610(ComputerRow row){
  if(backgroundUpdates.TryGetValue(row.Host,out var last)&&last.Downloads.Any(d=>ObservedTransfer219(d)||d.State=="Suspended"))return true;
  if(observedBits219.TryGetValue(row.Host,out var saved)&&saved.Scope==ScenarioScope215(row)&&
     (last==null||last.Limitation.Length>0||last.Downloads.Count>0))return true;
  return HostJobs39(row.Host).Any(x=>x.Target.Status=="Running"&&x.Target.State is {} s&&
    (s.WaitPhase207==UpdateWaitPhase.Download||s.Stage.Contains("Скачив",StringComparison.OrdinalIgnoreCase)));
 }
 async Task WatchTransfers610(){
  if(closing||TransportBudget41.Paused||Environment.GetEnvironmentVariable("DOMAINCONSOLE_UI_SMOKE")=="1")return;
  var now=DateTimeOffset.UtcNow;
  var jobs=new List<Task>();
  var active=History.SelectMany(j=>j.Targets).Where(t=>t.Status=="Running"&&t.State is {} state&&
   (state.WaitPhase207==UpdateWaitPhase.Download||state.Stage.Contains("Скачив",StringComparison.OrdinalIgnoreCase)))
   .Select(t=>t.Host).ToHashSet(StringComparer.OrdinalIgnoreCase);
  foreach(var row in Computers.Where(r=>active.Contains(r.Host)||observedBits219.ContainsKey(r.Host)||
     backgroundUpdates.ContainsKey(r.Host)||IsCurrent(r)).OrderByDescending(Visible610).ThenBy(r=>backgroundReads.GetValueOrDefault(r.Host))){
   if(!Limits234.Free("bits",bits234.Count))break;
   var host=row.Host;
   if(row.Target.AdDisabled||LostObservation51(host)||backgroundReading.ContainsKey(host)||bitsPending187.Contains(host)||
      stopping259.ContainsKey(host)||ManualPreparationPending(host)||Returning062(host))continue;
   if(Green613(row.Outcome)&&!active.Contains(host))continue;
   bool visible=Visible610(row);
   if(!visible&&(!AutoInstallAllowed209()||!downloadSettings231.AutomaticRecovery))continue;
   bool known=active.Contains(host)||observedBits219.ContainsKey(host)||
    backgroundUpdates.GetValueOrDefault(host)?.Downloads.Any(ObservedTransfer219)==true;
   if(!known&&(!visible||backgroundUpdates.GetValueOrDefault(host) is {Downloads.Count:0,Limitation.Length:0} empty611&&FreshActivity(empty611)))continue;
   var last=LastActivityRead221(host);
   if(backgroundReads.GetValueOrDefault(host)>last)last=backgroundReads[host];
   if(!Due610(now,last,visible,known))continue;
   var target=ConnectionStore.Capture(row.Target);
   if(!CurrentIdentity(target)||!CurrentEndpoint(target)||!ConnectionStore.CanConnect(target)||!ActivityDue255(host,target))continue;
   if(!bits234.Add(host))continue;
   jobs.Add(ReadTransfer610(row,target,PollingControl43.Token));
  }
  await Task.WhenAll(jobs);
 }
 internal void EarlyActivity611(TargetRecord target,string json){
  if(closing||PollingControl43.Cancelled||!CurrentIdentity(target)||!CurrentEndpoint(target)||
     Computers.FirstOrDefault(x=>x.Host==target.Host) is not {} row)return;
  LiveUpdateActivity? early;
  try{early=System.Text.Json.JsonSerializer.Deserialize<LiveUpdateActivity>(json,Store.Options);}
  catch(System.Text.Json.JsonException){return;}
  if(early==null||!FreshActivity(early)||backgroundUpdates.GetValueOrDefault(target.Host)?.CollectedUtc==early.CollectedUtc)return;
  if(AcceptActivity221(row,target,early)&&IsCurrent(row))UpdateWsusStage();
 }
 async Task ReadTransfer610(ComputerRow row,TargetRecord target,CancellationToken cancel){
  var host=row.Host;
  backgroundReading[host]=target;backgroundReads[host]=DateTimeOffset.UtcNow;
  bool Valid()=>!closing&&!cancel.IsCancellationRequested&&!TransportBudget41.Paused&&CurrentIdentity(target)&&CurrentEndpoint(target);
  try{
   var live=await remote.ObserveActivity255(target,cancel,"BITS · наблюдение");
   if(!Valid())return;
   AcceptActivity221(row,target,live);
   if(IsCurrent(row))UpdateWsusStage();
  }catch(OperationCanceledException) when(!Valid()){}
   catch(Exception ex) when(!App.IsRenderFailure(ex)){if(Valid())ReadFailed34(host,"фоновая активность",ex);}
  finally{backgroundReading.Remove(host);bits234.Remove(host);}
 }
 void BackgroundOpened610(object sender,RoutedEventArgs e){
  if(IsLoaded&&ReferenceEquals(sender,e.OriginalSource))_=Guard(WatchTransfers610);
 }
}

public sealed partial class RemoteService {
 internal async Task<string> ReleaseWua610(TargetRecord target,string id,string start,string plan){
  using var lane=PollingControl43.Manual56("stop195-"+id);
  if(Local(target))RequireLocalAdmin();
  using var deadline=new CancellationTokenSource(Limits234.Seconds("stopTime"));
  var script="$id="+PowerShellBridge.Literal(id)+";$stage="+PowerShellBridge.Literal(start)+
    ";$owner="+PowerShellBridge.Literal(ConsoleId37)+";$plan="+PowerShellBridge.Literal(plan??"")+";\n"+"""
$ErrorActionPreference='Stop'
$root=Join-Path $env:ProgramData 'DomainConsoleCSharp'
$p=Join-Path $root $id
$c=Get-Content (Join-Path $root 'control37.json') -Raw -Encoding UTF8|ConvertFrom-Json
$j=Get-Content (Join-Path $p 'job.json') -Raw -Encoding UTF8|ConvertFrom-Json
$s=Get-Content (Join-Path $p 'status.json') -Raw -Encoding UTF8|ConvertFrom-Json
if($c.OwnerId -ne $owner -or $j.ConsoleId37 -ne $owner -or $id -notin $c.JobIds -or
   $j.Id -ne $id -or $s.Id -ne $id -or [string]$j.PlanId37 -ne $plan -or ($plan -and $c.PlanId -ne $plan) -or
   $s.StageStarted -ne $stage -or $s.Status -ne 'Running' -or $s.Ended -or $s.Stage -notlike 'Скачивание ·*' -or
   $s.AgentVersion060 -notin '1.0.0.7','1.0.0.8','1.0.0.9','1.0.0.10' -or !$s.SupportsWuaCancel){
 throw 'Текущий вызов скачивания не подтверждён для агента 1.0.0.7. Выберите задание в истории.'
}
$flag=Join-Path $p 'release-wua610.txt'
if(!(Test-Path -LiteralPath $flag)){
 $tmp=Join-Path $p ([guid]::NewGuid().ToString()+'.tmp')
 [IO.File]::WriteAllText($tmp,($id+'|'+$stage))
 [IO.File]::Move($tmp,$flag)
}
'Передан запрос отмены текущего вызова WUA. Итог ожидается. Задания BITS не изменялись консолью.'
""";
  return await PowerShellBridge.Execute(Invoke(target,GuardControlScript37(script)),deadline.Token);
 }
 internal async Task<string> CommandBits610(TargetRecord target,object request){
  using var manual=PollingControl43.Manual56("control");
  if(Local(target))RequireLocalAdmin();
  using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(60));
  return await Dispatch611(target,request,timeout.Token);
 }
 internal async Task<string> Dispatch611(TargetRecord target,object request,CancellationToken token){
  if(Local(target))RequireLocalAdmin();
  var payload=System.Text.Json.JsonSerializer.Serialize(request);
  var script=DomainConsole.Shared.Readiness231.SidScript+"\n$input060="+PowerShellBridge.Literal(payload)+"\n"+Compatible069;
  var raw=await PowerShellBridge.Execute(Invoke(target,script),token);
  using var reply=System.Text.Json.JsonDocument.Parse(raw);
  var data=reply.RootElement;
  if(!data.GetProperty("Ok").GetBoolean())throw new RemoteDataException(data.GetProperty("Message").GetString()??"Ошибка SYSTEM");
  return data.GetProperty("Message").GetString()??"";
 }
}
