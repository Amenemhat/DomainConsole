$confirmed064=$false
$reason069='Регистрация не подтверждена'
$version069=''
$id069=''
if($mode -eq 'Shared'){
 try{
  $root064=Split-Path $path
  $service064=New-Object -ComObject Schedule.Service
  $service064.Connect()
  $entry064=$service064.GetFolder('\').GetTask('DomainConsoleCSharp-Maintenance')
  $def064=$entry064.Definition
  if($entry064.Enabled -and $entry064.State -in 3,4 -and $def064.Actions.Count -eq 1 -and
     (Test-DcSystem061 $def064.Principal.UserId) -and !(Test-Path -LiteralPath (Join-Path $root064 'agent-disabled063.flag'))){
   $action064=$def064.Actions.Item(1)
   $old064=[IO.Path]::GetFullPath([string]$action064.Path)
   $parent064=Split-Path $old064
   $id064=Split-Path $parent064 -Leaf
   if($id064 -match '^[a-f0-9]{64}$' -and (Split-Path $parent064) -eq (Join-Path $root064 'Agent') -and
      (Split-Path $old064 -Leaf) -eq 'DomainConsole.Agent.exe' -and
      $action064.Arguments -in @('run "$(Arg0)"',('cleanup "'+$root064+'"'))){
    foreach($part069 in @((Split-Path $parent064),$parent064,$old064)){
     if((Get-Item -LiteralPath $part069 -Force -ErrorAction Stop).Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Путь агента содержит ссылку'}
    }
    $version069=[string](Get-Item -LiteralPath $old064).VersionInfo.FileVersion
    $id069=$id064
    if($id064 -eq '@@HASH@@' -and $action064.Arguments -eq 'run "$(Arg0)"'){
     $confirmed064=$true
     $reason069='Текущая регистрация'
    }elseif(!$version069 -or ([version]$version069 -ge [version]'1.0.0.10' -and $id064 -ne '@@HASH@@')){
     $reason069='Автозамена запрещена по версии'
    }elseif($skip064 -or $entry064.State -ne 3 -or ($task -and $task.State -ne 'Ready')){
     $reason069='Обновление отложено'
    }else{Reply 'Upgrade064' '' 0;return}
   }
  }
 }catch{$confirmed064=$false;$reason069=$_.Exception.Message}
}
