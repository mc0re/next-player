# Owner check of the player's secondary windows: owner, taskbar style, modality, moving outside the main window and
# to the second screen, main window responding, closing the main window with owned windows open.
# Parts run in processes of their own (one powershell.exe per part, in the order settings, manage, rest): a UI Automation client whose call opened a modal dialog stays
# stuck after it.
param([ValidateSet('settings', 'manage', 'rest')][string]$Part = 'settings', [string]$Out = 'C:\Temp\next-player\window-check', [string]$Owner = 'wendy')
. (Join-Path $PSScriptRoot 'window-lib.ps1') -Out $Out -Owner $Owner
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms
New-Item -ItemType Directory -Force $script:Out | Out-Null
$shots = Join-Path $script:Out 'shots'
New-Item -ItemType Directory -Force $shots | Out-Null
$script:Csv = Join-Path $script:Out 'windows.csv'


function Get-Rect([IntPtr]$h) {
    $r = New-Object WindowCheck.Native+RECT
    [WindowCheck.Native]::GetWindowRect($h, [ref]$r) | Out-Null
    $r
}


function Test-Overlap($a, $b) {
    -not ($a.Right -le $b.Left -or $b.Right -le $a.Left -or $a.Bottom -le $b.Top -or $b.Bottom -le $a.Top)
}


function Format-Rect($r) { "$($r.Left),$($r.Top) $($r.Right - $r.Left)x$($r.Bottom - $r.Top)" }


function Check-Window([IntPtr]$h, [IntPtr]$ExpectedOwner, [string]$Opened, [bool]$Modal, [switch]$NoMove) {
    $info = Get-HwndInfo $h
    $title = $info.Title
    $ownerOk = $info.Owner -eq ('0x{0:X}' -f $ExpectedOwner.ToInt64())
    $mainEnabled = [WindowCheck.Native]::IsWindowEnabled($script:Main)
    Log "[$title] owner=$($info.Owner) '$($info.OwnerTitle)' expected=$('0x{0:X}' -f $ExpectedOwner.ToInt64()) ok=$ownerOk appwindow=$($info.AppWindow) taskbar=$($info.Taskbar) main enabled=$mainEnabled rect=$($info.Rect)"

    if ($NoMove) {
        # A second TransformPattern.Move of a dialog opened by a stuck UI Automation call (Manage environments) hangs
        [pscustomobject]@{
            Window = $title; Opened = $Opened; Modal = $Modal; MainEnabled = $mainEnabled; Owner = $info.OwnerTitle
            OwnerOk = $ownerOk; AppWindow = $info.AppWindow; Taskbar = $info.Taskbar; MovedOutside = 'not moved'; OnSecond = 'not moved'
        } | Export-Csv $script:Csv -Append -NoTypeInformation
        return
    }

    # Next to the main window on the same screen, then on the second screen
    $m = Get-Rect $script:Main
    $w = Get-Rect $h
    $width = $w.Right - $w.Left
    $prim = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
    $x = if ($m.Right + 10 + $width -le $prim.Right) { $m.Right + 10 } else { [Math]::Max($prim.Left, $m.Left - 10 - $width) }
    $rc = Move-UiWindow $h $x ($m.Top + 20)
    $r1 = Get-Rect $h
    $outside1 = -not (Test-Overlap $r1 $m)
    Log "[$title] moved beside the main window: $(Format-Rect $r1), main $(Format-Rect $m), outside=$outside1"

    $second = @([System.Windows.Forms.Screen]::AllScreens | Where-Object { -not $_.Primary })
    $onSecond = 'no second screen'
    if ($second.Count -gt 0) {
        $b = $second[0].Bounds
        Move-UiWindow $h ($b.Left + 40) ($b.Top + 40) | Out-Null
        $r2 = Get-Rect $h
        $onSecond = ($r2.Left -ge $b.Left -and $r2.Left -lt $b.Right -and $r2.Top -ge $b.Top -and $r2.Top -lt $b.Bottom)
        Log "[$title] moved to the second screen ($($b.Left),$($b.Top) $($b.Width)x$($b.Height)): $(Format-Rect $r2), on second=$onSecond"
        # back beside the main window, for the screenshots
        Move-UiWindow $h $x ($m.Top + 20) | Out-Null
    }
    else {
        # One screen only: across its right edge, to show that nothing pulls the window back
        Move-UiWindow $h ($prim.Right - 150) ($prim.Top + 60) | Out-Null
        $r2 = Get-Rect $h
        $onSecond = "no second screen; across the edge at $(Format-Rect $r2): $($r2.Left -eq $prim.Right - 150)"
        Log "[$title] moved across the right screen edge: $(Format-Rect $r2)"
        Move-UiWindow $h $x ($m.Top + 20) | Out-Null
    }

    [pscustomobject]@{
        Window = $title; Opened = $Opened; Modal = $Modal; MainEnabled = $mainEnabled; Owner = $info.OwnerTitle
        OwnerOk = $ownerOk; AppWindow = $info.AppWindow; Taskbar = $info.Taskbar; MovedOutside = $outside1; OnSecond = $onSecond
    } | Export-Csv $script:Csv -Append -NoTypeInformation
}


function Invoke-In([IntPtr]$h, [string]$Tip, [int]$Index = 0) {
    $cond = New-Cond @{ Tip = $Tip; Type = 'Button' }
    $b = @((Get-UiWindow $h).FindAll($script:Scope::Descendants, $cond) | Where-Object { $_.Current.IsEnabled })
    if ($b.Count -le $Index) { throw "No enabled button '$Tip' (#$Index) in '$(Get-HwndTitle $h)'." }
    $b[$Index].GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
}


function Select-Tab([IntPtr]$h, [string]$Name) {
    $cond = New-Cond @{ Name = $Name; Type = 'TabItem' }
    (Get-UiWindow $h).FindFirst($script:Scope::Descendants, $cond).GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Select()
    Start-Sleep 1
}


function Test-MainResponds([string]$When) {
    $rows = @(Get-PlaylistRowElements)
    $target = $rows[[Math]::Min(3, $rows.Count - 1)]
    $target.GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Select()
    Start-Sleep -Milliseconds 500
    $sel = $target.GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Current.IsSelected
    $responding = (Get-Process -Id (Get-PlayerPid)).Responding
    Log "main window while $When`: row '$($target.Current.Name)' selected=$sel, responding=$responding, enabled=$([WindowCheck.Native]::IsWindowEnabled($script:Main))"
}


function Shot-All([string]$Name) {
    if (Test-Locked) { Log "shot $Name taken while the desktop is locked" }
    Save-FreshShot (Join-Path $shots "$Name-main.png")
}


# ---------------------------------------------------------------------------------------------------------------
if ($Part -eq 'settings') {
    Set-Content $script:Report ''
    Remove-Item $script:Csv -ErrorAction Ignore
    Log "== run $(Get-Date -Format s), locked=$(Test-Locked)"
    $tpl = New-PlaylistCopy 'Owner test'
    Start-SmokePlayer $tpl
}
else { Log "== part $Part in process $PID" }

$script:StartTime = (Get-Process -Id (Get-PlayerPid)).StartTime
$script:Main = (Get-Process -Id (Get-PlayerPid)).MainWindowHandle
Log "player pid $(Get-PlayerPid), main $('0x{0:X}' -f $script:Main.ToInt64()) $(Format-Rect (Get-Rect $script:Main))"

if ($Part -eq 'settings') {
# --- Settings (non-modal) and the windows opened from it
$before = Get-ProcessWindows
Invoke-Ui -Tip 'Open settings dialog'
$set = Wait-NewHwnd $before
Check-Window $set $script:Main 'main window' $false
Test-MainResponds 'Settings is open'

Select-Tab $set 'Audio output'
$before = Get-ProcessWindows
Invoke-In $set 'Define channel locations'
$pos = Wait-NewHwnd $before
Check-Window $pos $set 'Settings, Audio output' $false

$before = Get-ProcessWindows
Invoke-In $set 'Setup channel'
$ach = Wait-NewHwnd $before
Check-Window $ach $set 'Settings, Audio output' $false

$before = Get-ProcessWindows
$cells = @((Get-UiWindow $set).FindAll($script:Scope::Descendants, (New-Cond @{ Type = 'Button' })) | Where-Object {
    $kid = [System.Windows.Automation.TreeWalker]::RawViewWalker.GetFirstChild($_)
    -not $_.Current.HelpText -and $_.Current.ClassName -eq 'Button' -and
    [bool]$_.GetCurrentPropertyValue($script:Ae::IsInvokePatternAvailableProperty) -and
    $kid -and $kid.Current.ControlType -eq $script:Ct::Image })
Log "link cells with a link: $($cells.Count)"
$cells[0].GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
$lnk = Wait-NewHwnd $before
Check-Window $lnk $set 'Settings, Audio output (link cell)' $false

Select-Tab $set 'Text output'
$before = Get-ProcessWindows
Invoke-In $set 'Setup channel'
$tch = Wait-NewHwnd $before
Check-Window $tch $set 'Settings, Text output' $false
Test-MainResponds 'Settings and four editors are open'
Shot-All 'settings-and-editors'
foreach ($h in $set, $pos, $ach, $lnk, $tch) { Save-Shot (Join-Path $shots "$((Get-HwndTitle $h) -replace '[^\w]+','-').png") -Window (Get-HwndTitle $h) }

# Manage environments: modal, opened by selecting "Manage..." in the environment list; the selection blocks until
# the dialog closes, so it runs in a job.
$before = Get-ProcessWindows
$job = Start-Job -ArgumentList ([int64]$set) -ScriptBlock {
    param($hs)
    Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
    $ae = [System.Windows.Automation.AutomationElement]
    $w = $ae::FromHandle([IntPtr]$hs)
    $combo = $w.FindFirst([System.Windows.Automation.TreeScope]::Descendants, (New-Object System.Windows.Automation.PropertyCondition($ae::AutomationIdProperty, 'Dropdown')))
    $combo.GetCurrentPattern([System.Windows.Automation.ExpandCollapsePattern]::Pattern).Expand()
    Start-Sleep 1
    $items = @($combo.FindAll([System.Windows.Automation.TreeScope]::Descendants, (New-Object System.Windows.Automation.PropertyCondition($ae::ControlTypeProperty, [System.Windows.Automation.ControlType]::ListItem))))
    "items: " + (($items | ForEach-Object { "'$($_.Current.Name)'" }) -join ', ')
    $item = @($items | Where-Object {
        $_.Current.Name -eq 'Manage...' -or $_.FindFirst([System.Windows.Automation.TreeScope]::Descendants, (New-Object System.Windows.Automation.PropertyCondition($ae::NameProperty, 'Manage...'))) })[0]
    if (-not $item) { $item = $items[-1] }
    "item '$($item.Current.Name)'"
    $item.GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Select()
    'selected'
}
$env = Wait-NewHwnd $before 30
Log "Manage environments shown; Win32: $((Get-HwndInfo $env) | ConvertTo-Json -Compress)"
# The job's Select call returns only when it times out (the dialog's nested loop holds it); this process's UI
# Automation calls then time out too: the next part runs in a new process.
Wait-Job $job -Timeout 90 | Out-Null
$jobOut = Receive-Job $job -ErrorAction Continue 2>&1 | ForEach-Object { "$_" }
Log "manage job: $($jobOut -join '; ') state=$($job.State)"
Remove-Job $job -Force
}

if ($Part -eq 'manage') {
$set = Find-WindowHwnd 'Settings'
$env = Find-WindowHwnd 'Manage environments'
Check-Window $env $set 'Settings, environment list "Manage..."' $true -NoMove
Log "while Manage environments is open: Settings enabled=$([WindowCheck.Native]::IsWindowEnabled($set))"
Save-Shot (Join-Path $shots 'Manage-environments.png') -Window 'Manage environments'
Close-Hwnd $env
Log "after closing Manage environments: Settings enabled=$([WindowCheck.Native]::IsWindowEnabled($set)), main enabled=$([WindowCheck.Native]::IsWindowEnabled($script:Main))"
}

if ($Part -eq 'rest') {
# Closing Settings closes the editors it owns
$set = Find-WindowHwnd 'Settings'
Close-Hwnd $set
Start-Sleep 1
$left = @(Get-ProcessWindows | ForEach-Object { Get-HwndTitle $_ })
Log "after closing Settings: visible windows = $($left -join ' | ')"

# --- About, print, export (modal)
foreach ($d in @(@{ Tip = 'Open about dialog' }, @{ Tip = 'Print playlist' }, @{ Tip = 'Export playlist' })) {
    $before = Get-ProcessWindows
    Invoke-Ui -Tip $d.Tip
    $h = Wait-NewHwnd $before 40
    if ($d.Tip -eq 'Print playlist') { Start-Sleep 4 }
    Check-Window $h $script:Main 'main window' $true
    Save-Shot (Join-Path $shots "$((Get-HwndTitle $h) -replace '[^\w]+','-').png") -Window (Get-HwndTitle $h)
    Close-Hwnd $h
    Log "main enabled after closing: $([WindowCheck.Native]::IsWindowEnabled($script:Main))"
}

Import-Csv $script:Csv | Format-Table -AutoSize | Out-String -Width 250 | ForEach-Object { Log $_ }

# --- Closing the main window with Settings and two editors open
$before = Get-ProcessWindows
Invoke-Ui -Tip 'Open settings dialog'
$set = Wait-NewHwnd $before
Select-Tab $set 'Audio output'
$before = Get-ProcessWindows
Invoke-In $set 'Setup channel'
Wait-NewHwnd $before | Out-Null
$before = Get-ProcessWindows
Invoke-In $set 'Define channel locations'
Wait-NewHwnd $before | Out-Null
Log "before closing the main window: $(@(Get-ProcessWindows | ForEach-Object { Get-HwndTitle $_ }) -join ' | ')"
$pidBefore = Get-PlayerPid
$stop = & $script:Player stop -Owner $script:Owner 2>&1
Log "stop: $stop"
Start-Sleep 2
$p = Get-Process -Id $pidBefore -ErrorAction Ignore
Log "process still running: $([bool]$p)"
Log "crash events: $(@(Get-CrashEvents $script:StartTime) -join ' / ')"
Log "log errors since start:"
Get-LogErrors $script:StartTime | ForEach-Object { Log "  $_" }
Log "== end"
}
