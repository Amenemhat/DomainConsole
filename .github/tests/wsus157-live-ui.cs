using System.IO;
using System.Text.Json;
using System.Windows;
using DomainConsole.Shared;

namespace DomainConsole;

public partial class MainWindow {
 async Task VerifyLiveRegistrationBadge157(){
  try{
   var fixture=Environment.GetEnvironmentVariable("DOMAINCONSOLE_LIVE_WSUS157")!;
   using var result=JsonDocument.Parse(File.ReadAllText(fixture));
   var expectedId=result.RootElement.GetProperty("Id").GetString()!;
   var started=result.RootElement.GetProperty("Started").GetString()!;
   var job=result.RootElement.GetProperty("Job").GetString()!;
   var host=Environment.MachineName;
   var settings=new WsusSettings{Host=host,Port=8530};
   activeWsus=settings;
   var row=new ComputerRow(new TargetRecord{Host=host,Name=host});
   Computers.Add(row);
   ComputerGrid.SelectedItem=row;
   var observed=await remote.ReadIdentity(row.Target,CancellationToken.None);
   if(!observed.SusClientId.Equals(expectedId,StringComparison.OrdinalIgnoreCase)||!IdentityPolicy58.Usable(observed))
    throw new Exception("The actual WUA identity did not match the successful retry.");
   ObserveIdentity58(host,observed,false);
   var oldId=Guid.NewGuid().ToString();
   var key=observed.Server.TrimEnd('/')+"|"+oldId+"|"+observed.Machine;
   var attempt=new IdentityRepairAttempt58{Key=key,Host=host,OldId=oldId,NewId=expectedId,StartedUtc=started,
    At=started,JobId=job,DeadlineUtc=DateTimeOffset.UtcNow.AddMinutes(-11).ToString("o")};
   identityRepairs58.Add(key,attempt);
   RefreshIdentity58(host);
   if(HeaderIdentity58.Visibility!=Visibility.Visible)throw new Exception("The pending identity warning was not visible.");
   serverSnapshot58=await remote.ReadWsusSnapshot58(settings,CancellationToken.None);
   await CheckRegistrationsInSnapshot157(serverSnapshot58,CancellationToken.None);
   if(attempt.Phase!="Подтверждено"||HeaderIdentity58.Visibility!=Visibility.Collapsed||IdentityConflict58(host))
    throw new Exception("The console retained the ID badge after receiving the actual matching WSUS report.");
   File.WriteAllText(Path.Combine(AppContext.BaseDirectory,"real-wsus157-badge.ok"),
    "Real Windows console cleared the pending ID badge automatically from the matching live WSUS report.");
   Application.Current.Shutdown(0);
  }catch(Exception ex){
   File.WriteAllText(Path.Combine(AppContext.BaseDirectory,"real-wsus157-badge.error"),ex.ToString());
   Application.Current.Shutdown(1);
  }
 }
}
