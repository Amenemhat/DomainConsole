$ErrorActionPreference='Stop'
if($env:COMPUTERNAME -ne 'CLONE1' -or !(Test-Path 'C:\DomainConsoleLab\node.json') -or (Get-CimInstance Win32_ComputerSystem).PartOfDomain){
    throw 'Expected the private workgroup client only'
}
$root='C:\DomainConsoleLab'
$web=New-Object Net.WebClient
$web.Proxy=$null
$web.DownloadFile('http://10.77.57.1:8765/DomainConsole.Agent.exe',(Join-Path $root 'DomainConsole.Agent.exe'))
$web.DownloadFile('http://10.77.57.1:8765/wsus-publisher.cer',(Join-Path $root 'fixture.cer'))
$web.DownloadFile('http://10.77.57.1:8765/wsus-ca.cer',(Join-Path $root 'fixture-ca.cer'))
if((Get-FileHash -LiteralPath (Join-Path $root 'DomainConsole.Agent.exe') -Algorithm SHA256).Hash -ne '@@AGENT_SHA@@'){throw 'Agent bytes differ from the candidate ZIP'}
$trust=@{Root='fixture-ca.cer';TrustedPublisher='fixture.cer'}
foreach($store in $trust.Keys){
    $certificatePath=Join-Path $root $trust[$store]
    $certificate=[Security.Cryptography.X509Certificates.X509Certificate2]::new($certificatePath)
    & "$env:SystemRoot\System32\certutil.exe" -f -addstore $store $certificatePath | Out-Null
    if($LASTEXITCODE -ne 0 -or !(Test-Path "Cert:\LocalMachine\$store\$($certificate.Thumbprint)")){
        throw "The private WSUS certificate was not added to LocalMachine\$store (exit $LASTEXITCODE)"
    }
}
$signer=[Security.Cryptography.X509Certificates.X509Certificate2]::new((Join-Path $root 'fixture.cer'))
$chain=[Security.Cryptography.X509Certificates.X509Chain]::new($true)
$chain.ChainPolicy.RevocationMode='NoCheck'
if(!$chain.Build($signer)){throw ('Fixture signer trust failed: '+($chain.ChainStatus.Status -join ', '))}
$policy='HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate'
New-Item -Path $policy -Force|Out-Null
New-Item -Path (Join-Path $policy 'AU') -Force|Out-Null
New-ItemProperty -LiteralPath $policy -Name WUServer -Value 'http://10.77.57.10:8530' -PropertyType String -Force|Out-Null
New-ItemProperty -LiteralPath $policy -Name WUStatusServer -Value 'http://10.77.57.10:8530' -PropertyType String -Force|Out-Null
New-ItemProperty -LiteralPath $policy -Name AcceptTrustedPublisherCerts -Value 1 -PropertyType DWord -Force|Out-Null
if((Get-ItemProperty -LiteralPath $policy -Name AcceptTrustedPublisherCerts).AcceptTrustedPublisherCerts -ne 1){
    throw 'The private client policy for updates signed by its trusted publisher was not applied'
}
New-ItemProperty -LiteralPath (Join-Path $policy 'AU') -Name UseWUServer -Value 1 -PropertyType DWord -Force|Out-Null
New-ItemProperty -LiteralPath (Join-Path $policy 'AU') -Name NoAutoUpdate -Value 1 -PropertyType DWord -Force|Out-Null
Set-Content -LiteralPath (Join-Path $root 'allow-fixture-install.txt') -Value 'Private lab only'
if($env:DC_WUA_BUNDLE_REBOOT -eq '1'){
    Set-Content -LiteralPath (Join-Path $root 'require-fixture-reboot.txt') -Value 'Private lab only'
}
if((Get-Service wuauserv).Status -eq 'Running'){Restart-Service wuauserv}else{Start-Service wuauserv}
$session=New-Object -ComObject 'Microsoft.Update.Session'
$session.ClientApplicationID='DomainConsole signed package fixture'
$search=$session.CreateUpdateSearcher()
$search.ServerSelection=1
$search.Online=$true
$criteria="IsInstalled=0 and UpdateID='@@PACKAGE_ID@@'"
$result=$search.Search($criteria)
if($result.ResultCode -ne 2 -or $result.Updates.Count -ne 1){throw "WUA did not find the approved fixture package: $($result.ResultCode) / $($result.Updates.Count)"}
$packet=$result.Updates.Item(0)
if(!$packet.EulaAccepted){$packet.AcceptEula()}
$selected=New-Object -ComObject 'Microsoft.Update.UpdateColl'
[void]$selected.Add($packet)
$download=$session.CreateUpdateDownloader()
$download.Updates=$selected
& wevtutil.exe sl Microsoft-Windows-CAPI2/Operational /e:true
$attemptAt=Get-Date
$receipt=$download.Download()
if($receipt.ResultCode -ne 2){
    $events=Get-WinEvent -FilterHashtable @{LogName='Microsoft-Windows-CAPI2/Operational';StartTime=$attemptAt;Id=11,30} -MaxEvents 24 -ErrorAction SilentlyContinue
    @($events|ForEach-Object {$_.ToXml()}) | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $root 'wua-trust.json') -Encoding utf8
    throw ('WUA download failed · HRESULT 0x{0:X8}' -f ([int]$receipt.GetUpdateResult(0).HResult))
}
$search.Online=$false
$cached=$search.Search($criteria).Updates.Item(0)
$bundled=@(for($i=0;$i -lt $cached.BundledUpdates.Count;$i++){[string]$cached.BundledUpdates.Item($i).Identity.UpdateID})
@{Id=$cached.Identity.UpdateID;Revision=$cached.Identity.RevisionNumber;Downloaded=[bool]$cached.IsDownloaded
  Installed=[bool]$cached.IsInstalled;Bytes=[string]$cached.MaxDownloadSize;Bundled=$bundled} |
   ConvertTo-Json -Compress | Set-Content -LiteralPath (Join-Path $root 'wua-before.json') -Encoding UTF8
