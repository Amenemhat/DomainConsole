using System.Text.RegularExpressions;
namespace DomainConsole;
public static class RebootSnapshotPolicy {
 public static bool Coherent255(RebootSnapshot s){
  if(s.UptimeSeconds<0)return false;
  if(!DateTimeOffset.TryParse(s.BootUtc,out var boot))return string.IsNullOrWhiteSpace(s.BootUtc);
  if(!DateTimeOffset.TryParse(s.CollectedUtc,out var collected)||collected<boot)return false;
  if(DateTimeOffset.TryParse(s.UptimeReceivedUtc,out var received)&&boot-received>TimeSpan.FromMinutes(1))return false;
  if(s.ProbeVersion>=2&&DateTimeOffset.TryParse(s.ClientUtc,out var client)&&
     (Math.Abs((collected-client).TotalMinutes)>2||s.UptimeSeconds is {} uptime&&Math.Abs((client-boot).TotalSeconds-uptime)>120))return false;
  foreach(var value in new[]{s.ClientUtc,s.CollectedUtc,s.UptimeCollectedUtc})
   if(!string.IsNullOrEmpty(value)&&(!DateTimeOffset.TryParse(value,out var at)||at<boot))return false;
  return true;
 }
 public static string ClockError255(RebootSnapshot s)=>"Проверьте время клиента · загрузка "+Display36.Date(s.BootUtc)+" · снимок "+Display36.Date(s.CollectedUtc)+" · часы клиента "+Display36.Date(s.ClientUtc)+" · получение "+Display36.Date(s.UptimeReceivedUtc)+" · сохранены прежние сведения";

 public static bool NewBoot(RebootSnapshot? old,RebootSnapshot next)=>Coherent255(next)&&old!=null&&DateTimeOffset.TryParse(old.BootUtc,out var before)&&DateTimeOffset.TryParse(next.BootUtc,out var after)&&after>before;
 public static bool SupersedesPositive(RebootSnapshot? old,RebootSnapshot next){if(!Coherent255(next))return false;var stamp=old?.Required==true?old.CollectedUtc:old?.PreservedRequired==true?old.PreservedUtc:"";return DateTimeOffset.TryParse(stamp,out var at)&&DateTimeOffset.TryParse(next.BootUtc,out var boot)&&boot>at;}
 public static bool SameBoot(RebootSnapshot? old,RebootSnapshot next)=>old!=null&&DateTimeOffset.TryParse(old.BootUtc,out var before)&&DateTimeOffset.TryParse(next.BootUtc,out var after)&&after==before;
 public static bool EvidenceAfterBoot(string evidence,string boot)=>DateTimeOffset.TryParse(evidence,out var at)&&DateTimeOffset.TryParse(boot,out var start)&&at>=start;
 public static void Merge(RebootSnapshot? old,RebootSnapshot next){
  next.PreservedRequired=null;next.PreservedUtc="";next.PreservedSources45.Clear();
  if(next.Error.Length>0&&next.Required==false)next.Required=null;
  if(next.Required==null&&old!=null&&!SupersedesPositive(old,next)&&!(old.Sources.Count>0&&old.Sources.All(x=>x.StartsWith("PendingFileRenameOperations")))){
   var stamp=old.Required.HasValue?old.CollectedUtc:old.PreservedUtc;
   if(DateTimeOffset.TryParse(stamp,out var at)&&DateTimeOffset.TryParse(next.CollectedUtc,out var observed)&&observed>=at){next.PreservedRequired=old.Required??old.PreservedRequired;next.PreservedUtc=stamp;next.PreservedSources45=(old.Required==true?old.Sources:old.PreservedSources45).ToList();}
  }
 }
}
public sealed class StatusDiagnostic {public string SinceUtc {get;set;}="";public string LastUtc {get;set;}="";public string Error {get;set;}="";public bool Resolved {get;set;}}
public partial class MainWindow {
 readonly Dictionary<string,StatusDiagnostic> statusDiagnostics=new(Store.Read("status-diagnostics.json",new Dictionary<string,StatusDiagnostic>()),StringComparer.OrdinalIgnoreCase);
 void RecordStatusDiagnostic(string host,RebootSnapshot snapshot){
  if(snapshot.Error.Length>0){Event31(host,"diagnostic",snapshot.Error,StatusErrorSummary(snapshot.Error),"Warning",snapshot.Error);if(!statusDiagnostics.TryGetValue(host,out var entry)||entry.Error!=snapshot.Error||entry.Resolved){entry=new(){SinceUtc=snapshot.CollectedUtc,Error=snapshot.Error};statusDiagnostics[host]=entry;}entry.LastUtc=snapshot.CollectedUtc;entry.Resolved=false;}
  else if(statusDiagnostics.TryGetValue(host,out var entry)&&!entry.Resolved){entry.Resolved=true;entry.LastUtc=snapshot.CollectedUtc;Event31(host,"diagnostic","resolved","Проверка статуса восстановлена","Success");}
  Store.Write("status-diagnostics.json",statusDiagnostics);
 }
 public static string StatusErrorSummary(string error){if(error.StartsWith("Общая задача",StringComparison.Ordinal))return error;if(error.Contains("80070005",StringComparison.OrdinalIgnoreCase)||error.Contains("отказано в доступе",StringComparison.OrdinalIgnoreCase))return "Не удалось полностью проверить необходимость перезагрузки: 0x80070005 — отказано в доступе.";var code=Regex.Match(error,@"(?i)(?:0x)?8[0-9a-f]{7}").Value;return "Проверка необходимости перезагрузки неполная"+(code.Length>0?" · "+code:"")+". Подробности в техническом разделе.";}
 string StatusDiagnosticText(string host){
  if(!statusDiagnostics.TryGetValue(host,out var d)||d.Resolved)return "";
  string previous="";
  if(rebootSnapshots.TryGetValue(host,out var snap)&&snap.PreservedRequired.HasValue)previous="\nПоследняя подтверждённая проверка: "+LocalDateConverter.Format(snap.PreservedUtc)+" · "+(snap.PreservedRequired.Value?"перезагрузка требовалась":"перезагрузка не требовалась")+". Это сохранённый результат.";
  return "\n\n## Диагностика статуса клиента\nПроверка неполная: "+StatusErrorSummary(d.Error)+" Связь WinRM установлена."+"\nПоследняя попытка: "+LocalDateConverter.Format(d.LastUtc)+previous+"\n\n## Технический журнал · проверка статуса\nПервое наблюдение: "+LocalDateConverter.Format(d.SinceUtc)+"\nПоследнее наблюдение: "+LocalDateConverter.Format(d.LastUtc)+"\n"+d.Error;
 }

}


