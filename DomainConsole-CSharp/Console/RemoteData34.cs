using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;
using DomainConsole.Shared;
namespace DomainConsole;
public sealed class RemoteDataException:IOException {public string Fragment51 {get;init;}="";public int SourceLength51 {get;init;}public RemoteDataException(string message,Exception? inner=null):base(message,inner){}}
public sealed partial class RemoteService {
 internal static T ParseData34<T>(string json,string operation){try{return JsonSerializer.Deserialize<T>(json.TrimStart('\uFEFF'),Store.Options)??throw new JsonException("Пустое значение JSON");}catch(JsonException ex){throw new RemoteDataException(operation+": некорректный снимок JSON; размер "+json.Length+" символов; строка "+ex.LineNumber+", позиция "+ex.BytePositionInLine+". "+ex.Message,ex){SourceLength51=json.Length,Fragment51=json.Length<=1024?json:json[..512]+"\n…\n"+json[^512..]};}}
 public const string PollScript34=Readiness231.FileScript061+"""
$ErrorActionPreference='Stop';$ProgressPreference='SilentlyContinue';$warnings=@();$time067=[Diagnostics.Stopwatch]::StartNew()
function Read-DcJson34([string]$file){
 if(!(Test-Path -LiteralPath $file)){return $null}
 for($attempt=0;$attempt -lt 5;$attempt++){$body='';try{
 $body=Read-DcText061 $file;if([string]::IsNullOrWhiteSpace($body)){throw 'Пустой снимок'}
 return ($body|ConvertFrom-Json -ErrorAction Stop)
 }catch{if($attempt -eq 4){if(($_.Exception.GetBaseException().HResult -band 65535) -in 32,33){throw ('DC_DATA_ERROR|'+(Split-Path $file -Leaf)+'|DC_BUSY061')};$originalError=$_.Exception.Message;try{$meta=Get-Item -LiteralPath $file -ErrorAction Stop;$fragment=if($body.Length -gt 1024){$body.Substring(0,512)+"`n…`n"+$body.Substring($body.Length-512)}else{$body};@{Source=$meta.Name;Length=$meta.Length;ModifiedUtc=$meta.LastWriteTimeUtc.ToString('o');ReadUtc=[DateTime]::UtcNow.ToString('o');Error=$originalError;Fragment=$fragment}|ConvertTo-Json -Depth 4|Set-Content -LiteralPath (Join-Path $p 'snapshot-read-error.json') -Encoding UTF8 -ErrorAction Stop}catch{};throw ('DC_DATA_ERROR|'+(Split-Path $file -Leaf)+'|'+$originalError)};Start-Sleep -Milliseconds (100*($attempt+1))}}
}
$state=Read-DcJson34 (Join-Path $p 'status.json');if($state -and [string]$state.Id -ne $dcJobId34){throw 'DC_DATA_ERROR|status.json|Идентификатор снимка не совпадает с заданием'}
$stateMs067=$time067.ElapsedMilliseconds
if($state -and $catalog612 -and !$state.Ended -and $state.Plan612 -and $state.ManagedSource54){
 $tmp612=Join-Path $p ([Guid]::NewGuid().ToString()+'.tmp')
 try{
  $dst612=Join-Path $p 'catalog612.json'
  [IO.File]::WriteAllText($tmp612,$catalog612)
  if([IO.File]::Exists($dst612)){[IO.File]::Replace($tmp612,$dst612,$null)}else{[IO.File]::Move($tmp612,$dst612)}
 }catch{$warnings+='Сведения о назначениях не переданы. '+$_.Exception.Message}
 finally{if([IO.File]::Exists($tmp612)){Remove-Item -LiteralPath $tmp612 -Force -ErrorAction SilentlyContinue}}
}
function Read-DcTail34([string]$file,[int]$limit){
 $stream=$null;try{$stream=New-Object IO.FileStream($file,[IO.FileMode]::Open,[IO.FileAccess]::Read,([IO.FileShare]::ReadWrite -bor [IO.FileShare]::Delete));$count=[int][Math]::Min($stream.Length,$limit);$truncated=$stream.Length -gt $count;$null=$stream.Seek(0,[IO.SeekOrigin]::Begin);$buffer=New-Object byte[] $count;$read=0;while($read -lt $count){$part=$stream.Read($buffer,$read,$count-$read);if($part -le 0){break};$read+=$part};$text=[Text.Encoding]::UTF8.GetString($buffer,0,$read).TrimStart([char]0xFEFF);return $text+$(if($truncated){[Environment]::NewLine+'… Вывод файла ограничен; полный файл доступен кнопкой «Журналы».'}else{''})}finally{if($stream){$stream.Dispose()}}
}
# A fresh heartbeat plus the exact PID/start pair is positive evidence only.
# Any mismatch falls back to the full scheduler, process and boot checks.
$fast067=$false
if($state.Status -eq 'Running' -and !$state.Ended -and $state.HasUpdateSteps -and $state.ExecutorPid37 -gt 0 -and !$state.StopStatus){
 $process067=$null
 try{
  $age067=[datetimeoffset]::UtcNow-([datetimeoffset]$state.Updated)
  if($age067.TotalSeconds -ge 0 -and $age067.TotalSeconds -lt 60){
   $process067=[Diagnostics.Process]::GetProcessById([int]$state.ExecutorPid37)
   $fast067=($process067.ProcessName -eq 'DomainConsole.Agent' -and $process067.StartTime.ToUniversalTime().ToString('o') -eq $state.ExecutorStarted37 -and !$process067.HasExited)
  }
 }catch{}finally{if($process067){$process067.Dispose()}}
}
$text='';$files=@();$remaining=if($includeOutput34){1048576}else{65536}
if($force069){$fast067=$false}
if($fast067){$remaining=65536}
if(($includeOutput34 -and !$fast067) -or ($state -and $state.Ended)){
 foreach($file in @(Get-ChildItem -LiteralPath $p -File -ErrorAction SilentlyContinue|Where-Object {$_.Name -match '\.(log|out|err)$'}|Sort-Object @{Expression={if($_.Name -match '^step-(\d+)\.(out|err)$'){0}else{1}}},@{Expression={if($_.Name -match '^step-(\d+)'){[int]$Matches[1]}else{999}}},Name)){
  if($remaining -le 0){break};try{$body=Read-DcTail34 $file.FullName $remaining}catch{$warnings+=('Не удалось прочитать '+$file.Name+': '+$_.Exception.Message);continue};if($body.Length -gt $remaining){$body=$body.Substring(0,[Math]::Max(0,$remaining-100))+"`n… Вывод ограничен; полный файл — кнопка «Журналы»."};$remaining-=$body.Length;$files+=@{Name=$file.Name;Body=$body};$text+=('--- '+$file.Name+' ---'+[Environment]::NewLine+$body+[Environment]::NewLine)
 }
 if($remaining -le 0){$notice='Объём чтения ограничен (1 МиБ для полного вывода). Полные исходные журналы доступны кнопкой «Журналы».';$text+=$notice;$files+=@{Name='output-limit.out';Body=$notice}}
}
$taskState='Unknown';$taskResult=$null;$alive=$true
if($fast067){$taskState='Running'}else{
try{
 $shared062=Test-Path -LiteralPath (Join-Path $p 'shared060.flag')
 $name062=if($shared062){'DomainConsoleCSharp-Maintenance'}else{'DomainConsoleCSharp-'+$dcJobId34}
 $task=$null
 try{$task=Get-ScheduledTask -TaskName $name062 -TaskPath '\' -ErrorAction Stop}
 catch{if($_.CategoryInfo.Category -ne 'ObjectNotFound'){throw}}
 $taskState='Missing'
 if($task){
  if($shared062){
   $taskState=if($task.State -in 'Running','Queued'){'SharedOther'}else{'SharedIdle'}
  }else{$taskState=[string]$task.State;$taskResult=(Get-ScheduledTaskInfo -InputObject $task -ErrorAction Stop).LastTaskResult}
 }
 $agents062=@(Get-CimInstance Win32_Process -Filter "Name='DomainConsole.Agent.exe'" -ErrorAction Stop)
 $alive=@($agents062|Where-Object {$_.CommandLine -and $_.CommandLine.IndexOf($p,[StringComparison]::OrdinalIgnoreCase) -ge 0}).Count -gt 0
 if(!$alive -and @($agents062|Where-Object {!$_.CommandLine}).Count){$taskState='Unknown'}
 if(!$state -and !$task -and !$shared062 -and !(Test-Path -LiteralPath (Join-Path $p 'job.json'))){$taskState='NoReceipt'}
}catch{$taskState='Unknown';$warnings+='Проверка исполнителя недоступна: '+$_.Exception.Message}
}
$updates=@();$client=$null;$plan=$null;$boot='';if(!$fast067){foreach($file in @(Get-ChildItem -LiteralPath $p -Filter '*.updates.json' -ErrorAction SilentlyContinue)){try{foreach($item in @(Read-DcJson34 $file.FullName)){if($null -ne $item){$updates+=$item}}}catch{$warnings+=$_.Exception.Message}}
$client=$null;try{$client=Read-DcJson34 (Join-Path $p 'delivery-client.json')}catch{$warnings+=$_.Exception.Message}
if($client){$quality=@(Get-ChildItem -LiteralPath $p -Filter '*.quality.log');$etl=@(Get-ChildItem -LiteralPath $p -Filter '*.WindowsUpdate.log');$client|Add-Member NoteProperty EtlStatus $(if($quality.Count){'Неполный / недоступен'}elseif($etl.Count){'Получен'}else{'Не получен'})}
$boot='';if(!$fast067){try{$boot=(Get-CimInstance Win32_OperatingSystem -ErrorAction Stop).LastBootUpTime.ToUniversalTime().ToString('o')}catch{}}
$plan=$null;try{$plan=Read-DcJson34 (Join-Path $p 'reboot-plan.json')}catch{$warnings+=$_.Exception.Message}
}
if($warnings.Count){$text+=([Environment]::NewLine+'Ограничения дополнительного чтения: '+($warnings -join '; '))}
@{ConnectMs069=$connect069;StateMs067=$stateMs067;ExtrasMs067=($time067.ElapsedMilliseconds-$stateMs067);ReadWarnings47=@($warnings);RebootPlan=$plan;ClientUtc=[DateTime]::UtcNow.ToString('o');BootUtc=$boot;Client=$client;State=$state;Output=$text;Files=@($files);Updates=@($updates);TaskState=$taskState;TaskResult=$taskResult;AgentAlive=$alive}|ConvertTo-Json -Depth 25 -Compress
""";
}
public partial class MainWindow {
 sealed class ReadFailure34 {public int Count {get;set;} public int Timeouts {get;set;}
  public DateTimeOffset First {get;set;} public DateTimeOffset Last {get;set;} public DateTimeOffset Next {get;set;}
  public string Error {get;set;}="";public bool Probed {get;set;}
 }
 const string RetryFile069="result-retries069.json";
 readonly Dictionary<string,ReadFailure34> readFailures34=new(Store.Read(RetryFile069,new Dictionary<string,ReadFailure34>())
  .Where(x=>x.Value!=null&&x.Value.Count>0&&x.Value.Next>DateTimeOffset.UtcNow.AddDays(-1)&&x.Value.Next<=DateTimeOffset.UtcNow.AddHours(1)),StringComparer.OrdinalIgnoreCase);
 static string ResultKey069(ComputerRow row)=>row.Host+"|результат задания|"+row.JobId;
 static TimeSpan ResultPause069(int count)=>TimeSpan.FromSeconds(count switch {<=1=>30,2=>60,3=>120,4=>240,5=>900,6=>1800,_=>3600});
 void SaveRetries069()=>QueueWrite236(RetryFile069,readFailures34.Where(p=>p.Key.Contains("|результат задания|")&&p.Value.Last>DateTimeOffset.UtcNow.AddDays(-1))
  .ToDictionary(p=>p.Key,p=>new ReadFailure34{Count=p.Value.Count,First=p.Value.First,Last=p.Value.Last,Next=p.Value.Next,Timeouts=p.Value.Timeouts,Probed=p.Value.Probed}));
 bool NeedsLink069(ComputerRow row,ReadFailure34 f)=>f.Timeouts>=3&&!f.Probed&&!ConnectionFresh(row.Host)&&automaticLinks064&&!TransportBudget41.Paused;
 async Task<bool> SubstituteLink069(ComputerRow row){
  if(!readFailures34.TryGetValue(ResultKey069(row),out var f)||!NeedsLink069(row,f)||!ReadDue34(row.Host+"|проверка связи")||
    row.Target.AdDisabled||ConnectionStore.Disconnected54(row.Host)||!ConnectionStore.CanConnect(row.Target)||Held259(row.Host)||
    !CurrentIdentity(row.Target)||!CurrentEndpoint(row.Target)||!Store.Read("link-automatic31.json",true))return false;
  if(!Limits234.Free("links",links234.Count)||!links234.Add(row.Host))return true;
  try{
   f.Probed=true;f.Next=DateTimeOffset.UtcNow+ResultPause069(f.Count);SaveRetries069();
   await CheckConnectionObserved47(row,shortProbe:true);
  }finally{links234.Remove(row.Host);}
  return true;
 }
 static bool IsReadFailure34(Exception ex)=>ex is PollWait42 or OperationCanceledException or TimeoutException||ex is RemoteDataException||Regex.IsMatch(ex.Message,@"(?i)DC_DATA_ERROR|DC_PROBE_PAUSED|JSON|ConvertFrom|недопустимый примитив|OutOfMemory|недостаточно.*памят|файл подкачки|нехват.*ресурс");
 bool ReadDue34(string key)=>!readFailures34.TryGetValue(key,out var failure)||DateTimeOffset.UtcNow>=failure.Next;
 void ReadFailed34(string host,string operation,Exception ex,string jobId=""){if(ex is OperationCanceledException||ex is PollWait42 {Kind:"NotSent" or "Busy" or "ManualBusy"})return;if(ex is PollWait42 wait42){RecordPollWait42(host,operation,wait42);return;}string key=host+"|"+operation+(jobId.Length>0?"|"+jobId:"");var failure=readFailures34.GetValueOrDefault(key)??new(){First=DateTimeOffset.UtcNow};if(failure.First==default)failure.First=DateTimeOffset.UtcNow;failure.Count++;failure.Last=DateTimeOffset.UtcNow;failure.Next=failure.Last.AddSeconds(Math.Min(300,30*Math.Pow(2,Math.Min(4,failure.Count-1))));failure.Error=ex.Message;readFailures34[key]=failure;
  if(jobId.Length>0&&operation=="результат задания"){
   failure.Timeouts=ex is TimeoutException?failure.Timeouts+1:0;
   if(failure.Timeouts==0)failure.Probed=false;
   failure.Next=failure.Last+ResultPause069(failure.Count);
   SaveRetries069();
  }
  if(ex.Message.Contains("status.json|DC_BUSY061")){
   var seconds=(int)(failure.Last-failure.First).TotalSeconds;
   statusLimitations[host]="Файл результата занят · показаны сохранённые данные · "+seconds+" с · попыток "+failure.Count;
   if(failure.Count==3)Event31(host,"status-busy061",jobId,"Файл результата остаётся занят","Warning",statusLimitations[host],scope:jobId);
   return;
  }
  string headline="Не удалось прочитать "+operation+"; предыдущие данные сохранены";statusLimitations[host]=headline+" · повторов: "+failure.Count+" · повтор после "+failure.Next.ToLocalTime().ToString("HH:mm:ss");Event31(host,"read-"+operation,ex.Message,headline,"Warning","Операция: "+operation+"\n"+ex.Message);if(failure.Count==3)Event31(host,"read-blocked50",ex.Message,"Не удаётся обновить данные клиента","Warning","Операция: "+operation+". Предыдущие данные сохранены; автоматические повторы ограничены.",scope:key);var folder=Path.Combine(Store.Root,"Diagnostics");Directory.CreateDirectory(folder);string name=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(key)));Store.Write("Diagnostics/read-"+name+".json",new{Host=host,JobId=jobId,Operation=operation,Count=failure.Count,First=failure.First,Last=failure.Last,Next=failure.Next,Error=ex.ToString(),SourceLength=(ex as RemoteDataException)?.SourceLength51,Fragment=(ex as RemoteDataException)?.Fragment51});}
 void ReadSucceeded34(string host,string operation,string jobId=""){
  const string bundled062="снимок клиента (флаги, аптайм и активность)";
  if(operation is ("фоновая активность" or "флаги и аптайм")&&readFailures34.ContainsKey(host+"|"+bundled062))
   ReadSucceeded34(host,bundled062);
  pollEventKeys42.Remove(host+"|"+operation);if(readFailures34.Remove(host+"|"+operation+(jobId.Length>0?"|"+jobId:""),out var previous50)){if(jobId.Length>0)SaveRetries069();if(previous50.Error.Contains("status.json|DC_BUSY061")){if(previous50.Count>=3)Event31(host,"status-busy061","free","Файл результата снова доступен","Success","Попыток "+previous50.Count,scope:jobId);}else{if(previous50.Count>=3&&operation!=bundled062)Event31(host,"read-blocked50","recovered","Получение данных восстановлено","Success","Операция: "+operation,scope:operation);Event31(host,"read-"+operation,"recovered","Чтение «"+operation+"» восстановлено","Success");}if(!readFailures34.Keys.Any(k=>k.StartsWith(host+"|",StringComparison.OrdinalIgnoreCase))){statusLimitations.Remove(host);if(pollEventKeys42.Remove(host+"|collector",out var previous51)&&previous51.StartsWith("Blocked|",StringComparison.Ordinal))Event31(host,"poll-state51","recovered","Опрос клиента восстановлен","Success");}}}
}

public static partial class PowerShellBridge {
 static readonly object transportLogGate34=new();static int transportLogSlot34;
 static void SaveTransportError34(string error,string output){try{lock(transportLogGate34){var folder=Path.Combine(Store.Root,"Diagnostics");Directory.CreateDirectory(folder);static string Cap(string s)=>s.Length>32768?s[..32768]+"\n… исходный ответ ограничен":s;File.WriteAllText(Path.Combine(folder,"transport-"+(transportLogSlot34++%16)+".txt"),DateTimeOffset.Now.ToString("o")+"\nSTDERR:\n"+Cap(error)+"\nSTDOUT:\n"+Cap(output));}}catch{}}
}

