using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using DomainConsole.Shared;
namespace DomainConsole;
public partial class MainWindow {
 void ToggleCard069(object sender,RoutedEventArgs e)=>UpdateWsusStage();
 void ToggleBits069(object sender,RoutedEventArgs e){
  bool more=ShowBits069.IsChecked==true;
  BackgroundDetails.Visibility=BitsMore069.Visibility=more?Visibility.Visible:Visibility.Collapsed;
  BitsScroll069.Visibility=more?Visibility.Collapsed:Visibility.Visible;
 }
 static string Title069(string text){
  var kb=Regex.Match(text,@"\bKB\d{5,9}\b",RegexOptions.IgnoreCase);
  var product=Regex.Match(text,@"(?:SQL Server \d{4}|Windows Server \d{4}|Windows (?:10|11)|(?:Microsoft )?Defender)",RegexOptions.IgnoreCase);
  var date=Regex.Match(text,@"\b(20\d{2})[-. ](0[1-9]|1[0-2])\b");
  if(kb.Success&&product.Success&&(text.StartsWith("Скачивание · ")||text.StartsWith("Установка · ")))
   return text.Split('·')[0].Trim()+" · "+product.Value+
    (date.Success?", "+date.Groups[1].Value+" "+date.Groups[2].Value:"")+" · "+kb.Value;
  if(text.Contains("BG_E_NETWORK_DISCONNECTED"))return "Скачивание · BITS не видит подключение к сети · 0x80200010";
  return text.Split('\n')[0];
 }
 static string FitTitle069(string title,double width){
  if(width<=0||width>=title.Length*9.3||(!title.StartsWith("Скачивание · ")&&!title.StartsWith("Установка · ")))return title;
  var kb=Regex.Match(title,@"\bKB\d{5,9}\b",RegexOptions.IgnoreCase);
  if(!kb.Success)return title;
  var date=Regex.Match(title,@"\b20\d{2} (0[1-9]|1[0-2])\b");
  var shortTitle=title.Split('·')[0].Trim()+" · "+kb.Value;
  if(date.Success&&width>=310)shortTitle+=" · "+date.Value;
  return width>=215?shortTitle:kb.Value;
 }
 string stageTitle069="";
 void FitStage069(object sender,SizeChangedEventArgs e){
  if(e.WidthChanged&&ShowMore069.IsChecked!=true&&stageTitle069.Length>0)
   CurrentStage.Text=FitTitle069(stageTitle069,e.NewSize.Width);
 }
 string Summary069(ComputerRow row){
  if(row.Target.AdDisabled)return "Отключён в AD";
  var badge=ReadBadge065(row,DateTimeOffset.UtcNow);
  string wsus=badge.Count is int count?"К установке "+count:"К установке —";
  var report=reportCache.GetValueOrDefault(row.Host);
  if(report?.Found==true&&CacheMatches(report)){
   int errors=Math.Max(report.Report.FailedCount,report.Report.ApprovedFailedCount);
   wsus+=" · WSUS "+(badge.Kind=="Stale"?"прежний отчёт":badge.Kind=="WsusIncomplete"?"неполный отчёт":
    errors>0?"ошибок "+errors:badge.Kind=="SyncError"?"ошибка синхронизации":badge.Kind=="WsusHealthy"?"без ошибок":badge.Stamp);
  }else wsus+=" · WSUS нет отчёта";
  var proof=RebootViewFor40(row);
  return wsus+" · Перезагрузка "+(!proof.Fresh?"не подтверждена":proof.Required switch{true=>"требуется",false=>"не требуется",_=>"не подтверждена"});
 }
 void Compact069(ComputerRow selected,ComputerRow row,bool active,LiveUpdateActivity? live){
  bool more=ShowMore069.IsChecked==true;
  CardExtra069.Visibility=more?Visibility.Visible:Visibility.Collapsed;
  var assessment=AssessClient41(selected);
  if(!active&&assessment.Title==Healthy069&&!selected.Hold064){
   CurrentStage.Text=Healthy069;OperationGlyph38.Kind="Success";
   OperationGlyph38.Tint=CurrentStage.Foreground=Theme.Tone("Success");
   OperationDetail38.Text=assessment.Details;RecommendationButton.Visibility=Visibility.Collapsed;
  }
  var full=CurrentStage.Text;
  var detail=OperationDetail38.Text;
  CurrentStage.ToolTip=full;
  CurrentStage.Text=more?full:Title069(full);
  CurrentStage.TextWrapping=more?TextWrapping.Wrap:TextWrapping.NoWrap;
  OperationDetail38.ToolTip=detail;
  string line=detail.Split('\n')[0];
  var state=row.Target.State;
  if(active&&readFailures34.TryGetValue(ResultKey069(row),out var retry)){
   CurrentStage.Text="Уточняем состояние задания";
   line=LostObservation51(row.Host)?LinkSummary064(selected):
    "Последний ответ "+Display36.Date(state?.Updated??"")+" · следующее чтение "+Display36.Date(retry.Next.ToString("o"));
  }else if(active&&full.StartsWith("Уточняем состояние задания")){
   CurrentStage.Text="Уточняем состояние задания";
   line="Последний ответ "+Display36.Date(state?.Updated??"")+" · "+Title069(state?.Stage??"");
  }else if(active&&full.StartsWith("Скачивание")){
   line=line.Replace("Обновление 1 из 1 · ","").Replace("Скачано ","").Replace(" МБ"," МиБ");
   if(state?.Progress is null or 0){CurrentProgressMotion.Visibility=Visibility.Collapsed;CurrentProgress.IsIndeterminate=false;CurrentProgress.Value=0;}
  }
  if(active&&state?.Stage.StartsWith("Скачив",StringComparison.OrdinalIgnoreCase)==true&&
     live!=null&&FreshActivity(live)&&live.Downloads.Count>0&&!LostObservation51(row.Host)&&!readFailures34.ContainsKey(ResultKey069(row))){
   var proof611=state.LastTransfer068;
   var file611=proof611==null?null:live.Downloads.FirstOrDefault(x=>x.Id==proof611.Id&&x.RemoteName==proof611.Url&&
     x.Total==proof611.Total&&x.LocalName==proof611.LocalName&&x.Received>=proof611.Bytes&&WsusBits187(x,live,true));
   if(file611!=null&&file611.Total>0&&Guid.TryParse(file611.Id,out var id611)&&
      bits187.TryGetValue(BitsKey187(row.Host,id611),out var sample611)&&sample611.Bytes==file611.Received&&
      DateTimeOffset.TryParse(live.CollectedUtc,out var at611)&&sample611.Seen==at611&&
      DateTimeOffset.TryParse(proof611!.ObservedUtc,out var proofAt611)&&
      DateTimeOffset.TryParse(state.StageStarted,out var start611)&&proofAt611>=start611&&proofAt611<=at611){
    double percent611=100d*file611.Received/file611.Total.Value;
    line=$"BITS · {file611.Id[..8]} · {percent611:F1}% · {file611.Received/1048576d:F1} / {file611.Total.Value/1048576d:F1} МиБ · "+
     (sample611.Gap234||sample611.PreviousBytes066<0?"скорость уточняется":$"{sample611.Speed/1024:F1} КиБ/с")+" · "+Display36.Date(live.CollectedUtc);
    detail=line+"\nWUA · "+detail;
    CurrentProgress.IsIndeterminate=false;CurrentProgress.Value=percent611;
   }else{line="WUA · "+line;detail="WUA · "+detail+"\nПривязка передачи BITS к текущему этапу не подтверждена.";}
   OperationDetail38.ToolTip=detail;
  }
  stageTitle069=more?"":CurrentStage.Text;
  if(!more)CurrentStage.Text=FitTitle069(stageTitle069,CurrentStage.ActualWidth);
  if(line==full||line.StartsWith(full+" · "))line="";
  if(string.IsNullOrWhiteSpace(line))line=selected.Hold064?LinkSummary064(selected):selected.Report065.Hint??"";
  OperationDetail38.Text=more&&!string.IsNullOrWhiteSpace(detail)?detail:line;
  OperationDetail38.Height=more?double.NaN:21;
  OperationDetail38.TextWrapping=more?TextWrapping.Wrap:TextWrapping.NoWrap;
  OperationDetail38.Visibility=Visibility.Visible;
  if(!more)ScenarioState215.Text=Summary069(selected);
  CompactBits069(selected.Host,live);
 }
 string bitsView069="";
 void CompactBits069(string host,LiveUpdateActivity? live){
  if(live!=null&&!FreshActivity(live)&&live.Downloads.Count>0){
   BackgroundRelation.Text="Сохранённый снимок · обновление ожидается. Текущий прогресс задания показан отдельно.";
   BackgroundRelation.Foreground=Theme.Tone("Warning");
  }
  bool single=live?.Downloads.Count==1&&BackgroundProgress.Visibility==Visibility.Visible;
  if(!single)BackgroundProgress.Visibility=Visibility.Collapsed;
  if(BackgroundProgress.IsIndeterminate)BackgroundProgress.Visibility=Visibility.Collapsed;
  BackgroundRelation.TextWrapping=TextWrapping.NoWrap;BackgroundRelation.TextTrimming=TextTrimming.CharacterEllipsis;
  BackgroundRelation.ToolTip=BackgroundRelation.Text;
  var key=host+"|"+(live!=null&&FreshActivity(live))+"|"+single+"|"+live?.CollectedUtc+"|"+BackgroundDetails.Text+"|"+Theme.Current;
  if(bitsView069!=key){
   bitsView069=key;BitsRows069.Children.Clear();
   if(live!=null){
    foreach(var item in live.Downloads.OrderBy(x=>x.LocalName,StringComparer.OrdinalIgnoreCase).ThenBy(x=>x.Id)){
     var status=item.State switch{"Queued"=>"В очереди","Connecting"=>"Подключение","Transferring"=>"Передача",
       "Suspended"=>"Пауза","TransientError"=>"Временная ошибка","Transferred"=>"Получено",_=>item.State};
     string bytes=$"{item.Received/1048576d:N1} МиБ";
     if(item.Total is long total&&total>0&&item.Received>=0&&item.Received<=total)
      bytes=$"{100d*item.Received/total:N1}%   ·   {item.Received/1048576d:N1} / {total/1048576d:N1} МиБ";
     if(item.Total>item.Received&&item.Received>=0)bytes+=$"   ·   осталось {(item.Total.Value-item.Received)/1048576d:N1} МиБ";
     if(Guid.TryParse(item.Id,out var id)&&bits187.TryGetValue(BitsKey187(host,id),out var sample)&&
        !sample.Gap234&&sample.PreviousAt066!=default&&sample.Bytes==item.Received&&sample.Speed>0&&
        DateTimeOffset.TryParse(live.CollectedUtc,out var at)&&sample.Seen==at&&FreshActivity(live))
       bytes+=$"   ·   {sample.Speed/1024:N1} КиБ/с";
     bool known=Uri.TryCreate(item.RemoteName,UriKind.Absolute,out var file)&&Uri.TryCreate(live.PolicySource,UriKind.Absolute,out _);
     if(!known)status+=" · источник не установлен";
     else if(!DownloadSource(item,live).StartsWith("Источник совпадает"))status+=" · другой источник";
     string label=item.Id[..Math.Min(8,item.Id.Length)]+"   ·   "+System.IO.Path.GetFileName(item.LocalName);
     var block=new TextBlock{TextTrimming=TextTrimming.CharacterEllipsis,Margin=new(3,2,3,2),ToolTip=item.Id+"\n"+item.LocalName+"\n"+item.RemoteName+"\n"+item.Error};
     block.Inlines.Add(new System.Windows.Documents.Run(status+"   ·   "+bytes){FontWeight=FontWeights.SemiBold,Foreground=Theme.Tone(item.Error.Length>0?"Error":item.State=="Queued"?"Warning":"Info")});
     block.Inlines.Add("   ·   "+label);
     var container=new StackPanel();
     container.Children.Add(block);
     if(!single&&item.Total is long limit&&limit>0&&item.Received>=0&&item.Received<=limit)
      container.Children.Add(new ProgressBar{Maximum=100,Value=100d*item.Received/limit,Height=3,Margin=new(3,0,3,3),IsHitTestVisible=false});
     BitsRows069.Children.Add(container);
    }
    if(live.Downloads.Count==0)BitsRows069.Children.Add(new TextBlock{Text=BackgroundDetails.Text.Trim(),TextWrapping=TextWrapping.Wrap});
   }
  }
  if(live==null||live.Downloads.Count==0)return;
  var files610=live.Downloads.Where(x=>x.LocalName.Length>0&&x.RemoteName.Length>0).ToArray();
  bool duplicates=files610.Any(x=>files610.Any(y=>x.Id!=y.Id&&x.SystemOwned&&y.SystemOwned&&
    x.LocalName.Equals(y.LocalName,StringComparison.OrdinalIgnoreCase)&&Uri.TryCreate(x.RemoteName,UriKind.Absolute,out var uri)&&
    Uri.TryCreate(y.RemoteName,UriKind.Absolute,out var other)&&uri.Equals(other)));
  BackgroundSummary.Text="Фоновая активность · BITS "+live.Downloads.Count+" · снимок "+Display36.Date(live.CollectedUtc)+(FreshActivity(live)?"":" · сохранённый");
  if(duplicates&&FreshActivity(live)){
   BackgroundRelation.Text=files610.FirstOrDefault(x=>Leader611(x,live)&&files610.Any(y=>x.Id!=y.Id&&y.LocalName==x.LocalName&&y.RemoteName==x.RemoteName)) is {} leader611?
    "Один файл · при подтверждённом простое проверим "+leader611.Id+" · остальные передачи сохранены":
    "Один файл · ведущая передача не определена · доступен ручной выбор GUID";
   BackgroundRelation.ToolTip=BackgroundRelation.Text+" · причина появления второго задания неизвестна";
   BackgroundRelation.Foreground=Theme.Tone("Warning");
  }else BackgroundRelation.SetResourceReference(TextBlock.ForegroundProperty,"TextPrimary");
 }
}
