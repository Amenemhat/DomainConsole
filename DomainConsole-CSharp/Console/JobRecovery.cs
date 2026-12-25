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
 static string Family063(RemoteJob job){
  if(job.Steps.Any(s=>s.Kind=="BitsRestart219"))return "bits";
  if(job.Steps.Any(s=>s.Kind=="ReportRecovery"))return "recovery";
  if(job.Steps.Any(s=>s.Kind==ReportStep217))return "report";
  if(job.Steps.Any(s=>s.Kind is "UpdateScan" or "Updates"))return "updates";
  return job.Steps.FirstOrDefault()?.Kind??"";
 }
 (RemoteJob Job,TargetRecord Target) Latest063(string host,string family)=>HostJobs39(host)
   .FirstOrDefault(x=>IsWsusJob(x.Job)&&Family063(x.Job)==family&&CurrentIdentity(x.Target)&&CurrentEndpoint(x.Target)&&x.Target.Status is not ("Cancelled" or "LaunchRejected"));
 bool ResolvedSystem064(ComputerRow row)=>row.JobId.Length>0&&row.Target.State?.Stage=="Подготовка SYSTEM"&&
  (repaired062.GetValueOrDefault(row.Host)==row.JobId||repaired062.Any(p=>p.Value==row.JobId&&p.Key.StartsWith(row.Host+"|",StringComparison.OrdinalIgnoreCase)));
 internal void ConfirmAgent064(TargetRecord target,DateTimeOffset started){
  if(closing||!CurrentIdentity(target)||!CurrentEndpoint(target))return;
  if(HostJobs39(target.Host).Any(x=>x.Target.State?.Stage=="Подготовка SYSTEM"&&DateTimeOffset.TryParse(x.Target.State.Ended,out var at)&&at>started))return;
  if(!new[]{"updates","report","recovery","bits"}.Any(f=>Latest063(target.Host,f).Target?.State?.Stage=="Подготовка SYSTEM"&&BlockReplay062(target.Host,f)))return;
  ReleasePreparation062(target.Host);
  if((ComputerGrid.SelectedItem as ComputerRow)?.Host==target.Host)ShowCurrent();
  RefreshOutcomes();
 }
 void ReleasePreparation062(string host){
  foreach(string family in new[]{"bits","recovery","report","updates"}){
   var latest=Latest063(host,family);
   if(latest.Target?.State?.Stage=="Подготовка SYSTEM")repaired062[host+"|"+family]=latest.Job.Id;
  }
  QueueWrite236("repaired062.json",repaired062);
 }
 bool BlockReplay062(string host,string family="updates"){
  var latest=Latest063(host,family);
  return latest.Target?.State?.Stage=="Исполнение не подтверждено"||
   latest.Target?.State?.Stage=="Подготовка SYSTEM"&&repaired062.GetValueOrDefault(host+"|"+family)!=latest.Job.Id&&repaired062.GetValueOrDefault(host)!=latest.Job.Id;
 }
 public static bool InactiveEvidence(PollResult data)=>!data.AgentAlive&&(data.TaskState is "Ready" or "Disabled" or "Missing" or "SharedIdle" or "SharedOther" or "NoReceipt");
 public static bool InterruptedByBoot(RemoteState state,PollResult data)=>InactiveEvidence(data)&&DateTimeOffset.TryParse(data.BootUtc,out var boot)&&DateTimeOffset.TryParse(state.Started,out var start)&&boot>start;
 public static void ReconcileMissing(PollResult data,RemoteJob job,DateTimeOffset now){
  if(data.State!=null||!InactiveEvidence(data)||!DateTimeOffset.TryParse(job.Created,out var created)||now-created<TimeSpan.FromMinutes(2))return;
  data.State=new(){Id=job.Id,Status="InterventionRequired",Stage="Исполнение не подтверждено",Started="",Ended=now.ToString("o"),Updated=now.ToString("o"),Error="Запуск не подтверждён. Нет результата и процесса этого задания. "+(data.TaskState.StartsWith("Shared")?"Общая задача SYSTEM не подтверждает запуск этого ID.":data.TaskState=="NoReceipt"?"Нет подтверждения передачи.":"Планировщик · "+data.TaskState+".")+" Проверьте историю перед ручным повтором."};
 }
}
