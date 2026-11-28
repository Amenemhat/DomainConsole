. (Join-Path $PSScriptRoot 'window-discovery.ps1')

function Invoke-PackagedContinuation($Package, $Policy, [guid]$Id, [long]$Received, [string]$ExpectedState) {
    Add-Type -AssemblyName UIAutomationClient,UIAutomationTypes
    $ae=[Windows.Automation.AutomationElement]
    $desc=[Windows.Automation.TreeScope]::Descendants
    $process=$null
    $policyKey='HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate'
    $updates=@(
        @{Path=$policyKey;Name='WUServer';Type='String';Value=$Policy},
        @{Path=$policyKey;Name='WUStatusServer';Type='String';Value=$Policy},
        @{Path="$policyKey\AU";Name='UseWUServer';Type='DWord';Value=1}
    )
    $originals=@()
    function Save-Json($Name,$Value){
        [IO.File]::WriteAllText((Join-Path $data $Name),(ConvertTo-Json -InputObject $Value -Depth 10),[Text.UTF8Encoding]::new($false))
    }
    function Find-Control($Parent,$Property,$Value){
        $Parent.FindFirst($desc,[Windows.Automation.PropertyCondition]::new($Property,$Value))
    }
    function Wait-Control($Read,[string]$Stage,[int]$Seconds){
        $end=[DateTime]::UtcNow.AddSeconds($Seconds)
        do {
            if($process.HasExited){throw "Console exited while waiting for $Stage"}
            try {$found=& $Read} catch [Windows.Automation.ElementNotAvailableException] {$found=$null}
            if($found){return $found}
            Start-Sleep -Milliseconds 400
        }while([DateTime]::UtcNow -lt $end)
        throw "Console did not show $Stage"
    }
    try {
        foreach($item in $updates){
            if(!(Test-Path -LiteralPath $item.Path)){New-Item -Path $item.Path -Force | Out-Null}
            $existing=Get-ItemProperty -LiteralPath $item.Path
            $property=$existing.PSObject.Properties[$item.Name]
            $originals+=@{Path=$item.Path;Name=$item.Name;Property=$property}
            New-ItemProperty -LiteralPath $item.Path -Name $item.Name -PropertyType $item.Type -Value $item.Value -Force | Out-Null
        }
        $data=Join-Path $Package 'Data'
        New-Item -Path $data -ItemType Directory -Force | Out-Null
        $computer=$env:COMPUTERNAME.ToLowerInvariant()
        $stamp=[DateTimeOffset]::UtcNow.ToString('o')
        $wsus=[uri]$Policy
        Save-Json 'computers.json' @(@{Host=$computer;Name=$computer;OS='Disposable Windows'})
        Save-Json 'view-state.json' @{Host=$computer;Tab=2}
        Save-Json 'background-expanded32.json' $true
        Save-Json 'link-automatic31.json' $false
        Save-Json 'auto-service31.json' $false
        Save-Json 'overview-settings.json' @{Automatic=$false;Hours=24}
        Save-Json 'wsus-settings.json' @{Host=$wsus.Host;Port=$wsus.Port;Ssl=$false}
        $reports=@{}
        $reports[$computer]=@{Server=$wsus.Authority;Found=$true;ReceivedUtc=$stamp
            Report=@{FullDomainName=$computer;LastReportedUtc=[DateTimeOffset]::UtcNow.AddDays(-3).ToString('o');LastSyncResult='Succeeded'}}
        Save-Json 'wsus-report-cache.json' $reports
        $process=Start-Process (Join-Path $Package 'DomainConsole.exe') -WorkingDirectory $Package -ArgumentList '--software-rendering' -PassThru
        $main=Wait-Control {Application-Window 'DomainConsole ·' $true} 'the WPF window' 100
        $wsusView=Wait-Control {Find-Control $main $ae::AutomationIdProperty 'WsusNavigation33'} 'the WSUS view selector' 30
        $select=$wsusView.GetCurrentPattern([Windows.Automation.SelectionItemPattern]::Pattern)
        if(!$select.Current.IsSelected){
            Add-Type -AssemblyName System.Windows.Forms
            $wsusView.SetFocus()
            [Windows.Forms.SendKeys]::SendWait(' ')
        }
        $collectorResult=Join-Path $env:ProgramData 'DomainConsoleCSharp\Snapshot41\result.json'
        wevtutil.exe sl Microsoft-Windows-TaskScheduler/Operational /e:true
        if($LASTEXITCODE){throw 'Could not enable task execution auditing on the disposable runner'}
        $snapshot=Wait-Control {
            if(Test-Path -LiteralPath $collectorResult){
                $snapshot=[IO.File]::ReadAllText($collectorResult)|ConvertFrom-Json
                $downloads=@($snapshot.Activity.Downloads)
                if($snapshot.Healthy -and $downloads.Count -eq 1 -and $downloads[0].Id -eq $Id -and
                    $downloads[0].State -eq $ExpectedState -and $downloads[0].Received -eq $Received){$snapshot}
            }
        } 'the collector result for the exact BITS job' 95
        $staleAt=([DateTimeOffset]$snapshot.Activity.CollectedUtc).AddSeconds(94)
        $null=Wait-Control {if([DateTimeOffset]::UtcNow -ge $staleAt){$true}} 'the original snapshot to expire' 110
        $attemptAt=[DateTime]::Now
        if(!$select.Current.IsSelected){throw 'WSUS is not the selected view'}
        Add-Type -AssemblyName System.Windows.Forms
        $continue=Find-Control $main $ae::AutomationIdProperty 'ContinueBits187'
        $focusPath=@()
        if($continue -and !$continue.Current.IsOffscreen -and $continue.Current.IsEnabled){
            $continue.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke()
        }else{
            # The tab peer can omit its contents during enumeration, while focused controls still expose their peers.
            $wsusView.SetFocus()
            $found=$false
            for($index=0;$index -lt 110;$index++){
                $focused=$ae::FocusedElement
                if($focused -and $focused.Current.ProcessId -eq $process.Id){
                    $focusPath+=($focused.Current.AutomationId+'|'+$focused.Current.Name)
                    if($focused.Current.IsEnabled -and ($focused.Current.AutomationId -eq 'ContinueBits187' -or
                        $focused.Current.Name -like 'Продолжить скачивание*')){
                        [Windows.Forms.SendKeys]::SendWait(' ')
                        $found=$true
                        break
                    }
                }
                [Windows.Forms.SendKeys]::SendWait('{TAB}')
                Start-Sleep -Milliseconds 60
            }
            if(!$found){throw 'The focus cycle did not reach the continuation button'}
        }
        $dialog=Wait-Control {
            $errorBox=Application-Window 'Domain Console'
            if($errorBox){
                $errorText=Find-Control $errorBox $ae::AutomationIdProperty '65535'
                if($errorText){throw $errorText.Current.Name}
            }
            Application-Window ("Продолжить скачивание · "+$computer)
        } 'the selection dialog' 45
        $combo=$dialog.FindFirst($desc,[Windows.Automation.PropertyCondition]::new($ae::ControlTypeProperty,[Windows.Automation.ControlType]::ComboBox))
        $selection=$combo.GetCurrentPattern([Windows.Automation.SelectionPattern]::Pattern).Current.GetSelection()
        if($selection.Count -ne 1){throw 'Expected one selected download for the single GUID in the collector result'}
        $confirm=Find-Control $dialog $ae::NameProperty 'Продолжить'
        $confirm.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke()
        $message=Wait-Control {
            foreach($file in Get-ChildItem (Join-Path $data 'Events') -Recurse -Filter '*.jsonl' -File -ErrorAction SilentlyContinue){
                foreach($line in [IO.File]::ReadAllLines($file.FullName)){
                    $event=$line|ConvertFrom-Json
                    if($event.Operation36 -eq "bits-resume|$Id" -and $event.Text -eq 'Продолжение скачивания BITS'){
                        if($event.Details -match 'Передача продолжилась .+ новых байт' -or
                            ($ExpectedState -eq 'Queued' -and $event.Details -match '^Запрос принят')){return [string]$event.Details}
                        if($event.Details -match 'Продолжение не запущено|Исход запроса не подтверждён|BITS не подтвердил|Пропущено'){throw $event.Details}
                    }
                }
            }
        } 'the result in the client journal' 85
        $starts=@(Get-WinEvent -FilterHashtable @{LogName='Microsoft-Windows-TaskScheduler/Operational';Id=100;StartTime=$attemptAt} |
            Where-Object {(([xml]$_.ToXml()).Event.EventData.Data | Where-Object Name -eq TaskName).'#text' -eq '\DomainConsoleCSharp-BitsControl187'})
        if($starts.Count -ne 2){throw "Expected one read and one resume on the same SYSTEM task; found $($starts.Count) starts"}
        return @{Message=$message;Action='Packaged WPF';DialogSelections=$selection.Count;OriginalGuid=$Id;OriginalBytes=$Received
            SystemTaskStarts=$starts.Count;ExpiredSnapshot=$snapshot.Activity.CollectedUtc;OriginalModification=$snapshot.Activity.Downloads[0].ModifiedUtc}
    }catch{
        $failure=@{PackageSha256=$env:APP_SHA256;Failure=$_.Exception.Message;Guid=$Id;OriginalBytes=$Received;FocusPath=$focusPath}
        $collector=Join-Path $env:ProgramData 'DomainConsoleCSharp\Snapshot41'
        foreach($name in 'state.json','Activity.json','Activity.error','error.txt','run.json'){
            $file=Join-Path $collector $name
            if(Test-Path -LiteralPath $file){
                $content=[IO.File]::ReadAllText($file)
                $failure[$name]=$content.Substring(0,[Math]::Min(8192,$content.Length))
            }
        }
        if($process -and !$process.HasExited){$failure.WindowInventory=[DCLabNativeWindows]::Inventory($process.Id)}
        if($main){
            $controls=@{}
            foreach($name in 'WsusNavigation33','CurrentStage','BackgroundGroup','BackgroundSummary','BackgroundDetails','ContinueBits187'){
                $element=Find-Control $main $ae::AutomationIdProperty $name
                if($element){$controls[$name]=@{Title=$element.Current.Name;Enabled=$element.Current.IsEnabled;Offscreen=$element.Current.IsOffscreen}}
            }
            $failure.Controls=$controls
            $condition=[Windows.Automation.Condition]::TrueCondition
            $failure.AutomationTree=@($main.FindAll($desc,$condition)|Select-Object -First 200|ForEach-Object {
                [string]$_.Current.AutomationId+'|'+[string]$_.Current.ControlType.ProgrammaticName+'|'+[string]$_.Current.Name
            })
            try{
                Add-Type -AssemblyName System.Drawing
                $bounds=$main.Current.BoundingRectangle
                if($bounds.Width -gt 0 -and $bounds.Height -gt 0 -and $bounds.Width -le 4096 -and $bounds.Height -le 2160){
                    $image=[Drawing.Bitmap]::new([int]$bounds.Width,[int]$bounds.Height)
                    $graphics=[Drawing.Graphics]::FromImage($image)
                    $hdc=$graphics.GetHdc()
                    try {$captured=[DCLabNativeWindows]::PrintWindow([IntPtr]$main.Current.NativeWindowHandle,$hdc,2)}
                    finally {$graphics.ReleaseHdc($hdc);$graphics.Dispose()}
                    if($captured){$image.Save((Join-Path $root 'window.png'),[Drawing.Imaging.ImageFormat]::Png)}
                    $image.Dispose()
                }
            }catch{$failure.ScreenshotError=$_.Exception.Message}
        }
        $failure | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath (Join-Path $root 'evidence.json') -Encoding UTF8
        throw
    }finally{
        if($process -and !$process.HasExited){
            [void]$process.CloseMainWindow()
            if(!$process.WaitForExit(10000)){Stop-Process -Id $process.Id}
        }
        foreach($item in $originals){
            if($null -eq $item.Property){Remove-ItemProperty -LiteralPath $item.Path -Name $item.Name -ErrorAction SilentlyContinue}
            else{Set-ItemProperty -LiteralPath $item.Path -Name $item.Name -Value $item.Property.Value}
        }
    }
}
