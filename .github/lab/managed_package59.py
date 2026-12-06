"""Exercise the shipped agent with a locally signed, harmless update on private WSUS."""
import base64
import hashlib
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
import json
import os
from pathlib import Path
import shutil
import threading
import zipfile


def json_result(ps, node, script):
    return json.loads(ps(node, script))


def exercise(root, ps, system, evidence, save, interrupt=False):
    here = Path(__file__).parent
    bundle = os.environ.get("DC_WUA_BUNDLE_REBOOT") == "1"
    environment = "$env:DC_WUA_BUNDLE_REBOOT='1';\n" if bundle else ""
    evidence["package"] = {"commit": os.environ["APP_COMMIT"], "run": os.environ["APP_RUN"],
                           "artifact": os.environ["APP_ARTIFACT"], "sha256": os.environ["APP_SHA256"]}
    checks = evidence["checks"]
    save()
    print("Publish and approve a signed lab-only package using the private WSUS", flush=True)
    system("DCWSUS", "publish-managed-fixture", environment + (here / "managed_package_server59.ps1").read_text(encoding="utf-8-sig"), minutes=7)
    publication = json_result(ps, "DCWSUS", r"Get-Content -LiteralPath C:\DomainConsoleLab\published.json -Raw")
    checks["publication"] = publication
    save()
    certs = {"/wsus-publisher.cer": "fixture.cer", "/wsus-ca.cer": "fixture-ca.cer"}
    files = {}
    for endpoint, name in certs.items():
        certificate = root / name
        certificate.write_bytes(base64.b64decode(ps("DCWSUS", rf"[Convert]::ToBase64String([IO.File]::ReadAllBytes('C:\DomainConsoleLab\{name}'))")))
        files[endpoint] = certificate
    agent = root / "DomainConsole.Agent.exe"
    with zipfile.ZipFile(root / "package.zip") as archive, agent.open("wb") as destination, archive.open("Agent/DomainConsole.Agent.exe") as source:
        shutil.copyfileobj(source, destination)
    with agent.open("rb") as f:
        digest = hashlib.file_digest(f, "sha256").hexdigest()
    files["/DomainConsole.Agent.exe"] = agent

    class Files(BaseHTTPRequestHandler):
        def do_GET(self):
            if self.client_address[0] != "10.77.57.21" or self.path not in files:
                self.send_error(404)
                return
            source = files[self.path]
            self.send_response(200)
            self.send_header("Content-Length", str(source.stat().st_size))
            self.end_headers()
            with source.open("rb") as stream:
                shutil.copyfileobj(stream, self.wfile)

    with ThreadingHTTPServer(("10.77.57.1", 8765), Files) as server:
        threading.Thread(target=server.serve_forever, daemon=True).start()
        try:
            print("Download the approved package through the actual client WUA", flush=True)
            client = (here / "managed_package_client59.ps1").read_text(encoding="utf-8-sig")
            client = client.replace("@@AGENT_SHA@@", digest).replace("@@PACKAGE_ID@@", publication["Id"])
            try:
                system("CLONE1", "prepare-managed-download", environment + client, minutes=10)
            except Exception:
                diagnostic = ps("CLONE1", r"if(Test-Path 'C:\DomainConsoleLab\wua-trust.json'){Get-Content -LiteralPath 'C:\DomainConsoleLab\wua-trust.json' -Raw}")
                if diagnostic:
                    (root / "wua-trust.json").write_text(diagnostic, encoding="utf-8")
                raise
            checks["wua_before"] = json_result(ps, "CLONE1", r"Get-Content -LiteralPath C:\DomainConsoleLab\wua-before.json -Raw")
            save()
            if interrupt:
                from managed_reboot59 import run as verify_reboot
                verify_reboot(ps, system, checks, save, publication["Id"])
                return
            print("Run the shipped executor and verify installation, reboot evidence and the signed package's marker", flush=True)
            system("CLONE1", "install-managed-fixture", r"""
$base='C:\DomainConsoleLab'
$agent=Join-Path $base 'DomainConsole.Agent.exe'
$id=[guid]::NewGuid().ToString('D')
$folder=Join-Path (Join-Path $env:ProgramData 'DomainConsoleCSharp') $id
New-Item -Path $folder -ItemType Directory -Force|Out-Null
$job=@{Id=$id;OutputChannel='WSUS';UpdateSource54='WSUS';AutoReboot=$false;SearchTimeoutMinutes37=3
       Steps=@(@{Kind='Updates';Name='Install the fixture from the existing WUA cache'})}
[IO.File]::WriteAllText((Join-Path $folder 'job.json'),($job|ConvertTo-Json -Depth 6),[Text.UTF8Encoding]::new($false))
$installer=(New-Object -ComObject Microsoft.Update.Session).CreateUpdateInstaller()
$limit=[DateTime]::UtcNow.AddSeconds(35)
while($installer.IsBusy -and [DateTime]::UtcNow -lt $limit){Start-Sleep -Seconds 1}
if($installer.IsBusy){throw 'Windows Update installer did not become idle after preparing the cache'}
$stdout=Join-Path $base 'agent-install.stdout.txt'
$stderr=Join-Path $base 'agent-install.stderr.txt'
$agentProcess=Start-Process $agent -ArgumentList ('run "'+$folder+'"') -PassThru -NoNewWindow -RedirectStandardOutput $stdout -RedirectStandardError $stderr
if(!$agentProcess.WaitForExit(300000)){throw 'Candidate agent did not finish within five minutes'}
$status=Join-Path $folder 'status.json'
$details=Join-Path $folder 'step-1.updates.json'
if(!(Test-Path -LiteralPath $status) -or !(Test-Path -LiteralPath $details)){
    $diagnostic=@(foreach($file in $stderr,$status,(Join-Path $folder 'runner.log')){
        if(Test-Path -LiteralPath $file){(Get-Content -LiteralPath $file -Encoding UTF8 -Tail 8) -join ' '}
    }) -join ' | '
    throw "Candidate agent exited $($agentProcess.ExitCode) without installation evidence. $diagnostic"
}
Copy-Item -LiteralPath $status -Destination (Join-Path $base 'agent-status.json')
Copy-Item -LiteralPath $details -Destination (Join-Path $base 'agent-updates.json')
$updates=(New-Object -ComObject 'Microsoft.Update.Session').CreateUpdateSearcher()
$updates.ServerSelection=1
$updates.Online=$false
$installed=$updates.Search("IsInstalled=1 and UpdateID='@@PACKAGE_ID@@'")
$entries=$installed.Updates
$trace=[IO.File]::ReadAllText((Join-Path $folder 'runner.log'))
@{Count=$entries.Count;ResultCode=[int]$installed.ResultCode;ExitCode=$agentProcess.ExitCode
  DownloadStage=$trace.Contains('Начат этап: Скачивание · ');InstallStage=$trace.Contains('Начат этап: Установка · ')
  Marker=(Test-Path 'C:\DomainConsoleLab\fixture-installed.txt');AgentVersion=(Get-Item $agent).VersionInfo.ProductVersion
  ComponentMarker=(Test-Path 'C:\DomainConsoleLab\component-installed.txt')} |
    ConvertTo-Json -Compress | Set-Content -LiteralPath (Join-Path $base 'wua-after.json') -Encoding utf8
""".replace("@@PACKAGE_ID@@", publication["Id"]), minutes=7)
            checks["wua_after"] = json_result(ps, "CLONE1", r"Get-Content -LiteralPath C:\DomainConsoleLab\wua-after.json -Raw")
            checks["agent_state"] = json_result(ps, "CLONE1", r"Get-Content -LiteralPath C:\DomainConsoleLab\agent-status.json -Raw")
            checks["agent_updates"] = json_result(ps, "CLONE1", r"Get-Content -LiteralPath C:\DomainConsoleLab\agent-updates.json -Raw")
            save()
            before, after, state = checks["wua_before"], checks["wua_after"], checks["agent_state"]
            if (not before["Downloaded"] or before["Installed"] or (not bundle and after["Count"] != 1) or not after["Marker"]
                    or after["ExitCode"] or after["ResultCode"] != 2 or after["DownloadStage"] or not after["InstallStage"]
                    or state["Status"] not in ("Completed", "AwaitingReboot")
                    or state["InstalledCount38"] != 1
                    or len(state["UpdateIntents54"]) != 1
                    or any(i["Id"].lower() != publication["Id"].lower() or i["Revision"] != publication["Revision"]
                           or i["Phase54"] != "Install" for i in state["UpdateIntents54"])):
                raise RuntimeError("The shipped agent did not install exactly the already-downloaded revision")
            if bundle:
                declared = {value.lower() for value in publication["Components"]}
                detected = {value.lower() for value in before["Bundled"]}
                if len(declared) != 2 or detected != declared or not after["ComponentMarker"] or not state["RebootRequired"]:
                    raise RuntimeError("WUA did not confirm both signed bundle components and the expected reboot requirement")
                confirm_bundle_after_reboot(ps, system, publication, checks, save)
            print("PASS real WUA cache on private WSUS; one installed revision confirmed by OS and signed package", flush=True)
        finally:
            server.shutdown()


def confirm_bundle_after_reboot(ps, system, publication, checks, save):
    from managed_reboot59 import BOOT, wait_for_reboot

    node = "CLONE1"
    marker_times = r"""
$base='C:\DomainConsoleLab'
$markers=@(foreach($name in 'fixture-installed.txt','component-installed.txt'){
    (Get-Item -LiteralPath (Join-Path $base $name) -ErrorAction Stop).LastWriteTimeUtc.ToString('o')
})
"""
    boot_before = ps(node, BOOT)
    checks["bundle_boot_before"] = boot_before
    checks["bundle_markers_before"] = json_result(ps, node, marker_times + "ConvertTo-Json -InputObject $markers -Compress")
    save()
    ps(node, r"""
if($env:COMPUTERNAME -ne 'CLONE1' -or !(Test-Path 'C:\DomainConsoleLab\node.json') -or
    (Get-CimInstance Win32_ComputerSystem).PartOfDomain){throw 'Isolated guest required'}
shutdown.exe /r /t 3 /c 'Complete the isolated WSUS bundle installation'
if($LASTEXITCODE){throw 'Windows rejected the test reboot'}
""")
    checks["bundle_boot_after"] = wait_for_reboot(ps, node, boot_before)
    save()
    script = marker_times + r"""
$search=(New-Object -ComObject Microsoft.Update.Session).CreateUpdateSearcher()
$search.ServerSelection=1
$search.Online=$true
$reboot=New-Object -ComObject Microsoft.Update.SystemInfo
$required=$search.Search("IsInstalled=0 and IsHidden=0 and UpdateID='@@PACKAGE_ID@@'")
$search.Online=$false
$installed=$search.Search("IsInstalled=1 and UpdateID='@@PACKAGE_ID@@'")
$componentStates=@(foreach($componentId in @@COMPONENT_IDS@@){
    $componentRequired=$search.Search("IsInstalled=0 and IsHidden=0 and UpdateID='$componentId'")
    $componentInstalled=$search.Search("IsInstalled=1 and UpdateID='$componentId'")
    @{Id=$componentId;Required=$componentRequired.Updates.Count;Installed=$componentInstalled.Updates.Count}
})
$count=[Math]::Min(60,$search.GetTotalHistoryCount())
$seen=@(if($count -gt 0){
    foreach($item in $search.QueryHistory(0,$count)){
        if($item.UpdateIdentity.UpdateID -eq '@@PACKAGE_ID@@'){
            @{Id=$item.UpdateIdentity.UpdateID;Revision=$item.UpdateIdentity.RevisionNumber
              Operation=[int]$item.Operation;ResultCode=[int]$item.ResultCode;HResult=[int]$item.HResult}
        }
    }
})
@{ResultCode=[int]$required.ResultCode;StillRequired=$required.Updates.Count;InstalledSearchCount=$installed.Updates.Count
  History=$seen;Components=$componentStates;Markers=$markers;RebootRequired=[bool]$reboot.RebootRequired} |
    ConvertTo-Json -Depth 5 -Compress | Set-Content -LiteralPath (Join-Path $base 'bundle-after-reboot.json') -Encoding utf8
"""
    component_ids = "@(" + ",".join("'" + value + "'" for value in publication["Components"]) + ")"
    script = script.replace("@@PACKAGE_ID@@", publication["Id"]).replace("@@COMPONENT_IDS@@", component_ids)
    system(node, "observe-bundle-after-reboot", script, minutes=5)
    result = json_result(ps, node, r"Get-Content -Raw -LiteralPath C:\DomainConsoleLab\bundle-after-reboot.json")
    checks["bundle_after_reboot"] = result
    save()
    history = result["History"]
    # Bundles cannot declare their own applicability rules. The two child
    # markers prove the payloads, and WUA history identifies the completed
    # parent revision. Parent IsInstalled search results are kept as diagnostic
    # evidence but are not an authoring contract for a bundle.
    if (result["ResultCode"] != 2 or result["RebootRequired"] or
        result["Markers"] != checks["bundle_markers_before"] or len(history) != 1 or
        history[0]["Id"].lower() != publication["Id"].lower() or
        history[0]["Revision"] != publication["Revision"] or history[0]["Operation"] != 1 or
        history[0]["ResultCode"] != 2 or history[0]["HResult"] != 0):
        raise RuntimeError("Windows did not confirm the same signed bundle after its requested reboot")
