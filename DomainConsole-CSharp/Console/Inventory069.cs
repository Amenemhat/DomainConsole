using System.Windows;
using System.Windows.Controls;
using DomainConsole.Shared;
namespace DomainConsole;
public partial class MainWindow {
 const string AgentFile069="agent-inventory069.json";
 sealed record Registration069(string Version,string Hash,string Reason,DateTimeOffset At,bool Current);
 readonly Dictionary<string,Registration069> inventory069=new(Store.Read(AgentFile069,new Dictionary<string,Registration069>()),StringComparer.OrdinalIgnoreCase);
 static string InventoryKey069(TargetRecord target)=>Identity40.EndpointKey(target)+"|"+target.DirectoryId;
 internal void RememberAgent069(TargetRecord target,DateTimeOffset start,string version,string hash,string reason,bool current){
  if(closing||!CurrentIdentity(target)||!CurrentEndpoint(target))return;
  var key=InventoryKey069(target);
  if(inventory069.TryGetValue(key,out var prior)&&prior.At>start)return;
  inventory069[key]=new(version,hash,reason,start,current);
  QueueWrite236(AgentFile069,new Dictionary<string,Registration069>(inventory069));
  if(ComputerGrid.SelectedItem is ComputerRow row&&row.Host==target.Host)PaintAgent069(row);
 }
 Registration069? RegistrationFor069(ComputerRow row)=>inventory069.GetValueOrDefault(InventoryKey069(ConnectionStore.Capture(row.Target)));
 static bool Older069(Registration069? r)=>r!=null&&Version.TryParse(r.Version,out var v)&&v<new Version(1,0,0,10)&&r.Hash.Length==64;
 void PaintAgent069(ComputerRow row){
  var r=RegistrationFor069(row);
  AgentState069.Text=r==null||r.Version.Length==0?"":"SYSTEM "+r.Version+(Older069(r)?" ↑":"");
  AgentState069.ToolTip=r==null?"Нет данных":r.Reason+" · "+Display36.Date(r.At.ToString("o"))+"\nКомплект 1.0.0.10 · "+r.Hash;
  AgentState069.Foreground=Theme.Tone(Older069(r)?"Warning":"Info");
 }
 string AgentTotals069(){
  var active=Computers.Where(x=>!x.Target.AdDisabled).Select(RegistrationFor069).ToArray();
  int current=active.Count(x=>x?.Current==true&&!Older069(x)),old=active.Count(Older069);
  return $"SYSTEM 1.0.0.10 · актуальных {current} · устаревших {old} · прочих или без данных {active.Length-current-old}\n";
 }
 string SkipUpgrade069(ComputerRow row){
  if(!Computers.Contains(row)||row.Target.AdDisabled||ConnectionStore.Disconnected54(row.Host)||!ConnectionFresh(row.Host))return "Нет подтверждённой связи или ПК отключён";
  if(!Older069(RegistrationFor069(row)))return "Устаревший комплект не подтверждён";
  if(row.Working||Held259(row.Host)||AgentActive259(row.Host)||Returning062(row.Host)||BlockReplay062(row.Host)||
     bitsPending187.Contains(row.Host)||!CurrentIdentity(row.Target))return "Занят, остановлен или требуется сверка";
  return "";
 }
 bool upgrading069;
 async Task GroupUpgrade069(){
  if(upgrading069)return;
  var rows=Selected().Select(row=>(row,key:InventoryKey069(ConnectionStore.Capture(row.Target)))).ToArray();
  int count=rows.Count(x=>SkipUpgrade069(x.row)=="");
  if(count==0){Notify("Среди отмеченных ПК нет доступных свободных агентов с подтверждённой прежней версией.");return;}
  var preview=new Window{Owner=this,Title=$"Отмечено {rows.Length} · к обновлению SYSTEM {count}",Width=590,Height=400,WindowStartupLocation=WindowStartupLocation.CenterOwner};
  var summary=new DockPanel{Margin=new(12)};preview.Content=summary;
  var apply=new Button{Content="Обновить свободные агенты до 1.0.0.10",Padding=new(10,6,10,6)};
  apply.Click+=(_,_)=>preview.DialogResult=true;DockPanel.SetDock(apply,Dock.Bottom);summary.Children.Add(apply);
  summary.Children.Add(new ListBox{ItemsSource=rows.Select(x=>x.row.Host+" · "+(SkipUpgrade069(x.row) is {Length:>0} reason?reason:RegistrationFor069(x.row)?.Version+" → 1.0.0.10")).ToList()});
  if(preview.ShowDialog()!=true)return;
  var output=new TextBox{IsReadOnly=true,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,TextWrapping=TextWrapping.Wrap};
  var stop=new Button{Content="Остановить после текущего ПК"};
  var panel=new DockPanel{Margin=new(12)};DockPanel.SetDock(stop,Dock.Bottom);panel.Children.Add(stop);panel.Children.Add(output);
  var dialog=new Window{Owner=this,Title="Обновление SYSTEM",Content=panel,Width=610,Height=420,WindowStartupLocation=WindowStartupLocation.CenterOwner};
  bool cancel=false;
  stop.Click+=(_,_)=>{cancel=true;stop.IsEnabled=false;};dialog.Closed+=(_,_)=>cancel=true;
  dialog.Show();upgrading069=true;
  int updated=0,skipped=0,unconfirmed=0;
  try{
   foreach(var (row,key) in rows){
    if(closing||cancel)break;
    var target=ConnectionStore.Capture(row.Target);
    var why=key==InventoryKey069(target)?SkipUpgrade069(row):"Изменено подключение";
    if(why.Length>0){skipped++;output.AppendText(row.Host+" · пропуск · "+why+"\n");continue;}
    var at=DateTimeOffset.UtcNow;
    try{
     await remote.UpgradeFree069(target,CancellationToken.None);
     updated++;why="Регистрация обновлена";
     RememberAgent069(target,at,"1.0.0.10",RemoteService.Package069,why,true);
     ConfirmAgent064(target,at);
    }catch(Exception e){
     unconfirmed++;why="Обновление не подтверждено · "+ShortConnectionError(e.Message);
     RememberAgent069(target,at,"","",why,false);
    }
    output.AppendText(row.Host+" · "+why+"\n");
    Event31(row.Host,"agent069",at.ToString("o"),"Обновление SYSTEM",why=="Регистрация обновлена"?"Success":"Warning",why);
   }
   output.AppendText($"\nОбновлено {updated} · пропущено {skipped} · не подтверждено {unconfirmed} · осталось {rows.Length-updated-skipped-unconfirmed}");
  }finally{upgrading069=false;stop.Content="Закрыть";stop.IsEnabled=true;stop.Click+=(_,_)=>dialog.Close();}
 }
}
