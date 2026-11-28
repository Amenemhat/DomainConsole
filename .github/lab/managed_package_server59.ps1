$ErrorActionPreference='Stop'
if($env:COMPUTERNAME -ne 'DCWSUS' -or !(Test-Path 'C:\DomainConsoleLab\node.json') -or (Get-CimInstance Win32_ComputerSystem).PartOfDomain){
    throw 'Expected the private workgroup WSUS fixture only'
}
$root='C:\DomainConsoleLab'
$src=Join-Path $root 'payload'
New-Item -ItemType Directory -Path $src | Out-Null
$exe=Join-Path $src 'LabUpdate.exe'
Add-Type -OutputAssembly $exe -OutputType ConsoleApplication -TypeDefinition @'
using System;
using System.IO;
public static class LabUpdate {
    static int Main(){
        if (!Environment.MachineName.Equals("CLONE1", StringComparison.OrdinalIgnoreCase) ||
            !File.Exists(@"C:\DomainConsoleLab\allow-fixture-install.txt")) return 2;
        File.WriteAllText(@"C:\DomainConsoleLab\fixture-installed.txt","Isolated WSUS fixture installed");
        return 0;
    }
}
'@
[void][Reflection.Assembly]::LoadWithPartialName('Microsoft.UpdateServices.Administration')
$wsus=[Microsoft.UpdateServices.Administration.AdminProxy]::GetUpdateServer('localhost',$false,8530)
$configuration=$wsus.GetConfiguration()
$secret=[guid]::NewGuid().ToString('N')+'!a9'
$pfx=Join-Path $root 'wsus-fixture-signing.pfx'
$cer=Join-Path $root 'fixture.cer'
$certificate=New-SelfSignedCertificate -Subject 'CN=DomainConsole disposable WSUS' -Type CodeSigningCert -CertStoreLocation Cert:\LocalMachine\My -KeyExportPolicy Exportable -NotAfter (Get-Date).AddDays(3)
try{
    Export-PfxCertificate -Cert $certificate -FilePath $pfx -Password (ConvertTo-SecureString $secret -AsPlainText -Force)|Out-Null
    Export-Certificate -Cert $certificate -FilePath $cer|Out-Null
    Import-Certificate -FilePath $cer -CertStoreLocation Cert:\LocalMachine\Root|Out-Null
    Import-Certificate -FilePath $cer -CertStoreLocation Cert:\LocalMachine\TrustedPublisher|Out-Null
    $configuration.SetSigningCertificate($pfx,$secret)
    $configuration.Save()
}finally{Remove-Item -LiteralPath $pfx -Force -ErrorAction SilentlyContinue}
$definition=New-Object Microsoft.UpdateServices.Administration.SoftwareDistributionPackage
$definition.PopulatePackageFromExe($exe)
$definition.Title='DomainConsole isolated WUA fixture'
$definition.Description='The installer writes one test evidence file on the private CLONE1 guest.'
$definition.IsInstallable="<bar:WindowsVersion Comparison='GreaterThanOrEqualTo' MajorVersion='10' MinorVersion='0' />"
$item=$definition.InstallableItems[0]
$item.IsInstalledApplicabilityRule="<bar:FileExists Path='C:\DomainConsoleLab\fixture-installed.txt' />"
$item.CommandLineExecutableName='LabUpdate.exe'
$item.RebootByDefault=$false
$item.DefaultResult=[Microsoft.UpdateServices.Administration.InstallationResult]::Failed
$item.ReturnCodes.Clear()
$ok=New-Object Microsoft.UpdateServices.Administration.ReturnCode
$ok.ReturnCodeValue=0
$ok.InstallationResult=[Microsoft.UpdateServices.Administration.InstallationResult]::Succeeded
$item.ReturnCodes.Add($ok)
$sdp=Join-Path $root 'fixture.sdp'
$definition.Save($sdp)
$publisher=$wsus.GetPublisher($sdp)
$publisher.PublishPackage($src,$null)
$patch=$wsus.GetUpdate([guid]$definition.PackageId)
if(!$patch){throw 'Published revision was not found by exact package identity'}
$group=$wsus.GetComputerTargetGroups()|Where-Object Name -eq 'All Computers'|Select-Object -First 1
if(!$group){throw 'The default group is absent on the private WSUS'}
$approval=$patch.Approve([Microsoft.UpdateServices.Administration.UpdateApprovalAction]::Install,$group)
@{Id=[string]$patch.Id.UpdateId;Revision=$patch.Id.RevisionNumber;Title=$patch.Title;Group=$group.Name;Action=[string]$approval.Action} |
    ConvertTo-Json -Compress | Set-Content -LiteralPath (Join-Path $root 'published.json') -Encoding UTF8
