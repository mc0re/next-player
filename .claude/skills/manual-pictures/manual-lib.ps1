<#
    Helpers for the pictures of the manual, on top of the player-screenshots skill's shot-lib.ps1 (which loads
    .claude\tests\ui\smoke-lib.ps1). Dot-source it from a run script under Windows PowerShell 5.1:
        . 'C:\Dev\next-player\.claude\skills\manual-pictures\manual-lib.ps1' -Out C:\Temp\next-player\<task>\round<N> -Owner donald
    $S = <Out>\shots, $C = <Out>\crops.

        New-HeadPlaylistCopy [name]          the example playlist as committed (git show HEAD:) under <Out>\work\Playlists
        Sel <like>                           select a playlist row by its name (wildcards), wait for the editor
        Dump-Elements <window> <file>        every on-screen element: type, name, tool tip, id, rect relative to the window
        Crop-Tip <shot> <tip> <out> [pad]    crop the element with that tool tip out of a shot into $C\<out>.png
        Save-FreshWindowShot <title> <file>  a dialog, nudged for a fresh frame, with its pop-ups laid in
        Save-WindowWithPopups <title> <file> a dialog with the pop-ups over it, no nudge
        Set-WindowBounds <title> x y w h     move and size a window in physical pixels (mixed-DPI safe)
        Set-Expanded <group name> <bool>     open or close an expander of the editor ("Common")
        Set-MessageListScroll [steps]        the message list to its top, then down by small steps
        Close-IfOpen <title part>            close a dialog if exactly one such window is open
        Invoke-WithPlayback <next tip> { shots }   PLAYS SOUND: press "Next", run the shots, then pause and reset
    No real mouse or keyboard; no transport button except in Invoke-WithPlayback.
#>
param([string]$Out = 'C:\Temp\next-player\manual', [string]$Owner = 'donald')

$manualLibOut = $Out
$manualLibOwner = $Owner
. (Join-Path $PSScriptRoot '..\player-screenshots\shot-lib.ps1') -Out $manualLibOut -Owner $manualLibOwner
$S = Join-Path $manualLibOut 'shots'
$C = Join-Path $manualLibOut 'crops'
New-Item -ItemType Directory -Force $S, $C | Out-Null


function New-HeadPlaylistCopy([string]$Name = 'All features example') {
    # The example as committed, not the working copy (the user's edits or an automatic save may be in it); beside it a
    # junction to the sound files, so the relative paths hold. Edit the copy (effects, stop kinds) as XML before the start.
    $work = Join-Path $script:Out 'work'
    New-Item -ItemType Directory -Force (Join-Path $work 'Playlists') | Out-Null
    $src = Join-Path $work 'Source files'
    if (-not (Test-Path $src)) {
        New-Item -ItemType Junction -Path $src -Target (Join-Path $script:Repo 'Examples\Source files') | Out-Null
    }
    $tpl = Join-Path $work "Playlists\$Name.tpl"
    cmd /c "git -C `"$script:Repo`" show `"HEAD:Examples/Playlists/All features example.tpl`" > `"$tpl`""
    if ($LASTEXITCODE) { throw 'git show of the example failed.' }
    $tpl
}


function Sel([string]$Like) { Select-PlaylistRow $Like | Out-Null; Start-Sleep -Milliseconds 800 }


function Dump-Elements([string]$Window, [string]$File) {
    # Every on-screen element with its rect relative to the window: the source of crop coordinates
    $w = Get-PlayerWindow $Window
    $wr = $w.Current.BoundingRectangle
    $cr = New-Object System.Windows.Automation.CacheRequest
    $cr.Add($script:Ae::NameProperty); $cr.Add($script:Ae::HelpTextProperty); $cr.Add($script:Ae::AutomationIdProperty)
    $cr.Add($script:Ae::ControlTypeProperty); $cr.Add($script:Ae::BoundingRectangleProperty); $cr.Add($script:Ae::IsOffscreenProperty)
    $h = $cr.Activate()
    try {
        $all = $w.FindAll($script:Scope::Descendants, [System.Windows.Automation.Condition]::TrueCondition)
        $lines = foreach ($e in $all) {
            if ($e.Cached.IsOffscreen) { continue }
            $r = $e.Cached.BoundingRectangle
            if ($r.IsEmpty) { continue }
            "{0}`t{1}`t{2}`t{3}`t{4},{5},{6},{7}" -f $e.Cached.ControlType.ProgrammaticName.Replace('ControlType.', ''),
                $e.Cached.Name, $e.Cached.HelpText, $e.Cached.AutomationId,
                [int]($r.X - $wr.X), [int]($r.Y - $wr.Y), [int]$r.Width, [int]$r.Height
        }
        $lines | Set-Content -Encoding UTF8 $File
    }
    finally { $h.Dispose() }
}


function Get-Rel($e, [string]$Window) {
    $wr = (Get-PlayerWindow $Window).Current.BoundingRectangle
    $r = $e.Current.BoundingRectangle
    @([int]($r.X - $wr.X), [int]($r.Y - $wr.Y), [int]$r.Width, [int]$r.Height)
}


function Crop-Tip([string]$Shot, [string]$Tip, [string]$Out, [int]$Pad = 0, [string]$Type, [string]$Window, [int]$Index = 0) {
    $found = @(Find-Ui -Tip $Tip -Type $Type -Window $Window)
    if ($found.Count -le $Index) { Log "NOT FOUND: $Tip"; return }
    $r = Get-Rel $found[$Index] $Window
    Save-Crop $Shot "$C\$Out.png" ($r[0] - $Pad) ($r[1] - $Pad) ($r[2] + 2 * $Pad) ($r[3] + 2 * $Pad)
    Log "crop $Out = $Tip at $($r -join ',')"
}


function Save-FreshWindowShot([string]$Title, [string]$File) {
    # Nudge the dialog's height by 1 px and back (a fresh frame on a locked desktop), then print it
    $w = Get-PlayerWindow $Title
    $tp = $w.GetCurrentPattern([System.Windows.Automation.TransformPattern]::Pattern)
    $r = $w.Current.BoundingRectangle
    if ($tp.Current.CanResize) {
        $tp.Resize($r.Width, $r.Height + 1); Start-Sleep -Milliseconds 700
        $tp.Resize($r.Width, $r.Height); Start-Sleep -Milliseconds 900
    }
    Save-WindowWithPopups $Title $File
}


function Save-WindowWithPopups([string]$Title, [string]$File) {
    # PrintWindow of the named window plus every visible window of the process over it that UI Automation does not
    # list as a player window (pop-ups only: another dialog would be painted over the shot)
    $procId = [uint32](Get-PlayerPid)
    $w = Get-PlayerWindow $Title
    $main = [IntPtr]$w.Current.NativeWindowHandle
    $r = New-Object PlayerShots.Native+RECT
    [PlayerShots.Native]::GetWindowRect($main, [ref]$r) | Out-Null
    $bmp = [PlayerShots.Native]::Print($main)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $known = @(Get-PlayerWindowElements | ForEach-Object { [IntPtr]$_.Current.NativeWindowHandle })

    foreach ($h in @([PlayerShots.Native]::Visible($procId) | Where-Object { $known -notcontains $_ })) {
        $o = New-Object PlayerShots.Native+RECT
        [PlayerShots.Native]::GetWindowRect($h, [ref]$o) | Out-Null
        if ($o.Left -ge $r.Right -or $o.Right -le $r.Left -or $o.Top -ge $r.Bottom -or $o.Bottom -le $r.Top) { continue }
        $ob = [PlayerShots.Native]::Print($h)
        $g.DrawImage($ob, $o.Left - $r.Left, $o.Top - $r.Top)
        Log ('  laid in 0x{0:X}: {1},{2} {3}x{4}' -f $h.ToInt64(), ($o.Left - $r.Left), ($o.Top - $r.Top), ($o.Right - $o.Left), ($o.Bottom - $o.Top)) | Out-Host
        $ob.Dispose()
    }

    $g.Dispose()
    $bmp.Save($File, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
    Log "window shot $File ($Title) $($r.Right - $r.Left)x$($r.Bottom - $r.Top)" | Out-Host
}


function Set-WindowBounds([string]$Title, [int]$X, [int]$Y, [int]$Width, [int]$Height) {
    # Physical pixels; TransformPattern takes other units on a mixed-DPI desktop, so the request is corrected by the
    # measured factor. Move a dialog that opened on the second screen to the primary one before a shot.
    $w = Get-PlayerWindow $Title
    $tp = $w.GetCurrentPattern([System.Windows.Automation.TransformPattern]::Pattern)

    for ($i = 0; $i -lt 4; $i++) {
        $r = $w.Current.BoundingRectangle
        if ([math]::Abs($r.X - $X) -gt 2 -or [math]::Abs($r.Y - $Y) -gt 2) {
            $tp.Move($X, $Y); Start-Sleep -Milliseconds 700; $r = $w.Current.BoundingRectangle
        }
        if ([math]::Abs($r.Width - $Width) -le 2 -and [math]::Abs($r.Height - $Height) -le 2) { break }
        $tp.Resize($Width, $Height); Start-Sleep -Milliseconds 800
        $r2 = $w.Current.BoundingRectangle
        $fx = $r2.Width / $Width; $fy = $r2.Height / $Height
        if ([math]::Abs($r2.Width - $Width) -gt 2) { $tp.Resize($Width / $fx, $Height / $fy); Start-Sleep -Milliseconds 800 }
    }

    Log ("$Title bounds " + $w.Current.BoundingRectangle) | Out-Host
}


function Set-Expanded([string]$Name, [bool]$On) {
    $g = Find-One -Name $Name -Type 'Group'
    $p = $g.GetCurrentPattern([System.Windows.Automation.ExpandCollapsePattern]::Pattern)
    if ($On) { $p.Expand() } else { $p.Collapse() }
    Start-Sleep -Milliseconds 800
}


function Set-MessageListScroll([int]$Steps = 1) {
    # The message list (id PART_Scroller) to its top, then down by small steps: shows chosen lines instead of the
    # load line with the temporary path
    $sp = (Find-One -Id 'PART_Scroller').GetCurrentPattern([System.Windows.Automation.ScrollPattern]::Pattern)
    $sp.SetScrollPercent(-1, 0); Start-Sleep -Milliseconds 500

    for ($i = 0; $i -lt $Steps; $i++) {
        $sp.Scroll([System.Windows.Automation.ScrollAmount]::NoAmount, [System.Windows.Automation.ScrollAmount]::SmallIncrement)
        Start-Sleep -Milliseconds 500
    }

    Log "message list scrolled to $($sp.Current.VerticalScrollPercent) %"
}


function Close-IfOpen([string]$Title) {
    $w = @(Get-PlayerWindowElements | Where-Object { $_.Current.Name -like "*$Title*" })
    if ($w.Count -eq 1) { try { Close-PlayerDialog $Title; Log "closed $Title" } catch { Log "close $Title failed: $_" } }
}


function Invoke-WithPlayback([string]$NextTip, [scriptblock]$Shots, [int]$Wait = 3) {
    # PLAYS SOUND on the user's speakers: only with the user's agreement. Presses the button with the tool tip
    # $NextTip (e.g. 'Start next action "Flute music"'), waits, runs the shots, then closes "Audio" and "Settings"
    # windows, pauses and resets the list whatever happened (stops the player if the reset fails).
    $soundStart = $null
    try {
        $soundStart = Get-Date
        Invoke-Ui -Tip $NextTip
        Log "NEXT pressed $($soundStart.ToString('HH:mm:ss.fff'))"
        Start-Sleep $Wait
        & $Shots
    }
    finally {
        Close-IfOpen 'Audio'
        Close-IfOpen 'Settings'
        try { Invoke-Ui -Tip 'Pause playback'; Log "PAUSE $((Get-Date).ToString('HH:mm:ss.fff'))" } catch { Log "pause failed: $_" }
        try { Invoke-Ui -Tip 'Reset the list'; Log "RESET $((Get-Date).ToString('HH:mm:ss.fff'))" }
        catch { Log "reset failed: $_ - stopping the player"; Stop-SmokePlayer }
        if ($soundStart) { Log ('sound time about {0:0} s' -f ((Get-Date) - $soundStart).TotalSeconds) }
    }
}
