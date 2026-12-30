using System.Text.RegularExpressions;
namespace DomainConsole;

public sealed class Link611 {
 public string Id {get;set;}="";
 public int Revision {get;set;}
 public string Title {get;set;}="";
 public string Content {get;set;}="";
 public string Publication {get;set;}="";
 public bool Declined {get;set;}
}
public sealed partial class WsusRequiredUpdate37 {
 public bool Reference611 {get;set;}
 public bool Shared611 {get;set;}
 public bool Withdrawn611 {get;set;}
 public string LinkError611 {get;set;}="";
 public string Reason611 {get;set;}="";
 public List<Link611> Links611 {get;set;}=new();
 internal WsusRequiredUpdate37 ForTarget611(string state){
  var clone=(WsusRequiredUpdate37)MemberwiseClone();
  clone.State=state;clone.Replacements061=new();clone.Reason611="";
  return clone;
 }
 internal bool Ready611=>!Withdrawn611&&Publication54=="Published"&&(Content062=="Ready"||State=="Downloaded");
 internal bool Matches611(Link611 link)=>link.Id.Equals(Id,StringComparison.OrdinalIgnoreCase)&&link.Revision==Revision;
 internal Version? Definition611(){
  if(!Regex.IsMatch(KB,@"^(KB)?2267602$",RegexOptions.IgnoreCase)||
     !Regex.IsMatch(Title,@"Defender.*(Current Channel \(Broad\)|Актуальный канал \(широк)",RegexOptions.IgnoreCase))return null;
  var match=Regex.Match(Title,@"\b\d+\.\d+\.\d+\.\d+\b");
  return Version.TryParse(match.Value,out var version)?version:null;
 }
}
public sealed partial class WsusReport {
 public List<WsusRequiredUpdate37>? Raw611 {get;set;}
 public List<string> Removed611 {get;set;}=new();
 public string SignatureNote611 {get;set;}="";
 internal void Project611(LiveUpdateActivity? live){
  var source=Raw611??RequiredUpdates;
  if(!RequiredComplete||!RequiredListComplete||RequiredError.Length!=0||RequiredListError.Length!=0||
     ApprovedUnknownCount!=0||source.Count==0||(Raw611==null&&source.Count!=NeededCount)||
     source.Any(x=>!x.AssignedRevision210||x.Revision<=0||!Guid.TryParse(x.Id,out _)))return;
  Raw611=source;
  SignatureNote611="";
  Version? signature=null;
  if(source.Any(x=>x.Definition611()!=null))SignatureNote611="Defender · нет свежего подтверждения версии баз";
  if(live!=null&&live.Signature611.Length>0&&SignatureNote611.Length>0&&DateTimeOffset.TryParse(live.CollectedUtc,out var at)&&
     at<=DateTimeOffset.UtcNow.AddMinutes(1)&&at>=DateTimeOffset.UtcNow.AddHours(-4)){
   SignatureNote611="Defender · "+live.Signature611+" · "+live.Mode611+" · "+Display36.Date(live.SignatureDate611)+
    " · возраст в днях "+(live.Age611.Length>0?live.Age611:"нет данных")+" · устарели "+
    (live.Outdated611=="True"?"да":live.Outdated611=="False"?"нет":"нет данных")+" · замер "+Display36.Date(live.CollectedUtc);
   if(live.Mode611=="Normal"&&live.Healthy611)Version.TryParse(live.Signature611,out signature);
  }
  // Follow only links whose exact destination is assigned to this target.
  bool Reaches611(WsusRequiredUpdate37 from,WsusRequiredUpdate37 end){
   var pending=new Stack<WsusRequiredUpdate37>();pending.Push(from);
   var seen=new HashSet<WsusRequiredUpdate37>();
   while(pending.TryPop(out var current)){
    if(!seen.Add(current))continue;
    foreach(var link in current.Links611){
     if(end.Matches611(link))return true;
     if(source.FirstOrDefault(x=>x.Matches611(link)) is {} next)pending.Push(next);
    }
   }
   return false;
  }
  foreach(var item in source){
   item.Reason611="";item.Replacements061=new();
   if(item.State=="Failed")continue;
   if(item.Withdrawn611)item.Reason611="отозвано";
   else if(item.State=="NotInstalled"&&item.Content062=="NotReady"&&item.Publication54=="Published")
    item.Reason611="файлы ещё не готовы на WSUS";
   else if(signature!=null&&item.Definition611() is Version required&&signature>=required)
    item.Reason611="подтверждены базы "+signature;
   if(item.LinkError611.Length>0)continue;
   foreach(var link in item.Links611){
    var candidate=source.FirstOrDefault(x=>x.Matches611(link));
    if(candidate==null){item.Replacements061.Add(link.Title+" · "+link.Id+" · рев. "+link.Revision+" · нет в необходимых назначениях ПК");continue;}
    if(candidate==item||!candidate.Ready611||candidate.State=="Failed"||link.Declined||
       link.Publication!="Published"||candidate.LinkError611.Length!=0||Reaches611(candidate,item))continue;
    item.Replacements061.Add(candidate.Title);
    if(item.Ready611)
     item.Reason611="готова одобренная замена · "+candidate.Title;
   }
  }
  if(signature!=null&&source.Any(x=>x.Reason611.Length==0&&x.Ready611&&x.Definition611() is Version requested&&requested>signature))
   SignatureNote611+=" · версия баз ниже готового назначения";
  RequiredUpdates=source.Where(x=>x.Reason611.Length==0).ToList();
  NeededCount=RequiredUpdates.Count;
  ApprovedDownloadedCount=RequiredUpdates.Count(x=>x.State=="Downloaded");
  ApprovedFailedCount=RequiredUpdates.Count(x=>x.State=="Failed");
 }
}

public partial class MainWindow {
 internal static void VerifyProjection611(){
  var ledger=new OverviewRun61{Ended=DateTimeOffset.UtcNow.ToString("o"),Registered612=314,Matched612=314};
  for(int n=0;n<402;n++)ledger.Lines612.Add(new(){State=n<313?"Read":n==313?"Error":"Missing"});
  ledger.Count612();
  if(ledger.Processed!=402||ledger.Missing!=88||ledger.Errors!=1||ledger.ReportsRead!=313)throw new Exception("Overview accounting");
  var row612=ledger.Lines612[313];
  row612.Failure("busy",false,DateTimeOffset.UtcNow);
  if(row612.Attempts!=0)throw new Exception("Unsent request counted");
  Accept612(ledger,row612,true,true,false);Accept612(ledger,row612,true,true,false);ledger.Count612();
  if(ledger.Errors!=0||ledger.ReportsRead!=314||ledger.Newer612!=1||ledger.Recovered062!=1||ledger.LastFull=="")throw new Exception("Newer report counted twice");
  var transfer=new BackgroundDownload{Id=Guid.NewGuid().ToString(),LocalName="a.cab",RemoteName="https://wsus.invalid/a"};
  var step=new DomainConsole.Shared.PlanItem612{Order=1,Id=Guid.NewGuid().ToString(),Revision=2,Transfer=transfer.Id,Url=transfer.RemoteName,File=transfer.LocalName,Phase="Установка",At=ledger.Ended};
  if(!Finished612(step,transfer,ledger.Ended))throw new Exception("Old transfer retained");
  transfer.Id=Guid.NewGuid().ToString();
  if(Finished612(step,transfer,ledger.Ended))throw new Exception("Adjacent transfer hidden");
  var one=Guid.NewGuid().ToString();var two=Guid.NewGuid().ToString();
  var bad=new LiveUpdateActivity{CollectedUtc=DateTime.UtcNow.AddMinutes(-1).ToString("o"),
   Downloads=new(){new(){Id=one,State="TransientError",Code="0x80070003",Context611="local",LocalName="a.cab"},new(){Id=two,State="Queued",LocalName="a.cab"}}};
  var resumed=new LiveUpdateActivity{CollectedUtc=DateTime.UtcNow.ToString("o"),
   Downloads=new(){new(){Id=two,State="Queued",LocalName="a.cab"},new(){Id=one,State="Transferring",Received=50,LocalName="a.cab"}}};
  ErrorHistory611(null,bad);ErrorHistory611(bad,resumed);
  if(resumed.Downloads[0].PriorError611.Length>0||!resumed.Downloads[1].PriorError611.Contains("0x80070003")||
     resumed.Downloads[1].Code.Length>0)throw new Exception("Error history crossed GUIDs");
  WsusRequiredUpdate37 Make(string version,string readiness)=>new(){
   AssignedRevision210=true,Publication54="Published",State="NotInstalled",Revision=200,Id=Guid.NewGuid().ToString(),
   KB="2267602",Title="Defender ("+version+") - Current Channel (Broad)",Content062=readiness,Superseded54=false};
  var a=Make("1.469.10.0","Ready");var b=Make("1.469.17.0","NotReady");
  var r=new WsusReport{RequiredComplete=true,RequiredListComplete=true,NeededCount=2,RequiredUpdates=new(){a,b}};
  a.Superseded54=true;a.Links611.Add(new(){Id=b.Id,Revision=200,Publication="Published"});
  r.Project611(null);
  if(r.RequiredUpdates.Single()!=a||r.Raw611?.Count!=2)throw new Exception("Premature replacement");
  a.Content062="NotReady";r.Project611(null);
  if(r.NeededCount!=0)throw new Exception("Unavailable content counted");
  a.Content062=b.Content062="Ready";r.Project611(null);
  if(r.RequiredUpdates.Single()!=b)throw new Exception("Ready successor not selected");
  var ninth=a.Links611[0];
  a.Links611.InsertRange(0,Enumerable.Range(0,8).Select(i=>new Link611{Id=Guid.NewGuid().ToString(),Revision=200}));
  b.Superseded54=true;r.Project611(null);
  if(r.RequiredUpdates.Single()!=b||a.Links611[8]!=ninth)throw new Exception("Ninth ready successor hidden");
  b.Links611.Add(new(){Id=a.Id,Revision=200,Publication="Published"});r.Project611(null);
  if(r.NeededCount!=2)throw new Exception("Cyclic replacements cleared assignments");
  b.Links611.Clear();b.State="Failed";r.Project611(null);
  if(r.ApprovedFailedCount!=1)throw new Exception("Hidden deployment error");
  b.State="NotInstalled";a.Links611.Clear();r.Project611(null);
  if(r.NeededCount!=2)throw new Exception("Grouped only by KB");
  r.Project611(new(){Mode611="Normal",Healthy611=true,Signature611="1.469.9.0",CollectedUtc=DateTime.UtcNow.ToString("o")});
  if(r.NeededCount!=2)throw new Exception("Textual definition comparison");
  r.Project611(new(){Mode611="Normal",Healthy611=true,Signature611="1.469.17.0",CollectedUtc=DateTime.UtcNow.ToString("o")});
  if(r.NeededCount!=0)throw new Exception("New definition missing");
  b.State="Downloaded";b.Content062="NotReady";r.Project611(null);
  if(r.ApprovedDownloadedCount!=1)throw new Exception("Downloaded file omitted");
 }
}
