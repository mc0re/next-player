# Helpers of a live run (dot-source): smoke-lib.ps1 plus journal, log slices, posted keys, fast sampling, lock check.
#   $LiveOwner = 'vibeke'; $LiveRound = 'C:\Temp\next-player\<task>\round<N>'; . <skill>\live-lib.ps1
. 'C:\Dev\next-player\.claude\tests\ui\smoke-lib.ps1'
$script:Owner = if ($LiveOwner) { $LiveOwner } else { 'live-run' }
$script:Round = if ($LiveRound) { $LiveRound } else { throw 'Set $LiveRound before dot-sourcing live-lib.ps1.' }
$script:Journal = Join-Path $script:Round 'journal.txt'
$script:Pl = 'C:\Dev\next-player\.claude\scripts\player.ps1'
New-Item -ItemType Directory -Force $script:Round | Out-Null
try { if (Get-PlayerPid) { $script:StartTime = (Get-Process -Id (Get-PlayerPid)).StartTime } } catch { }

Add-Type -Namespace LiveRun -Name Native -MemberDefinition @'
[DllImport("user32.dll")] public static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr w, IntPtr l);
[DllImport("user32.dll")] public static extern uint MapVirtualKey(uint code, uint mapType);
[DllImport("user32.dll")] public static extern bool AttachThreadInput(uint a, uint b, bool attach);
[DllImport("user32.dll")] public static extern bool GetKeyboardState(byte[] state);
[DllImport("user32.dll")] public static extern bool SetKeyboardState(byte[] state);
[DllImport("kernel32.dll")] public static extern uint GetCurrentThreadId();
[DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);
'@ -ErrorAction SilentlyContinue


function Write-J([string]$Text) {
    # One journal line with the time; the journal is the evidence that ties steps to log lines.
    $line = "$((Get-Date).ToString('HH:mm:ss.fff')) $Text"
    Add-Content -Path $script:Journal -Value $line
    $line
}


function Get-NewLog {
    # Player log lines since the last call (the first call: since the player's start).
    if (-not $script:LogMark) { $script:LogMark = $script:StartTime }
    $lines = @(Get-LogSince $script:LogMark)
    $script:LogMark = Get-Date
    $lines
}


function Write-NewLog([string]$Skip = 'Keep-awake|Notification for') {
    foreach ($l in (Get-NewLog | Where-Object { $_ -notmatch $Skip })) { Write-J "   LOG $l" }
}


function Inv([string]$Tip, [string]$Name) {
    # The journal line is written after the call returns: on a locked desktop that is about 2 s after the press;
    # take the press time from the log line it causes.
    Invoke-Ui -Tip $Tip -Name $Name
    Write-J "invoke '$Tip' $Name"
}


function Select-Like([string]$Like, [switch]$AllowFocus) {
    # Selection only (SelectionItemPattern), no focus: a key posted afterwards goes to whatever element of the player
    # has the focus (the playlist after a transport command), so check its effect in the log. -AllowFocus also sets
    # the keyboard focus on the row (UI Automation SetFocus), which takes the foreground on an unlocked desktop:
    # refused there without the switch (Assert-FocusAllowed in smoke-lib.ps1).
    $row = @(Get-PlaylistRowElements | Where-Object { $_.Current.Name -like $Like })[0]
    if (-not $row) { throw "No row like '$Like'." }
    $row.GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Select()

    if ($AllowFocus) {
        Assert-FocusAllowed $AllowFocus "Focusing the row '$Like'"
        try { $row.SetFocus() } catch { }
    }

    Start-Sleep -Milliseconds 400
}


function Get-ParallelButtons {
    # "1 2(off) 3(off)": the number buttons and whether each is offered.
    @(Get-Buttons | Where-Object { $_.Tip -eq 'Press to start / stop' } |
        ForEach-Object { "$($_.Name)$(if (-not $_.Enabled) { '(off)' })" }) -join ' '
}


function Save-FreshShot([string]$File) {
    # A locked desktop presents a new frame only after a resize: nudge the height by 1 px around the shot.
    $w = Get-PlayerWindow
    $tp = $w.GetCurrentPattern([System.Windows.Automation.TransformPattern]::Pattern)
    $r = $w.Current.BoundingRectangle
    $tp.Resize($r.Width, $r.Height + 1); Start-Sleep -Milliseconds 600
    Save-Shot $File
    $tp.Resize($r.Width, $r.Height); Start-Sleep -Milliseconds 300
}


function Post-Key([byte]$Vk) {
    # WM_KEYDOWN / WM_KEYUP to the main window: reaches the focused element, also on a locked desktop.
    $h = (Get-Process -Id (Get-PlayerPid)).MainWindowHandle
    $scan = [LiveRun.Native]::MapVirtualKey($Vk, 0)
    [LiveRun.Native]::PostMessage($h, 0x0100, [IntPtr]$Vk, [IntPtr](1 -bor ($scan -shl 16))) | Out-Null
    Start-Sleep -Milliseconds 40
    [LiveRun.Native]::PostMessage($h, 0x0101, [IntPtr]$Vk, [IntPtr]([long](1 -bor ($scan -shl 16) -bor (3L -shl 30)))) | Out-Null
    Start-Sleep -Milliseconds 300
}


function Post-KeyMod([byte]$Vk, [switch]$Shift, [switch]$Ctrl) {
    # WPF reads modifiers from the key state: set it on the player's UI thread (AttachThreadInput), then post.
    $h = (Get-Process -Id (Get-PlayerPid)).MainWindowHandle
    $p = [uint32]0
    $target = [LiveRun.Native]::GetWindowThreadProcessId($h, [ref]$p)
    $me = [LiveRun.Native]::GetCurrentThreadId()
    if (-not [LiveRun.Native]::AttachThreadInput($me, $target, $true)) { throw 'AttachThreadInput failed.' }
    try {
        $old = New-Object byte[] 256; [LiveRun.Native]::GetKeyboardState($old) | Out-Null
        $new = [byte[]]$old.Clone()
        if ($Shift) { $new[0x10] = 0x80; $new[0xA0] = 0x80 }
        if ($Ctrl) { $new[0x11] = 0x80; $new[0xA2] = 0x80 }
        [LiveRun.Native]::SetKeyboardState($new) | Out-Null
        Post-Key $Vk
        [LiveRun.Native]::SetKeyboardState($old) | Out-Null
    }
    finally { [LiveRun.Native]::AttachThreadInput($me, $target, $false) | Out-Null }
}


$script:PosCond = New-Object System.Windows.Automation.AndCondition(
    (New-Object System.Windows.Automation.PropertyCondition($script:Ae::ControlTypeProperty, $script:Ct::Text)),
    (New-Object System.Windows.Automation.PropertyCondition($script:Ae::HelpTextProperty, 'Playing position (minutes:seconds)')))
$script:TextCond = New-Object System.Windows.Automation.PropertyCondition($script:Ae::ControlTypeProperty, $script:Ct::Text)


function New-FastProbe([string[]]$RowLikes) {
    # Find the clock, the editor and the rows once, before the start; sampling then reads only their names.
    $rows = Get-PlaylistRowElements
    $p = [ordered]@{ Clock = (Find-One -Id 'ClockText' -Type 'Text'); Editor = (Find-One -Id 'ActionScroller'); Rows = [ordered]@{} }
    foreach ($like in $RowLikes) {
        $hit = @($rows | Where-Object { $_.Current.Name -like $like })[0]
        if ($hit) { $p.Rows[$like] = $hit } else { Write-Warning "no row like '$like'" }
    }
    [pscustomobject]$p
}


function Read-Fast($Probe, [switch]$WithEditor) {
    # "clock=00:00:07 Love letters=00:03 Undiscovered creature=- ed=[90% 70% ...] (40 ms)"; '-' = not playing.
    $sw = [Diagnostics.Stopwatch]::StartNew()
    $rows = foreach ($k in $Probe.Rows.Keys) {
        $e = $Probe.Rows[$k].FindFirst($script:Scope::Descendants, $script:PosCond)
        "$($k -replace '\*', '')=$(if ($e) { $e.Current.Name } else { '-' })"
    }
    $ed = ''
    if ($WithEditor) {
        $cr = New-Object System.Windows.Automation.CacheRequest
        $cr.Add($script:Ae::NameProperty)
        $cr.TreeFilter = [System.Windows.Automation.Automation]::RawViewCondition
        $h = $cr.Activate()
        try {
            $ed = @($Probe.Editor.FindAll($script:Scope::Descendants, $script:TextCond) | ForEach-Object { $_.Cached.Name } |
                Where-Object { $_ -match '%$|^\d\d:\d\d\.\d{3}$' }) -join ' '
        }
        finally { $h.Dispose() }
    }
    "clock=$($Probe.Clock.Current.Name) $($rows -join ' ') ed=[$ed] ($($sw.ElapsedMilliseconds) ms)"
}


function Watch-Playback($Probe, [double]$Seconds, [int]$GapMs = 400) {
    # Samples into the journal for the given time, then the log lines of the period.
    $t0 = Get-Date
    while (((Get-Date) - $t0).TotalSeconds -lt $Seconds) {
        Start-Sleep -Milliseconds $GapMs
        Write-J ("  +{0:0.0} {1}" -f ((Get-Date) - $t0).TotalSeconds, (Read-Fast $Probe))
    }
    Write-NewLog
}
