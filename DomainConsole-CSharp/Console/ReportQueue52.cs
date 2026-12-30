using System.Windows;
using DomainConsole.Shared;
namespace DomainConsole;

public sealed class QueueEvidence52 {
 public string Endpoint {get;set;}=""; public string Server {get;set;}=""; public string ReportUtc {get;set;}="";
 public ClientReportProbe Snapshot {get;set;}=new();
}
public partial class MainWindow {
 readonly HashSet<string> pendingReportRepairs52=new(StringComparer.OrdinalIgnoreCase);
 readonly Dictionary<string,QueueEvidence52> queueEvidence52=new(Store.Read("report-queue52.json",new Dictionary<string,QueueEvidence52>()),StringComparer.OrdinalIgnoreCase);
 static bool CompleteQueue52(ClientReportProbe p)=>p.QueueError.Length==0&&p.Queues.Count==2&&p.Queues.All(q=>q.Files>=0&&q.Bytes>=0)&&p.Queues.Select(q=>q.Name).ToHashSet(StringComparer.OrdinalIgnoreCase).SetEquals(new[]{"EventCache","EventCache.v2"});
 static string QueueHint52(ClientReportProbe p)=>"Очередь отчётности · "+(CompleteQueue52(p)?p.Queues.Sum(q=>(long)q.Files)+" файлов · "+p.Queues.Sum(q=>q.Bytes)+" байт":"Неизвестно: проверка неполная")+"\nПроверено: "+Display36.Date(p.CollectedUtc)+(p.QueueError.Length>0?"\n"+p.QueueError:"");
 void RememberQueue52(TargetRecord target,WsusReport report,ClientReportProbe probe){queueEvidence52[target.Host]=new(){Endpoint=Identity40.EndpointKey(target),Server=OverviewServer,ReportUtc=report.LastReportedUtc,Snapshot=probe};Store.Write("report-queue52.json",queueEvidence52);}
 QueueEvidence52? CurrentQueue52(ComputerRow row)=>queueEvidence52.TryGetValue(row.Host,out var q)&&q.Endpoint==Identity40.EndpointKey(ConnectionStore.Capture(row.Target))&&q.Server==OverviewServer?q:null;
 Criterion45 QueueCriterion52(ComputerRow row,Criterion45 criterion,WsusReport? report,bool afterReboot=false){
  if(afterReboot)return criterion;
  var currentWait61=CurrentReportWait61(row.Host);
  var evidence=CurrentQueue52(row);var recovery=reportRecoveries.GetValueOrDefault(row.Host);if(recovery!=null&&(recovery.Server!=OverviewServer||!CurrentEndpoint(recovery.Target)||!CurrentIdentity(recovery.Target)))recovery=null;
  string expectedAfter=recovery!=null&&recovery.JobId.Length>0?History.FirstOrDefault(j=>j.Id==recovery.JobId)?.Targets.FirstOrDefault(t=>t.Host.Equals(row.Host,StringComparison.OrdinalIgnoreCase))?.State?.Started??recovery.CreatedUtc:evidence?.ReportUtc??"";
  bool fresh=report!=null&&expectedAfter.Length>0&&Criteria45.Newer(report.LastReportedUtc,expectedAfter);
  string hint=evidence==null?"Очередь отчётности: Неизвестно · диагностика не получена":QueueHint52(evidence.Snapshot);
  if(currentWait61 is { } waiting)hint+="\n"+(ReportWaitExpired61(waiting)?"Отчёт задерживается":"Ожидаем отчёт в течение 10 минут · осталось "+Math.Max(0,(int)(waiting.Until-DateTimeOffset.UtcNow).TotalMinutes)+" мин")+" · срок: "+Display36.Date(waiting.Until.ToString("o"));
  if(fresh&&!(currentWait61!=null))return criterion with{Hint52=hint};
  bool delayed54=currentWait61 is { } wait54&&ReportWaitExpired61(wait54);
  bool recommended=report!=null&&evidence!=null&&(ReportRecoveryPolicy30.Recommended(evidence.Snapshot,report,ReportAgeHours(),DateTimeOffset.UtcNow)||delayed54&&CompleteQueue52(evidence.Snapshot)&&evidence.Snapshot.Queues.Sum(q=>(long)q.Files)>0);
  bool recovering=recovery!=null&&!recovery.Done;
  string phase=recovering?recovery!.Phase:recommended?"Очередь отчётности требует восстановления":currentWait61 is { } pending54?ReportWaitExpired61(pending54)?"Отчёт задерживается":"Ожидается новый отчёт (до 10 минут)":recovery is {Done:true}&&recovery.Phase=="Очередь проверена; ожидается новый отчёт"?recovery.Phase:evidence!=null&&(!CompleteQueue52(evidence.Snapshot)||evidence.Snapshot.QueueError.Length>0)?"Причина задержки отчёта не установлена":"";
  if(phase.Length==0)return criterion with{Hint52=hint,Diagnose54=evidence!=null&&!CompleteQueue52(evidence.Snapshot)};
  var checks=criterion.Checks.ToList();checks.Add(new(hint,"Info","Info"));
  if(recovering&&recovery!.Detail.Length>0)checks.Add(new(recovery.Detail,"Info","Info"));
  bool busy=History.Any(j=>IsWsusJob(j)&&j.Targets.Any(t=>t.Host.Equals(row.Host,StringComparison.OrdinalIgnoreCase)&&ActiveTarget(t)));
  return criterion with{Text="Отчёт WSUS · "+phase,Diagnose54=delayed54&&(evidence==null||!CompleteQueue52(evidence.Snapshot)),Glyph=delayed54?"Warning":(currentWait61!=null)?"Info":criterion.Glyph,Tone=recommended||delayed54?"Warning":(currentWait61!=null)?"Info":criterion.Tone,Checks=checks,Hint52=hint,Repair52=recommended&&!recovering&&!busy&&!ReportRepairBusy52(row)&&!LostObservation51(row.Host)&&RebootReason(row).Length==0};
 }
 static CommandStep QueueVerifyStep52()=>new(){Kind="ReportQueueVerify",Name="Проверка очереди после восстановления",Code="$ErrorActionPreference='Stop';$raw=& {\n"+RemoteService.ReportQueueScript+"\n};$q=$raw|ConvertFrom-Json -ErrorAction Stop;if($q.QueueError -or @($q.Queues).Count -ne 2 -or @($q.Queues|Where-Object {$_.Name -eq 'EventCache'}).Count -ne 1 -or @($q.Queues|Where-Object {$_.Name -eq 'EventCache.v2'}).Count -ne 1){throw 'Очередь после восстановления прочитана не полностью.'};$q.Queues|ForEach-Object {if($_.Files -lt 0 -or $_.Bytes -lt 0){throw 'Размер очереди не подтверждён.'};$_.Name+': '+$_.Files+' файлов, '+$_.Bytes+' байт'};'Очередь проверена; получение отчёта подтверждается отдельно сервером.'"};
 async void RecoverReport52_Click(object sender,RoutedEventArgs e)=>await Guard(()=>RecoverReport52(true));
 bool ReportRepairBusy52(ComputerRow row)=>pendingReportRepairs52.Contains(Identity40.EndpointKey(ConnectionStore.Capture(row.Target)))||History.Any(j=>j.Steps.Any(s=>s.Kind is "ReportRecovery" or "ReportQueueVerify")&&j.Targets.Any(t=>t.Host.Equals(row.Host,StringComparison.OrdinalIgnoreCase)&&ActiveTarget(t)));
 async Task RecoverReport52(bool focusOnly){
  var focused=ComputerGrid.SelectedItem as ComputerRow;
  var marked=focusOnly?new List<ComputerRow>():Selected();
  var possible=TargetConfirmation.DirectTargets(focused,marked);
  if(possible==null){
   possible=TargetConfirmation.ResolveTargets(focused,marked,true);
   if(focused!=null&&!possible.Contains(focused))possible.Add(focused);
  }
  if(possible.Count==0)throw new InvalidOperationException("Выберите компьютер или отметьте цели.");
  if(possible.All(ReportRepairBusy52)){Notify("Восстановление отчётности уже подготавливается или выполняется. Повтор не создан.");return;}
  var keys=possible.Select(r=>Identity40.EndpointKey(ConnectionStore.Capture(r.Target))).Distinct(StringComparer.OrdinalIgnoreCase).Where(k=>!pendingReportRepairs52.Contains(k)).ToList();foreach(var key in keys)pendingReportRepairs52.Add(key);
  try{ReadWsus();MicrosoftBox.IsChecked=false;RebootBox.IsChecked=false;await Submit(new(){new(){Name="Восстановление очереди отчётности",Kind="ReportRecovery",Code=DeliveryScripts.Recovery},QueueVerifyStep52(),new(){Name="WSUS · проверка и запрос свежего отчёта",Kind="UpdateScan"}},"WSUS",focusOnly:focusOnly);}finally{foreach(var key in keys)pendingReportRepairs52.Remove(key);}
 }
}
