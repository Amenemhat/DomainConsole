using System.ComponentModel;
using DomainConsole.Shared;
namespace DomainConsole;
public sealed class ComputerRow : INotifyPropertyChanged {
 public TargetRecord Target {get;} public string JobId {get;set;}="";
 public System.Windows.Media.Brush NameBrush=>Target.AdDisabled?Theme.Brush("DisabledName36"):Theme.Brush("ComputerName36");public string UserText37 {get;set;}="Пользователь: сведений нет";public string UserHint37 {get;set;}="Пользователь: сведений нет";public string NameHint36=>Host+"\n"+OS+(Target.AdDisabled?"\nУчётная запись компьютера отключена в AD":Target.DirectoryId.Length==0?"\nСостояние учётной записи AD не получено":"\nУчётная запись компьютера включена в AD")+"\nДанные AD: "+Display36.Date(Target.AdCollectedUtc,true)+"\n"+UserHint37;public string DeviceKind38=>OS.Contains("Server",StringComparison.OrdinalIgnoreCase)?"Server":OS.Length>0?"Computer":"Device";public string Name=>Target.Name;public string Host=>Target.Host;public string OS=>Target.OS;public string OU=>Target.OU;
 public double NavigationStroke=>Target.AdDisabled?1.6:2.6;
 public string NavigationOutcomeHint=>Booting064?"Перезагрузка Windows":Target.AdDisabled?"Учётная запись отключена в AD":interruptedTransfer?recentHint:OutcomeHint;
 public System.Windows.Visibility OperationalVisibility=>Target.AdDisabled?System.Windows.Visibility.Collapsed:System.Windows.Visibility.Visible;
 public System.Windows.Visibility DisabledMarkVisibility=>Target.AdDisabled?System.Windows.Visibility.Visible:System.Windows.Visibility.Collapsed;
 public System.Windows.Visibility ReadyDividerVisibility=>StartsReady?System.Windows.Visibility.Visible:System.Windows.Visibility.Collapsed;
 public bool StartsReady {get;private set;}
 public void MarkReadyDivider(bool value){if(value==StartsReady)return;StartsReady=value;PropertyChanged?.Invoke(this,new(nameof(ReadyDividerVisibility)));}
 bool selected;public bool Selected {get=>selected;set{selected=value;PropertyChanged?.Invoke(this,new(nameof(Selected)));}}
 public static string StatusText(string status)=>status switch {"Queued"=>"В очереди","Sending"=>"Передача задания","SubmissionUnknown"=>"Передача не подтверждена","Submitted"=>"Задание передано","Running"=>"Выполняется","LaunchRejected"=>"Запуск не выполнен","Completed"=>"Завершено","CompletedWithErrors"=>"Завершено с ошибками","RebootObserved"=>"Перезагрузка подтверждена; флаги не уточнены","VerifiedAfterReboot"=>"Проверено после перезагрузки","InterventionRequired"=>"Нужно вмешательство","Succeeded"=>"Успешно","Failed"=>"Ошибка выполнения","AccessDenied"=>"Отказано в доступе","ConnectionFailed"=>"Ошибка подключения","Unavailable"=>"Ошибка передачи","Cancelled"=>"Отменено","AwaitingReboot"=>"Нужна перезагрузка","RebootScheduled"=>"Перезагрузка назначена",_=>status};
 public string Status=>StatusText(Target.Status);public string Stage=>Target.State?.Stage??"";public int Progress=>Target.Status is "Completed" or "VerifiedAfterReboot" or "AwaitingReboot" or "RebootScheduled"?100:Target.State?.Progress??0;
 public bool Busy=>(Target.Status is "Sending" or "Submitted" or "Running") && Target.State?.Progress==null;
 public ComputerRow(TargetRecord target,string id=""){Target=target;JobId=id;}
 public void Refresh(){foreach(var name in new[]{"Status","Stage","Progress","Busy","Outcome","DisplayOutcome51","OutcomeIcon","OutcomeBrush","OutcomeHint","NavigationOutcomeHint","NavigationStroke","OperationalVisibility","DisabledMarkVisibility","NameBrush","NameHint36","DeviceKind38","DeviceBrush39","NeededText37","NeededHint37","NeededVisibility37","NeededBrush37","UserText37","LinkBrush","ProgressBrush37","ActivityBrush"})PropertyChanged?.Invoke(this,new(name));}
 bool working,focused,workBusy,interruptedTransfer,workFast;
 int workProgress;string recentHint="";
 public bool Booting064 {get;private set;}
 public bool Hold064=>LinkKind is "Access" or "Unreachable" or "ManualOff" or "Delayed" or "Recovering";
 public bool Hide064=>!Booting064&&!linkGrace&&(Hold064||(LinkKind is "Unknown" or "SavedConnected")&&!Working);
 public System.Windows.Visibility ResultVisibility064=>Hide064?System.Windows.Visibility.Collapsed:OperationalVisibility;
 public System.Windows.Visibility LinkVisibility064=>Booting064?System.Windows.Visibility.Collapsed:OperationalVisibility;
 public System.Windows.Visibility RestartDivider064 {get;private set;}=System.Windows.Visibility.Collapsed;
 public void MarkRestart064(bool first){
  var value=first?System.Windows.Visibility.Visible:System.Windows.Visibility.Collapsed;
  if(RestartDivider064==value)return;
  RestartDivider064=value;PropertyChanged?.Invoke(this,new(nameof(RestartDivider064)));
 }
 void RefreshGlyphs064(){
  foreach(var n in new[]{"ResultVisibility064","LinkVisibility064","NeededVisibility37","WorkMotionVisibility","NavigationOutcomeHint","OutcomeBrush","ServiceVisibility43"})
   PropertyChanged?.Invoke(this,new(n));
 }
 bool linkGrace=>working&&interruptedTransfer;
 public bool Offline51=>Hold064;
 public string DisplayOutcome51=>Target.AdDisabled?"AdDisabled":Booting064?"Reboot":linkGrace?StatusGlyph.ForOperation50(recentHint):Working&&Outcome is not ("Error" or "SyncError")?StatusGlyph.ForOperation50(Outcome=="Working"?Stage:recentHint):Offline51&&Outcome=="Working"?"Unknown":Outcome=="Working"?StatusGlyph.ForOperation50(Stage):Outcome=="WsusHealthy"?"Success":Outcome=="WsusIncomplete"?"Unknown":Outcome;
 public System.Windows.Media.Brush DeviceBrush39=>Target.AdDisabled?Theme.Brush("DisabledName36"):Booting064?Theme.Tone("Reboot"):Hide064?Theme.Brush("TextMuted"):Working&&Outcome is not ("Error" or "SyncError")?Theme.Tone("Info"):Offline51&&Outcome=="Working"?Theme.Brush("TextMuted"):Outcome switch {"Error" or "SyncError"=>Theme.Tone("Error"),"Warning" or "Discrepancy"=>Theme.Brush("AttentionIcon39"),"Reboot"=>Theme.Tone("Reboot"),"Success" or "WsusHealthy"=>Theme.Tone("Success"),"Stale" or "Unknown" or "WsusIncomplete" or ""=>Theme.Brush("TextMuted"),_=>Theme.Tone("Info")};
 public bool Working=>working&&(!Offline51||linkGrace);public bool WorkBusy=>workBusy&&!Offline51;public int WorkProgress=>workProgress;public string RecentHint=>Booting064?"Перезагрузка Windows":interruptedTransfer?recentHint:LinkKind is "ManualOff" or "Delayed" or "Recovering"?LinkHint.Split('\n')[0]:LinkKind is "Unreachable" or "Access"?(LinkKind is "Access" or "Delayed"?"Нет доступа":"Нет связи")+" · "+(LinkHint.Split('\n').FirstOrDefault(t=>t.StartsWith("Последний ответ:"))?.Split(" · ")[0].Replace("Последний ответ:","ответ")??"нет успешных ответов"):recentHint;
 public System.Windows.Visibility ActivityVisibility=>!Target.AdDisabled&&Working?System.Windows.Visibility.Visible:System.Windows.Visibility.Collapsed;
 public System.Windows.Media.Brush ActivityBrush=>focused?(System.Windows.Media.Brush)System.Windows.Application.Current.FindResource("SelectionSurface"):Working?Theme.Brush("ActiveSurface"):System.Windows.Media.Brushes.Transparent;
 public string WorkMotionSpeed=>workFast?"fast":"slow";
 public System.Windows.Visibility WorkMotionVisibility=>!Target.AdDisabled&&Working&&!Offline51&&!interruptedTransfer?System.Windows.Visibility.Visible:System.Windows.Visibility.Collapsed;
 public void SetActivity(bool active,int? progress,string hint,bool focus,bool interrupted=false,bool fast=false){if(workFast==fast&&interruptedTransfer==interrupted&&working==active&&workBusy==(active&&!progress.HasValue)&&workProgress==(progress??0)&&recentHint==hint&&focused==focus)return;workFast=fast;interruptedTransfer=interrupted;working=active;workBusy=active&&!progress.HasValue;workProgress=progress??0;recentHint=hint;focused=focus;RefreshGlyphs064();foreach(var n in new[]{"Working","WorkBusy","WorkProgress","WorkMotionSpeed","WorkMotionVisibility","RecentHint","NavigationOutcomeHint","ActivityVisibility","ActivityBrush","DisplayOutcome51","DeviceBrush39"})PropertyChanged?.Invoke(this,new(n));}
 string service43="";public string Service43=>service43;public System.Windows.Visibility ServiceVisibility43=>!Target.AdDisabled&&!Hide064&&service43.Length>0?System.Windows.Visibility.Visible:System.Windows.Visibility.Collapsed;public void SetService43(string value){if(service43==value)return;service43=value;PropertyChanged?.Invoke(this,new(nameof(Service43)));PropertyChanged?.Invoke(this,new(nameof(ServiceVisibility43)));}
 public string LinkKind {get;private set;}="Unknown";string linkHint="";public string LinkHint {get=>string.IsNullOrWhiteSpace(linkHint)?"Доступность WinRM ещё не проверена. Нажмите «Подключение» или «Обновить статусы». Это не означает отсутствие связи.":linkHint;private set=>linkHint=value;}public System.Windows.Media.Brush ProgressBrush37=>Target.AdDisabled?Theme.Brush("DisabledName36"):Theme.Brush("InfoText");
 public System.Windows.Media.Brush LinkBrush=>Target.AdDisabled?Theme.Brush("DisabledName36"):LinkKind=="Connected"?Theme.Brush("SuccessText"):LinkKind=="SavedConnected"?Theme.Brush("TextMuted"):LinkKind is "Access" or "Delayed" or "Recovering"?Theme.Brush("WarningText"):Theme.Brush("TextMuted");
 public void SetConnection(string kind,string hint,bool booting=false){if(LinkKind==kind&&Booting064==booting){if(linkHint!=hint){linkHint=hint;PropertyChanged?.Invoke(this,new(nameof(LinkHint)));PropertyChanged?.Invoke(this,new(nameof(RecentHint)));}return;}LinkKind=kind;LinkHint=hint;Booting064=booting;RefreshGlyphs064();foreach(var n in new[]{"LinkKind","LinkHint","LinkBrush","RecentHint","DisplayOutcome51","DeviceBrush39","OutcomeBrush","Working","WorkBusy","ActivityVisibility","ActivityBrush"})PropertyChanged?.Invoke(this,new(n));}
 public string Outcome {get;set;}="";string outcomeHint="";public string OutcomeHint {get=>string.IsNullOrWhiteSpace(outcomeHint)?"Состояние WSUS неизвестно: данные ещё не получены. Нажмите «Прочитать отчёт сервера» или «Обновить статусы».":outcomeHint;set=>outcomeHint=value;}
 public string OutcomeIcon=>Outcome switch {"Error" or "SyncError"=>"✖","Warning" or "Discrepancy"=>"⚠","Success" or "WsusHealthy" or "Needed"=>"✓","Stale"=>"◷","Reboot"=>"⟳","NoWsus"=>"⊘","Unreachable"=>"⌁","Access"=>"🔒",_=>"?"};
 public System.Windows.Media.Brush OutcomeBrush=>Target.AdDisabled?Theme.Brush("DisabledName36"):Booting064?Theme.Tone("Reboot"):Hide064?Theme.Brush("TextMuted"):linkGrace?Theme.Brush("InfoText"):Offline51&&Outcome=="Working"?Theme.Brush("TextMuted"):Outcome switch {"Error" or "SyncError"=>Theme.Brush("ErrorText"),"Warning" or "Discrepancy"=>Theme.Brush("AttentionIcon39"),"Reboot"=>Theme.Tone("Reboot"),"Success" or "WsusHealthy"=>Theme.Brush("SuccessText"),"Needed" or "Working" or "ReportPending"=>Theme.Brush("InfoText"),"Stale"=>Theme.Brush("TextMuted"),_=>Theme.Brush("TextMuted")};
 public int? Needed37 {get;private set;}public bool NeededComplete37 {get;private set;}public string NeededHint37 {get;private set;}="";
 public string NeededText37=>Needed37>0?"↓ "+(NeededComplete37?"":"≥ ")+Needed37:"";
 public System.Windows.Visibility NeededVisibility37=>!Target.AdDisabled&&!Hide064&&!Booting064&&!linkGrace&&Needed37>0?System.Windows.Visibility.Visible:System.Windows.Visibility.Collapsed;
 public System.Windows.Media.Brush NeededBrush37=>Target.AdDisabled?Theme.Brush("DisabledName36"):Theme.Brush("InfoText");
 public void SetNeeded37(int? count,bool complete,string hint){if(Needed37==count&&NeededComplete37==complete&&NeededHint37==hint)return;Needed37=count;NeededComplete37=complete;NeededHint37=hint;foreach(var n in new[]{"NeededText37","NeededHint37","NeededVisibility37","NeededBrush37"})PropertyChanged?.Invoke(this,new(n));}
 public void SetOutcome(string value,string hint){if(Outcome==value&&outcomeHint==hint)return;Outcome=value;OutcomeHint=hint;Refresh();}
 public string Address40 {get;private set;}="";public string AddressHint40 {get;private set;}="";
 public System.Windows.Visibility AddressVisibility40=>!Target.AdDisabled&&Address40.Length>0?System.Windows.Visibility.Visible:System.Windows.Visibility.Collapsed;
 public void SetAddress40(string value,string hint){if(Address40==value&&AddressHint40==hint)return;Address40=value;AddressHint40=hint;foreach(var n in new[]{nameof(Address40),nameof(AddressHint40),nameof(AddressVisibility40)})PropertyChanged?.Invoke(this,new(n));}
 public bool IdentityConflict58 {get;private set;}
 public System.Windows.Visibility IdentityVisibility58=>!Target.AdDisabled&&IdentityConflict58?System.Windows.Visibility.Visible:System.Windows.Visibility.Collapsed;
 public void SetIdentityConflict58(bool value){if(value==IdentityConflict58)return;IdentityConflict58=value;PropertyChanged?.Invoke(this,new(nameof(IdentityVisibility58)));}
 string recentReason61="";
 public string RecentReason61=>recentReason61;
 public System.Windows.Visibility RecentReasonVisibility61=>!Target.AdDisabled&&recentReason61.Length>0?System.Windows.Visibility.Visible:System.Windows.Visibility.Collapsed;
 public void SetRecentReason61(string value){if(value==recentReason61)return;recentReason61=value;PropertyChanged?.Invoke(this,new(nameof(RecentReason61)));PropertyChanged?.Invoke(this,new(nameof(RecentReasonVisibility61)));}
 public event PropertyChangedEventHandler? PropertyChanged;
}

public sealed class LocalDateConverter : System.Windows.Data.IValueConverter {
 public static string Format(string value)=>DateTimeOffset.TryParse(value,out var time)?time.ToLocalTime().ToString("dd.MM.yyyy HH:mm:ss"):value;
 public object Convert(object value,Type targetType,object parameter,System.Globalization.CultureInfo culture)=>parameter?.ToString()=="Short"&&DateTimeOffset.TryParse(value?.ToString(),out var time)?time.ToLocalTime().ToString("dd.MM.yyyy HH:mm:ss"):Format(value?.ToString()??"");
 public object ConvertBack(object value,Type targetType,object parameter,System.Globalization.CultureInfo culture)=>throw new NotSupportedException();
}


