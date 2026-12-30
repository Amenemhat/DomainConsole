namespace DomainConsole;
public partial class MainWindow {
 void Needed37_Click(object sender,System.Windows.RoutedEventArgs e){if(sender is not System.Windows.FrameworkElement {DataContext:ComputerRow row})return;ComputerGrid.SelectedItem=row;MainTabs.SelectedItem=WsusTab;WsusJournalRow37.Height=new(1,System.Windows.GridUnitType.Star);WsusReportRow37.Height=new(2,System.Windows.GridUnitType.Star);ShowCurrent();if(reportCache.TryGetValue(row.Host,out var cache)&&cache.Found&&CacheMatches(cache)){WsusServerOutput.Text=CurrentReportText41(row);WsusServerOutput.SetExpanded("Необходимые обновления · "+(PlanView612(row,cache)?.Offers.Count??EffectiveUpdateViewFor210(row,cache,DateTimeOffset.UtcNow)?.Offers.Count??cache.Report.NeededCount),true);}e.Handled=true;}

 void RefreshNeeded37(ComputerRow row){
  if(!reportCache.TryGetValue(row.Host,out var cached)||!cached.Found||!CacheMatches(cached)){row.SetNeeded37(null,false,"");return;}
  if(PlanView612(row,cached) is {} plan){row.SetNeeded37(plan.Offers.Count,true,plan.Caption);return;}
  if(WaitingForContent210(cached,DateTimeOffset.UtcNow)){row.SetNeeded37(null,false,ContentWait210);return;}
  if(ReuseEmpty062(row,cached,DateTimeOffset.UtcNow)){row.SetNeeded37(null,false,ComparedText061(cached.Report));return;}
  if(EffectiveUpdateViewFor210(row,cached,DateTimeOffset.UtcNow) is { } effective){
   if(effective.Offers.Count==0&&cached.Report.NeededCount>0)row.SetNeeded37(null,false,effective.Caption);
   else row.SetNeeded37(effective.Offers.Count,true,effective.Caption);
   return;
  }
  var report=cached.Report;
  if(NeedsOfferReview210(row,report)){row.SetNeeded37(null,false,"Уточняется список обновлений клиента");return;}
  if(ReportPresentation35.Tone(report.LastReportedUtc,DateTimeOffset.UtcNow,ReportPresentation35.FreshHours)!="Success"){row.SetNeeded37(null,false,"");return;}row.SetNeeded37(report.NeededCount,report.RequiredComplete,"К установке: "+(report.RequiredComplete?"":"≥ ")+report.NeededCount+" — одобрены по данным WSUS\nПо последнему отчёту: "+Display36.Date(report.LastReportedUtc,true)+" · "+ReportPresentation35.Age(report.LastReportedUtc));
 }
}
