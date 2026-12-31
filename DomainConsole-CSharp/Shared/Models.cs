using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
namespace DomainConsole.Shared {
 public class ControlRecord37 {public string Standalone610 {get;set;}="";public int Protocol {get;set;}=1;public string AgentPath37 {get;set;}="";public string OwnerId {get;set;}="";public string OwnerLabel {get;set;}="";public string PlanId {get;set;}="";public string LastJobId {get;set;}="";public string Operation {get;set;}="";public string StartedUtc {get;set;}="";public string UpdatedUtc {get;set;}="";public List<string> JobIds {get;set;}=new List<string>();}
 public class CommandStep { public bool TouchesUpdates {get;set;} public string Name {get;set;}="Новая команда"; public string Kind {get;set;}="CMD"; public string Code {get;set;}=""; }
 public class RemoteJob : System.ComponentModel.INotifyPropertyChanged {
  public Catalog612 Catalog612 {get;set;}
  public WsusInstallScope209 Review064 {get;set;}=null!;
  public int SearchRetries237 {get;set;}=5; public int[] SearchWait237 {get;set;}=new[]{60,120,300};
  public int AbortSeconds234 {get;set;}=45;
  public int RecheckSeconds234 {get;set;}=30;
  public int TransferHours234 {get;set;}=12;
  public int PackageMinutes234 {get;set;}=25;
  public int EffectMinutes234 {get;set;}=3;
  public bool Foreground611 {get;set;}
  public bool LowerDuplicate611 {get;set;}
  public int RecoverMinutes068 {get;set;}
  public int SampleSeconds234 {get;set;}=60;
  public bool Recovery610 {get;set;}
  public bool Immediate234 {get;set;}
  public WsusInstallScope209 InstallScope209 {get;set;}public bool Manual56 {get;set;}public string UpdateSource54 {get;set;}="Policy";public bool AutoInstall54 {get;set;}public bool BeginPlan38 {get;set;}public int InstallerSeconds234 {get;set;}public int WaitBudgetSeconds52 {get;set;}=300;public bool WaitForInstaller208 {get;set;}
  public event System.ComponentModel.PropertyChangedEventHandler PropertyChanged;public void RefreshSummary(){if(PropertyChanged!=null)PropertyChanged(this,new System.ComponentModel.PropertyChangedEventArgs("Summary"));}
  public string CommandPreview {get {var text=string.Join("; ",Steps.Select(s=>string.IsNullOrWhiteSpace(s.Code)?s.Name:Regex.Replace(s.Code,@"\s+"," ").Trim()));return text.Length>180?text.Substring(0,177)+"…":text;}}
  public string Summary {get {int running=Targets.Count(t=>t.Status=="Queued"||t.Status=="Sending"||t.Status=="SubmissionUnknown"||t.Status=="Submitted"||t.Status=="Running");int rejected=Targets.Count(t=>t.Status=="LaunchRejected");int errors=Targets.Count(t=>t.Status=="Failed"||t.Status=="CompletedWithErrors"||t.Status=="InterventionRequired"||t.Status=="ConnectionFailed"||t.Status=="AccessDenied");return running>0?"Активно: "+running:errors>0?"Ошибок: "+errors:rejected>0?"Запусков не выполнено: "+rejected:Targets.Count==0?"Нет целей":"Завершено: "+Targets.Count;}}

  public string ConsoleId37 {get;set;}="";public string ConsoleLabel37 {get;set;}="";public string PlanId37 {get;set;}="";public int SearchTimeoutMinutes37 {get;set;}=20;public bool AutomaticChild31 {get;set;}public bool ScanAfterReboot {get;set;}public bool ExplicitRebootScan51 {get;set;}public bool IndependentControl {get;set;}public bool AllowUpdateConflict {get;set;}public bool QueueAfterWsus {get;set;}public int StallMinutes {get;set;}=10;public bool ExclusiveMaintenance {get;set;}
  public string Id {get;set;}=Guid.NewGuid().ToString();public string Created {get;set;}=DateTime.UtcNow.ToString("o");
  public string Name {get;set;}="Задание";public string OutputChannel {get;set;}="";public bool MicrosoftSource {get;set;}public bool AutoReboot {get;set;}public bool ContinueOnError {get;set;}public int DiagnosticLookbackMinutes {get;set;}=15;
  public List<CommandStep> Steps {get;set;}=new List<CommandStep>();public List<TargetRecord> Targets {get;set;}=new List<TargetRecord>();
  public Guid ExpectedRegistrationId157 {get;set;}
  public string ExpectedRegistrationServer157 {get;set;}="";
  public string ExpectedRegistrationStatusServer157 {get;set;}="";
  public bool PlainManualCommand195()=>Manual56&&OutputChannel=="Commands"&&!MicrosoftSource&&Steps.Count>0&&
   Steps.All(step=>!step.TouchesUpdates&&(step.Kind=="CMD"||step.Kind=="PowerShell"));
 }
 public class UpdateAttempt54 {public string Skipped066 {get;set;}="";public string Observation066 {get;set;}="";public string Phase54 {get;set;}="";public string Evidence54 {get;set;}="Agent";public string Id {get;set;}="";public int Revision {get;set;}public string Title {get;set;}="";public string Started54 {get;set;}="";public string Ended54 {get;set;}="";public int? Download {get;set;}public int? ResultCode {get;set;}public int? HResult {get;set;}public bool RebootRequired {get;set;}}
 public class TargetRecord {public DateTimeOffset RetryDelivery249 {get;set;}public bool Priority234 {get;set;}public string OutputReceivedUtc58 {get;set;}="";public List<UpdateAttempt54> UpdateHistory54 {get;set;}=new List<UpdateAttempt54>();public string OriginalConnectionAddress54 {get;set;}="";public long ConnectionGeneration54 {get;set;}public bool AdDisabled {get;set;}public string DirectoryId {get;set;}="";public string AdLastLogonUtc {get;set;}="";public string AdCollectedUtc {get;set;}="";public bool ConnectionSnapshot {get;set;}public string ConnectionAuth {get;set;}="";public string ConnectionAddress {get;set;}="";public bool ConnectionSsl {get;set;}public string ConnectionIdentity {get;set;}="";public string ConnectionName {get;set;}="";public string Name {get;set;}="";public string Host {get;set;}="";public string OU {get;set;}="";public string OS {get;set;}="";public string Status {get;set;}="Queued";public RemoteState State {get;set;}public string Output {get;set;}="";}
 public class CacheResult50 {public int Isolated {get;set;}public int Backups {get;set;}public int PendingDelete {get;set;}public bool CleanupStarted {get;set;}}
 public class StepResult {public CacheResult50 Cache50 {get;set;}public int? UpdatesFound50 {get;set;}public string Kind {get;set;}="";public int? NativeExitCode {get;set;}public string Name {get;set;}="";public int ExitCode {get;set;}public string Started {get;set;}="";public string Ended {get;set;}="";public string Error {get;set;}="";}
 public class InstalledUpdate45 {public string Deadline613 {get;set;}="";public bool? Downloaded613 {get;set;}public string Id {get;set;}="";public int Revision {get;set;}public string Title {get;set;}="";public string At {get;set;}="";}
 public sealed class ManagedBitsTransfer {
  public string Error611 {get;set;}="";
  public string Id {get;set;}="";
  public string UpdateId {get;set;}="";
  public int Revision {get;set;}
  public string Url {get;set;}="";
  public string ObservedUtc {get;set;}="";
  public string State {get;set;}="";
  public long Bytes {get;set;}
  public long Total {get;set;}
  public string LocalName {get;set;}="";
  public string ModifiedUtc {get;set;}="";
  public bool SystemOwned {get;set;}
  public string PolicySource {get;set;}="";
 }
 public enum UpdateWaitPhase {None,Download,Install}
 public sealed class Catalog612 {
  public string Job {get;set;}="";
  public string Target {get;set;}="";
  public string Received {get;set;}="";
  public List<PlanItem612> Items {get;set;}=new List<PlanItem612>();
 }
 public sealed class PlanItem612 : InstalledUpdate45 {
  public bool Outside {get;set;}
  public bool StartedInstall {get;set;}
  public string DownloadOwner {get;set;}="";
  public int Position {get;set;}
  public int Order {get;set;}
  public string Phase {get;set;}="Ожидает";
  public string Reason {get;set;}="";
  public string Owner {get;set;}="Инициатор не установлен";
  public string Deadline {get;set;}="";
  public string Transfer {get;set;}="";
  public string File {get;set;}="";
  public string Url {get;set;}="";
  public List<string> Successors {get;set;}=new List<string>();
  public string Key()=>WsusInstallScope209.UpdateKey(Id,Revision);
 }
 public class RemoteState {
  public string Target612 {get;set;}="";
  public string CatalogStamp612 {get;set;}="";
  public List<PlanItem612> Plan612 {get;set;}

  public bool LocalRecovery068 {get;set;}
  public string RecoveryDetail068 {get;set;}="";
  public ManagedBitsTransfer LastTransfer068 {get;set;}
  public string Observation066 {get;set;}="";
  public bool ObserverClosed066 {get;set;}
  public string ObservationReason066 {get;set;}="";
  public string ObservationKey066 {get;set;}="";
  public string ObservationGuid066 {get;set;}="";
  public int BitsReads066 {get;set;}
  public int LocalRefreshes066 {get;set;}

  public string AgentVersion060 {get;set;}="";
  public UpdateWaitPhase WaitPhase207 {get;set;}
  public string ActionSummary064 {get;set;}="";
  public string ActionReport064 {get;set;}="";
  public bool Detection064 {get;set;}
  public bool EmptyOffers064 {get;set;}
  public List<InstalledUpdate45> OfferedUpdates210 {get;set;}=null!;
  public bool RefreshScope234 {get;set;}public bool AutoInstallNoMatch209 {get;set;}
  public string SearchMode062 {get;set;}="";
  public int RevisionMismatch062 {get;set;}
  public int OutsideIds062 {get;set;}
  public List<string> Excluded062 {get;set;}=null!;
  public int? Raw061 {get;set;}
  public int? Matched061 {get;set;}
  public int? Allowed061 {get;set;}
  public int? Selection061 {get;set;}
  public string Server061 {get;set;}="";
  public string SearchEnd061 {get;set;}="";
  public bool Scoped061 {get;set;}
  public bool SearchCompleted217 {get;set;}
  public string AbortRequested230 {get;set;}="";
  public string NextObservation230 {get;set;}="";
  public bool SearchSettled230 {get;set;}
  public string LastAction060 {get;set;}="";
  public string ActionUtc060 {get;set;}="";
  public int SearchAttempt259 {get;set;}
  public int SearchLimit259 {get;set;}
  public string SearchStarted225 {get;set;}="";
  public string SearchDeadline225 {get;set;}="";
  public bool ReportDeferredForReboot203 {get;set;}
  public ManagedBitsTransfer ManagedBits187 {get;set;}public bool? ManagedSource54 {get;set;}public string UpdateSource54 {get;set;}="";public string ReportRequestedUtc54 {get;set;}="";public bool Deferred52 {get;set;}public string ServiceRecoveryError47 {get;set;}="";public List<InstalledUpdate45> InstalledUpdates45 {get;set;}=new List<InstalledUpdate45>();public int UpdateTotal38 {get;set;}public int UpdateIndex38 {get;set;}public int InstalledCount38 {get;set;}public int ExecutorPid37 {get;set;}public string ExecutorStarted37 {get;set;}="";public bool HasUpdateSteps {get;set;}public int SchemaVersion {get;set;}public bool UpdateOperationStarted {get;set;}public bool ReportRequested {get;set;}public string AutoRebootDueUtc {get;set;}="";
  public RebootEvidence RebootEvidence {get;set;}

  public string ActivityMessage {get;set;}="";public string Recommendation {get;set;}="";public string RecommendationAction {get;set;}="";public string LastMovementUtc {get;set;}="";public string TransferText {get;set;}="";public int ForceCandidatePid {get;set;}public string ForceCandidateStarted {get;set;}="";
  public bool SupportsWuaCancel {get;set;}public bool SupportsImmediateStop {get;set;}public string StopStatus {get;set;}="";public string StopMessage {get;set;}="";
  public string LastOutputUtc {get;set;}="";public string ProgressValue {get;set;}="";public string LastProgressUtc {get;set;}="";public int ProcessId {get;set;}public string ProcessName {get;set;}="";
  public string StageEnded {get;set;}="";public string DiagnosticStatus {get;set;}="NotRequested";public string DiagnosticStarted {get;set;}="";public string DiagnosticEnded {get;set;}="";public string DiagnosticError {get;set;}="";public int DiagnosticProcessId {get;set;}
  public string StageStarted {get;set;}="";public string ReportRequestStatus {get;set;}="Не запрошен";
  public string Id {get;set;}="";public string Status {get;set;}="Queued";public string Stage {get;set;}="";public string Started {get;set;}="";public string Updated {get;set;}="";public string Ended {get;set;}="";
  public int Step {get;set;}public int Total {get;set;}public int? Progress {get;set;}public string Error {get;set;}="";public bool RebootRequired {get;set;}public string RestoreStatus {get;set;}="NotRequested";public int UpdatesRemaining {get;set;}public List<UpdateAttempt54> UpdateIntents54 {get;set;}=new List<UpdateAttempt54>();public List<StepResult> Results {get;set;}=new List<StepResult>();
 }
 public class LibraryEntry {public string Name {get;set;}="";public string Category {get;set;}="Мои команды";public string Description {get;set;}="";public bool Favorite {get;set;}public bool MicrosoftSource {get;set;}public List<CommandStep> Steps {get;set;}=new List<CommandStep>();}
}



