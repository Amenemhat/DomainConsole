using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using DomainConsole.Shared;

namespace DomainConsole;

public sealed class IdentitySurvey {
 public string Owner {get;set;}="";
 public List<string> ServerNames {get;set;}=new();
 public string ServerName {get;set;}="";
 public string ServerResult {get;set;}="";
 public DateTimeOffset Started {get;set;}
 public DateTimeOffset Updated {get;set;}
 public string ScopeMessage {get;set;}="";
 public bool VerifyRegistration {get;set;}
 public bool Domain {get;set;}
 public List<string> Hosts {get;set;}=new();
 public Dictionary<string,string> Results {get;set;}=new(StringComparer.OrdinalIgnoreCase);
}

public partial class MainWindow {
 IdentitySurvey survey=Store.Read("identity-survey.json",new IdentitySurvey());
 CancellationTokenSource? surveyRun;
 Window? surveyWindow;
 Action? refreshSurvey;

 static string WsusPolicyFinding(ClientIdentity58 item)=>item.UseWUServer==0?"клиент не использует сервер WSUS по политике":"не получено подтверждение политики UseWUServer=1";

 string DescribeSurveyResult(ComputerRow selected,IReadOnlyList<ClientIdentity58> confirmed,int failed,bool running){
  if(confirmed.Count>=2)return "Одинаковый SusClientId у "+string.Join(", ",confirmed.Take(5).Select(x=>x.Name))+(confirmed.Count>5?$" и ещё {confirmed.Count-5}":"");
  if(running)return "Идёт чтение участников";
  if(!survey.Results.ContainsKey(selected.Host)||!identities58.TryGetValue(selected.Host,out var anchor)||!anchor.Fresh(DateTimeOffset.UtcNow))return "Проверка неполная · требуется свежий ответ выбранного клиента";
  if(!Guid.TryParse(anchor.SusClientId,out var id)||id==Guid.Empty)return "Выбранный клиент вернул пустой или некорректный SusClientId";
  if(anchor.UseWUServer!=1)return "Источник WSUS не подтверждён · "+WsusPolicyFinding(anchor);
  if(!IdentityPolicy58.Usable(anchor))return "Проверка неполная · не подтверждены устройство или источник WSUS";
  bool ambiguous=survey.Hosts.Select(h=>identities58.GetValueOrDefault(h)).Any(peer=>peer!=null&&peer.Fresh(DateTimeOffset.UtcNow)&&peer.Key==anchor.Key&&peer.Machine.Equals(anchor.Machine,StringComparison.OrdinalIgnoreCase)&&!peer.Name.TrimEnd('.').Equals(anchor.Name.TrimEnd('.'),StringComparison.OrdinalIgnoreCase));
  if(ambiguous)return "SusClientId совпадает · устройства с одним аппаратным UUID пока не удалось различить по установке Windows или данным адаптера и AD";
  if(survey.ServerName.Length>0&&!survey.ServerName.TrimEnd('.').Equals(anchor.Name.TrimEnd('.'),StringComparison.OrdinalIgnoreCase))return "Имя записи WSUS отличается от имени клиента · возможны переименование или устаревшая запись";
  if(failed>0)return "Проверка неполная · общий ID у доступных участников не подтверждён";
  var sameId=survey.Hosts.Select(h=>identities58.GetValueOrDefault(h)).OfType<ClientIdentity58>()
   .Where(peer=>!peer.Host.Equals(anchor.Host,StringComparison.OrdinalIgnoreCase)&&Guid.TryParse(peer.SusClientId,out var peerId)&&peerId==id).ToList();
  if(sameId.Any(peer=>!peer.Fresh(DateTimeOffset.UtcNow)))return "SusClientId совпадает · срок подтверждения части участников истёк. Повторите проверку";
  if(sameId.Any(peer=>peer.Key!=anchor.Key))return "SusClientId совпадает · не подтверждён единый источник WSUS";
  if(sameId.Count>0)return "SusClientId совпадает · разные устройства пока не подтверждены";
  if(survey.Hosts.Any(h=>identities58.TryGetValue(h,out var peer)&&peer.Fresh(DateTimeOffset.UtcNow)&&IdentityPolicy58.Usable(peer)&&peer.Source.Equals(anchor.Source,StringComparison.OrdinalIgnoreCase)&&!peer.SusClientId.Equals(anchor.SusClientId,StringComparison.OrdinalIgnoreCase)))return "Идентификаторы проверенных устройств различаются · общий ID не подтверждён";
  return "На проверенных устройствах общий ID не подтверждён";
 }

 IEnumerable<string> IdentityCandidates(ComputerRow selected,bool domain){
  var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase){selected.Host,selected.Name};
  if(identities58.TryGetValue(selected.Host,out var identity)&&Guid.TryParse(identity.SusClientId,out _)){
   foreach(var peer in identities58.Values.Where(p=>p.Key==identity.Key)){names.Add(peer.Host);names.Add(peer.Name);}
   if(SnapshotMatches58)foreach(var record in serverSnapshot58.Records.Where(r=>r.Id.Equals(identity.SusClientId,StringComparison.OrdinalIgnoreCase)))names.Add(record.Name);
  }
  foreach(var past in RepairGroupFor(selected.Host))names.Add(past.Host);
  if(survey.Owner.Equals(selected.Host,StringComparison.OrdinalIgnoreCase)&&survey.ServerName.Length>0)names.Add(survey.ServerName);
  if(survey.Owner.Equals(selected.Host,StringComparison.OrdinalIgnoreCase))names.UnionWith(survey.ServerNames);
  var lookup=names.Select(n=>n.TrimEnd('.')).ToHashSet(StringComparer.OrdinalIgnoreCase);
  bool Known(ComputerRow r)=>lookup.Contains(r.Host.TrimEnd('.'))||lookup.Contains(r.Name.TrimEnd('.'))||lookup.Contains(ConnectionStore.WsusName(r.Host).TrimEnd('.'));
  return Computers.Where(r=>!r.Target.AdDisabled&&(domain||Known(r))).OrderByDescending(r=>r.Host.Equals(selected.Host,StringComparison.OrdinalIgnoreCase)).ThenByDescending(Known).Select(r=>r.Host).Distinct(StringComparer.OrdinalIgnoreCase);
 }
 async Task RunIdentitySurvey(ComputerRow selected,bool domain,bool resume=false,Func<TargetRecord,CancellationToken,Task<ClientIdentity58>>? readClient=null,Func<WsusSettings,string,CancellationToken,Task<IdentityServerReply58>>? readServer=null,bool verifyRegistration=false){
  if(surveyRun!=null)return;
  var checkedSources=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
  IdentityServerReply58? selectedReply=null;
  ClientIdentity58? selectedIdentity=null;
  var selectedServer=OverviewServer;
  var selectedSsl=activeWsus.Ssl;
  using var stop=new CancellationTokenSource();surveyRun=stop;
  using var lane=PollingControl43.Manual56("identity");
  try{
   if(!resume||!survey.Owner.Equals(selected.Host,StringComparison.OrdinalIgnoreCase)||survey.Domain!=domain)
    survey=new(){Owner=selected.Host,Started=DateTimeOffset.UtcNow,Domain=domain,Hosts=IdentityCandidates(selected,domain).ToList()};
   if(verifyRegistration&&!resume){
    survey.VerifyRegistration=true;survey.Hosts=RepairGroupFor(selected.Host).Select(a=>a.Host).Prepend(selected.Host).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
   }
   Store.Write("identity-survey.json",survey);refreshSurvey?.Invoke();
   async Task Inspect(int i){
    stop.Token.ThrowIfCancellationRequested();string host=survey.Hosts[i];if(survey.Results.ContainsKey(host))return;
    var row=Computers.FirstOrDefault(r=>r.Host.Equals(host,StringComparison.OrdinalIgnoreCase));
    if(row==null||row.Target.AdDisabled){survey.Results[host]="Пропущен · отсутствует или отключён в AD";return;}
    if(readClient==null&&(LostObservation51(host)||ConnectionStore.Disconnected54(host))){
     survey.Results[host]="Нет связи · повторная инвентаризация после восстановления";return;
    }
    var target=ConnectionStore.Capture(row.Target);var began=DateTimeOffset.UtcNow;survey.ScopeMessage="Читаем "+host;refreshSurvey?.Invoke();
    try{
     if(!ConnectionStore.CanConnect(target))throw new InvalidOperationException("Проверьте адрес и учётные данные");
     ClientIdentity58? shared066=null;
     if(readClient==null&&statusReads.TryGetValue(host,out var active066)){
      var snapshot066=await active066.WaitAsync(stop.Token);
      if(!CurrentEndpoint(target)||!CurrentIdentity(target)||LostObservation51(host)||ConnectionStore.Disconnected54(host))
       throw new InvalidOperationException("Состояние клиента изменилось во время инвентаризации");
      if(snapshot066?.Identity58 is {} found066&&found066.Fresh(DateTimeOffset.UtcNow)&&IdentityPolicy58.Usable(found066)&&
         found066.Name.TrimEnd('.').Equals(host.TrimEnd('.'),StringComparison.OrdinalIgnoreCase)&&
         (verifyRegistration||IdentityPolicy58.HasAdapterEvidence(found066)&&Guid.TryParse(target.DirectoryId,out var expected066)&&
          expected066==IdentityPolicy58.DirectoryObject(found066)))
       shared066=Store.Clone(found066);
     }
     var result=shared066??await ReadIdentityWithRetry(target,readClient??(verifyRegistration?remote.ReadIdentity:remote.ReadIdentityForManualRepair),stop.Token,()=>!LostObservation51(host)&&!ConnectionStore.Disconnected54(host));
     stop.Token.ThrowIfCancellationRequested();
     if(!CurrentEndpoint(target)||!CurrentIdentity(target))throw new InvalidOperationException("Цель изменилась во время чтения");
     if(maintenancePlans.TryGetValue(host,out var plan))result.Activity+=" · план консоли: "+plan.Phase;
     result.Address=string.IsNullOrWhiteSpace(target.ConnectionAddress)?target.Host:target.ConnectionAddress;
     if(readClient==null)await ResolveIdentitySource(result,ReadWsus(),checkedSources,stop.Token);
     stop.Token.ThrowIfCancellationRequested();
     if(!CurrentEndpoint(target)||!CurrentIdentity(target))throw new InvalidOperationException("Цель изменилась во время проверки источника WSUS");
     if(shared066==null)ConnectionSucceeded(host,began,true);
     ObserveIdentity58(host,result,false);
     if(!survey.VerifyRegistration&&host.Equals(selected.Host,StringComparison.OrdinalIgnoreCase)&&IdentityPolicy58.Usable(result)){
      try{
       selectedServer=OverviewServer;selectedSsl=activeWsus.Ssl;
       var settings=ReadWsus();var server=readServer==null?await remote.FindIdentityRecords(settings,result.SusClientId,result.Name,stop.Token):await readServer(settings,result.SusClientId,stop.Token);stop.Token.ThrowIfCancellationRequested();
       selectedReply=server;selectedIdentity=result;
       survey.ServerName=server.Name;survey.ServerNames=server.Names;survey.ServerResult=server.Id.Length>0?"WSUS · "+server.Name+" · отчёт "+Display36.Date(server.ReportedUtc):"Запись по ID не подтверждена";if(server.LookupError.Length>0)survey.ServerResult+=" · "+ConnectionBrief31(server.LookupError);
      }catch(Exception ex) when(!stop.IsCancellationRequested){survey.ServerResult="Серверный ID не проверен · "+ConnectionBrief31(ex.Message);}
     }
     survey.Results[host]=result.Error.Length>0?"Не удалось проверить · "+result.Error:!Guid.TryParse(result.SusClientId,out var valid)||valid==Guid.Empty?"Неполные сведения · отсутствует или некорректен SusClientId":result.UseWUServer!=1?"Неполные сведения · "+WsusPolicyFinding(result):!IdentityPolicy58.Usable(result)?"Неполные сведения · проверьте имя, аппаратный идентификатор и источник WSUS":result.Name+" · "+result.SusClientId+" · "+result.Server+" · "+Display36.Date(result.At);
    }catch(OperationCanceledException) when(stop.IsCancellationRequested){throw;}
    catch(Exception ex){survey.Results[host]="Не удалось проверить · "+ConnectionBrief31(ex.Message);ObserveIdentity58(host,new(){At=DateTimeOffset.UtcNow.ToString("o"),Error=ex.Message},false);}
    if(i==0&&!domain&&!survey.VerifyRegistration)foreach(var peer in IdentityCandidates(selected,false).ToList())if(!survey.Hosts.Contains(peer,StringComparer.OrdinalIgnoreCase))survey.Hosts.Add(peer);
    Store.Write("identity-survey.json",survey);refreshSurvey?.Invoke();
   }
   int first=!domain&&!survey.VerifyRegistration&&survey.Hosts.Count>0?1:0;
   if(first==1)await Inspect(0);
   var pool=Capacity234.For("group");
   await Task.WhenAll(Enumerable.Range(first,survey.Hosts.Count-first).Select(async i=>{
    await pool.WaitAsync(stop.Token);
    try{await Inspect(i);}finally{pool.Release();}
   }));
   // Compare the new IDs only after the participant reads, so a peer's older cached ID cannot decide the result.
   var repairHosts=identityRepairs58.Values.Where(a=>a.Phase!="Подтверждено").Select(a=>a.Host).ToHashSet(StringComparer.OrdinalIgnoreCase);
   foreach(var host in survey.Hosts.Where(repairHosts.Contains)){
    stop.Token.ThrowIfCancellationRequested();
    if(!identities58.TryGetValue(host,out var known)||!survey.Results.TryGetValue(host,out var result)||
       !result.StartsWith(known.Name+" · "+known.SusClientId+" · ",StringComparison.OrdinalIgnoreCase))continue;
    var reply=ReferenceEquals(known,selectedIdentity)&&selectedServer==OverviewServer&&selectedSsl==activeWsus.Ssl?selectedReply:null;
    survey.ScopeMessage="Сверяем запись и отчёт WSUS · "+host;refreshSurvey?.Invoke();
    await VerifyIdentityRegistration58(host,true,stop.Token,readServer,reply);
   }
  }catch(OperationCanceledException) when(stop.IsCancellationRequested){}
  finally{
   survey.Updated=DateTimeOffset.UtcNow;survey.ScopeMessage=stop.IsCancellationRequested?"Поиск приостановлен":"Проход завершён";
   surveyRun=null;Store.Write("identity-survey.json",survey);
   RefreshOutcomes();if(ComputerGrid.SelectedItem is ComputerRow active)RefreshIdentity58(active.Host);
   refreshSurvey?.Invoke();
  }
 }
 internal static async Task<ClientIdentity58> ReadIdentityWithRetry(TargetRecord target,Func<TargetRecord,CancellationToken,Task<ClientIdentity58>> read,CancellationToken token,Func<bool>? retry=null){
  try{return await read(target,token);}
  catch(TimeoutException) when(!token.IsCancellationRequested&&retry?.Invoke()!=false){
   await Task.Delay(TimeSpan.FromMilliseconds(500),token);
   return await read(target,token);
  }
 }
 async void OpenIdentitySurvey(ComputerRow selected){
  if(surveyWindow!=null){surveyWindow.Activate();return;}
  if(surveyRun!=null)selected=Computers.FirstOrDefault(r=>r.Host.Equals(survey.Owner,StringComparison.OrdinalIgnoreCase))??selected;
  var window=IdentityWindow58(selected);surveyWindow=window;
  window.Closed+=(s,e)=>{surveyWindow=null;refreshSurvey=null;};window.Show();
  if(surveyRun==null&&identityRepairBusy58.Count==0&&(!survey.Owner.Equals(selected.Host,StringComparison.OrdinalIgnoreCase)||!survey.Domain&&survey.Results.Count==survey.Hosts.Count))await Guard(()=>RunIdentitySurvey(selected,false));
 }
}

public sealed partial class RemoteService {
 public Task<ClientIdentity58> ReadIdentity(TargetRecord target,CancellationToken token)=>ReadIdentity(target,token,false);
 public Task<ClientIdentity58> ReadIdentityForManualRepair(TargetRecord target,CancellationToken token)=>ReadIdentity(target,token,true);
 async Task<ClientIdentity58> ReadIdentity(TargetRecord target,CancellationToken token,bool manual){
  using var read=PollingControl43.Read();
  using var timeout=CancellationTokenSource.CreateLinkedTokenSource(token);timeout.CancelAfter(TimeSpan.FromSeconds(30));
  bool readAdapter=manual&&!target.AdDisabled&&Guid.TryParse(target.DirectoryId,out var directoryId)&&directoryId!=Guid.Empty;
  var adapterScript=readAdapter?IdentityAdapterProbe58+"\nif(!$dcIdentity58.Error){try{$dcIdentity58.AdapterMac=Read-IdentityAdapter58}catch{}}":"";
  string json=await PowerShellBridge.Execute(Invoke(target,IdentityProbe58+"\n"+ManualIdentityActivity+"\n"+adapterScript+"\n$dcIdentity58 | ConvertTo-Json -Compress"),timeout.Token);
  var result=JsonSerializer.Deserialize<ClientIdentity58>(json,Store.Options)??throw new InvalidOperationException("Клиент вернул пустой ответ");
  if(readAdapter&&target.Host.TrimEnd('.').Equals(result.Name.TrimEnd('.'),StringComparison.OrdinalIgnoreCase)&&IdentityPolicy58.ValidAdapterMac(result.AdapterMac))result.DirectoryId=target.DirectoryId;
  else result.AdapterMac="";
  result.At=DateTimeOffset.UtcNow.ToString("o");
  return result;
 }
 const string IdentityAdapterProbe58="""
function Read-IdentityAdapter58 {
 $active=@(Get-NetAdapter -Physical -ErrorAction Stop|Where-Object Status -eq 'Up')
 if($active.Count -eq 1){return ([string]$active[0].MacAddress -replace '[-:]','').ToUpperInvariant()}
 return ''
}
""";
 // Read local process metadata inside the existing manual WinRM call. No scheduled task or agent is started.
 const string ManualIdentityActivity="""
try {
 $dcWork=@(Get-Process -Name 'DomainConsole.Agent','TiWorker','TrustedInstaller','msiexec' -ErrorAction SilentlyContinue)
 $dcExecutors=@($dcWork|Where-Object {$_.ProcessName -eq 'DomainConsole.Agent'})
 $dcServicing=@($dcWork|Where-Object {$_.ProcessName -ne 'DomainConsole.Agent'}|Select-Object -ExpandProperty ProcessName -Unique)
 $dcIdentity58.Activity="Процессов исполнителя: "+$dcExecutors.Count
 if($dcServicing.Count){$dcIdentity58.Activity+=" · процессы обслуживания: "+($dcServicing -join ', ')}
} catch {$dcIdentity58.Activity="Активность не уточнена: "+$_.Exception.Message}
""";
}
