<#
.SYNOPSIS
    Win32 and UI Automation checks of the player's windows: owner, taskbar button, modality, moving, the window at
    its minimum width. Read-only Win32 calls and UI Automation only; no transport button, no real mouse or keyboard.

.DESCRIPTION
    Dot-source it (Windows PowerShell 5.1: powershell.exe -NoProfile -STA -File <script>):
        . 'C:\Dev\next-player\.claude\skills\window-check\window-lib.ps1' -Out <folder> -Owner <name>
    It loads ..\player-screenshots\shot-lib.ps1 (and through it .claude\tests\ui\smoke-lib.ps1) and adds:
        Get-ProcessWindows               visible top-level Win32 windows of the player (owned ones included)
        Get-HwndTitle / Get-HwndInfo     title; owner, WS_EX_APPWINDOW, tool window, taskbar button, enabled, rect
        Find-WindowHwnd <title>          the one visible window of the player with this title
        Wait-NewHwnd <before>            the first titled window that was not in the list before
        Move-UiWindow <hwnd> x y         TransformPattern.Move (physical px)
        Close-Hwnd <hwnd>                WindowPattern.Close and wait until it is hidden
        Get-WindowDpiScale [hwnd]        1.25 at 125 %
        Get-ElementRects [-Window t]     on-screen elements with a tool tip or name: rectangle in DIP, window relative
        Get-OverflowingElements          those whose right or bottom edge passes the window's client area
#>
param([string]$Out = 'C:\Temp\next-player\window-check', [string]$Owner = 'wendy')

. (Join-Path $PSScriptRoot '..\player-screenshots\shot-lib.ps1') -Out $Out -Owner $Owner

Add-Type -Namespace WindowCheck -Name Native -MemberDefinition @'
[DllImport("user32.dll")] public static extern IntPtr GetWindow(IntPtr h, uint cmd);
[DllImport("user32.dll", EntryPoint="GetWindowLongW")] public static extern int GetWindowLong(IntPtr h, int index);
[DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
[DllImport("user32.dll")] public static extern bool IsWindowEnabled(IntPtr h);
[DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
[DllImport("user32.dll")] public static extern bool GetClientRect(IntPtr h, out RECT r);
[DllImport("user32.dll")] public static extern bool ClientToScreen(IntPtr h, ref POINT p);
[DllImport("user32.dll")] public static extern uint GetDpiForWindow(IntPtr h);
[DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern int GetWindowText(IntPtr h, System.Text.StringBuilder s, int n);
[DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc cb, IntPtr l);
[DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
[DllImport("user32.dll")] public static extern IntPtr SetProcessDpiAwarenessContext(IntPtr v);
public delegate bool EnumProc(IntPtr h, IntPtr l);
[StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
[StructLayout(LayoutKind.Sequential)] public struct POINT { public int X, Y; }
'@ -ErrorAction SilentlyContinue
# Physical pixels everywhere (rectangles of UI Automation and Win32 alike)
[WindowCheck.Native]::SetProcessDpiAwarenessContext([IntPtr](-4)) | Out-Null


function Get-HwndTitle([IntPtr]$h) {
    if ($h -eq [IntPtr]::Zero) { return '' }
    $sb = New-Object System.Text.StringBuilder 256
    [WindowCheck.Native]::GetWindowText($h, $sb, 256) | Out-Null
    $sb.ToString()
}


function Get-ProcessWindows {
    $id = [uint32](Get-PlayerPid)
    $list = New-Object System.Collections.Generic.List[IntPtr]
    $cb = [WindowCheck.Native+EnumProc] {
        param($h, $l)
        $p = [uint32]0
        [WindowCheck.Native]::GetWindowThreadProcessId($h, [ref]$p) | Out-Null
        if ($p -eq $id -and [WindowCheck.Native]::IsWindowVisible($h)) { $list.Add($h) }
        $true
    }
    [WindowCheck.Native]::EnumWindows($cb, [IntPtr]::Zero) | Out-Null
    $list
}


function Get-HwndInfo([IntPtr]$h) {
    $ex = [WindowCheck.Native]::GetWindowLong($h, -20)
    $owner = [WindowCheck.Native]::GetWindow($h, 4)
    $r = New-Object WindowCheck.Native+RECT
    [WindowCheck.Native]::GetWindowRect($h, [ref]$r) | Out-Null
    $app = ($ex -band 0x40000) -ne 0
    $tool = ($ex -band 0x80) -ne 0
    # Taskbar button: WS_EX_APPWINDOW, or an unowned window that is not a tool window
    $taskbar = $app -or (($owner -eq [IntPtr]::Zero) -and -not $tool)
    [pscustomobject]@{
        Title = Get-HwndTitle $h; Hwnd = ('0x{0:X}' -f $h.ToInt64()); Owner = ('0x{0:X}' -f $owner.ToInt64())
        OwnerTitle = Get-HwndTitle $owner; AppWindow = $app; ToolWindow = $tool; Taskbar = $taskbar
        Enabled = [WindowCheck.Native]::IsWindowEnabled($h); Rect = "$($r.Left),$($r.Top) $($r.Right - $r.Left)x$($r.Bottom - $r.Top)"
    }
}


function Find-WindowHwnd([string]$Title) {
    $h = @(Get-ProcessWindows | Where-Object { (Get-HwndTitle $_) -eq $Title })
    if ($h.Count -ne 1) { throw "Expected one window '$Title', found $($h.Count)." }
    $h[0]
}


function Wait-NewHwnd([IntPtr[]]$Before, [int]$Seconds = 20) {
    $deadline = (Get-Date).AddSeconds($Seconds)
    while ((Get-Date) -lt $deadline) {
        $new = @(Get-ProcessWindows | Where-Object { $Before -notcontains $_ -and (Get-HwndTitle $_) })
        if ($new.Count -ge 1) { Start-Sleep -Milliseconds 800; return $new[0] }
        Start-Sleep -Milliseconds 250
    }
    throw 'No new window appeared.'
}


function Get-UiWindow([IntPtr]$h) { [System.Windows.Automation.AutomationElement]::FromHandle($h) }


function Move-UiWindow([IntPtr]$h, [double]$X, [double]$Y) {
    $e = Get-UiWindow $h
    $tp = $e.GetCurrentPattern([System.Windows.Automation.TransformPattern]::Pattern)
    if (-not $tp.Current.CanMove) { throw "'$(Get-HwndTitle $h)' cannot be moved" }
    $tp.Move($X, $Y)
    Start-Sleep -Milliseconds 500
    $e.Current.BoundingRectangle
}


function Close-Hwnd([IntPtr]$h) {
    $t = Get-HwndTitle $h
    (Get-UiWindow $h).GetCurrentPattern([System.Windows.Automation.WindowPattern]::Pattern).Close()
    Wait-Until -Seconds 10 -What "'$t' to close" { -not [WindowCheck.Native]::IsWindowVisible($h) } | Out-Null
    Log "[$t] closed"
}


function Get-WindowDpiScale([IntPtr]$h = [IntPtr]::Zero) {
    if ($h -eq [IntPtr]::Zero) { $h = [IntPtr](Get-PlayerWindow).Current.NativeWindowHandle }
    [WindowCheck.Native]::GetDpiForWindow($h) / 96.0
}


function Get-ClientRect([IntPtr]$h) {
    # The client area in screen pixels (inside the window frame)
    $c = New-Object WindowCheck.Native+RECT
    [WindowCheck.Native]::GetClientRect($h, [ref]$c) | Out-Null
    $p = New-Object WindowCheck.Native+POINT
    [WindowCheck.Native]::ClientToScreen($h, [ref]$p) | Out-Null
    [pscustomobject]@{ Left = $p.X; Top = $p.Y; Right = $p.X + $c.Right; Bottom = $p.Y + $c.Bottom }
}


function Get-ElementRects([string]$Window) {
    # Every on-screen element with a tool tip or a name: kind, name, tool tip, rectangle in DIP relative to the
    # window's client area (Right / Bottom = distance of the far edge from the client's left / top).
    $w = if ($Window) { Get-PlayerWindow $Window } else { Get-PlayerWindow }
    $h = [IntPtr]$w.Current.NativeWindowHandle
    $s = Get-WindowDpiScale $h
    $c = Get-ClientRect $h
    $cond = New-Object System.Windows.Automation.PropertyCondition($script:Ae::IsOffscreenProperty, $false)

    foreach ($e in $w.FindAll($script:Scope::Descendants, $cond)) {
        $cur = $e.Current
        if (-not $cur.HelpText -and -not $cur.Name) { continue }
        $r = $cur.BoundingRectangle
        if ($r.IsEmpty) { continue }
        [pscustomobject]@{
            Kind = $cur.ControlType.ProgrammaticName -replace 'ControlType\.', ''; Name = $cur.Name; Tip = $cur.HelpText
            X = [Math]::Round(($r.Left - $c.Left) / $s, 1); Y = [Math]::Round(($r.Top - $c.Top) / $s, 1)
            Right = [Math]::Round(($r.Right - $c.Left) / $s, 1); Bottom = [Math]::Round(($r.Bottom - $c.Top) / $s, 1)
            ClientWidth = [Math]::Round(($c.Right - $c.Left) / $s, 1); ClientHeight = [Math]::Round(($c.Bottom - $c.Top) / $s, 1)
        }
    }
}


function Get-OverflowingElements([string]$Window, [double]$Tolerance = 0.5, [switch]$Vertical) {
    # Elements whose right edge passes the window's client area. -Vertical checks the bottom edge too, but the rows
    # below a scroll viewport then show up as well (UI Automation reports them in full, not as off-screen).
    @(Get-ElementRects $Window | Where-Object {
        $_.Right -gt $_.ClientWidth + $Tolerance -or ($Vertical -and $_.Bottom -gt $_.ClientHeight + $Tolerance) })
}
