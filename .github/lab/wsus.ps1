$ErrorActionPreference='Stop'
$tool=Join-Path $env:ProgramFiles 'Update Services\Tools\WsusUtil.exe'
if (!$dcWsusRolePostInstall) {
 $result=Install-WindowsFeature UpdateServices,Web-Http-Logging -IncludeManagementTools
 if (!$result.Success){throw "WSUS feature installation failed: $($result.ExitCode)"}
 $needsRestart=$result.RestartNeeded -eq 'Yes' -or !(Test-Path -LiteralPath $tool -PathType Leaf)
 @{ExitCode=[string]$result.ExitCode;RestartNeeded=[string]$result.RestartNeeded;NeedsRestart=$needsRestart} |
  ConvertTo-Json -Compress | Set-Content -LiteralPath 'C:\DomainConsoleLab\wsus-feature.json' -Encoding UTF8
 if ($needsRestart){return}
}
if (!(Test-Path -LiteralPath $tool -PathType Leaf)){throw 'WsusUtil is still missing after restarting the disposable WSUS server'}
$store=Join-Path $env:SystemDrive 'WsusLabContent'
New-Item -ItemType Directory -Path $store -Force | Out-Null
& $tool postinstall "CONTENT_DIR=$store"
if ($LASTEXITCODE){throw "WSUS postinstall failed with $LASTEXITCODE"}
Import-Module WebAdministration
$pool='IIS:\AppPools\WsusPool'
Set-ItemProperty $pool recycling.periodicRestart.privateMemory -Value 0
$site='IIS:\Sites\WSUS Administration'
try {
 Set-ItemProperty $site logFile.enabled -Value $true
 Set-ItemProperty $site logFile.flushByEntryCountW3CLog -Value 1
} catch {
 Write-Warning ('Could not configure the lab IIS trace: '+$_.Exception.Message)
}
[void][Reflection.Assembly]::LoadWithPartialName('Microsoft.UpdateServices.Administration')
$server=[Microsoft.UpdateServices.Administration.AdminProxy]::GetUpdateServer('localhost',$false,8530)
$config=$server.GetConfiguration()
$config.TargetingMode=[Microsoft.UpdateServices.Administration.TargetingMode]::Client
$config.Save()
Write-Output "WSUS ready, version $($server.Version)"
