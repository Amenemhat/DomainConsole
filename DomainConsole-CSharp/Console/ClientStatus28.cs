using System.Windows.Media;
using DomainConsole.Shared;
namespace DomainConsole;
public partial class MainWindow {
 readonly List<TargetRecord> adActivity=Store.Read("ad-activity.json",new List<TargetRecord>());
 readonly Dictionary<string,string> readOutcome45=new(StringComparer.OrdinalIgnoreCase);
 readonly HashSet<string> forced255=new(StringComparer.OrdinalIgnoreCase);
 readonly Dictionary<string,Task<RebootSnapshot?>> statusReads=new(StringComparer.OrdinalIgnoreCase);
 readonly Dictionary<string,string> statusLimitations=new(StringComparer.OrdinalIgnoreCase);
 Task<RebootSnapshot?> ReadClientStatus(ComputerRow row,CancellationToken token=default,bool force=false){if(PollingControl43.BackgroundPaused56){readOutcome45[row.Host]="Опрос выключен";return Task.FromResult<RebootSnapshot?>(null);}if(!force&&Returning062(row.Host)){readOutcome45[row.Host]="Ожидаем возвращения после перезагрузки";return Task.FromResult<RebootSnapshot?>(null);}if(!force&&LostObservation51(row.Host)){readOutcome45[row.Host]="Связь потеряна; ожидается проверка доступности";return Task.FromResult<RebootSnapshot?>(null);}if(statusReads.TryGetValue(row.Host,out var pending)&&(!force||RemoteService.Collecting255(ConnectionStore.Capture(row.Target))||forced255.Contains(row.Host)))return pending;if(!force&&(!RemoteService.SnapshotDue42(ConnectionStore.Capture(row.Target))||!ReadDue34(row.Host+"|флаги и аптайм"))){readOutcome45[row.Host]="Отложено: защитная пауза сборщика";return Task.FromResult<RebootSnapshot?>(null);}
  if(!force&&rebootSnapshots.TryGetValue(row.Host,out var cached)&&DateTimeOffset.TryParse(cached.UptimeReceivedUtc,out var at)&&DateTimeOffset.UtcNow>=at&&DateTimeOffset.UtcNow-at<Limits234.Seconds("cache")&&cached.UptimeSeconds.HasValue&&ConnectionFresh(row.Host)){readOutcome45[row.Host]="Кэш: недавняя успешная проверка";return Task.FromResult<RebootSnapshot?>(cached);}
  return TrackStatus255(row,token,force);
 }
 Task<RebootSnapshot?> TrackStatus255(ComputerRow row,CancellationToken token,bool force){
  if(force)forced255.Add(row.Host);
  var task=force&&!RemoteService.Collecting255(ConnectionStore.Capture(row.Target))?ReadClientCore(row,token,(t,c)=>remote.ReadRebootState(t,c,fresh58:true)):ReadClientCore(row,token);
  statusReads[row.Host]=task;
  _=ForgetStatus255(row.Host,task);
  return task;
 }
 async Task ForgetStatus255(string host,Task<RebootSnapshot?> task){
  try{await task;}finally{
   if(ReferenceEquals(statusReads.GetValueOrDefault(host),task)){statusReads.Remove(host);forced255.Remove(host);}
  }
 }
 async Task<RebootSnapshot?> ReadClientCore(ComputerRow row,CancellationToken token,Func<TargetRecord,CancellationToken,Task<RebootSnapshot>>? readOverride47=null){readOutcome45[row.Host]="Проверка не завершена";var target=ConnectionStore.Capture(row.Target);var generation=PollingControl43.Token;long startEpoch259=epoch259.GetValueOrDefault(row.Host);bool Current47()=>epoch259.GetValueOrDefault(row.Host)==startEpoch259&&!closing&&!PollingControl43.BackgroundPaused56&&!token.IsCancellationRequested&&!generation.IsCancellationRequested&&CurrentEndpoint(target)&&CurrentIdentity(target);var started38=DateTimeOffset.UtcNow;await Task.Yield();try{
  if(row.Target.AdDisabled||!Current47())return null;var address=ConnectionStore.Address(target);if(address.Length>0&&!ConnectionStore.CanConnect(target)){statusLimitations[row.Host]="Нет учётных данных для IP; подключение не проверено";readOutcome45[row.Host]="Пропущено: нет учётных данных для IP";return null;}
  if(!Current47())return null;
  LiveUpdateActivity? activity=null;
  bool cached255=readOverride47==null&&RemoteService.HasCache255(target);
  RebootSnapshot result;
  try{result=await (readOverride47!=null?readOverride47(target,token):remote.ReadRebootState(target,token,activity221:live=>activity=live));}
  finally{if(Current47()&&activity!=null)AcceptActivity221(row,target,activity);}
  if(!Current47())return null;if(cached255&&rebootSnapshots.TryGetValue(row.Host,out var last255)&&last255.CollectedUtc==result.CollectedUtc){readOutcome45[row.Host]="Кэш: предыдущий снимок";return last255;}if(!cached255)ConnectionSucceeded(row.Host,started38);if(result.Error.Length>0)statusLimitations[row.Host]=result.Error;else if(!cached255){ReadSucceeded34(row.Host,"флаги и аптайм");if(!readFailures34.Keys.Any(k=>k.StartsWith(row.Host+"|",StringComparison.OrdinalIgnoreCase)))statusLimitations.Remove(row.Host);}ApplyClientSnapshot(row.Host,result);readOutcome45[row.Host]=result.Required==null?"Неполная проверка: флаги не уточнены":"Проверено";return result;
 }catch(OperationCanceledException){if(!Current47())return null;readOutcome45[row.Host]="Проверка отменена";return null;}catch(RebootProbeException ex){if(!Current47())return null;readOutcome45[row.Host]="Неполная проверка: сборщик не вернул результат";ConnectionSucceeded(row.Host,started38);RecordStatusDiagnostic(row.Host,new(){CollectedUtc=DateTime.UtcNow.ToString("o"),Error=ex.Message});return null;}catch(Exception ex){if(!Current47())return null;readOutcome45[row.Host]="Ошибка: "+ShortConnectionError(ex.Message);if(!token.IsCancellationRequested){if(IsReadFailure34(ex))ReadFailed34(row.Host,"флаги и аптайм",ex);else{ConnectionFailed(row.Host,ex.Message,started38);statusLimitations[row.Host]=ShortConnectionError(ex.Message);}}return null;}}
 bool CurrentEndpoint(TargetRecord target){
  if(ConnectionStore.Disconnected54(target.Host))return false;
  if(!target.ConnectionSnapshot)return true;
  var profile=ConnectionStore.Profiles.GetValueOrDefault(target.Host);
  return (profile?.Generation54??0)==target.ConnectionGeneration54&&
    (profile?.Address??"")==target.ConnectionAddress&&(profile?.Identity??"")==target.ConnectionIdentity&&
    (profile?.Ssl??false)==target.ConnectionSsl&&(profile?.AuthMode??"")==target.ConnectionAuth;
 }
 bool CurrentIdentity(TargetRecord target)=>!ConnectionStore.Profiles.TryGetValue(target.Host,out var profile)||profile.Identity.Length==0||target.ConnectionIdentity==profile.Identity;
 void ApplyClientSnapshot(string host,RebootSnapshot next){
  if(!RebootSnapshotPolicy.Coherent255(next)){
   var reason=RebootSnapshotPolicy.ClockError255(next);
   statusLimitations[host]=reason;Event31(host,"clock254",next.BootUtc,"Время загрузки противоречит снимку","Warning",reason);return;
  }
  rebootSnapshots.TryGetValue(host,out var old);if(old!=null&&DateTimeOffset.TryParse(old.CollectedUtc,out var prior)&&DateTimeOffset.TryParse(next.CollectedUtc,out var collected)&&collected<prior)return;ObserveIdentity58(host,next.Identity58);RebootSnapshotPolicy.Merge(old,next);if(old!=null&&next.UptimeSeconds==null&&RebootSnapshotPolicy.SameBoot(old,next)){next.UptimeSeconds=old.UptimeSeconds;next.UptimeReceivedUtc=old.UptimeReceivedUtc;next.UptimeCollectedUtc=old.UptimeCollectedUtc.Length>0?old.UptimeCollectedUtc:old.CollectedUtc;}
  if(next.UptimeSeconds.HasValue&&next.UptimeReceivedUtc.Length==0)next.UptimeReceivedUtc=DateTime.UtcNow.ToString("o");
  if(next.Address40.Length==0&&old!=null){next.Address40=old.Address40;next.AddressKey40=old.AddressKey40;next.AddressReceived40=old.AddressReceived40;}bool newBoot40=RebootSnapshotPolicy.NewBoot(old,next);
  if(!next.ControlRead37&&old!=null){next.Control37=old.Control37;next.ExternalJobs37=old.ExternalJobs37;}ObserveUsers37(host,next);rebootSnapshots[host]=next;rebootProbeFailures40.Remove(host);if(newBoot40&&!(rebootWatches.TryGetValue(host,out var current062)&&!current062.Done&&current062.Confirmed&&RebootReturned(current062,next)))Event31(host,"boot",next.BootUtc,"Уточнено время загрузки Windows","Success",UptimeHint(host),next.CollectedUtc);Store.Write("reboot-snapshots.json",rebootSnapshots);RecordStatusDiagnostic(host,next);ObserveControl067(host,next);ObserveUnplannedReturn(host,old,next);ReconcileRebootHistory(host,next);ObserveRebootCheckpoint51(host,next);
 }
 public static string Age(TimeSpan value)=>value<TimeSpan.Zero?"время некорректно":value.TotalMinutes<1?"< 1 мин":value.TotalDays>=1?(int)value.TotalDays+" д "+value.Hours+" ч":value.TotalHours>=1?(int)value.TotalHours+" ч "+value.Minutes+" мин":(int)value.TotalMinutes+" мин";
 string UptimeText(string host){if(!rebootSnapshots.TryGetValue(host,out var s)||!s.UptimeSeconds.HasValue||s.UptimeSeconds<0)return "Аптайм не получен";bool fresh=ConnectionFresh(host)&&DateTimeOffset.TryParse(s.UptimeReceivedUtc,out var received)&&DateTimeOffset.UtcNow>=received&&DateTimeOffset.UtcNow-received<TimeSpan.FromSeconds(90);var age=TimeSpan.FromSeconds(s.UptimeSeconds.Value);return "Работает: "+Age(age)+(fresh?"":" (снимок)");}
 string UptimeHint(string host)=>rebootSnapshots.TryGetValue(host,out var s)?"Загрузка Windows: "+LocalDateConverter.Format(s.BootUtc)+"\nСнимок клиента: "+LocalDateConverter.Format(s.UptimeCollectedUtc.Length>0?s.UptimeCollectedUtc:s.CollectedUtc):"Время загрузки ещё не прочитано с клиента";
 string LinkKind(string host)=>ConnectionStore.Disconnected54(host)?"ManualOff":confirming064.Contains(host)?"Recovering":statusLimitations.GetValueOrDefault(host,"").StartsWith("Нет учётных")?"Unknown":clientConnections.TryGetValue(host,out var c)?c.Kind38(DateTimeOffset.UtcNow):"Unknown";

 string LinkHint(ComputerRow row){var kind=LinkKind(row.Host);var text=ConnectionStore.Disconnected54(row.Host)?"Подключение отключено вручную; сохранённые результаты доступны":kind switch {"Connected"=>"Связь WinRM подтверждена","SavedConnected"=>"Был доступен; сохранённый результат проверки","Delayed"=>"Связь уточняется","Recovering"=>"Связь восстанавливается","Access"=>"Отказано в доступе WinRM","Unreachable"=>"WinRM недоступен; это не доказывает выключение ПК",_=>"Текущая доступность не проверена"};if(clientConnections.TryGetValue(row.Host,out var c))text+="\nНеудачных проверок подряд: "+c.Failures38+"\nПоследняя попытка: "+c.LastAttempt.ToLocalTime().ToString("dd.MM.yyyy HH:mm:ss")+"\n"+(c.LastSuccess==default?"Успешный ответ клиента ещё не получен":"Последний ответ: "+Age(DateTimeOffset.UtcNow-c.LastSuccess)+" назад · "+c.LastSuccess.ToLocalTime().ToString("dd.MM.yyyy HH:mm:ss"))+(c.Error.Length>0?"\n"+ConnectionBrief31(c.Error):"");if(statusLimitations.TryGetValue(row.Host,out var limit)&&limit.StartsWith("Нет учётных"))text+="\n"+limit;if(DateTimeOffset.TryParse(row.Target.AdLastLogonUtc,out var ad))text+="\nАктивность учётной записи в AD (приблизительно): "+ad.ToLocalTime().ToString("dd.MM.yyyy HH:mm")+(ad>DateTimeOffset.UtcNow?" · дата в будущем":"")+"\nСнимок AD: "+LocalDateConverter.Format(row.Target.AdCollectedUtc);if(readOutcome45.TryGetValue(row.Host,out var read45))text+="\nПоследнее чтение состояния: "+read45;if(RemoteService.SnapshotWait42(ConnectionStore.Capture(row.Target)) is {} wait45)text+="\nОпрос: "+wait45.Message;return text+(LostObservation51(row.Host)?"\n"+LinkSummary064(row):"")+SavedHint064(row);}
 async Task RefreshDirectoryActivity(CancellationToken token){try{var entries=await Task.Run(DirectoryReader.Read,token).WaitAsync(TimeSpan.FromSeconds(25),token);if(token.IsCancellationRequested||closing)return;foreach(var row in Computers.Where(r=>r.OU!="Ручные подключения")){var known=entries.FirstOrDefault(t=>t.Host.Equals(row.Host,StringComparison.OrdinalIgnoreCase)&&(row.Target.DirectoryId.Length==0||row.Target.DirectoryId==t.DirectoryId));if(known!=null){row.Target.DirectoryId=known.DirectoryId;row.Target.AdLastLogonUtc=known.AdLastLogonUtc;row.Target.AdCollectedUtc=known.AdCollectedUtc;row.Target.AdDisabled=known.AdDisabled;}}adActivity.Clear();adActivity.AddRange(Computers.Where(r=>r.Target.DirectoryId.Length>0).Select(r=>r.Target).Select(t=>new TargetRecord{Host=t.Host,DirectoryId=t.DirectoryId,AdLastLogonUtc=t.AdLastLogonUtc,AdCollectedUtc=t.AdCollectedUtc,AdDisabled=t.AdDisabled}).ToList());Store.Write("ad-activity.json",adActivity);Store.Write("computers.json",Computers.Where(r=>r.OU!="Ручные подключения").Select(r=>new TargetRecord{Name=r.Name,Host=r.Host,OU=r.OU,OS=r.OS,DirectoryId=r.Target.DirectoryId,AdLastLogonUtc=r.Target.AdLastLogonUtc,AdCollectedUtc=r.Target.AdCollectedUtc,AdDisabled=r.Target.AdDisabled,Status="Не проверен"}).ToList());}catch(Exception ex){OverviewProgress.Text="Данные AD не обновлены: "+ShortConnectionError(ex.Message);}}
}


