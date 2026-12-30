using System;
using System.Collections.Generic;
using System.IO;
using DomainConsole.Shared;
namespace DomainConsole.Agent {
 public sealed class Identity54Fixture {public string UpdateID{get;set;} public int RevisionNumber=>3;}
 public sealed class Behavior54Fixture {public bool CanRequestUserInput=>false;}
 public sealed class DownloadContent54Fixture {public string DownloadUrl=>"http://wsus.invalid/Content/fixture.cab";}
 public sealed class DownloadContents54Fixture {public int Count=>1;public object Item(int i)=>new DownloadContent54Fixture();}
 public sealed class Superseded612Fixture {
  public List<string> Values=new List<string>();
  public int Count=>Values.Count;
  public string Item(int i)=>Values[i];
 }
 public sealed class Update54Fixture {
  public Superseded612Fixture SupersededUpdateIDs {get;}=new Superseded612Fixture();
  public DateTime? Deadline {get;set;}
 public int DeploymentAction{get;set;}public bool IsHidden{get;set;}public DownloadContents54Fixture DownloadContents=>new DownloadContents54Fixture();public Collection54Fixture BundledUpdates=>new Collection54Fixture();public Identity54Fixture Identity{get;set;} public string Title{get;set;} public bool IsDownloaded{get;set;} public bool IsInstalled{get;set;}public bool EulaAccepted=>true;public Behavior54Fixture InstallationBehavior=>new Behavior54Fixture();}
 public sealed class Collection54Fixture {public List<Update54Fixture> Items=new List<Update54Fixture>();public int Count=>Items.Count;public object Item(int i)=>Items[i];public int Add(Update54Fixture u){Items.Add(u);return Items.Count;}}
 public sealed class Result54Fixture {public List<string> Warnings{get;}=new List<string>();public int ResultCode{get;set;}=2;public int HResult=>ResultCode==2?0:unchecked((int)0x80240034);public bool RebootRequired{get;set;} public Collection54Fixture Updates{get;set;} public object GetUpdateResult(int i)=>this;}
 public sealed class Search54Fixture {public int Queries064;public string Criteria064;public bool IncludePotentiallySupersededUpdates{get;set;}public int ServerSelection{get;set;} public bool Online{get;set;} public Result54Fixture Result;public object BeginSearch(string criteria,object callback,object state){Queries064++;Criteria064=criteria;return new FakeSearchJob();}public object EndSearch(object job)=>Result;}
 public sealed class Transfer54Fixture {
  public Collection54Fixture Updates{get;set;}public bool AllowSourcePrompts{get;set;}public bool IsBusy {get {if(Owner.BusyReads<=0)return false;Owner.BusyReads--;return true;}}public Session54Fixture Owner;
  public object BeginDownload(object a,object b,object c){Owner.Downloads++;return new FakeSearchJob();}
  public object EndDownload(object op)=>new Result54Fixture{ResultCode=Owner.FailFirst&&Updates.Items[0].Title=="KB A"?3:2};
  public object BeginInstall(object a,object b,object c){if(Owner.Race){Owner.Race=false;Updates.Items[0].IsInstalled=true;throw new System.Runtime.InteropServices.COMException("Another install",unchecked((int)0x80240009));}Owner.Installs++;return new FakeSearchJob();}
  public object EndInstall(object op)=>new Result54Fixture{RebootRequired=Owner.Reboot};
 }
 public sealed class Session54Fixture {public string ClientApplicationID{get;set;} public int Downloads,Installs,BusyReads;public bool FailFirst,Reboot,Race;public Search54Fixture Search=new Search54Fixture();public object CreateUpdateSearcher()=>Search;public object CreateUpdateDownloader()=>new Transfer54Fixture{Owner=this};public object CreateUpdateInstaller()=>new Transfer54Fixture{Owner=this};}
 public sealed class Info54Fixture {public bool RebootRequired=>false;}
 internal static partial class Program {
  static Func<string,object> fixtureCom54;
  static Func<ExistingUpdateTransfer[]> fixtureTransfers54;
  static bool fixtureTimeout066;
  static void UpdateFlow54Smoke(){
   foreach(bool ready in new[]{true,false}){
    var a=new PlanItem612{Id=Guid.NewGuid().ToString(),Revision=2,Position=1};
    var b=new PlanItem612{Id=Guid.NewGuid().ToString(),Revision=2,Position=2};
    var c=new PlanItem612{Id=Guid.NewGuid().ToString(),Revision=2,Position=3};
    var independent=new PlanItem612{Id=Guid.NewGuid().ToString(),Revision=2,Position=4,Deadline="2026-12-30T00:00:00Z"};
    a.Successors.Add(b.Key());b.Successors.Add(c.Key());
    var items=new List<PlanItem612>{c,independent,a,b};
    var catalog=new Catalog612();
    foreach(var item in items)catalog.Items.Add(new PlanItem612{Id=item.Id,Revision=2,Phase=item==c&&!ready?"NotReady":"Ready"});
    var queue=Choose612(items,catalog);
    if(string.Join(",",queue)!=(ready?"4,3":"4,2"))throw new Exception("Plan612 chain/deadline");
    independent.Phase="Установлено";
    catalog.Items[0].Phase=ready?"NotReady":"Ready";
    if(!Replan612(items,catalog,queue,1)||string.Join(",",queue)!=(ready?"4,2":"4,3")||independent.Phase!="Установлено")
     throw new Exception("Plan612 replan failed");
    catalog.Items.Clear();
    if(!Replan612(items,catalog,queue,1)||queue.Count!=1)throw new Exception("Revoked approvals retained");
   }
   var originalJob=Job;var originalState=State;
   try{
    var catalog064=new Session54Fixture();
    var items064=new Collection54Fixture();
    var missing064=new SortedSet<string>();
    var where064=new List<string>();
    foreach(int action in new[]{3,1,4}){
     string id=Guid.NewGuid().ToString("D");
     missing064.Add(id+":3");where064.Add("(UpdateID='"+id+"' and DeploymentAction=*)");
     items064.Items.Add(new Update54Fixture{Title="KB fixture "+action,DeploymentAction=action,Identity=new Identity54Fixture{UpdateID=id}});
    }
    string absent064=Guid.NewGuid().ToString("D");missing064.Add(absent064+":4");
    where064.Add("(UpdateID='"+absent064+"' and DeploymentAction=*)");
    catalog064.Search.Result=new Result54Fixture{Updates=items064};
    fixtureCom54=name=>catalog064;
    var check064=new ActionCache064();
    ReadLocal064(check064,where064,missing064,"fixture ");
    if(!check064.Detection||!check064.Summary.Contains("ревизия не найдена")||!check064.Summary.Contains("OptionalInstallation")||
       !check064.Summary.Contains("DeploymentAction=1")||catalog064.Search.Online||catalog064.Search.ServerSelection!=1||
       catalog064.Search.Queries064!=1||catalog064.Search.Criteria064!=string.Join(" or ",where064)||catalog064.Downloads+catalog064.Installs!=0)
     throw new Exception("Mixed DeploymentAction must use one offline query");
    Console.WriteLine("PASS 064 offline Detection, Installation, OptionalInstallation and absent revision in one query");
    fixturePolicy54=()=>Tuple.Create("",0,1);Job=new RemoteJob{UpdateSource54="WindowsUpdate"};State=new RemoteState{Status="Running"};
    bool denied=false;fixtureCom54=name=>throw new Exception("Blocked source activated COM");
    try{Updates("flow54-blocked",true);}catch(InvalidOperationException){denied=true;}
    if(!denied)throw new Exception("Internet policy restriction bypassed");
    foreach(string selection in new[]{"WSUS","Policy","WindowsUpdate"}){
     var managed=selection!="WindowsUpdate";
     var sourceSession=new Session54Fixture();
     fixtureCom54=name=>sourceSession;
     Job=new RemoteJob{UpdateSource54=selection};
     OpenSearch060(selection,managed);
     if(sourceSession.Search.IncludePotentiallySupersededUpdates!=managed||sourceSession.Search.Queries064!=0)
      throw new Exception("Incorrect managed supersedence selection or extra search");
    }
    foreach(bool automatic in new[]{true,false})
    foreach(string selection in new[]{"WSUS","Policy"}){
     fixturePolicy54=()=>Tuple.Create("http://wsus.invalid:8530",1,1);
     var session=new Session54Fixture{Reboot=true};
     var old=new Update54Fixture{Title="KB former",Identity=new Identity54Fixture{UpdateID=Guid.NewGuid().ToString()},IsDownloaded=true};
     var next=new Update54Fixture{Title="KB replacement",Identity=new Identity54Fixture{UpdateID=Guid.NewGuid().ToString()}};
     next.SupersededUpdateIDs.Values.Add(old.Identity.UpdateID);
     var offers=new Collection54Fixture();
     if(selection=="WSUS"){offers.Add(old);offers.Add(next);}else{offers.Add(next);offers.Add(old);}
     session.Search.Result=new Result54Fixture{Updates=offers};
     fixtureTransfers54=()=>Array.Empty<ExistingUpdateTransfer>();
     fixtureCom54=name=>name=="Microsoft.Update.Session"?(object)session:name=="Microsoft.Update.UpdateColl"?new Collection54Fixture():name=="Microsoft.Update.SystemInfo"?new Info54Fixture():throw new Exception(name);
     Job=new RemoteJob{UpdateSource54=selection,AutoInstall54=automatic};State=new RemoteState{Status="Running",Id=Job.Id};
     if(Updates("plan612-"+selection+automatic,automatic)!=0||session.Installs!=1||session.Downloads!=1||State.UpdateTotal38!=1||
        State.InstalledUpdates45.Count!=1||State.InstalledUpdates45[0].Id!=next.Identity.UpdateID||State.Raw061!=2||
        State.Plan612.Find(x=>x.Id==old.Identity.UpdateID).Phase!="Заменено"||!State.RebootRequired)
      throw new Exception("Managed WUA selection did not match plan · "+selection);
     Console.WriteLine("PASS 612 "+selection+" auto="+automatic+" · cached predecessor excluded, one download/install, reboot preserved");
    }
    fixtureTransfers54=null;
    fixturePolicy54=()=>Tuple.Create("",0,0);
    foreach(string scenario in new[]{"install","registry","no reboot","Internet"}){
     State=new RemoteState{RebootRequired=scenario=="install"};
     int probes=0,requests=0;
     int code=ReportUpdateResult(scenario!="Internet",
      ()=>{probes++;return new RebootEvidence{Required=scenario=="registry"};},
      ()=>{requests++;return 7;});
     bool deferred=scenario=="install"||scenario=="registry";
     if(State.ReportDeferredForReboot203!=deferred||State.RebootRequired!=deferred||
        probes!=(scenario is "registry" or "no reboot"?1:0)||requests!=(scenario=="no reboot"?1:0)||
        code!=(scenario=="no reboot"?7:0))
      throw new Exception("WSUS report request did not respect the reboot boundary: "+scenario);
    }
    foreach(string mode in new[]{"scan","install","partial","reboot","empty","cached"}){
     var session=new Session54Fixture{FailFirst=mode=="partial",Reboot=mode=="reboot"};
     var updates=new Collection54Fixture();if(mode!="empty")foreach(string name in new[]{"A","B"})updates.Items.Add(new Update54Fixture{Title="KB "+name,IsDownloaded=mode=="cached",Identity=new Identity54Fixture{UpdateID=Guid.NewGuid().ToString()}});
     session.Search.Result=new Result54Fixture{Updates=updates};
     fixtureCom54=name=>name=="Microsoft.Update.Session"?(object)session:name=="Microsoft.Update.UpdateColl"?new Collection54Fixture():name=="Microsoft.Update.SystemInfo"?new Info54Fixture():throw new Exception("Unexpected COM activation: "+name);
     Job=new RemoteJob{UpdateSource54="WindowsUpdate",AutoInstall54=mode!="scan"};State=new RemoteState{Status="Running"};
     int code=Updates("flow54-"+mode,true);
     int expected=mode=="scan"||mode=="empty"?0:mode=="partial"||mode=="reboot"?1:2;
     if(session.Search.ServerSelection!=2||!session.Search.Online||session.Installs!=expected||State.InstalledCount38!=expected||State.UpdatesRemaining!=updates.Count-expected||State.ReportRequested)throw new Exception("Auto-install/source/count/report flow failed: "+mode);
     if(code!=(mode=="partial"?1:0)||State.RebootRequired!=(mode=="reboot"))throw new Exception("Partial failure or reboot result lost: "+mode);
     string saved=File.ReadAllText(FilePath("flow54-"+mode+".updates.json"));
     if(expected>0&&(!saved.Contains("ResultCode")||!saved.Contains("Revision")||!saved.Contains("Ended54")))throw new Exception("Individual installation result missing");
     if(mode=="partial"&&(!saved.Contains("Download")||!saved.Contains("KB A")||!saved.Contains("KB B")))throw new Exception("Partial batch erased outcome");
     int downloads=mode=="scan"||mode=="cached"||mode=="empty"?0:mode=="reboot"?1:2;
     if(session.Downloads!=downloads)throw new Exception("Download-to-install flow failed in mode "+mode);
    }
    foreach(string mode in new[]{"background-download","background-disappeared","background-install","installer-race"}){
     var update=new Update54Fixture{Title="KB external",IsDownloaded=mode is not ("background-download" or "background-disappeared"),IsInstalled=mode=="background-install",
      Identity=new Identity54Fixture{UpdateID=Guid.NewGuid().ToString()}};
     var session=new Session54Fixture{BusyReads=mode=="background-install"?1:0,Race=mode=="installer-race"};
     var collection=new Collection54Fixture();collection.Add(update);
     session.Search.Result=new Result54Fixture{Updates=collection};
     fixtureCom54=name=>name=="Microsoft.Update.Session"?(object)session:name=="Microsoft.Update.UpdateColl"?new Collection54Fixture():name=="Microsoft.Update.SystemInfo"?new Info54Fixture():throw new Exception(name);
     int snapshots=0;
     fixtureTransfers54=()=>{
      snapshots++;
      if(mode=="background-download"){
       if(snapshots<=4&&!session.Search.Online)throw new Exception("A cache search interrupted an existing transfer");
       if(snapshots==2)return null;
       if(snapshots==3&&!State.ActivityMessage.Contains("Последний подтверждённый замер BITS"))throw new Exception("An unreadable sample erased the last BITS progress");
       if(snapshots>=4){
        if(!State.ActivityMessage.Contains("75")||State.Stage.Contains("уточняем прогресс"))throw new Exception("Fresh BITS progress did not return after a missing snapshot");
        var fresh=new Collection54Fixture();fresh.Add(new Update54Fixture{Title=update.Title,Identity=update.Identity,IsDownloaded=true});
        session.Search.Result=new Result54Fixture{Updates=fresh};
        return Array.Empty<ExistingUpdateTransfer>();
       }
      }
      else if(snapshots!=1)return Array.Empty<ExistingUpdateTransfer>();
      return new[]{new ExistingUpdateTransfer{Id="c2bc645d-f9fb-4b89-b05e-0146512a6a11",SystemOwned=true,Urls=new[]{"http://wsus.invalid/Content/fixture.cab"},Files=1,Bytes=snapshots==3?150:100,Total=200,State="Transferring"}};
     };
     State=new RemoteState{Status="Running"};
     Job=new RemoteJob{UpdateSource54="WindowsUpdate",AutoInstall54=true};
     int code=Updates("flow54-"+mode,true);
     bool expectedInstall=mode is "background-download" or "background-disappeared";
     if(code!=0||session.Downloads!=(mode=="background-disappeared"?1:0)||session.Installs!=(expectedInstall?1:0)||State.InstalledCount38!=1||session.Search.Online||
        (mode=="background-disappeared"&&snapshots!=2)||(mode=="background-download"&&snapshots!=4))
      throw new Exception("Existing Windows Update operation was not reused: "+mode);
    }
    foreach(string scenario in new[]{"foreign","ambiguous","paused","error","shared","unknown","queued","unrelated"}){
     var update=new Update54Fixture{Title="KB isolated",Identity=new Identity54Fixture{UpdateID=Guid.NewGuid().ToString()}};
     var session=new Session54Fixture();session.Search.Result=new Result54Fixture{Updates=new Collection54Fixture()};
     session.Search.Result.Updates.Add(update);
     fixtureCom54=name=>name=="Microsoft.Update.Session"?(object)session:name=="Microsoft.Update.UpdateColl"?new Collection54Fixture():name=="Microsoft.Update.SystemInfo"?new Info54Fixture():throw new Exception(name);
     var t=new ExistingUpdateTransfer{Id=Guid.NewGuid().ToString(),Files=1,Urls=new[]{"http://wsus.invalid/Content/fixture.cab"},SystemOwned=scenario!="foreign",Total=50,State="Transferring"};
     if(scenario=="paused")t.State="Suspended";
     if(scenario=="queued")t.State="Queued";
     if(scenario=="error")t.State="Error";
     if(scenario=="shared"){t.Urls=new[]{t.Urls[0],"http://wsus.invalid/Content/extra"};t.Files=2;}
     if(scenario=="unrelated")t.Urls[0]="http://wsus.invalid/Content/other";
     int reads=0;
     fixtureTransfers54=()=>{
      if(++reads>1)throw new Exception("Repeated BITS read "+scenario);
      return scenario=="unknown"?null:scenario=="ambiguous"?new[]{t,t}:new[]{t};
     };
     State=new RemoteState{Status="Running"};Job=new RemoteJob{UpdateSource54="WindowsUpdate",AutoInstall54=true};
     if(Updates("isolated-"+scenario,true)!=0||session.Search.Queries064!=1||session.Downloads!=1||session.Installs!=1||reads!=1)
      throw new Exception("Foreign BITS delayed or repeated WUA "+scenario);
     if(Grew066(t,new ExistingUpdateTransfer{Id=Guid.NewGuid().ToString(),Bytes=10}))throw new Exception("GUID rotation extended wait");
    }
    Console.WriteLine("PASS 066 isolated WUA / BITS: one search, one sample, no queue drain for eight cases");
    var originalBusy066=InstallerBusy37;
    try{
     var session=new Session54Fixture();
     var list=new Collection54Fixture();
     list.Add(new Update54Fixture{Title="KB deferred A",Identity=new Identity54Fixture{UpdateID=Guid.NewGuid().ToString()}});
     list.Add(new Update54Fixture{Title="KB cached B",IsDownloaded=true,Identity=new Identity54Fixture{UpdateID=Guid.NewGuid().ToString()}});
     session.Search.Result=new Result54Fixture{Updates=list};
     fixtureCom54=name=>name=="Microsoft.Update.Session"?(object)session:name=="Microsoft.Update.UpdateColl"?new Collection54Fixture():name=="Microsoft.Update.SystemInfo"?new Info54Fixture():throw new Exception(name);
     fixtureTimeout066=true;InstallerBusy37=()=>false;
     fixtureTransfers54=()=>new[]{new ExistingUpdateTransfer{Id=Guid.NewGuid().ToString(),Files=1,Urls=new[]{"http://wsus.invalid/Content/fixture.cab"},SystemOwned=true,Total=100,State="Transferring"}};
     State=new RemoteState{Status="Running"};Job=new RemoteJob{UpdateSource54="WindowsUpdate",AutoInstall54=true};
     try{Updates("two066",true);throw new Exception("Missing per-package timeout");}
     catch(UpdateObservationTimeout e) when(e.Bits){}
     string details066=File.ReadAllText(FilePath("two066.updates.json"));
     if(session.Search.Queries064!=1||session.Downloads!=0||session.Installs!=1||State.InstalledCount38!=1||
        !details066.Contains("KB deferred A")||!details066.Contains("KB cached B")||!details066.Contains("Observation066"))
      throw new Exception("An isolated BITS wait lost or blocked a second package");
     Console.WriteLine("PASS 066: first package deferred, cached second package installed with one search and zero downloads");
    }finally{InstallerBusy37=originalBusy066;fixtureTimeout066=false;}
    var resumed=new Update54Fixture{Title="Approved fixture",Identity=new Identity54Fixture{UpdateID=Guid.NewGuid().ToString()}};
    var owned=new ExistingUpdateTransfer{Id=Guid.NewGuid().ToString(),Urls=new[]{"http://wsus.invalid/Content/fixture.cab"},
     Files=1,State="Queued",SystemOwned=true};
    fixtureTransfers54=()=>new[]{owned};
    if(!MatchingQueuedTransfer223(resumed,"resume-fixture","http://wsus.invalid"))throw new Exception("Native recovery missed the existing WSUS queue");
    owned.State="Transferring";
    if(MatchingQueuedTransfer223(resumed,"resume-fixture","http://wsus.invalid"))throw new Exception("Native recovery attempted to restart a moving transfer");
    owned.State="Queued";owned.SystemOwned=false;
    if(MatchingQueuedTransfer223(resumed,"resume-fixture","http://wsus.invalid"))throw new Exception("A foreign BITS job was eligible for recovery");
    if(new WsusInstallPolicy209{AUOptions=2}.AllowsBackgroundDownload223||
       new WsusInstallPolicy209{AUOptions=4,NoAutoUpdate=1}.AllowsBackgroundDownload223||
       !new WsusInstallPolicy209{AUOptions=3}.AllowsBackgroundDownload223)
     throw new Exception("Automatic recovery ignored download policies");
    Console.WriteLine("0.54: real update flow with isolated WUA fixture: scan-only, auto-install, partial download failure, reboot boundary, empty result, Internet source and retained package metadata passed.");
   }finally{fixturePolicy54=null;fixtureCom54=null;fixtureTransfers54=null;Job=originalJob;State=originalState;}
  }
 }
}
