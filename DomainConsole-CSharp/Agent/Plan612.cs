using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Microsoft.Win32;
using DomainConsole.Shared;
namespace DomainConsole.Agent {
 internal static partial class Program {
  static bool Bound612(Catalog612 catalog){
   if(catalog==null||catalog.Job!=Job.Id||State.ManagedSource54!=true||
      !Guid.TryParse(catalog.Target,out var remote)||remote==Guid.Empty||
      !DateTimeOffset.TryParse(catalog.Received,out var at)||at>DateTimeOffset.UtcNow.AddMinutes(2))return false;
   try{
    using(var key=Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate"))
     return Guid.TryParse(Convert.ToString(key?.GetValue("SusClientId")),out var local)&&local==remote;
   }catch{return false;}
  }
  static Catalog612 ReadCatalog612(){
   var catalog=Job.Catalog612;
   var name=FilePath("catalog612.json");
   if(File.Exists(name)){
    try{
     var next=Json.Deserialize<Catalog612>(File.ReadAllText(name));
     if(Bound612(next)&&(catalog==null||DateTimeOffset.Parse(next.Received)>DateTimeOffset.Parse(catalog.Received)))
      Job.Catalog612=catalog=next;
    }catch(Exception e){Log("Не удалось уточнить назначения WSUS · "+e.Message);}
   }
   if(!Bound612(catalog))return null;
   State.CatalogStamp612=catalog.Received;
   return catalog;
  }
  // An edge is older -> newer. Only exact, applicable destinations can win.
  // Missing intermediate offers can carry edges, never an install permission.
  internal static List<int> Choose612(List<PlanItem612> offers,Catalog612 catalog){
   var facts=(catalog?.Items??new List<PlanItem612>()).Where(x=>x.Key()!="").GroupBy(x=>x.Key()).ToDictionary(g=>g.Key,g=>g.First());
   var edges=new Dictionary<string,HashSet<string>>();
   foreach(var x in offers.Concat(facts.Values)){
    if(!edges.ContainsKey(x.Key()))edges[x.Key()]=new HashSet<string>();
    edges[x.Key()].UnionWith(x.Successors);
   }
   HashSet<string> Reach(string key){
    var seen=new HashSet<string>();var todo=new Stack<string>();todo.Push(key);
    while(todo.Count>0){
     var next=todo.Pop();
     if(!seen.Add(next)||!edges.TryGetValue(next,out var links))continue;
     foreach(var link in links)todo.Push(link);
    }
    return seen;
   }
   var eligible=new List<PlanItem612>();
   var seenKeys=new HashSet<string>();
   foreach(var item in offers){
    item.Order=0;
    var key=item.Key();
    if(item.Phase!="Ожидает")continue;
    if(key==""||!seenKeys.Add(key)){item.Phase="Пропущено";item.Reason="Нет точного ID или повтор";continue;}
    if(facts.TryGetValue(key,out var fact)&&fact.Phase!="Ready"){
     item.Phase="Пропущено";item.Reason=fact.Reason;continue;
    }
    if(catalog!=null&&!facts.ContainsKey(key)){
     item.Phase="Пропущено";item.Reason="Нет подтверждения назначения этой ревизии для ПК";continue;
    }
    item.Reason=(catalog==null?"Назначение WUA":"Одобрено и готово на WSUS")+(item.Deadline==""?"":" · обязательный срок");
    eligible.Add(item);
   }
   var reachable=eligible.ToDictionary(x=>x.Key(),x=>Reach(x.Key()));
   foreach(var x in eligible){
    var links=reachable[x.Key()];
    var replacement=eligible.Where(y=>links.Contains(y.Key())&&!reachable[y.Key()].Contains(x.Key()))
     .OrderBy(y=>reachable[y.Key()].Count).ThenBy(y=>y.Key(),StringComparer.Ordinal).FirstOrDefault();
    if(replacement!=null){
     x.Phase="Заменено";x.Reason="Готовая замена · "+replacement.Title+" · "+replacement.Key();
    }
   }
   // WUA retains control of bundles, prerequisites and applicability.
   var chosen=eligible.Where(x=>x.Phase=="Ожидает")
    .OrderBy(x=>DateTimeOffset.TryParse(x.Deadline,out var d)?d:DateTimeOffset.MaxValue).ThenBy(x=>x.Position).ToList();
   for(int i=0;i<chosen.Count;i++)chosen[i].Order=i+1;
   return chosen.Select(x=>x.Position).ToList();
  }
  static List<int> Build612(object found,List<int> positions){
   dynamic result=found;
   var plan=new List<PlanItem612>();
   var newer=new Dictionary<Guid,List<PlanItem612>>();
   foreach(int pos in positions){
    dynamic u=result.Updates.Item(pos);
    var x=new PlanItem612{Position=pos,Id=(string)u.Identity.UpdateID,Revision=(int)u.Identity.RevisionNumber,Title=(string)u.Title};
    plan.Add(x);
    if(Job.InstallScope209!=null&&!Job.InstallScope209.CanInstall(x.Id,x.Revision)){
     x.Phase="Пропущено";x.Reason="Вне разрешённого списка задания";continue;
    }
    try{DateTime end=(DateTime)u.Deadline;if(end.Year>=2000)x.Deadline=end.ToUniversalTime().ToString("o");}catch{}
    try{
     dynamic ids=u.SupersededUpdateIDs;
     for(int j=0;j<(int)ids.Count;j++){
      if(!Guid.TryParse((string)ids.Item(j),out Guid id))continue;
      if(!newer.TryGetValue(id,out var list))newer[id]=list=new List<PlanItem612>();
      list.Add(x);
     }
    }catch{} // Metadata is optional. No title/month fallback.
   }
   var catalog=ReadCatalog612();
   foreach(var x in plan)
    if(Guid.TryParse(x.Id,out var id)&&newer.TryGetValue(id,out var successors))
     x.Successors.AddRange(successors.Select(y=>y.Key()));
   var order=Choose612(plan,catalog);
   State.Plan612=plan;
   foreach(var x in plan)Log("План · "+x.Order+" · "+x.Key()+" · "+x.Title+" · "+x.Reason);
   return order;
  }
  static void Mark612(int pos,string phase,string owner="",string reason=""){
   var item=State.Plan612?.FirstOrDefault(x=>x.Position==pos);
   if(item==null)return;
   item.Phase=phase;item.At=DateTime.UtcNow.ToString("o");
   if(owner!="")item.Owner=owner;
   if(reason!="")item.Reason=reason;
   var transfer=State.LastTransfer068;
   if(transfer!=null&&item.Key()==WsusInstallScope209.UpdateKey(transfer.UpdateId,transfer.Revision)){
    item.Transfer=transfer.Id;item.File=transfer.LocalName;item.Url=transfer.Url;
   }
   Log("План · "+item.Title+" · "+phase+" · "+item.Owner+(reason==""?"":" · "+reason));
  }
  static bool StillAllowed612(int pos){
   if(State.Plan612==null)return true;
   if(State.Plan612.Any(x=>x.Position==pos&&x.Phase=="Пропущено"))return false;
   var prior=State.CatalogStamp612;
   var catalog=ReadCatalog612();
   if(catalog==null||catalog.Received==prior)return true;
   // A late server response may narrow the active job, never add a new
   // unsearched ID or replace a packet already inside BeginInstall.
   foreach(var item in State.Plan612.Where(x=>x.Order>0&&(x.Phase=="Ожидает"||x.Position==pos))){
    var fact=catalog.Items.FirstOrDefault(x=>x.Key()==item.Key());
    if(fact?.Phase=="Ready"&&fact.Reason=="")continue;
    Mark612(item.Position,"Пропущено","",fact?.Reason??"Назначение ревизии больше не подтверждено");
    State.OfferedUpdates210?.RemoveAll(u=>WsusInstallScope209.UpdateKey(u.Id,u.Revision)==item.Key());
   }
   Save();
   return State.Plan612.First(x=>x.Position==pos).Phase!="Пропущено";
  }
 }
}
