using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Controls;
using DomainConsole.Shared;
namespace DomainConsole;

public sealed partial class RemoteService {
 internal static string Tools063(string hash,string action){
  string prefix="$force063=$true;$hash063="+PowerShellBridge.Literal(hash)+";$tool063="+PowerShellBridge.Literal(action)+";\n";
  string body=Resource42("tools063.ps1");
  if(action=="Install")return prefix+body.Replace("@@REGISTER@@",SharedRegistration060(hash,Store.Read("retention.json",new RetentionSettings())))
    .Replace("@@SNAPSHOT@@",SnapshotScript42("Shared",fresh259:true));
  body=body[..body.IndexOf("$wasOff063=",StringComparison.Ordinal)];
  var setup=prefix+"$mode063='Tools';. {\n"+Stage063+"\n}\n";
  if(action=="Inspect")return setup+body;
  if(action!="Remove")throw new ArgumentException(nameof(action));
  return setup+"if(!(Test-Path $root)){throw 'Агент отсутствует'};$lease063=[IO.File]::Open($guard063,'OpenOrCreate','ReadWrite','None');try{\n"+body+"\n}finally{$lease063.Dispose()}";
 }
 public async Task<string> AgentTools063(TargetRecord target,string action){
  using var lane=PollingControl43.Manual56("control");
  using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(action=="Install"?120:40));
  if(Local(target))RequireLocalAdmin();
  var file=Path.Combine(AppContext.BaseDirectory,"Agent","DomainConsole.Agent.exe");
  var hash=Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(file,timeout.Token))).ToLowerInvariant();
  var script=Tools063(hash,action);
  var output=action=="Install"?await DeployAgent47(target,file,hash,script,timeout.Token,force063:true):
    await PowerShellBridge.Execute(Invoke(target,script),timeout.Token);
  if(action=="Inspect")return output+"\nКомплект консоли · "+FileVersionInfo.GetVersionInfo(file).FileVersion+"\nSHA-256 · "+hash;
  var key=TransportBudget41.Key(target);
  snapshotCache42.TryRemove(key,out _);snapshotWait42.TryRemove(key,out _);networkFailures42.TryRemove(key,out _);
  return output;
 }
}
public partial class MainWindow {
 async void AgentTools063_Click(object sender,RoutedEventArgs e)=>await Guard(ManageAgent063);
 async Task ManageAgent063(){
  var row=Current();var target=ConnectionStore.Capture(row.Target);
  if(target.AdDisabled)throw new InvalidOperationException("Компьютер отключён в AD.");
  var inspect069=DateTimeOffset.UtcNow;
  var preview=await remote.AgentTools063(target,"Inspect");
  var reg069=System.Text.RegularExpressions.Regex.Match(preview,@"Maintenance · (\w+) · ([\d.]+) · ([^\r\n]+)\r?\n[^\r\n]*\\([a-fA-F0-9]{64})\\DomainConsole.Agent.exe");
  if(reg069.Success){
   var hash069=reg069.Groups[4].Value;
   RememberAgent069(target,inspect069,reg069.Groups[2].Value,hash069,reg069.Groups[1].Value,
    hash069.Equals(RemoteService.Package069,StringComparison.OrdinalIgnoreCase)&&reg069.Groups[3].Value.StartsWith("run "));
  }
  var dialog=new Window{Owner=this,Title="Агент SYSTEM · "+row.Host,Width=630,Height=440,WindowStartupLocation=WindowStartupLocation.CenterOwner};
  var dock=new DockPanel{Margin=new(16)};dialog.Content=dock;
  var actions=new WrapPanel();DockPanel.SetDock(actions,Dock.Bottom);dock.Children.Add(actions);
  string action="";
  void Add(string label,string id){
   var b=new Button{Content=label,Margin=new(3),Padding=new(9,7,9,7),IsDefault=id=="Install",IsCancel=id==""};
   if(id!="")b.Click+=(_,_)=>{action=id;dialog.DialogResult=true;};
   actions.Children.Add(b);
  }
  Add("Принудительно переустановить","Install");Add("Только удалить…","Remove");Add("Отмена","");
  dock.Children.Add(new TextBox{IsReadOnly=true,TextWrapping=TextWrapping.Wrap,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
    Text=preview+"\n\nПереустановка заменит общую задачу и проверит один снимок SYSTEM. Удаление отключит автоматическую установку до ручной переустановки.\n\nСохраняются история, настройки, активные задания, службы и кэш Windows Update."});
  if(dialog.ShowDialog()!=true)return;
  var prompt=action=="Install"?"Установить агент из этой консоли, даже если его номер меньше?":"Удалить агент и отключить его автоматическую установку?";
  if(MessageBox.Show(this,prompt+"\n"+row.Host,"Агент SYSTEM",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
  if(!CurrentIdentity(target)||!CurrentEndpoint(target))throw new InvalidOperationException("Подключение изменилось. Откройте проверку заново.");
  string id=Guid.NewGuid().ToString();
  try{
   var result=await remote.AgentTools063(target,action);
   RememberAgent069(target,DateTimeOffset.UtcNow,action=="Install"?"1.0.0.10":"",action=="Install"?RemoteService.Package069:"",action=="Install"?"Переустановлен":"Удалён вручную",action=="Install");
   if(action=="Install")ReleasePreparation062(row.Host);
   Event31(row.Host,"agent063",id,"Агент SYSTEM","Success",result);
   ShowCurrent();MessageBox.Show(this,result,"Агент SYSTEM · "+row.Host);
  }catch(Exception ex){
   if(PreparationFailure062(ex.Message) is {} reason){
    Event31(row.Host,"agent063",id,"Подготовка SYSTEM не выполнена","Error",reason);
    throw new InvalidOperationException(reason,ex);
   }
   Event31(row.Host,"agent063",id,"Состояние агента требует проверки","Error",ex.Message+"\nПовторно откройте «Агент SYSTEM» для сверки. Команда не повторялась.");throw;
  }
 }
}
