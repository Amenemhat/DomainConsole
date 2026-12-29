using DomainConsole.Shared;
using System.Collections.Concurrent;
using System.Text.Json;

namespace DomainConsole;
internal sealed record Resume068(string Endpoint,string Body,DateTimeOffset Until);
public sealed partial class RemoteService {
 internal readonly ConcurrentDictionary<string,Resume068> resume068=new(StringComparer.OrdinalIgnoreCase);
 internal string SharedActivity068(TargetRecord target){
  if(!resume068.TryRemove(target.Host,out var request)||DateTimeOffset.UtcNow>=request.Until||
     request.Endpoint!=Identity40.EndpointKey(target)||TransportBudget41.Paused)return LiveUpdateScript;
  // Only piggyback on an already scheduled observation. The client revalidates
  // both the saved job and the transfer before touching this one GUID.
  return "$receipt068='';try{$receipt068=(& {\n"+BitsResumeScript187(request.Body)+
   "\n}|ConvertFrom-Json).Message}catch{$receipt068=$_.Exception.Message}\n"+
   LiveUpdateScript.Replace("BitsPolicy219=($policyNotes","Receipt068=$receipt068;BitsPolicy219=($policyNotes");
 }
}
public partial class MainWindow {
 void EndedTransfer068(ComputerRow row,TargetRecord target,LiveUpdateActivity live){
  if(remote.resume068.TryRemove(row.Host,out var unused)&&unused.Endpoint==Identity40.EndpointKey(target))
   {bitsAutoRequests187.Remove(row.Host);SaveBits069();}
  if(!string.IsNullOrEmpty(live.Receipt068))
   Event31(row.Host,"receipt068",live.CollectedUtc,"Восстановление загрузки BITS","Info",live.Receipt068);
  if(!AutoInstallAllowed209()||!downloadSettings231.AutomaticRecovery||live.Downloads.Count==0||
     !live.InstallerRead221||live.InstallerBusy||live.ServicingActive231||live.Jobs.Count>0||live.Limitation.Length>0||
     scenarios215.GetValueOrDefault(row.Host)?.Paused==true||ForeignControl37(row.Host)||ManualPreparationPending(row.Host)||
     !FreshBitsActivity187(live,DateTimeOffset.UtcNow,out var at))return;
  var pair=HostJobs39(row.Host).FirstOrDefault(x=>IsWsusJob(x.Job));
  var state=pair.Target?.State;
  if(state?.LastTransfer068 is not {} proof||state.Status is not ("Failed" or "CompletedWithErrors" or "InterventionRequired")||
     state.Ended.Length==0||state.StopStatus.Length>0||state.RebootRequired||state.ManagedSource54!=true||
     state.Id!=pair.Job.Id||!CurrentEndpoint(pair.Target!)||!CurrentIdentity(pair.Target!)||
     !Guid.TryParse(proof.Id,out var id)||!Guid.TryParse(proof.UpdateId,out _)||proof.Revision<1||
     !DateTimeOffset.TryParse(proof.ObservedUtc,out var seen)||seen>at||at-seen>TimeSpan.FromHours(72))return;
  var item=live.Downloads.FirstOrDefault(x=>x.Id==proof.Id);
  if(item==null||item.State is not ("Queued" or "Transferring" or "TransientError")||
     item.Code.Equals("0x80200010",StringComparison.OrdinalIgnoreCase)||BitsPolicyBlocked219(item)||
     !WsusBits187(item,live)||item.RemoteName!=proof.Url||item.LocalName!=proof.LocalName||item.Total!=proof.Total||
     item.Received<proof.Bytes||live.PolicySource!=proof.PolicySource||
     !bits187.TryGetValue(BitsKey187(row.Host,id),out var sample)||sample.Seen!=at||sample.Gap234||
     sample.Samples<Limits234.Get("samples")||at-sample.Changed<TimeSpan.FromMinutes(Math.Clamp(downloadSettings231.NoMovementMinutes,5,180)))return;
  string endpoint=Identity40.EndpointKey(target);
  if(bitsAutoRequests187.TryGetValue(row.Host,out var previous)&&previous.Id==id&&previous.Endpoint==endpoint&&previous.Bytes>=item.Received&&
     (previous.Final||previous.Count>=2||!string.IsNullOrEmpty(live.Receipt068)||at-previous.Sent<TimeSpan.FromMinutes(15))){
   if(!string.IsNullOrEmpty(live.Receipt068)){bitsAutoRequests187[row.Host]=previous with {Final=true};SaveBits069();}
   return;
  }
  string body=JsonSerializer.Serialize(new{item.Id,item.State,item.Received,item.Total,item.RemoteName,item.LocalName,item.ModifiedUtc,
   live.PolicySource,Proof=proof,Operation=state.Id,Automatic=true,Ended068=true,Owner068=RemoteService.ConsoleId37,At068=at});
  remote.resume068[row.Host]=new(endpoint,body,at.AddSeconds(90));
  bitsAutoRequests187[row.Host]=new(id,endpoint,item.Received,previous?.Id==id&&previous.Bytes==item.Received?previous.Count+1:1,at);
  SaveBits069();
 }
}
