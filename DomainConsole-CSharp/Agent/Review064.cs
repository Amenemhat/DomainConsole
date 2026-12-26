using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Security.Principal;
using Microsoft.Win32;
using DomainConsole.Shared;
namespace DomainConsole.Agent {
 internal static partial class Program {
  public sealed class ActionCache064 {
   public string Key {get;set;}
   public string Summary {get;set;}
   public bool Detection {get;set;}
   public bool Complete066 {get;set;}
  }
  static string ActionName064(int value){
   switch(value){
    case 1:return "Installation · назначено к установке";
    case 2:return "Uninstallation · удаление";
    case 3:return "Detection · только проверка применимости";
    case 4:return "OptionalInstallation · необязательная установка";
    default:return "назначение не установлено";
   }
  }
  static void ReviewActions064(object raw,WsusInstallScope209 scope){
   State.ActionSummary064=State.ActionReport064="";State.Detection064=State.EmptyOffers064=false;
   try{
    dynamic found=raw;
    if((int)found.Warnings.Count!=0||!WindowsIdentity.GetCurrent().IsSystem||
       !WsusInstallScope209.SameUri(State.Server061,scope.Server)||!Guid.TryParse(scope.ClientId,out var id)||id==Guid.Empty)return;
    using(var key=Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate")){
     if(!Guid.TryParse(Convert.ToString(key?.GetValue("SusClientId")),out var actual)||actual!=id)return;
    }
    var missing=new SortedSet<string>(scope.Updates,StringComparer.OrdinalIgnoreCase);
    for(int i=0;i<(int)found.Updates.Count;i++){
     dynamic u=found.Updates.Item(i);
     missing.Remove(WsusInstallScope209.UpdateKey((string)u.Identity.UpdateID,(int)u.Identity.RevisionNumber));
    }
    if(missing.Count==0)return;
    State.ActionReport064=scope.ReportKey210;
    State.EmptyOffers064=missing.Count<=16&&missing.Count==scope.Updates.Count;
    var where=new List<string>();
    foreach(string pair in missing.Take(16)){
     var parts=pair.Split(':');
     if(parts.Length!=2||!Guid.TryParseExact(parts[0],"D",out var guid)||!int.TryParse(parts[1],out var rev)||rev<=0)throw new FormatException("Неверный ID или ревизия");
     where.Add("(UpdateID='"+guid.ToString("D")+"' and DeploymentAction=*)");
    }
    var root=Directory.GetParent(Folder).FullName;
    var file=Path.Combine(root,"actions064.json");
    var epoch=File.GetCreationTimeUtc(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"SoftwareDistribution","DataStore","DataStore.edb"));
    string key064=scope.ReportKey210+"|"+scope.Server+"|"+id+"|"+epoch.Ticks+"|"+string.Join(",",missing);
    using(var lease=File.Open(file+".lock",FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None)){
     ActionCache064 cache=null;
     if(File.Exists(file)&&new FileInfo(file).Length<262144)try{cache=Json.Deserialize<ActionCache064>(File.ReadAllText(file));}catch(ArgumentException){}
     if(cache==null||cache.Key!=key064){
      string at=DateTime.Now.ToString("dd.MM.yyyy HH:mm")+" · ";
      cache=new ActionCache064{Key=key064,Summary=at+"результат проверки каталога не получен"};
      WriteJson(file,cache);
      try{ReadLocal064(cache,where,missing,at);}
      catch(Exception error){cache.Detection=false;State.EmptyOffers064=false;cache.Summary=at+"локальная проверка неполна · "+error.Message;}
      WriteJson(file,cache);
     }
     State.EmptyOffers064&=cache.Complete066;
     State.ActionSummary064=cache.Summary;State.Detection064=cache.Detection;
    }
   }catch(Exception e){State.ActionSummary064="Действия WUA не подтверждены · "+e.Message;}
   if(!string.IsNullOrEmpty(State.ActionSummary064))Log(State.ActionSummary064);
  }
  static void ReadLocal064(ActionCache064 cache,List<string> where,SortedSet<string> missing,string at){
   dynamic session=Com("Microsoft.Update.Session");
   dynamic search=session.CreateUpdateSearcher();
   search.ServerSelection=1;search.Online=false;search.IncludePotentiallySupersededUpdates=true;
   var callback=new UpdateCallback();
   dynamic operation=search.BeginSearch(string.Join(" or ",where),callback,null);
   try{
    var timer=Stopwatch.StartNew();
    while(!(bool)operation.IsCompleted){
     if(Cancelled()||timer.Elapsed.TotalSeconds>=15){
      operation.RequestAbort();cache.Summary=at+"локальная проверка прервана либо превышен срок 15 с";return;
     }
     Thread.Sleep(150);
    }
    dynamic data=search.EndSearch(operation);
    if((int)data.ResultCode!=2||(int)data.Warnings.Count!=0){cache.Summary=at+"неполный ответ локального каталога WUA";return;}
    var lines=new List<string>();
    var pending=new HashSet<string>(missing.Take(16),StringComparer.OrdinalIgnoreCase);
    for(int i=0;i<(int)data.Updates.Count;i++){
     dynamic u=data.Updates.Item(i);string key=WsusInstallScope209.UpdateKey((string)u.Identity.UpdateID,(int)u.Identity.RevisionNumber);
     if(!pending.Remove(key))continue;
     int action=(int)u.DeploymentAction;
     bool installed=(bool)u.IsInstalled,hidden=(bool)u.IsHidden;
     if(action==3&&!installed&&!hidden)cache.Detection=true;
     lines.Add((string)u.Title+" · "+key+" · DeploymentAction="+action+" · "+ActionName064(action)+(installed?" · установлено":"")+(hidden?" · скрыто":""));
    }
    foreach(string key in pending)lines.Add(key+" · нужная ревизия не найдена");
    if(missing.Count>16)lines.Add("Неполная проверка · первые 16 назначений из "+missing.Count);
    cache.Complete066=pending.Count==0&&missing.Count<=16;
    cache.Summary=at+string.Join("\n",lines);
   }finally{if((bool)operation.IsCompleted)operation.CleanUp();GC.KeepAlive(callback);}
  }
 }
}
