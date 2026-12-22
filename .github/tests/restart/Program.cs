using DomainConsole;
using DomainConsole.Shared;
using System.IO;
using System.Reflection;
using System.Windows;
static class RestartTest {
 [STAThread] static void Main(string[] args){
  if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true")throw new Exception();
  Application.ResourceAssembly=typeof(MainWindow).Assembly;
  var app=new App();app.InitializeComponent();Theme.Apply(0,false);
  Environment.SetEnvironmentVariable("DOMAINCONSOLE_PAUSE_SMOKE43","1");
  const string host="audit.fixture.invalid";
  var now=DateTimeOffset.UtcNow;
  string mode=args[0];
  if(mode=="write"){
   Store.Write("client-connections.json",new Dictionary<string,ClientConnectionState>{[host]=new(){Error="A task was canceled.",Lost38=true,Failures38=3,LastSuccess=now.AddMinutes(-4)}});
   Store.Write("auto-service31.json",true);
  }
  var w=new MainWindow();
  var f=BindingFlags.NonPublic|BindingFlags.Instance;
  object Call(string method,params object[] p)=>typeof(MainWindow).GetMethod(method,f)!.Invoke(w,p)!;
  T Get<T>(string field)=>(T)typeof(MainWindow).GetField(field,f)!.GetValue(w)!;
  var queue=Get<Queue<(RemoteJob Job,TargetRecord Target)>>("queue");
  var link=Get<Dictionary<string,ClientConnectionState>>("clientConnections")[host];
  if(link.Lost38||link.Failures38!=0||link.LastSuccess==default)throw new Exception("Stale lost state restored");
  if(mode=="write"){
   var t=new TargetRecord{Host=host,Name="audit",ConnectionSnapshot=true};
   var j=new RemoteJob{Name="fixture",OutputChannel="WSUS",Targets=new(){t},Steps=new(){new(){Kind="UpdateScan"}},InstallScope209=new(){RequestReport215=true}};
   w.History.Add(j);
   for(int i=0;i<14;i++){
    t.Status="Sending";
    if(!(bool)Call("DeferBusy249",j,t,new PollWait42("Busy","no local admission",120)))throw new Exception("Busy discarded");
   }
   if(queue.Count!=1||queue.Peek().Job.Id!=j.Id)throw new Exception("Duplicate in original window");
   foreach(string status in new[]{"Cancelled","SubmissionUnknown","LaunchRejected","Submitted"}){
    var other=Store.Clone(j);other.Id=Guid.NewGuid().ToString();other.Targets[0].Status=status;w.History.Add(other);
   }
   Store.Write("history.json",w.History.ToList());
   File.WriteAllText("job-key.txt",j.Id);
   Console.WriteLine("PASS 14 attempts -> one entry, retained id "+j.Id);
  }else{
   Call("RestoreDeferred249");Call("RestoreDeferred249");
   if(queue.Count!=1||queue.Peek().Job.Id!=File.ReadAllText("job-key.txt"))throw new Exception($"Restart duplicated or dropped entry: {queue.Count}");
   var (j,t)=queue.Peek();
   if((bool)Call("CanSend249",j,t,"")||!(bool)Call("CanSend249",j,t,j.Id))throw new Exception("Deferred or manual admission");
   t.RetryDelivery249=now.AddSeconds(-1);
   if(!(bool)Call("CanSend249",j,t,""))throw new Exception("Retry blocked after deadline");
   Console.WriteLine("PASS new process retained original id "+j.Id+" without replaying cancelled, rejected, uncertain or delivered jobs");
   foreach(string operation in new[]{"фоновая активность","флаги и аптайм","результат задания"}){
    for(int repeat=0;repeat<3;repeat++)Call("ReadFailed34",host,operation,new TaskCanceledException("A task was canceled."),j.Id);
   }
   if((bool)Call("ActivityDue255",host,t)||link.Failures38!=0||link.Lost38)throw new Exception("Shared backoff or link failure");
   Call("ReadSucceeded34",host,"результат задания");
   if(!(bool)Call("ReadDue34",host+"|результат задания")||(bool)Call("ReadDue34",host+"|флаги и аптайм")||(bool)Call("ActivityDue255",host,t))throw new Exception("Read domains merged");
   Call("ReadSucceeded34",host,"фоновая активность");
   if(!(bool)Call("ActivityDue255",host,t))throw new Exception("Recovered activity still delayed");
   Console.WriteLine("PASS isolated 3 x 3 failures with independent recovery and real backoff, no link damage");
   t.Status="Running";t.State=new(){Status="Running",Stage="known-stage",Updated=now.AddHours(-1).ToString("o")};j.Created=now.AddDays(-40).ToString("o");
   var gap=Call("ObservationGap60",j,t,now);
   string text=(string)gap.GetType().GetProperty("Text")!.GetValue(gap)!;
   if(!text.Contains("Результат неизвестен")||!text.Contains("known-stage")||(bool)gap.GetType().GetProperty("Busy")!.GetValue(gap)!)throw new Exception("Stale activity");
   t.Status="Completed";t.State.Status="Completed";
   if(Call("ObservationGap60",j,t,now)!=null)throw new Exception("Completion hidden");
   Console.WriteLine("PASS expired wait is idle with known last stage, late completion has priority");
  }
  if(File.Exists(Path.Combine(AppContext.BaseDirectory,"poll-network43.txt")))throw new Exception("Unexpected network");
  Console.WriteLine("PASS no transport or client dispatch");
 }
}