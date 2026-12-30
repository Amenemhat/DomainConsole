param([Parameter(Mandatory)][string]$Template)
$ErrorActionPreference='Stop'
# One WSUS inventory, 90 absent names. Reuse the production per-target query
# with new per-batch scopes, just as on separate PowerShell invocations.
$script:metadataCalls=0
$script:requests=0
$script:targets=0
$script:catalog=@{}
$script:id=[guid]::NewGuid()
$script:info=[pscustomobject]@{UpdateId=$script:id;UpdateApprovalAction='Install';UpdateInstallationState='NotInstalled'}
$script:info|Add-Member ScriptMethod GetUpdate {
 $script:metadataCalls++
 [pscustomobject]@{Id=[pscustomobject]@{UpdateId=$script:id;RevisionNumber=200};State='Ready';PublicationState='Published';IsSuperseded=$false;HasStaleUpdateApprovals=$false;Title='KB2267602'}
}
$script:target=[pscustomobject]@{}
$script:target|Add-Member ScriptMethod GetUpdateInstallationInfoPerUpdate {
 $script:targets++
 if($script:targets -le 191){$script:info}
}
function Read-FixtureBatch611($count){
 . $Template
 $script:requests++
 foreach($key in $script:catalog.Keys){$known611[$key]=$true}
 for($index=0;$index -lt $count;$index++){
  $report=Read-RequiredUpdates31 $script:target
  if(!$report.RequiredComplete -or !$report.RequiredListComplete -or $report.RequiredError -or $report.RequiredListError){throw ($report|ConvertTo-Json -Depth 6)}
  if($script:targets -le 191){
   $row=$report.RequiredUpdates[0]
   if($row.Reference611 -and !$script:catalog.ContainsKey($row.Id)){throw 'Invalid catalog reference'}
   if($row.Shared611){$script:catalog[$row.Id]=$row}
   if($report.NeededCount -ne 1 -or $row.State -ne 'NotInstalled'){throw 'Target state was lost'}
  }elseif($report.NeededCount){throw 'Another group inherited the assignment'}
 }
}
$inventory=1..402
$found=@($inventory|Where-Object {$_ -le 312})
for($offset=0;$offset -lt $found.Count;$offset+=10){Read-FixtureBatch611 ([math]::Min(10,$found.Count-$offset))}
if($requests -ne 32 -or $targets -ne 312 -or $inventory.Count-$targets -ne 90 -or $metadataCalls -ne 1){throw "Unexpected load $requests / $targets / $metadataCalls"}
"WSUS fixture · 402 names, 90 missing, $targets reports, $requests batches, $metadataCalls metadata read for 191 affected targets."
