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
  // RememberBits already tracks every GUID in this sample. The host summary
  // is for presentation only and never authorizes intervention.
  var transfers=live.Downloads.Where(d=>ObservedTransfer219(d)&&WsusBits187(d,live)).ToArray();
  if(transfers.Length!=1){
   if(transfers.Length>1)observedBits219.Remove(row.Host);
   return;
  }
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
   live.Downloads.All(n=>n.Id!=d.Id||n.State=="Transferred")).ToArray();
  if(ended.Length==0)return;
  // A GUID disappearing isn't a Windows Update failure. Let the active plan or
  // next server report supply evidence; never schedule another client search.
  string ids=string.Join(", ",ended.Select(d=>d.Id).Distinct().Order());
  observedBits219.Remove(row.Host);
  bitsPolls219.Remove(row.Host);
  QueueWrite236(BitsRecoveryFile219,observedBits219);
  Event31(row.Host,"bits-handoff066",ids,"Изменение очереди BITS","Info",
   "Передачи больше не активны · "+ids+" · результат уточнит текущее задание или отчёт WSUS");
  ResourceReleased234();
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
  // No dedicated WinRM sweep. Activity samples are shared with normal client
  // polling. Verified agent-owned recovery is handled by MaybeRecoverJobDownload187.
  await Task.CompletedTask;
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
  if(bits.TrackingOnly231)return "";
  if(bits.NeedsAttention)return bits.Detail;
  if(bits.SearchQueued)return "";
  var next=bitsPolls219.GetValueOrDefault(row.Host);
  var check=bits.VerifyAfter>now?bits.VerifyAfter:next;
  return bits.Detail+(check>now?" · проверка "+ScenarioTime215(check):" · ожидается свежий снимок");
 }

}
