using DomainConsole.Shared;
using System.Collections.Concurrent;
using System.Text.Json;

namespace DomainConsole;
internal sealed record Resume068(string Endpoint,string Body,DateTimeOffset Until,string Guid612="",string Update612="");
public sealed partial class RemoteService {
 internal readonly ConcurrentDictionary<string,Resume068> resume068=new(StringComparer.OrdinalIgnoreCase);
 internal readonly ConcurrentDictionary<string,DateTimeOffset> defender611=new(StringComparer.OrdinalIgnoreCase);
 internal string SharedActivity068(TargetRecord target){
  var probe=defender611.TryRemove(Identity40.EndpointKey(target),out var due)&&due>DateTimeOffset.UtcNow?"$dcDefender611=$true\n":"";
  if(Sample255.Request.Value=="BITS · наблюдение")probe="# BITS-FIRST611\n"+probe;
  if(!resume068.TryRemove(target.Host,out var request)||DateTimeOffset.UtcNow>=request.Until||
     request.Endpoint!=Identity40.EndpointKey(target)||TransportBudget41.Paused)return probe+LiveUpdateScript;
  // Only piggyback on an already scheduled observation. The client revalidates
  // both the saved job and the transfer before touching this one GUID.
  return probe+"$result610=$null;$receipt068='';try{$result610=(& {\n"+BitsResumeScript187(request.Body)+
   "\n}|ConvertFrom-Json);$receipt068=$result610.Message}catch{$receipt068=$_.Exception.Message}\n"+
   LiveUpdateScript.Replace("BitsPolicy219=($policyNotes","Receipt068=$receipt068;ReceiptId610=[string]$result610.Id;ReceiptAttempt610=[int]$result610.Attempt;ReceiptBytes610=[long]$result610.Received;BitsPolicy219=($policyNotes");
 }
}
public partial class MainWindow {
 void EndedTransfer068(ComputerRow row,TargetRecord target,LiveUpdateActivity live){
  if(!string.IsNullOrEmpty(live.Receipt068)){
   if(Guid.TryParse(live.ReceiptId610,out var receipt)&&DateTimeOffset.TryParse(live.CollectedUtc,out var when)){
    var key=Identity40.EndpointKey(target);
    var old=bitsAutoRequests187.GetValueOrDefault(row.Host+"|"+receipt);
    if(old==null||old.Sent<when){
     int count=old?.Id==receipt&&old.Bytes==live.ReceiptBytes610&&old.Endpoint==key?old.Count:0;
     bitsAutoRequests187[row.Host+"|"+receipt]=new(receipt,key,live.ReceiptBytes610,Math.Max(count,live.ReceiptAttempt610),when);
     SaveBits069();
    }
   }
   Event31(row.Host,"receipt068",live.CollectedUtc,"Восстановление загрузки BITS","Info",live.Receipt068);
  }
  if(remote.resume068.TryGetValue(row.Host,out var pending)&&pending.Until>DateTimeOffset.UtcNow&&pending.Endpoint==Identity40.EndpointKey(target))return;
  if(!AutoInstallAllowed209()||!downloadSettings231.AutomaticRecovery||live.Downloads.Count==0||
     !live.InstallerRead221||live.InstallerBusy||live.ServicingActive231||live.Jobs.Count>0||live.Limitation.Length>0||
     scenarios215.GetValueOrDefault(row.Host)?.Paused==true||ForeignControl37(row.Host)||ManualPreparationPending(row.Host)||
     !FreshBitsActivity187(live,DateTimeOffset.UtcNow,out var at))return;
  var seen610=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  foreach(var pair in HostJobs39(row.Host).Where(x=>IsWsusJob(x.Job)&&x.Target.State?.LastTransfer068 is {} t&&live.Downloads.Any(d=>d.Id==t.Id))){
   if(!seen610.Add(pair.Target.State!.LastTransfer068!.Id))continue;
   if(StageTransfer610(row,target,live,at,pair))break;
  }
 }
 bool StageTransfer610(ComputerRow row,TargetRecord target,LiveUpdateActivity live,DateTimeOffset at,(RemoteJob Job,TargetRecord Target) pair){
  var state=pair.Target?.State;
  if(state?.LastTransfer068 is not {} proof||state.Status is not ("Failed" or "CompletedWithErrors" or "InterventionRequired")||
     state.Ended.Length==0||state.StopStatus.Length>0||state.RebootRequired||state.ManagedSource54!=true||
     state.Id!=pair.Job.Id||!CurrentEndpoint(pair.Target!)||!CurrentIdentity(pair.Target!)||
     !Guid.TryParse(proof.Id,out var id)||!Guid.TryParse(proof.UpdateId,out _)||proof.Revision<1||
     !DateTimeOffset.TryParse(proof.ObservedUtc,out var seen)||seen>at||at-seen>TimeSpan.FromHours(72))return false;
  var item=live.Downloads.FirstOrDefault(x=>x.Id==proof.Id);
  if(item==null||state.Plan612?.Any(x=>x.StartedInstall&&Same612(x.Transfer,item.Id))==true||
     HostJobs39(row.Host).Any(x=>CurrentIdentity(x.Target)&&CurrentEndpoint(x.Target)&&x.Target.State?.Plan612?.Any(p=>
      p.StartedInstall&&Same612(p.Transfer,item.Id)&&p.Key()==WsusInstallScope209.UpdateKey(proof.UpdateId,proof.Revision))==true)||
     item.State is not ("Queued" or "Transferring" or "TransientError")||
     BitsPolicyBlocked219(item)||
     !Leader611(item,live)||item.RemoteName!=proof.Url||item.LocalName!=proof.LocalName||item.Total!=proof.Total||
     item.Received<proof.Bytes||live.PolicySource!=proof.PolicySource||
     !bits187.TryGetValue(BitsKey187(row.Host,id),out var sample)||sample.Seen!=at||sample.Gap234)return false;
  string endpoint=Identity40.EndpointKey(target);
  bool retry611=item.State=="TransientError"&&item.Code=="0x80200010"&&sample.Speed==0&&
   !(bitsAutoRequests187.TryGetValue(row.Host+"|"+id,out var sent611)&&sent611.Endpoint==endpoint&&sent611.Bytes==item.Received);
  if(!retry611&&(sample.Samples<Limits234.Get("samples")||at-sample.Changed<TimeSpan.FromMinutes(Math.Clamp(downloadSettings231.NoMovementMinutes,5,180))))return false;
  if(RecoveryWaiting610(row,endpoint,id,item.Received,at))return false;
  string body=JsonSerializer.Serialize(new{item.Id,item.State,item.Received,item.Total,item.RemoteName,item.LocalName,item.ModifiedUtc,
   downloadSettings231.Foreground611,downloadSettings231.LowerDuplicate611,live.PolicySource,Proof=proof,Operation=state.Id,Automatic=true,Network611=retry611,Ended068=true,Owner068=RemoteService.ConsoleId37,At068=at});
  remote.resume068[row.Host]=new(endpoint,body,at.AddSeconds(90),proof.Id,WsusInstallScope209.UpdateKey(proof.UpdateId,proof.Revision));
  return true;

 }
}
