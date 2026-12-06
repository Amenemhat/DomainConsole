$ErrorActionPreference='Stop'
if ($env:COMPUTERNAME -ne 'DCAD' -or (Get-ADDomain).DNSRoot -ne 'dc057.test') { throw 'Isolated lab domain required' }
$lab='C:\DomainConsoleLab'
$dir=Join-Path $lab 'package'
$data=Join-Path $dir 'Data'
$utf8=New-Object Text.UTF8Encoding($false)
function Save-Json($name,$object){[IO.File]::WriteAllText((Join-Path $data $name),(ConvertTo-Json -Depth 10 -InputObject $object),$utf8)}
function Read-Data($name){$p=Join-Path $data $name;if(Test-Path $p){try{return Get-Content -Encoding UTF8 -Raw $p|ConvertFrom-Json}catch{}}}
function Read-History {
 $p=Join-Path $data 'history.json'
 if(Test-Path $p){
  foreach($job in (Get-Content -Encoding UTF8 -Raw $p|ConvertFrom-Json)){
   if($job.Id){$job}
  }
 }
}
function Wait-For($condition,$label,$seconds=180){
 $end=[DateTime]::UtcNow.AddSeconds($seconds)
 while([DateTime]::UtcNow -lt $end){$value=& $condition;if($value){return $value};Start-Sleep -Milliseconds 500}
 throw "Timed out waiting for $label"
}
$process=$null
try{
 Add-Type -AssemblyName UIAutomationClient,UIAutomationTypes
Add-Type -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
public static class DCLabNativeWindows {
    delegate bool Visitor(IntPtr window, IntPtr data);
    [DllImport("user32.dll")] static extern bool EnumThreadWindows(int thread, Visitor callback, IntPtr data);
    [DllImport("user32.dll", CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr window, StringBuilder title, int size);
    [DllImport("user32.dll", CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr window, StringBuilder name, int size);
    [DllImport("user32.dll")] static extern IntPtr GetDlgItem(IntPtr dialog,int id);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h,uint msg,IntPtr w,IntPtr l);
    public static bool ConfirmExpectedDialog(int process,string title) {
        var dialog=Locate(process,title,false);
        var yes=dialog==IntPtr.Zero?IntPtr.Zero:GetDlgItem(dialog,6);
        return yes!=IntPtr.Zero && PostMessage(dialog,0x111,new IntPtr(6),yes);
    }
    public static bool CloseMain(int process) {
        var main=Locate(process,"DomainConsole",true);
        return main!=IntPtr.Zero && PostMessage(main,0x10,IntPtr.Zero,IntPtr.Zero);
    }
    public static IntPtr Locate(int process, string title, bool prefix) {
        var match=IntPtr.Zero;
        foreach(ProcessThread thread in Process.GetProcessById(process).Threads) {
            EnumThreadWindows(thread.Id,delegate(IntPtr h,IntPtr unused) {
                var text=new StringBuilder(600); GetWindowText(h,text,text.Capacity);
                bool same=prefix?text.ToString().StartsWith(title,StringComparison.OrdinalIgnoreCase):text.ToString().Equals(title,StringComparison.OrdinalIgnoreCase);
                if(same){match=h;return false;}
                return true;
            },IntPtr.Zero);
            if(match!=IntPtr.Zero)break;
        }
        return match;
    }
    public static string Inventory(int process) {
        var names=new List<string>();
        foreach(ProcessThread thread in Process.GetProcessById(process).Threads) {
            EnumThreadWindows(thread.Id,delegate(IntPtr h,IntPtr unused){
                var text=new StringBuilder(600);var name=new StringBuilder(120);
                GetWindowText(h,text,text.Capacity);GetClassName(h,name,name.Capacity);
                names.Add(name.ToString()+"["+text.ToString()+"]");return true;
            },IntPtr.Zero);
        }
        return string.Join(", ",names);
    }
}
'@
function Application-Window($title,[bool]$prefix=$false){
 $process.Refresh()
 if($process.HasExited){throw "Application process exited with code $($process.ExitCode)"}
 $handle=[DCLabNativeWindows]::Locate($process.Id,$title,$prefix)
 if($handle -ne [IntPtr]::Zero){return [Windows.Automation.AutomationElement]::FromHandle($handle)}
}

 $root=[Windows.Automation.AutomationElement]::RootElement
 $desc=[Windows.Automation.TreeScope]::Descendants
 function Element($parent,$property,$value){
  if(!$parent){return}
  $c=New-Object Windows.Automation.PropertyCondition($property,$value)
  return $parent.FindFirst($desc,$c)
 }
 function Button($parent,$text){
  $c=New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::ControlTypeProperty,[Windows.Automation.ControlType]::Button)
  foreach($button in $parent.FindAll($desc,$c)){if($button.Current.IsEnabled -and $button.Current.Name.StartsWith($text)){return $button}}
 }
 function Click($e){$e.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke()}
 function Close-Console($window){
  $window.GetCurrentPattern([Windows.Automation.WindowPattern]::Pattern).Close()
  if(![DCLabNativeWindows]::CloseMain($process.Id)){throw 'Could not send WM_CLOSE to the packaged main window'}
  Wait-For {
   if($process.HasExited){return $true}
   try{[void][DCLabNativeWindows]::ConfirmExpectedDialog($process.Id,'Закрытие')}catch{if(!$process.HasExited){throw}}
  } 'packaged console to save and exit' 90|Out-Null
 }
 function Run-Repair($window,$prefix,$expected){
  $button=Wait-For { Button $window $prefix } $prefix
  $caption=$button.Current.Name
  if($caption -notmatch $expected){throw "Unexpected repair membership shown in button: $caption"}
  $async=[PowerShell]::Create()
  [void]$async.AddScript('param($b) $b.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke()').AddArgument($button)
  $op=$async.BeginInvoke()
  try{
   $confirm=Wait-For {Application-Window 'Перерегистрация клиентов'} 'membership consent'
   $yes=Element $confirm ([Windows.Automation.AutomationElement]::AutomationIdProperty) '6'
   if($yes){Click $yes}
   elseif(![DCLabNativeWindows]::ConfirmExpectedDialog($process.Id,'Перерегистрация клиентов')){throw 'Expected Yes control not found'}
   if(!$op.AsyncWaitHandle.WaitOne(15000)){throw 'UI command did not return after consent'}
   [void]$async.EndInvoke($op)
  }finally{$async.Dispose()}
  return $caption
 }
 function Complete-Survey($minimum){
  Wait-For {$s=Read-Data 'identity-survey.json';$s -and $s.Results.PSObject.Properties.Count -and @($s.Results.PSObject.Properties).Count -ge $minimum -and $s.ScopeMessage -eq 'Проход завершён'} 'completed client observations' 400|Out-Null
 }
 function Browse-Domain($window){
  $before=Read-Data 'identity-survey.json'
  Click (Wait-For {Button $window 'Проверить весь список AD'} 'whole directory')
  Wait-For {$s=Read-Data 'identity-survey.json';$s.Domain -and $s.Started -ne $before.Started} 'new directory pass' |Out-Null
  Complete-Survey $computers.Count
 }
 New-Item $data -ItemType Directory -Force |Out-Null
 $computers=@(Get-ADComputer -Filter * -Properties DNSHostName,OperatingSystem|ForEach-Object {
  @{Name=$_.Name;Host=$_.DNSHostName.ToLowerInvariant();OU=($_.DistinguishedName -split ',',2)[1];OS=$_.OperatingSystem;DirectoryId=$_.ObjectGUID.ToString();AdDisabled=$false}
 })
 $chosen='clone1.dc057.test'
 $observed=Get-Content "$lab\observations.json" -Raw|ConvertFrom-Json
 $pair=@($observed.PSObject.Properties).Count -eq 2
 $previous=@{}
 foreach($x in $observed.PSObject.Properties.Value){
  $hostName=$x.Name.ToLowerInvariant()
  if($hostName -ne $chosen){continue}
  $x|Add-Member -Force -NotePropertyName Host -NotePropertyValue $hostName
  $x.At=[DateTime]::UtcNow.AddHours(-2).ToString('o')
  $previous[$hostName]=$x
 }
 if($previous.Count -ne 1){throw 'A single historical client is required before discovery'}
 $source=$previous[$chosen].Server.TrimEnd('/').ToLowerInvariant()+'|'+$previous[$chosen].SusClientId.ToLowerInvariant()
 Save-Json 'computers.json' $computers
 Save-Json 'client-identities58.json' $previous
 Save-Json 'compromised-ids58.json' @($source)
 Save-Json 'wsus-settings.json' @{Host='dcwsus.dc057.test';Port=8530;Ssl=$false}
 Save-Json 'view-state.json' @{Host=$chosen;Tab=1}
 Save-Json 'poll-paused41.json' $true
 Save-Json 'auto-service31.json' $true
 $process=Start-Process (Join-Path $dir 'DomainConsole.exe') -WorkingDirectory $dir -ArgumentList '--software-rendering' -PassThru
 $main=Wait-For {Application-Window "DomainConsole" $true} 'packaged main window'
 $entry=Wait-For {Element $main ([Windows.Automation.AutomationElement]::AutomationIdProperty) 'HeaderIdentity58'} 'identity action'
 Click $entry
 $window=Wait-For {Application-Window 'Идентичность WSUS · CLONE1'} 'WSUS identity window'
 # A client with a different spelling of the WSUS URL first joins in the full AD pass.
 Complete-Survey 1
 $limited=Read-Data 'identity-survey.json'
 if($limited.Domain -or @($limited.Results.PSObject.Properties).Count -ne 1){throw 'The limited pass must start with the one historical client only'}
 Browse-Domain $window
 $discovered=Read-Data 'identity-survey.json'
 $onlineHosts=@($observed.PSObject.Properties | Where-Object Name -ne 'CLONE5' | ForEach-Object {$_.Value.Name.ToLowerInvariant()})
 # Repeat discovery once after a read timeout on an online guest, before any consent.
 $timedOut=@($onlineHosts | Where-Object {$discovered.Results.$_ -like 'Не удалось проверить · Превышено время операции*'})
 if($timedOut.Count -gt 0){
  Browse-Domain $window
  $discovered=Read-Data 'identity-survey.json'
 }
 if(@($discovered.Results.PSObject.Properties).Count -ne $computers.Count){throw 'The confirmed domain pass did not cover every AD computer'}
 Set-Content "$lab\read-only.done" 'checked'
 Wait-For {Test-Path "$lab\allow-consent.done"} 'read-only resource measurements' 120|Out-Null
 $expected=if($pair){2}else{5}
 $initial=if($pair){2}else{4}
 $firstCaption=Run-Repair $window 'Сбросить SusClientId' "$initial ПК$"
 Set-Content "$lab\first-consent.done" $initial
 if(!$pair){
  Wait-For {Test-Path "$lab\fifth-online.done"} 'new network observation' 1100|Out-Null
  Browse-Domain $window
  $extendedCaption=Run-Repair $window 'Подтвердить расширение группы' '1 ПК'
  Set-Content "$lab\expanded.done" '5'
 }
 Wait-For {Test-Path "$lab\server-reports.done"} 'fresh external WSUS records' 2200|Out-Null
 $confirmedCount={
  $attempts=Read-Data 'identity-repairs58.json'
  @($attempts.PSObject.Properties.Value|Where-Object Phase -eq 'Подтверждено').Count
 }
 foreach($verification in 1..2){
  if((& $confirmedCount) -eq $expected){break}
  $oldSurvey=(Read-Data 'identity-survey.json').Started
  Click (Wait-For {Button $window 'Повторить проверку результата'} 'read-only verification')
  Wait-For {
   $s=Read-Data 'identity-survey.json'
   $s.Started -ne $oldSurvey -and $s.VerifyRegistration -and $s.ScopeMessage -eq 'Проход завершён'
  } 'completed read-only registration verification' 180|Out-Null
 }
 if((& $confirmedCount) -ne $expected){
  $attempts=(Read-Data 'identity-repairs58.json'|ConvertTo-Json -Depth 6 -Compress)
  $survey=(Read-Data 'identity-survey.json'|ConvertTo-Json -Depth 6 -Compress)
  throw "The product did not confirm $expected registrations. Attempts: $attempts. Survey: $survey"
 }
 $evidence=@{FirstConsentButton=$firstCaption;ExtensionButton=$extendedCaption;InitialCachedClients=1;InitialSurvey=$limited;FirstDomainSurvey=$discovered;Version=$process.MainModule.FileVersionInfo.ProductVersion;Attempts=(Read-Data 'identity-repairs58.json');Survey=(Read-Data 'identity-survey.json')}
 if($pair){
  # Simulate reopening a data directory from an older version after real, independently verified WSUS reports arrived.
  Close-Console $window
  $attempts=Read-Data 'identity-repairs58.json'
  $saved=@($attempts.PSObject.Properties.Value|Where-Object Host -eq $chosen)
  if($saved.Count -ne 1 -or !$saved[0].NewId){throw 'The completed registration was not saved'}
  $registeredId=$saved[0].NewId
  $saved[0].Phase='Перерегистрация завершилась с ошибкой · 0x80240439'
  $saved[0].DeadlineUtc=[DateTimeOffset]::UtcNow.AddMinutes(-1).ToString('o')
  $saved[0].NewId=''
  $saved[0].ConfirmedReportUtc=''
  Save-Json 'identity-repairs58.json' $attempts
  $history=@(Read-History)
  $oldJobId=[string]$saved[0].JobId
  $oldJob=$history|Where-Object {$_.Id -eq $oldJobId}|Select-Object -First 1
  if(!$oldJob){
   $oldJob=[pscustomobject]@{Id=$oldJobId;Name='Перерегистрация клиента WSUS';OutputChannel='WSUS';Created=$saved[0].StartedUtc;Targets=@()}
   $history+=@($oldJob)
  }
  $oldTarget=$oldJob.Targets|Where-Object Host -eq $chosen|Select-Object -First 1
  if(!$oldTarget){
   $oldTarget=[pscustomobject]@{Name='CLONE1';Host=$chosen;Status='Failed'}
   $oldJob.Targets=@($oldJob.Targets)+@($oldTarget)
  }
  $oldTarget.Status='Failed'
  # The fresh server report may already be confirmed while the console has no saved executor status.
  $oldTarget|Add-Member -Force -NotePropertyName State -NotePropertyValue @{
   Status='Failed'; Step=1; Started=$saved[0].StartedUtc; Ended=$saved[0].StartedUtc
   Error='После сброса ID управляемый поиск не завершён: 0x80240439'
  }
  Save-Json 'history.json' $history
  $before=@(Read-History)
  $beforeTarget=($before|Where-Object {$_.Id -eq $oldJobId}|Select-Object -First 1).Targets|Where-Object Host -eq $chosen|Select-Object -First 1
  if($before.Count -ne $history.Count -or $beforeTarget.State.Status -ne 'Failed' -or $beforeTarget.State.Error -notmatch '0x80240439'){
   throw "The historical fixture did not survive writing history. Expected $($history.Count) jobs, found $($before.Count); state '$($beforeTarget.State.Status)'; error '$($beforeTarget.State.Error)'"
  }
  $oldSurvey=(Read-Data 'identity-survey.json').Started
  $process=Start-Process (Join-Path $dir 'DomainConsole.exe') -WorkingDirectory $dir -ArgumentList '--software-rendering' -PassThru
  $main=Wait-For {Application-Window 'DomainConsole' $true} 'reopened packaged console'
  $entry=Wait-For {Element $main ([Windows.Automation.AutomationElement]::AutomationIdProperty) 'HeaderIdentity58'} 'saved registration warning'
  Click $entry
  $window=Wait-For {Application-Window 'Идентичность WSUS · CLONE1'} 'reopened identity window'
  Wait-For {
   $s=Read-Data 'identity-survey.json'
   $r=Read-Data 'identity-repairs58.json'
   $result=@($r.PSObject.Properties.Value|Where-Object Host -eq $chosen)
   if($s.Started -ne $oldSurvey -and !$s.VerifyRegistration -and $s.ScopeMessage -eq 'Проход завершён' -and
      $result.Count -eq 1 -and $result[0].Phase -eq 'Подтверждено' -and $result[0].NewId -eq $registeredId){$true}
  } 'ordinary identity survey to clear the expired warning' 240|Out-Null
  Wait-For {
   $badge=Element $main ([Windows.Automation.AutomationElement]::AutomationIdProperty) 'HeaderIdentity58'
   !$badge -or $badge.Current.IsOffscreen
  } 'stale identity indicator to disappear' 30|Out-Null
  Close-Console $window
  $after=@(Read-History)
  $afterTarget=($after|Where-Object {$_.Id -eq $oldJobId}|Select-Object -First 1).Targets|Where-Object Host -eq $chosen|Select-Object -First 1
  $beforeIds=($before.Id|Sort-Object) -join ','
  $afterIds=($after.Id|Sort-Object) -join ','
  if($afterIds -ne $beforeIds){
   throw "Reconciliation changed history job IDs. Before '$beforeIds'; after '$afterIds'"
  }
  if($afterTarget.State.Status -ne 'Failed' -or $afterTarget.State.Error -ne $beforeTarget.State.Error){
   throw "Reconciliation changed historical job $oldJobId. State '$($afterTarget.State.Status)'; error '$($afterTarget.State.Error)'"
  }
  $evidence.LateRegistration=@{NewId=$registeredId;BadgeCleared=$true;HistoryPreserved=$true;HistoryCount=$after.Count}
 }
 [IO.File]::WriteAllText("$lab\gui-evidence.json",($evidence|ConvertTo-Json -Depth 10),$utf8)
 }catch{
 $message=($_|Out-String)
 if($process -and !$process.HasExited){
  $message+=" App windows: "+[DCLabNativeWindows]::Inventory($process.Id)
 }
 [IO.File]::WriteAllText("$lab\gui-error.txt",$message,$utf8);exit 1
}
finally{if($process -and !$process.HasExited){[void]$process.CloseMainWindow()}}
