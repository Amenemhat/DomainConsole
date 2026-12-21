namespace DomainConsole;
public partial class MainWindow {
 readonly LatestWrite58 reportWrites58=new();
 void PersistReportCache58(){if(Batch236||closing){ScheduleReports236();return;}var ticket=reportWrites58.Reserve();reportWrites58.Commit(ticket,()=>Store.Write("wsus-report-cache.json",reportCache));}
 Task PersistReportCacheAsync58(){if(Batch236||closing){ScheduleReports236();return Task.CompletedTask;}var snapshot=Store.Clone(reportCache);var ticket=reportWrites58.Reserve();return Task.Run(()=>reportWrites58.Commit(ticket,()=>Store.Write("wsus-report-cache.json",snapshot)));}
}
