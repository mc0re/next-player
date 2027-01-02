# Shared by the Manage environments live run parts (dot-source with -Out -Owner).
param([string]$Out = 'C:\Temp\next-player\manage-environments\round1', [string]$Owner = 'wendy')
. 'C:\Dev\next-player\.claude\skills\window-check\window-lib.ps1' -Out $Out -Owner $Owner
$ErrorActionPreference = 'Stop'


function New-HeadPlaylistCopy([string]$Name) {
    # The example playlist as committed in HEAD beside a junction to its sound files
    $work = Join-Path $script:Out 'work'
    New-Item -ItemType Directory -Force (Join-Path $work 'Playlists') | Out-Null
    $src = Join-Path $work 'Source files'
    if (-not (Test-Path $src)) { New-Item -ItemType Junction -Path $src -Target 'C:\Dev\next-player\Examples\Source files' | Out-Null }
    $tpl = Join-Path $work "Playlists\$Name.tpl"
    $bytes = & cmd /c "git -C C:\Dev\next-player show `"HEAD:Examples/Playlists/All features example.tpl`" > `"$tpl`""
    if (-not (Test-Path $tpl) -or (Get-Item $tpl).Length -lt 1000) { throw "No playlist copy at $tpl" }
    $tpl
}


function Get-ManageWindow { Get-UiWindow (Find-WindowHwnd 'Manage environments') }


function Get-EnvRows {
    # The DataGrid rows: name (the item's ToString), selected
    $w = Get-ManageWindow
    $cond = New-Object System.Windows.Automation.PropertyCondition($script:Ae::ControlTypeProperty, [System.Windows.Automation.ControlType]::DataItem)
    @($w.FindAll($script:Scope::Descendants, $cond)) | ForEach-Object {
        $sel = $_.GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Current.IsSelected
        [pscustomobject]@{ Name = $_.Current.Name; Selected = $sel; Element = $_ }
    }
}


function Get-MoveButtons {
    $w = Get-ManageWindow
    foreach ($tip in 'Move selected environment up', 'Move selected environment down') {
        $cond = New-Object System.Windows.Automation.PropertyCondition($script:Ae::HelpTextProperty, $tip)
        $b = $w.FindFirst($script:Scope::Descendants, $cond)
        [pscustomobject]@{ Tip = $tip; Found = [bool]$b; Enabled = if ($b) { $b.Current.IsEnabled } else { $null }; Element = $b }
    }
}


function Write-State([string]$Step) {
    $rows = @(Get-EnvRows)
    $btn = @(Get-MoveButtons)
    Log "[$Step] rows: $(($rows | ForEach-Object { if ($_.Selected) { '*' + $_.Name } else { $_.Name } }) -join ' | ')"
    Log "[$Step] up enabled=$($btn[0].Enabled), down enabled=$($btn[1].Enabled)"
}


function Select-EnvRow([string]$Like) {
    $r = @(Get-EnvRows | Where-Object { $_.Name -like $Like })[0]
    if (-not $r) { throw "No row like '$Like'." }
    $r.Element.GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Select()
    Start-Sleep -Milliseconds 600
}


function Invoke-Move([string]$Dir) {
    $b = @(Get-MoveButtons | Where-Object { $_.Tip -eq "Move selected environment $Dir" })[0]
    if (-not $b.Enabled) { throw "'Move selected environment $Dir' is disabled." }
    $b.Element.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
    Start-Sleep -Milliseconds 900
}


function Save-ManageShot([string]$Name) {
    # PrintWindow of the dialog; on a locked desktop nudge its height first (in a job: a stuck call must not hang us)
    $h = Find-WindowHwnd 'Manage environments'
    if (Test-Locked) {
        $job = Start-Job -ArgumentList ([int64]$h) -ScriptBlock {
            param($hw)
            Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
            $e = [System.Windows.Automation.AutomationElement]::FromHandle([IntPtr]$hw)
            $tp = $e.GetCurrentPattern([System.Windows.Automation.TransformPattern]::Pattern)
            $r = $e.Current.BoundingRectangle
            $tp.Resize($r.Width, $r.Height + 1); Start-Sleep -Milliseconds 700
            $tp.Resize($r.Width, $r.Height); Start-Sleep -Milliseconds 900
            'nudged'
        }
        $done = Wait-Job $job -Timeout 20
        Log "  nudge: $(if ($done) { Receive-Job $job } else { 'timed out' })"
        Remove-Job $job -Force
    }
    Save-Shot (Join-Path $script:Out "$Name.png") -Window 'Manage environments'
}


function Get-EnvironmentChoices {
    # The settings window's environment drop-down (automation id Dropdown): its items in order
    $w = Get-PlayerWindow 'Settings'
    $combo = $w.FindFirst($script:Scope::Descendants, (New-Object System.Windows.Automation.PropertyCondition($script:Ae::AutomationIdProperty, 'Dropdown')))
    $ec = $combo.GetCurrentPattern([System.Windows.Automation.ExpandCollapsePattern]::Pattern)
    $ec.Expand(); Start-Sleep -Milliseconds 600
    $items = @($combo.FindAll($script:Scope::Descendants, (New-Object System.Windows.Automation.PropertyCondition($script:Ae::ControlTypeProperty, $script:Ct::ListItem))) | ForEach-Object {
        $n = $_.Current.Name
        $t = @($_.FindAll($script:Scope::Descendants, (New-Object System.Windows.Automation.PropertyCondition($script:Ae::ControlTypeProperty, $script:Ct::Text))) | ForEach-Object { $_.Current.Name }) -join '/'
        if ($t) { "$n[$t]" } else { $n }
    })
    $ec.Collapse(); Start-Sleep -Milliseconds 300
    $items
}


function Open-ManageWindow {
    # The dialog opens after the selection call has returned (SettingsWindow defers it), so no job is needed
    $set = Find-WindowHwnd 'Settings'
    $before = Get-ProcessWindows
    $ae = [System.Windows.Automation.AutomationElement]
    $w = $ae::FromHandle([IntPtr]$set)
    $combo = $w.FindFirst([System.Windows.Automation.TreeScope]::Descendants, (New-Object System.Windows.Automation.PropertyCondition($ae::AutomationIdProperty, 'Dropdown')))
    $combo.GetCurrentPattern([System.Windows.Automation.ExpandCollapsePattern]::Pattern).Expand()
    Start-Sleep 1
    $items = @($combo.FindAll([System.Windows.Automation.TreeScope]::Descendants, (New-Object System.Windows.Automation.PropertyCondition($ae::ControlTypeProperty, [System.Windows.Automation.ControlType]::ListItem))))
    $item = @($items | Where-Object {
        $_.Current.Name -eq 'Manage...' -or $_.FindFirst([System.Windows.Automation.TreeScope]::Descendants, (New-Object System.Windows.Automation.PropertyCondition($ae::NameProperty, 'Manage...'))) })[0]
    if (-not $item) { $item = $items[-1] }
    $sw = [Diagnostics.Stopwatch]::StartNew()
    $item.GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Select()
    Log "  Select of 'Manage...' returned after $([Math]::Round($sw.Elapsed.TotalSeconds, 1)) s"
    $h = Wait-NewHwnd $before 30
    Log "opened '$(Get-HwndTitle $h)': $((Get-HwndInfo $h) | ConvertTo-Json -Compress)"
}
