using System.IO;
using System.Text;
namespace DomainConsole;
public partial class MainWindow {
 bool outputCleanupBusy58;DateTimeOffset nextOutputCleanup58=DateTimeOffset.UtcNow.AddMinutes(1);
 async Task CleanOutput58(){
  if(closing||outputCleanupBusy58||DateTimeOffset.UtcNow<nextOutputCleanup58)return;outputCleanupBusy58=true;nextOutputCleanup58=DateTimeOffset.UtcNow.AddHours(1);
  try{
   var limits=Store.Read("history-limits58.json",new HistoryLimits58());limits.Validate();
   var hosts=Computers.Select(r=>r.Host).Concat(History.SelectMany(j=>j.Targets.Select(t=>t.Host))).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
   foreach(var host in hosts){
    if(closing)return;
    if(!Directory.Exists(EventFolder31(host)))continue;
    var task=WriteEvents39(host,new(),eventWrites39.GetValueOrDefault(host)??Task.CompletedTask,Store.Read("event-days31.json",30));eventWrites39[host]=task;await task;
   }
   var eligible=History.SelectMany(j=>j.Targets.Select(t=>(Job:j,Target:t))).Where(x=>!ActiveTarget(x.Target)&&x.Target.State!=null&&x.Target.State.DiagnosticStatus is not ("Pending" or "Running" or "LegacyRunning")&&x.Target.State.RestoreStatus is not ("Pending" or "InterventionRequired")&&!IdentityConflict58(x.Target.Host)&&DateTimeOffset.TryParse(x.Target.State.Ended,out _)).ToList();
   var snapshot=eligible.Select(x=>(Key:x.Job.Id+"|"+x.Target.Host,Host:x.Target.Host,At:DateTimeOffset.Parse(x.Target.State!.Ended),Output:x.Target.Output,Folder:Path.Combine(Store.Root,"Logs",x.Target.Host+"_"+x.Job.Id),Archived:archivedJobs.Contains(x.Job.Id+x.Target.Host))).ToList();
   var removal=await Task.Run(()=>{
    var diagnostic060=Path.Combine(Store.Root,"Diagnostics");
    foreach(var folder060 in new[]{Store.Root,diagnostic060}){
     if(!Directory.Exists(folder060)||File.GetAttributes(folder060).HasFlag(FileAttributes.ReparsePoint))continue;
     var now060=DateTime.UtcNow;
     foreach(var file060 in Directory.EnumerateFiles(folder060).Where(x=>x.EndsWith(".tmp",StringComparison.OrdinalIgnoreCase)||
        folder060==diagnostic060&&x.EndsWith(".json",StringComparison.OrdinalIgnoreCase))){
      try{
       string name060=Path.GetFileName(file060);
       bool temp060=System.Text.RegularExpressions.Regex.IsMatch(name060,@"^[a-zA-Z0-9._-]+\.json\.[0-9a-f]{32}\.tmp$");
       if(!temp060&&!System.Text.RegularExpressions.Regex.IsMatch(name060,@"^(read|poll42|timing)-[a-fA-F0-9]{64}(-job)?\.json$"))continue;
       if(File.GetLastWriteTimeUtc(file060)>=now060.AddDays(temp060?-2:-30)||
          File.GetAttributes(file060).HasFlag(FileAttributes.ReparsePoint))continue;
       using(var test060=File.Open(file060,FileMode.Open,FileAccess.Read,FileShare.None)){}
       File.Delete(file060);
      }catch(IOException){}catch(UnauthorizedAccessException){}
     }
    }
    var logs060=Path.Combine(Store.Root,"Logs");
    if(Directory.Exists(logs060)&&!File.GetAttributes(logs060).HasFlag(FileAttributes.ReparsePoint)){
     foreach(var dir in Directory.EnumerateDirectories(logs060,".staging-*").Take(32)){
      try{
       if(!Guid.TryParseExact(Path.GetFileName(dir).Substring(9),"N",out _)||
          File.GetAttributes(dir).HasFlag(FileAttributes.ReparsePoint)||Directory.GetLastWriteTimeUtc(dir)>DateTime.UtcNow.AddDays(-2))continue;
       var entries=Directory.EnumerateFileSystemEntries(dir).Take(513).ToArray();
       if(entries.Length>512||entries.Any(x=>(File.GetAttributes(x)&(FileAttributes.Directory|FileAttributes.ReparsePoint))!=0||
          File.GetLastWriteTimeUtc(x)>DateTime.UtcNow.AddDays(-2)))continue;
       foreach(var file in entries)File.Delete(file);
       Directory.Delete(dir,false);
      }catch(IOException){}catch(UnauthorizedAccessException){}
     }
    }
    var files=new Dictionary<string,string>();var candidates=new List<OutputCandidate58>();
    foreach(var item in snapshot){
     candidates.Add(new("output|"+item.Key,item.Host,item.At,Encoding.UTF8.GetByteCount(item.Output)));
     if(!item.Archived||!Directory.Exists(item.Folder)||(File.GetAttributes(item.Folder)&FileAttributes.ReparsePoint)!=0)continue;
     foreach(var path in Directory.GetFiles(item.Folder)){
      var info=new FileInfo(path);if((info.Attributes&FileAttributes.ReparsePoint)!=0||info.Name is "status.json" or "job.json" or "updates.json")continue;
      string key="file|"+path;files[key]=path;candidates.Add(new(key,item.Host,item.At,info.Length));
     }
    }
    var expired=OutputRetention58.Expired(candidates,DateTimeOffset.UtcNow,limits);
    foreach(var key in expired.Where(files.ContainsKey)){try{File.Delete(files[key]);}catch(IOException){}catch(UnauthorizedAccessException){}}
    return expired;
   });
   if(closing)return;bool changed=false;
   var byKey=snapshot.ToDictionary(x=>x.Key,StringComparer.OrdinalIgnoreCase);
   foreach(var item in eligible){
    var original=byKey[item.Job.Id+"|"+item.Target.Host];
    if((original.Archived||item.Target.Status!="InterventionRequired")&&removal.Contains("output|"+original.Key)&&!ActiveTarget(item.Target)&&item.Target.Output==original.Output){item.Target.Output="## Результат\nПодробный вывод удалён по сроку или лимиту хранения. Статус задания и результаты обновлений сохранены.\nЗавершено: "+Display36.Date(item.Target.State!.Ended);changed=true;}
   }
   if(changed){Save();if(ComputerGrid.SelectedItem is ComputerRow row)ShowCurrent();}
  }catch(Exception ex){Notify("Очистка подробных журналов отложена: "+ConnectionBrief31(ex.Message));}
  finally{outputCleanupBusy58=false;}
 }
}
