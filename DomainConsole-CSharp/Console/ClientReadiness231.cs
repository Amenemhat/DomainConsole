namespace DomainConsole;

internal enum Action231 { Read, Search, Resume, Install, Maintenance, ResetIdentity }
internal enum Decision231 { Allow, Running, Defer, Deny }
internal readonly record struct Admission231(Decision231 Decision,string Reason) {
 public bool Allowed=>Decision==Decision231.Allow;
 public static string InstallerFailure061(string error)=>error.Contains("80070005",StringComparison.OrdinalIgnoreCase)?
  "Windows Update отказал в доступе (0x80070005). Занятость установщика неизвестна.":error.Split('\n')[0];
 public static Admission231 Check(Action231 action,LiveUpdateActivity? live,DateTimeOffset now,
                                   bool authorized=true,bool sameJob=false){
  if(!authorized)return new(Decision231.Deny,"Действие запрещено для выбранной цели");
  if(sameJob)return new(Decision231.Running,"Задание уже выполняется");
  if(action==Action231.Read)return new(Decision231.Allow,"");
  if(live!=null&&!live.InstallerRead221&&live.InstallerError061.Length>0)
   return new(Decision231.Deny,InstallerFailure061(live.InstallerError061));
  if(live==null||!Current(live.CollectedUtc)||!live.InstallerRead221||!Current(live.InstallerObservedUtc221))
   return Wait("Нужен свежий ответ установщика Windows Update");
  if(live.InstallerBusy)return Wait("Установщик Windows Update занят");
  if(live.ServicingActive231)return Wait("CBS выполняет обслуживание Windows");
  if(live.ServicingError231.Length>0)return Wait("Не удалось проверить CBS · "+live.ServicingError231);
  if(action!=Action231.Resume&&live.Jobs.Count>0)return Wait("Выполняется другое задание Windows Update");
  if(action!=Action231.Search&&live.Limitation.Length>0)return Wait(live.Limitation);
  if(action is (Action231.Maintenance or Action231.ResetIdentity)&&live.Downloads.Any(d=>d.State is "Transferring" or "Connecting"))
   return Wait("Идёт передача BITS или подключение к источнику");
  if(action==Action231.ResetIdentity&&live.Downloads.Any(d=>d.State is "Queued" or "TransientError" or "Suspended"))
   return Wait("Перед сменой ID нужно завершить загрузку Windows Update");
  return new(Decision231.Allow,"");

  bool Current(string stamp)=>DateTimeOffset.TryParse(stamp,out var at)&&at<=now&&now-at<TimeSpan.FromSeconds(90);
  static Admission231 Wait(string reason)=>new(Decision231.Defer,reason);
 }
}

public partial class MainWindow {
 static LiveUpdateActivity ReadyFixture231(){
  var stamp=DateTimeOffset.UtcNow.ToString("o");
  return new(){CollectedUtc=stamp,InstallerRead221=true,InstallerObservedUtc221=stamp};
 }
 static void CheckAdmission231(){
  var live=ReadyFixture231();
  live.InstallationEvidence="TiWorker.exe, TrustedInstaller.exe, MRT.exe";
  live.Downloads.Add(new(){State="Queued"});
  bool Allowed(Action231 action)=>Admission231.Check(action,live,DateTimeOffset.UtcNow).Allowed;
  foreach(var state in new[]{"Queued","TransientError"}){
   live.Downloads[0].State=state;
   if(!Allowed(Action231.Resume)||!Allowed(Action231.Search)||!Allowed(Action231.Maintenance)||Allowed(Action231.ResetIdentity))
    throw new Exception("Stalled BITS mistaken for installer or ID protection lost");
  }
  foreach(var state in new[]{"Connecting","Transferring"}){
   live.Downloads[0].State=state;
   if(!Allowed(Action231.Search)||!Allowed(Action231.Install)||Allowed(Action231.Maintenance)||Allowed(Action231.ResetIdentity))
    throw new Exception("Foreign BITS must not gate native WUA, or permit system repair");
  }
  Check066();
  if(!PackageSummary067(new(){UpdateTotal38=2,InstalledCount38=1},new UpdateOutcome[]{new(){Id="second",Revision=1,Skipped066="Отложено до перезагрузки"}}).EndsWith("отложено до перезагрузки 1"))
   throw new Exception("Missing reboot deferral");
  var fixture067=new MaintenancePlan{RecoveryCheck47=true,ReadyAfter=DateTimeOffset.UtcNow};
  var first067=Until067(fixture067,DateTimeOffset.UtcNow);
  for(int n=0;n<3;n++)ReserveAttempt067(fixture067,DateTimeOffset.UtcNow);
  if(fixture067.ReleaseAttempts063!=3||Until067(Store.Clone(fixture067),DateTimeOffset.UtcNow.AddHours(1))!=first067)
   throw new Exception("Recovery budget lost after restart");
  var prior067=Guid.NewGuid().ToString();
  if(HeaderRebootCode(0,"test",false).Contains("/f ")||!HeaderRebootCode(0,"test",true,prior067).Contains(prior067))
   throw new Exception("Reboot confirmation scope");
  if(!RemoteService.BitsResumeScript187("{}").Contains("AllowAutoRedirect=$false"))throw new Exception("Unsafe HEAD");
  live.ServicingActive231=true;
  if(Allowed(Action231.Resume)||Allowed(Action231.Install)||!Allowed(Action231.Read))throw new Exception("CBS gate incorrect");
  live.ServicingActive231=false;
  live.InstallerRead221=false;
  if(Allowed(Action231.Resume)||Allowed(Action231.Install))throw new Exception("Missing WUA response accepted");
  live.InstallerRead221=true;
  live.InstallerObservedUtc221=DateTimeOffset.UtcNow.AddMinutes(-3).ToString("o");
  if(Allowed(Action231.Search))throw new Exception("Stale installer response accepted");
  if(Admission231.Check(Action231.Install,live,DateTimeOffset.UtcNow,sameJob:true).Decision!=Decision231.Running||
     Admission231.Check(Action231.Read,live,DateTimeOffset.UtcNow,authorized:false).Decision!=Decision231.Deny)
   throw new Exception("Duplicate or unauthorized operation admitted");
 }
}
