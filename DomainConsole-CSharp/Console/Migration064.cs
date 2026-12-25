using System.IO;
using System.Security.Cryptography;
using DomainConsole.Shared;
namespace DomainConsole;
public sealed partial class RemoteService {
 static readonly string AgentFile064=Path.Combine(AppContext.BaseDirectory,"Agent","DomainConsole.Agent.exe");
 static readonly Lazy<string> AgentId064=new(()=>{
  using var input=File.OpenRead(AgentFile064);
  return Convert.ToHexString(SHA256.HashData(input)).ToLowerInvariant();
 });
 // The first pass can yield before any collector is launched. Only an owned, outdated
 // registration warrants a second invocation in that very same session.
 internal static string UpgradeRead064(string script,string file,string hash,RetentionSettings retention){
  const string hook="  if($run -and !$run.Accounted -and";
  if(!script.Contains(hook))throw new InvalidOperationException("Не найден этап проверки регистрации");
  string check=Readiness231.SidScript+"\n"+Resource42("migration064.ps1").Replace("@@HASH@@",hash);
  string remote="param($connectMs255,$skip064)\n"+script.Replace(hook,check+"\n"+hook)
   .Replace("$reply=@{ConnectMs255=","$reply=@{Confirmed064=[bool]$confirmed064;ConnectMs255=");
  const string close="Remove-PSSession $s -ErrorAction SilentlyContinue";
  var read=ReadPipeline060(remote,true).Replace(close,"").Replace("$pending060=$pipe060.BeginInvoke()","$null=$pipe060.AddArgument($skip064)\n $pending060=$pipe060.BeginInvoke()");
  const string guard="""
Assert-Idle063
$owned064=Get-ScheduledTask -TaskPath '\' -TaskName 'DomainConsoleCSharp-Maintenance' -ErrorAction Stop
if($owned064.State -ne 'Ready'){throw 'Исполнитель занят или отключён'}
""";
  var prepare=Transfer063(false,"",file,hash,SharedRegistration060(hash,retention))
    .Replace(close,"$null=$null")
    .Replace("if($mode063 -eq 'Stage')",guard+"\nif($mode063 -eq 'Stage')")
    .Replace("Assert-Enabled063\nif(!$valid063)", "Assert-Enabled063\n"+guard+"\nif(!$valid063)")
    .Replace("$replace47=!$oldMaintenance","if(!$oldMaintenance -or $oldMaintenance.State -ne 'Ready'){throw 'Регистрация изменилась'};$replace47=$false");
  return "try{$skip064=$false;$read064={\n"+read+"\n};$raw064=& $read064\n"+
   "if(!$raw064){return};if(($raw064|ConvertFrom-Json).Status -ne 'Upgrade064'){$raw064;return}\n"+
   "$cancel064=[Threading.EventWaitHandle]::OpenExisting($env:DC_CANCEL060);try{if($cancel064.WaitOne(0)){return}}finally{$cancel064.Dispose()}\n"+
   "try{$null=& {\n"+prepare+"\n}}catch{$skip064=$true;$why064=$_.Exception.Message}\n"+
   "$raw064=& $read064;if($raw064){$obj064=$raw064|ConvertFrom-Json;if($skip064){$obj064.Reason+=' · SYSTEM отложено · '+$why064};if($obj064.Status -eq 'Upgrade064'){throw 'Регистрация SYSTEM изменилась во время чтения'};$obj064|ConvertTo-Json -Compress -Depth 30}\n"+
   "}finally{"+close+"}";
 }
}
