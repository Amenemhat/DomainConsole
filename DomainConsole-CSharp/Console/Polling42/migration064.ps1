$confirmed064=$false
if(!$skip064 -and (!$task -or $task.State -eq 'Ready')){
 try{
  $root064=Split-Path $path
  $service064=New-Object -ComObject Schedule.Service
  $service064.Connect()
  $entry064=$service064.GetFolder('\').GetTask('DomainConsoleCSharp-Maintenance')
  $def064=$entry064.Definition
  if($entry064.Enabled -and $entry064.State -eq 3 -and $def064.Actions.Count -eq 1 -and
     (Test-DcSystem061 $def064.Principal.UserId) -and !(Test-Path -LiteralPath (Join-Path $root064 'agent-disabled063.flag'))){
   $action064=$def064.Actions.Item(1)
   $old064=[IO.Path]::GetFullPath([string]$action064.Path)
   $parent064=Split-Path $old064
   $id064=Split-Path $parent064 -Leaf
   if($id064 -match '^[a-f0-9]{64}$' -and (Split-Path $parent064) -eq (Join-Path $root064 'Agent') -and
      (Split-Path $old064 -Leaf) -eq 'DomainConsole.Agent.exe' -and
      $action064.Arguments -in @('run "$(Arg0)"',('cleanup "'+$root064+'"'))){
    if($id064 -eq '@@HASH@@' -and $action064.Arguments -eq 'run "$(Arg0)"' -and (Test-Path -LiteralPath $old064 -PathType Leaf)){
     $confirmed064=$true
    }else{Reply 'Upgrade064' '' 0;return}
   }
  }
 }catch{$confirmed064=$false}
}
