using System.Windows;
using DomainConsole.Shared;
namespace DomainConsole;
public partial class MainWindow {
 const string PostBootReadinessPhase="После перезагрузки: ожидание готовности";
 static DateTimeOffset? PostBootReadinessDeadline(MaintenancePlan plan){
  if(plan.Done||plan.RecoverySearch230||plan.ObservedReboot203&&!plan.BootFlagsCleared203||plan.Phase!=PostBootReadinessPhase)return null;
  var ready=plan.ReadyAfter!=default?plan.ReadyAfter:
   DateTimeOffset.TryParse(plan.StartedUtc,out var started)?started:DateTimeOffset.MinValue;
  return ready+Limits234.Minutes("ready");
 }
 void NormalizePlan44(MaintenancePlan p){var root=History.FirstOrDefault(j=>j.Id==p.PlanId37)??History.FirstOrDefault(j=>j.Id==p.JobId);if(root!=null&&DateTimeOffset.TryParse(root.Created,out var created)&&(!DateTimeOffset.TryParse(p.StartedUtc,out var started)||created<started)){p.StartedUtc=created.ToString("o");p.DeadlineUtc44=(created+Limits234.Hours("planHours")).ToString("o");}}
 static bool PlanExpired44(MaintenancePlan p,DateTimeOffset now){if(!DateTimeOffset.TryParse(p.StartedUtc,out var start)||start>now.AddMinutes(1))return true;var deadline=start+Limits234.Hours("planHours");if(DateTimeOffset.TryParse(p.DeadlineUtc44,out var saved)&&saved!=start.AddDays(2)&&saved<deadline)deadline=saved;return now>=deadline;}
 void ReconcilePlan44(string host,string id,PollResult data){if(!maintenancePlans.TryGetValue(host,out var p)||p.Done||p.JobId!=id||data.State==null)return;var state=data.State;if(IsCurrentExecution(state.Status)||state.Status=="Queued")return;
  if(p.RecoveryJob230==id){
   p.Done=true;
   p.Phase=state.Status=="Completed"?"Контрольный поиск завершён":"Контрольный поиск остановлен";
   p.Detail=state.ReportRequested?"Запрошен свежий отчёт WSUS":state.Error;
   SaveMaintenance();return;
  }
  if(p.PostBootFallbackJobId==id){FinishPostBootSearch(p,state.Status);SaveMaintenance();return;}
  if(p.Phase==PostBootReadinessPhase)return;
  if(state.Status=="Failed"&&state.SearchSettled230&&state.Ended.Length>0&&p.Install&&AutoServiceEnabled){
   if(p.RecoverySearch230)return;
   p.RecoverySearch230=true;p.SearchAfterBoot49=true;p.VerifyUntil067=DateTimeOffset.UtcNow+Limits234.Minutes("ready");
   p.Phase=state.RebootEvidence?.Required==true?"Ожидается перезагрузка":"Проверка готовности после отмены WUA";
   p.BootUtc=data.BootUtc;p.Next=DateTimeOffset.UtcNow;
   p.Detail="Прежний поиск завершён · проверим установщик и флаги перед контрольным поиском";
   SaveMaintenance();return;
  }
  if(state.StopStatus=="Unconfirmed230"&&InterruptedByBoot(state,data))p.RecoverySearch230=true;
  if(state.Status=="InterventionRequired"&&state.HasUpdateSteps&&InactiveEvidence(data)&&
     (state.Deferred52||InterruptedByBoot(state,data)||state.ExecutorPid37>0&&!string.IsNullOrEmpty(state.ExecutorStarted37)&&DateTimeOffset.TryParse(state.Updated,out var interruptedAt47)&&DateTimeOffset.UtcNow-interruptedAt47>TimeSpan.FromMinutes(2)||!string.IsNullOrEmpty(state.Ended)&&state.Error.StartsWith("DC_INTERRUPTED46:",StringComparison.Ordinal))){
   if(p.RecoveryCheck47)return;
   p.RecoveryCheck47=true;p.Phase="После прерывания: проверка готовности";p.Detail="Исполнитель прерван. После проверки готовности будет выполнен новый поиск; прежняя установка не повторяется вслепую.";p.BootUtc=data.BootUtc;p.ReadyAfter=Settle062(new(){BootUtc=data.BootUtc,CollectedUtc=data.ClientUtc},postReboot.SettleSeconds,DateTimeOffset.UtcNow);p.VerifyUntil067=p.ReadyAfter+Limits234.Minutes("ready");p.Next=p.ReadyAfter;SaveMaintenance();return;
  }
  if(state.Status is "Failed" or "CompletedWithErrors" or "Cancelled" or "InterventionRequired"){p.Done=true;p.Phase=state.Status=="Cancelled"?"Обслуживание остановлено":"Требуется действие";p.Detail=state.Error.Length>0?ConnectionBrief31(state.Error):ComputerRow.StatusText(state.Status);}
  else if(!p.RecheckAfterConnection52&&!UpdateRebootPending203(state)&&(state.Status is "Completed" or "VerifiedAfterReboot")&&state.HasUpdateSteps&&state.UpdateOperationStarted&&state.UpdatesRemaining==0&&state.RebootEvidence?.Required==false){p.Done=true;p.Phase="Обслуживание завершено";p.Detail="Необходимых обновлений по результату клиента нет; флаги перезагрузки отсутствуют. Отчёт WSUS проверяется отдельно.";}
  else {
   p.Next=DateTimeOffset.UtcNow;
   p.Phase=UpdateRebootPending203(state)?"Ожидается перезагрузка":"Проверка результата обслуживания";
   if(p.Phase=="Ожидается перезагрузка"&&DateTimeOffset.TryParse(data.BootUtc,out var boot)&&
      DateTimeOffset.TryParse(state.Ended,out var ended)&&boot<=ended)p.BootUtc=data.BootUtc;
  }
  SaveMaintenance();
 }
 void FinishPostBootSearch(MaintenancePlan plan,string? status){
  plan.Done=true;
  plan.Phase=status is "Completed" or "VerifiedAfterReboot"?"Контрольный поиск завершён":"Обслуживание завершено";
  plan.Detail=status==null?"":ComputerRow.StatusText(status);
 }
 void FinishPlan44(string host,bool persist=true,string? warning=null,bool quiet=false){if(maintenancePlans.TryGetValue(host,out var p)){p.Done=true;p.Next=DateTimeOffset.UtcNow;p.Phase=quiet?"Обслуживание завершено":warning==null?"Обслуживание остановлено пользователем":"Требуется действие";p.Detail=warning??"Автоматическое продолжение прекращено. Переданные задания продолжаются.";foreach(var id in new[]{p.JobId,p.NextJobId}){var job=History.FirstOrDefault(j=>j.Id==id&&j.AutomaticChild31);if(job!=null)foreach(var t in job.Targets.Where(t=>t.Host.Equals(host,StringComparison.OrdinalIgnoreCase)&&t.Status=="Queued"&&t.State==null))t.Status="Cancelled";}var pending=queue.Where(q=>q.Target.Status!="Cancelled").ToList();queue.Clear();foreach(var item in pending)queue.Enqueue(item);if(persist){SaveMaintenance();Save();}if(!quiet)Event31(host,"plan44",p.JobId+(warning==null?"|stopped":"|timeout"),warning==null?"Автоматическое продолжение остановлено":"Истёк срок ожидания обслуживания",warning==null?"Info":"Warning",p.Detail);}}
 async void PlanReset44_Click(object sender,RoutedEventArgs e)=>await Guard(async()=>{var row=Current();if(MessageBox.Show(this,"Завершить сохранённый план только этого компьютера и прекратить автоматическое продолжение? Работающие установки и команды не останавливаются.","План обслуживания",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;FinishPlan44(row.Host);ShowCurrent();RefreshOutcomes();if(!TransportBudget41.Paused){await ReleaseFinishedPlans37(row.Host);}else Notify("План завершён. Для чтения текущего состояния включите опрос.");});
 void RefreshPlan44(string host){if(PlanReset44!=null)PlanReset44.Visibility=maintenancePlans.TryGetValue(host,out var p)&&!p.Done?Visibility.Visible:Visibility.Collapsed;}
}
