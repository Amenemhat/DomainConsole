using System.Windows;
using System.Windows.Controls;
using DomainConsole.Shared;
namespace DomainConsole;
public sealed record Check45(string Text,string Tone,string Glyph);
public sealed record Criterion45(string Key,string Text,string Tone,string Glyph,List<Check45> Checks,bool Action=false){public bool Diagnose54 {get;init;}public string Hint52 {get;init;}="";public bool Repair52 {get;init;}};
public static class Criteria45 {
 public static List<Criterion45> Confirmed(ReadyProof43 proof)=>new(){
  new("updates","Обновления · необходимых нет · "+Display36.Date(proof.Scan),"Success","Success",new(){new("При полной проверке: поиск успешен, применимость определена, необходимых обновлений 0","Success","Success"),new("Актуальных неразрешённых ошибок на момент проверки не было","Success","Success")}),
  new("report","Отчёт WSUS · подтверждён "+Display36.Date(proof.Report),"Success","Success",new(){new("При полной проверке: клиент найден на выбранном сервере, данные прочитаны и согласованы","Success","Success"),new("Отчёт и успешный обмен с WSUS подтверждены при проверке "+Display36.Date(proof.At),"Success","Success")}),
  new("reboot","Перезагрузка · не требовалась · "+Display36.Date(proof.Reboot),"Success","Success",new(){new("Полная отрицательная проверка флагов на момент "+Display36.Date(proof.Reboot),"Success","Success"),new("Последующие подтверждённые изменения отменяют этот результат; одна давность — нет","Info","Info")})
 };
 public static bool Newer(string a,string b)=>DateTimeOffset.TryParse(a,out var x)&&DateTimeOffset.TryParse(b,out var y)&&x>y;
 public static bool Resolved45(WsusReport report,RemoteState? state){
  if(state==null||!Newer(state.Ended,report.LastReportedUtc)||report.FailedCount<=0||report.FailedUpdates.Count!=report.FailedCount)return false;
  return report.FailedUpdates.All(f=>Guid.TryParse(f.Id,out _)&&f.Revision>0&&state.InstalledUpdates45.Any(i=>i.Id.Equals(f.Id,StringComparison.OrdinalIgnoreCase)&&i.Revision==f.Revision&&Newer(i.At,report.LastReportedUtc)));
 }
 public static bool ReportAfterReboot(RemoteState? state,RebootView40 reboot)=>state is {ManagedSource54:not false}&&
  (state.ReportDeferredForReboot203||state.RebootRequired||state.RebootEvidence?.Required==true||
   state.Status is "AwaitingReboot" or "RebootScheduled")&&reboot.Required!=false;
 public static List<Criterion45> Build(ClientAssessment41 status,WsusReport? r,RebootView40 reboot,RemoteState? state,bool active,string scan,int? remaining,bool saved,string error,string boot){
  bool ready=status.Kind=="Success";bool observed=status.Kind=="WsusHealthy";string install=state?.Results.Where(x=>(x.Kind=="Updates"||x.Kind=="UpdateScan"&&state.InstalledCount38>0)&&x.ExitCode==0).OrderByDescending(x=>x.Ended).FirstOrDefault()?.Ended??"";
  bool afterInstall=state?.InstalledCount38>0&&r!=null&&Newer(install,r.LastReportedUtc),installed=install.Length>0&&state?.InstalledCount38>0;
  bool failed=state?.Status is "Failed" or "CompletedWithErrors" or "InterventionRequired" or "SubmissionUnknown";
  bool reportFailure=r?.FailedCount>0, resolved=r!=null&&Resolved45(r,state);
  bool searchOk=DateTimeOffset.TryParse(scan,out var searched45)&&searched45<=DateTimeOffset.UtcNow.AddMinutes(1)&&(ready||DateTimeOffset.UtcNow-searched45<=TimeSpan.FromHours(ReportPresentation35.FreshHours))&&(!DateTimeOffset.TryParse(boot,out var boot45)||searched45>=boot45);bool countOk=r?.NeededCount==0&&r.RequiredComplete&&r.ApprovedUnknownCount==0&&r.RequiredError.Length==0;
  bool discrepancy=status.Kind=="Discrepancy";bool pendingReport54=status.Kind=="ReportPending";
  string ut=discrepancy&&!active?"Расхождение: клиент "+remaining+"; WSUS "+r!.NeededCount:pendingReport54&&!active?"Поиск клиента: "+remaining+"; ожидается подтверждение WSUS":active?"Выполняется операция":installed&&!failed&&reboot.Required==true?"Установка успешна · завершение после перезагрузки":ready?"Необходимых обновлений нет":r?.NeededCount>0?"К установке по отчёту: "+r.NeededCount:failed?"Ошибка задания":"Нужна проверка результата";
  bool beforeBoot45=r!=null&&DateTimeOffset.TryParse(boot,out var bootReport45)&&DateTimeOffset.TryParse(r.LastReportedUtc,out var reported45)&&reported45<bootReport45;
  string updateTone=active?"Info":failed?"Error":installed&&reboot.Required==true?"Success":ready?"Success":reportFailure&&!resolved&&!afterInstall?"Error":r?.NeededCount>0?"Info":"Warning";
  var updates=new List<Check45>{new(scan.Length>0?"Поиск клиента: "+Display36.Date(scan):"Успешный поиск клиента не подтверждён",searchOk?"Success":"Warning",searchOk?"Success":"Warning"),new(countOk?"Применимость одобренных обновлений определена; по отчёту к установке 0":r==null?"Нет данных о применимости":r.RequiredComplete?"По отчёту к установке: "+r.NeededCount:"Подсчёт применимости неполный",countOk?"Success":"Warning",countOk?"Success":"Warning"),new(failed?"Ошибка задания: "+ResultPresentation36.BriefFailure(state!.Error):active?"Операция ещё выполняется":installed?"Установка завершена успешно: "+Display36.Date(install):ready?"Установка не требуется · необходимых обновлений нет":"Успешная установка не требовалась либо не подтверждена",failed?"Error":installed||ready?"Success":"Info",failed?"Error":installed||ready?"Success":"Info")};
  if(scan.Length>0&&DateTimeOffset.TryParse(boot,out var b)&&DateTimeOffset.TryParse(scan,out var s)&&s<b)updates.Add(new("Поиск выполнен до последней загрузки","Warning","Warning"));
  if(reportFailure)updates.Add(new(resolved?"Прежние ошибки сопоставлены с успешной установкой тех же ID и ревизий":afterInstall?"В старом отчёте есть ошибки: "+r!.FailedCount+" · их снятие сервером ещё не подтверждено":"Ошибок по отчёту WSUS: "+r!.FailedCount,resolved||afterInstall?"Warning":"Error",resolved||afterInstall?"Warning":"Error"));
  if(!active&&!ready&&!pendingReport54&&!(installed&&!failed&&reboot.Required==true)){if(updates.Any(c=>c.Tone=="Error"))updateTone="Error";else if(updates.Any(c=>c.Tone=="Warning"))updateTone="Warning";}
  if(pendingReport54){updateTone="Info";updates[1]=updates[1] with{Text="Прежний отчёт WSUS: "+r?.NeededCount+" · "+Display36.Date(r?.LastReportedUtc??""),Tone="Info",Glyph="Info"};}
  string rt=r==null?"Не получен":afterInstall?"До повторной установки · ожидается новый отчёт":Display36.Date(r.LastReportedUtc)+" · "+ReportPresentation35.Age(r.LastReportedUtc);
  if(reportFailure)rt="Ошибок: "+r!.FailedCount+" · "+rt;
  string reportTone=r?.FailedCount>0&&!resolved&&!afterInstall||(r?.LastSyncResult is "Failed" or "FailedWithErrors")&&!afterInstall?"Error":r==null||afterInstall||beforeBoot45||r.LastSyncResult!="Succeeded"||error.Length>0||saved&&!ready?"Warning":ready?"Success":ReportPresentation35.Tone(r.LastReportedUtc,DateTimeOffset.UtcNow,ReportPresentation35.FreshHours);
  if(pendingReport54){rt="Предыдущий снимок · ожидается обновление";reportTone="Info";}
  if(!active&&ReportAfterReboot(state,reboot)){
   if(reportTone=="Error")rt+=" · контрольный отчёт после перезагрузки";
   else {rt="Контрольный отчёт после перезагрузки";reportTone="Info";}
  }
  var reports=new List<Check45>{new(r==null?"Клиент на сервере не подтверждён":"Запись клиента на выбранном сервере найдена",r==null?"Warning":"Success",r==null?"Warning":"Success"),new(error.Length>0?"Чтение сервера не удалось · сохранены прежние данные":saved?"Сохранённый снимок сервера":"Данные сервера прочитаны",error.Length>0?"Warning":saved&&!ready&&!observed?"Info":"Success",error.Length>0?"Warning":saved&&!ready&&!observed?"Info":"Success")};
  if(beforeBoot45)reports.Add(observed?new("Отчёт получен до последней загрузки","Info","Info"):new("Отчёт получен до последней загрузки · нужен новый отчёт","Warning","Warning"));
  if(r!=null){reports.Add(new("Отчёт: "+Display36.Date(r.LastReportedUtc)+(afterInstall?" · предшествует установке":""),afterInstall?"Warning":ready?"Success":ReportPresentation35.Tone(r.LastReportedUtc,DateTimeOffset.UtcNow,ReportPresentation35.FreshHours),afterInstall?"Warning":"Info"));reports.Add(new("Последняя синхронизация с WSUS: "+Display36.Date(r.LastSyncUtc)+" · "+WsusReport.SyncLabel(r.LastSyncResult),r.LastSyncResult=="Succeeded"?"Success":"Warning",r.LastSyncResult=="Succeeded"?"Success":"Warning"));}
  if(r!=null&&ReportPresentation35.Tone(r.LastReportedUtc,DateTimeOffset.UtcNow,ReportPresentation35.FreshHours)!="Success"&&!active&&!ready){
   string previous="По прежнему отчёту от "+Display36.Date(r.LastReportedUtc)+" к установке: "+(r.NeededCount?.ToString()??"?");
   if(!failed&&!(installed&&reboot.Required==true)){ut="Текущие данные не подтверждены";updateTone="Unknown";}
   updates[1]=new(previous,"Stale","Stale");
  }
  string bt=reboot.Required==true?(reboot.Fresh?"Подтверждена · ":"По последней проверке требовалась · ")+reboot.Sources.Length+" источн. · "+string.Join(", ",reboot.Sources):reboot.Required==false?(ready||reboot.Fresh?"Не требуется":"По последней проверке не требовалась"):"Результат не подтверждён";
  bt+=" · "+Display36.Date(reboot.Stamp);
  string rebootTone=reboot.Required==true?"Reboot":reboot.Required==false&&(ready||reboot.Fresh)?"Success":reboot.Required==null?"Unknown":"Stale";
  var reboots=new List<Check45>{new(reboot.Required==true?"Положительные источники: "+string.Join(", ",reboot.Sources):reboot.Required==false?"Полная проверка WUA / Windows Update / CBS — флаги отсутствуют":"Полная отрицательная проверка не получена",rebootTone,reboot.Required==true?"Reboot":StatusGlyph.ForTone50(rebootTone)),new("Проверено: "+Display36.Date(reboot.Stamp),"Info","Info")};
  if(reboot.Expired&&reboot.Sources.Length>0)reboots.Add(new("Источники прежней проверки: "+string.Join(", ",reboot.Sources),"Info","Info"));
  if(reboot.Limitation.Length>0)reboots.Add(new(reboot.Limitation,"Warning","Warning"));
  if(observed){
   ut="К установке по отчёту WSUS: 0";
   updateTone="Success";
   updates=new(){new("Одобренных применимых обновлений по отчёту нет","Success","Success"),
    new(searchOk?"Поиск на ПК: "+Display36.Date(scan):"Прямой поиск на ПК не требовался для этой оценки","Info","Info")};
   reportTone="Success";
  }
  if(status.Kind=="Reboot"&&reboot.Required!=true&&r?.InstalledPendingRebootCount>0){
   bt="По отчёту WSUS ожидается перезагрузка · "+Display36.Date(r.LastReportedUtc);
   rebootTone="Reboot";
  }
  bool action=!active&&!reboot.Fresh&&status.Kind!="Success"&&!observed;
  return new(){new("updates","Обновления · "+ut,updateTone,active?StatusGlyph.ForOperation50(state?.Stage??""):StatusGlyph.ForTone50(updateTone),updates),new("report","Отчёт WSUS · "+rt,reportTone,StatusGlyph.ForTone50(reportTone),reports),new("reboot","Перезагрузка · "+bt,rebootTone,reboot.Required==true?"Reboot":StatusGlyph.ForTone50(rebootTone),reboots,action)};
 }
}
public partial class MainWindow {
 readonly Dictionary<string,List<Criterion45>> criteria45=new(StringComparer.OrdinalIgnoreCase);
 readonly Dictionary<string,bool> expansion45=new(StringComparer.OrdinalIgnoreCase);
 readonly HashSet<string> seenProblems45=new(StringComparer.OrdinalIgnoreCase);
 string rendered45="";bool rendering45;
 ClientAssessment41 ExplainAssessment45(ComputerRow row,ClientAssessment41 a,CachedWsusReport? cache,RebootView40 reboot,RemoteState? state,bool active,string scan,int? remaining,TargetRecord? activeTarget=null,Work60? transfer=null,EffectiveUpdateView210? effective=null){
  if(a.Kind=="Success"&&readyProofs43.TryGetValue(row.Host,out var ready45)){if(scan.Length==0){scan=ready45.Scan;remaining=0;}}
  var list=a.Kind=="Success"&&readyProofs43.TryGetValue(row.Host,out var complete45)?Criteria45.Confirmed(complete45):Criteria45.Build(a,cache?.Found==true?cache.Report:null,reboot,state,active,scan,remaining,cache!=null&&!liveReports.Contains(row.Host),overviewErrors.GetValueOrDefault(row.Host,""),rebootSnapshots.GetValueOrDefault(row.Host)?.BootUtc??"");if(active&&(a.Kind=="Unknown"||!(activeTarget==null?StateFresh(state):StatusReceiptFresh(activeTarget))))list[0]=list[0] with{Text="Обновления · состояние задания не подтверждено",Tone="Unknown",Glyph="Unknown",Checks=list[0].Checks.Select(c=>c.Text=="Операция ещё выполняется"?new Check45("Выполнение сейчас не подтверждено; последнее состояние: "+Display36.Date(state?.Updated??""),"Unknown","Unknown"):c).ToList()};if(LostObservation51(row.Host)&&active)list[0]=list[0] with{Text="Обновления · связь потеряна, результат неизвестен",Tone="Unknown",Glyph="Unknown"};if(transfer!=null)list[0]=list[0] with{Text="Обновления · "+transfer.Text,Tone=transfer.Busy?"Info":"Unknown",Glyph=transfer.Busy?StatusGlyph.ForOperation50(state!.Stage):"Unknown"};list[1]=QueueCriterion52(row,list[1],cache?.Report,!active&&Criteria45.ReportAfterReboot(state,reboot));if(a.Kind=="Discrepancy")list[0]=list[0] with{Diagnose54=true};
  if(!active&&effective!=null&&a.Kind is ("Needed" or "WsusHealthy")){
   string tone=effective.Offers.Count==0?"Success":"Info";
   var checks=effective.Offers.Take(5).Select(update=>new Check45(update.Title,"Info","Info")).ToList();
   if(checks.Count==0)checks.Add(new Check45(effective.Caption,"Success","Success"));
   if(effective.Offers.Count>5)checks.Add(new Check45("Полный список показан в карточке WSUS","Info","Info"));
   list[0]=list[0] with{Text="Обновления · "+effective.Caption,Tone=tone,Glyph=StatusGlyph.ForTone50(tone),Checks=checks,Diagnose54=false};
  }else if(!active&&a.Kind=="Needed"&&a.Title=="Уточняется список обновлений клиента"){
   const string title="Уточняется список обновлений клиента";
   a=a with{Title=title};
   list[0]=list[0] with{Text="Обновления · "+title,Tone="Info",Glyph="Info",Diagnose54=false,
    Checks=new(){new Check45("Консоль сверяет действующие назначения WSUS с результатом поиска Windows.","Info","Info")}};
  }
  if(!active&&a.Kind=="Needed"&&InstallWaitText209(row,cache,reboot,DateTimeOffset.UtcNow,state,effective?.Offers) is {Length:>0} wait209){
   a=a with{Title=a.Title+" · "+wait209};
   list[0]=list[0] with{Text=list[0].Text+" · "+wait209};
  }
  criteria45[row.Host]=list;
  if(a.Kind=="Warning"&&reboot.Limitation.Length==0&&list.Count(g=>g.Tone is "Warning" or "Error")>1)a=a with{Title="Готовность не подтверждена · несколько условий не выполнены"};
  return a with{Details=string.Join("\n",list.Select(g=>(g.Tone=="Success"?"✓ ":g.Tone=="Error"?"✕ ":g.Tone=="Reboot"?"⟳ ":g.Tone is "Warning" or "Stale" or "Unknown"?"⚠ ":"• ")+g.Text))+"\n"+(a.Kind is "Success" or "WsusHealthy"?a.Details:reboot.Limitation)};
 }
 void RenderCriteria45(ComputerRow row,ClientAssessment41 a,bool active){
  if(!criteria45.TryGetValue(row.Host,out var groups))return;
  var operation47=OperationRow38(row);var recommendation47=RecommendationRelevant(operation47.Target.State,operation47.Target.Status)&&RebootReason(row).Length==0?operation47.Target.State?.Recommendation??"":"";
  ReadinessTree45.Visibility=Visibility.Visible;string signature=recommendation47+"|"+Theme.Current+"|"+row.Host+"|"+active+"|"+string.Join("|",groups.Select(g=>g.Text+g.Tone+g.Action+g.Hint52+g.Repair52+g.Diagnose54+string.Join(";",g.Checks.Select(c=>c.Text+c.Tone))));if(rendered45==signature)return;rendered45=signature;
  rendering45=true;ReadinessTree45.Children.Clear();bool expandedProblem=false;
  foreach(var group in groups){string key=row.Host+"|"+group.Key;var exp=new Expander{Margin=new(0,1,0,1)};exp.SetResourceReference(StyleProperty,"ReadinessDisclosure46");var head=new DockPanel{LastChildFill=true};
   if(group.Action){var button=new Button{Content="Проверить сейчас",Margin=new(8,0,0,0),Padding=new(4,0,4,0),VerticalAlignment=VerticalAlignment.Center,IsEnabled=!TransportBudget41.Paused&&!rebootChecks40.Contains(row.Host)};button.SetResourceReference(StyleProperty,"GhostButton");button.Click+=RebootCheck40_Click;DockPanel.SetDock(button,Dock.Right);head.Children.Add(button);}
   if(group.Diagnose54){var diagnose54=new Button{Content=group.Key=="updates"?"Проверить одобрения WSUS":"Диагностика отчёта",Margin=new(8,0,0,0),IsEnabled=!TransportBudget41.Paused};diagnose54.SetResourceReference(StyleProperty,"GhostButton");if(group.Key=="updates")diagnose54.Click+=Applicability54_Click;else diagnose54.Click+=DiagnoseReport54_Click;DockPanel.SetDock(diagnose54,Dock.Right);head.Children.Add(diagnose54);}
   if(group.Repair52){var repair52=new Button{Content="Очистить очередь отчётности",ToolTip=group.Hint52,IsEnabled=!TransportBudget41.Paused,Margin=new(8,0,0,0),Padding=new(4,0,4,0)};repair52.SetResourceReference(StyleProperty,"GhostButton");repair52.Click+=RecoverReport52_Click;DockPanel.SetDock(repair52,Dock.Right);head.Children.Add(repair52);}
   if(group.Key=="updates"&&recommendation47.Length>0){var action47=new Button{Content="Рекомендуемое действие…",ToolTip=recommendation47,Margin=new(8,0,0,0),Padding=new(4,0,4,0)};action47.SetResourceReference(StyleProperty,"GhostButton");action47.Click+=Recommendation_Click;DockPanel.SetDock(action47,Dock.Right);head.Children.Add(action47);}
   var icon=new StatusGlyph{Kind=group.Glyph,Tint=group.Glyph=="Warning"?Theme.Brush("AttentionIcon39"):Theme.Tone(group.Tone),Width=16,Height=16,Margin=new(0,0,5,0),VerticalAlignment=VerticalAlignment.Center};DockPanel.SetDock(icon,Dock.Left);head.Children.Add(icon);var label=new TextBlock{Text=group.Text,FontSize=12,FontWeight=FontWeights.SemiBold,Foreground=Theme.Tone(group.Tone),TextTrimming=TextTrimming.CharacterEllipsis,ToolTip=group.Text+(group.Hint52.Length>0?"\n"+group.Hint52:"")};head.Children.Add(label);exp.Header=head;exp.HorizontalContentAlignment=HorizontalAlignment.Stretch;
   var body=new StackPanel{Margin=new(18,1,0,2)};var problems=group.Checks.Where(c=>c.Tone is "Warning" or "Error" or "Reboot").ToList();bool auto=!active&&!expandedProblem&&problems.Count>0&&!expansion45.ContainsKey(key)&&seenProblems45.Add(key+"|"+string.Join(";",problems.Select(x=>x.Text.Split('·')[0])));
   if(auto)expandedProblem=true;bool open=expansion45.GetValueOrDefault(key,auto);exp.IsExpanded=open;
   void Fill(bool all){body.Children.Clear();foreach(var check in all?group.Checks:problems){body.Children.Add(new TextBlock{Text=(check.Tone=="Success"?"✓ ":check.Tone=="Error"?"✕ ":"• ")+check.Text,FontSize=11,Foreground=Theme.Tone(check.Tone),TextWrapping=TextWrapping.Wrap,Margin=new(0,1,0,1)});}}
   Fill(!auto);exp.Content=body;exp.Expanded+=(s,e)=>{if(rendering45)return;expansion45[key]=true;Fill(true);};exp.Collapsed+=(s,e)=>{if(!rendering45)expansion45[key]=false;};ReadinessTree45.Children.Add(exp);
  }
  rendering45=false;
 }
}
