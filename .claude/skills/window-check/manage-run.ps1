# Live run of "Manage environments" (move up / down), silent, UI Automation only. One process per part:
# a client whose call opened the modal dialog stays stuck. Order: open, move, check, verify.
param([ValidateSet('open', 'move', 'check', 'verify', 'skins')][string]$Part, [string]$Out = 'C:\Temp\next-player\manage-environments\round1')
. (Join-Path $PSScriptRoot 'manage-lib.ps1') -Out $Out -Owner 'wendy'

if ($Part -eq 'open') {
    Set-Content $script:Report ''
    Log "== run $(Get-Date -Format s), locked=$(Test-Locked)"
    $tpl = New-HeadPlaylistCopy 'Manage test'
    Start-SmokePlayer $tpl
    Invoke-Ui -Tip 'Open settings dialog'; Wait-Window 'Settings'; Start-Sleep 2
    Log "drop-down before: $((Get-EnvironmentChoices) -join ' | ')"
    Open-ManageWindow
    Start-Sleep 2
    return
}

Log "== part $Part in process $PID, locked=$(Test-Locked)"
$script:StartTime = (Get-Process -Id (Get-PlayerPid)).StartTime

if ($Part -eq 'move') {
    $h = Find-WindowHwnd 'Manage environments'
    $s = Get-WindowDpiScale $h
    $r = (Get-UiWindow $h).Current.BoundingRectangle
    Log "window $([Math]::Round($r.Width / $s)) x $([Math]::Round($r.Height / $s)) DIP ($($r.Width) x $($r.Height) px)"
    Get-ElementRects -Window 'Manage environments' | Format-Table -AutoSize | Out-String -Width 250 | Add-Content $script:Report
    Write-State 'opened'
    Save-ManageShot '01-opened'

    $rows = @(Get-EnvRows)
    Select-EnvRow $rows[0].Name
    Write-State 'first row selected'
    Save-ManageShot '02-first-selected'

    # The last row of the playlist's names: the last row whose name says it is in the playlist on some computer
    Select-EnvRow $rows[-1].Name
    Write-State 'last row selected'
    Save-ManageShot '03-last-selected'

    # A local-only row cannot move: go up to the last row of the playlist's names
    $i = $rows.Count - 1
    while (-not (@(Get-MoveButtons)[0].Enabled) -and $i -gt 1) {
        Log "  '$($rows[$i].Name)' cannot move up (local only)"
        $i--
        Select-EnvRow $rows[$i].Name
    }

    Invoke-Move 'up'
    Write-State 'last row moved up'
    Save-ManageShot '04-moved-up'

    Invoke-Move 'up'
    Write-State 'moved up again'

    Invoke-Move 'down'
    Write-State 'moved down'
    Save-ManageShot '05-moved-down'

    Close-Hwnd $h
    return
}

if ($Part -eq 'check') {
    Start-Sleep 1
    Log "drop-down after the moves: $((Get-EnvironmentChoices) -join ' | ')"
    Save-Shot (Join-Path $script:Out '06-settings.png') -Window 'Settings'
    Open-ManageWindow
    Start-Sleep 2
    return
}

if ($Part -eq 'verify') {
    Write-State 'reopened'
    Save-ManageShot '07-reopened'
    $h = Find-WindowHwnd 'Manage environments'
    Close-Hwnd $h
    Start-Sleep 1
    Log "drop-down at the end: $((Get-EnvironmentChoices) -join ' | ')"
    Close-PlayerDialog 'Settings'
    Start-Sleep 1
    Save-FreshShot (Join-Path $script:Out '08-main.png')
    Log "message list:`n$(Get-MessageList)"
    return
}

if ($Part -eq 'skins') {
    foreach ($skin in 'Light', 'Black and white', 'Rainbow') {
        Load-Skin $skin
        Invoke-Ui -Tip 'Open settings dialog'; Wait-Window 'Settings'; Start-Sleep 2
        Open-ManageWindow
        Start-Sleep 1
        Save-ManageShot "09-$($skin -replace ' ', '-')"
        Close-Hwnd (Find-WindowHwnd 'Manage environments')
        Close-PlayerDialog 'Settings'
        Start-Sleep 1
    }

    Load-Skin 'default'
    Log "log errors:`n$((Get-LogErrors) -join "`n")"
    Log "crashes: $(@(Get-CrashEvents).Count)"
    Stop-SmokePlayer
    Log 'player stopped'
}
