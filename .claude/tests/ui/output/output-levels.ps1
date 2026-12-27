<#
.SYNOPSIS
    The output level scenarios S9 to S20 of the UI smoke tests; dot-sourced by run-smoke.ps1 after smoke-lib.ps1.

.DESCRIPTION
    Two blocks, each one pass through a playlist in a player of its own:
    - Block 1, S9 to S16: "Output levels.tpl" - A to E (main, parallel, volume and panning effects), then "Reset
      the list"; level lines in <Out>\levels.txt.
    - Block 2, S17 to S20: "Output levels 2.tpl" - F to H (a stereo file, the item's own volume and balance, 3D
      positions; each section one "Next", its parallels start by themselves), then I (pause and resume of a main with
      a parallel); level lines in <Out>\levels2.txt. A playlist of its own because "Reset the list" (S16) makes
      "A main" the next action again, and nothing in the runner can set another one without the focus.
    Use-OutputBlock (called by run-smoke.ps1 for an output scenario) plays the block's list once when it has not run
    yet: Start-OutputBlock copies the playlist with fresh tones (make-tones.ps1) into <Out>\output, starts the player
    on it with "-Copy -Levels" (250 ms), plays it, notes the anchors (the log times of the starts), the press times
    and what the UI showed, takes the screenshots, writes every level line into the block's file and stops the
    player. It then makes that pass the current one ($script:OL), which the scenario bodies (Add-OutputScenarios)
    judge; a selection of them still plays the whole list of its block.
    Rules and numbers: smoke-tests.md, "Output level scenarios". Channel 1 is left, 2 is right.
    The scenario bodies call Assert-True and Set-NotValid of run-smoke.ps1.
#>

$script:OutputDir = $PSScriptRoot
$script:OL = $null
$script:OutputPasses = @{}
$script:Inv = [Globalization.CultureInfo]::InvariantCulture
# Seconds from a press to the start it causes: on a locked desktop a UI Automation press alone takes 2.5 to 6 s
$script:PressWait = 10
# RMS of a sine = peak x this
$script:SineRms = [math]::Sqrt(0.5)

$script:OutputBlocks = @{
    1 = @{ Playlist = 'Output levels.tpl'; Items = 18; LevelFile = 'levels.txt'; Scenarios = 'S9 to S16'; Pass = 'Invoke-OutputPass' }
    2 = @{ Playlist = 'Output levels 2.tpl'; Items = 20; LevelFile = 'levels2.txt'; Scenarios = 'S17 to S20'; Pass = 'Invoke-OutputPass2' }
}

# Sections F to H of "Output levels 2.tpl": one "Next" each, the parallels start 3 s after the item above, every
# item plays 2.5 s with fixed settings. L and R are the expected peaks (smoke-tests.md, S17 to S19), computed with
# the library's own coefficient generators (amplitude 0.7071; the stereo file's right channel 0.3536).
$script:StaticSections = @(
    @{ Id = 'S17'; Key = 'F'; Shot = 'S17-stereo.png'; Items = @(
            @{ Key = 'F1'; Name = 'F stereo centre'; What = 'balance 0'; L = 0.5; R = 0.25 }
            @{ Key = 'F2'; Name = 'F stereo half left'; What = 'balance -0.5'; L = 0.5303; R = 0.1531 }
            @{ Key = 'F3'; Name = 'F stereo left'; What = 'balance -1'; L = 0.5; R = 0 }
            @{ Key = 'F4'; Name = 'F stereo right'; What = 'balance 1'; L = 0; R = 0.25 }) }
    @{ Id = 'S18'; Key = 'G'; Shot = 'S18-volume-balance.png'; Items = @(
            @{ Key = 'G1'; Name = 'G volume 0.8'; What = 'volume 0.8, balance 0'; L = 0.4; R = 0.4 }
            @{ Key = 'G2'; Name = 'G volume 0.2'; What = 'volume 0.2, balance 0'; L = 0.1; R = 0.1 }
            @{ Key = 'G3'; Name = 'G half left'; What = 'balance -0.5'; L = 0.5303; R = 0.3062 }
            @{ Key = 'G4'; Name = 'G half right'; What = 'balance 0.5'; L = 0.3062; R = 0.5303 }
            @{ Key = 'G5'; Name = 'G left'; What = 'balance -1'; L = 0.5; R = 0 }
            @{ Key = 'G6'; Name = 'G right'; What = 'balance 1'; L = 0; R = 0.5 }) }
    @{ Id = 'S19'; Key = 'H'; Shot = 'S19-3d.png'; Items = @(
            @{ Key = 'H1'; Name = 'H at left output'; What = '3D (-1, 0, 0)'; L = 0.7071; R = 0 }
            @{ Key = 'H2'; Name = 'H front right'; What = '3D (0.5, 1, 0)'; L = 0; R = 0.5657 }
            @{ Key = 'H3'; Name = 'H centre'; What = '3D (0, 0, 0)'; L = 0.3536; R = 0.3536 }) }
)


#region Reading the log

function Format-Level([double]$Value) { $Value.ToString('0.0000', $script:Inv) }


function Format-Seconds([double]$Value) { $Value.ToString('0.00', $script:Inv) }


function Get-LogTime([string]$Pattern, [datetime]$Since) {
    # The time of the first log line since $Since that matches $Pattern; $null when there is none.
    foreach ($l in (Get-LogSince $Since)) {
        if ($l -notmatch $Pattern) { continue }
        if ($l -notmatch '^(\d{4}-\d\d-\d\d \d\d:\d\d:\d\d\.\d{3}) ') { continue }

        $t = [datetime]::ParseExact($Matches[1], 'yyyy-MM-dd HH:mm:ss.fff', $script:Inv)
        if ($t -ge $Since) { return $t }
    }

    $null
}


function Get-LogText([string]$Pattern, [datetime]$Since) {
    # The first log line since $Since that matches $Pattern; $null when there is none.
    @(Get-LogSince $Since | Where-Object { $_ -match $Pattern }) | Select-Object -First 1
}


function Wait-LogTime([string]$Pattern, [datetime]$Since, [int]$Seconds) {
    $t = $null
    try { $t = Wait-Until -Seconds $Seconds -What "log: $Pattern" { Get-LogTime $Pattern $Since } }
    catch { throw "No log line '$Pattern' within $Seconds s after $($Since.ToString('HH:mm:ss.fff'))." }
    $t
}


function Get-LevelRows([datetime]$Since) {
    # One row per level line: Time, P1/R1 (left), P2/R2 (right), Names ("1 'Left'; 2 'Right'"), Silent (every peak 0).
    $rows = Get-OutputLevels $Since | Group-Object { $_.Time.Ticks } | ForEach-Object {
        $g = @($_.Group)
        $c1 = @($g | Where-Object Channel -eq 1)
        $c2 = @($g | Where-Object Channel -eq 2)
        [pscustomobject]@{
            Time   = $g[0].Time
            P1     = if ($c1.Count) { $c1[0].Peak } else { [double]::NaN }
            R1     = if ($c1.Count) { $c1[0].Rms } else { [double]::NaN }
            P2     = if ($c2.Count) { $c2[0].Peak } else { [double]::NaN }
            R2     = if ($c2.Count) { $c2[0].Rms } else { [double]::NaN }
            Names  = ($g | ForEach-Object { "$($_.Channel) '$($_.Name)'" }) -join '; '
            Silent = @($g | Where-Object { $_.Peak -ne 0 }).Count -eq 0
        }
    }
    @($rows | Sort-Object Time)
}


function Wait-Clock([datetime]$Time) {
    $wait = ($Time - (Get-Date)).TotalMilliseconds
    if ($wait -gt 0) { Start-Sleep -Milliseconds ([int]$wait) }
}


function Wait-SectionEnd([datetime]$Anchor, [double]$Length) {
    # Waits for the silent line that ends a section (at most 3 s after anchor + length) and returns its time; $null
    # when it does not come ("Next" keeps parallels playing, so the next section must not start before it).
    $from = $Anchor.AddSeconds($Length - 0.25)
    $deadline = $Anchor.AddSeconds($Length + 3)

    while ((Get-Date) -lt $deadline) {
        $end = @(Get-LevelRows $from | Where-Object Silent)
        if ($end.Count -gt 0) { Start-Sleep -Milliseconds 300; return $end[0].Time }
        Start-Sleep -Milliseconds 250
    }

    $null
}

#endregion


#region The pass through the playlist

function Use-OutputBlock([int]$Block, [string]$Out) {
    # Makes the pass of the block the current one ($script:OL), playing it first when it has not run yet; $true when
    # it played it now (a player of its own was started and stopped).
    $new = -not $script:OutputPasses.ContainsKey($Block)
    if ($new) { Start-OutputBlock $Out $Block | Out-Host }
    $script:OL = $script:OutputPasses[$Block]
    $new
}


function Start-OutputBlock([string]$Out, [int]$Block = 1) {
    # Plays the block's playlist once and keeps what the scenarios judge in $script:OutputPasses[$Block].
    $def = $script:OutputBlocks[$Block]
    $folder = Join-Path $Out 'output'
    New-Item -ItemType Directory -Force $folder | Out-Null
    $tpl = Join-Path $folder $def.Playlist
    Copy-Item (Join-Path $script:OutputDir $def.Playlist) $tpl -Force
    Remove-Item "$tpl.bak" -ErrorAction Ignore
    & (Join-Path $script:OutputDir 'make-tones.ps1') -Folder $folder | Out-Null

    $d = [ordered]@{ Block = $Block; Scenarios = $def.Scenarios; Playlist = $tpl; Start = $null; End = $null; Error = $null
        Step = 'start'; Invalid = @(); Press = @{}; T = [ordered]@{}; Ends = @{}; Ui = @{}; Rows = @(); Windows = @{} }
    $script:OL = $d
    $script:OutputPasses[$Block] = $d

    try {
        if (Get-PlayerPid) { Stop-SmokePlayer }
        $script:SmokeLevels = 250
        try { Start-SmokePlayer $tpl } finally { $script:SmokeLevels = 0 }
        $d.Start = $script:StartTime
        & $def.Pass $d $Out
    }
    catch { $d.Error = "$($d.Step): $($_.Exception.Message)" }
    finally {
        $d.End = Get-Date
        if ($d.Start) { $d.Rows = Get-LevelRows $d.Start }
        Stop-SmokePlayer
        Write-LevelFile $d (Join-Path $Out $def.LevelFile)
    }
}


function Test-Environment($d, [datetime]$Since) {
    # The first level line after the load names the playlist's channels (it comes only after the first start); false
    # (and the pass NOT VALID) when it lists others.
    $loaded = if ($d.LoadLine) { $d.LoadLine } else { $Since }
    $d.EnvRow = $null
    try { $d.EnvRow = Wait-Until -Seconds 5 -What 'the first level line after the load' { @(Get-LevelRows $loaded.AddMilliseconds(1)) | Select-Object -First 1 } }
    catch { $d.Invalid += "no level line within 5 s of the first start"; return $false }

    if ($d.EnvRow.Names -eq "1 'Left'; 2 'Right'") { return $true }
    $d.Invalid += "the first level line after the load lists $($d.EnvRow.Names), not 1 'Left'; 2 'Right': the playlist's environment is not in use"
    $false
}


function Invoke-OutputPass($d, [string]$Out) {
    $d.Step = 'S9 load'
    $d.LogLine = Get-LogTime 'Output levels are logged every 250 ms \(peak/rms per physical channel\)\.' $d.Start
    if (-not $d.LogLine) { $d.Invalid += 'no line "Output levels are logged every 250 ms" after the start: the copy runs without -Levels'; return }

    $first = $null
    try { $first = Wait-Until -Seconds 20 -What 'the first level line' { @(Get-LevelRows $d.Start) | Select-Object -First 1 } }
    catch { $d.Invalid += 'no level line within 20 s of the load'; return }

    # The first (silent) line may come before the playlist has loaded and then names the channels of the environment
    # used before; the channels of the playlist show in the first line after the load, that is after the first press.
    $d.FirstRow = $first
    $d.LoadLine = Get-LogTime "Loaded playlist '.*Output levels\.tpl', 18 items\." $d.Start
    Wait-Clock $first.Time.AddSeconds(2.2)
    $d.Ui.NextAtLoad = Get-NextName
    Save-Shot "$Out\S9-loaded.png"

    $d.Step = 'S10 A main'
    $d.Press.A = Get-Date
    Invoke-Ui -Tip 'Start next action "A main"'
    $d.T.A = Wait-LogTime "Started main action 'A main'\." $d.Press.A $script:PressWait
    $loaded = if ($d.LoadLine) { $d.LoadLine } else { $d.T.A }
    $d.EnvRow = $null
    try { $d.EnvRow = Wait-Until -Seconds 5 -What 'the first level line after the load' { @(Get-LevelRows $loaded.AddMilliseconds(1)) | Select-Object -First 1 } }
    catch { $d.Invalid += 'no level line within 5 s of the start of "A main"'; return }

    if ($d.EnvRow.Names -ne "1 'Left'; 2 'Right'") { $d.Invalid += "the first level line after the load lists $($d.EnvRow.Names), not 1 'Left'; 2 'Right': the playlist's environment is not in use"; return }
    Save-Shot "$Out\S10-main.png"

    $d.Step = 'S11 A parallel'
    Wait-Clock $d.T.A.AddSeconds(2)
    $d.Press.Ap = Get-Date
    Invoke-Ui -Tip 'Press to start / stop' -Name '1'
    $d.T.Ap = Wait-LogTime "Started parallel action 'A parallel'\." $d.Press.Ap $script:PressWait
    Save-Shot "$Out\S11-parallel.png"
    $d.Ends.A = Wait-SectionEnd $d.T.A 15
    $d.Ui.NextAfterA = Get-NextName

    $d.Step = 'S12 B main'
    $d.Press.B = Get-Date
    Invoke-Ui -Tip 'Start next action "B main"'
    $d.T.B = Wait-LogTime "Started main action 'B main'\." $d.Press.B $script:PressWait
    Wait-Clock $d.T.B.AddSeconds(4.5)
    Save-Shot "$Out\S12-volume.png"
    $d.Ends.B = Wait-SectionEnd $d.T.B 10

    $d.Step = 'S13 C main'
    $d.Press.C = Get-Date
    Invoke-Ui -Tip 'Start next action "C main"'
    $d.T.C = Wait-LogTime "Started main action 'C main'\." $d.Press.C $script:PressWait
    Wait-Clock $d.T.C.AddSeconds(4.5)
    Save-Shot "$Out\S13-pan.png"
    $d.Ends.C = Wait-SectionEnd $d.T.C 10

    $d.Step = 'S14 D main'
    $d.Press.D = Get-Date
    Invoke-Ui -Tip 'Start next action "D main"'
    $d.T.D = Wait-LogTime "Started main action 'D main'\." $d.Press.D $script:PressWait
    $d.T.Dp = Wait-LogTime "Started parallel action 'D parallel'\." $d.T.D 5
    $d.T.DTrigger = Get-LogTime "Trigger 'D parallel' activated" $d.Press.D
    Wait-Clock $d.T.Dp.AddSeconds(4.5)
    Save-Shot "$Out\S14-parallel-volume.png"
    $d.Ends.D = Wait-SectionEnd $d.T.D 15

    $d.Step = 'S15 E carrier'
    $d.Press.E = Get-Date
    Invoke-Ui -Tip 'Start next action "E carrier"'
    $d.T.E = Wait-LogTime "Started main action 'E carrier'\." $d.Press.E $script:PressWait
    $d.T.Ep = Wait-LogTime "Started parallel action 'E parallel'\." $d.T.E 5
    Wait-Clock $d.T.Ep.AddSeconds(4.5)
    Save-Shot "$Out\S15-parallel-pan.png"

    $d.Step = 'S16 reset'
    Wait-Clock $d.T.Ep.AddSeconds(9.5)
    $d.T.R = Get-Date
    $d.Press.R = $d.T.R
    Invoke-Ui -Tip 'Reset the list'
    # The reset writes no log line; on a locked desktop the press reaches the player about 2.5 s after the call began
    $d.T.RDone = Get-Date
    Wait-Clock $d.T.Ep.AddSeconds(17)
    $d.Ui.NowAfterReset = Get-NowName
    $d.Ui.NextAfterReset = Get-NextName
    $d.Ui.PositionsAfterReset = @(Get-PlayingPositions)
    Save-Shot "$Out\S16-reset.png"
    $d.Step = 'done'
}


function Invoke-OutputPass2($d, [string]$Out) {
    # Block 2: sections F to H (one "Next" each, the parallels start by themselves), then I (pause and resume).
    $d.Step = 'S17 load'
    $d.LogLine = Get-LogTime 'Output levels are logged every 250 ms \(peak/rms per physical channel\)\.' $d.Start
    if (-not $d.LogLine) { $d.Invalid += 'no line "Output levels are logged every 250 ms" after the start: the copy runs without -Levels'; return }

    $d.LoadLine = Get-LogTime "Loaded playlist '.*Output levels 2\.tpl', 20 items\." $d.Start
    $d.Ui.NextAtLoad = Get-NextName

    foreach ($sec in $script:StaticSections) {
        $items = $sec.Items
        $d.Step = "$($sec.Id) $($items[0].Name)"
        $d.Press[$sec.Key] = Get-Date
        Invoke-Ui -Tip "Start next action `"$($items[0].Name)`""
        $since = $d.Press[$sec.Key]

        for ($i = 0; $i -lt $items.Count; $i++) {
            $kind = if ($i -eq 0) { 'main' } else { 'parallel' }
            $wait = if ($i -eq 0) { $script:PressWait } else { 5 }
            $d.T[$items[$i].Key] = Wait-LogTime "Started $kind action '$([regex]::Escape($items[$i].Name))'\." $since $wait
            $since = $d.T[$items[$i].Key]
            if ($sec.Key -eq 'F' -and $i -eq 0 -and -not (Test-Environment $d $since)) { return }
            if ($i -eq 1) { Save-Shot "$Out\$($sec.Shot)" }
        }

        $d.Ends[$sec.Key] = Wait-SectionEnd $since 2.5
    }

    $d.Step = 'S20 I main'
    $d.Press.I = Get-Date
    Invoke-Ui -Tip 'Start next action "I main"'
    $d.T.I = Wait-LogTime "Started main action 'I main'\." $d.Press.I $script:PressWait
    $d.T.Ip = Wait-LogTime "Started parallel action 'I parallel'\." $d.T.I 5

    # The pause must land between tIp + 2.5 and tI + 8.25 s; a press reaches the player at once on an unlocked
    # desktop, 2.3 to 6 s later on a locked one
    $d.Step = 'S20 pause'
    Wait-Clock $d.T.I.AddSeconds(3.5)
    $d.Press.Pause = Get-Date
    Invoke-Ui -Tip 'Pause playback'
    $d.T.Pause = Wait-LogTime 'Playback paused: \d+ action\(s\)\.' $d.Press.Pause $script:PressWait
    $d.PauseLine = Get-LogText 'Playback paused: \d+ action\(s\)\.' $d.Press.Pause
    Wait-Clock $d.T.Pause.AddSeconds(1)
    $d.Ui.ResumeEnabled = Test-Enabled 'Resume playback'
    Save-Shot "$Out\S20-paused.png"

    $d.Step = 'S20 resume'
    Wait-Clock $d.T.Pause.AddSeconds(2.5)
    $d.Press.Resume = Get-Date
    Invoke-Ui -Tip 'Resume playback'
    $d.T.Resume = Wait-LogTime 'Playback resumed: \d+ action\(s\)\.' $d.Press.Resume $script:PressWait
    $d.ResumeLine = Get-LogText 'Playback resumed: \d+ action\(s\)\.' $d.Press.Resume
    # "I main" (14 s) has 14 s minus what it played before the pause left; the log times give that to some tenths
    # of a second, so the wait for its silent line begins 0.75 s early
    $d.Ends.I = Wait-SectionEnd $d.T.Resume (14 - ($d.T.Pause - $d.T.I).TotalSeconds - 0.5)
    $d.Step = 'done'
}


function Write-LevelFile($d, [string]$File) {
    $anchors = @($d.T.GetEnumerator() | Where-Object { $_.Value } | Sort-Object Value)
    $text = @("Output level lines of $($d.Scenarios) since the player start $(if ($d.Start) { $d.Start.ToString('HH:mm:ss.fff') })"
        "Playlist: $($d.Playlist)")
    if ($d.Error) { $text += "Aborted: $($d.Error)" }
    $text += $d.Invalid | ForEach-Object { "Not valid: $_" }
    $text += 'Presses: ' + (($d.Press.GetEnumerator() | Sort-Object Value | ForEach-Object { "$($_.Key) $($_.Value.ToString('HH:mm:ss.fff'))" }) -join ', ')
    $text += 'Anchors: ' + (($anchors | ForEach-Object { "t$($_.Key) $($_.Value.ToString('HH:mm:ss.fff'))" }) -join ', ')
    $text += 'Section ends: ' + (($d.Ends.GetEnumerator() | ForEach-Object { "$($_.Key) $(if ($_.Value) { $_.Value.ToString('HH:mm:ss.fff') } else { 'none' })" }) -join ', ')
    $text += ''

    foreach ($r in $d.Rows) {
        $a = @($anchors | Where-Object { $_.Value -le $r.Time } | Select-Object -Last 1)
        $rel = if ($a.Count) { 't{0} + {1,6}' -f $a[0].Key, (Format-Seconds ($r.Time - $a[0].Value).TotalSeconds) } else { '' }
        $text += '{0}  {1,-12}  L {2}/{3}  R {4}/{5}{6}' -f $r.Time.ToString('HH:mm:ss.fff'), $rel, (Format-Level $r.P1), (Format-Level $r.R1),
            (Format-Level $r.P2), (Format-Level $r.R2), $(if ($r.Names -ne "1 'Left'; 2 'Right'") { "  ($($r.Names))" } else { '' })
    }

    $text | Set-Content $File -Encoding utf8
}

#endregion


#region Judging

function Get-Tolerance([double]$Expected) {
    if ($Expected -eq 0) { return 0.01 }
    0.01 + 0.03 * $Expected
}


function Get-Median([double[]]$Values) {
    $s = @($Values | Sort-Object)
    $n = $s.Count
    if ($n % 2) { return $s[($n - 1) / 2] }
    ($s[$n / 2 - 1] + $s[$n / 2]) / 2
}


function Get-ChannelName([int]$Ch) { if ($Ch -eq 1) { 'left' } else { 'right' } }


function Get-Window([datetime]$Anchor, [double]$From, [double]$To, [string]$What, [switch]$Quiet) {
    # The level rows with From <= t <= To (seconds after the anchor) without the silent ones (a gap of the reader);
    # two silent rows in a row fail, fewer than 2 rows make the scenario NOT VALID (unless -Quiet).
    $rows = @($script:OL.Rows | Where-Object { $t = ($_.Time - $Anchor).TotalSeconds; $t -ge $From -and $t -le $To })
    $gap = $false

    for ($i = 1; $i -lt $rows.Count; $i++) {
        if ($rows[$i].Silent -and $rows[$i - 1].Silent) { $gap = $true }
    }

    if ($gap) { Assert-True $false "${What}: two silent lines in a row inside the window" }
    $kept = @($rows | Where-Object { -not $_.Silent })

    if ($kept.Count -lt 2 -and -not $Quiet) {
        Set-NotValid ("${What}: {0} level line(s) in t {1} to {2} s (reader starved?){3}" -f $kept.Count, $From, $To,
            $(if ($rows.Count) { '; lines at ' + (($rows | ForEach-Object { $_.Time.ToString('HH:mm:ss.fff') }) -join ', ') } else { '' }))
    }

    , $kept
}


function Test-Level([datetime]$Anchor, [double]$From, [double]$To, [int]$Ch, [double]$Peak, $Rms, [string]$What) {
    # Median of the peaks (and of the RMS when $Rms is given) of one channel against the expected value.
    $label = "$What, $(Get-ChannelName $Ch), t $(Format-Seconds $From) to $(Format-Seconds $To)"
    $rows = Get-Window $Anchor $From $To $label
    if ($rows.Count -lt 2) { return }

    $p = Get-Median ($rows | ForEach-Object { $_."P$Ch" })
    $tol = Get-Tolerance $Peak
    Assert-True ([math]::Abs($p - $Peak) -le $tol) "${label}: peak median $(Format-Level $p), expected $(Format-Level $Peak) +- $(Format-Level $tol) ($($rows.Count) lines)"
    if ($null -eq $Rms) { return }

    $r = Get-Median ($rows | ForEach-Object { $_."R$Ch" })
    $tol = Get-Tolerance $Rms
    Assert-True ([math]::Abs($r - $Rms) -le $tol) "${label}: rms median $(Format-Level $r), expected $(Format-Level $Rms) +- $(Format-Level $tol)"
}


function Test-Ramp([datetime]$Anchor, [double]$From, [double]$To, [int]$Ch, [double]$A, [double]$B, [string]$What) {
    # At least 2 lines between the two plateau values (more than the tolerance away from both), in order.
    $label = "$What, $(Get-ChannelName $Ch), t $(Format-Seconds $From) to $(Format-Seconds $To)"
    $rows = Get-Window $Anchor $From $To $label
    if ($rows.Count -lt 2) { return }

    $lo = [math]::Min($A, $B); $hi = [math]::Max($A, $B)
    $mid = @($rows | ForEach-Object { $_."P$Ch" } | Where-Object {
            $_ -gt $lo -and $_ -lt $hi -and [math]::Abs($_ - $A) -gt (Get-Tolerance $A) -and [math]::Abs($_ - $B) -gt (Get-Tolerance $B) })
    $ordered = $true

    for ($i = 1; $i -lt $mid.Count; $i++) {
        $tol = Get-Tolerance $mid[$i - 1]
        if ($A -gt $B -and $mid[$i] -gt $mid[$i - 1] + $tol) { $ordered = $false }
        if ($A -lt $B -and $mid[$i] -lt $mid[$i - 1] - $tol) { $ordered = $false }
    }

    $kind = if ($A -gt $B) { 'falling' } else { 'rising' }
    Assert-True ($mid.Count -ge 2 -and $ordered) ("${label}: $kind ramp $(Format-Level $A) to $(Format-Level $B), {0} line(s) between, {1} ({2})" -f
        $mid.Count, $(if ($ordered) { 'in order' } else { 'NOT in order' }), (($mid | ForEach-Object { Format-Level $_ }) -join ' '))
}


function Test-EveryLine([datetime]$Anchor, [double]$From, [double]$To, [int]$Ch, [double]$Lo, [double]$Hi, [string]$What) {
    # Every peak of the channel within [Lo, Hi].
    $label = "$What, $(Get-ChannelName $Ch), t $(Format-Seconds $From) to $(Format-Seconds $To)"
    $rows = Get-Window $Anchor $From $To $label
    if ($rows.Count -lt 2) { return }

    $peaks = @($rows | ForEach-Object { $_."P$Ch" })
    $out = @($peaks | Where-Object { $_ -lt $Lo -or $_ -gt $Hi })
    Assert-True ($out.Count -eq 0) ("${label}: every peak in $(Format-Level $Lo) to $(Format-Level $Hi) ({0} lines, min {1}, max {2}{3})" -f
        $peaks.Count, (Format-Level ($peaks | Measure-Object -Minimum).Minimum), (Format-Level ($peaks | Measure-Object -Maximum).Maximum),
        $(if ($out.Count) { '; outside: ' + (($out | ForEach-Object { Format-Level $_ }) -join ' ') } else { '' }))
}


function Test-EveryNear([datetime]$Anchor, [double]$From, [double]$To, [int]$Ch, [double]$Expected, [string]$What) {
    $tol = Get-Tolerance $Expected
    Test-EveryLine $Anchor $From $To $Ch ($Expected - $tol) ($Expected + $tol) $What
}


function Test-SectionEnd([datetime]$Anchor, [double]$Length, $Next, [string]$What) {
    # The last line before the next anchor is silent and comes 0.25 s before to 1.5 s after the file's end.
    $until = if ($Next) { $Next } else { $script:OL.End }
    $rows = @($script:OL.Rows | Where-Object { $_.Time -gt $Anchor -and $_.Time -lt $until })

    if ($rows.Count -eq 0) { Assert-True $false "${What}: no level line at all"; return }

    $last = $rows[-1]
    $t = ($last.Time - $Anchor).TotalSeconds
    $ok = $last.Silent -and $t -ge $Length - 0.25 -and $t -le $Length + 1.5
    Assert-True $ok ("${What}: the last line before the next start is {0} at t {1} s (expected silent at {2} to {3})" -f
        $(if ($last.Silent) { 'silent' } else { "not silent (L $(Format-Level $last.P1), R $(Format-Level $last.P2))" }),
        (Format-Seconds $t), (Format-Seconds ($Length - 0.25)), (Format-Seconds ($Length + 1.5)))
}


function Get-WindowMedian([datetime]$Anchor, [double]$From, [double]$To, [int]$Ch) {
    # Median peak of a channel on the lines From <= t <= To (silent lines left out); $null with fewer than 2 lines.
    $rows = Get-Window $Anchor $From $To "median $From to $To" -Quiet
    if ($rows.Count -lt 2) { return $null }
    Get-Median ($rows | ForEach-Object { $_."P$Ch" })
}


function Test-StaticSection($Sec, $Next) {
    # Every item of one of the sections F to H: it starts 3 s after the item above; on the lines 0.75 to 2 s after
    # its start both outputs are at the expected peak and, where not 0, at its RMS (one source plays at a time); the
    # section ends 2.5 s after its last start.
    $d = $script:OL
    $items = $Sec.Items
    if (-not (Assert-Anchors @($items | ForEach-Object { $_.Key }))) { return }
    $first = $d.T[$items[0].Key]
    $delay = ($first - $d.Press[$Sec.Key]).TotalSeconds
    Assert-True ($delay -le $script:PressWait) "log: Started main action '$($items[0].Name)' $(Format-Seconds $delay) s after the press (at most $script:PressWait)"

    for ($i = 0; $i -lt $items.Count; $i++) {
        $it = $items[$i]
        $t = $d.T[$it.Key]

        if ($i -gt 0) {
            # The trigger follows the play position of the item above, which begins with its sound: 0.06 to 0.95 s
            # after its start line (the first start after the load is the slow one)
            $gap = ($t - $d.T[$items[$i - 1].Key]).TotalSeconds
            Assert-True ($gap -ge 2.75 -and $gap -le 4) "log: Started parallel action '$($it.Name)' $(Format-Seconds $gap) s after '$($items[$i - 1].Name)' (3.0 plus the sound's delay: 2.75 to 4.0)"
        }

        foreach ($ch in 1, 2) {
            $peak = if ($ch -eq 1) { $it.L } else { $it.R }
            $rms = if ($peak -gt 0) { [math]::Round($peak * $script:SineRms, 4) } else { $null }
            Test-Level $t 0.75 2 $ch $peak $rms "$($it.Name) ($($it.What))"
        }
    }

    $last = $items[-1]
    Test-SectionEnd $d.T[$last.Key] 2.5 $Next "end of $($Sec.Key) ('$($last.Name)', 2.5 s)"
    $script:Info += "offset t$($items[0].Key) to the first level: $(Format-Seconds (Get-Offset $first)) s"
}


function Get-Offset([datetime]$Anchor, [int]$Ch, [double]$Above = 0) {
    # Seconds from the anchor to its first non-silent level line (with $Ch: the first whose peak on that channel is
    # above $Above, for a parallel that joins a playing main).
    $r = @($script:OL.Rows | Where-Object { $_.Time -gt $Anchor -and -not $_.Silent -and (-not $Ch -or $_."P$Ch" -gt $Above) } | Select-Object -First 1)
    if ($r.Count -eq 0) { return $null }
    ($r[0].Time - $Anchor).TotalSeconds
}


function Assert-Anchors([string[]]$Names) {
    # False (and the scenario NOT VALID or aborted) when the pass did not get as far as these anchors.
    if (-not $script:OL.Start) { Assert-True $false "the player did not start: $($script:OL.Error)"; return $false }
    if ($script:OL.Invalid.Count -gt 0) { $script:OL.Invalid | ForEach-Object { Set-NotValid $_ }; return $false }

    $missing = @($Names | Where-Object { -not $script:OL.T[$_] })
    if ($missing.Count -eq 0) { return $true }

    Assert-True $false "the pass did not reach t$($missing -join ', t')$(if ($script:OL.Error) { ": $($script:OL.Error)" })"
    $false
}


function Get-OutputWindow([string]$Id) {
    # From and until of a scenario in the pass (for its log and crash checks).
    $d = $script:OL
    $bounds = @{ S9 = 'Start', 'A'; S10 = 'A', 'Ap'; S11 = 'Ap', 'B'; S12 = 'B', 'C'; S13 = 'C', 'D'; S14 = 'D', 'E'; S15 = 'E', 'R'; S16 = 'R', 'End'
        S17 = 'Start', 'G'; S18 = 'G', 'H'; S19 = 'H', 'I'; S20 = 'I', 'End' }
    $from = if ($bounds[$Id][0] -eq 'Start') { $d.Start } else { $d.Press[$bounds[$Id][0]] }
    $until = if ($bounds[$Id][1] -eq 'End') { $d.End } else { $d.Press[$bounds[$Id][1]] }
    if (-not $from) { $from = $d.Start }
    if (-not $until) { $until = $d.End }
    $from, $until
}

#endregion


#region Scenarios

function Add-OutputScenarios($Scenarios) {
    $Scenarios.S9 = @{ Output = 1;Title = 'Output: silence before the start'; Body = {
            $d = $script:OL
            if (-not (Assert-Anchors @())) { return }
            Assert-True $true "log: 'Output levels are logged every 250 ms' at $($d.LogLine.ToString('HH:mm:ss.fff'))"
            Assert-True $true "first level line after the load (after the first press) lists $($d.EnvRow.Names)"
            if ($d.LoadLine -and $d.FirstRow.Time -lt $d.LoadLine) { $script:Info += "the first level line ($($d.FirstRow.Time.ToString('HH:mm:ss.fff')), $($d.FirstRow.Names)) came before the playlist was loaded ($($d.LoadLine.ToString('HH:mm:ss.fff')))" }
            $until = if ($d.Press.A) { $d.Press.A } else { $d.End }
            $before = @($d.Rows | Where-Object { $_.Time -lt $until })
            Assert-True (@($before | Where-Object { -not $_.Silent }).Count -eq 0) "every level line before the first press is silent ($($before.Count) line(s))"
            $soon = @($before | Where-Object { $_.Time -gt $d.FirstRow.Time -and $_.Time -le $d.FirstRow.Time.AddSeconds(2) })
            Assert-True ($soon.Count -eq 0) "no new line for 2 s after the first ($($soon.Count))"
            Assert-True ($d.Ui.NextAtLoad -eq 'A main') "next action 'A main' (found '$($d.Ui.NextAtLoad)')"
        }
    }

    $Scenarios.S10 = @{ Output = 1;Title = 'Output: main playback (A main)'; Body = {
            $d = $script:OL
            if (-not (Assert-Anchors 'A')) { return }
            $delay = ($d.T.A - $d.Press.A).TotalSeconds
            Assert-True ($delay -le $script:PressWait) "log: Started main action 'A main' $(Format-Seconds $delay) s after the press (at most $script:PressWait)"
            $to = if ($d.T.Ap) { ($d.T.Ap - $d.T.A).TotalSeconds - 0.5 } else { 14.5 }
            Test-Level $d.T.A 0.75 $to 1 0.25 0.1768 'A main alone'
            Test-Level $d.T.A 0.75 $to 2 0.25 0.1768 'A main alone'
            $script:Info += "offset tA to the first level: $(Format-Seconds (Get-Offset $d.T.A)) s"
        }
    }

    $Scenarios.S11 = @{ Output = 1;Title = 'Output: parallel playback (A parallel, button 1)'; Body = {
            $d = $script:OL
            if (-not (Assert-Anchors 'A', 'Ap')) { return }
            $late = ($d.T.Ap - $d.T.A).TotalSeconds
            $delay = ($d.T.Ap - $d.Press.Ap).TotalSeconds
            Assert-True ($delay -le $script:PressWait) "log: Started parallel action 'A parallel' $(Format-Seconds $delay) s after the press (at most $script:PressWait), tA + $(Format-Seconds $late) s"
            if ($late + 2.75 -ge 14.5) { Set-NotValid "button 1 pressed too late (tAp = tA + $(Format-Seconds $late) s)"; return }
            Test-Level $d.T.Ap 0.75 1.5 1 0.5 $null 'A parallel plays'
            Test-Level $d.T.Ap 0.75 1.5 2 0.25 $null 'A parallel plays'
            Test-Level $d.T.Ap 2.75 (14.5 - $late) 1 0.25 0.1768 'A parallel ended'
            Test-Level $d.T.Ap 2.75 (14.5 - $late) 2 0.25 0.1768 'A parallel ended'
            Test-SectionEnd $d.T.A 15 $d.T.B 'end of A'
            Assert-True ($d.Ui.NextAfterA -eq 'B main') "after A: next action 'B main' (found '$($d.Ui.NextAfterA)')"
            $script:Info += "offset tAp to the first line with the parallel (left above 0.3): $(Format-Seconds (Get-Offset $d.T.Ap 1 0.3)) s"
        }
    }

    $Scenarios.S12 = @{ Output = 1;Title = 'Output: volume effect on the main (B)'; Body = {
            $d = $script:OL
            if (-not (Assert-Anchors 'B')) { return }
            foreach ($ch in 1, 2) {
                Test-Level $d.T.B 0.75 1.5 $ch 0.5 0.3536 'B volume 1'
                Test-Ramp $d.T.B 2 4.5 $ch 0.5 0.125 'B falling'
                Test-Level $d.T.B 4.75 5.5 $ch 0.125 0.0884 'B volume 0.25'
                Test-Ramp $d.T.B 6 8.5 $ch 0.125 0.5 'B rising'
                Test-Level $d.T.B 8.75 9.5 $ch 0.5 0.3536 'B volume 1 again'
            }

            # On the ramps the two outputs may take a volume step one buffer apart: one effect step (0.0281 peak) allowed
            $rows = Get-Window $d.T.B 0.75 9.5 'B left = right'
            $uneq = @($rows | Where-Object {
                    $t = ($_.Time - $d.T.B).TotalSeconds
                    $ramp = ($t -ge 2 -and $t -le 4.5) -or ($t -ge 6 -and $t -le 8.5)
                    [math]::Abs($_.P1 - $_.P2) -gt (Get-Tolerance ([math]::Max($_.P1, $_.P2))) + $(if ($ramp) { 0.03 } else { 0 }) })
            $maxDiff = ($rows | ForEach-Object { [math]::Abs($_.P1 - $_.P2) } | Measure-Object -Maximum).Maximum
            Assert-True ($uneq.Count -eq 0) "B: left and right equal on every line t 0.75 to 9.5, on the ramps within one effect step more ($($rows.Count) lines, $($uneq.Count) unequal, largest difference $(Format-Level $maxDiff))"
            foreach ($at in 3, 7) {
                $near = @($d.Rows | Sort-Object { [math]::Abs(($_.Time - $d.T.B).TotalSeconds - $at) } | Select-Object -First 1)
                if ($near.Count) { $script:Info += "B line nearest t $at s (volume 0.625: 0.3125): t $(Format-Seconds ($near[0].Time - $d.T.B).TotalSeconds) L $(Format-Level $near[0].P1) R $(Format-Level $near[0].P2)" }
            }

            Test-SectionEnd $d.T.B 10 $d.T.C 'end of B'
            $script:Info += "offset tB to the first level: $(Format-Seconds (Get-Offset $d.T.B)) s"
        }
    }

    $Scenarios.S13 = @{ Output = 1;Title = 'Output: panning effect on the main (C)'; Body = {
            $d = $script:OL
            if (-not (Assert-Anchors 'C')) { return }
            Test-Level $d.T.C 0.75 1.5 1 0.5 0.3536 'C hard left'
            Test-Level $d.T.C 0.75 1.5 2 0 $null 'C hard left'
            Test-EveryLine $d.T.C 2 4.5 1 0.475 0.556 'C to the centre'
            Test-Ramp $d.T.C 2 4.5 2 0 0.5 'C to the centre'
            Test-Level $d.T.C 4.75 5.5 1 0.5 0.3536 'C centre'
            Test-Level $d.T.C 4.75 5.5 2 0.5 0.3536 'C centre'
            Test-Ramp $d.T.C 6 8.5 1 0.5 0 'C to hard right'
            Test-EveryLine $d.T.C 6 8.5 2 0.475 0.556 'C to hard right'
            Test-Level $d.T.C 8.75 9.5 1 0 $null 'C hard right'
            Test-Level $d.T.C 8.75 9.5 2 0.5 0.3536 'C hard right'

            $ratio = {
                param($From, $To)
                $rows = Get-Window $d.T.C $From $To "C ratio $From" -Quiet
                if ($rows.Count -lt 2) { return $null }
                , @((Get-Median ($rows | ForEach-Object P1)), (Get-Median ($rows | ForEach-Object P2)))
            }
            $s = & $ratio 0.75 1.5; $m = & $ratio 4.75 5.5; $e = & $ratio 8.75 9.5
            if ($s) { Assert-True ($s[1] -le 0.02 * $s[0]) "C start: right $(Format-Level $s[1]) at most 2 % of left $(Format-Level $s[0])" }
            if ($m) { Assert-True ([math]::Abs($m[0] - $m[1]) -le 0.05 * [math]::Max($m[0], $m[1])) "C middle: left $(Format-Level $m[0]) and right $(Format-Level $m[1]) equal within 5 %" }
            if ($e) { Assert-True ($e[0] -le 0.02 * $e[1]) "C end: left $(Format-Level $e[0]) at most 2 % of right $(Format-Level $e[1])" }
            Test-SectionEnd $d.T.C 10 $d.T.D 'end of C'
            $script:Info += "offset tC to the first level: $(Format-Seconds (Get-Offset $d.T.C)) s"
        }
    }

    $Scenarios.S14 = @{ Output = 1;Title = 'Output: volume effect on the parallel (D)'; Body = {
            $d = $script:OL
            if (-not (Assert-Anchors 'D', 'Dp')) { return }
            Assert-True ($null -ne $d.T.DTrigger) "log: Trigger 'D parallel' activated$(if ($d.T.DTrigger) { ' at ' + $d.T.DTrigger.ToString('HH:mm:ss.fff') })"
            $gap = ($d.T.Dp - $d.T.D).TotalSeconds
            Assert-True ([math]::Abs($gap - 2) -le 0.5) "tDp - tD = $(Format-Seconds $gap) s (expected 2.0 +- 0.5)"
            Test-Level $d.T.D 0.75 ($gap - 0.5) 1 0 $null 'D main alone'
            Test-Level $d.T.D 0.75 ($gap - 0.5) 2 0.5 0.3536 'D main alone'
            Test-Level $d.T.Dp 0.75 1.5 1 0.5 $null 'D parallel volume 1'
            Test-Ramp $d.T.Dp 2 4.5 1 0.5 0.125 'D parallel falling'
            Test-Level $d.T.Dp 4.75 5.5 1 0.125 $null 'D parallel volume 0.25'
            Test-Ramp $d.T.Dp 6 8.5 1 0.125 0.5 'D parallel rising'
            Test-Level $d.T.Dp 8.75 9.5 1 0.5 $null 'D parallel volume 1 again'
            Test-Level $d.T.Dp 10.75 (14.5 - $gap) 1 0 $null 'D parallel ended'
            Test-Level $d.T.Dp 10.75 (14.5 - $gap) 2 0.5 0.3536 'D parallel ended'
            Test-EveryNear $d.T.D 0.75 14.5 2 0.5 'D main untouched by the effect'
            Test-SectionEnd $d.T.D 15 $d.T.E 'end of D'
            $script:Info += "offset tD to the first level: $(Format-Seconds (Get-Offset $d.T.D)) s; tDp to the parallel (left above 0.01): $(Format-Seconds (Get-Offset $d.T.Dp 1 0.01)) s"
        }
    }

    $Scenarios.S15 = @{ Output = 1;Title = 'Output: panning effect on the parallel (E)'; Body = {
            $d = $script:OL
            if (-not (Assert-Anchors 'E', 'Ep')) { return }
            $gap = ($d.T.Ep - $d.T.E).TotalSeconds
            Assert-True ([math]::Abs($gap - 1) -le 0.5) "tEp - tE = $(Format-Seconds $gap) s (expected 1.0 +- 0.5)"
            # Up to tEp only: a line covers the 250 ms before it, so one written just after tEp holds the parallel's start
            $loud = @($d.Rows | Where-Object { $_.Time -ge $d.T.E -and $_.Time -lt $d.T.Ep -and ($_.P1 -gt 0.01 -or $_.P2 -gt 0.01) })
            Assert-True ($loud.Count -eq 0) "no line above 0.01 from tE to tEp (the carrier is silence; $($loud.Count) found)"
            Test-Level $d.T.Ep 0.75 1.5 1 0.5 $null 'E hard left'
            Test-Level $d.T.Ep 0.75 1.5 2 0 $null 'E hard left'
            Test-EveryLine $d.T.Ep 2 4.5 1 0.475 0.556 'E to the centre'
            Test-Ramp $d.T.Ep 2 4.5 2 0 0.5 'E to the centre'
            Test-Level $d.T.Ep 4.75 5.5 1 0.5 $null 'E centre'
            Test-Level $d.T.Ep 4.75 5.5 2 0.5 $null 'E centre'
            Test-Ramp $d.T.Ep 6 8.5 1 0.5 0 'E to hard right'
            Test-EveryLine $d.T.Ep 6 8.5 2 0.475 0.556 'E to hard right'
            Test-Level $d.T.Ep 8.75 9.5 1 0 $null 'E hard right'
            Test-Level $d.T.Ep 8.75 9.5 2 0.5 $null 'E hard right'
            $script:Info += "offset tEp to the first level: $(Format-Seconds (Get-Offset $d.T.Ep)) s"
        }
    }

    $Scenarios.S16 = @{ Output = 1;Title = 'Output: silence after "Reset the list"'; Body = {
            $d = $script:OL
            if (-not (Assert-Anchors 'Ep', 'R')) { return }
            $r = ($d.T.R - $d.T.Ep).TotalSeconds
            Assert-True ($r -ge 9.5 -and $r -le 12) "reset pressed at tEp + $(Format-Seconds $r) s (9.5 to 12)"
            $done = if ($d.T.RDone) { $d.T.RDone } else { $d.T.R }
            $script:Info += "the reset press took $(Format-Seconds ($done - $d.T.R).TotalSeconds) s (UI Automation)"
            $silent = @($d.Rows | Where-Object { $_.Time -gt $d.T.R -and $_.Silent } | Select-Object -First 1)
            $at = if ($silent.Count) { ($silent[0].Time - $done).TotalSeconds } else { $null }
            Assert-True ($null -ne $at -and $at -lt 1.5) "a silent line within 1.5 s after the reset press returned ($(if ($null -ne $at) { (Format-Seconds $at) + ' s; tR + ' + (Format-Seconds ($silent[0].Time - $d.T.R).TotalSeconds) + ' s' } else { 'none' }))"
            if ($silent.Count) {
                $after = @($d.Rows | Where-Object { $_.Time -gt $silent[0].Time -and $_.Time -le $d.T.Ep.AddSeconds(16.5) })
                Assert-True ($after.Count -eq 0) "no line after it until tEp + 16.5 s ($($after.Count) found: the reset stopped the parallel)"
            }

            Assert-True ($d.Ui.NowAfterReset -eq 'No action') "Now panel 'No action' (found '$($d.Ui.NowAfterReset)')"
            Assert-True ($d.Ui.NextAfterReset -eq 'A main') "next action 'A main' (found '$($d.Ui.NextAfterReset)')"
            Assert-True ($d.Ui.PositionsAfterReset.Count -eq 0) "no playing position on screen ($($d.Ui.PositionsAfterReset -join ','))"
        }
    }

    $Scenarios.S17 = @{ Output = 2; Title = 'Output: a stereo file at four balances (F)'; Body = {
            $d = $script:OL
            if (-not (Assert-Anchors @())) { return }
            Assert-True ($null -ne $d.LoadLine) "log: Loaded playlist '...Output levels 2.tpl', 20 items.$(if ($d.LoadLine) { ' at ' + $d.LoadLine.ToString('HH:mm:ss.fff') })"
            Assert-True ($d.Ui.NextAtLoad -eq 'F stereo centre') "next action at the load 'F stereo centre' (found '$($d.Ui.NextAtLoad)')"
            Assert-True $true "first level line after the load (after the first press) lists $($d.EnvRow.Names)"
            Test-StaticSection $script:StaticSections[0] $d.T.G1
            # The rule: each channel of the file keeps to its own output; a fold-down at balance -1 would lift the left
            $l = Get-WindowMedian $d.T.F3 0.75 2 1; $c = Get-WindowMedian $d.T.F1 0.75 2 1
            if ($null -ne $l -and $null -ne $c) { $script:Info += "left output at balance -1 $(Format-Level $l), at balance 0 $(Format-Level $c): the file's right channel is dropped, not moved to the left" }
        }
    }

    $Scenarios.S18 = @{ Output = 2; Title = 'Output: item volume and balance of a mono file (G)'; Body = {
            if (-not (Assert-Anchors @())) { return }
            Test-StaticSection $script:StaticSections[1] $script:OL.T.H1
        }
    }

    $Scenarios.S19 = @{ Output = 2; Title = 'Output: 3D positions (H)'; Body = {
            $d = $script:OL
            if (-not (Assert-Anchors @())) { return }
            Test-StaticSection $script:StaticSections[2] $d.T.I
            # Relations: the centre 6 dB below a source at an output; 1.118 m away (front right) 1.9 dB below
            $at = Get-WindowMedian $d.T.H1 0.75 2 1
            $centre = @((Get-WindowMedian $d.T.H3 0.75 2 1), (Get-WindowMedian $d.T.H3 0.75 2 2))
            $front = Get-WindowMedian $d.T.H2 0.75 2 2
            $db = { param($a, $b) Format-Seconds (20 * [math]::Log10($a / $b)) }

            if ($at -gt 0 -and $centre[0] -gt 0 -and $centre[1] -gt 0) {
                foreach ($ch in 0, 1) {
                    Assert-True ([math]::Abs($centre[$ch] / $at - 0.5) -le 0.05) "centre $(Get-ChannelName ($ch + 1)) $(Format-Level $centre[$ch]) is $(& $db $centre[$ch] $at) dB against $(Format-Level $at) at the left output (expected -6.02 dB, ratio 0.5 +- 0.05)"
                }
            }

            if ($at -gt 0 -and $front -gt 0) {
                Assert-True ([math]::Abs($front / $at - 0.8) -le 0.05) "front right $(Format-Level $front) is $(& $db $front $at) dB against $(Format-Level $at) at the left output (expected -1.94 dB, ratio 0.8 +- 0.05: 1.118 m instead of 1 m)"
            }
        }
    }

    $Scenarios.S20 = @{ Output = 2; Title = 'Output: pause and resume of a main with a parallel (I)'; Body = {
            $d = $script:OL
            if (-not (Assert-Anchors 'I', 'Ip', 'Pause', 'Resume')) { return }
            $delay = ($d.T.I - $d.Press.I).TotalSeconds
            Assert-True ($delay -le $script:PressWait) "log: Started main action 'I main' $(Format-Seconds $delay) s after the press (at most $script:PressWait)"
            $gap = ($d.T.Ip - $d.T.I).TotalSeconds
            Assert-True ([math]::Abs($gap - 1) -le 0.5) "tIp - tI = $(Format-Seconds $gap) s (expected 1.0 +- 0.5)"
            $pm = ($d.T.Pause - $d.T.I).TotalSeconds
            $pp = ($d.T.Pause - $d.T.Ip).TotalSeconds
            $paused = ($d.T.Resume - $d.T.Pause).TotalSeconds
            $script:Info += "played before the pause (log times): I main $(Format-Seconds $pm) s, I parallel $(Format-Seconds $pp) s; paused $(Format-Seconds $paused) s; pause press took $(Format-Seconds ($d.T.Pause - $d.Press.Pause).TotalSeconds) s, resume press $(Format-Seconds ($d.T.Resume - $d.Press.Resume).TotalSeconds) s"
            # A restart must lie at least 1 s outside the bounds of the position checks below: pp >= 2.5
            if ($pm -gt 8.25 -or $pp -lt 2.5) { Set-NotValid "paused at tI + $(Format-Seconds $pm) s, tIp + $(Format-Seconds $pp) s: needs tIp + 2.5 to tI + 8.25 s"; return }

            $count = { param($Line) if ($Line -match ': (\d+) action\(s\)') { [int]$Matches[1] } else { -1 } }
            Assert-True ((& $count $d.PauseLine) -eq 2) "log: 'Playback paused: 2 action(s).' (found '$($d.PauseLine -replace '^.*?\] ', '')')"
            Assert-True ([bool]$d.Ui.ResumeEnabled) '"Resume playback" enabled while paused'
            Test-Level $d.T.Ip 0.75 ($pp - 0.1) 1 0.5 $null 'I parallel before the pause'
            Test-Level $d.T.Ip 0.75 ($pp - 0.1) 2 0.5 $null 'I main before the pause'

            # Silent at once, and silent until the resume
            $silent = @($d.Rows | Where-Object { $_.Time -gt $d.T.Pause -and $_.Silent } | Select-Object -First 1)
            $at = if ($silent.Count) { ($silent[0].Time - $d.T.Pause).TotalSeconds } else { $null }
            Assert-True ($null -ne $at -and $at -le 1) "a silent line within 1 s after the pause log line ($(if ($null -ne $at) { 'tPause + ' + (Format-Seconds $at) + ' s' } else { 'none' }))"

            if ($silent.Count) {
                $loud = @($d.Rows | Where-Object { $_.Time -gt $silent[0].Time -and $_.Time -le $d.T.Resume -and -not $_.Silent })
                Assert-True ($loud.Count -eq 0) "no line with sound after it until the resume log line, $(Format-Seconds ($d.T.Resume - $silent[0].Time).TotalSeconds) s later ($($loud.Count) found)"
            }

            Assert-True ((& $count $d.ResumeLine) -eq 2) "log: 'Playback resumed: 2 action(s).' (found '$($d.ResumeLine -replace '^.*?\] ', '')')"

            # After the resume: both where they stopped, so the step and the ends come after what was left to play
            $step = 10 - $pm; $endP = 10 - $pp; $endM = 14 - $pm
            Test-Level $d.T.Resume 0.75 ([math]::Min($step, $endP) - 0.5) 1 0.5 $null 'I parallel after the resume'
            Test-Level $d.T.Resume 0.75 ($step - 0.5) 2 0.5 $null 'I main after the resume, before its step'
            Test-Level $d.T.Resume ($step + 0.75) ($endM - 0.5) 2 0.25 $null 'I main after its step'

            $after = @($d.Rows | Where-Object { ($_.Time - $d.T.Resume).TotalSeconds -ge 0.75 -and -not $_.Silent })
            $seen = {
                param($Rows, $Expected, $Restart, [string]$What)
                $t = if ($Rows.Count) { ($Rows[0].Time - $d.T.Resume).TotalSeconds } else { $null }
                $ok = $null -ne $t -and $t -ge $Expected - 0.75 -and $t -le $Expected + 1.5
                Assert-True $ok ("{0} at tResume + {1} s: expected {2} -0.75/+1.5 (it went on where it stopped; a restart would give {3})" -f
                    $What, $(if ($null -ne $t) { Format-Seconds $t } else { 'never' }), (Format-Seconds $Expected), (Format-Seconds $Restart))
            }
            & $seen @($after | Where-Object { $_.P2 -lt 0.375 }) $step 10 "I main's step (right peak below 0.375)"
            & $seen @($after | Where-Object { $_.P1 -le 0.01 }) $endP 10 "I parallel's end (left peak at most 0.01)"

            $rows = @($d.Rows | Where-Object { $_.Time -gt $d.T.Resume })
            $last = if ($rows.Count) { $rows[-1] } else { $null }
            $tl = if ($last) { ($last.Time - $d.T.Resume).TotalSeconds } else { $null }
            $ok = $last -and $last.Silent -and $tl -ge $endM - 0.75 -and $tl -le $endM + 1.5
            Assert-True $ok ("end of I main: the last line is {0} at tResume + {1} s (expected silent at {2} -0.75/+1.5; a restart would end at 14.00)" -f
                $(if (-not $last) { 'missing' } elseif ($last.Silent) { 'silent' } else { "not silent (L $(Format-Level $last.P1), R $(Format-Level $last.P2))" }),
                $(if ($null -ne $tl) { Format-Seconds $tl } else { '-' }), (Format-Seconds $endM))
            $script:Info += "offset tResume to the first level: $(Format-Seconds (Get-Offset $d.T.Resume)) s"
        }
    }
}

#endregion
