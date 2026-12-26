<#
.SYNOPSIS
    Helpers of the UI smoke tests of NexT Player (dot-sourced by run-smoke.ps1).

.DESCRIPTION
    Start, shot and stop go through .claude/scripts/player.ps1 (start -Copy -Owner $script:Owner; it refuses while
    another recorded player runs). What player.ps1 cannot do is here: refuse to run beside an unrecorded player of
    the copy folder, wait for the loaded playlist, find controls by exact tool tip, name, automation id and type,
    read texts, the message list, the playlist rows and combo box items, select a playlist row or a tab, toggle a
    check box, close a dialog, read the log since the start and the output levels in it (Get-OutputLevels, for a
    player started with -Levels), detect a crash, send a key only while the player is the foreground window. Set
    $script:SmokeExe to start another build (another worktree's NextPlayer.exe), $script:SmokeLevels to a number of
    milliseconds to start with "-Levels -LevelInterval <ms>".
#>

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes, System.Windows.Forms
Add-Type -Namespace SmokeUi -Name Native -MemberDefinition @'
[DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
[DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hWnd);
[DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);
[DllImport("user32.dll")] public static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);
'@

$script:Repo = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$script:Player = Join-Path $script:Repo '.claude\scripts\player.ps1'
$script:Ae = [System.Windows.Automation.AutomationElement]
$script:Scope = [System.Windows.Automation.TreeScope]
$script:Ct = [System.Windows.Automation.ControlType]
$script:StartTime = $null
$script:Owner = 'run-smoke'
$script:SmokeExe = $null
$script:SmokeLevels = 0


#region Process and windows

function Get-PlayerPid {
    # The player recorded by player.ps1 (C:\Temp\next-player\player.json) while it runs.
    $file = 'C:\Temp\next-player\player.json'
    if (-not (Test-Path $file)) { return $null }

    $state = Get-Content $file -Raw | ConvertFrom-Json
    $p = Get-Process -Id $state.Pid -ErrorAction Ignore
    # JSON numbers come back as Int64; UI Automation conditions need the Int32
    if ($p -and $p.ProcessName -eq 'NextPlayer' -and -not $p.HasExited -and $p.StartTime.Ticks -eq $state.ProcessStartTicks) { return [int]$state.Pid }
    $null
}


function Assert-PlayerFree {
    # player.ps1 refuses to start beside the player it recorded; this also refuses beside any other player running
    # from the copy folder (one started by hand or by an older script).
    $busy = @(Get-Process NextPlayer -ErrorAction Ignore | Where-Object { $_.Path -like 'C:\Temp\next-player\run\*' })
    if ($busy.Count -gt 0) {
        throw "A player already runs from the copy folder (process $($busy.Id -join ', ')); another UI run is in progress."
    }
}


function Get-PlayerWindowElements {
    # The top-level windows of the player and the windows they own (settings, print, about, message boxes), which
    # UI Automation lists under their owner, not at the top level.
    $id = Get-PlayerPid
    if (-not $id) { throw 'The player is not running (crashed or stopped).' }

    $cond = New-Object System.Windows.Automation.PropertyCondition($script:Ae::ProcessIdProperty, $id)
    $isWindow = New-Object System.Windows.Automation.PropertyCondition($script:Ae::ControlTypeProperty, $script:Ct::Window)
    $pending = New-Object System.Collections.Queue
    foreach ($w in $script:Ae::RootElement.FindAll($script:Scope::Children, $cond)) { $pending.Enqueue($w) }

    @(while ($pending.Count -gt 0) {
        $w = $pending.Dequeue()
        $w
        foreach ($c in $w.FindAll($script:Scope::Children, $isWindow)) { $pending.Enqueue($c) }
    })
}


function Get-PlayerWindow([string]$Title) {
    # The top-level window of the player whose title is like *$Title* (the main window when empty).
    $all = Get-PlayerWindowElements
    $w = if ($Title) { @($all | Where-Object { $_.Current.Name -like "*$Title*" }) } else { @($all | Where-Object { $_.Current.Name -like '*NexT Player' }) }
    if ($w.Count -ne 1) { throw "Expected one window like '$Title', found $($w.Count)." }
    $w[0]
}


function Wait-Window([string]$Title, [int]$Seconds = 30) {
    Wait-Until -Seconds $Seconds -What "window '$Title'" {
        @(Get-PlayerWindowElements | Where-Object { $_.Current.Name -eq $Title }).Count -eq 1
    } | Out-Null
}


function Close-PlayerDialog([string]$Title) {
    (Get-PlayerWindow $Title).GetCurrentPattern([System.Windows.Automation.WindowPattern]::Pattern).Close()
    Wait-Until -Seconds 10 -What "window '$Title' to close" {
        @(Get-PlayerWindowElements | Where-Object { $_.Current.Name -like "*$Title*" }).Count -eq 0
    } | Out-Null
}

#endregion


#region Finding and reading controls

function New-Cond([hashtable]$Props) {
    $conds = @(New-Object System.Windows.Automation.PropertyCondition($script:Ae::IsOffscreenProperty, $false))
    foreach ($k in $Props.Keys) {
        $prop = switch ($k) {
            'Tip' { $script:Ae::HelpTextProperty }
            'Name' { $script:Ae::NameProperty }
            'Id' { $script:Ae::AutomationIdProperty }
            'Type' { $script:Ae::ControlTypeProperty }
        }
        $value = if ($k -eq 'Type') { $script:Ct::($Props[$k]) } else { $Props[$k] }
        $conds += New-Object System.Windows.Automation.PropertyCondition($prop, $value)
    }

    New-Object System.Windows.Automation.AndCondition($conds)
}


function Find-Ui([string]$Tip, [string]$Name, [string]$Id, [string]$Type, [string]$Window) {
    # On-screen elements matching every given property exactly; the condition is evaluated in the player.
    $props = @{}
    if ($Tip) { $props.Tip = $Tip }
    if ($Name) { $props.Name = $Name }
    if ($Id) { $props.Id = $Id }
    if ($Type) { $props.Type = $Type }

    $cond = New-Cond $props
    @((Get-PlayerWindow $Window).FindAll($script:Scope::Descendants, $cond))
}


function Find-One([string]$Tip, [string]$Name, [string]$Id, [string]$Type, [string]$Window) {
    # Waits up to 3 s: right after a start or a dialog the elements may not be laid out yet (reported off screen).
    $deadline = (Get-Date).AddSeconds(3)

    do {
        $found = Find-Ui -Tip $Tip -Name $Name -Id $Id -Type $Type -Window $Window
        if ($found.Count -eq 1) { break }
        Start-Sleep -Milliseconds 250
    } while ((Get-Date) -lt $deadline)

    if ($found.Count -ne 1) { throw "Expected one element (tip '$Tip', name '$Name', id '$Id', type '$Type'), found $($found.Count)." }
    $found[0]
}


function Get-Texts([string]$Window) {
    # Names of all on-screen texts, in tree order (cached: one call into the player).
    $cr = New-Object System.Windows.Automation.CacheRequest
    $cr.Add($script:Ae::NameProperty); $cr.Add($script:Ae::AutomationIdProperty); $cr.Add($script:Ae::HelpTextProperty)
    $cr.TreeFilter = [System.Windows.Automation.Automation]::RawViewCondition
    $h = $cr.Activate()

    try {
        $cond = New-Cond @{ Type = 'Text' }
        foreach ($e in (Get-PlayerWindow $Window).FindAll($script:Scope::Descendants, $cond)) {
            [pscustomobject]@{ Name = $e.Cached.Name; Id = $e.Cached.AutomationId; Tip = $e.Cached.HelpText }
        }
    }
    finally { $h.Dispose() }
}


function Get-Buttons([string]$Window) {
    $cr = New-Object System.Windows.Automation.CacheRequest
    $cr.Add($script:Ae::NameProperty); $cr.Add($script:Ae::HelpTextProperty); $cr.Add($script:Ae::IsEnabledProperty)
    $h = $cr.Activate()

    try {
        $cond = New-Cond @{ Type = 'Button' }
        foreach ($e in (Get-PlayerWindow $Window).FindAll($script:Scope::Descendants, $cond)) {
            [pscustomobject]@{ Name = $e.Cached.Name; Tip = $e.Cached.HelpText; Enabled = $e.Cached.IsEnabled; Element = $e }
        }
    }
    finally { $h.Dispose() }
}


function Invoke-Ui([string]$Tip, [string]$Name, [string]$Window) {
    # Press the one button with this exact tool tip (and name, when given).
    $e = Find-One -Tip $Tip -Name $Name -Type 'Button' -Window $Window
    if (-not $e.Current.IsEnabled) { throw "Disabled: button '$Tip'." }

    $e.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
}


function Test-Enabled([string]$Tip, [string]$Window) {
    (Find-One -Tip $Tip -Type 'Button' -Window $Window).Current.IsEnabled
}


function Set-Check([string]$Name, [bool]$On, [string]$Window) {
    $p = (Find-One -Name $Name -Type 'CheckBox' -Window $Window).GetCurrentPattern([System.Windows.Automation.TogglePattern]::Pattern)
    if (($p.Current.ToggleState -eq 'On') -ne $On) { $p.Toggle() }
}


function Select-UiItem([string]$Name, [string]$Type = 'TabItem', [string]$Window) {
    (Find-One -Name $Name -Type $Type -Window $Window).GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Select()
}


function Get-ComboInfo([string]$Window) {
    # Every on-screen combo box: tool tip, selected item, all items (the list is opened and closed again).
    # A WinForms combo box (in the report viewer) may lack the patterns: its fields stay empty.
    foreach ($e in (Find-Ui -Type 'ComboBox' -Window $Window)) {
        $p = $null
        $sel = @()
        if ($e.TryGetCurrentPattern([System.Windows.Automation.SelectionPattern]::Pattern, [ref]$p)) { $sel = $p.Current.GetSelection() }
        $itemCond = New-Object System.Windows.Automation.PropertyCondition($script:Ae::ControlTypeProperty, $script:Ct::ListItem)
        $ec = $null

        if ($e.TryGetCurrentPattern([System.Windows.Automation.ExpandCollapsePattern]::Pattern, [ref]$ec)) {
            $ec.Expand()
            Start-Sleep -Milliseconds 400
        }

        $items = @($e.FindAll($script:Scope::Descendants, $itemCond) | ForEach-Object { $_.Current.Name })

        if ($ec) {
            $ec.Collapse()
            Start-Sleep -Milliseconds 200
        }

        [pscustomobject]@{
            Id       = $e.Current.AutomationId
            Tip      = $e.Current.HelpText
            Selected = @($sel | ForEach-Object { $_.Current.Name }) -join ','
            Items    = $items
        }
    }
}


function Get-MessageList {
    $box = Find-One -Id 'PART_Scroller' -Type 'Edit'
    $text = $box.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).Current.Value
    @($text -split "`r?`n" | Where-Object { $_ })
}


function Get-PlaylistRowElements {
    $list = Find-One -Id 'Playlist' -Type 'List'
    $cond = New-Object System.Windows.Automation.PropertyCondition($script:Ae::ControlTypeProperty, $script:Ct::ListItem)
    @($list.FindAll($script:Scope::Children, $cond))
}


function Get-PlaylistRows {
    # Automation names of the rows: a file row is "<name><file name>", a parallel "(n) <name><file name>",
    # a comment "Comment '<text>'".
    @(Get-PlaylistRowElements | ForEach-Object { $_.Current.Name })
}


function Get-PlaylistDurations {
    # The duration texts (mm:ss) of the file rows of the playlist, in list order.
    $list = Find-One -Id 'Playlist' -Type 'List'
    $cond = New-Cond @{ Id = 'textDuration'; Tip = 'Duration (minutes:seconds)'; Type = 'Text' }
    @($list.FindAll($script:Scope::Descendants, $cond) | ForEach-Object { $_.Current.Name })
}


function Select-PlaylistRow([string]$Like) {
    $rows = @(Get-PlaylistRowElements | Where-Object { $_.Current.Name -like $Like })
    if ($rows.Count -ne 1) { throw "Expected one playlist row like '$Like', found $($rows.Count)." }

    $rows[0].GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Select()
    $rows[0].SetFocus()
    $rows[0]
}


function Send-PlayerKey([string]$Keys, $FocusElement) {
    # SendKeys syntax ("{DEL}", " ", "{ENTER}"); sent only while a window of the player is in the foreground, so
    # that no keystroke reaches another application. The element to receive the key is focused after the window
    # was brought to the foreground (a focus set before that is lost when the window is activated).
    $id = Get-PlayerPid
    [SmokeUi.Native]::SetForegroundWindow((Get-Process -Id $id).MainWindowHandle) | Out-Null
    Start-Sleep -Milliseconds 300
    if ($FocusElement) { $FocusElement.SetFocus(); Start-Sleep -Milliseconds 200 }
    $fgPid = [uint32]0
    [SmokeUi.Native]::GetWindowThreadProcessId([SmokeUi.Native]::GetForegroundWindow(), [ref]$fgPid) | Out-Null
    if ($fgPid -ne $id) { throw "The player is not the foreground window; key '$Keys' not sent." }

    [System.Windows.Forms.SendKeys]::SendWait($Keys)
}


function Get-OwnedDialogs {
    # Message boxes and other owned windows: UI Automation lists them under the main window, not at the top level.
    $cond = New-Object System.Windows.Automation.PropertyCondition($script:Ae::ControlTypeProperty, $script:Ct::Window)
    @((Get-PlayerWindow).FindAll($script:Scope::Children, $cond))
}


function Send-PlayerVirtualKey([byte]$Vk, $FocusElement, [switch]$Extended, $Window) {
    # One key press by virtual-key code (0x2E Delete, 0x20 Space, 0x0D Enter), same foreground rule as Send-PlayerKey.
    # -Window: the automation element of the window to activate first (a message box); default the main window.
    $id = Get-PlayerPid
    $hwnd = if ($Window) { [IntPtr]$Window.Current.NativeWindowHandle } else { (Get-Process -Id $id).MainWindowHandle }
    [SmokeUi.Native]::SetForegroundWindow($hwnd) | Out-Null
    Start-Sleep -Milliseconds 300
    if ($FocusElement) { $FocusElement.SetFocus(); Start-Sleep -Milliseconds 200 }
    $fgPid = [uint32]0
    [SmokeUi.Native]::GetWindowThreadProcessId([SmokeUi.Native]::GetForegroundWindow(), [ref]$fgPid) | Out-Null
    if ($fgPid -ne $id) { throw "The player is not the foreground window; key $Vk not sent." }

    $flags = if ($Extended) { 1 } else { 0 }
    [SmokeUi.Native]::keybd_event($Vk, 0, $flags, [UIntPtr]::Zero)
    Start-Sleep -Milliseconds 50
    [SmokeUi.Native]::keybd_event($Vk, 0, $flags -bor 2, [UIntPtr]::Zero)
}

#endregion


#region Player state (main window)

function Get-ClockSeconds {
    $t = (Find-One -Id 'ClockText' -Type 'Text').Current.Name
    [timespan]::Parse($t).TotalSeconds
}


function Get-NowName {
    # The name in the "Now" panel: the first name text after the "Now" label ("No action" when nothing is active).
    $texts = @(Get-Texts)
    $i = [array]::FindIndex([object[]]$texts, [Predicate[object]] { param($x) $x.Name -eq 'Now' -and -not $x.Id })
    if ($i -lt 0) { return $null }

    $hit = @($texts[($i + 1)..($texts.Count - 1)] | Where-Object { $_.Id -eq 'textName' -or $_.Name -eq 'No action' } | Select-Object -First 1)
    $hit[0].Name
}


function Get-NextName {
    # The "Start next action" button carries the next action's name in its tool tip ('' when there is none).
    $b = @(Get-Buttons | Where-Object { $_.Tip -like 'Start next action*' -or $_.Tip -eq 'No next action' })
    if ($b.Count -eq 0) { return $null }
    if ($b[0].Tip -match '^Start next action "(.*)"$') { return $Matches[1] }
    ''
}


function Get-PlayingPositions {
    # The "Playing position" texts (mm:ss) on screen: one per playing action in the playlist, plus the panels.
    @(Find-Ui -Tip 'Playing position (minutes:seconds)' -Type 'Text' | ForEach-Object { $_.Current.Name })
}


function Get-TriggerCount {
    $t = @(Get-Texts | Where-Object { $_.Name -match '^Triggers: \d+' })
    if ($t.Count -eq 0) { return $null }
    [int]($t[0].Name -replace '^Triggers: (\d+).*', '$1')
}


function Get-CacheSize {
    $t = @(Get-Texts | Where-Object { $_.Name -match '^Cache size: ' })
    if ($t.Count -eq 0) { return $null }
    [long]($t[0].Name -replace '[^\d]', '')
}

#endregion


#region Start, stop, log, crash

function Wait-Until([scriptblock]$Condition, [int]$Seconds = 10, [string]$What = 'condition') {
    $deadline = (Get-Date).AddSeconds($Seconds)

    while ((Get-Date) -lt $deadline) {
        $value = & $Condition
        if ($value) { return $value }
        Start-Sleep -Milliseconds 250
    }

    throw "Timed out after $Seconds s waiting for $What."
}


function Start-SmokePlayer([string]$Playlist) {
    Assert-PlayerFree
    $script:StartTime = Get-Date
    $extra = @{}
    if ($script:SmokeExe) { $extra.Exe = $script:SmokeExe }
    if ($script:SmokeLevels -gt 0) { $extra.Levels = $true; $extra.LevelInterval = $script:SmokeLevels }
    $out = & $script:Player start $Playlist -Copy -Owner $script:Owner @extra
    if ($LASTEXITCODE -ne 0) { throw "player.ps1 start failed: $out" }

    $name = [IO.Path]::GetFileNameWithoutExtension($Playlist)
    Wait-Until -Seconds 90 -What "title '$name - NexT Player'" {
        @(Get-PlayerWindowElements | Where-Object { $_.Current.Name -eq "$name - NexT Player" }).Count -eq 1
    } | Out-Null
    Wait-Until -Seconds 30 -What 'the "Loaded playlist" log line' {
        Get-LogSince | Where-Object { $_ -match "Loaded playlist '.*$([regex]::Escape($name))\.tpl'" }
    } | Out-Null
    Wait-Until -Seconds 10 -What 'the tool bar' { (Find-Ui -Tip 'Open settings dialog' -Type 'Button').Count -eq 1 } | Out-Null
}


function Stop-SmokePlayer {
    if (Get-PlayerPid) { $null = & $script:Player stop -Owner $script:Owner }
}


function Get-LogSince([Nullable[datetime]]$Since = $script:StartTime, [Nullable[datetime]]$Until) {
    # Lines of C:\Temp\NextPlayer*.log written since the given time (default: the start of the running player) and
    # up to $Until when given; continuation lines (stack traces) included.
    if (-not $Since) { $Since = (Get-Process -Id (Get-PlayerPid)).StartTime }
    $lines = foreach ($f in (Get-ChildItem 'C:\Temp\NextPlayer*.log' | Sort-Object LastWriteTime)) {
        if ($f.LastWriteTime -lt $Since) { continue }
        Get-Content $f.FullName
    }
    $keep = $false

    foreach ($l in $lines) {
        if ($l -match '^(\d{4}-\d\d-\d\d \d\d:\d\d:\d\d\.\d{3})') {
            $time = [datetime]::ParseExact($Matches[1], 'yyyy-MM-dd HH:mm:ss.fff', $null)
            $keep = $time -ge $Since.AddMilliseconds(-500) -and (-not $Until -or $time -le $Until)
        }

        if ($keep) { $l }
    }
}


function Get-LogErrors([Nullable[datetime]]$Since = $script:StartTime, [Nullable[datetime]]$Until) {
    Get-LogSince $Since $Until | Where-Object { $_ -match '\[(ERR|FTL|WRN)\]|Exception' }
}


function Get-OutputLevels([Nullable[datetime]]$Since = $script:StartTime) {
    # The "Output levels: 1 'Left' 0.5000/0.3536; 2 'Right' 0.0250/0.0177" lines of a player started with
    # "player.ps1 start -Copy -Levels" since the given time: one object per channel and line (Time, Channel, Name,
    # Peak, Rms; 1 = full scale). The lines of one reading share their Time. No line for a while means silence.
    $inv = [Globalization.CultureInfo]::InvariantCulture
    $channel = "(?<n>\d+) '(?<name>.*?)' (?<peak>[0-9.]+|NaN)/(?<rms>[0-9.]+|NaN)(?=; \d+ '|$)"

    foreach ($l in (Get-LogSince $Since)) {
        if ($l -notmatch '^(\d{4}-\d\d-\d\d \d\d:\d\d:\d\d\.\d{3}) .*?\] Output levels: (.*)$') { continue }

        $time = [datetime]::ParseExact($Matches[1], 'yyyy-MM-dd HH:mm:ss.fff', $inv)
        if ($Since -and $time -lt $Since) { continue }

        foreach ($m in [regex]::Matches($Matches[2], $channel)) {
            [pscustomobject]@{
                Time    = $time
                Channel = [int]::Parse($m.Groups['n'].Value, $inv)
                Name    = $m.Groups['name'].Value
                Peak    = [double]::Parse($m.Groups['peak'].Value, $inv)
                Rms     = [double]::Parse($m.Groups['rms'].Value, $inv)
            }
        }
    }
}


function Get-CrashEvents([Nullable[datetime]]$Since = $script:StartTime) {
    Get-WinEvent -FilterHashtable @{ LogName = 'Application'; StartTime = $Since } -ErrorAction Ignore |
        Where-Object { $_.ProviderName -in 'Application Error', '.NET Runtime' -and $_.Message -match 'NextPlayer\.exe' } |
        ForEach-Object { "$($_.TimeCreated.ToString('HH:mm:ss')) $($_.ProviderName): " + (($_.Message -split "`r?`n" | Select-Object -First 4) -join ' ') }
}


function Save-Shot([string]$File, [string]$Window) {
    try {
        if ($Window) { $null = & $script:Player shot $File -Window $Window }
        else { $null = & $script:Player shot $File }
    }
    catch { Write-Warning "Screenshot $File failed: $_" }
}

#endregion
