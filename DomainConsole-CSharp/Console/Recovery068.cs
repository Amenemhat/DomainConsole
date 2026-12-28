using DomainConsole.Shared;
using System.Collections.Concurrent;
using System.Text.Json;

namespace DomainConsole;

internal sealed record Release068(string Identity,string Plan,string Job,string Evidence);
public sealed partial class RemoteService {
 internal readonly ConcurrentDictionary<string,Release068> pending068=new(StringComparer.OrdinalIgnoreCase);
 internal static string Inline068(Release068? pending,bool receipt=false){
  // Same scoped script under the client mutex for deployment, explicit
  // release and the next ordinary contact with a retired plan.
  var args="$inline068=$true;$owner068="+PowerShellBridge.Literal(ConsoleId37)+
    ";$pick068="+PowerShellBridge.Literal(pending?.Job??"")+
    ";$plan068="+PowerShellBridge.Literal(pending?.Plan??"")+
    ";$done068="+(pending==null?"$false":"$true")+";\n";
  var script="& {\n"+args+ControlScript56(true)+"\n}\n";
  return receipt?script:"$null="+script;
 }
 async Task<bool> ReleaseScoped068(TargetRecord target,string plan,string id){
  if(!Guid.TryParseExact(plan,"D",out _)||!Guid.TryParseExact(id,"D",out _))return false;
  using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(30));
  var request=new Release068(target.ConnectionIdentity,plan,id,"");
  var script=Inline068(request,true);
  var raw=await PowerShellBridge.Execute(Invoke(ConnectionStore.Capture(target),script),timeout.Token);
  if(string.IsNullOrWhiteSpace(raw))throw new InvalidOperationException("Состав плана или владелец изменился. Резервации сохранены.");
  using var json=JsonDocument.Parse(raw);
  var result=json.RootElement;
  if(!result.TryGetProperty("Plan",out var after))return result.GetProperty("Rows").GetArrayLength()==0;
  if(after.GetString()!=plan)return true;
  var reason="Не подтверждено завершение задания "+id;
  foreach(var row in result.GetProperty("Rows").EnumerateArray()){
   if(row.GetProperty("Id").GetString()!=id)continue;
   reason+=" · "+row.GetProperty("Reason068")+" · "+row.GetProperty("Status")+" · исполнителей "+row.GetProperty("Processes").GetArrayLength()+
    " · задач "+row.GetProperty("Tasks").GetArrayLength()+" · восстановление "+row.GetProperty("Restore");
  }
  throw new InvalidOperationException(reason);
 }
}
public partial class MainWindow {
 void CompleteRelease068(MaintenancePlan p){
  p.Released37=true;p.AwaitControl067=default;p.ReleaseAttempts063=0;p.ReleaseError068="";
  remote.pending068.TryRemove(p.Host,out _);
  if(statusLimitations.TryGetValue(p.Host,out var note)&&note.StartsWith("Освобождение плана"))statusLimitations.Remove(p.Host);
  if(!p.Done&&p.RecoveryCheck47)Retire067(p,DateTimeOffset.UtcNow,"Прежняя резервация освобождена.");
  SaveMaintenance();
 }
 void PlanReceipt068(string host,string id,string? plan,bool empty){
  if(!maintenancePlans.TryGetValue(host,out var p)||p.JobId!=id||p.Released37||
     !empty||p.PlanId37!=plan||(!p.Done&&!p.RecoveryCheck47))return;
  CompleteRelease068(p);
 }
 void Park068(MaintenancePlan p,DateTimeOffset now){
  if(p.AwaitControl067==default)p.AwaitControl067=now;
  if(Guid.TryParseExact(p.PlanId37,"D",out _)&&Guid.TryParseExact(p.JobId,"D",out _)&&p.Identity.Length>0)
   remote.pending068[p.Host]=new(p.Identity,p.PlanId37,p.JobId,p.ReleaseEvidence068);
 }
}
public sealed partial class MaintenancePlan {
 public string ReleaseEvidence068 {get;set;}="";
 public string ReleaseError068 {get;set;}="";
}
