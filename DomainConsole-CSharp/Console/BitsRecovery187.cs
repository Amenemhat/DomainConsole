using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using DomainConsole.Shared;

namespace DomainConsole;

public sealed partial class RemoteService {
 public static string BitsResumeScript187(string input)=>DomainConsole.Shared.Readiness231.SidScript+Readiness231.ServicingScript+Resource42("bits-resume187.ps1")
  .Replace("@@REQUEST@@",PowerShellBridge.Literal(input));

 public static string BitsSystemScript187(string input)=>BoundedSystemTask59(BitsResumeScript187(input),"BitsControl187");

 public static string BitsActivitySystemScript187()=>BoundedSystemTask59(LiveUpdateScript,"BitsControl187");

 public async Task<LiveUpdateActivity> ReadBitsActivity187(TargetRecord target){
  using var lane=PollingControl43.Manual56("control");
  using var timeout=new CancellationTokenSource(Limits234.Seconds("bitsRead"));
  if(Local(target))RequireLocalAdmin();
  using var read=PollingControl43.Read();
  var json=await SnapshotPart42(target,"Activity",timeout.Token,fresh259:true);
  return ParseData34<LiveUpdateActivity>(json,"проверка BITS и установщика Windows Update");
 }

 public async Task<string> ResumeBits187(TargetRecord target,BackgroundDownload download,LiveUpdateActivity live,
  ManagedBitsTransfer? proof,string operation,bool automatic,int manualJobAgeMinutes,bool observed219=false,bool head067=false,bool foreground611=false,bool lower611=false) {
  using var lane=PollingControl43.Manual56("control");
  using var read=automatic?PollingControl43.Read():null;
  using var timeout=new CancellationTokenSource(Limits234.Seconds("bitsRead"));
  if(Local(target))RequireLocalAdmin();
  var input=JsonSerializer.Serialize(new {
   download.Id,download.State,download.Received,download.Total,download.RemoteName,download.LocalName,
   download.ModifiedUtc,live.PolicySource,Automatic=automatic,Network611=automatic&&download.State=="TransientError"&&download.Code=="0x80200010",Proof=proof,Operation=operation,ManualJobAgeMinutes=manualJobAgeMinutes,
   Foreground611=foreground611,LowerDuplicate611=lower611,Observed219=observed219,Head067=head067
  });
  var script=Readiness231.SidScript+"\n$input060="+PowerShellBridge.Literal(input)+"\n"+Compatible069;
  return await PowerShellBridge.Execute(Invoke(target,script),timeout.Token);
 }
 // The control verb does not require replacing a running maintenance task.
 // Resolve its registered action under the same lease used by installation.
 internal const string Compatible069="""
$ErrorActionPreference='Stop'
$sent069=$false
$guard069=$null
try{
 $root=Join-Path $env:ProgramData 'DomainConsoleCSharp'
 $lock069=Join-Path $root 'maintenance47.lock'
 foreach($file069 in @($root,(Join-Path $root 'Agent'),$lock069)){
  if((Test-Path -LiteralPath $file069) -and ((Get-Item -LiteralPath $file069 -Force).Attributes -band [IO.FileAttributes]::ReparsePoint)){throw 'Ссылка вместо каталога агента'}
 }
 $guard069=[IO.File]::Open($lock069,'OpenOrCreate','ReadWrite','None')
 if(Test-Path -LiteralPath (Join-Path $root 'agent-disabled063.flag')){throw 'Агент отключён'}
 $task069=Get-ScheduledTask -TaskPath '\' -TaskName 'DomainConsoleCSharp-Maintenance' -ErrorAction Stop
 $actions069=@($task069.Actions)
 if($task069.State -notin 'Ready','Running' -or $task069.Settings.MultipleInstances -ne 'Parallel' -or
   !(Test-DcSystem061 $task069.Principal.UserId) -or $actions069.Count -ne 1 -or $actions069[0].Arguments -ne 'run "$(Arg0)"'){throw 'Совместимый диспетчер SYSTEM не подтверждён'}
 $exe069=[IO.Path]::GetFullPath($actions069[0].Execute)
 $dir069=Split-Path $exe069
 $sha069=Split-Path $dir069 -Leaf
 if($sha069 -notmatch '^[a-f0-9]{64}$' -or (Split-Path $dir069) -ne (Join-Path $root 'Agent') -or
   (Split-Path $exe069 -Leaf) -ne 'DomainConsole.Agent.exe'){throw 'Неизвестный путь агента'}
 foreach($piece069 in @($dir069,$exe069)){
  if((Get-Item -LiteralPath $piece069 -Force).Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Недопустимый путь агента'}
 }
 if((Get-FileHash -LiteralPath $exe069 -Algorithm SHA256).Hash -ne $sha069){throw 'Контрольная сумма агента не совпадает'}
 $ver069=[version](Get-Item -LiteralPath $exe069).VersionInfo.FileVersion
 $arg069=$input060|ConvertFrom-Json
 if($ver069 -lt [version]'1.0.0.4' -or $ver069 -gt [version]'1.0.0.10'){throw 'Версия не подтверждает поддержку управления BITS. Замена отложена до освобождения агента'}
 if($arg069.Verb611 -and $ver069 -lt [version]'1.0.0.8'){throw 'Требуется агент SYSTEM 1.0.0.8 для этой команды. Действующее задание сохранено.'}
 if($arg069.Automatic){
  $op069=([guid]$arg069.Operation).ToString('D')
  if(Test-Path -LiteralPath (Join-Path $root ($op069+'\stop-now.flag'))){throw 'Задание остановлено'}
 }
 if(($ver069 -eq [version]'1.0.0.4' -or ($arg069.Automatic -and !$arg069.ModifiedUtc)) -and !$arg069.Head067){
  $all069=@(Get-BitsTransfer -AllUsers -ErrorAction Stop)
  $one069=@($all069|Where-Object JobId -eq ([guid]$arg069.Id))
  foreach($other069 in $all069){
   if($other069.JobId -eq ([guid]$arg069.Id)){continue}
   foreach($part069 in $other069.FileList){
    if($part069.LocalName -eq $arg069.LocalName -or $part069.RemoteName -eq $arg069.RemoteName){
     throw 'Несколько передач одного файла. Состав загрузок сохранён'
    }
   }
  }
  if($one069.Count -ne 1 -or $one069[0].JobState -ne $arg069.State -or
    $one069[0].BytesTransferred -ne $arg069.Received -or $one069[0].BytesTotal -ne $arg069.Total -or
    ($arg069.ModifiedUtc -and $one069[0].ModificationTime.ToUniversalTime() -ne ([datetime]$arg069.ModifiedUtc).ToUniversalTime())){throw 'Состав или прогресс загрузки изменился'}
  if(!$arg069.ModifiedUtc){$arg069.ModifiedUtc=$one069[0].ModificationTime.ToUniversalTime().ToString('o');$input060=$arg069|ConvertTo-Json -Compress -Depth 10}
 }
"""+"\n"+BitsDispatch060+"\n"+"""
}catch{
 if(!$sent069){throw ('DC_BITS_NOT_SENT069|'+$_.Exception.Message)}
 throw
}finally{if($guard069){$guard069.Dispose()}}
""";
 internal const string BitsDispatch060="""
$path=Join-Path $root 'BitsControl187'
if(!(Test-Path -LiteralPath $path)){New-Item $path -ItemType Directory -ErrorAction Stop|Out-Null}
if((Get-Item -LiteralPath $path -Force).Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Недопустимый путь BITS'}
$key=[guid]::NewGuid().ToString('N')
$request=Join-Path $path ($key+'.request')
$reply=Join-Path $path ($key+'.reply')
$gate=[IO.File]::Open((Join-Path $path 'admission.lock'),'OpenOrCreate','ReadWrite','None')
try{
 [IO.File]::WriteAllText($request,$input060)
 $scheduler=New-Object -ComObject Schedule.Service
 $scheduler.Connect()
 $instance069=$scheduler.GetFolder('\').GetTask('DomainConsoleCSharp-Maintenance')
 if($exe069 -and $instance069.Definition.Actions.Item(1).Path -ne $exe069){throw 'Регистрация изменилась'}
 $sent069=$true
 $worker=$instance069.Run('bits060-'+$key)
 $gate.Dispose()
 if($guard069){$guard069.Dispose();$guard069=$null}
 $clock=[Diagnostics.Stopwatch]::StartNew()
 do{
  if([IO.File]::Exists($reply)){[IO.File]::ReadAllText($reply);return}
  if([IO.File]::Exists($reply+'.error')){throw [IO.File]::ReadAllText($reply+'.error')}
  Start-Sleep -Milliseconds 250
 }while($clock.Elapsed.TotalSeconds -lt 42)
 throw 'Нет результата BITS за отведённое время. Следующий запуск автоматически не создаётся.'
}finally{
 $gate.Dispose()
 foreach($item in @($request,$reply,($reply+'.error'),($reply+'.tmp'))){try{[IO.File]::Delete($item)}catch{}}
}
""";
}

public partial class MainWindow {
 sealed record BitsSample187(string Endpoint,string State,string Url,string File,long Bytes,DateTimeOffset Seen,DateTimeOffset Changed,int Samples,double Speed,bool Gap234=false,long PreviousBytes066=-1,DateTimeOffset PreviousAt066=default);
 sealed record BitsReceipt187(string Id,string Endpoint,long Bytes,string Text,bool Accepted);
 sealed record BitsAutoRequest187(Guid Id,string Endpoint,long Bytes,int Count,DateTimeOffset Sent,bool Final=false);
 readonly Dictionary<(string Host,Guid Id),BitsSample187> bits187=new();
 readonly Dictionary<(string Host,Guid Id),string> events611=new();
 readonly Dictionary<string,BitsReceipt187> bitsReceipts187=new(StringComparer.OrdinalIgnoreCase);
 const string Requests069="bits-checkpoint069.json";
 readonly Dictionary<string,BitsAutoRequest187> bitsAutoRequests187=new(Store.Read(Requests069,new Dictionary<string,BitsAutoRequest187>())
  .Where(p=>p.Value!=null&&p.Value.Sent>DateTimeOffset.UtcNow.AddDays(-7)),StringComparer.OrdinalIgnoreCase);
 void SaveBits069()=>QueueWrite236(Requests069,new Dictionary<string,BitsAutoRequest187>(bitsAutoRequests187));
 readonly Dictionary<string,(Guid Id,BitsSample187 Sample)> bitsJobSamples187=new(StringComparer.OrdinalIgnoreCase);
 readonly HashSet<string> bitsPending187=new(StringComparer.OrdinalIgnoreCase);

 static (string,Guid) BitsKey187(string host,Guid id)=>(host.ToUpperInvariant(),id);
 void ForgetBits(string host){
  foreach(var key in bits187.Keys.Where(k=>k.Host==host.ToUpperInvariant()).ToArray())bits187.Remove(key);
 }
 void ResetJobBits187(string host)=>bitsJobSamples187.Remove(host);
 void RememberBits(string host,TargetRecord endpoint,LiveUpdateActivity live,DateTimeOffset? received=null){
  var now=received??DateTimeOffset.UtcNow;
  var identity=Identity40.EndpointKey(endpoint);
  if(!DateTimeOffset.TryParse(live.CollectedUtc,out var at)||at>now||now-at>=TimeSpan.FromSeconds(90)||live.Limitation.Length!=0){
   return;
  }
  var present=new HashSet<Guid>();
  foreach(var download in live.Downloads){
   if(!Guid.TryParse(download.Id,out var id)||!present.Add(id))continue;
   var key=BitsKey187(host,id);
   var old=bits187.GetValueOrDefault(key);
   if(old!=null&&old.Endpoint==identity&&at<=old.Seen)continue;
   bool follows=old!=null&&old.Endpoint==identity&&old.Url==download.RemoteName
    &&old.File==download.LocalName&&old.State!="Suspended"&&download.State!="Suspended"&&download.Received>=old.Bytes;
   var changed=follows&&download.Received==old!.Bytes?old.Changed:at;
   var speed=follows?(download.Received-old!.Bytes)/Math.Max(1,(at-old.Seen).TotalSeconds):0;
   bool gap=follows&&at-old!.Seen>Limits234.Seconds("gap");
   if(gap){changed=at;follows=false;speed=0;}
   bool stall611=follows&&old!.Samples+1>=Limits234.Get("samples")&&at-changed>=TimeSpan.FromMinutes(Math.Clamp(downloadSettings231.NoMovementMinutes,5,180));
   string stage611=download.State switch{
    "Error" or "TransientError"=>"Ошибка BITS · "+download.Code,
    "Transferred"=>"Передача BITS завершена",
    "Suspended"=>"Передача приостановлена",
    _ when stall611=>"BITS · подтверждён простой",
    _ when !follows||gap=>"Начато наблюдение BITS",
    _ when download.Received>old!.Bytes=>"Рост",
    _=>events611.GetValueOrDefault(key,"Ожидание")
   };
   var previous611=events611.GetValueOrDefault(key);
   if(stage611!=previous611&&stage611!="Рост")
    Event31(host,"change611",download.Id+"|"+live.CollectedUtc,stage611,download.State is "Error" or "TransientError"?"Warning":"Info",
     download.Id+" · "+Display36.Date(live.CollectedUtc)+" · "+download.Received+" байт · "+download.Error+" "+download.Context611,scope:download.Id);
   events611[key]=stage611;
   if(old!=null&&old.Endpoint==identity&&old.File==download.LocalName&&old.Url==download.RemoteName&&download.Received>old.Bytes&&
      (previous611!="Рост"||bitsReceipts187.GetValueOrDefault(host) is {Accepted:true} requested611&&requested611.Id==download.Id)){
    bool requested=bitsReceipts187.TryGetValue(host,out var receipt610)&&receipt610.Id==download.Id&&receipt610.Accepted;
    Event31(host,"growth610",download.Id+"|"+download.Received,"Подтверждён рост байтов BITS","Info",
      download.Id+" · +"+(download.Received-old.Bytes).ToString("N0")+" байт · замеры "+old.Seen.ToLocalTime().ToString("HH:mm:ss")+"–"+at.ToLocalTime().ToString("HH:mm:ss")+" · "+(requested?"после запроса продолжения":"инициатор не установлен"),scope:download.Id);
   }
   if(gap)bitsPolls219[host]=now+TimeSpan.FromSeconds(Math.Min(Limits234.Get("sample"),Limits234.Get("gap")));
   bits187[key]=new(identity,download.State,download.RemoteName,download.LocalName,download.Received,at,changed,follows&&download.Received==old!.Bytes?old.Samples+1:1,speed,gap,follows&&!gap?old!.Bytes:-1,follows&&!gap?old!.Seen:default);
  }
  foreach(var key in bits187.Keys.Where(k=>k.Host==host.ToUpperInvariant()&&!present.Contains(k.Id)).ToArray()){bits187.Remove(key);events611.Remove(key);}
  if(!bitsReceipts187.TryGetValue(host,out var receipt)||receipt.Endpoint!=identity)return;
  if(!receipt.Accepted){
   if(!bitsPending187.Contains(host)&&!live.Downloads.Any(d=>d.Id==receipt.Id&&d.Received<=receipt.Bytes))bitsReceipts187.Remove(host);
   return;
  }
  var same=live.Downloads.FirstOrDefault(d=>d.Id.Equals(receipt.Id,StringComparison.OrdinalIgnoreCase));
  if(same!=null&&same.Received>receipt.Bytes)
   bitsReceipts187[host]=receipt with {Text="Передача продолжилась · получено "+(same.Received-receipt.Bytes).ToString("N0")+" новых байт.",Accepted=false};
  else if(same==null)
   bitsReceipts187[host]=receipt with {Text=receipt.Text+" Задание больше не видно в BITS. Результат обновления уточняется в Windows Update.",Accepted=false};
 }

 internal static bool Leader611(BackgroundDownload d,LiveUpdateActivity live){
  if(!WsusBits187(d,live,true))return false;
  string[] levels={"Low","Normal","High","Foreground"};
  var matches=live.Downloads.Where(x=>x.LocalName.Equals(d.LocalName,StringComparison.OrdinalIgnoreCase)&&
    Uri.TryCreate(x.RemoteName,UriKind.Absolute,out var uri)&&uri.Equals(new Uri(d.RemoteName))).ToArray();
  return matches.Count(x=>x.Id==d.Id)==1&&matches.Where(x=>x.Id!=d.Id).All(x=>
    WsusBits187(x,live,true)&&x.Total==d.Total&&d.Total>0&&x.State=="Queued"&&x.Received<d.Received&&
    levels.Contains(x.Priority)&&Array.IndexOf(levels,x.Priority)<=Array.IndexOf(levels,d.Priority));
 }
 static bool WsusBits187(BackgroundDownload download,LiveUpdateActivity live,bool explicitGuid=false)=>
  live.UseWsus&&download.SystemOwned&&download.Files==1&&download.LocalName.Length>0&&download.Received>=0
  &&(download.Total>download.Received||download.Total==null&&download.State=="TransientError")&&Uri.TryCreate(download.RemoteName,UriKind.Absolute,out var file)
  &&Uri.TryCreate(live.PolicySource,UriKind.Absolute,out var wsus)
  &&file.Scheme is "http" or "https"&&file.Scheme==wsus.Scheme&&file.Host.Equals(wsus.Host,StringComparison.OrdinalIgnoreCase)
  &&file.UserInfo.Length==0&&file.Query.Length==0&&file.Fragment.Length==0&&file.Port==wsus.Port&&file.AbsolutePath.StartsWith("/Content/",StringComparison.OrdinalIgnoreCase)
  &&(explicitGuid||live.Downloads.Count(d=>Uri.TryCreate(d.RemoteName,UriKind.Absolute,out var u)&&u.Equals(file)
     &&d.LocalName.Equals(download.LocalName,StringComparison.OrdinalIgnoreCase))==1);

 static bool FreshBitsActivity187(LiveUpdateActivity live,DateTimeOffset now,out DateTimeOffset at)=>
  DateTimeOffset.TryParse(live.CollectedUtc,out at)&&at<=now&&now-at<TimeSpan.FromSeconds(90);

 // BITS updates ModificationTime on byte transfer, state changes and edits to the job.
 static DateTimeOffset? BitsModification187(BackgroundDownload download,DateTimeOffset collected)=>
  DateTimeOffset.TryParse(download.CreatedUtc,out var created)&&created>DateTimeOffset.MinValue&&
  DateTimeOffset.TryParse(download.ModifiedUtc,out var changed)&&changed>=created&&changed<=collected?changed:null;

 static bool QueuedByBitsClock187(BackgroundDownload download,DateTimeOffset collected,int minutes)=>
  download.State=="Queued"&&BitsModification187(download,collected) is DateTimeOffset modified&&
  collected-modified>=TimeSpan.FromMinutes(minutes);

 bool HasBitsActivity187(TargetRecord endpoint,LiveUpdateActivity live,DateTimeOffset now)=>
  live.Limitation.Length==0&&FreshBitsActivity187(live,now,out var at)&&
  live.Downloads.Any(d=>Guid.TryParse(d.Id,out var id)&&bits187.TryGetValue(BitsKey187(endpoint.Host,id),out var sample)
    &&sample.Endpoint==Identity40.EndpointKey(endpoint)&&sample.Seen==at);

 string BitsResumeBlock187(TargetRecord endpoint,BackgroundDownload download,LiveUpdateActivity live,int minutes,DateTimeOffset now,bool manual=false,bool validateOnClient=false){
  if(live.Limitation.Length>0)return "Не удалось проверить BITS и установщик Windows Update. "+live.Limitation.Trim(' ',';');
  if(!FreshBitsActivity187(live,now,out var at)){
   if(manual&&validateOnClient&&at!=default&&at<=now&&WsusBits187(download,live,true)&&!BitsPolicyBlocked219(download))return "";
   return "Нет достоверного времени снимка BITS. Передача сохранена.";
  }
  var admission=Admission231.Check(Action231.Resume,live,now);
  if(!admission.Allowed)return admission.Reason;
  if(!(manual?WsusBits187(download,live,true):Leader611(download,live))||!Guid.TryParse(download.Id,out var id)||id==Guid.Empty)
   return "Принадлежность передачи Windows Update и источнику WSUS не подтверждена либо найден дубль.";
  if(BitsPolicyBlocked219(download))return "Передача отложена политикой BITS.";
  if(manual&&download.State=="Transferring")return "";
  if(download.State=="Suspended")return "";
  if(download.State!="Queued"&&!(manual&&download.State=="TransientError"))return "Состояние передачи изменилось · BITS "+download.State+".";
  if(manual)return "";
  var sample=bits187.GetValueOrDefault(BitsKey187(endpoint.Host,id));
  if(sample==null||sample.Endpoint!=Identity40.EndpointKey(endpoint)||sample.Seen!=at||sample.Bytes!=download.Received)
   return "Для передачи в очереди пока нет последовательных замеров по тому же GUID.";
  if(!sample.Gap234&&sample.Samples>=Limits234.Get("samples")&&at-sample.Changed>=TimeSpan.FromMinutes(minutes))return "";
  return "BITS в очереди · без роста байтов подтверждено "+Age(at-sample.Changed)+" из "+minutes+
   " мин. Передача сохранена. Замеры продолжатся в обычном опросе.";
 }
 bool CanResumeBits187(TargetRecord endpoint,BackgroundDownload download,LiveUpdateActivity live,int minutes,DateTimeOffset now,bool manual=false)=>
  BitsResumeBlock187(endpoint,download,live,minutes,now,manual).Length==0;

 async Task MaybeRecoverJobDownload187(ComputerRow row,TargetRecord endpoint){
  if(closing||TransportBudget41.Paused||!AutoServiceEnabled||!ConnectionFresh(row.Host))return;
  if(
     !CurrentEndpoint(endpoint)||!CurrentIdentity(endpoint)){ResetJobBits187(row.Host);return;}
  var settings=downloadSettings231;
  if(!settings.AutomaticRecovery||scenarios215.GetValueOrDefault(row.Host)?.Paused==true){ResetJobBits187(row.Host);return;}
  var proof=row.Target.State?.ManagedBits187;
  var now=DateTimeOffset.UtcNow;
  if(row.Target.State?.LocalRecovery068==true||row.Target.Status!="Running"||row.Target.State?.ManagedSource54!=true||proof==null||proof.State is not ("Queued" or "Transferring" or "TransientError")||
     !Guid.TryParse(proof.Id,out var id)||!Guid.TryParse(proof.UpdateId,out _)||proof.Revision<1
     ||!DateTimeOffset.TryParse(proof.ObservedUtc,out var at)||at>now||now-at>=TimeSpan.FromSeconds(90)){
   return;
  }
  var download=new BackgroundDownload{Id=proof.Id,Code=proof.Error611??"",State=proof.State,Received=proof.Bytes,Total=proof.Total,
   RemoteName=proof.Url,LocalName=proof.LocalName,ModifiedUtc=proof.ModifiedUtc,SystemOwned=proof.SystemOwned,Files=1};
  var live=new LiveUpdateActivity{UseWsus=true,PolicySource=proof.PolicySource,CollectedUtc=proof.ObservedUtc,Downloads=new(){download}};
  if(!WsusBits187(download,live)||ManualPreparationPending(row.Host)||ForeignControl37(row.Host)||stopping259.ContainsKey(row.Host)||row.Target.State.StopStatus.Length>0){ResetJobBits187(row.Host);return;}
  if(backgroundUpdates.TryGetValue(row.Host,out var snapshot069)&&FreshBitsActivity187(snapshot069,now,out var captured069)&&
     captured069>=at&&!snapshot069.Downloads.Any(x=>x.Id==proof.Id&&Leader611(x,snapshot069))){
   ResetJobBits187(row.Host);return;
  }
  var key=Identity40.EndpointKey(endpoint);
  var prior=bitsJobSamples187.GetValueOrDefault(row.Host);
  var old=prior.Sample;
  bool same=prior.Id==id&&old!=null&&old.Endpoint==key&&old.File==proof.LocalName&&old.Url==proof.Url;
  if(same&&at<=old!.Seen)return;
  bool unchanged=same&&old!.Bytes==proof.Bytes&&at-old.Seen<=Limits234.Seconds("gap");
  var sample=new BitsSample187(key,proof.State,proof.Url,proof.LocalName,proof.Bytes,at,unchanged?old!.Changed:at,unchanged?old!.Samples+1:1,0,same&&at-old!.Seen>Limits234.Seconds("gap"));
  bitsJobSamples187[row.Host]=(id,sample);
  var stopped=TimeSpan.FromMinutes(Math.Clamp(settings.NoMovementMinutes,5,180));
  bool retry611=proof.State=="TransientError"&&proof.Error611=="0x80200010"&&(!same||unchanged)&&
   !(bitsAutoRequests187.TryGetValue(row.Host+"|"+id,out var sent611)&&sent611.Endpoint==key&&sent611.Bytes==proof.Bytes);
  if(bitsPending187.Contains(row.Host)||sample.Gap234||!retry611&&(sample.Samples<Limits234.Get("samples")||at-sample.Changed<stopped))return;
  if(RecoveryWaiting610(row,key,id,proof.Bytes,at))return;
  await ApplyBits187(row,endpoint,download,live,proof,row.JobId,true);
 }

 async void ContinueBits187_Click(object sender,RoutedEventArgs e)=>await Guard(()=>ContinueBitsNow234(Current()));
 async Task ContinueBitsNow234(ComputerRow row){
  using var manual234=PollingControl43.Manual56("bits");
  if(!bitsPending187.Add(row.Host))return;
  var endpoint=ConnectionStore.Capture(row.Target);
  var live=backgroundUpdates.GetValueOrDefault(row.Host);
  var selectedId=live?.Downloads.FirstOrDefault(d=>d.State is "Suspended" or "Queued" or "Transferring" or "TransientError")?.Id??"";
  var pending=new BitsReceipt187(selectedId,Identity40.EndpointKey(endpoint),0,"Проверяем выбранную загрузку BITS…",false);
  bitsReceipts187[row.Host]=pending;
  if(IsCurrent(row))UpdateWsusStage();
  try{
   if(!await EnsureEndpointCredentials(new(){row})){
    RecordBitsReceipt187(row,endpoint,selectedId,0,"Продолжение не запущено · не подтверждено подключение к клиенту.","Warning");
    return;
   }
   endpoint=ConnectionStore.Capture(row.Target);
   if(live==null||!HasBitsActivity187(endpoint,live,DateTimeOffset.UtcNow)){
    live=await remote.ReadBitsActivity187(endpoint);
    if(!CurrentEndpoint(endpoint)){
     RecordBitsReceipt187(row,endpoint,selectedId,0,"Подключение изменилось. Продолжение скачивания не отправлено.","Warning");
     return;
    }
    // Preserve the previous trusted snapshot when a manual read reports a partial result.
    if(live.Limitation.Length==0){
     RememberActivity221(row.Host,endpoint,live);
     RememberBits(row.Host,endpoint,live);
    }
   }
   var minimum=Math.Clamp(downloadSettings231.NoMovementMinutes,5,180);
   var now=DateTimeOffset.UtcNow;
   var offered=live.Downloads.ToArray();
   var candidates=offered.OrderByDescending(d=>CanResumeBits187(endpoint,d,live,minimum,now,manual:true)).ToList();
   if(candidates.Count==0){
    var first=offered.FirstOrDefault();
    var reason=live.Limitation.Length>0?"Не удалось проверить BITS и установщик Windows Update. "+live.Limitation.Trim(' ',';'):
     first==null?"Подходящая передача BITS больше не видна либо её состояние изменилось.":
     BitsResumeBlock187(endpoint,first,live,minimum,now,manual:true);
    RecordBitsReceipt187(row,endpoint,first?.Id??selectedId,first?.Received??0,"Продолжение не запущено · "+reason,"Warning");
    return;
   }
   var panel=new StackPanel{Margin=new(16)};
   panel.Children.Add(new TextBlock{Text="Выберите загрузку Windows Update. HEAD проверяет только файл. Восстановление затронет только выбранный GUID. Активная передача будет приостановлена и возобновлена. Уже полученные данные сохранятся.",TextWrapping=TextWrapping.Wrap});
   var list=new ComboBox{ItemsSource=candidates,DisplayMemberPath="Label",SelectedIndex=0,Margin=new(0,8,0,8)};
   panel.Children.Add(list);
   var actions=new WrapPanel{HorizontalAlignment=HorizontalAlignment.Right};
   bool headOnly=false;
   var head=new Button{Content="Проверить файл WSUS (HEAD)",ToolTip="Один запрос без скачивания и изменения BITS"};
   actions.Children.Add(head);
   var ok=new Button{Content="Восстановить загрузку BITS"};
   var cancel=new Button{Content="Отмена",IsCancel=true};
   var info610=new TextBlock{TextWrapping=TextWrapping.Wrap,Margin=new(0,0,0,6)};
   void Select610(){
    if(list.SelectedItem is not BackgroundDownload item)return;
    var reason=BitsResumeBlock187(endpoint,item,live,minimum,DateTimeOffset.UtcNow,true,true);
    ok.IsEnabled=reason.Length==0;
    info610.Text=item.Id+" · "+item.Received+" байт · "+item.Error+" "+reason;
   }
   list.SelectionChanged+=(_,_)=>Select610();Select610();panel.Children.Add(info610);
   bool manage610=false;
   var manage=new Button{Content="Приоритет или удаление…"};
    actions.Children.Add(manage);
   actions.Children.Add(cancel);actions.Children.Add(ok);panel.Children.Add(actions);
   var dialog=new Window{Owner=this,Title="Управление BITS · "+row.Name,Width=560,
    SizeToContent=SizeToContent.Height,WindowStartupLocation=WindowStartupLocation.CenterOwner,Content=panel};
   manage.Click+=(_,_)=>{manage610=true;dialog.DialogResult=true;};
   head.Click+=(s,args)=>{headOnly=true;dialog.DialogResult=true;};
   ok.Click+=(s,args)=>dialog.DialogResult=true;
   BackgroundDownload download=candidates[0];
   {
    if(dialog.ShowDialog()!=true||list.SelectedItem is not BackgroundDownload choice)return;
    download=choice;
    if(manage610){await ManageDownload610(row,choice.Id);return;}
   }
   var latest=backgroundUpdates.GetValueOrDefault(row.Host)??live;
   var matching=latest.Downloads.FirstOrDefault(d=>d.Id==download.Id);
   string blocked=!CurrentEndpoint(endpoint)?"Подключение изменилось.":
    matching==null?"Выбранный GUID больше не виден в BITS.":
    matching.RemoteName!=download.RemoteName||matching.LocalName!=download.LocalName||matching.Total!=download.Total||matching.State!=download.State||
     (download.State=="Transferring"?matching.Received<download.Received:matching.Received!=download.Received)||
     latest.PolicySource!=live.PolicySource?"Источник, состояние или байты передачи изменились. Проверьте загрузку повторно.":
    matching.Received>download.Received?"Скачивание уже продолжается. Передача сохранена.":
    // The same manual request validates this exact file, GUID and byte count
    // on the client under its mutex, even if the dialog outlived the sample.
    headOnly?"":BitsResumeBlock187(endpoint,matching,latest,minimum,DateTimeOffset.UtcNow,manual:true,validateOnClient:true);
   if(blocked.Length>0||matching==null){
    RecordBitsReceipt187(row,endpoint,download.Id,download.Received,"Продолжение не запущено · "+blocked,"Warning");
    return;
   }
   if(headOnly){
    var reply=await remote.ResumeBits187(endpoint,matching,latest,null,"",false,0,head067:true);
    if(!CurrentEndpoint(endpoint)||!CurrentIdentity(endpoint))return;
    using var payload=JsonDocument.Parse(reply);
    var message=payload.RootElement.GetProperty("Message").GetString()??"Ответ HEAD отсутствует";
    Event31(row.Host,"head067",Guid.NewGuid().ToString(),"Проверка файла WSUS","Info",message,scope:matching.Id);
    Notify(message);return;
   }
   var proof=ExecutionRow(row,true).Target.State?.ManagedBits187;
   const int manualJobAgeMinutes=0;
   await ApplyBits187(row,endpoint,matching,latest,proof?.Id==matching.Id?proof:null,"",false,manualJobAgeMinutes);
  }catch(Exception error){
   RecordBitsReceipt187(row,endpoint,selectedId,0,"Продолжение не запущено · "+ShortConnectionError(error.Message),"Warning");
  }
  finally{
   bitsPending187.Remove(row.Host);
   if(ReferenceEquals(bitsReceipts187.GetValueOrDefault(row.Host),pending))bitsReceipts187.Remove(row.Host);
   if(IsCurrent(row))UpdateWsusStage();
  }
 }

 void RecordBitsReceipt187(ComputerRow row,TargetRecord endpoint,string id,long bytes,string text,string kind,bool awaitGrowth=false,bool notify=true){
  if(CurrentEndpoint(endpoint))
   bitsReceipts187[row.Host]=new(id,Identity40.EndpointKey(endpoint),bytes,text,awaitGrowth);
  Event31(row.Host,"bits-resume",Guid.NewGuid().ToString("N"),"Продолжение скачивания BITS",kind,text,scope:id);
  if(notify)Notify(row.Name+" · "+text);
 }

 async Task ApplyBits187(ComputerRow row,TargetRecord endpoint,BackgroundDownload download,LiveUpdateActivity live,
  ManagedBitsTransfer? proof,string operation,bool automatic,int manualJobAgeMinutes=0){
  if(automatic&&!bitsPending187.Add(row.Host))return;
  var key=Identity40.EndpointKey(endpoint);
  try{
   bitsReceipts187[row.Host]=new(download.Id,key,download.Received,"Передаём запрос на продолжение скачивания…",false);
   if(IsCurrent(row))UpdateWsusStage();
   var json=await remote.ResumeBits187(endpoint,download,live,proof,operation,automatic,manualJobAgeMinutes,foreground611:downloadSettings231.Foreground611,lower611:downloadSettings231.LowerDuplicate611);
   if(!CurrentEndpoint(endpoint)){
    RecordBitsReceipt187(row,endpoint,download.Id,download.Received,
     "Подключение изменилось после отправки запроса. Исход продолжения скачивания не подтверждён.","Warning",notify:!automatic);
    return;
   }
   using var result=JsonDocument.Parse(json);
   var payload=result.RootElement;
   if(automatic&&Guid.TryParse(download.Id,out var confirmed)){
    var previous=bitsAutoRequests187.GetValueOrDefault(row.Host+"|"+confirmed);
    int prior=previous?.Id==confirmed&&previous.Endpoint==key&&previous.Bytes==download.Received?previous.Count:0;
    bitsAutoRequests187[row.Host+"|"+confirmed]=new(confirmed,key,download.Received,Math.Max(prior,payload.GetProperty("Attempt").GetInt32()),DateTimeOffset.UtcNow);
   }
   var text=payload.GetProperty("Message").GetString()??"Результат не получен.";
   if(automatic&&payload.TryGetProperty("Attempt",out var attempt)&&attempt.TryGetInt32(out int number)&&number>0)
   {
    text="Автовосстановление · попытка "+number+" · "+text;
    if(AutoInstallAllowed209()&&CurrentIdentity(endpoint)&&row.JobId==operation){
     var sent=DateTimeOffset.UtcNow;
     observedBits219[row.Host]=new(){Id=download.Id,Scope=ScenarioScope215(row),Bytes=download.Received,
      Started=sent,VerifyAfter=sent+Limits234.Minutes("effect"),Detail=text};
     Store.Write(BitsRecoveryFile219,observedBits219);
    }
   }
   text=(automatic?"Автоматика консоли · ":"Ручная команда · ")+text;
   RecordBitsReceipt187(row,endpoint,download.Id,download.Received,text,"Info",payload.GetProperty("AwaitGrowth").GetBoolean(),!automatic);
  }catch(Exception error){
   var cause=error.Message.Split("DC_BITS_NOT_SENT069|",2);
   bool refused=cause.Length==2;
   if(automatic)ResetJobBits187(row.Host);
   var text=(refused?"Команда не передана. ":"Исход запроса не подтверждён. ")+ShortConnectionError(cause[^1]);
   RecordBitsReceipt187(row,endpoint,download.Id,download.Received,text,"Warning",notify:!automatic);
  }finally{
   if(automatic){bitsPending187.Remove(row.Host);SaveBits069();}
   if(IsCurrent(row))UpdateWsusStage();
  }
 }
}
