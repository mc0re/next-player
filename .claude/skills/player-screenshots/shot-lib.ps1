<#
.SYNOPSIS
    Screenshots of the running NexT Player that are right on a locked desktop, with pop-ups and flyouts laid in.

.DESCRIPTION
    Dot-source it from a run script (Windows PowerShell 5.1: powershell.exe -NoProfile -STA -File <script>):
        . 'C:\Dev\next-player\.claude\skills\player-screenshots\shot-lib.ps1' -Out <folder> -Owner <name>
    It loads .claude\tests\ui\smoke-lib.ps1 (Start-SmokePlayer, Stop-SmokePlayer, Find-Ui, Invoke-Ui, Get-PlayerWindow,
    Save-Shot, Get-LogErrors, ...) and adds:
        Log <text>                       append to <Out>\run.txt and print
        Test-Locked                      True while the desktop is locked (LogonUI runs)
        New-PlaylistCopy [name]          the example playlist copied to <Out>\work, sound files by junction
        Save-FreshShot <file>            main window after a 1 px height nudge (a fresh frame, also when locked)
        Save-ShotWithPopups <file>       main window plus every other visible window of the player at its place
        Save-Crop <file> <out> x y w h   a part of a shot, in pixels of the shot
        Load-Skin <name>|default         load NextPlayer\Resources\Skins\<name>.tps through the settings dialog
    No transport button, no real mouse or keyboard.
#>
param([string]$Out = 'C:\Temp\next-player\shots', [string]$Owner = 'wendy')

# Dot-sourced, these parameters live in the caller's script scope, where smoke-lib sets $script:Owner: keep copies
$shotLibOwner = $Owner
$shotLibOut = $Out
. (Join-Path $PSScriptRoot '..\..\tests\ui\smoke-lib.ps1')
$script:Owner = $shotLibOwner
$script:Out = $shotLibOut
New-Item -ItemType Directory -Force $script:Out | Out-Null
$script:Report = Join-Path $script:Out 'run.txt'

Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing -Namespace PlayerShots -Name Native -MemberDefinition @'
public delegate bool EnumProc(System.IntPtr h, System.IntPtr l);
[System.Runtime.InteropServices.DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc cb, System.IntPtr l);
[System.Runtime.InteropServices.DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(System.IntPtr h, out uint pid);
[System.Runtime.InteropServices.DllImport("user32.dll")] public static extern bool IsWindowVisible(System.IntPtr h);
[System.Runtime.InteropServices.DllImport("user32.dll")] public static extern bool GetWindowRect(System.IntPtr h, out RECT r);
[System.Runtime.InteropServices.DllImport("user32.dll")] public static extern bool PrintWindow(System.IntPtr h, System.IntPtr hdc, uint flags);
[System.Runtime.InteropServices.DllImport("user32.dll")] public static extern System.IntPtr SetThreadDpiAwarenessContext(System.IntPtr c);
[System.Runtime.InteropServices.DllImport("user32.dll", CharSet=System.Runtime.InteropServices.CharSet.Unicode)] public static extern System.IntPtr SendMessage(System.IntPtr h, uint m, System.IntPtr w, string l);
[System.Runtime.InteropServices.DllImport("user32.dll")] public static extern System.IntPtr SendMessage(System.IntPtr h, uint m, System.IntPtr w, System.IntPtr l);
[System.Runtime.InteropServices.DllImport("user32.dll")] public static extern System.IntPtr GetDlgItem(System.IntPtr h, int id);
[System.Runtime.InteropServices.DllImport("user32.dll", CharSet=System.Runtime.InteropServices.CharSet.Unicode)] public static extern System.IntPtr FindWindowEx(System.IntPtr p, System.IntPtr after, string cls, string name);
public struct RECT { public int Left, Top, Right, Bottom; }
public static System.Collections.Generic.List<System.IntPtr> Visible(uint pid) {
    var list = new System.Collections.Generic.List<System.IntPtr>();
    EnumWindows((h, l) => { uint p; GetWindowThreadProcessId(h, out p); if (p == pid && IsWindowVisible(h)) list.Add(h); return true; }, System.IntPtr.Zero);
    return list;
}
public static System.Drawing.Bitmap Print(System.IntPtr h) {
    RECT r; GetWindowRect(h, out r);
    var bmp = new System.Drawing.Bitmap(System.Math.Max(1, r.Right - r.Left), System.Math.Max(1, r.Bottom - r.Top));
    using (var g = System.Drawing.Graphics.FromImage(bmp)) { var dc = g.GetHdc(); PrintWindow(h, dc, 2); g.ReleaseHdc(dc); }
    return bmp;
}
'@ -ErrorAction SilentlyContinue
# Rectangles in physical pixels: the player is system-DPI aware, the shots are physical
[PlayerShots.Native]::SetThreadDpiAwarenessContext([IntPtr](-4)) | Out-Null


function Log([string]$s) { Add-Content $script:Report $s; $s }


function Test-Locked { @(Get-Process LogonUI -ErrorAction SilentlyContinue).Count -gt 0 }


function New-PlaylistCopy([string]$Name = 'Shots') {
    # The example playlist under <Out>\work\Playlists beside a junction to its sound files: the relative paths hold
    # and the repository's example is not changed by automatic saves.
    $work = Join-Path $script:Out 'work'
    New-Item -ItemType Directory -Force (Join-Path $work 'Playlists') | Out-Null
    $src = Join-Path $work 'Source files'
    if (-not (Test-Path $src)) { New-Item -ItemType Junction -Path $src -Target (Join-Path $script:Repo 'Examples\Source files') | Out-Null }
    $tpl = Join-Path $work "Playlists\$Name.tpl"
    Copy-Item (Join-Path $script:Repo 'Examples\Playlists\All features example.tpl') $tpl -Force
    $tpl
}


function Save-FreshShot([string]$File) {
    # A locked desktop (and a window that only changes during playback) presents a new frame only after a resize:
    # nudge the height by 1 px, shoot, restore. The nudge closes open pop-ups: use Save-ShotWithPopups for those.
    if (Test-Locked) { Log "shot $File taken while the desktop is locked" | Out-Host }
    $tp = (Get-PlayerWindow).GetCurrentPattern([System.Windows.Automation.TransformPattern]::Pattern)
    $r = (Get-PlayerWindow).Current.BoundingRectangle
    $tp.Resize($r.Width, $r.Height + 1); Start-Sleep -Milliseconds 700
    $tp.Resize($r.Width, $r.Height); Start-Sleep -Milliseconds 900
    Save-Shot $File
}


function Save-ShotWithPopups([string]$File) {
    # PrintWindow (flag 2, full content) of the main window and of every other visible window of the process (pop-up,
    # flyout, tool tip, menu), each drawn at its place relative to the main window. No nudge: it would close them.
    # Returns the number of windows laid in.
    if (Test-Locked) { Log "shot $File taken while the desktop is locked" | Out-Host }
    $procId = [uint32](Get-PlayerPid)
    # Process.MainWindowHandle may name the pop-up while it is open: take the main window from UI Automation
    $main = [IntPtr](Get-PlayerWindow).Current.NativeWindowHandle
    $r = New-Object PlayerShots.Native+RECT
    [PlayerShots.Native]::GetWindowRect($main, [ref]$r) | Out-Null
    $bmp = [PlayerShots.Native]::Print($main)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $others = @([PlayerShots.Native]::Visible($procId) | Where-Object { $_ -ne $main })

    foreach ($h in $others) {
        $o = New-Object PlayerShots.Native+RECT
        [PlayerShots.Native]::GetWindowRect($h, [ref]$o) | Out-Null
        $ob = [PlayerShots.Native]::Print($h)
        $g.DrawImage($ob, $o.Left - $r.Left, $o.Top - $r.Top)
        Log ('  window 0x{0:X}: {1},{2} {3}x{4} px relative to the main window' -f $h.ToInt64(), ($o.Left - $r.Left), ($o.Top - $r.Top), ($o.Right - $o.Left), ($o.Bottom - $o.Top)) | Out-Host
        $ob.Dispose()
    }

    $g.Dispose()
    $bmp.Save($File, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
    $others.Count
}


function Save-Crop([string]$File, [string]$CropFile, [int]$X, [int]$Y, [int]$Width, [int]$Height) {
    $src = [System.Drawing.Bitmap]::FromFile($File)
    try {
        $part = $src.Clone((New-Object System.Drawing.Rectangle $X, $Y, $Width, $Height), $src.PixelFormat)
        $part.Save($CropFile, [System.Drawing.Imaging.ImageFormat]::Png)
        $part.Dispose()
    }
    finally { $src.Dispose() }
}


function Load-Skin([string]$Skin) {
    # Through the settings dialog: "Set default skin", or "Load skin from file" with the common dialog filled by
    # WM_SETTEXT (file name box, control 1148) and confirmed by BM_CLICK on "Open" (control 1). The copy keeps the
    # skin in its own settings: end a run on the default skin.
    if (-not @(Get-PlayerWindowElements | Where-Object { $_.Current.Name -eq 'Settings' }).Count) {
        Invoke-Ui -Tip 'Open settings dialog'; Wait-Window 'Settings'; Start-Sleep 1
    }
    Select-UiItem -Name 'Appearance' -Window 'Settings'; Start-Sleep 1

    if ($Skin -eq 'default') {
        # Disabled while the default is loaded
        if (Test-Enabled -Tip 'Set default skin' -Window 'Settings') { Invoke-Ui -Tip 'Set default skin' -Window 'Settings' }
    }
    else {
        $path = Join-Path $script:Repo "NextPlayer\Resources\Skins\$Skin.tps"
        Invoke-Ui -Tip 'Load skin from file' -Window 'Settings'
        Start-Sleep 3
        $sw = Get-PlayerWindow 'Settings'
        $dlg = @($sw.FindAll($script:Scope::Children, (New-Object System.Windows.Automation.PropertyCondition($script:Ae::ControlTypeProperty, $script:Ct::Window))))
        if ($dlg.Count -eq 0) { $dlg = @(Get-OwnedDialogs) }
        $h = [IntPtr]$dlg[0].Current.NativeWindowHandle
        $combo = [PlayerShots.Native]::GetDlgItem($h, 1148)
        $edit = [PlayerShots.Native]::FindWindowEx([PlayerShots.Native]::FindWindowEx($combo, [IntPtr]::Zero, 'ComboBox', $null), [IntPtr]::Zero, 'Edit', $null)
        if ($edit -eq [IntPtr]::Zero) { $edit = [PlayerShots.Native]::FindWindowEx($combo, [IntPtr]::Zero, 'Edit', $null) }
        [PlayerShots.Native]::SendMessage($edit, 0x000C, [IntPtr]::Zero, $path) | Out-Null
        [PlayerShots.Native]::SendMessage([PlayerShots.Native]::GetDlgItem($h, 1), 0x00F5, [IntPtr]::Zero, [IntPtr]::Zero) | Out-Null
    }

    Start-Sleep 2
    Close-PlayerDialog 'Settings'
    Start-Sleep 1
    Log "skin '$Skin' loaded"
}
