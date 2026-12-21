using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows.Threading;
namespace DomainConsole;

// The dispatcher owns the model. The disk writer sees only detached byte arrays.
public partial class MainWindow {
 readonly DispatcherTimer paint236=new(DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(110)};
 readonly DispatcherTimer save236=new(DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(350)};
 readonly DispatcherTimer poll236=new(DispatcherPriority.Background){Interval=TimeSpan.FromSeconds(1)};
 bool reports236;
 bool painting236,activity236,attention236,rows236,history236;
 long refreshCount236,writeCount236;
 readonly Dictionary<string,Func<byte[]>> pending236=new();
 readonly Dictionary<string,byte[]> saved236=new();
 Task writer236=Task.CompletedTask;
 bool Batch236=>!closing&&timer.IsEnabled;
 void Initialize236(){
  paint236.Tick+=(_,_)=>Guard(PaintPending236);
  save236.Tick+=async(_,_)=>await Guard(FlushPending236);
  poll236.Tick+=async(_,_)=>{
   if(closing||!timer.IsEnabled||!History.Any())return;
   if(fixture236)return;
   await Guard(PollRows43);
  };
  if(timer.IsEnabled)poll236.Start();
 }
 void Invalidate236(){if(!paint236.IsEnabled)paint236.Start();}
 void PaintPending236(){
  paint236.Stop();
  if(painting236||closing)return;
  bool all=rows236,work=activity236,attention=attention236;
  rows236=activity236=attention236=false;
  painting236=true;
  try{
   if(all)RefreshOutcomes();
   else {if(work)RefreshActivity();if(attention)RefreshAttentionButton();}
  }finally{painting236=false;}
 }
 void QueueWrite236<T>(string file,T value){
  if(!Batch236&&!closing){Store.Write(file,value);return;}
  pending236[file]=()=>JsonSerializer.SerializeToUtf8Bytes(value,Store.Options);
  if(!closing&&!save236.IsEnabled)save236.Start();
 }
 void ScheduleReports236(){
  reports236=true;
  if(!closing&&!save236.IsEnabled)save236.Start();
 }
 void ScheduleHistory236(){
  if(!Batch236&&!closing){
   Store.Write("library.json",Library.ToList());Store.Write("history.json",History.ToList());
   if(MainTabs.SelectedItem==HistoryTab)RefreshHistoryRows();
   return;
  }
  history236=true;
  if(!closing&&!save236.IsEnabled)save236.Start();
 }
 async Task FlushPending236(){
  save236.Stop();
  // Only one snapshot in flight. Calls during a write set the next dirty flags.
  if(!writer236.IsCompleted){await writer236;if(!writer236.IsCompleted){await FlushPending236();return;}}
  if(!history236&&!reports236&&pending236.Count==0)return;
  bool reports=reports236;reports236=false;
  var batch=pending236.ToArray();pending236.Clear();
  bool history=history236;history236=false;
  var done=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
  writer236=done.Task;
  try{
   var data=new Dictionary<string,byte[]>();
   foreach(var (file,capture) in batch)data[file]=capture();
   var reportParts=new List<(string Key,byte[] Bytes)>();
   if(reports){
    var clock=Stopwatch.StartNew();
    foreach(var item in reportCache.ToArray()){
     reportParts.Add((item.Key,JsonSerializer.SerializeToUtf8Bytes(item.Value,Store.Options)));
     if(!closing&&clock.ElapsedMilliseconds>=7){await Dispatcher.Yield(DispatcherPriority.Background);clock.Restart();}
    }
   }
   var jobs=history?History.ToArray():null;
   var pieces=new List<byte[]>();
   if(jobs!=null){
    data["library.json"]=JsonSerializer.SerializeToUtf8Bytes(Library.ToList(),Store.Options);
    var slice=Stopwatch.StartNew();
    foreach(var job in jobs){
     pieces.Add(JsonSerializer.SerializeToUtf8Bytes(job,Store.Options));
     if(!closing&&slice.ElapsedMilliseconds>=7){await Dispatcher.Yield(DispatcherPriority.Background);slice.Restart();}
    }
    if(!closing&&MainTabs.SelectedItem==HistoryTab)RefreshHistoryRows();
   }
   await Task.Run(()=>{
    if(reports){
     using var buffer=new MemoryStream();
     using(var json=new Utf8JsonWriter(buffer)){
      json.WriteStartObject();
      foreach(var (key,bytes) in reportParts){json.WritePropertyName(key);json.WriteRawValue(bytes,true);}
      json.WriteEndObject();
     }
     data["wsus-report-cache.json"]=buffer.ToArray();
    }
    if(jobs!=null){
     using var buffer=new MemoryStream();
     using(var json=new Utf8JsonWriter(buffer)){
      json.WriteStartArray();foreach(var piece in pieces)json.WriteRawValue(piece,true);json.WriteEndArray();
     }
     data["history.json"]=buffer.ToArray();
    }
    foreach(var (file,bytes) in data){
     var digest=System.Security.Cryptography.SHA256.HashData(bytes);
     if(saved236.TryGetValue(file,out var last)&&last.AsSpan().SequenceEqual(digest))continue;
     lock(Store.DataLock57)DataBackup57.DurableReplace(Path.Combine(Store.Root,file),bytes);
     saved236[file]=digest;writeCount236++;
    }
   });
  }catch{
   history236|=history;reports236|=reports;
   foreach(var (file,capture) in batch)pending236.TryAdd(file,capture);
   throw;
  }finally{done.SetResult();}
 }
 async Task Drain236(){
  do{await FlushPending236();}while(!writer236.IsCompleted||history236||reports236||pending236.Count!=0);
 }
}
