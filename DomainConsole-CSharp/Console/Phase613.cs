using DomainConsole.Shared;
namespace DomainConsole;

public partial class MainWindow {
 // Evaluate once in the assessment pass used by navigation, filters and card.
 static string PhaseGlyph613(UpdateWaitPhase p)=>p switch {
  UpdateWaitPhase.Download=>"DownloadWait", UpdateWaitPhase.Install=>"InstallWait",_=>""
 };
 internal static bool Downloaded613(WsusReport report,RemoteState? state){
  if(!report.RequiredComplete||!report.RequiredListComplete||report.RequiredError.Length>0||
     report.NeededCount!=report.RequiredUpdates.Count||report.RequiredUpdates.Count==0)return false;
  bool newer=state!=null&&Criteria45.Newer(state.SearchEnd061,report.LastReportedUtc);
  foreach(var u in report.RequiredUpdates){
   var key=WsusInstallScope209.UpdateKey(u.Id,u.Revision);
   if(key==""||!u.Ready611||u.State is not ("Downloaded" or "NotInstalled"))return false;
   var offer=state?.OfferedUpdates210?.FirstOrDefault(x=>OfferKey613(x)==key);
   if(newer&&(offer==null||offer.Downloaded613==false||state!.InstalledUpdates45.Any(x=>OfferKey613(x)==key)))return false;
   if(u.State!="Downloaded"&&!(newer&&offer?.Downloaded613==true))return false;
  }
  return true;
 }

 ClientAssessment41 Phase613(ComputerRow row,ClientAssessment41 status,CachedWsusReport? cache,RemoteState? state,bool active,bool gap){
  if(row.Target.AdDisabled||status.Kind=="Reboot")return status;
  var now=DateTimeOffset.UtcNow;
  if(status.Activity221 is {} activity)
   return status with {Wait613=activity.WaitingForDownload?UpdateWaitPhase.Download:UpdateWaitPhase.None};
  if(active){
   if(gap)return status with{StageGlyph613="Stale"};
   var wait=ConfirmedWaitPhase207(state,null,now);
   string glyph=wait!=UpdateWaitPhase.None?PhaseGlyph613(wait):StatusGlyph.ForOperation50(state?.Stage??status.Title);
   return status with{Wait613=wait,StageGlyph613=glyph};
  }
  if(status.Kind!="Needed"||cache is not {Found:true,LookupMissing53:false,LookupError53:""}||
     !FreshInstallReport209(cache.Report,now)||row.IdentityConflict58)return status;
  var evidence=rebootSnapshots.TryGetValue(row.Host,out var snap)?Evidence613(row,cache,snap,now):null;
  if(!Downloaded613(cache.Report,evidence))return status;
  var source=evidence!=null&&Criteria45.Newer(evidence.SearchEnd061,cache.Report.LastReportedUtc)?
   "WUA · "+Display36.Date(evidence.SearchEnd061):"WSUS · "+Display36.Date(cache.Report.LastReportedUtc);
  const string caption="Скачано, ожидается установка";
  if(criteria45.TryGetValue(row.Host,out var groups)&&groups.Count>0)
   groups[0]=groups[0] with{Glyph="InstallWait",Tone="Info",Text=caption+" · "+source};
  return status with{StageGlyph613="InstallWait",Wait613=UpdateWaitPhase.Install,
    Title=caption+" · "+status.Title,Details=source+"\n"+status.Details};
 }
}
