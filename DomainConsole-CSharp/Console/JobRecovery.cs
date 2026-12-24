using DomainConsole.Shared;
namespace DomainConsole;
public partial class MainWindow {
 void CompleteLocalCancellation(string host,string id,string message){var job=History.FirstOrDefault(j=>j.Id==id);var target=job?.Targets.FirstOrDefault(t=>t.Host.Equals(host,StringComparison.OrdinalIgnoreCase));if(job==null||target==null)return;target.Status="Cancelled";target.State=target.State==null?new():Store.Clone(target.State);target.State.Id=id;target.State.Status="Cancelled";target.State.Stage="Отмена подтверждена";target.State.Ended=DateTimeOffset.UtcNow.ToString("o");target.State.Updated=target.State.Ended;target.Output="## Отмена задания\n"+message+(target.Output.Length>0?"\n\n## Сохранённые данные до отмены\n"+target.Output:"");Sync(job);Save();if((ComputerGrid.SelectedItem as ComputerRow)?.Host.Equals(host,StringComparison.OrdinalIgnoreCase)==true)ShowCurrent();}
 internal static string? PreparationFailure062(string message){
  const string key="DC_PREPARE062|";
  int i=message.IndexOf(key,StringComparison.Ordinal);
  if(i>=0)return "Не удалось подготовить SYSTEM · "+message[(i+key.Length)..].Split('\n')[0].Trim();
  return message.Contains("Обновление общего исполнителя не подтверждено. Запуск не выполнялся.",StringComparison.Ordinal)
   ?"Обновление общей задачи SYSTEM отклонено до запуска. Проверьте состояние задачи и версию агента.":null;
 }
 readonly Dictionary<string,string> repaired062=new(Store.Read("repaired062.json",new Dictionary<string,string>()),StringComparer.OrdinalIgnoreCase);
 void ReleasePreparation062(string host){
  var latest=HostJobs39(host).FirstOrDefault(x=>IsWsusJob(x.Job)&&CurrentIdentity(x.Target)&&CurrentEndpoint(x.Target)&&x.Target.Status is not ("Cancelled" or "LaunchRejected"));
  if(latest.Target?.State?.Stage!="Подготовка SYSTEM")return;
  repaired062[host]=latest.Job.Id;QueueWrite236("repaired062.json",repaired062);
 }
 bool BlockReplay062(string host){
  var latest=HostJobs39(host).FirstOrDefault(x=>IsWsusJob(x.Job)&&CurrentIdentity(x.Target)&&CurrentEndpoint(x.Target)&&x.Target.Status is not ("Cancelled" or "LaunchRejected"));
  return latest.Target?.State?.Stage=="Исполнение не подтверждено"||
   latest.Target?.State?.Stage=="Подготовка SYSTEM"&&repaired062.GetValueOrDefault(host)!=latest.Job.Id;
 }
 public static bool InactiveEvidence(PollResult data)=>!data.AgentAlive&&(data.TaskState is "Ready" or "Disabled" or "Missing" or "SharedIdle" or "SharedOther" or "NoReceipt");
 public static bool InterruptedByBoot(RemoteState state,PollResult data)=>InactiveEvidence(data)&&DateTimeOffset.TryParse(data.BootUtc,out var boot)&&DateTimeOffset.TryParse(state.Started,out var start)&&boot>start;
 public static void ReconcileMissing(PollResult data,RemoteJob job,DateTimeOffset now){
  if(data.State!=null||!InactiveEvidence(data)||!DateTimeOffset.TryParse(job.Created,out var created)||now-created<TimeSpan.FromMinutes(2))return;
  data.State=new(){Id=job.Id,Status="InterventionRequired",Stage="Исполнение не подтверждено",Started="",Ended=now.ToString("o"),Updated=now.ToString("o"),Error="Запуск не подтверждён. Нет результата и процесса этого задания. "+(data.TaskState.StartsWith("Shared")?"Общая задача SYSTEM не подтверждает запуск этого ID.":data.TaskState=="NoReceipt"?"Нет подтверждения передачи.":"Планировщик · "+data.TaskState+".")+" Проверьте историю перед ручным повтором."};
 }
}
