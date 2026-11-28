$ErrorActionPreference='Stop'
if($env:COMPUTERNAME -ne 'DCWSUS' -or !(Test-Path 'C:\DomainConsoleLab\node.json') -or (Get-CimInstance Win32_ComputerSystem).PartOfDomain){
    throw 'Expected the private workgroup WSUS fixture only'
}
$root='C:\DomainConsoleLab'
function Add-LabCertificate($certificatePath,$thumbprint,$store){
    & "$env:SystemRoot\System32\certutil.exe" -f -addstore $store $certificatePath | Out-Null
    if($LASTEXITCODE -ne 0 -or !(Test-Path "Cert:\LocalMachine\$store\$thumbprint")){
        throw "The private WSUS certificate was not added to LocalMachine\$store (exit $LASTEXITCODE)"
    }
}
Import-Module WebAdministration -ErrorAction Stop
$tls=New-SelfSignedCertificate -DnsName 'localhost' -Type SSLServerAuthentication -CertStoreLocation Cert:\LocalMachine\My -NotAfter (Get-Date).AddDays(3)
$tlsCertificatePath=Join-Path $root 'wsus-admin-tls.cer'
Export-Certificate -Cert $tls -FilePath $tlsCertificatePath | Out-Null
Add-LabCertificate $tlsCertificatePath $tls.Thumbprint 'Root'
$binding=Get-WebBinding -Name 'WSUS Administration' -Protocol https -Port 8531
if(!$binding){
    New-WebBinding -Name 'WSUS Administration' -Protocol https -Port 8531 -IPAddress '*' | Out-Null
    $binding=Get-WebBinding -Name 'WSUS Administration' -Protocol https -Port 8531
}
$binding.AddSslCertificate($tls.Thumbprint,'My')
$src=Join-Path $root 'payload'
New-Item -ItemType Directory -Path $src | Out-Null
$exe=Join-Path $src 'LabUpdate.exe'
Add-Type -OutputAssembly $exe -OutputType ConsoleApplication -TypeDefinition @'
using System;
using System.IO;
using System.Threading;
public static class LabUpdate {
    static int Main(){
        if (!Environment.MachineName.Equals("CLONE1", StringComparison.OrdinalIgnoreCase) ||
            !File.Exists(@"C:\DomainConsoleLab\allow-fixture-install.txt")) return 2;
        if (File.Exists(@"C:\DomainConsoleLab\hold-fixture-install.txt")) {
            File.AppendAllText(@"C:\DomainConsoleLab\install-attempts.txt", "Started\r\n");
            Thread.Sleep(180000);
            return 3;
        }
        File.WriteAllText(@"C:\DomainConsoleLab\fixture-installed.txt","Isolated WSUS fixture installed");
        return 0;
    }
}
'@
[void][Reflection.Assembly]::LoadWithPartialName('Microsoft.UpdateServices.Administration')
$wsus=[Microsoft.UpdateServices.Administration.AdminProxy]::GetUpdateServer('localhost',$true,8531)
$configuration=$wsus.GetConfiguration()
$secret=[guid]::NewGuid().ToString('N')+'!a9'
$pfx=Join-Path $root 'wsus-fixture-signing.pfx'
$cer=Join-Path $root 'fixture.cer'
$authorityPath=Join-Path $root 'fixture-ca.cer'
$constraints=[Security.Cryptography.X509Certificates.X509BasicConstraintsExtension]::new($true,$true,0,$true)
$authority=New-SelfSignedCertificate -Subject 'CN=DomainConsole disposable publishing CA' -Type Custom -Extension $constraints `
    -KeyUsage CertSign,CRLSign -CertStoreLocation Cert:\LocalMachine\My -NotBefore (Get-Date).AddDays(-1) -NotAfter (Get-Date).AddDays(4)
Export-Certificate -Cert $authority -FilePath $authorityPath|Out-Null
Add-LabCertificate $authorityPath $authority.Thumbprint 'Root'
$certificate=New-SelfSignedCertificate -Subject 'CN=DomainConsole disposable WSUS publisher' -Type CodeSigningCert -Signer $authority `
    -CertStoreLocation Cert:\LocalMachine\My -KeyExportPolicy Exportable -NotBefore (Get-Date).AddDays(-1) -NotAfter (Get-Date).AddDays(3)
try{
    Export-PfxCertificate -Cert $certificate -FilePath $pfx -Password (ConvertTo-SecureString $secret -AsPlainText -Force)|Out-Null
    $configuration.SetSigningCertificate($pfx,$secret)
    $configuration.Save()
    $configuration.GetSigningCertificate($cer)
    $configured=[Security.Cryptography.X509Certificates.X509Certificate2]::new($cer)
    if($configured.Thumbprint -ne $certificate.Thumbprint){throw 'WSUS registered a different signing certificate'}
    Add-LabCertificate $cer $configured.Thumbprint 'TrustedPublisher'
}finally{Remove-Item -LiteralPath $pfx -Force -ErrorAction SilentlyContinue}
$definition=New-Object Microsoft.UpdateServices.Administration.SoftwareDistributionPackage
$definition.PopulatePackageFromExe($exe)
$definition.Title='DomainConsole isolated WUA fixture'
$definition.Description='The installer writes one test evidence file on the private CLONE1 guest.'
$definition.IsInstallable="<bar:WindowsVersion Comparison='GreaterThanOrEqualTo' MajorVersion='10' MinorVersion='0' />"
$definition.IsInstalled="<bar:FileExists Path='C:\DomainConsoleLab\fixture-installed.txt' />"
$sdp=Join-Path $root 'fixture.sdp'
$definition.Save($sdp)
$publisher=$wsus.GetPublisher($sdp)
$publisher.PublishPackage($src,$null)
$revision=New-Object Microsoft.UpdateServices.Administration.UpdateRevisionId -ArgumentList ([guid]$definition.PackageId)
$patch=$wsus.GetUpdate($revision)
if(!$patch){throw 'Published revision was not found by exact package identity'}
$group=$wsus.GetComputerTargetGroups()|Where-Object Name -eq 'All Computers'|Select-Object -First 1
if(!$group){throw 'The default group is absent on the private WSUS'}
$approval=$patch.Approve([Microsoft.UpdateServices.Administration.UpdateApprovalAction]::Install,$group)
@{Id=[string]$patch.Id.UpdateId;Revision=$patch.Id.RevisionNumber;Title=$patch.Title;Group=$group.Name;Action=[string]$approval.Action
  SigningThumbprint=$certificate.Thumbprint;AuthorityThumbprint=$authority.Thumbprint} |
    ConvertTo-Json -Compress | Set-Content -LiteralPath (Join-Path $root 'published.json') -Encoding UTF8
