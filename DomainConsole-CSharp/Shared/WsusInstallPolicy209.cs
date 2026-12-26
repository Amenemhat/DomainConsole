using System;
using System.Collections.Generic;
using System.Linq;

namespace DomainConsole.Shared {
 public sealed class WsusInstallPolicy209 {
  public int? AUOptions {get;set;}
  public int? NoAutoUpdate {get;set;}
  public int? Day {get;set;}
  public int? Hour {get;set;}
  public int? Maintenance {get;set;}
  public int WeekMask {get;set;}
  public string TimeZoneId {get;set;}="";
  public const string RegistryPath=@"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate";
  public static readonly string[] WeekKeys={"ScheduledInstallFirstWeek","ScheduledInstallSecondWeek","ScheduledInstallThirdWeek","ScheduledInstallFourthWeek"};
  public bool Disabled=>NoAutoUpdate.HasValue&&NoAutoUpdate!=0;
  public bool AllowsBackgroundDownload223=>!Disabled&&(AUOptions==3||AUOptions==4);
  public bool ManualInstall=>!Disabled&&(AUOptions==2||AUOptions==3||AUOptions==7);
  public bool FixedSchedule=>!Disabled&&AUOptions==4&&Maintenance.GetValueOrDefault()==0&&
   Day>=0&&Day<=7&&Hour>=0&&Hour<=23&&WeekMask>=0&&WeekMask<=15;
  public string Key=>string.Join("|",AUOptions,NoAutoUpdate,Day,Hour,Maintenance,WeekMask,TimeZoneId);

  public bool Windows(DateTimeOffset now,out DateTimeOffset previous,out DateTimeOffset next){
   previous=next=default(DateTimeOffset);
   if(!FixedSchedule||string.IsNullOrEmpty(TimeZoneId))return false;
   TimeZoneInfo zone;
   try{zone=TimeZoneInfo.FindSystemTimeZoneById(TimeZoneId);}
   catch(TimeZoneNotFoundException){return false;}
   catch(InvalidTimeZoneException){return false;}
   var local=TimeZoneInfo.ConvertTime(now,zone).Date;
   bool Occurrence(int delta,out DateTimeOffset instant){
    instant=default(DateTimeOffset);
    var start=local.AddDays(delta).AddHours(Hour.GetValueOrDefault());
    int weekday=Day.GetValueOrDefault();
    if(weekday!=0&&(int)start.DayOfWeek+1!=weekday)return false;
    int week=Math.Min(3,(start.Day-1)/7);
    if(WeekMask!=0&&(WeekMask&(1<<week))==0)return false;
    if(zone.IsInvalidTime(start)||zone.IsAmbiguousTime(start))return false;
    instant=new DateTimeOffset(start,zone.GetUtcOffset(start));
    return true;
   }
   for(int delta=0;delta>=-40;delta--)
    if(Occurrence(delta,out var instant)&&instant<=now){previous=instant;break;}
   for(int delta=0;delta<=40;delta++)
    if(Occurrence(delta,out var instant)&&instant>now){next=instant;break;}
   return previous!=default(DateTimeOffset)&&next!=default(DateTimeOffset);
  }

  public static bool Missed(DateTimeOffset window,DateTimeOffset firstSeen,DateTimeOffset reported,DateTimeOffset now)=>
   firstSeen!=default(DateTimeOffset)&&firstSeen<=window&&now>=window.AddHours(2)&&reported>=window.AddHours(2)&&reported<=now;
 }

 public sealed class WsusInstallScope209 {
  public string Server {get;set;}="";
  public string ReportServer {get;set;}="";
  public string ReportKey210 {get;set;}="";
  public string ReviewKey066 {get;set;}="";
  public bool RequestReport215 {get;set;}
  public string StatusServer {get;set;}="";
  public string ClientId {get;set;}="";
  public string PolicyKey {get;set;}="";
  public string ExpiresUtc {get;set;}="";
  public List<string> Updates {get;set;}=new List<string>();
  public List<string> InstallKeys210 {get;set;}=null!;
  public List<string> DownloadKeys223 {get;set;}=new List<string>();

  public static string UpdateKey(string id,int revision)=>
   Guid.TryParse(id,out var parsed)&&parsed!=Guid.Empty&&revision>0?parsed.ToString("D")+":"+revision:"";
  public bool Includes(string id,int revision)=>Updates.Contains(UpdateKey(id,revision),StringComparer.OrdinalIgnoreCase);
  public bool Match062(string id,int revision,RemoteState state){
   string key=UpdateKey(id,revision);
   if(key.Length>0&&Updates.Contains(key,StringComparer.OrdinalIgnoreCase))return true;
   string prefix=key.Length>0?key.Substring(0,37):"";
   bool otherRevision=prefix.Length>0&&Updates.Any(u=>u!=null&&u.StartsWith(prefix,StringComparison.OrdinalIgnoreCase));
   if(otherRevision)state.RevisionMismatch062++;else state.OutsideIds062++;
   if(state.Excluded062==null)state.Excluded062=new List<string>();
   if(state.Excluded062.Count<8)state.Excluded062.Add((key.Length>0?key:"неизвестный ID")+
    (otherRevision?" · отличается ревизия":" · ID вне списка"));
   return false;
  }
  public bool ValidAction234(bool reviewOnly)=>reviewOnly?RequestReport215||Updates.Count>0:
   Updates.Count>0&&(InstallKeys210==null?!RequestReport215:InstallKeys210.Count>0&&InstallKeys210.All(k=>Updates.Contains(k,StringComparer.OrdinalIgnoreCase)))&&
   (DownloadKeys223==null||DownloadKeys223.Count==0);
  public bool CanInstall(string id,int revision)=>Includes(id,revision)&&
   (InstallKeys210==null||InstallKeys210.Contains(UpdateKey(id,revision),StringComparer.OrdinalIgnoreCase));
  public static bool SameUri(string a,string b)=>
   Uri.TryCreate(a,UriKind.Absolute,out var left)&&Uri.TryCreate(b,UriKind.Absolute,out var right)&&
   (left.Scheme=="http"||left.Scheme=="https")&&left.Equals(right);
 }
}
