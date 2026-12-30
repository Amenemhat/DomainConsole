using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using DomainConsole.Shared;
namespace DomainConsole;
public partial class MainWindow {
 async Task VerifyOperation60(){
  var id062=Guid.NewGuid().ToString("D");
  var probe062=ActionScript062(new WsusReport{ComputerTargetId209=id062,RequiredUpdates=new(){
   new(){Id=id062,Revision=200},new(){Id=id062,Revision=201,Superseded54=true,PriorRevision210=true},new(){Id="bad",Revision=202}}},"http://example.test");
  if(!probe062.Contains(id062+":200")||!probe062.Contains(id062+":201")||!probe062.Contains("3 {'WSUS одобрил")||
   !probe062.Contains("$s.Online=$false")||probe062.Split(".Search(").Length!=2||probe062.Contains("CreateUpdateInstaller"))
   throw new Exception("Offline deployment diagnostics lost its bounds");
  File.WriteAllText(Path.Combine(Path.GetTempPath(),"actions062.ps1"),probe062);
  var savedWsus062=activeWsus;
  try{
  activeWsus=new WsusSettings{Host="priority.invalid"};
  var order062=new List<int>();
  var release062=new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
  var occupied062=ReportChannel062(activeWsus,false,CancellationToken.None,()=>release062.Task);
  var background062=ReportChannel062(activeWsus,false,CancellationToken.None,()=>{order062.Add(2);return Task.FromResult(2);});
  var manual062=ReportChannel062(activeWsus,true,CancellationToken.None,()=>{order062.Add(1);return Task.FromResult(1);});
  if(order062.Count>0)throw new Exception("Parallel WSUS session");
  release062.SetResult(0);
  await Task.WhenAll(occupied062,background062,manual062).WaitAsync(TimeSpan.FromSeconds(5));
  if(!order062.SequenceEqual(new[]{1,2}))throw new Exception("WSUS priority inversion");
  }finally{activeWsus=savedWsus062;}
  var stamp062=DateTimeOffset.UtcNow;
  foreach(var elapsed in new[]{40,120,160}){
   var snapshot062=new RebootSnapshot{BootUtc=stamp062.AddSeconds(-elapsed).ToString("o"),CollectedUtc=stamp062.ToString("o")};
   if(Settle062(snapshot062,120,stamp062)!=stamp062.AddSeconds(Math.Max(0,120-elapsed)))
    throw new Exception("Settle window restarted after delayed boot confirmation");
  }
  if(PreparationFailure062("DC_SUBMISSION_UNKNOWN|Обновление общего исполнителя не подтверждено. Запуск не выполнялся.")==null||
     PreparationFailure062("DC_PREPARE062|Disabled")?.Contains("Disabled")!=true||
     PreparationFailure062("DC_SUBMISSION_UNKNOWN|transport lost after Run")!=null)
   throw new Exception("Pre-dispatch failure confused with unknown delivery");
  var sample062=new WsusServerSnapshot58{Complete=true,Records=Enumerable.Range(1,312).Select(i=>new WsusServerRecord58{Id=i.ToString(),Name="pc"+i+".invalid"}).ToList()};
  var mapped062=Enumerable.Range(1,402).Select(i=>sample062.Find("pc"+i+".invalid")).ToArray();
  var chunks062=mapped062.Where(m=>m.Count==1).Select(m=>m[0].Id).Distinct().Chunk(10).ToArray();
  if(mapped062.Count(m=>m.Count==0)!=90||chunks062.Length!=32||chunks062.Last().Length!=2)
   throw new Exception("Overview sizing regression");
  var manual=new RemoteJob{Manual56=true};
  var automatic=new RemoteJob();
  var a=new TargetRecord{Host="manual-a.invalid"};
  var b=new TargetRecord{Host="manual-b.invalid"};
  var candidates=new (RemoteJob Job,TargetRecord Target)[]{(automatic,a),(automatic,b),(manual,a)};
  bool Pending(string host)=>host==a.Host;
  if(SelectReadySubmission(candidates,automatic.Id,Pending).Job!=manual)
   throw new Exception("Automatic dispatch bypassed a ready manual command.");
  if(SelectReadySubmission(candidates.Take(2),"",Pending).Target!=b)
   throw new Exception("A manual preflight stalled work on an unrelated peer or admitted automatic work on the same client.");
  if(SelectReadySubmission(candidates.Take(1),"",_=>false).Target!=a)
   throw new Exception("Automatic dispatch did not resume after manual preparation.");
  var repair610=new RemoteJob{Recovery610=true,IndependentControl=true};
  if(SelectReadySubmission(candidates.Take(2).Append((repair610,a)),"",_=>false).Job!=repair610||
     SelectReadySubmission(candidates.Append((repair610,b)),"",_=>false).Job!=manual)
   throw new Exception("Manual / recovery / background priority inverted");
  var nextIdentity=new RemoteJob{Manual56=true};
  var urgent=new RemoteJob{Manual56=true,IndependentControl=true};
  var pendingIdentity=new (RemoteJob Job,TargetRecord Target)[]{(nextIdentity,a),(urgent,b)};
  if(SelectReadySubmission(pendingIdentity,nextIdentity.Id,_=>false,new HashSet<string>{nextIdentity.Id}).Job!=urgent||
     SelectReadySubmission(pendingIdentity.Take(1),nextIdentity.Id,_=>false,new HashSet<string>{nextIdentity.Id}).Job!=null||
     SelectReadySubmission(pendingIdentity.Take(1),nextIdentity.Id,_=>false).Job!=nextIdentity)
   throw new Exception("Identity delivery either overlapped another transfer or blocked ordinary manual controls.");
  foreach(var unresolved in new[]{"Sending","Submitted","SubmissionUnknown"}){
   var target=new TargetRecord{Status=unresolved};
   if(!SubmissionCanStillRun(target,false))
    throw new Exception("A repeat click could resubmit an unconfirmed command without a cached remote status.");
  }
  if(SubmissionCanStillRun(new TargetRecord{Status="Cancelled"},false))
   throw new Exception("A known cancelled submission prevents an explicit new attempt.");
  int reads=0;
  var recovered=await ReadIdentityWithRetry(a,(_,_)=>++reads==1
   ?Task.FromException<ClientIdentity58>(new TimeoutException())
   :Task.FromResult(new ClientIdentity58{Name="identity-recovered"}),CancellationToken.None);
  if(reads!=2||recovered.Name!="identity-recovered")throw new Exception("Transient identity read was not retried exactly once");
  reads=0;
  try{await ReadIdentityWithRetry(a,(_,_)=>{reads++;return Task.FromException<ClientIdentity58>(new TimeoutException());},CancellationToken.None);
   throw new InvalidOperationException("Identity read hid a persistent timeout");}
  catch(TimeoutException) when(reads==2){}
  var observedAt=DateTimeOffset.UtcNow;
  var approvedIdentity=new ClientIdentity58{
   Address=a.Host,Name=a.Host,Machine="11111111-1111-1111-1111-111111111111",SusClientId="22222222-2222-2222-2222-222222222222",
   Server="http://wsus:8530",StatusServer="http://wsus:8530",UseWUServer=1,At=observedAt.ToString("o"),
   VerifiedSource="http://wsus.invalid:8530",ServerId="33333333-3333-3333-3333-333333333333",SourceCheckedAt=observedAt.ToString("o")
  };
  var currentIdentity=Store.Clone(approvedIdentity);
  var wsus=new WsusSettings{Host="wsus.invalid"};
  if(!ReuseIdentityForRepair(approvedIdentity,currentIdentity,a,wsus,observedAt)||
     ReuseIdentityForRepair(approvedIdentity,currentIdentity,b,wsus,observedAt)||
     ReuseIdentityForRepair(approvedIdentity,currentIdentity,a,new WsusSettings{Host="other.invalid"},observedAt))
   throw new Exception("An identity read was not tied to its approved endpoint and WSUS server.");
  currentIdentity.SourceCheckedAt=observedAt.AddMinutes(-11).ToString("o");
  if(ReuseIdentityForRepair(approvedIdentity,currentIdentity,a,wsus,observedAt))
   throw new Exception("An expired WSUS alias proof was reused.");
  currentIdentity.SourceCheckedAt=approvedIdentity.SourceCheckedAt;
  currentIdentity.StatusServer="http://other.invalid:8530";
  if(ReuseIdentityForRepair(approvedIdentity,currentIdentity,a,wsus,observedAt))
   throw new Exception("An identity read survived a changed reporting server.");
  if(!DeliveryMayHaveStarted(new IOException("DC_SUBMISSION_UNKNOWN|WinRM connection lost"))||
   DeliveryMayHaveStarted(new IOException("WinRM connection failed before dispatch")))
   throw new Exception("Pre-dispatch and post-dispatch transport failures were conflated");
  await VerifyManualPartialDispatch60(a,b).WaitAsync(TimeSpan.FromSeconds(10));
  await VerifyStopAndReplace259().WaitAsync(TimeSpan.FromSeconds(10));
  await VerifyStopBeforeReceipt195().WaitAsync(TimeSpan.FromSeconds(10));
  var selected=ComputerGrid.SelectedItem;var tab=MainTabs.SelectedItem;int theme=Theme.Current;
  var row=new ComputerRow(new(){Host="operation60.invalid",Name="OPERATION-60"});
  var now=DateTimeOffset.UtcNow;var state=new RemoteState{Status="Completed",Stage="Поиск завершён",Started=now.AddMinutes(-2).ToString("o"),Updated=now.ToString("o"),Ended=now.ToString("o")};
  var job=new RemoteJob{OutputChannel="WSUS",Manual56=true,Steps=new(){new(){Kind="UpdateScan"}},Targets=new(){new(){Host=row.Host,Name=row.Name,Status="Completed",State=state}}};
  Computers.Add(row);History.Insert(0,job);ComputerGrid.SelectedItem=row;MainTabs.SelectedItem=WsusTab;
  try{
   preparing60[PreparationKey60(row.Host,"WSUS")]=("WSUS","WSUS decision",now);
   if(WorkState60(row,false)!=null||WorkState60(row,true)?.Text.StartsWith("WSUS decision")!=true)throw new Exception("WSUS preparation leaked into command lane");
   preparing60[PreparationKey60(row.Host,"Commands")]=("Commands","Command prepare",now);
   if(WorkState60(row,false)?.Text.StartsWith("Command prepare")!=true)throw new Exception("Independent command preparation missing");
   preparing60.Remove(PreparationKey60(row.Host,"Commands"));if(WorkState60(row,true)?.Text.StartsWith("WSUS decision")!=true)throw new Exception("Command completion cleared WSUS preparation");preparing60.Remove(PreparationKey60(row.Host,"WSUS"));
   reportWaiting[row.Host]=new(){Id=job.Id,Server54=OverviewServer,Until=now.AddMinutes(10),Requested54=now,Next=now.AddMinutes(1)};
   UpdateWsusStage();RefreshActivity();UpdateLayout();
   if(!CurrentStage.Text.Contains("Ожидаем новый отчёт")||!CurrentProgressMotion.IsIndeterminate||!CurrentProgressMotion.IsVisible||!Equals(CurrentProgressMotion.Tag,"slow")||!row.WorkBusy||!WsusStopButton.IsEnabled)throw new Exception("Completed scan lost end-to-end report waiting progress");
   CurrentProgressMotion.ApplyTemplate();var busy=(Border)CurrentProgressMotion.Template.FindName("SlowTrack",CurrentProgressMotion);
   await Task.Delay(150);double first=((TranslateTransform)busy.OpacityMask.RelativeTransform).X;await Task.Delay(350);double second=((TranslateTransform)busy.OpacityMask.RelativeTransform).X;
   if(Math.Abs(first-second)<0.01)throw new Exception("Progress template does not actually animate");
   row.SetService43("Чтение флагов и активности");manualLinkReads31.Add(row.Host);RefreshCollector44(row.Host);RenderWork60(row);UpdateLayout();
   if(!CollectorBusy53.IsIndeterminate||LinkBusy60.Visibility!=Visibility.Visible||!CollectorBusy53.IsDescendantOf(CollectorDetails54)||!LinkBusy60.IsDescendantOf(HeaderLink))throw new Exception("Mini progress is not inside its active button");
   bool paused60=TransportBudget41.Paused;try{TransportBudget41.Paused=true;RefreshCollector44(row.Host);if(!CollectorBusy53.IsIndeterminate)throw new Exception("Active manual read hidden by background pause");}finally{TransportBudget41.Paused=paused60;RefreshCollector44(row.Host);}
   foreach(int color in new[]{0,1,2}){Theme.Apply(color,false);UpdateWsusStage();foreach(var size in new[]{(1280d,720d),(1920d,1080d)})CaptureContent38("operation60-wait-"+color+"-"+size.Item1,size.Item1,size.Item2);}
   manualLinkReads31.Remove(row.Host);RenderWork60(row);if(LinkBusy60.Visibility==Visibility.Visible||!CollectorBusy53.IsIndeterminate)throw new Exception("Connection completion stopped collector progress");
   row.SetService43("");RefreshCollector44(row.Host);if(CollectorBusy53.Visibility==Visibility.Visible)throw new Exception("Idle collector still animates");
   reportWaiting[row.Host].Until=now.AddMinutes(-1);UpdateWsusStage();if(CurrentProgressMotion.Visibility==Visibility.Visible||!CurrentStage.Text.Contains("не получен за 10 минут"))throw new Exception("Expired report wait animates forever");
   reportWaiting.Remove(row.Host);UpdateWsusStage();if(CurrentProgressMotion.Visibility==Visibility.Visible)throw new Exception("Completed operation still animates");
   confirmedJobs.Add(job.Id+row.Host);liveConnections.Add(row.Host);clientConnections[row.Host]=new(){LastSuccess=DateTimeOffset.UtcNow};
   job.OutputChannel="Commands";job.Steps[0].Kind="CMD";job.Targets[0].Status=state.Status="Running";state.Ended="";state.Stage="SFC: проверка";state.Progress=37;MainTabs.SelectedItem=CommandsTab;
   UpdateWsusStage();UpdateLayout();if(CommandActivity60.Visibility!=Visibility.Visible||CommandProgress60.Value!=37)throw new Exception("Commands have no process/progress banner");
   foreach(int color in new[]{0,1,2}){Theme.Apply(color,false);UpdateWsusStage();foreach(var size in new[]{(1280d,720d),(1920d,1080d)})CaptureContent38("operation60-command-"+color+"-"+size.Item1,size.Item1,size.Item2);}
   state.Progress=null;UpdateWsusStage();if(!CommandProgress60.IsIndeterminate)throw new Exception("Silent command lost running indication");
   VerifyOlderCommandStop195(row,job);
   job.Targets[0].Status=state.Status="Completed";state.Ended=now.ToString("o");UpdateWsusStage();if(CommandActivity60.Visibility!=Visibility.Collapsed)throw new Exception("Command indicator survived completion");
   var choice=new UpdateConflictChoice(this,"Modeless decision fixture",false);var deciding=choice.Decide60();await Task.Delay(30);if(deciding.IsCompleted||!IsEnabled)throw new Exception("Conflict decision blocked parent workspace");choice.Close();if(await deciding)throw new Exception("Closing conflict decision accepted launch");
   File.WriteAllText(Path.Combine(Path.GetTempPath(),"ui-operation60.txt"),"PASS actual moving animation; terminal scan awaiting report; timeout; command with and without percent; completion; modeless conflict decision; three themes and two sizes");
  }finally{confirmedJobs.Remove(job.Id+row.Host);liveConnections.Remove(row.Host);clientConnections.Remove(row.Host);preparing60.Remove(PreparationKey60(row.Host,"Commands"));preparing60.Remove(PreparationKey60(row.Host,"WSUS"));manualLinkReads31.Remove(row.Host);reportWaiting.Remove(row.Host);History.Remove(job);Computers.Remove(row);ComputerGrid.SelectedItem=selected;MainTabs.SelectedItem=tab;Theme.Apply(theme,false);ShowCurrent();}
 }
 async Task VerifyStopBeforeReceipt195(){
  var job=new RemoteJob{Manual56=true,OutputChannel="Commands",Steps=new(){new(){Kind="CMD"}}};
  var target=new TargetRecord{Host="sending195.invalid",Status="Sending"};
  string key=StopKey195(job.Id,target.Host);
  var delivery=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
  sendingReceipts195.Add(key,delivery);
  int requests=0;
  try{
   var pending=RequestStop195(job,target,"now",(selected,id,mode)=>{
    if(selected!=target||id!=job.Id||mode!="now")throw new Exception("Stop was routed to a different job or host.");
    return Task.FromResult(new CancellationReply{Status=++requests==1?"NotSubmitted":"Cancelled"});
   });
   if(pending.IsCompleted||requests!=1)throw new Exception("Missing in-flight job was treated as already stopped.");
   target.Status="Submitted";
   delivery.SetResult();
   if((await pending).Status!="Cancelled"||requests!=2)throw new Exception("Stop was lost during dispatch, or resent more than once.");
  }finally{sendingReceipts195.Remove(key);}
 }
 void VerifyOlderCommandStop195(ComputerRow row,RemoteJob running){
  var completed=new RemoteJob{OutputChannel="Commands",Targets=new(){new(){Host=row.Host,Status="Completed"}}};
  var target=running.Targets[0];
  string key=StopKey195(running.Id,row.Host);
  History.Insert(0,completed);
  try{
   if(ExecutionRow(row,false).JobId==running.Id||ActiveWork60(row.Host,false).Job!=running)
    throw new Exception("An older active command did not remain the target of the command banner and Stop.");
   RefreshActivity();
   if(!StopButton.IsEnabled)throw new Exception("A newer completed command disabled Stop for the older active command.");
   commandStops195[key]=(DateTimeOffset.UtcNow,"Остановка запрошена; завершение не подтверждено.");
   RenderWork60(row);
   if(CommandProgress60.IsIndeterminate||CommandProgress60.Visibility==Visibility.Visible||!CommandStage60.Text.Contains("не подтверждено"))
    throw new Exception("A pending cancellation still looked like execution.");
   commandStops195.Remove(key);
   target.OutputReceivedUtc58=DateTimeOffset.UtcNow.AddMinutes(-3).ToString("o");
   if(WorkState60(row,false)?.Busy==true)throw new Exception("An older command animated on stale evidence.");
  }finally{
   target.OutputReceivedUtc58="";
   commandStops195.Remove(key);
   History.Remove(completed);
  }
 }
 async Task VerifyStopAndReplace259(){
  var host="stop259.invalid";
  var target=new TargetRecord{Host=host,Name=host,Status="Running",State=new(){Stage="Поиск",Status="Running"}};
  var row=new ComputerRow(target);
  var job=new RemoteJob{OutputChannel="WSUS",Manual56=true,Steps=new(){new(){Kind="UpdateScan"}},Targets=new(){target}};
  var remoteDone=new TaskCompletionSource<CancellationReply>(TaskCreationOptions.RunContinuationsAsynchronously);
  int calls=0;
  var oldRun=new ClientScenario215{JobId=job.Id,Attempts=3,Exhaustions=2,Started=DateTimeOffset.UtcNow,Extended223=true};
  scenarios215[host]=oldRun;
  History.Insert(0,job);
  try{
   long oldCommand063=Generation063(host,"Commands"),oldCheck063=Generation063(host,"WSUS");
   EndLocal259(row,true);
   if(Generation063(host,"Commands")!=oldCommand063||Generation063(host,"WSUS")==oldCheck063||Quiet259(host)||!ReferenceEquals(scenarios215[host],oldRun))
    throw new Exception("Search replacement affected an independent operation");
   replaced063.Remove(host);
   var stop=StopClient259(row,cancel:(_,_,_)=>{calls++;return remoteDone.Task;});
   var deadline=quiet259[host];
   var same=StopClient259(row);
   if(same.IsCompleted||quiet259[host]!=deadline||CanStop060(row))throw new Exception("Repeated Stop renewed the pause or left the button enabled");
   var next=ReplaceCheck259(row);
   var duplicate=await ReplaceCheck259(row);
   if(stop.IsCompleted||next.IsCompleted||duplicate||!Held259(host)||Held259("other259.invalid")||
      ReferenceEquals(oldRun,scenarios215[host])||scenarios215[host].Attempts!=3||scenarios215[host].JobId!=""||calls!=1)
    throw new Exception("Stop did not isolate the selected target or a replacement ran early");
   remoteDone.SetResult(new(){Status="Cancelled",Message="Fixture completed"});
   if(!await stop||!await next||target.Status!="Cancelled"||calls!=1)
    throw new Exception("Stop did not release exactly one pending check");
   var until=quiet259[host];
   ReturnDue259(until.AddTicks(-1));
   if(!quiet259.ContainsKey(host))throw new Exception("Stop hold ended early");
   ReturnDue259(until);
   if(Held259(host)||scenarios215[host].Exhaustions!=2)throw new Exception("Stop hold became permanent or cleared failures");
   File.WriteAllText(Path.Combine(Path.GetTempPath(),"ui-stop259.txt"),"PASS host isolation, stop in flight, double replacement, verified exit, timed eligibility, preserved counters");
  }finally{
   History.Remove(job);scenarios215.Remove(host);quiet259.Remove(host);epoch259.Remove(host);
   QueueWrite236(QuietFile259,quiet259);SaveScenarios215();Save();
  }
 }
 async Task VerifyManualPartialDispatch60(TargetRecord a,TargetRecord b){
  var refused062=new TargetRecord{Host="preflight.invalid",Status="Sending"};
  var denied062=new RemoteJob{Manual56=true,OutputChannel="Commands",Targets=new(){refused062}};
  History.Insert(0,denied062);
  try{
   int prepares062=0;
   await SendOne(denied062,refused062,deploy:(_,_)=>{
    prepares062++;
    throw new IOException("DC_PREPARE062|Disabled");
   });
   if(prepares062!=1||refused062.Status!="Failed"||refused062.State?.Stage!="Подготовка SYSTEM"||
      !refused062.Output.Contains("Disabled")||SubmissionCanStillRun(refused062,false)||confirmedJobs.Contains(denied062.Id+refused062.Host))
    throw new Exception("Rejected preparation treated as a submitted job");
  }finally{History.Remove(denied062);}
  var first=new RemoteJob{Manual56=true,OutputChannel="Commands",Targets=new(){a}};
  var second=new RemoteJob{Manual56=true,OutputChannel="Commands",Targets=new(){b}};
  a.Status=b.Status="Sending";
  var receipt=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
  int firstCalls=0,secondCalls=0;
  History.Insert(0,first);History.Insert(0,second);
  try{
   var uncertain=SendOne(first,a,deploy:(_,_)=>{firstCalls++;return receipt.Task;});
   await SendOne(second,b,deploy:(_,_)=>{secondCalls++;return Task.CompletedTask;});
   if(uncertain.IsCompleted||b.Status!="Submitted")throw new Exception("Ready peer was blocked by another host's receipt");
   receipt.SetException(new IOException("DC_SUBMISSION_UNKNOWN|WinRM disconnected after dispatch"));
   await uncertain;
   if(a.Status!="SubmissionUnknown"||!SubmissionCanStillRun(a,false)||firstCalls!=1||secondCalls!=1||b.Status!="Submitted")
    throw new Exception("Partial manual dispatch lost or replayed an indeterminate result");
  }finally{
   History.Remove(first);History.Remove(second);
   confirmedJobs.Remove(first.Id+a.Host);confirmedJobs.Remove(second.Id+b.Host);
   Save();
  }
 }
}
