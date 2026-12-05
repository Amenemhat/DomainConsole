"""Interrupt a real WUA install on a disposable guest and test shipped-agent recovery."""
from datetime import datetime
import json
import time


BOOT = "(Get-CimInstance Win32_OperatingSystem).LastBootUpTime.ToUniversalTime().ToString('o')"


def wait_for_reboot(ps, node, boot_before):
    before = datetime.fromisoformat(boot_before.replace("Z", "+00:00"))
    limit = time.monotonic() + 6 * 60
    last_error = ""
    while time.monotonic() < limit:
        try:
            stamp = ps(node, BOOT)
            if datetime.fromisoformat(stamp.replace("Z", "+00:00")) > before:
                return stamp
        except Exception as error:
            last_error = str(error)[:250]
        time.sleep(9)
    raise TimeoutError("No new boot confirmed: " + last_error)


def run(ps, system, checks, save, package_id):
    node = "CLONE1"
    boot_before = ps(node, BOOT)
    checks["boot_before"] = boot_before
    save()
    print("Start one real WUA installation and wait for the signed installer to enter its hold", flush=True)
    system(node, "start-interrupted-install", r"""
$base='C:\DomainConsoleLab'
if($env:COMPUTERNAME -ne 'CLONE1' -or !(Test-Path "$base\node.json") -or (Get-CimInstance Win32_ComputerSystem).PartOfDomain){throw 'Isolated guest required'}
$id=[guid]::NewGuid().ToString('D')
$owner=[guid]::NewGuid().ToString('D')
$root=Join-Path $env:ProgramData 'DomainConsoleCSharp'
$folder=Join-Path $root $id
New-Item -Path $folder -ItemType Directory -Force|Out-Null
$job=@{Id=$id;OutputChannel='WSUS';UpdateSource54='WSUS';AutoReboot=$false;SearchTimeoutMinutes37=3
    ConsoleId37=$owner;ConsoleLabel37='Private regression fixture';PlanId37=$id
    Steps=@(@{Kind='Updates';Name='Verify interrupted real Windows Update installation'})}
$encoding=[Text.UTF8Encoding]::new($false)
[IO.File]::WriteAllText((Join-Path $folder 'job.json'),($job|ConvertTo-Json -Depth 6),$encoding)
Set-Content -LiteralPath (Join-Path $base 'hold-fixture-install.txt') -Value 'Private guest only'
$a=New-ScheduledTaskAction -Execute (Join-Path $base 'DomainConsole.Agent.exe') -Argument ('run "'+$folder+'"')
$s=New-ScheduledTaskSettingsSet -MultipleInstances IgnoreNew -ExecutionTimeLimit (New-TimeSpan -Minutes 5)
Register-ScheduledTask -TaskName ('DomainConsoleCSharp-'+$id) -Action $a -Settings $s -User SYSTEM -RunLevel Highest|Out-Null
Start-ScheduledTask -TaskName ('DomainConsoleCSharp-'+$id)
@{Id=$id;Owner=$owner;Folder=$folder}|ConvertTo-Json -Compress|Set-Content -LiteralPath (Join-Path $base 'pending-install.json') -Encoding utf8
""", minutes=2)
    operation = json.loads(ps(node, r"Get-Content C:\DomainConsoleLab\pending-install.json -Raw"))
    folder = operation["Folder"]
    def observe(script):
        return ps(node, script.replace("@@FOLDER@@", folder))

    limit = time.monotonic() + 120
    while time.monotonic() < limit:
        output = observe(r"""
$f='@@FOLDER@@';$record=Join-Path $f 'status.json'
if((Test-Path 'C:\DomainConsoleLab\install-attempts.txt') -and (Test-Path $record)){
    $state=Get-Content -LiteralPath $record -Raw -Encoding UTF8|ConvertFrom-Json
    if($state.Status -eq 'Running' -and ($state.Stage -like 'Установка · *') -and @(Get-Process LabUpdate -ErrorAction SilentlyContinue).Count -eq 1){
        $state|ConvertTo-Json -Depth 9 -Compress
    }
}
""")
        if output:
            checks["interrupted_install"] = json.loads(output)
            save()
            break
        time.sleep(5)
    else:
        raise TimeoutError("The exact packaged agent never reached a live installation")

    print("Reboot the isolated guest during the active installation", flush=True)
    ps(node, r"""
if($env:COMPUTERNAME -ne 'CLONE1' -or !(Test-Path 'C:\DomainConsoleLab\node.json') -or (Get-CimInstance Win32_ComputerSystem).PartOfDomain){throw 'Isolated guest required'}
shutdown.exe /r /f /t 3 /c 'DomainConsole isolated WUA interruption'
if($LASTEXITCODE){throw 'Windows rejected the test reboot'}
""")
    checks["boot_after"] = wait_for_reboot(ps, node, boot_before)
    save()

    print("Confirm unknown outcome and refuse automatic replay through normal agent admission", flush=True)
    system(node, "verify-interrupted-install", r"""
$base='C:\DomainConsoleLab'
$agent=Join-Path $base 'DomainConsole.Agent.exe'
$operation=Get-Content -LiteralPath (Join-Path $base 'pending-install.json') -Raw -Encoding UTF8|ConvertFrom-Json
$stateFile=Join-Path $operation.Folder 'status.json'
$read={Get-Content -LiteralPath $stateFile -Raw -Encoding UTF8|ConvertFrom-Json}
$initial=& $read
if($initial.Status -ne 'Running' -or $initial.Ended){throw 'The fixture unexpectedly obtained a terminal result before the reboot'}
$gate=(New-Object -ComObject Microsoft.Update.Installer)
$deadline=[DateTime]::UtcNow.AddMinutes(5)
do{
    if(!($gate.IsBusy) -and !(@(Get-Process LabUpdate -ErrorAction SilentlyContinue).Count) -and
        [DateTimeOffset]::UtcNow-([DateTimeOffset]$initial.Updated) -ge [TimeSpan]::FromMinutes(2)){break}
    Start-Sleep -Seconds 8
}while([DateTime]::UtcNow -lt $deadline)
$childId=[guid]::NewGuid().ToString('D')
$child=Join-Path (Split-Path $operation.Folder -Parent) $childId
New-Item -ItemType Directory -Path $child|Out-Null
$job=@{Id=$childId;ConsoleId37=$operation.Owner;ConsoleLabel37='Private regression fixture';PlanId37=$operation.Id
    AutomaticChild31=$true;OutputChannel='WSUS';Steps=@(@{Kind='Updates';Name='Test admission only'})}
[IO.File]::WriteAllText((Join-Path $child 'job.json'),($job|ConvertTo-Json -Depth 6),[Text.UTF8Encoding]::new($false))
$admissionProcess=Start-Process $agent -ArgumentList ('reserve38 "'+$child+'"') -NoNewWindow -PassThru
if(!$admissionProcess.WaitForExit(20000)){throw 'Normal admission did not finish'}
$admission=Get-Content -LiteralPath (Join-Path $child 'admission38.json') -Raw -Encoding UTF8|ConvertFrom-Json
$state=& $read
$backup=Get-Content -LiteralPath ($stateFile+'.interrupted46.bak') -Raw -Encoding UTF8|ConvertFrom-Json
$search=(New-Object -ComObject Microsoft.Update.Session).CreateUpdateSearcher()
$search.ServerSelection=1
$search.Online=$false
$installed=$search.Search("IsInstalled=1 and UpdateID='@@PACKAGE_ID@@'")
@{State=$state.Status;Message=$state.Error;BackupState=$backup.Status;BackupPid=$backup.ExecutorPid37;Admission=$admission.Allowed
    ChildStarted=(Test-Path (Join-Path $child 'status.json'));Marker=(Test-Path (Join-Path $base 'fixture-installed.txt'))
    Attempts=@(Get-Content -LiteralPath (Join-Path $base 'install-attempts.txt')).Count
    WuaResult=[int]$installed.ResultCode;WuaInstalled=$installed.Updates.Count
    Active=@(Get-ScheduledTask -TaskName ('DomainConsoleCSharp-'+$operation.Id)|Where-Object State -in 'Running','Queued').Count
    Agents=@(Get-Process DomainConsole.Agent,LabUpdate -ErrorAction SilentlyContinue).Count}|
    ConvertTo-Json -Compress | Set-Content -LiteralPath (Join-Path $base 'reboot-evidence.json') -Encoding utf8
""".replace("@@PACKAGE_ID@@", package_id), minutes=8)
    result = json.loads(ps(node, r"Get-Content C:\DomainConsoleLab\reboot-evidence.json -Raw"))
    checks["post_reboot"] = result
    save()
    if (result["State"] != "InterventionRequired" or "новой загрузки Windows" not in result["Message"]
            or result["BackupState"] != "Running" or result["BackupPid"] != checks["interrupted_install"]["ExecutorPid37"]
            or result["Admission"] is not False or result["ChildStarted"] or result["Marker"]
            or result["Attempts"] != 1 or result["WuaResult"] != 2 or result["WuaInstalled"]
            or result["Active"] or result["Agents"]):
        raise RuntimeError("The post-reboot result or protection against automatic replay was not confirmed")
    print("PASS real client reboot during WUA install; original state preserved and automatic replay refused", flush=True)
