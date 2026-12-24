using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using DomainConsole.Shared;

namespace DomainConsole.Agent {
 public sealed class ExistingUpdateTransfer {
  public string Id { get; set; }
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
  const string InspectUpdateTransfers = DomainConsole.Shared.Readiness231.SidScript+@"
Import-Module BitsTransfer -ErrorAction Stop
$jobs = @(Get-BitsTransfer -AllUsers -ErrorAction Stop | Where-Object {
    $_.DisplayName -eq 'WU Client Download' -and
    $_.JobState -in @('Queued','Connecting','Transferring','TransientError','Transferred','Suspended','Error')
} | ForEach-Object {
    $files = @($_.FileList)
    $total = if ([decimal]$_.BytesTotal -le [long]::MaxValue) { [long]$_.BytesTotal } else { 0 }
    $owned = $false; $ownerError061 = ''
    try { $owned = (Test-DcSystem061 $_.OwnerAccount) } catch { $ownerError061=$_.Exception.Message }
    @{ Id = [string]$_.JobId; Urls = @($files | ForEach-Object { [string]$_.RemoteName })
       Bytes = [long]$_.BytesTransferred; Total = $total; Files = $files.Count
       State = [string]$_.JobState; LocalName = [string]($files | Select-Object -First 1).LocalName
       ModifiedUtc = $_.ModificationTime.ToUniversalTime().ToString('o'); SystemOwned = $owned; OwnerError061 = $ownerError061 }
})
$snapshot = ConvertTo-Json -InputObject $jobs -Depth 4 -Compress
[IO.File]::WriteAllText($dcBitsSnapshot, $snapshot, [Text.Encoding]::UTF8)
$snapshot
";

  sealed class UpdateObservationTimeout : TimeoutException {
   public UpdateObservationTimeout(string message) : base(message) {}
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

  static ExistingUpdateTransfer[] ReadUpdateTransfers(string prefix) {
   if (fixtureCom54 != null)
    return fixtureTransfers54 == null ? Array.Empty<ExistingUpdateTransfer>() : fixtureTransfers54();
   var probe = prefix + "-bits-observation";
   var snapshot = FilePath(probe + ".json");
   try {
    File.Delete(snapshot);
    var code = "$dcBitsSnapshot='" + snapshot.Replace("'", "''") + "';\n" + InspectUpdateTransfers;
    if (PowerShell(code, probe, 12000) != 0) return null;
    return Json.Deserialize<ExistingUpdateTransfer[]>(File.ReadAllText(snapshot));
   }
   catch (Exception ex) { Log("Не удалось прочитать снимок BITS: " + ex.Message); return null; }
  }

  static void AddDownloadUrls(dynamic update, HashSet<string> urls, int depth) {
   if (depth >= 8) return;
   try {
    dynamic contents = update.DownloadContents;
    for (int i = 0; i < Math.Min(256, (int)contents.Count); i++) {
     string url = (string)contents.Item(i).DownloadUrl;
     Uri parsed;
     if (Uri.TryCreate(url, UriKind.Absolute, out parsed) && (parsed.Scheme == "https" || parsed.Scheme == "http"))
      urls.Add(parsed.AbsoluteUri);
    }
    dynamic bundled = update.BundledUpdates;
    for (int i = 0; i < Math.Min(64, (int)bundled.Count); i++) AddDownloadUrls(bundled.Item(i), urls, depth + 1);
   } catch (Exception ex) { Log("Список URL обновления прочитан частично: " + ex.Message); }
  }

  static bool HasObservedUrl(ExistingUpdateTransfer transfer, HashSet<string> urls) {
   return (transfer.Urls ?? Array.Empty<string>()).Any(url => Uri.TryCreate(url, UriKind.Absolute, out var absolute) && urls.Contains(absolute.AbsoluteUri));
  }

  static bool MatchingQueuedTransfer223(object candidate,string prefix,string wsusSource){
   if(!Uri.TryCreate(wsusSource,UriKind.Absolute,out var server))return false;
   var urls=new HashSet<string>(StringComparer.Ordinal);
   AddDownloadUrls((dynamic)candidate,urls,0);
   if(urls.Count==0)return false;
   var matches=ReadUpdateTransfers(prefix)?.Where(transfer=>HasObservedUrl(transfer,urls)).Take(2).ToArray();
   if(matches==null||matches.Length!=1)return false;
   var match=matches[0];
   return match.SystemOwned&&match.Files==1&&match.Bytes>=0&&(match.Total<=0||match.Bytes<match.Total)&&
    match.State is ("Queued" or "Suspended" or "TransientError")&&
    Guid.TryParse(match.Id,out var id)&&id!=Guid.Empty&&match.Urls?.Length==1&&
    Uri.TryCreate(match.Urls[0],UriKind.Absolute,out var url)&&url.Scheme==server.Scheme&&url.Host==server.Host&&
    url.Port==server.Port&&url.AbsolutePath.StartsWith("/Content/",StringComparison.OrdinalIgnoreCase);
  }

  static object RefreshObservedUpdate(dynamic session, int source, Guid id, int revision, Stopwatch wait, TimeSpan limit) {
   dynamic search = session.CreateUpdateSearcher();
   search.ServerSelection = source;
   search.Online = false;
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
    if ((int)result.ResultCode != 2 || (int)result.Updates.Count != 1)
     throw new UpdateObservationTimeout("Результат штатного обновления не подтверждён: выбранная ревизия больше не видна однозначно. Повторите проверку обновлений.");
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
   var readinessBudget = TimeSpan.FromMinutes(Math.Max(1,Job.PackageMinutes234));
   var limit = wait.Elapsed + readinessBudget;
   var maximumTransferWait = TimeSpan.FromHours(Math.Max(1,Job.TransferHours234));
   var urls = new HashSet<string>(StringComparer.Ordinal);
   if (inspectDownloads && !(bool)update.IsDownloaded) AddDownloadUrls(update, urls, 0);
   ExistingUpdateTransfer previous = null;
   DateTime sample = default(DateTime);
   bool refresh = installerWasBusy;
   bool sawBackgroundTransfer = false;
   int emptyTransferReads = 0;
   while (!Cancelled()) {
    dynamic installer = session.CreateUpdateInstaller();
    string stage = "Ожидание установщика Windows Update";
    bool busy = (bool)installer.IsBusy;
    var waitPhase = UpdateWaitPhase.None;
    if (busy) {
     emptyTransferReads = 0;
     try {
      if ((bool)update.IsDownloaded && !(bool)update.IsInstalled) waitPhase = UpdateWaitPhase.Install;
     } catch (System.Runtime.InteropServices.COMException) {
      // The generic installer wait remains visible when the package state cannot be read.
     }
    }
    ExistingUpdateTransfer match = null;
    bool staleTransfer = false;
    if (!busy) {
     var transfers = inspectDownloads && !(bool)update.IsDownloaded ? ReadUpdateTransfers(prefix) : Array.Empty<ExistingUpdateTransfer>();
     if (Cancelled()) return null;
     var matches = transfers?.Where(t => HasObservedUrl(t, urls)).Take(2).ToArray();
     bool downloading = matches?.Length > 0 && matches.Any(t => t.State != "Transferred" && (t.Total <= 0 || t.Bytes < t.Total));
     staleTransfer = transfers == null && previous != null;
     if (downloading && matches.Length == 1 && (previous?.Id != matches[0].Id || matches[0].Bytes > previous.Bytes)) {
      var continued = wait.Elapsed + readinessBudget;
      limit = continued < maximumTransferWait ? continued : maximumTransferWait;
     }
     if (downloading && matches.Length==1 && previous?.Id==matches[0].Id && previous.Bytes==matches[0].Bytes &&
         StalledAfterResume231(matches[0],Path.GetDirectoryName(Folder),DateTime.UtcNow))
      throw new UpdateObservationTimeout("Ожидание передачи BITS завершено. После возобновления нет роста байтов. Требуется проверка службы BITS.");
     if (wait.Elapsed >= limit) throw new UpdateObservationTimeout(downloading || staleTransfer
      ? "Ожидание передачи BITS завершено. Проверьте последнее состояние и ошибки выбранной загрузки в фоновой активности."
      : "Истекло время ожидания Windows Update. Результат не подтверждён; проверьте обновления повторно.");
     if (refresh && transfers != null && !downloading) {
      update = RefreshObservedUpdate(session, source, id, revision, wait, limit);
      if (Cancelled()) return null;
     }
     if ((bool)update.IsInstalled || (bool)update.IsDownloaded || !inspectDownloads) return update;
     if (transfers != null && transfers.Length == 0) {
      // Allow the just-finished BITS job to commit its payload to WUA before making a new request.
      // The next sample refreshes the exact update first; an unreadable snapshot is never an empty queue.
      if (!sawBackgroundTransfer) return update;
      if (++emptyTransferReads >= 2) {
       Log("Прежняя передача BITS завершилась. WUA ещё требует пакет; продолжается исходное задание.");
       return update;
      }
     } else {
      emptyTransferReads = 0;
      sawBackgroundTransfer |= transfers != null;
     }
     if (staleTransfer) {
      stage = "Скачивание Windows Update · уточняем прогресс · " + title;
     } else if (matches != null && matches.Length == 1) {
      stage = !downloading ? "BITS завершил передачу · проверяем готовность пакета · " + title
       : matches[0].State == "Transferring" ? "Скачивает Windows Update · " + title
       : "Скачивание Windows Update · " + TransferStateLabel(matches[0].State) + " · " + title;
      if (downloading && matches[0].State == "Queued") waitPhase = UpdateWaitPhase.Download;
      if (matches[0].Files == 1) match = matches[0];
     } else {
      stage = transfers == null ? "Не удалось обновить снимок BITS · " + title : transfers.Length == 0
       ? "Проверяем готовность пакета Windows Update · " + title : "Ожидание других загрузок Windows Update";
     }
    }
    if (busy && wait.Elapsed >= limit)
     throw new UpdateObservationTimeout("Истекло время ожидания занятого установщика Windows Update. Результат установки не подтверждён.");
    if (State.Stage != stage || State.WaitPhase207 != waitPhase) Stage(stage, waitPhase);
    var now = DateTime.UtcNow;
    if (!staleTransfer) State.ManagedBits187 = State.ManagedSource54 == true && match != null && match.Urls?.Length == 1
     ? new ManagedBitsTransfer { Id = match.Id, UpdateId = id.ToString("D"), Revision = revision,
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
    if (!staleTransfer) { previous = match; sample = now; }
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
