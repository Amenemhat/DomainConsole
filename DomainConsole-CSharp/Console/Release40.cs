using System.Net;
using System.Windows;
using System.Windows.Controls;
using DomainConsole.Shared;
namespace DomainConsole;
public sealed class HasText40:System.Windows.Data.IValueConverter {public object Convert(object value,Type type,object parameter,System.Globalization.CultureInfo culture)=>!string.IsNullOrWhiteSpace(value?.ToString());public object ConvertBack(object value,Type type,object parameter,System.Globalization.CultureInfo culture)=>throw new NotSupportedException();}
public static class Identity40 {
 public static string ShortName(string host){host=host.Trim().TrimEnd('.');return IPAddress.TryParse(host,out _)?host:host.Split('.')[0];}
 public static string EndpointKey(TargetRecord target){return target.Host.ToUpperInvariant()+"|"+ConnectionStore.Address(target)+"|"+ConnectionStore.Identity(target)+"|"+ConnectionStore.Ssl(target)+"|"+ConnectionStore.Generation54(target);}
 public static string ConfiguredAddress(TargetRecord target){string value=ConnectionStore.Address(target);return ClientReadiness41.IPv4(value.Length>0?value:target.Host);}
}
public sealed record RebootView40(bool? Required,bool Fresh,string Stamp,string[] Sources,string Limitation){
 public bool Expired {get;init;}
 public bool PreviouslyRequired {get;init;}
 public string Title=>Required==true?(Fresh?"Требуется перезагрузка":"По последней проверке требовалась перезагрузка"):!Fresh?"Перезагрузка · результат требует уточнения":Required==true?"Требуется перезагрузка":Required==false?"Перезагрузка не требуется":"Перезагрузка не уточнена";
 public string Details=>(Sources.Length>0?"Подтвердили источники: "+Sources.Length+"\n"+string.Join("; ",Sources)+"\n":"")+"Проверено: "+Display36.Date(Stamp)+(Limitation.Length>0?"\n"+Limitation:"");
 public string Tone=>Required==true?"Reboot":Fresh&&Required==false?"Success":"Warning";
}
public partial class MainWindow {
 async void OpenRawEvents40()=>await Guard(async()=>{var row=Current();if(eventWrites39.TryGetValue(row.Host,out var pending))await pending;var folder=EventFolder31(row.Host);if(!System.IO.Directory.Exists(folder)){Notify("Сохранённых событий этого клиента пока нет");return;}System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(folder){UseShellExecute=true});});
 // Evidence remains valid in its boot until a later observation contradicts it.
 // Poll scheduling is independent from the validity of an already measured fact.
 readonly HashSet<string> rebootProbeFailures40=new(StringComparer.OrdinalIgnoreCase);
 readonly HashSet<string> rebootChecks40=new(StringComparer.OrdinalIgnoreCase);
 void RefreshAddress40(ComputerRow row){
  string address=Identity40.ConfiguredAddress(row.Target),hint=address.Length>0?"Заданный адрес подключения; доступность проверяется отдельно":"";
  if(rebootSnapshots.TryGetValue(row.Host,out var snapshot)&&snapshot.Address40.Length>0&&SavedEvidence55.Matches(snapshot.AddressKey40,row.Target)){
   address=ClientReadiness41.IPv4(snapshot.Address40);hint="Адрес TCP-подключения WinRM\nПолучен: "+Display36.Date(snapshot.AddressReceived40,true)+"\nСохранённый результат проверки; при смене VPN-адреса обновится после следующего подключения.";
  }
  row.SetAddress40(address,hint);
 }
 static string MaintenanceBadge40(string phase,string detail)=>phase switch {
  "После перезагрузки: ожидание готовности"=>"Ждёт готовности",
  "Ожидается перезагрузка"=>"Ждёт перезагрузки",
  "Флаги перезагрузки сняты"=>"Перезагрузка не требуется",
  _=>phase.Contains("связ",StringComparison.OrdinalIgnoreCase)||detail.Contains("Связь",StringComparison.OrdinalIgnoreCase)?"Ждёт связи":"Обслуживание"
 };
 static RebootView40 DescribeReboot40(RebootSnapshot? proof,string boot,DateTimeOffset now){
  if(proof==null)return new(null,false,"",Array.Empty<string>(),"Снимок клиента ещё не получен");
  bool afterBoot=!DateTimeOffset.TryParse(boot,out var b)||DateTimeOffset.TryParse(proof.CollectedUtc,out var c)&&c>=b;
  bool fresh=DateTimeOffset.TryParse(proof.CollectedUtc,out var at)&&now>=at.AddMinutes(-1)&&afterBoot;
  var sources=proof.Sources.Where(x=>!x.StartsWith("PendingFileRenameOperations",StringComparison.OrdinalIgnoreCase)).Select(ShortRebootSource).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
  bool preserved44=proof.Required==null&&proof.PreservedRequired==true&&DateTimeOffset.TryParse(proof.PreservedUtc,out var kept45)&&(!DateTimeOffset.TryParse(boot,out var boot45)||kept45>=boot45);bool? required=preserved44?true:QueueOnly32(proof.Sources)?null:proof.Required;if(preserved44){fresh=false;sources=proof.PreservedSources45.Select(ShortRebootSource).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();}
  // A false value with a failed source check is not a complete negative result.
  if(proof.Error.Length>0&&required==false)required=null;if(!afterBoot)required=null;
  string stamp50=preserved44?proof.PreservedUtc:proof.CollectedUtc;
  bool validTime50=DateTimeOffset.TryParse(stamp50,out var measured50)&&measured50<=now.AddMinutes(1);
  if(!validTime50)required=null;
  fresh=fresh&&required.HasValue&&proof.Error.Length==0&&validTime50;
  string limit=!validTime50?"Время проверки не подтверждено; нужна повторная проверка":proof.Error.Length>0?"Проверка неполная; подробности в журнале":!afterBoot?"Перезагрузка выполнена · требуется повторная проверка флагов":"";
  return new(required,fresh,stamp50,required==true?sources:Array.Empty<string>(),preserved44&&validTime50?"Последняя проверка неполная; прежнее требование сохраняется до уточнения":limit);
 }
 static RebootView40 ExpireUnavailableProof(RebootView40 view,DateTimeOffset now){
  if(!view.Required.HasValue||DateTimeOffset.TryParse(view.Stamp,out var source)&&now-source<TimeSpan.FromHours(24))return view;
  return view with {Required=null,Fresh=false,Expired=true,PreviouslyRequired=view.Required==true,Limitation="Текущее состояние неизвестно. Последняя проверка: "+Display36.Date(view.Stamp)+(view.Required==true?" · требовалась перезагрузка":" · перезагрузка не требовалась")};
 }
 RebootView40 RebootViewFor40(ComputerRow row){
  rebootSnapshots.TryGetValue(row.Host,out var current);RebootSnapshot? latest=current;
  foreach(var t in HostJobs39(row.Host).Select(x=>x.Target).Where(CurrentIdentity)){
   var p=t.State?.RebootEvidence;if(p==null)continue;
   if(!DateTimeOffset.TryParse(p.CollectedUtc,out var stamp)||DateTimeOffset.TryParse(latest?.CollectedUtc,out var existing)&&existing>=stamp)continue;
   latest=new(){Required=p.Required,CollectedUtc=p.CollectedUtc,Sources=p.Sources.ToList(),Error=p.Error};
  }
  var view=DescribeReboot40(latest,current?.BootUtc??"",DateTimeOffset.UtcNow);
  if(view.Required==null){
   var prior45=HostJobs39(row.Host).Where(x=>CurrentIdentity(x.Target)).Select(x=>x.Target.State?.RebootEvidence).Where(x=>x?.Required==true&&DateTimeOffset.TryParse(x.CollectedUtc,out var positiveTime50)&&positiveTime50<=DateTimeOffset.UtcNow.AddMinutes(1)).OrderByDescending(x=>x!.CollectedUtc).FirstOrDefault();
   if(prior45!=null&&DateTimeOffset.TryParse(prior45.CollectedUtc,out var positive45)&&(!DateTimeOffset.TryParse(current?.BootUtc,out var boot45)||boot45<=positive45)&&!(latest?.Required==false&&latest.Error.Length==0&&DateTimeOffset.TryParse(latest.CollectedUtc,out var negative45)&&negative45>positive45))view=new(true,false,prior45.CollectedUtc,prior45.Sources.Select(ShortRebootSource).ToArray(),"Последняя проверка неполная; прежнее требование сохраняется до уточнения");
  }
  view=ExpireUnavailableProof(view,DateTimeOffset.UtcNow);
  if(view.Required.HasValue&&LostObservation51(row.Host))view=view with{Fresh=false,Limitation="Связь отсутствует. Последние проверенные флаги: "+Display36.Date(view.Stamp)};
  if(view.Required!=true&&reportCache.TryGetValue(row.Host,out var cache)&&CacheMatches(cache)&&cache.Found&&ReportPresentation35.Tone(cache.Report.LastReportedUtc,DateTimeOffset.UtcNow,ReportPresentation35.FreshHours)=="Success"&&cache.Report.InstalledPendingRebootCount>0&&DateTimeOffset.TryParse(cache.Report.LastReportedUtc,out var report)&&(!DateTimeOffset.TryParse(latest?.CollectedUtc,out var checkedAt)||report>checkedAt)&&(!DateTimeOffset.TryParse(current?.BootUtc,out var boot)||report>=boot))return new(null,false,cache.Report.LastReportedUtc,Array.Empty<string>(),"Требование сохранено в отчёте WSUS. Нужна проверка флагов на клиенте.");
  var changed53=HostJobs39(row.Host).Where(x=>CurrentIdentity(x.Target)).SelectMany(x=>x.Target.State?.Results??new List<StepResult>()).Where(x=>x.Kind is "Updates" or "CacheCleanup" or "ReportRecovery").Any(x=>DateTimeOffset.TryParse(x.Ended,out var ended53)&&ended53<=DateTimeOffset.UtcNow.AddMinutes(1)&&(!DateTimeOffset.TryParse(view.Stamp,out var checked53)||ended53>checked53));
  if(InstallerChanged53(row,view.Stamp))return view with {Fresh=false,Required=view.Required==true?true:null,Limitation="После проверки подтверждена работа установщика Windows Update; ожидается проверка флагов"};
  if(changed53)return view with {Fresh=false,Required=view.Required==true?true:null,Limitation="После проверки выполнялась установка или восстановление; ожидается проверка флагов по результату операции"};
  if(rebootProbeFailures40.Contains(row.Host))return view with {Fresh=false,Limitation="Последняя проверка не удалась; сохранённый снимок не подтверждает текущее состояние. Повторите проверку; подробности в журнале."};
  return view;
 }
 void RefreshRebootCard40(ComputerRow row){
  RebootCard40.Visibility=Visibility.Collapsed;

 }
 async Task CheckRebootNow40(ComputerRow row){if(TransportBudget41.Paused){Notify("Опрос выключен. Включите его рядом с настройками.");return;}
  if(!rebootChecks40.Add(row.Host))return;
  try{RefreshRebootCard40(row);var result=await ReadClientStatus(row,force:true);if(result==null)rebootProbeFailures40.Add(row.Host);RefreshOutcomes();if(IsCurrent(row))ShowCurrent();}
  finally{rebootChecks40.Remove(row.Host);if(IsCurrent(row)){rendered45="";RefreshRebootCard40(row);ShowCurrent();}}
 }
 async void RebootCheck40_Click(object sender,RoutedEventArgs e)=>await Guard(async()=>{if(ComputerGrid.SelectedItem is ComputerRow row)await CheckRebootNow40(row);});
 FrameworkElement RebootDialogEvidence40(ComputerRow row){
  var panel=new StackPanel{Margin=new(0,8,0,10)};var title=new TextBlock{FontWeight=FontWeights.Bold,TextWrapping=TextWrapping.Wrap};var detail=new TextBlock{TextWrapping=TextWrapping.Wrap,FontSize=12,Margin=new(0,3,0,4)};var check=new Button{Content="Проверить сейчас",HorizontalAlignment=HorizontalAlignment.Left};check.SetResourceReference(StyleProperty,"GhostButton");
  void Refresh(){var proof=RebootViewFor40(row);title.Text=proof.Title;title.Foreground=Theme.Tone(proof.Tone);detail.Text=proof.Details;}
  check.Click+=async(s,e)=>{check.IsEnabled=false;check.Content="Проверяем…";try{await CheckRebootNow40(row);}finally{check.IsEnabled=true;check.Content="Проверить сейчас";Refresh();}};
  panel.Children.Add(title);panel.Children.Add(detail);panel.Children.Add(check);Refresh();var border=new Border{Child=panel,CornerRadius=new(5),Padding=new(8,0,8,0),BorderThickness=new(1)};border.SetResourceReference(Border.BackgroundProperty,"RebootSurface40");border.SetResourceReference(Border.BorderBrushProperty,"Outline");return border;
 }
 // The command result and the server's evidence answer different questions.
 (string Text,string Tone) WsusConcern40(ComputerRow row){
  var status=AssessClient41(row);return (status.Title,status.Tone);

 }
 void ApplyStatus40(ComputerRow row,bool active){
  RefreshRebootCard40(row);RebootVerify44.Visibility=Visibility.Collapsed;ReadinessTree45.Visibility=Visibility.Collapsed;if(MainTabs.SelectedItem!=WsusTab)return;
  var status=AssessClient41(row);
  RenderCriteria45(row,status,active);
  if(active&&!LostObservation51(row.Host)&&(stoppedObservations51.Count==0||!ObservationStopped51(OperationRow38(row))))return;
  RenderAssessmentHeadline51(status);
 }
 void RenderAssessmentHeadline51(ClientAssessment41 status){
  CurrentStage.Text=status.Title;CurrentStage.Foreground=Theme.Tone(status.HeadlineTone51);OperationGlyph38.Kind=status.Glyph;OperationGlyph38.Tint=status.Glyph is "Warning" or "Discrepancy"?Theme.Brush("AttentionIcon39"):Theme.Tone(status.Activity221!=null?status.HeadlineTone51:status.Tone);OperationDetail38.Text=status.Details;OperationDetail38.Foreground=Theme.Brush("TextMuted");OperationDetail38.Visibility=Visibility.Collapsed;

 }
 string WsusSummary40(ComputerRow row,string text){
  WsusOutput.OmitMain46=historyViewId.Length==0;
  if(historyViewId.Length>0)return text;
  var status=AssessClient41(row);var sections=LogViewer.Sections(ResultPresentation36.Format(text));int main=sections.FindIndex(x=>x.Title=="Главное");
  string body=status.Title+"\n"+status.Details;
  if(main>=0){
   var operation=SeparateWsusOutcome213(sections[main].Body,status);
   var live=ActiveWork60(row.Host,true);
   if(live.Target!=null&&ObservationGap60(live.Job,live.Target,DateTimeOffset.UtcNow) is {Busy:false,Interrupted:true} gap&&
     operation.StartsWith("Выполняется",StringComparison.Ordinal))operation=gap.Text;
   sections[main]=("Главное",body);
   if(operation.Length>0&&operation!=body)sections.Insert(main+1,("Результат отдельной операции",operation));
  }else sections.Insert(0,("Главное",body));
  return string.Join("\n\n",sections.Select(s=>"## "+s.Title+"\n"+s.Body));

 }
 static string SeparateWsusOutcome213(string operation,ClientAssessment41 status){
  var lines=operation.Split('\n',2);
  if(lines[0].Equals(status.Title,StringComparison.Ordinal)||
     status.Kind=="Reboot"&&(lines[0]=="Нужна перезагрузка"||lines[0].StartsWith("Нужна перезагрузка · ",StringComparison.Ordinal)))
   return lines.Length==2?lines[1].Trim():"";
  return operation;
 }

}

