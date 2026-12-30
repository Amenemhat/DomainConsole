using DomainConsole.Shared;
using System.Text;
using System.Text.Json;
using System.Windows;
namespace DomainConsole;
public sealed partial class RemoteService {
 static readonly string installation37=Store.Read("console-id37.json","") is {Length:>0} saved?saved:NewConsole37();
 static string NewConsole37(){var id=Guid.NewGuid().ToString();Store.Write("console-id37.json",id);return id;}
 public static string ConsoleId37=>Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(installation37+"|"+Environment.MachineName+"|"+Environment.UserDomainName+"|"+Environment.UserName)));
 public static void StampConsole37(RemoteJob job){if(job.ConsoleId37.Length>0){if(job.ConsoleId37!=ConsoleId37)throw new InvalidOperationException("Задание создано другой консолью; доступен просмотр. Для нового запуска создайте отдельное задание.");return;}job.ConsoleId37=ConsoleId37;job.ConsoleLabel37=Environment.MachineName;}
 public static string GuardControlScript37(string body)=>"$dcGate37=New-Object Threading.Mutex($false,'Global\\DomainConsoleCSharp.Coordination37');$dcOwns37=$false;try{try{$dcOwns37=$dcGate37.WaitOne(10000)}catch [Threading.AbandonedMutexException]{$dcOwns37=$true};if(!$dcOwns37){throw 'Проверка владельца занята; действие не выполнялось'};$dcControlFile37=Join-Path $env:ProgramData 'DomainConsoleCSharp\\control37.json';if(Test-Path -LiteralPath $dcControlFile37){$dcOwner37=Get-Content -LiteralPath $dcControlFile37 -Raw -Encoding UTF8 -ErrorAction Stop|ConvertFrom-Json -ErrorAction Stop;if(($dcOwner37.PlanId -or $dcOwner37.JobIds.Count) -and $dcOwner37.OwnerId -and $dcOwner37.OwnerId -ne "+PowerShellBridge.Literal(ConsoleId37)+"){throw 'Управление принадлежит другой консоли; действие не выполнялось'}};\n"+body+"\n}finally{if($dcOwns37){$dcGate37.ReleaseMutex()};$dcGate37.Dispose()}";
 public async Task<bool> Control37(TargetRecord target,string operation,string plan="",string jobId=""){
  if(operation=="release37"&&jobId.Length>0)return await ReleaseScoped068(target,plan,jobId);
  if(operation is not ("release37" or "claim37"))throw new ArgumentException("Unknown control operation");
  var request=new RemoteJob{PlanId37=plan};StampConsole37(request);var payload=JsonSerializer.Serialize(request,Store.Options);
  string agent=System.IO.Path.Combine(AppContext.BaseDirectory,"Agent","DomainConsole.Agent.exe");string hash=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.IO.File.ReadAllBytes(agent))).ToLowerInvariant();
  string code="$root=Join-Path $env:ProgramData 'DomainConsoleCSharp';$exe=Join-Path $root 'Agent\\"+hash+"\\DomainConsole.Agent.exe';if(!(Test-Path -LiteralPath $exe)){if("+(operation=="release37"?"$true":"$false")+"){return};throw 'На клиенте ещё нет агента 0.38 этой сборки. Сначала передайте диагностическое задание.'};$p=Join-Path $root "+PowerShellBridge.Literal(request.Id)+";New-Item $p -ItemType Directory -Force|Out-Null;try{[IO.File]::WriteAllText((Join-Path $p 'job.json'),"+PowerShellBridge.Literal(payload)+",(New-Object Text.UTF8Encoding($false)));$result=& $exe "+(operation=="claim37"?"claim38":operation)+" $p 2>&1;if($LASTEXITCODE -ne 0){throw 'Проверка управления завершилась без результата'};if(Test-Path (Join-Path $p 'admission38.json')){$admit=Get-Content (Join-Path $p 'admission38.json') -Raw -Encoding UTF8|ConvertFrom-Json;if(!$admit.Allowed){throw ('DC_ADMISSION38|'+[Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes((Get-Content (Join-Path $p 'admission38.json') -Raw -Encoding UTF8))))}}}finally{Remove-Item -LiteralPath $p -Recurse -Force -ErrorAction SilentlyContinue};$result";
  using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(30));
  if(operation=="release37"){
   // Use the existing verified transfer on a cache miss, without re-registering SYSTEM.
   var reply=await DeployAgent47(target,agent,hash,code,timeout.Token);
   if(reply.Contains("busy37|",StringComparison.Ordinal))
    throw new InvalidOperationException(reply.Split("busy37|").Last().Trim());
   return reply.Trim()=="released37";
  }
  code=SharedRegistration060(hash,Store.Read("retention.json",new RetentionSettings()))+"\n"+
   code.Replace("$result=& $exe claim38 $p 2>&1;if($LASTEXITCODE -ne 0)",Claim063);
  try{var reply=await DeployAgent47(target,agent,hash,code,timeout.Token);return reply.Contains("released37",StringComparison.Ordinal);}catch(Exception ex) when(ex.Message.Contains("DC_ADMISSION38|",StringComparison.Ordinal)){throw new InvalidOperationException(MainWindow.ParseAdmission38(ex.Message).Message,ex);}
 }
 internal const string Claim063="""
$service063=New-Object -ComObject Schedule.Service
$service063.Connect()
$task063=$service063.GetFolder('\').GetTask('DomainConsoleCSharp-Maintenance')
if(!$task063.Enabled -or $task063.Definition.Actions.Count -ne 1 -or $task063.Definition.Actions.Item(1).Path -ne $exe -or $task063.Definition.Actions.Item(1).Arguments -ne 'run "$(Arg0)"'){throw 'Регистрация SYSTEM изменилась'}
$instance063=$task063.Run('claim063-'+(Split-Path $p -Leaf))
$until063=[datetime]::UtcNow.AddSeconds(15)
while(!(Test-Path -LiteralPath (Join-Path $p 'admission38.json')) -and [datetime]::UtcNow -lt $until063){Start-Sleep -Milliseconds 400}
$result='released37'
if(!(Test-Path -LiteralPath (Join-Path $p 'admission38.json')))
""";
 public const string ControlProbe37=DomainConsole.Shared.Readiness231.FileScript061+"""
$dcControl37=$null;$dcExternal37=@();$dcControlRead37=$false
try{
 $controlFile=Join-Path $env:ProgramData 'DomainConsoleCSharp\control37.json'
 if(Test-Path -LiteralPath $controlFile){$dcControl37=Get-Content -LiteralPath $controlFile -Raw -Encoding UTF8 -ErrorAction Stop|ConvertFrom-Json -ErrorAction Stop
  foreach($jobId in @($dcControl37.JobIds|Select-Object -Last 16)){
   $parsed=[Guid]::Empty;if(![Guid]::TryParse([string]$jobId,[ref]$parsed)){continue}
   $stateFile=Join-Path $env:ProgramData ('DomainConsoleCSharp\'+$jobId+'\status.json')
   if(Test-Path -LiteralPath $stateFile){try{$st=Read-DcText061 $stateFile|ConvertFrom-Json -ErrorAction Stop;$dcExternal37+=@{Id=$jobId;Status=$st.Status;Stage=$st.Stage;Updated=$st.Updated;Ended=$st.Ended;Progress=$st.Progress;StopMessage=$st.StopMessage}}catch{}}
  }
 }
 $dcControlRead37=$true
}catch{}
""";
}
public partial class MainWindow {
 bool ForeignControl37(string host)=>rebootSnapshots.TryGetValue(host,out var snap)&&DateTimeOffset.TryParse(snap.CollectedUtc,out var at234)&&at234<=DateTimeOffset.UtcNow&&DateTimeOffset.UtcNow-at234<Limits234.Seconds("owner")&&snap.Control37 is {OwnerId.Length:>0} control&&control.OwnerId!=RemoteService.ConsoleId37&&(control.PlanId.Length>0||snap.ExternalJobs37.Any(x=>x.Ended.Length==0));
 string ControlText37(string host){if(!rebootSnapshots.TryGetValue(host,out var snap)||snap.Control37 is not {OwnerId.Length:>0} c)return "";if(c.PlanId.Length==0&&snap.ExternalJobs37.Count>0&&snap.ExternalJobs37.All(x=>x.Ended.Length>0))return "";return c.OwnerId==RemoteService.ConsoleId37?"Управление: эта консоль":"Управление: "+c.OwnerLabel;}
 void RefreshControl37(ComputerRow row){HeaderControl37.Text=ControlText37(row.Host);HeaderControl37.ToolTip=rebootSnapshots.TryGetValue(row.Host,out var snap)&&snap.Control37!=null?"План: "+snap.Control37.Operation+"\n"+string.Join("\n",snap.ExternalJobs37.Select(x=>ComputerRow.StatusText(x.Status)+" · "+x.Stage+" · "+Display36.Date(x.Updated,true)))+"\nПередача управления доступна в меню подключения после подтверждённого завершения заданий":"";}
 async void ClaimControl37_Click(object sender,RoutedEventArgs e)=>await Guard(async()=>{var row=Current();if(MessageBox.Show(this,"Принять управление клиентом "+row.Host+"?\nПередача разрешается только после подтверждённого завершения всех заданий. Продолжения прежнего плана будут отклонены клиентом.","Передача управления",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;await remote.Control37(row.Target,"claim37");await ReadClientStatus(row,force:true);RefreshOutcomes();ShowCurrent();Notify("Управление передано этой консоли");});
 readonly HashSet<string> releasing237=new(StringComparer.OrdinalIgnoreCase);
 async Task ReleaseFinishedPlans37(string? only=null){
  if(TransportBudget41.Paused||closing)return;
  var due=maintenancePlans.Values.Where(p=>p.Done&&!p.Released37&&p.PlanId37.Length>0&&p.ReleaseAttempts063<3&&p.AwaitControl067==default&&(only==null||only==p.Host)&&!plans234.Contains(p.Host)&&!LostObservation51(p.Host)&&!stopping259.ContainsKey(p.Host)&&!ForeignControl37(p.Host)&&!ManualPreparationPending(p.Host)&&!Active067(p)&&
   !releasing237.Contains(p.Host)&&p.Next<=DateTimeOffset.UtcNow)
   .Select(p=>(Plan:p,Row:Computers.FirstOrDefault(r=>r.Host.Equals(p.Host,StringComparison.OrdinalIgnoreCase))))
   .Where(x=>x.Row!=null&&!x.Row.Target.AdDisabled&&!ConnectionStore.Disconnected54(x.Plan.Host))
   .OrderBy(x=>x.Plan.Next).Take(Math.Max(0,Limits234.Batch("plans",maintenancePlans.Count)-releasing237.Count)).ToArray();
  await Task.WhenAll(due.Select(async pair=>{
   var p=pair.Plan;
   if(!BeginRelease067(p.Host))return;
   var plan=p.PlanId37;var job=p.JobId;
   bool Current068()=>maintenancePlans.GetValueOrDefault(p.Host)==p&&p.PlanId37==plan&&p.JobId==job&&!p.Released37;
   try{
    using var read43=PollingControl43.Read();
    var target=ConnectionStore.Capture(pair.Row!.Target);
    if(target.ConnectionIdentity!=p.Identity||!CurrentEndpoint(target)||!CurrentIdentity(target))return;
    ReserveAttempt067(p,DateTimeOffset.UtcNow);SaveMaintenance();
    if(await remote.Control37(target,"release37",plan,job)&&CurrentEndpoint(target)&&CurrentIdentity(target)&&Current068()){
     CompleteRelease068(p);
    }
   }catch(PollWait42 ex){
    if(Current068()){p.ReleaseAttempts063=Math.Max(0,p.ReleaseAttempts063-1);p.ReleaseError068="До отправки · "+ex.Message;SaveMaintenance();}
   }catch(Exception ex){
    if(Current068()){
     var reason=ex is OperationCanceledException?"Ответ не получен":ex is InvalidOperationException?"Сверка резервации":"Ошибка передачи";
     p.ReleaseError068=Display36.Date(DateTime.UtcNow.ToString("o"),true)+" · "+reason+" · "+ConnectionBrief31(ex.Message)+" · 0x"+ex.HResult.ToString("X8");
     statusLimitations[p.Host]="Освобождение плана не подтверждено · "+p.ReleaseError068;
     Event31(p.Host,"release068",plan+"|"+p.ReleaseAttempts063,reason,"Warning",p.ReleaseError068);
     Park068(p,DateTimeOffset.UtcNow);SaveMaintenance();
    }
   }finally{
    EndRelease067(p.Host,p.Released37);
    if(Current068()&&p.ReleaseAttempts063>=3)Event31(p.Host,"release063",plan,"Освобождение плана не подтверждено","Warning","Три попытки исчерпаны. "+p.ReleaseError068);
   }
  }));
 }
}
