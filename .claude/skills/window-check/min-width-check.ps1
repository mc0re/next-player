# The main window at its minimum width: for each playlist row named (its editor fills the right pane) the elements
# whose right edge passes the client area, the right-most elements in DIP, and a shot.
# Run with: powershell.exe -NoProfile -STA -File min-width-check.ps1 -Out <folder> [-Rows "*Flute music*;Effect*"]
# [-Skins "Black and white;default"] (lists separated by ';': powershell.exe -File passes no arrays). Starts its own player on a copy of the example (-Copy, owner as given).
param([string]$Out = 'C:\Temp\next-player\window-check\min-width', [string]$Owner = 'wendy',
      [string]$Rows = "*Flute music*;Effect 'Fade effect';*'Pan effect'*", [string]$Skins = 'default')
. (Join-Path $PSScriptRoot 'window-lib.ps1') -Out $Out -Owner $Owner
$rowList = @($Rows -split ';'); $skinList = @($Skins -split ';')
Set-Content $script:Report "min width check $(Get-Date -Format s), locked=$(Test-Locked)"

try {
    Start-SmokePlayer (New-PlaylistCopy 'Min width')
    $wp = (Get-PlayerWindow).GetCurrentPattern([System.Windows.Automation.TransformPattern]::Pattern)
    $r = (Get-PlayerWindow).Current.BoundingRectangle
    $scale = Get-WindowDpiScale

    foreach ($skin in $skinList) {
        Load-Skin $skin
        # Below MinWidth: WPF keeps the window at its minimum
        $wp.Resize(300, $r.Height); Start-Sleep 1
        $now = (Get-PlayerWindow).Current.BoundingRectangle
        Log ("[$skin] window {0} x {1} px = {2:f1} x {3:f1} DIP" -f $now.Width, $now.Height, ($now.Width / $scale), ($now.Height / $scale))

        foreach ($like in $rowList) {
            $row = @(Get-PlaylistRowElements | Where-Object { $_.Current.Name -like $like })
            if ($row.Count -eq 0) { Log "[$skin] no row like '$like'"; continue }

            $row[0].GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Select()
            Start-Sleep 1
            $all = @(Get-ElementRects)
            Log ("[$skin] row '{0}': client {1} DIP wide" -f $row[0].Current.Name, $all[0].ClientWidth)
            $all | Sort-Object Right -Descending | Select-Object -First 5 | ForEach-Object {
                Log ("    right-most {0} '{1}' '{2}' x={3} right={4}" -f $_.Kind, $_.Name, $_.Tip, $_.X, $_.Right) }
            $over = @(Get-OverflowingElements)
            Log "    passing the right edge: $($over.Count)"
            $over | ForEach-Object { Log ("    OVER {0} '{1}' '{2}' x={3} right={4}" -f $_.Kind, $_.Name, $_.Tip, $_.X, $_.Right) }
            Save-FreshShot (Join-Path $Out ("{0}-{1}.png" -f ($skin -replace '\W+', '-'), ($like -replace '\W+', '-').Trim('-')))
        }

        $wp.Resize($r.Width, $r.Height); Start-Sleep 1
    }

    if ($skinList[-1] -ne 'default') { Load-Skin 'default' }
    Log "log errors: $(@(Get-LogErrors).Count)"
    Get-LogErrors | ForEach-Object { Log "  $_" }
}
finally {
    Stop-SmokePlayer
}
