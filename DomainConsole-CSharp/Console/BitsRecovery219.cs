using System.Globalization;
using System.Text.Json;
using DomainConsole.Shared;

namespace DomainConsole;

public sealed class ObservedBitsRecovery219 {
 public string Id {get;set;}="";
 public string Scope {get;set;}="";
 public int Declined060 {get;set;}
 public DateTimeOffset FirstStall060 {get;set;}
 public bool TrackingOnly231 {get;set;}
 public long Bytes {get;set;}
 public DateTimeOffset VerifyAfter {get;set;}
 public DateTimeOffset Started {get;set;}
 public string RestartJob {get;set;}="";
 public bool SearchQueued {get;set;}
 public bool NeedsAttention {get;set;}
 public string Detail {get;set;}="";
}

public partial class MainWindow {
 const string BitsRecoveryFile219="bits-recovery219.json";
 readonly Dictionary<string,ObservedBitsRecovery219> observedBits219=new(
  Store.Read(BitsRecoveryFile219,new Dictionary<string,ObservedBitsRecovery219>()),StringComparer.OrdinalIgnoreCase);
 readonly Dictionary<string,DateTimeOffset> bitsPolls219=new(StringComparer.OrdinalIgnoreCase);


 static bool ObservedTransfer219(BackgroundDownload download)=>
  download.SystemOwned&&download.State is "Queued" or "Connecting" or "Transferring" or "TransientError";
 internal static bool BitsPolicyBlocked219(BackgroundDownload download)=>
  download.Code.Equals("0x8020003E",StringComparison.OrdinalIgnoreCase);

 static bool OldTransfer231(BackgroundDownload download,DateTimeOffset now)=>
  ObservedTransfer219(download)&&DateTimeOffset.TryParse(download.CreatedUtc,out var created)&&
  now-created>=TimeSpan.FromDays(1);

 // Save just the identity for rediscovery, never carry a stale no-growth timer across a gap.
 void TrackTransfer231(ComputerRow row,LiveUpdateActivity live){
  if(!AutoInstallAllowed209()||live.Limitation.Length!=0||!live.UseWsus||live.Downloads.Count==0||
     !downloadSettings231.AutomaticRecovery)return;
  var transfers=live.Downloads.Where(d=>ObservedTransfer219(d)&&WsusBits187(d,live)).Take(2).ToArray();
  if(transfers.Length!=1)return;
  var d=transfers[0];var scope=ScenarioScope215(row);
  var saved=observedBits219.GetValueOrDefault(row.Host);
  if(saved!=null&&saved.Id==d.Id&&saved.Scope==scope&&
     (saved.TrackingOnly231||saved.Bytes>=d.Received||saved.RestartJob.Length>0&&
      HostJobs39(row.Host).Any(e=>e.Job.Id==saved.RestartJob&&ActiveTarget(e.Target))))return;
  observedBits219[row.Host]=new(){Id=d.Id,Scope=scope,TrackingOnly231=true,Bytes=d.Received,
   Detail="Проверяем движение байтов BITS"};
  Store.Write(BitsRecoveryFile219,observedBits219);
 }

 void ObserveBitsHandoff219(ComputerRow row,LiveUpdateActivity? previous,LiveUpdateActivity live){
  if(!AutoInstallAllowed209()||!downloadSettings231.AutomaticRecovery||
     previous==null||live.Limitation.Length!=0||
     !FreshBitsActivity187(live,DateTimeOffset.UtcNow,out var at)||
     !DateTimeOffset.TryParse(previous.CollectedUtc,out var before)||at<=before||at-before>TimeSpan.FromMinutes(3))return;
  var ended=previous.Downloads.Where(d=>ObservedTransfer219(d)&&WsusBits187(d,previous)&&
   live.Downloads.All(n=>n.Id!=d.Id||n.State=="Transferred")).Take(2).ToArray();
  if(ended.Length!=1)return;
  if(observedBits219.GetValueOrDefault(row.Host) is {} prior&&prior.Id==ended[0].Id&&prior.SearchQueued)return;
  observedBits219[row.Host]=new(){Id=ended[0].Id,Bytes=ended[0].Received,Scope=ScenarioScope215(row),
   Started=at,VerifyAfter=at+Limits234.Minutes("handoff"),Detail="Передача больше не активна · проверяем запуск установки"};
  Store.Write(BitsRecoveryFile219,observedBits219);
 }

 readonly Dictionary<string,string> skipped241=new(StringComparer.OrdinalIgnoreCase);
 bool Eligible241(ComputerRow row){
  var target=ConnectionStore.Capture(row.Target);
  var reason=!CurrentEndpoint(target)||!CurrentIdentity(target)?"Изменилась цель":
   !ConnectionStore.CanConnect(target)?"Проверьте параметры подключения":
   ForeignControl37(row.Host)?"Другая консоль управляет заданием":
   !ActivityDue255(row.Host,target)?"Ожидается обновление данных сборщика":"";
  if(reason.Length==0){skipped241.Remove(row.Host);return true;}
  skipped241[row.Host]=reason;
  bitsPolls219[row.Host]=DateTimeOffset.UtcNow+Limits234.Seconds("retry");
  return false;
 }
 static IEnumerable<ComputerRow> TakeEligible241(IEnumerable<ComputerRow> candidates,Func<ComputerRow,bool> eligible,int slots)=>
  candidates.Where(eligible).Take(Math.Max(0,slots));
 async Task AdvanceObservedBits219(){
  if(!AutoInstallAllowed209()||!downloadSettings231.AutomaticRecovery)return;
  var now=DateTimeOffset.UtcNow;
  var candidates=Computers.Where(candidate=>!Returning062(candidate.Host)&&!BlockReplay062(candidate.Host,"bits")&&!Held259(candidate.Host)&&!AgentActive259(candidate.Host)&&!immediate234.Contains(candidate.Host)&&!bits234.Contains(candidate.Host)&&!steps234.Contains(candidate.Host)&&!reviews234.Contains(candidate.Host)&&!candidate.Target.AdDisabled&&!LostObservation51(candidate.Host)&&
    !ConnectionStore.Disconnected54(candidate.Host)&&!bitsPending187.Contains(candidate.Host)&&
    scenarios215.GetValueOrDefault(candidate.Host)?.Paused!=true&&
    bitsPolls219.GetValueOrDefault(candidate.Host)<=now&&
    (backgroundUpdates.TryGetValue(candidate.Host,out var activity)&&activity.Downloads.Any(ObservedTransfer219)||
     observedBits219.TryGetValue(candidate.Host,out var saved)&&!saved.SearchQueued&&saved.Scope==ScenarioScope215(candidate)))
   .OrderBy(candidate=>bitsPolls219.GetValueOrDefault(candidate.Host))
   .ThenByDescending(candidate=>backgroundUpdates.TryGetValue(candidate.Host,out var activity)&&
    activity.Downloads.Any(d=>OldTransfer231(d,now)))
   ;
  var rows=TakeEligible241(candidates,Eligible241,Limits234.Batch("bits",Computers.Count)-bits234.Count).ToArray();
  await Task.WhenAll(rows.Select(row=>ObserveOne234(row,now)));
 }
 async Task ObserveOne234(ComputerRow row,DateTimeOffset now){
  var target=ConnectionStore.Capture(row.Target);

  if(!CurrentEndpoint(target)||!CurrentIdentity(target)||!ConnectionStore.CanConnect(target)||
     ForeignControl37(row.Host)||!ActivityDue255(row.Host,target))return;
  var token=PollingControl43.Token;
  string scope=ScenarioScope215(row);
  bool Current()=>!immediate234.Contains(row.Host)&&AutoInstallAllowed209()&&downloadSettings231.AutomaticRecovery&&scenarios215.GetValueOrDefault(row.Host)?.Paused!=true&&!token.IsCancellationRequested&&
   CurrentEndpoint(target)&&CurrentIdentity(target)&&ScenarioScope215(row)==scope;
  if(!bits234.Add(row.Host))return;
  bitsPolls219[row.Host]=now+Limits234.Seconds("sample");
  try{
   var live=backgroundUpdates.GetValueOrDefault(row.Host);
   if(live==null||ActivityReadDue221(LastActivityRead221(row.Host),now)){
    live=await remote.ObserveActivity255(target,token,"BITS");
    if(!Current())return;
    AcceptActivity221(row,target,live);
   }
   now=DateTimeOffset.UtcNow;
   if(!Current()||!FreshBitsActivity187(live,now,out var at)||live.Limitation.Length!=0)return;
   await RecoverObservedBits219(row,target,live,scope,at,Current);
  }catch(Exception ex) when(!App.IsRenderFailure(ex)){
   if(Current())ReadFailed34(row.Host,"фоновая активность",ex);
  }finally{
   bits234.Remove(row.Host);
   if(CurrentHost(row.Host))UpdateWsusStage();
  }
 }

 async Task RecoverObservedBits219(ComputerRow row,TargetRecord target,LiveUpdateActivity live,string scope,
  DateTimeOffset at,Func<bool> current){
  var now=DateTimeOffset.UtcNow;
  var saved=observedBits219.GetValueOrDefault(row.Host);
  if(saved?.Scope!=scope)saved=null;
  if(saved!=null&&live.Downloads.Any(d=>d.Id==saved.Id&&d.State=="Suspended")){
   saved.TrackingOnly231=true;saved.Detail="Загрузка приостановлена · проверьте причину паузы";
   bitsPolls219[row.Host]=now+Limits234.Minutes("suspended");return;
  }
  if(saved is {TrackingOnly231:true}&&live.Downloads.All(d=>d.Id!=saved.Id||d.State=="Transferred")){
   saved.TrackingOnly231=false;saved.Started=now;saved.VerifyAfter=now+Limits234.Minutes("handoff");
   saved.Detail="Передача больше не активна · проверяем запуск установки";
   Store.Write(BitsRecoveryFile219,observedBits219);
  }
  if(saved is {SearchQueued:false}&&saved.Started!=default&&now-saved.Started>=ScenarioLimit215){
   saved.SearchQueued=true;saved.Detail="Истёк срок восстановления передачи BITS";
   Store.Write(BitsRecoveryFile219,observedBits219);
   Event31(row.Host,"bits219",saved.Id,"Восстановление передачи BITS завершено по сроку","Warning",saved.Detail);
   return;
  }
  bool installation=!Admission231.Check(Action231.Resume,live,now).Allowed;
  var candidates=live.Downloads.Where(d=>ObservedTransfer219(d)&&WsusBits187(d,live)).Take(2).ToArray();
  if(candidates.Length!=1){
   if(candidates.Length==0&&saved is {SearchQueued:false}&&at>=saved.VerifyAfter&&!installation&&
      live.Downloads.All(d=>d.Id!=saved.Id||d.State=="Transferred")&&!HoldsInstall209(row)){
    ScheduleBitsSearch219(row,saved,now,"Передача завершилась или исчезла · проверяем пакет в Windows Update");
   }
   return;
  }
  var download=candidates[0];
  if(BitsPolicyBlocked219(download)){
   bitsPolls219[row.Host]=now+Limits234.Minutes("suspended");
   return;
  }
  var stallThreshold=TimeSpan.FromMinutes(Math.Clamp(downloadSettings231.NoMovementMinutes,5,180));
  if(!Guid.TryParse(download.Id,out var id)||!bits187.TryGetValue(BitsKey187(row.Host,id),out var sample)||
     sample.Seen!=at||sample.Bytes!=download.Received||sample.Samples<Limits234.Get("samples")||sample.Gap234||at-sample.Changed<stallThreshold||
     installation||!live.InstallerRead221||!DateTimeOffset.TryParse(live.InstallerObservedUtc221,out var observed)||
     now-observed>TimeSpan.FromSeconds(90)||observed>now||
     IdentityConflict58(row.Host)||RebootReason(row).Length!=0)return;
  if(HostJobs39(row.Host).Any(entry=>IsWsusJob(entry.Job)&&ActiveTarget(entry.Target)))return;
  if(saved==null||saved.TrackingOnly231||saved.Id!=download.Id||saved.Bytes<download.Received){
   if(download.State=="Connecting"){
    observedBits219[row.Host]=new(){Id=download.Id,Scope=scope,Bytes=download.Received,VerifyAfter=now,
     Started=now,Detail="Нет соединения BITS · проверяем готовность службы"};
    Store.Write(BitsRecoveryFile219,observedBits219);
    return;
   }
   bool same060=saved!=null&&saved.Id==download.Id&&saved.Bytes==download.Received;
   int declined060=same060?saved!.Declined060:0;
   var first060=same060&&saved!.FirstStall060!=default?saved.FirstStall060:now;
   if(same060&&saved!.VerifyAfter>now)return;
   if(declined060>=Limits234.Get("noProgress060")||now-first060>=ScenarioLimit215){
    if(saved!=null&&!saved.NeedsAttention){
     saved.NeedsAttention=true;saved.Detail="BITS · передача не возобновлена, повтор при изменении состояния";
     Store.Write(BitsRecoveryFile219,observedBits219);
    }
    bitsPolls219[row.Host]=now+Limits234.Minutes("hourly");return;
   }
   if(!bitsPending187.Add(row.Host))return;
   saved=new(){Id=download.Id,Scope=scope,Bytes=download.Received,VerifyAfter=now+Limits234.Minutes("effect"),
    Started=now,FirstStall060=first060,Declined060=declined060,Detail="Запрашиваем продолжение передачи BITS"};
   observedBits219[row.Host]=saved;
   Store.Write(BitsRecoveryFile219,observedBits219);
   try{
    var json=await remote.ResumeBits187(target,download,live,null,"",true,0,observed219:true);
    if(!current())return;
    using var result=JsonDocument.Parse(json);
    saved.Detail=result.RootElement.GetProperty("Message").GetString()??"Ответ BITS не получен";
    if(result.RootElement.GetProperty("Attempt").GetInt32()==0){
     saved.TrackingOnly231=true;saved.Declined060++;
     bitsPolls219[row.Host]=saved.VerifyAfter=RetryAt223(first060,now,first060+ScenarioLimit215,ScenarioSpread223(row.Host));
    }
   }catch(Exception ex) when(!App.IsRenderFailure(ex)){
    if(current()){saved.Detail="Ответ BITS не получен · "+ShortConnectionError(ex.Message);saved.TrackingOnly231=true;saved.Declined060++;
     bitsPolls219[row.Host]=saved.VerifyAfter=RetryAt223(first060,now,first060+ScenarioLimit215,ScenarioSpread223(row.Host));}
   }finally{
    bitsPending187.Remove(row.Host);
    if(current()){
     Store.Write(BitsRecoveryFile219,observedBits219);
     string evidence="Файл "+System.IO.Path.GetFileName(download.LocalName)+" · источник "+live.PolicySource+
      " · без роста с "+ScenarioTime215(sample.Changed)+" · "+download.Code+" "+download.Error;
     if(live.BitsPolicy219.Length>0)evidence+=" · политика BITS "+live.BitsPolicy219;
     Event31(row.Host,"bits219",download.Id+"|"+download.Received,"Авто · продолжение передачи BITS","Info",
      saved.Detail+"\n"+evidence,scope:download.Id);
    }
   }
   return;
  }
  if(saved.SearchQueued||now<saved.VerifyAfter)return;
  if(saved.RestartJob.Length>0){
   var restart=HostJobs39(row.Host).FirstOrDefault(entry=>entry.Job.Id==saved.RestartJob).Target;
   if(restart==null||ActiveTarget(restart))return;
   if(restart.State?.ServiceRecoveryError47 is {Length:>0} failure){
    saved.NeedsAttention=true;saved.SearchQueued=true;saved.Detail=failure;
    Store.Write(BitsRecoveryFile219,observedBits219);
    Event31(row.Host,"bits219",saved.RestartJob,"Не подтверждено восстановление BITS","Warning",failure);
    return;
   }
   if(!HoldsInstall209(row))
    ScheduleBitsSearch219(row,saved,now,restart.Status=="Completed"?"Служба BITS перезапущена · проверяем обновления":
     "Перезапуск BITS не подтверждён · повторяем штатную проверку");
   return;
  }
  if(!current()||HoldsInstall209(row)||live.Jobs.Count!=0||live.Downloads.Count!=1)return;
  if(HostJobs39(row.Host).Any(entry=>entry.Job.Steps.Any(step=>step.Code.Contains("DomainConsole-BitsResume-"+id.ToString("N"),StringComparison.Ordinal))&&
     ActiveTarget(entry.Target)))return;
  var jobTarget=Store.Clone(target);
  jobTarget.Status="Queued";jobTarget.State=null!;jobTarget.Output="";
  var job=new RemoteJob{Name="Авто · перезапуск BITS",OutputChannel="Commands",AutomaticChild31=true,
   ExclusiveMaintenance=true,Targets=new(){jobTarget},Steps=new(){new(){Kind="BitsRestart219",Name="Перезапуск службы BITS",
    TouchesUpdates=true,Code=RestartObservedBitsScript219(id,download)}}};
  saved.RestartJob=job.Id;saved.VerifyAfter=now+Limits234.Minutes("effect");saved.Detail="Без роста после возобновления · перезапускаем BITS";
  History.Insert(0,job);queue.Enqueue((job,jobTarget));Save();
  Store.Write(BitsRecoveryFile219,observedBits219);
  Event31(row.Host,"bits219",job.Id,"Авто · перезапуск BITS","Info",saved.Detail,scope:download.Id);
 }

 void ScheduleBitsSearch219(ComputerRow row,ObservedBitsRecovery219 bits,DateTimeOffset now,string detail){
  if(row.Outcome is "Success" or "WsusHealthy"){
   bits.SearchQueued=true;bits.Detail="Свежий результат подтверждён";
   Store.Write(BitsRecoveryFile219,observedBits219);
   return;
  }
  var run=scenarios215.GetValueOrDefault(row.Host);
  if(run is {Paused:true}||run is {Finished:false,JobId.Length:>0})return;
  if(run==null||run.Finished&&!ScenarioExpired215(run,now)){
   run=new(){Scope=ScenarioScope215(row),Started=now,Next=now,Extended223=true,Kind="Error"};
   scenarios215[row.Host]=run;
  }
  if(run.Finished)return;
  run.Kind="Error";run.Step=0;run.RetrySearch=true;run.ReportOnly217=false;run.Next=now;run.Detail=detail;
  bits.SearchQueued=true;bits.Detail=detail;
  SaveScenarios215();Store.Write(BitsRecoveryFile219,observedBits219);
 }

 string BitsScenarioSummary219(ComputerRow row,DateTimeOffset now){
  if(skipped241.TryGetValue(row.Host,out var waiting)&&bitsPolls219.GetValueOrDefault(row.Host)>now)
   return waiting+" · проверка "+ScenarioTime215(bitsPolls219[row.Host])+" · доступен ручной запрос";
  var live=backgroundUpdates.GetValueOrDefault(row.Host);
  if(live!=null&&FreshBitsActivity187(live,now,out _)&&
     live.Downloads.Any(BitsPolicyBlocked219)){
   var due=bitsPolls219.GetValueOrDefault(row.Host);
   return "Передача отложена политикой BITS"+(due>now?" · следующая проверка "+ScenarioTime215(due):"");
  }
  var bits=observedBits219.GetValueOrDefault(row.Host);
  if(bits==null||bits.Scope!=ScenarioScope215(row))return "";
  if(bits.TrackingOnly231&&live!=null&&FreshBitsActivity187(live,now,out var stamp)&&
     live.Downloads.FirstOrDefault(d=>d.Id==bits.Id) is {} tracked){
   if(tracked.State=="Suspended")return "BITS приостановлен · проверьте причину паузы";
   var ready=Admission231.Check(Action231.Resume,live,now);
   string reason=ready.Allowed?bits.Detail:ready.Reason;
   if(ready.Allowed&&Guid.TryParse(tracked.Id,out var id)&&bits187.TryGetValue(BitsKey187(row.Host,id),out var sample)&&sample.Seen==stamp){
    reason=sample.Speed>0?"Скачивание продолжается":"BITS · без роста "+Age(stamp-sample.Changed);
    if(sample.Samples>=Limits234.Get("samples")&&!sample.Gap234&&stamp-sample.Changed>=TimeSpan.FromMinutes(Math.Clamp(downloadSettings231.NoMovementMinutes,5,180)))
     reason=bits.Detail.StartsWith("Проверяем движение")?"Передача остановилась · проверяем возможность возобновления":bits.Detail;
   }
   var due=bitsPolls219.GetValueOrDefault(row.Host);
   return reason+(due>now?" · проверка "+ScenarioTime215(due):" · ожидается свежий замер");
  }
  if(bits.NeedsAttention)return bits.Detail;
  if(bits.SearchQueued)return "";
  var next=bitsPolls219.GetValueOrDefault(row.Host);
  var check=bits.VerifyAfter>now?bits.VerifyAfter:next;
  return bits.Detail+(check>now?" · проверка "+ScenarioTime215(check):" · ожидается свежий снимок");
 }

 static string RestartObservedBitsScript219(Guid id,BackgroundDownload download){
  var gate=PowerShellBridge.Literal(@"Global\DomainConsole-BitsResume-"+id.ToString("N"));
  return "$ErrorActionPreference='Stop';$mutex=[Threading.Mutex]::new($false,"+gate+");$locked=$false\n"+
   "try{try{$locked=$mutex.WaitOne(0)}catch [Threading.AbandonedMutexException]{$locked=$true}\n"+
   "if(!$locked){throw 'Операция BITS уже выполняется.'}\n"+RestartBitsPreflight187+
   "if($job.Error -and ('{0:X8}' -f [int]$job.Error.ErrorCode) -eq '8020003E'){throw 'Передача отложена политикой BITS.'}\n"+
   "if($job.JobState -eq 'Suspended' -or $job.JobState -ne "+PowerShellBridge.Literal(download.State)+" -or $job.JobId -ne [guid]'"+id.ToString("D")+"' -or [decimal]$job.BytesTransferred -ne "+
   download.Received.ToString(CultureInfo.InvariantCulture)+" -or $files[0].RemoteName -ne "+
   PowerShellBridge.Literal(download.RemoteName)+" -or $files[0].LocalName -ne "+PowerShellBridge.Literal(download.LocalName)+
   "){throw 'Передача BITS изменилась после проверки, перезапуск отложен.'}\n"+
   "$bits=Get-Service -Name BITS -ErrorAction Stop\n"+
   "if($bits.Status -notin 'Stopped','Running' -or $bits.StartType -eq 'Disabled' -or @($bits.DependentServices|Where-Object Status -eq 'Running').Count){throw 'BITS или его зависимости не готовы к перезапуску.'}\n"+
   "$intent=Join-Path $dcServiceRecovery47 'BITS.pending';[IO.File]::WriteAllText($intent,'restart219')\n"+
   RestartServicesScript(new[]{"BITS"},false)+"\nRemove-Item -LiteralPath $intent -ErrorAction Stop\n"+
   "}finally{if($locked){$mutex.ReleaseMutex()};$mutex.Dispose()}";
 }
}
