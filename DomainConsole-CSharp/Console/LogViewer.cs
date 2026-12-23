using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Documents;
using System.Text;
using System.Text.RegularExpressions;
using DomainConsole.Shared;
namespace DomainConsole;
public sealed class LogViewer:UserControl {
 public static readonly DependencyProperty TextProperty=DependencyProperty.Register(nameof(Text),typeof(string),typeof(LogViewer),new PropertyMetadata("",(d,e)=>((LogViewer)d).ScheduleRender()));
 public string Text {get=>(string)GetValue(TextProperty);set=>SetValue(TextProperty,value);}
 public static readonly DependencyProperty CaptionProperty=DependencyProperty.Register(nameof(Caption),typeof(string),typeof(LogViewer),new PropertyMetadata("",(d,e)=>{var v=(LogViewer)d;v.caption.Text=(string)e.NewValue;v.caption.Visibility=string.IsNullOrEmpty((string)e.NewValue)?Visibility.Collapsed:Visibility.Visible;v.ApplyHeader47();v.arrangeToolbar33?.Invoke();}));
 public string Caption{get=>(string)GetValue(CaptionProperty);set=>SetValue(CaptionProperty,value);}
 readonly TextBlock caption=new(){FontSize=14,FontWeight=FontWeights.SemiBold,VerticalAlignment=VerticalAlignment.Center,Margin=new(0,0,8,0),Visibility=Visibility.Collapsed};
 readonly StackPanel groups=new();readonly ScrollViewer scroll=new(){VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
 readonly TextBox search=new(){MinWidth=70,ToolTip="Подсветить совпадения в кратком журнале. Полные исходные логи доступны кнопкой «Журналы»."};readonly ComboBox filter=new(){Width=100};readonly TextBlock counter=new(){VerticalAlignment=VerticalAlignment.Center,Foreground=Brushes.SlateGray,Margin=new(4,0,4,0)};
 readonly List<Button> commandOnlyButtons31=new();readonly Dictionary<string,bool> expanded=new();readonly List<(Run Run,RichTextBox Box,Expander Group)> hits=new();int currentHit=-1;string? clearedText;bool renderPending;
 Action? arrangeToolbar33;
 string shellMode="";public string ShellMode {get=>shellMode;set{if(shellMode==value)return;shellMode=value;foreach(var button in commandOnlyButtons31)button.Visibility=value=="Report"?Visibility.Collapsed:Visibility.Visible;ApplyPalette32();arrangeToolbar33?.Invoke();}}Brush BodyBrush=>Theme.Brush(shellMode=="Report"?"ReportSurface":"EditorSurface");
 readonly Grid header47=new();
 string reportTone="Unknown";
 public string ReportTone{get=>reportTone;set{if(value==reportTone)return;reportTone=value;ApplyHeader47();}}
 void ApplyHeader47(){
  bool report=shellMode=="Report";
  header47.SetResourceReference(Panel.BackgroundProperty,!report?"OperationHeader47":reportTone=="Success"?"ReportHeader47":"HeaderSurface");
  caption.Foreground=Theme.Tone(report?reportTone:"Info");
 }
 void ApplyPalette32(){ApplyHeader47();groups.Background=BodyBrush;scroll.Background=BodyBrush;scroll.Resources.Remove("ScrollTrack");scroll.Resources.Remove("ScrollThumb");ScheduleRender();}

 public bool OmitMain46 {get;set;}
 public bool AutoScroll {get;set;}
 public event EventHandler? SystemLogsRequested;public event EventHandler? CopyRequested;public event EventHandler? DownloadRequested;public event EventHandler? LocalEventsRequested40;public event EventHandler? RefreshRequested;
 public LogViewer(){
  SetResourceReference(ForegroundProperty,"TextPrimary");
  var dock=new DockPanel();var tools=header47;tools.Margin=new(0,0,0,4);
  foreach(var width in new[]{GridLength.Auto,new GridLength(1,GridUnitType.Star),GridLength.Auto,GridLength.Auto})tools.ColumnDefinitions.Add(new(){Width=width});
  tools.RowDefinitions.Add(new(){Height=GridLength.Auto});tools.RowDefinitions.Add(new(){Height=GridLength.Auto});
  caption.MaxWidth=340;caption.TextTrimming=TextTrimming.CharacterEllipsis;caption.SetBinding(ToolTipProperty,new System.Windows.Data.Binding(nameof(Caption)){Source=this});tools.Children.Add(caption);
  var field=new DockPanel();var navigation=new StackPanel{Orientation=Orientation.Horizontal};navigation.Children.Add(counter);
  foreach(var pair in new[]{("up",-1),("down",1)}){var button=ToolButton33(pair.Item1,pair.Item2<0?"Предыдущее совпадение":"Следующее совпадение");int delta=pair.Item2;button.Click+=(s,e)=>MoveMatch(delta);navigation.Children.Add(button);}
  DockPanel.SetDock(navigation,Dock.Right);field.Children.Add(navigation);var searchField=new Grid();search.Margin=new(0,0,5,0);searchField.Children.Add(search);var hint=new TextBlock{Text="Поиск в журнале",Margin=new(7,0,0,0),VerticalAlignment=VerticalAlignment.Center,IsHitTestVisible=false};hint.SetResourceReference(TextBlock.ForegroundProperty,"TextMuted");searchField.Children.Add(hint);
  search.TextChanged+=(s,e)=>{hint.Visibility=search.Text.Length==0?Visibility.Visible:Visibility.Collapsed;ScheduleRender();};search.KeyDown+=(s,e)=>{if(e.Key==System.Windows.Input.Key.Enter){MoveMatch(System.Windows.Input.Keyboard.Modifiers.HasFlag(System.Windows.Input.ModifierKeys.Shift)?-1:1);e.Handled=true;}};field.Children.Add(searchField);Grid.SetColumn(field,1);tools.Children.Add(field);
  filter.ItemsSource=new[]{"Все записи","Ошибки","Замечания"};filter.SelectedIndex=0;filter.ToolTip="Фильтр краткого журнала";filter.Margin=new(3,0,3,0);Grid.SetColumn(filter,2);tools.Children.Add(filter);
  var actions=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};var copy=ToolButton33("copy","Копировать раскрытые разделы журнала с учётом фильтра.");copy.Click+=(s,e)=>CopyRequested?.Invoke(this,EventArgs.Empty);
  var download=ToolButton33("folder","Скачать полные исходные журналы выбранного задания.");download.Click+=(s,e)=>{var menu=new ContextMenu();var jobLogs=new MenuItem{Header="Журналы выбранного задания"};jobLogs.Click+=(a,b)=>DownloadRequested?.Invoke(this,EventArgs.Empty);var systemLogs=new MenuItem{Header="Полные CBS.log и DISM.log · текущий снимок"};systemLogs.Click+=(a,b)=>SystemLogsRequested?.Invoke(this,EventArgs.Empty);menu.Items.Add(jobLogs);menu.Items.Add(systemLogs);var events40=new MenuItem{Header="Журнал связи и событий · исходные записи"};events40.Click+=(a,b)=>LocalEventsRequested40?.Invoke(this,EventArgs.Empty);menu.Items.Add(events40);menu.PlacementTarget=download;menu.IsOpen=true;};
  var clear=ToolButton33("clear","Очистить только окно вывода. История и файлы сохраняются.");clear.Click+=(s,e)=>ClearDisplay();var refresh=ToolButton33("refresh","Получить результат текущего задания и вернуть очищенный вывод.");refresh.Click+=(s,e)=>{clearedText=null;ScheduleRender();RefreshRequested?.Invoke(this,EventArgs.Empty);};
  commandOnlyButtons31.Add(download);commandOnlyButtons31.Add(clear);foreach(var button in new[]{copy,download,clear,refresh})actions.Children.Add(button);Grid.SetColumn(actions,3);tools.Children.Add(actions);
  arrangeToolbar33=()=>{bool report=shellMode=="Report";field.Visibility=filter.Visibility=report?Visibility.Collapsed:Visibility.Visible;bool narrow=!report&&tools.ActualWidth<600;caption.MaxWidth=340;filter.Width=100;Grid.SetRow(field,narrow?1:0);Grid.SetColumn(field,narrow?0:1);Grid.SetColumnSpan(field,narrow?4:1);field.Margin=new(0,narrow?4:0,0,0);};tools.SizeChanged+=(s,e)=>arrangeToolbar33();
  var toolbar=new Border{Padding=new(6,2,6,2),CornerRadius=new(5,5,0,0),Child=tools};toolbar.SetResourceReference(Border.BackgroundProperty,"HeaderSurface");DockPanel.SetDock(toolbar,Dock.Top);dock.Children.Add(toolbar);
  groups.Background=BodyBrush;scroll.Background=BodyBrush;scroll.Content=groups;dock.Children.Add(scroll);var frame=new Border{CornerRadius=new(5),BorderThickness=new(1),Child=dock};frame.SetResourceReference(Border.BorderBrushProperty,"Outline");frame.SetResourceReference(Border.BackgroundProperty,"EditorSurface");Content=frame;
  IsVisibleChanged+=(s,e)=>{if(IsVisible)ScheduleRender();};Loaded+=(s,e)=>{Theme.Changed+=ApplyPalette32;ApplyPalette32();arrangeToolbar33();};Unloaded+=(s,e)=>Theme.Changed-=ApplyPalette32;filter.SelectionChanged+=(s,e)=>ScheduleRender();
 }
 static Button ToolButton33(string icon,string hint){var button=new Button{Content=UiIcon32.Create(icon),ToolTip=hint,Padding=new(4),Margin=new(1,0,1,0),MinWidth=28,MinHeight=28};button.SetResourceReference(StyleProperty,"GhostIconButton");return button;}

 public static List<(string Title,string Body)> Sections(string text){var result=new List<(string,string)>();string title="Результат";var body=new StringBuilder();foreach(var line in text.Replace("\r\n","\n").Split('\n')){if(line.StartsWith("## ")){if(body.ToString().Trim().Length>0)result.Add((title,body.ToString().Replace("\r\n","\n").TrimEnd()));title=line[3..];body.Clear();}else body.AppendLine(line);}if(body.ToString().Trim().Length>0)result.Add((title,body.ToString().Replace("\r\n","\n").TrimEnd()));return CleanSections40(result);}
 public static List<(string Title,string Body)> CleanSections40(List<(string Title,string Body)> source){
  var result=new List<(string Title,string Body)>();var seen=new HashSet<string>(StringComparer.Ordinal);
  foreach(var part in source){
   bool diagnostic=part.Title.Contains("диагност",StringComparison.OrdinalIgnoreCase);
   if(diagnostic){var meaningful=part.Body.Split('\n').Where(line=>!Regex.IsMatch(line,@"^\s*(?:--- .+ ---|(?:Диагностика: )?(?:запрошена|выполняется|собрана отдельно от основного задания|ожидает сбора|собрана|не запрошена|собирается · лимит 5 минут(?: · \d+ сек)?)\.?|(?:Запрос|Чтение|Сбор) (?:файлов )?диагностики(?:\.{3})?)\s*$",RegexOptions.IgnoreCase)).Select(x=>x.Trim()).Where(x=>x.Length>0).ToList();if(meaningful.Count==0)continue;}
   string key=part.Title.Trim()+"\n"+part.Body.Replace("\r\n","\n").Trim();if(!seen.Add(key))continue;result.Add(part);
  }
  return result;
 }
 public string VisibleText()=>string.Join(Environment.NewLine+Environment.NewLine,groups.Children.OfType<Expander>().Where(e=>e.IsExpanded).Select(e=>((e.Header as TextBlock)?.Text??e.Header.ToString())+Environment.NewLine+(e.Tag as string??"")));
 public void ClearDisplay(){clearedText=Text;groups.Children.Clear();hits.Clear();currentHit=-1;counter.Text="";}
 public void SetExpanded(string title,bool open){expanded[title]=open;Render();}
 public static string LineTone(string line){if(line.StartsWith("⟳ Перезагрузка ·",StringComparison.Ordinal))return "Reboot";if(line.StartsWith("Проверка неполная:",StringComparison.Ordinal))return "Warning";if(line=="Установка успешна")return "Success";if(Regex.IsMatch(line,@"^[✓✕⚠•] (Обновления|Отчёт WSUS|Перезагрузка) ·"))return line[0]=='✓'?"Success":line[0]=='✕'?"Error":line[0]=='⚠'?"Warning":"Info";if(line.StartsWith("Установка успешна · требуется перезагрузка")||line.StartsWith("По последней проверке требовалась перезагрузка"))return "Reboot";if(line.StartsWith("Проверено · необходимых обновлений нет",StringComparison.Ordinal))return "Success";if(line.StartsWith("Требуется перезагрузка",StringComparison.Ordinal))return "Reboot";if(line.StartsWith("Данные клиента и WSUS расходятся",StringComparison.Ordinal))return "Warning";if(line.StartsWith("Перезагрузка Windows подтверждена"))return "Success";if(line.Contains("Флаги перезагрузки не проверены")||line.Contains("флаги не уточнены"))return "Warning";if(line.StartsWith("Ошибка ·"))return "Error";if(line.StartsWith("Нужна перезагрузка"))return "Reboot";if((line.StartsWith("Завершено")&&!line.Contains("ошиб",StringComparison.OrdinalIgnoreCase))||line.Contains(": работает"))return "Success";if(line.StartsWith("Ошибок по отчёту WSUS:"))return "Error";if(line.StartsWith("Требуют перезагрузки по отчёту WSUS:"))return "Reboot";if(line.StartsWith("Последний поиск WSUS завершился с ошибкой"))return "Error";if(line.StartsWith("Отчёт WSUS устарел")||line.StartsWith("Получение нового отчёта WSUS не подтверждено")||line.StartsWith("Не удалось обновить данные WSUS"))return "Warning";if(line.StartsWith("Последний отчёт клиента: "))return ReportPresentation35.ReportLineTone(line);if(line.StartsWith("Последнее соединение с WSUS:"))return "Normal";if(line.StartsWith("К установке по прежнему отчёту:",StringComparison.Ordinal))return "Stale";if(line.StartsWith("К установке по отчёту без подтверждённой даты:",StringComparison.Ordinal))return "Unknown";if(Regex.IsMatch(line,@"К установке:\s*0\b")&&!line.Contains("неизвест")&&!line.Contains("больше"))return "Success";if(line.StartsWith("К установке:"))return line.Contains("— ·")||line.Contains("≥")?"Warning":"Info";if(line.StartsWith("Далее:")||line.StartsWith("Первое действие:"))return "Info";if(Regex.IsMatch(line,@"(?i)ResultCode\s+2\b.*HRESULT\s+0\s*\(0x00000000\)"))return "Success";if(Regex.IsMatch(line,@"(?i)данные расходятся|не окончательный|код.*не получен|0x80242014|ожидается установка|предыдущее событие|прежняя неудачная"))return "Warning";if(Regex.IsMatch(line,@"(?i)ошибок:\s*0\b|без замечаний|не обнаружила нарушений|отчётность работает"))return "Success";if(Regex.IsMatch(line,@"(?i)предупреж|неполн|частичн|не расшифр|не подтвержд|ограничени|рекомендаци|рекоменду|Предыдущий снимок|WARNING|retry"))return "Warning";if(LogPresentation.Anomaly(line))return "Error";if(Regex.IsMatch(line,@"(?i)успешно|получен сервером|Succeeded|Очистка очереди.*не требуется"))return "Success";return "Normal";}
 static Dictionary<string,string> DateHints36(string source){var result=new Dictionary<string,string>(StringComparer.Ordinal);foreach(var original in source.Split('\n')){int marker=original.IndexOf(": ",StringComparison.Ordinal);if(marker>=0&&Regex.IsMatch(original,@"\d{2}\.\d{2}\.\d{4} \d{2}:\d{2}:\d{2}"))result.TryAdd(original[..(marker+2)],Regex.Replace(original,@"(?<=\d{2}:\d{2}:\d{2}) [+-]\d{2}:\d{2}",""));}return result;}
 static string? DateHint36(string line,Dictionary<string,string> hints){int marker=line.IndexOf(": ",StringComparison.Ordinal);return marker<0?null:hints.GetValueOrDefault(line[..(marker+2)]);}
 void ScheduleRender(){if(!IsVisible||renderPending)return;renderPending=true;Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background,new Action(()=>{renderPending=false;Render();}));}
 public static List<(int Start,int Length)> MatchRanges(string text,string query){var result=new List<(int,int)>();if(string.IsNullOrEmpty(query))return result;int start=0,index;while(start<text.Length&&(index=text.IndexOf(query,start,StringComparison.OrdinalIgnoreCase))>=0){result.Add((index,query.Length));start=index+query.Length;}return result;}
 void MoveMatch(int delta){if(hits.Count==0)return;if(currentHit>=0)hits[currentHit].Run.Background=Brushes.DarkSlateBlue;currentHit=currentHit<0?(delta<0?hits.Count-1:0):(currentHit+delta+hits.Count)%hits.Count;var hit=hits[currentHit];hit.Run.Background=Theme.Brush("WarningText");hit.Group.IsExpanded=true;hit.Box.UpdateLayout();hit.Box.Selection.Select(hit.Run.ContentStart,hit.Run.ContentEnd);hit.Box.BringIntoView(hit.Run.ContentStart.GetCharacterRect(LogicalDirection.Forward));counter.Text=(currentHit+1)+" / "+hits.Count;}
 static readonly Regex OutputFileHeading213=new(@"(?m)^\[[^\]\r\n]+\.(?:out|err)\](?: · [^\r\n]*)?\r?$",RegexOptions.IgnoreCase);
 static readonly Regex BitsOutputHeading213=new(@"^\[step-\d+-bits-observation\.(out|err)\]$",RegexOptions.IgnoreCase);
 static readonly Regex EmptyBitsSnapshots213=new(@"\A\s*(?:\[\s*\]\s*)+\z");
 static readonly Regex BitsTimeline213=new(@"(?m)^Не удалось обновить снимок BITS · (.+) · (\d+ сек) · завершено$");
 static string? TechnicalHeading213(string title){
  const string prefix="Технические подробности · ";
  if(title==prefix+"вывод операции")return null;
  const string legacyPrefix="Технический журнал · ";
  int prefixLength=title.StartsWith(prefix,StringComparison.Ordinal)?prefix.Length:
   title.StartsWith(legacyPrefix,StringComparison.Ordinal)?legacyPrefix.Length:0;
  if(prefixLength>0&&title.Length>prefixLength){
   string heading=title[prefixLength..];
   return char.ToUpperInvariant(heading[0])+heading[1..];
  }
  return title switch{
   "Технические подробности" or "Технический журнал"=>"",
   "Этапы выполнения"=>"Этапы выполнения",
   "Актуальность снимка" or "Последнее чтение WSUS" or "Сбор диагностики"=>title,
   _ when title.StartsWith("Технические сведения",StringComparison.Ordinal)||
          title.StartsWith("Техническая статистика",StringComparison.Ordinal)||
          title.StartsWith("Технический журнал",StringComparison.Ordinal)||
          title.StartsWith("Сведения о задании",StringComparison.Ordinal)=>title,
   _=>null
  };
 }
 public static List<(string Title,string Body)> CompactSections61(List<(string Title,string Body)> source,bool omitMain){
  var result=new List<(string Title,string Body)>();
  var technical=new List<string>();
  var seen=new HashSet<(string Title,string Body)>();
  foreach(var (title,body) in source){
   if(omitMain&&title=="Главное")continue;
   if(title=="Вывод команды"&&body.Contains("-bits-observation.",StringComparison.OrdinalIgnoreCase)){
    var headers=OutputFileHeading213.Matches(body);
    if(!headers.Cast<Match>().Any(h=>BitsOutputHeading213.IsMatch(h.Value.TrimEnd()))){
     result.Add((title,body));continue;
    }
    var raw=new StringBuilder(body[..headers[0].Index]);
    var bits=new List<string>();
    for(int i=0;i<headers.Count;i++){
     var header=headers[i];
     int end=i+1<headers.Count?headers[i+1].Index:body.Length;
     var block=body[header.Index..end];
     var file=BitsOutputHeading213.Match(header.Value.TrimEnd());
     if(!file.Success){raw.Append(block);continue;}
     string value=body[(header.Index+header.Length)..end].Trim();
     if(value.Length>0&&(file.Groups[1].Value.Equals("err",StringComparison.OrdinalIgnoreCase)||!EmptyBitsSnapshots213.IsMatch(value)))
      bits.Add(block.TrimEnd());
    }
    string ordinary=raw.ToString().TrimEnd();
    if(ordinary.Length>0)result.Add((title,ordinary));
    if(bits.Count>0)technical.Add("Снимки BITS\n"+string.Join("\n\n",bits));
    continue;
   }
   string? heading=TechnicalHeading213(title);
   if(heading==null){
    result.Add((title=="Технические подробности · вывод операции"?"Вывод операции":title,body));continue;
   }
   string value213=string.Equals(heading,"Этапы выполнения",StringComparison.OrdinalIgnoreCase)?
    BitsTimeline213.Replace(body,"Снимок BITS · $1 · $2 · не получен"):body;
   if(!string.IsNullOrWhiteSpace(value213)&&seen.Add((heading,value213.Trim())))
    technical.Add(heading.Length==0?value213:heading+"\n"+value213);
  }
  if(technical.Count>0)result.Add(("Технические подробности",string.Join("\n\n",technical)));
  return result;
 }
 List<(string Title,string Body)> DisplaySections46(List<(string Title,string Body)> source)=>CompactSections61(source,OmitMain46);
 void Render(){if(clearedText==Text)return;clearedText=null;double offset=scroll.VerticalOffset;var dateHints36=DateHints36(Text??"");var selections41=groups.Children.OfType<Expander>().Where(x=>x.Header is TextBlock&&x.Content is RichTextBox box&&!box.Selection.IsEmpty).ToDictionary(x=>((TextBlock)x.Header).Text,x=>{var box=(RichTextBox)x.Content;return (Start:box.Document.ContentStart.GetOffsetToPosition(box.Selection.Start),End:box.Document.ContentStart.GetOffsetToPosition(box.Selection.End),Text:box.Selection.Text);});groups.Children.Clear();hits.Clear();currentHit=-1;int remainingLines=1800;foreach(var (title,body) in DisplaySections46(Sections(Display36.Text(ResultPresentation36.Format(Text??""))))){if(OmitMain46&&title=="Главное")continue;string display=body;if(filter.SelectedIndex==1)display=LogPresentation.ErrorContext(body);if(filter.SelectedIndex==2)display=string.Join("\n",body.Split('\n').Where(x=>LineTone(x)=="Warning"));if(filter.SelectedIndex>0&&(display.Length==0||display.StartsWith("В выбранном интервале")))continue;display=System.Text.RegularExpressions.Regex.Replace(display.Replace("\r\n","\n"),@"\n(?:[ \t]*\n)+","\n");var lines=display.Split('\n');if(lines.Length>remainingLines)display=string.Join("\n",lines.Take(Math.Max(0,remainingLines)))+"\n… Краткий вывод ограничен. Полные исходные файлы — кнопка «Журналы».";remainingLines-=Math.Min(lines.Length,remainingLines);if(remainingLines==0&&groups.Children.Count>0&&display.StartsWith("\n…"))continue;var expander=new Expander{Header=new TextBlock{Text=title,Foreground=Theme.Brush("TextPrimary"),FontWeight=FontWeights.SemiBold,FontFamily=new FontFamily("Segoe UI"),Padding=new(6,0,6,0)},Background=Theme.Brush("SectionSurface"),Foreground=Theme.Brush("TextPrimary"),Margin=new(0,0,0,1),IsExpanded=expanded.TryGetValue(title,out bool open)?open:!title.StartsWith("Техничес")&&!title.StartsWith("Сбор диагностики")&&!title.StartsWith("Сведения о задании")};var document=new FlowDocument{PagePadding=new(0)};var paragraph=new Paragraph{Margin=new(0),LineHeight=16,LineStackingStrategy=LineStackingStrategy.BlockLineHeight};var box=new RichTextBox{FontSize=12,Document=document,IsReadOnly=true,IsDocumentEnabled=false,FontFamily=new FontFamily("Consolas"),Background=BodyBrush,BorderThickness=new(0),Padding=new(6,3,6,3),VerticalScrollBarVisibility=ScrollBarVisibility.Disabled,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};var codeMatch=Regex.Match(display,@"(?i)0x[89a-f][0-9a-f]{7}");if(codeMatch.Success){var menu=new ContextMenu();var find=new MenuItem{Header="Найти описание "+codeMatch.Value+" в Microsoft Learn"};find.Click+=(s,e)=>System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("https://www.bing.com/search?q="+Uri.EscapeDataString(codeMatch.Value+" site:learn.microsoft.com")){UseShellExecute=true});menu.Items.Add(find);box.ContextMenu=menu;}bool firstLine=true;foreach(var line in display.Split('\n')){if(!firstLine)paragraph.Inlines.Add(new LineBreak());firstLine=false;string tone=LineTone(line);if(line.StartsWith("Последний отчёт клиента: ",StringComparison.Ordinal)&&DateHint36(line,dateHints36) is string rawDate41)tone=ReportPresentation35.ReportLineTone(rawDate41);if(tone=="Normal"&&(title.Contains("Рекомендац",StringComparison.OrdinalIgnoreCase)||title.Contains("Автоматическая диагностика",StringComparison.OrdinalIgnoreCase)))tone="Warning";Brush color=Theme.Tone(tone);if(tone!="Normal"&&!title.StartsWith("Технические")&&title!="Вывод команды"&&!string.IsNullOrWhiteSpace(line)){paragraph.Inlines.Add(new InlineUIContainer(new StatusGlyph{Kind=StatusGlyph.ForTone50(tone),Tint=tone=="Warning"?Theme.Brush("AttentionIcon39"):color,Width=12,Height=12,Margin=new(0,0,4,0)}){BaselineAlignment=BaselineAlignment.Center});}var weight=(ReportPresentation35.Emphasized(line)||title=="Главное")?FontWeights.Bold:tone is "Error" or "Warning"?FontWeights.SemiBold:FontWeights.Normal;int pos=0;foreach(var match in MatchRanges(line,search.Text)){if(match.Start>pos)paragraph.Inlines.Add(new Run(line[pos..match.Start]){Foreground=color,FontWeight=weight,ToolTip=DateHint36(line,dateHints36)});var run=new Run(line.Substring(match.Start,match.Length)){Foreground=Brushes.White,Background=Brushes.DarkSlateBlue,FontWeight=FontWeights.Bold};paragraph.Inlines.Add(run);hits.Add((run,box,expander));pos=match.Start+match.Length;}if(pos<line.Length)paragraph.Inlines.Add(new Run(line[pos..]){Foreground=color,FontWeight=weight,ToolTip=DateHint36(line,dateHints36)});}document.Blocks.Add(paragraph);expander.Tag=display;expander.Content=box;if(selections41.TryGetValue(title,out var selected41)){var start41=document.ContentStart.GetPositionAtOffset(selected41.Start);var end41=document.ContentStart.GetPositionAtOffset(selected41.End);if(start41!=null&&end41!=null&&new TextRange(start41,end41).Text==selected41.Text)box.Selection.Select(start41,end41);}expander.Expanded+=(s,e)=>expanded[title]=true;expander.Collapsed+=(s,e)=>expanded[title]=false;groups.Children.Add(expander);}counter.Text=search.Text.Length==0?"":"0 / "+hits.Count;scroll.ScrollToVerticalOffset(offset);if(AutoScroll&&search.Text.Length==0)scroll.ScrollToEnd();}
}


