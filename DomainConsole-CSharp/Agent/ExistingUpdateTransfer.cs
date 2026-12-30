using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DomainConsole.Shared;

namespace DomainConsole.Agent {
 public sealed class ExistingUpdateTransfer {
  public string Id { get; set; }
  public string Priority {get;set;}
  public string Error611 {get;set;}
  public string[] Urls { get; set; }
  public long Bytes { get; set; }
  public long Total { get; set; }
  public int Files { get; set; }
  public string State { get; set; }
  public string LocalName { get; set; }
  public string ModifiedUtc { get; set; }
  public bool SystemOwned { get; set; }
  public string OwnerError061 { get; set; }
 }

 internal static partial class Program {
  const int OperationInProgress = unchecked((int)0x80240009);
  const string InspectUpdateTransfers = DomainConsole.Shared.Readiness231.SidScript+"\n"+Readiness231.RestorePriority611+@"
$ErrorActionPreference='Stop'
Import-Module BitsTransfer -ErrorAction Stop
$queue611 = @(Get-BitsTransfer -AllUsers -ErrorAction Stop)
try{Restore-DcPriority611 $queue611}catch{Write-Verbose $_.Exception.Message}
$jobs = @($queue611 | Where-Object {
    $_.DisplayName -eq 'WU Client Download' -and
    $_.JobState -in @('Queued','Connecting','Transferring','TransientError','Transferred','Suspended','Error')
} | ForEach-Object {
    $files = @($_.FileList)
    $total = if ([decimal]$_.BytesTotal -le [long]::MaxValue) { [long]$_.BytesTotal } else { 0 }
    $owned = $false; $ownerError061 = ''
    try { $owned = (Test-DcSystem061 $_.OwnerAccount) } catch { $ownerError061=$_.Exception.Message }
    @{ Id = [string]$_.JobId; Urls = @($files | ForEach-Object { [string]$_.RemoteName })
       Error611 = $(if($_.JobState -eq 'TransientError' -and $_.Error.ErrorCode){'0x'+([int]$_.Error.ErrorCode).ToString('X8')})
       Priority = [string]$_.Priority; Bytes = [long]$_.BytesTransferred; Total = $total; Files = $files.Count
       State = [string]$_.JobState; LocalName = [string]($files | Select-Object -First 1).LocalName
       ModifiedUtc = $_.ModificationTime.ToUniversalTime().ToString('o'); SystemOwned = $owned; OwnerError061 = $ownerError061 }
})
$snapshot = ConvertTo-Json -InputObject $jobs -Depth 4 -Compress
$snapshot
";

  sealed class UpdateObservationTimeout : TimeoutException {
   public readonly bool Bits;
   public UpdateObservationTimeout(string message,bool bits=false) : base(message) {Bits=bits;}
  }

  // This wait only observes an external transfer. Never abort a WUA operation here.
  static bool StalledAfterResume231(ExistingUpdateTransfer item,string root,DateTime now){
   if(!item.SystemOwned||item.Files!=1||item.State!="Queued"||!Guid.TryParse(item.Id,out var id))return false;
   try{
    var mark=new FileInfo(Path.Combine(root,"BitsResume",id.ToString("N")+".attempt"));
    if(!mark.Exists||mark.Length>64||(mark.Attributes&FileAttributes.ReparsePoint)!=0)return false;
    var age=now-mark.LastWriteTimeUtc;
    var effect=TimeSpan.FromMinutes(Math.Max(1,Job?.EffectMinutes234??3));
    if(age<effect||age>effect+TimeSpan.FromMinutes(27))return false;
    var fields=File.ReadAllText(mark.FullName).Split(',');
    return fields.Length==2&&long.TryParse(fields[0],out var bytes)&&bytes==item.Bytes&&
           int.TryParse(fields[1],out var attempt)&&attempt>0;
   }catch(IOException){return false;}catch(UnauthorizedAccessException){return false;}
  }

  // One bounded, read-only snapshot for every package in the current WUA step.
  // Never start another PowerShell process or wait for all WU jobs to vanish.
  static Task<string> probe066;
  static string Probe066(string code,int seconds) {
   if(probe066!=null&&!probe066.IsCompleted)throw new TimeoutException("Предыдущее чтение ещё выполняется");
   probe066=Task.Run<string>(()=>{
    dynamic ps=Shell060();
    try{
     ps.AddScript(code);
     dynamic values=ps.Invoke();
     if(ps.HadErrors||values.Count!=1)throw new IOException("Снимок неполный");
     return (string)values[0].ToString();
    }finally{ps.Dispose();}
   });
   var clock=Stopwatch.StartNew();
   while(!((IAsyncResult)probe066).AsyncWaitHandle.WaitOne(250)){
    if(Cancelled())throw new OperationCanceledException();
    if(clock.Elapsed.TotalSeconds>=seconds)throw new TimeoutException("Истекло время чтения состояния");
   }
   return probe066.GetAwaiter().GetResult();
  }
  static ExistingUpdateTransfer[] transfers066;
  static Stopwatch sampled066;
  static ExistingUpdateTransfer[] ReadUpdateTransfers(string prefix) {
   if(fixtureCom54!=null)return fixtureTransfers54==null?Array.Empty<ExistingUpdateTransfer>():fixtureTransfers54();
   if(sampled066!=null&&sampled066.Elapsed.TotalSeconds<Math.Max(1,Job.SampleSeconds234))return transfers066;
   try{
    State.BitsReads066++;
    var json=Probe066(InspectUpdateTransfers,12);
    transfers066=Json.Deserialize<ExistingUpdateTransfer[]>(json);
    try{WriteJson(prefix+"-bits-observation.json",transfers066);}
    catch(Exception e){Log("Не сохранён снимок BITS · "+e.Message);}
    return transfers066;
   }catch(OperationCanceledException){throw;}
   catch(Exception e){Log("Не удалось прочитать снимок BITS · "+e.Message);return transfers066=null;}
   finally{sampled066=Stopwatch.StartNew();}
  }
  internal static ExistingUpdateTransfer Leader611(ExistingUpdateTransfer[] matches,HashSet<string> urls,string source){
   if(matches==null||matches.Length==0||matches.Any(x=>!Bound066(x,urls,source)))return null;
   if(matches.Length==1)return matches[0];
   var lead=matches.OrderByDescending(x=>x.Bytes).First();
   if(urls.Count!=1||string.IsNullOrEmpty(source)||string.IsNullOrEmpty(lead.LocalName)||
      lead.Total<=lead.Bytes||lead.Bytes<=0||lead.State is not ("Queued" or "Transferring" or "TransientError"))return null;
   var levels=new[]{"Low","Normal","High","Foreground"};
   if(matches.Any(x=>x.Total!=lead.Total||!string.Equals(x.LocalName,lead.LocalName,StringComparison.OrdinalIgnoreCase)||
      !levels.Contains(x.Priority)||Array.IndexOf(levels,x.Priority)>Array.IndexOf(levels,lead.Priority)||
      (x!=lead&&(x.Bytes>=lead.Bytes||x.Id==lead.Id||x.State!="Queued"))))return null;
   return lead;
  }
  static bool Bound066(ExistingUpdateTransfer t,HashSet<string> urls,string source) {
   if(!t.SystemOwned||!Guid.TryParse(t.Id,out var id)||id==Guid.Empty||t.Files!=urls.Count||
      t.Files==0||t.Urls?.Length!=t.Files||t.Bytes<0)return false;
   Uri server=null;
   if(!string.IsNullOrEmpty(source)&&!Uri.TryCreate(source,UriKind.Absolute,out server))return false;
   var seen=new HashSet<string>(StringComparer.Ordinal);
   foreach(string raw in t.Urls){
    if(!Uri.TryCreate(raw,UriKind.Absolute,out var url)||!urls.Contains(url.AbsoluteUri)||!seen.Add(url.AbsoluteUri))return false;
    if(server!=null&&(server.Scheme!=url.Scheme||server.Host!=url.Host||server.Port!=url.Port||
       !url.AbsolutePath.StartsWith("/Content/",StringComparison.OrdinalIgnoreCase)))return false;
   }
   return true;
  }
  static bool Moving066(ExistingUpdateTransfer t)=>t.State=="Transferring"&&(t.Total<=0||t.Bytes<t.Total);
  static bool Grew066(ExistingUpdateTransfer old,ExistingUpdateTransfer next)=>
   old!=null&&old.Id==next.Id&&next.Bytes>old.Bytes;
  static bool AddDownloadUrls(dynamic update, HashSet<string> urls, int depth) {
   if (depth >= 8) return false;
   try {
    dynamic contents = update.DownloadContents;
    if((int)contents.Count>256)return false;
    for (int i = 0; i < Math.Min(256, (int)contents.Count); i++) {
     string url = (string)contents.Item(i).DownloadUrl;
     Uri parsed;
     if (Uri.TryCreate(url, UriKind.Absolute, out parsed) && (parsed.Scheme == "https" || parsed.Scheme == "http"))
      urls.Add(parsed.AbsoluteUri);
     else return false;
    }
    dynamic bundled = update.BundledUpdates;
    if((int)bundled.Count>64)return false;
    for(int i=0;i<(int)bundled.Count;i++)if(!AddDownloadUrls(bundled.Item(i),urls,depth+1))return false;
    return true;
   } catch (Exception ex) { Log("Список URL обновления прочитан частично: " + ex.Message); return false; }
  }

  static bool HasObservedUrl(ExistingUpdateTransfer transfer, HashSet<string> urls) {
   return (transfer.Urls ?? Array.Empty<string>()).Any(url => Uri.TryCreate(url, UriKind.Absolute, out var absolute) && urls.Contains(absolute.AbsoluteUri));
  }

  static bool MatchingQueuedTransfer223(object candidate,string prefix,string wsusSource){
   if(!Uri.TryCreate(wsusSource,UriKind.Absolute,out var server))return false;
   var urls=new HashSet<string>(StringComparer.Ordinal);
   if(!AddDownloadUrls((dynamic)candidate,urls,0)||urls.Count==0)return false;
   var matches=ReadUpdateTransfers(prefix)?.Where(transfer=>HasObservedUrl(transfer,urls)).Take(2).ToArray();
   if(matches==null||matches.Length!=1)return false;
   var match=matches[0];
   return Bound066(match,urls,wsusSource)&&match.Files==1&&match.Bytes>=0&&(match.Total<=0||match.Bytes<match.Total)&&
    match.State is ("Queued" or "TransientError")&&
    Guid.TryParse(match.Id,out var id)&&id!=Guid.Empty&&match.Urls?.Length==1&&
    Uri.TryCreate(match.Urls[0],UriKind.Absolute,out var url)&&url.Scheme==server.Scheme&&url.Host==server.Host&&
    url.Port==server.Port&&url.AbsolutePath.StartsWith("/Content/",StringComparison.OrdinalIgnoreCase);
  }

  static object RefreshObservedUpdate(dynamic session, int source, Guid id, int revision, Stopwatch wait, TimeSpan limit) {
   dynamic search = session.CreateUpdateSearcher();
   search.ServerSelection = source;
   search.Online = false;
   if (source == 1 || source == 0 && State.ManagedSource54 == true) search.IncludePotentiallySupersededUpdates = true;
   State.LocalRefreshes066++;
   var callback = new UpdateCallback();
   string key = "UpdateID='" + id.ToString("D") + "' and RevisionNumber=" + revision;
   dynamic operation = search.BeginSearch("(" + key + " and IsInstalled=0 and IsHidden=0) or (" + key + " and IsInstalled=1)", callback, null);
   try {
    var probe = Stopwatch.StartNew();
    while (!(bool)operation.IsCompleted) {
     if (Cancelled() || wait.Elapsed >= limit || probe.Elapsed >= TimeSpan.FromSeconds(25)) {
      try { operation.RequestAbort(); }
      catch (Exception ex) { Log("WUA не подтвердил запрос отмены проверки: " + ex.Message); }
      if (Cancelled()) return null;
      throw new UpdateObservationTimeout("Результат штатного обновления не подтверждён: проверка кэша Windows Update не завершилась.");
     }
     Thread.Sleep(250);
    }
    dynamic result = search.EndSearch(operation);
    const string unconfirmed = "Результат штатного обновления не подтверждён: ";
    if ((int)result.ResultCode != 2)
     throw new UpdateObservationTimeout(unconfirmed+"локальная проверка WUA завершилась с кодом "+result.ResultCode+".");
    int count069 = (int)result.Updates.Count;
    if (count069 != 1)
     throw new UpdateObservationTimeout(unconfirmed+(count069==0?"ревизия отсутствует в кэше WUA.":"найдено несколько совпадений ревизии в кэше WUA."));
    return result.Updates.Item(0);
   } finally {
    if ((bool)operation.IsCompleted) operation.CleanUp();
    GC.KeepAlive(callback);
   }
  }

  static object ObserveExistingUpdate(dynamic session, object candidate, int source, string prefix,
      Stopwatch wait, bool installerWasBusy, bool inspectDownloads, string wsusSource) {
   try {
    return ObserveExistingUpdateCore(session, candidate, source, prefix, wait, installerWasBusy, inspectDownloads, wsusSource);
   } finally {
    if (State.ManagedBits187 != null) {
     State.ManagedBits187 = null;
     Save();
    }
   }
  }

  static object ObserveExistingUpdateCore(dynamic session, object candidate, int source, string prefix,
      Stopwatch wait, bool installerWasBusy, bool inspectDownloads, string wsusSource) {
   dynamic update = candidate;
   string title = (string)update.Title;
   Guid id = Guid.Parse((string)update.Identity.UpdateID);
   int revision = (int)update.Identity.RevisionNumber;
   var readinessBudget = fixtureCom54!=null&&fixtureTimeout066 ? TimeSpan.Zero : TimeSpan.FromMinutes(Math.Max(1,Job.PackageMinutes234));
   var limit = readinessBudget;
   var maximumTransferWait = TimeSpan.FromHours(Math.Max(1,Job.TransferHours234));
   var urls = new HashSet<string>(StringComparer.Ordinal);
   if(inspectDownloads&&!(bool)update.IsDownloaded&&!AddDownloadUrls(update,urls,0))urls.Clear();
   var watch068=WatchTransfer068(candidate,id.ToString("D"),revision,wsusSource,prefix);
   ExistingUpdateTransfer previous = null;
   DateTime sample = default(DateTime);
   bool refresh = installerWasBusy;
   bool unreadable=false;
   long highWater=-1;
   while (!Cancelled()) {
    dynamic installer = session.CreateUpdateInstaller();
    string stage = "Ожидание установщика Windows Update";
    bool busy = (bool)installer.IsBusy;
    var waitPhase = UpdateWaitPhase.None;
    if (busy) {
     refresh=true;
     try {
      if ((bool)update.IsDownloaded && !(bool)update.IsInstalled) waitPhase = UpdateWaitPhase.Install;
     } catch (System.Runtime.InteropServices.COMException) {
      // The generic installer wait remains visible when the package state cannot be read.
     }
    }
    ExistingUpdateTransfer match = null;
    bool staleTransfer = false;
    if (!busy) {
     bool inspect=inspectDownloads&&!(bool)update.IsDownloaded&&urls.Count>0;
     var transfers=inspect?ReadUpdateTransfers(prefix):Array.Empty<ExistingUpdateTransfer>();
     if(Cancelled())return null;
     var hits=transfers?.Where(t=>HasObservedUrl(t,urls)).ToArray();
     var candidate066=Leader611(hits,urls,State.ManagedSource54==true?wsusSource:"");
     bool same=previous==null||candidate066?.Id==previous.Id;
     bool active=candidate066!=null&&same&&Moving066(candidate066);
     staleTransfer=transfers==null&&previous!=null&&!unreadable;
     unreadable=transfers==null;
     string why=unreadable?"Unreadable":hits.Length>1&&candidate066==null?"Ambiguous":!same?"Changed":candidate066==null?
      (hits.Length==0?"NoMatch":"Unbound"):candidate066.State;
     string key=id.ToString("D")+":"+revision;
     if(inspect){
      State.ObservationKey066=key;
      State.ObservationReason066=why;
      State.ObservationGuid066=candidate066?.Id??previous?.Id??"";
      State.Observation066=key+" · "+why+" · "+(hits==null?"?":hits.Length.ToString())+
       " · "+(candidate066?.Id??previous?.Id??"")+" · "+(candidate066?.Bytes??previous?.Bytes??0);
      if(previous==null||!active)Log("BITS · "+State.Observation066);
     }
     if(wait.Elapsed>=limit&&installerWasBusy)throw new UpdateObservationTimeout("Истёк срок ожидания установщика Windows Update · "+title);
     if(candidate066!=null&&State.ManagedSource54==true)
      State.LastTransfer068=Proof068(candidate066,id.ToString("D"),revision,wsusSource);
     if(!active&&!staleTransfer){
      // A foreign, paused or ambiguous job is not a reason to block WUA.
      // Refresh only on an actual installer/transfer transition, once for this revision.
      if(refresh||previous!=null||candidate066?.State=="Transferred")
       return RefreshObservedUpdate(session,source,id,revision,wait,limit);
      return update;
     }
     if(active){
      match=candidate066;
      if(Grew066(previous,match)&&match.Bytes>highWater){
       State.LastMovementUtc=DateTime.UtcNow.ToString("o");
       var continued=wait.Elapsed+readinessBudget;
       limit=continued<maximumTransferWait?continued:maximumTransferWait;
      }
      highWater=Math.Max(highWater,match.Bytes);
     }
     if(wait.Elapsed>=limit)throw new UpdateObservationTimeout("Ожидание передачи BITS завершено · "+title+" · "+State.Observation066,true);
     stage=staleTransfer?"Скачивание Windows Update · уточняем прогресс · "+title:"Скачивает Windows Update · "+title;
    }
    if (busy && wait.Elapsed >= limit)
     throw new UpdateObservationTimeout("Истекло время ожидания занятого установщика Windows Update. Результат установки не подтверждён.");
    if (State.Stage != stage || State.WaitPhase207 != waitPhase){
     var selected=State.Plan612?.FirstOrDefault(x=>x.Order>0&&x.Id.Equals(id.ToString("D"),StringComparison.OrdinalIgnoreCase)&&x.Revision==revision);
     if(selected!=null)Mark612(selected.Position,busy?"Ожидание установщика":"Скачивание","Инициатор не установлен");
     Stage(stage,waitPhase);
    }
    var now = DateTime.UtcNow;
    if (!staleTransfer) State.ManagedBits187 = State.ManagedSource54 == true && match != null && match.Files==1 && match.Urls?.Length == 1
     ? new ManagedBitsTransfer { Id = match.Id, Error611=match.Error611, UpdateId = id.ToString("D"), Revision = revision,
       Url = match.Urls[0], ObservedUtc = now.ToString("o"), State = match.State, Bytes = match.Bytes, Total = match.Total,
       LocalName = match.LocalName, ModifiedUtc = match.ModifiedUtc, SystemOwned = match.SystemOwned, PolicySource = wsusSource }
     : null;
    if (match != null && match.Total > 0 && match.Bytes >= 0 && match.Bytes <= match.Total) {
     State.Progress = (int)Math.Min(100.0, match.Bytes * 100.0 / match.Total);
     string speed = previous?.Id == match.Id && match.Bytes >= previous.Bytes
      ? " · " + ((match.Bytes - previous.Bytes) / Math.Max(1, (now - sample).TotalSeconds) / 1024).ToString("F1") + " КиБ/с"
      : "";
     State.ActivityMessage = string.Format("BITS · файл: {0:F1} / {1:F1} МиБ ({2:F1} %){3} · снимок {4:HH:mm}", match.Bytes / 1048576.0, match.Total / 1048576.0, match.Bytes * 100.0 / match.Total, speed, now.ToLocalTime());
    } else if (staleTransfer) {
     State.Progress = previous.Total>0 && previous.Bytes>=0 && previous.Bytes<=previous.Total
      ? (int?)(previous.Bytes * 100.0 / previous.Total) : null;
     State.ActivityMessage = string.Format("Последний подтверждённый замер BITS · {0:F1} МиБ · {1:HH:mm}. Чтение снимка повторится.", previous.Bytes / 1048576.0, sample.ToLocalTime());
    } else {
     State.Progress = null;
     State.ActivityMessage = busy ? "Windows не предоставила сведения о пакете и проценте текущей установки."
      : "Прогресс этого пакета не подтверждён. Проверяется готовность обновления в Windows Update.";
    }
    State.LocalRecovery068=watch068!=null&&!staleTransfer&&State.ManagedBits187!=null;
    if(watch068!=null)watch068.Sample(staleTransfer?null:State.ManagedBits187,TimeSpan.FromSeconds(Math.Max(90,Job.SampleSeconds234*2)));
    if (match!=null) { previous = match; sample = now; }
    refresh = true;
    Save();
    var next = wait.Elapsed + (fixtureCom54 == null ? TimeSpan.FromSeconds(Math.Max(1,Job.SampleSeconds234)) : TimeSpan.Zero);
    while (wait.Elapsed < next && !Cancelled()) Thread.Sleep(500);
   }
   return null;
  }

  static string TransferStateLabel(string state) {
   switch (state) {
    case "Queued": return "BITS в очереди";
    case "Connecting": return "BITS подключается";
    case "Suspended": return "BITS приостановлен";
    case "TransientError": return "BITS ожидает повтора после ошибки";
    case "Error": return "ошибка BITS";
    default: return "ожидаем следующий замер BITS";
   }
  }
 }
}
