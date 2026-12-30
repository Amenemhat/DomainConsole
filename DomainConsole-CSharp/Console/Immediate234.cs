using System.Windows;
using System.Windows.Controls;
using DomainConsole.Shared;

namespace DomainConsole;

public partial class MainWindow {
 const string NowHint234="Выбрать чтение результата, отчёт или разовый запуск шага. Возможна установка по политике.";
 void AddNow234(ContextMenu menu,ComputerRow row){
  var item=new MenuItem{Header="Выполнить сейчас",ToolTip=NowHint234};
  item.Click+=async(_,_)=>await Guard(()=>Now234(row));
  menu.Items.Add(item);
 }
 void AddActions234(WrapPanel panel,Func<ComputerRow?> selected){
  void Add(string name,Func<ComputerRow,Task> run,string? hint=null){
   var button=new Button{Content=name,ToolTip=hint??name,Margin=new(0,0,6,4)};
   button.Click+=async(_,_)=>await Guard(async()=>{
    if(selected() is not {} row){Notify("Выберите компьютер в очереди.");return;}
    CheckTarget234(row);
    await run(row);
   });
   panel.Children.Add(button);
  }
  Add("Выполнить сейчас",Now234,NowHint234);
  Add("Опросить сейчас",ProbeNow234);
  Add("Отменить фоновое чтение",row=>{
   TransportBudget41.CancelBackground56(ConnectionStore.Capture(row.Target));
   Notify(row.Name+" · запрошена отмена фонового чтения. Работа агента продолжается.");return Task.CompletedTask;
  });
  Add("Прочитать отчёт сейчас",row=>ReadWsusReports201(new[]{row}),"Только чтение с сервера WSUS");
  Add("Восстановить сборщик сейчас",RepairNow234);
  Add("Продолжить скачивание сейчас",ContinueBitsNow234);
  Add("Установить по политике ПК",row=>WsusJob("Updates",row),"На выбранном компьютере проверить и установить доступные обновления по его политике. Источник основной карточки здесь не применяется.");
 }
 void CheckTarget234(ComputerRow row){
  if(closing||!Computers.Contains(row)||row.Target.AdDisabled||ConnectionStore.Disconnected54(row.Host))
   throw new InvalidOperationException("Проверьте выбранный ПК, состояние в AD и ручное отключение подключения.");
 }
 async Task ProbeNow234(ComputerRow row){
  using var lane=PollingControl43.Manual56("now-probe");
  var status=await ReadClientStatus(row,force:true);
  Notify(row.Name+" · "+(status==null?readOutcome45.GetValueOrDefault(row.Host,"Нет подтверждения клиента"):"Получено состояние клиента"));
 }
 async void ExecuteNow234_Click(object s,RoutedEventArgs e)=>await Guard(()=>Now234(Current()));
 async void HistoryNow234_Click(object s,RoutedEventArgs e)=>await Guard(async()=>{
  if(HistoryGrid.SelectedItem is not HistoryEntry entry)throw new InvalidOperationException("Выберите строку истории.");
  await ResultNow234(entry.Job,entry.Target);
 });
 async void CommandNow234_Click(object s,RoutedEventArgs e)=>await Guard(async()=>{
  var active=ActiveWork60(Current().Host,false);
  if(active.Target==null){Notify("Выберите задание в истории.");return;}
  await ResultNow234(active.Job,active.Target);
 });
 async Task ResultNow234(RemoteJob job,TargetRecord target){
  if(!CurrentEndpoint(target)||!CurrentIdentity(target)||target.AdDisabled||ConnectionStore.Disconnected54(target.Host))
   throw new InvalidOperationException("Цель отключена или изменилась. Перепроверьте подключение.");
  if(!ActiveTarget(target)&&target.Status!="SubmissionUnknown"&&!PendingExit240(target.State)){Notify(job.Name+" · "+ComputerRow.StatusText(target.Status)+" · для новой попытки выберите повтор в истории");return;}
  Event31(target.Host,"now234",DateTimeOffset.UtcNow.ToString("o"),"Ручной запрос принят","Info",job.Name,scope:job.Id);
  if(target.Status=="Sending"){Notify("Идёт отправка · "+job.Name);return;}
  if(target.Status=="Queued"&&target.State==null){
   if(HoldForHeaderReboot(job,target)&&MessageBox.Show(this,target.Host+" · завершение перезагрузки не подтверждено. Запустить выбранное задание сейчас?",job.Name,MessageBoxButton.YesNo,MessageBoxImage.Warning)!=MessageBoxResult.Yes)return;
   if(!queue.Contains((job,target))){Notify("Задание отсутствует в очереди. Проверьте историю.");return;}
   target.Priority234=true;target.RetryDelivery249=default;
   await SendQueue();
  }else await Poll(new ComputerRow(target,job.Id),true);
  Notify(target.Host+" · "+job.Name+" · "+ComputerRow.StatusText(target.Status));
 }
 async Task Now234(ComputerRow row){
  CheckTarget234(row);
  var active=HostJobs39(row.Host).FirstOrDefault(x=>IsWsusJob(x.Job)&&(ActiveTarget(x.Target)||x.Target.Status=="SubmissionUnknown"));
  var run610=scenarios215.GetValueOrDefault(row.Host);
  bool once610=false;
  if(active.Target!=null||CurrentReportWait61(row.Host)!=null||run610?.Paused==true){
   var menu=new StackPanel{Margin=new(12)};
   var dialog=new Window{Owner=this,Title=row.Name+" · выполнить сейчас",Width=390,SizeToContent=SizeToContent.Height,Content=menu,WindowStartupLocation=WindowStartupLocation.CenterOwner};
   string choice="";
   void Offer(string label,string code){
    var button=new Button{Content=label,Margin=new(2)};
    button.Click+=(_,_)=>{choice=code;dialog.DialogResult=true;};menu.Children.Add(button);
   }
   if(active.Target!=null)Offer(active.Target.Status=="Queued"?"Передать команду сейчас":"Прочитать результат","read");
   Offer("Обновить отчёт WSUS","report");
   Offer("Запустить шаг сейчас · один раз","step");
   if(dialog.ShowDialog()!=true)return;
   CheckTarget234(row);
   if(choice=="read"){await ResultNow234(active.Job,active.Target!);return;}
   if(choice=="report"){await ReadWsusReports201(new[]{row});return;}
   if(active.Target!=null){
    if(active.Target.Status=="SubmissionUnknown"||active.Target.Status=="Queued"||active.Target.Status=="Sending"){await ResultNow234(active.Job,active.Target);return;}
    await WsusJob("UpdateScan",row);return;
   }
   once610=true;
  }
  var pending=HostJobs39(row.Host).FirstOrDefault(x=>IsWsusJob(x.Job)&&PendingExit240(x.Target.State)&&CurrentEndpoint(x.Target)&&CurrentIdentity(x.Target));
  if(pending.Target!=null){
   await ResultNow234(pending.Job,pending.Target);
   if(PendingExit240(pending.Target.State))await ShowManualJobs56(row);
   return;
  }
  if(steps234.Contains(row.Host)||reviews234.Contains(row.Host)||!immediate234.Add(row.Host)){
   Notify(row.Name+" · уже выполняется · "+ScenarioSummary215(row));return;
  }
  try{
   var now=DateTimeOffset.UtcNow;
   var run=scenarios215.GetValueOrDefault(row.Host);

   using var lane=PollingControl43.Manual56("now-scenario");
   Event31(row.Host,"override234",now.ToString("o"),"Выполнить сейчас · принята одна операция","Info",ScenarioSummary215(row));
   if(!once610&&CurrentReportWait61(row.Host) is {} report&&(!ReportWaitExpired61(report)||run?.ReportOnly217==true)){
    await ReadWsusReports201(new[]{row});return;
   }
   if(maintenancePlans.TryGetValue(row.Host,out var plan)&&!plan.Done){
    if(releaseWait067.TryGetValue(row.Host,out var held)){
     if(!await held.Task){Notify(row.Name+" · "+plan.Detail);return;}
     CheckTarget234(row);
     if(maintenancePlans.GetValueOrDefault(row.Host)!=plan||plan.Done)return;
    }
    if(plans234.Contains(row.Host)){Notify(row.Name+" · "+plan.Phase+" · "+plan.Detail);return;}
    if(LostObservation51(row.Host)&&!await CheckConnectionObserved47(row)){Notify("Клиент пока недоступен");return;}
    CheckTarget234(row);
    await AdvanceMaintenance(runNow234:plan);
    Notify(row.Name+" · "+plan.Phase+" · "+plan.Detail);return;
   }
   if(ForeignControl37(row.Host)){await ProbeNow234(row);if(ForeignControl37(row.Host)){Notify("Проверьте владельца в управлении заданиями.");return;}}
   CheckTarget234(row);
   if(run!=null&&run.Scope!=ScenarioScope215(row)){scenarios215.Remove(row.Host);run=null;}
   string kind=run is {Finished:false,Kind.Length:>0}?run.Kind:ScenarioKind215(row,now);
   var rule=ScenarioRuleFor215(kind);
   if(rule.Steps.Length==0){await ProbeNow234(row);return;}
   if(run!=null){
    if(run.Finished||ScenarioExpired215(run,now)){
     var paused610=run.Paused;scenarios215[row.Host]=run=NextSeries(run,now);run.Paused=paused610;SaveScenarios215();
    }
    if(run.Step>=rule.Steps.Length)run.Step=0;
    run.Next=now;run.JobId="";
   }
   await AdvanceClientScenario215(row,kind,now);
   Notify(row.Name+" · "+scenarios215.GetValueOrDefault(row.Host)?.Detail);
  }finally{immediate234.Remove(row.Host);}
 }
}
