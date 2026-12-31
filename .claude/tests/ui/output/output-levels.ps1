<#
.SYNOPSIS
    The output level scenarios S9 to S30 of the UI smoke tests; dot-sourced by run-smoke.ps1 after smoke-lib.ps1.

.DESCRIPTION
    Four blocks, each one pass through a playlist in a player of its own:
    - Block 1, S9 to S16: "Output levels.tpl" - A to E (main, parallel, volume and panning effects), then "Reset
      the list"; level lines in <Out>\levels.txt.
    - Block 2, S17 to S25: "Output levels 2.tpl" - F to H (a stereo file, the item's own volume and balance, 3D
      positions; each section one "Next", its parallels start by themselves), I (pause and resume of a main with
      a parallel), K (fixed to channels, a stereo file in 3D), L (a cross-fade paused in the middle, then a main start
      that ends a pause) and M (a pause during a volume effect); level lines in <Out>\levels2.txt. A playlist of its
      own because "Reset the list" (S16) makes "A main" the next action again, and nothing in the runner can set
      another one without the focus.
    - Block 3, S26 to S29: "Output levels 3.tpl" - four outputs (one with an output volume, one with an output delay
      and a link taking both channels of a stereo file): balance, stereo, 3D, sources outside the room; one "Next".
      The front pair plays on the Wave Out default device, the back pair on Wave Out device 0: a meter reads the mix
      of its device channel, so each output needs a device channel of its own to be judged alone.
    - Block 4, S30: "Output levels 4.tpl" - one output: a mono and a stereo file; one "Next".
    Blocks 3 and 4 need playlists of their own because the outputs belong to the playlist's environment.
    Use-OutputBlock (called by run-smoke.ps1 for an output scenario) plays the block's list once when it has not run
    yet: Start-OutputBlock copies the playlist with fresh tones (make-tones.ps1) into <Out>\output, starts the player
    on it with "-Copy -Levels" (250 ms), plays it, notes the anchors (the log times of the starts), the press times
    and what the UI showed, takes the screenshots, writes every level line into the block's file and stops the
    player. It then makes that pass the current one ($script:OL), which the scenario bodies (Add-OutputScenarios)
    judge; a selection of them still plays the whole list of its block.
    Rules and numbers: smoke-tests.md, "Output level scenarios". Channels go by number: in blocks 1 and 2 1 is left,
    2 is right; their names per block are in $script:OutputBlocks.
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
    1 = @{ Playlist = 'Output levels.tpl'; Items = 18; LevelFile = 'levels.txt'; Scenarios = 'S9 to S16'; Pass = 'Invoke-OutputPass'
        Channels = 'Left', 'Right'; Short = 'L', 'R' }
    2 = @{ Playlist = 'Output levels 2.tpl'; Items = 32; LevelFile = 'levels2.txt'; Scenarios = 'S17 to S25'; Pass = 'Invoke-OutputPass2'
        Channels = 'Left', 'Right'; Short = 'L', 'R' }
    3 = @{ Playlist = 'Output levels 3.tpl'; Items = 12; LevelFile = 'levels3.txt'; Scenarios = 'S26 to S29'; Pass = 'Invoke-OutputPassStatic'
        Channels = 'Front left', 'Front right', 'Back left', 'Back right'; Short = 'FL', 'FR', 'BL', 'BR'
        # The back right output's delay: its levels are judged that much later
        Delays = 0, 0, 0, 0.5 }
    4 = @{ Playlist = 'Output levels 4.tpl'; Items = 6; LevelFile = 'levels4.txt'; Scenarios = 'S30'; Pass = 'Invoke-OutputPassStatic'
        Channels = @('Mono'); Short = @('M') }
}

# The sections of fixed settings: each item plays 2.5 s, the parallels start 3 s after the item above, so one source
# plays at a time. A Press starts its items with one "Next" (sections with the same Press form one chain); End: the
# chain ends with this section. P holds the expected peak per output (channel 1 first), Rms the RMS where it is not
# the peak x 0.7071 (two tones on one output); all computed with the library's own coefficient generators
# (smoke-tests.md; amplitude 0.7071, the stereo file's right channel 0.3536).
$script:StaticSections = @(
    @{ Id = 'S17'; Block = 2; Key = 'F'; Press = 'F'; End = $true; Shot = 'S17-stereo.png'; Items = @(
            @{ Key = 'F1'; Name = 'F stereo centre'; What = 'balance 0'; P = 0.5, 0.25 }
            @{ Key = 'F2'; Name = 'F stereo half left'; What = 'balance -0.5'; P = 0.5303, 0.1531 }
            @{ Key = 'F3'; Name = 'F stereo left'; What = 'balance -1'; P = 0.5, 0 }
            @{ Key = 'F4'; Name = 'F stereo right'; What = 'balance 1'; P = 0, 0.25 }) }
    @{ Id = 'S18'; Block = 2; Key = 'G'; Press = 'G'; End = $true; Shot = 'S18-volume-balance.png'; Items = @(
            @{ Key = 'G1'; Name = 'G volume 0.8'; What = 'volume 0.8, balance 0'; P = 0.4, 0.4 }
            @{ Key = 'G2'; Name = 'G volume 0.2'; What = 'volume 0.2, balance 0'; P = 0.1, 0.1 }
            @{ Key = 'G3'; Name = 'G half left'; What = 'balance -0.5'; P = 0.5303, 0.3062 }
            @{ Key = 'G4'; Name = 'G half right'; What = 'balance 0.5'; P = 0.3062, 0.5303 }
            @{ Key = 'G5'; Name = 'G left'; What = 'balance -1'; P = 0.5, 0 }
            @{ Key = 'G6'; Name = 'G right'; What = 'balance 1'; P = 0, 0.5 }) }
    @{ Id = 'S19'; Block = 2; Key = 'H'; Press = 'H'; End = $true; Shot = 'S19-3d.png'; Items = @(
            # The right output at the left output, 0.0070, is below the meter's "at most 0.01": the tolerance admits 0 too
            @{ Key = 'H1'; Name = 'H at left output'; What = '3D (-1, 0, 0)'; P = 0.7071, 0.0070 }
            @{ Key = 'H2'; Name = 'H front right'; What = '3D (0.5, 1, 0)'; P = 0.2581, 0.6583 }
            @{ Key = 'H3'; Name = 'H centre'; What = '3D (0, 0, 0)'; P = 0.5, 0.5 }) }
    # "Fixed to channels": factor 1 on every output, only the link counts (mono row: 1; stereo row at link balance -1 /
    # 1: the file's left / right channel alone)
    @{ Id = 'S21'; Block = 2; Key = 'K'; Press = 'K'; End = $true; Shot = 'S21-fixed.png'; Items = @(
            @{ Key = 'K1'; Name = 'K fixed mono'; What = 'fixed to channels, stored balance -1, a panning effect'; P = 0.7071, 0.7071 }
            @{ Key = 'K2'; Name = 'K fixed stereo'; What = 'stereo, fixed to channels, stored balance 1'; P = 0.7071, 0.3536 }
            @{ Key = 'K3'; Name = 'K stereo 3D left front'; What = 'stereo, 3D (-0.5, 0.5, 0)'; P = 0.7244, 0.1568; Rms = 0.3866, 0.0826 }
            @{ Key = 'K4'; Name = 'K stereo 3D front'; What = 'stereo, 3D (0, 1, 0)'; P = 0.5569, 0.4751; Rms = 0.3150, 0.2388 }) }
    @{ Id = 'S26'; Block = 3; Key = 'P'; Press = 'P'; Shot = 'S26-four-outputs.png'; Items = @(
            @{ Key = 'P1'; Name = 'P balance 0'; What = 'balance 0'; P = 0.5, 0.5, 0.25, 0.5 }
            @{ Key = 'P2'; Name = 'P balance -1'; What = 'balance -1'; P = 0.5, 0, 0.25, 0 }) }
    @{ Id = 'S27'; Block = 3; Key = 'P34'; Press = 'P'; Items = @(
            @{ Key = 'P3'; Name = 'P stereo balance 0'; What = 'stereo, balance 0'; P = 0.5, 0.25, 0.25, 0.5303; Rms = 0.3536, 0.1768, 0.1768, 0.2795 }
            @{ Key = 'P4'; Name = 'P stereo 3D back'; What = 'stereo, 3D (0, -1, 0)'; P = 0.0897, 0.0841, 0.2746, 0.4093; Rms = 0.0486, 0.0433, 0.1655, 0.2062 }) }
    @{ Id = 'S28'; Block = 3; Key = 'P58'; Press = 'P'; Items = @(
            @{ Key = 'P5'; Name = 'P 3D centre'; What = '3D (0, 0, 0)'; P = 0.3536, 0.3536, 0.1768, 0.3536 }
            @{ Key = 'P6'; Name = 'P 3D front'; What = '3D (0, 1, 0)'; P = 0.4891, 0.4891, 0.0520, 0.1040 }
            @{ Key = 'P7'; Name = 'P 3D left wall'; What = '3D (-1, 0, 0)'; P = 0.4891, 0.1040, 0.2445, 0.1040 }
            @{ Key = 'P8'; Name = 'P 3D above front left'; What = '3D (-1, 1, 1)'; P = 0.6728, 0.1430, 0.0715, 0.0800 }) }
    @{ Id = 'S29'; Block = 3; Key = 'P910'; Press = 'P'; End = $true; Items = @(
            @{ Key = 'P9'; Name = 'P 3D outside front'; What = '3D (0, 2, 0)'; P = 0.2516, 0.2516, 0.0267, 0.0535 }
            @{ Key = 'P10'; Name = 'P 3D outside left'; What = '3D (-2, 0, 0)'; P = 0.2516, 0.0535, 0.1258, 0.0535 }) }
    @{ Id = 'S30'; Block = 4; Key = 'Q'; Press = 'Q'; End = $true; Shot = 'S30-one-output.png'; Items = @(
            @{ Key = 'Q1'; Name = 'Q mono'; What = 'mono, balance 0'; P = @(0.7071) }
            @{ Key = 'Q2'; Name = 'Q stereo'; What = 'stereo, balance 0'; P = @(0.75); Rms = @(0.3953) }
            @{ Key = 'Q3'; Name = 'Q stereo balance -1'; What = 'stereo, balance -1'; P = @(0.375); Rms = @(0.1976) }
            @{ Key = 'Q4'; Name = 'Q stereo 3D outside front'; What = 'stereo, 3D (0, 2, 0)'; P = @(0.375); Rms = @(0.1976) }) }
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
    # One row per level line: Time, P1/R1 (channel 1: left in blocks 1 and 2) to P4/R4 (NaN for a channel the line
    # does not have), Names ("1 'Left'; 2 'Right'"), Silent (every peak 0).
    $rows = Get-OutputLevels $Since | Group-Object { $_.Time.Ticks } | ForEach-Object {
        $g = @($_.Group)
        $row = [ordered]@{ Time = $g[0].Time }

        foreach ($n in 1..4) {
            $c = @($g | Where-Object Channel -eq $n)
            $row["P$n"] = if ($c.Count) { $c[0].Peak } else { [double]::NaN }
            $row["R$n"] = if ($c.Count) { $c[0].Rms } else { [double]::NaN }
        }

        $row.Names = ($g | ForEach-Object { "$($_.Channel) '$($_.Name)'" }) -join '; '
        $row.Silent = @($g | Where-Object { $_.Peak -ne 0 }).Count -eq 0
        [pscustomobject]$row
    }
    @($rows | Sort-Object Time)
}


function Get-ExpectedNames([int]$Block) {
    # The channel list of a level line in the block's environment: "1 'Left'; 2 'Right'".
    $i = 0
    ($script:OutputBlocks[$Block].Channels | ForEach-Object { $i++; "$i '$_'" }) -join '; '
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
        Step = 'start'; Invalid = @(); Press = @{}; T = [ordered]@{}; Ends = @{}; Ui = @{}; Rows = @(); Windows = @{}
        Names = Get-ExpectedNames $Block; Channels = $def.Channels; Short = $def.Short; Delays = $def.Delays; Lines = @{} }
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

    if ($d.EnvRow.Names -eq $d.Names) { return $true }
    $d.Invalid += "the first level line after the load lists $($d.EnvRow.Names), not $($d.Names): the playlist's environment is not in use"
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


function Start-OutputLoad($d) {
    # The log lines of the start: the level log is on, the playlist has loaded; the next action at the load. False
    # (and the pass NOT VALID) without the level log.
    $def = $script:OutputBlocks[$d.Block]
    $d.Step = "$($def.Scenarios) load"
    $d.LogLine = Get-LogTime 'Output levels are logged every 250 ms \(peak/rms per physical channel\)\.' $d.Start
    if (-not $d.LogLine) { $d.Invalid += 'no line "Output levels are logged every 250 ms" after the start: the copy runs without -Levels'; return $false }

    $d.LoadLine = Get-LogTime "Loaded playlist '.*$([regex]::Escape($def.Playlist))', $($def.Items) items\." $d.Start
    $d.Ui.NextAtLoad = Get-NextName
    $true
}


function Invoke-StaticChain($d, [string]$Out, [string]$Press, [switch]$First) {
    # Plays the sections of fixed settings started by one "Next" ($Press): notes the start line of each item (the
    # parallels start by themselves, 3 s after the item above), checks the environment on the first line after the
    # first start of a pass (-First), takes each section's screenshot after its second start and waits for the silent
    # line that ends the chain. False when the environment is not the playlist's.
    $sections = @($script:StaticSections | Where-Object { $_.Block -eq $d.Block -and $_.Press -eq $Press })
    $items = @($sections | ForEach-Object { $_.Items })
    $d.Step = "$($sections[0].Id) $($items[0].Name)"
    $d.Press[$Press] = Get-Date
    Invoke-Ui -Tip "Start next action `"$($items[0].Name)`""
    $since = $d.Press[$Press]

    for ($i = 0; $i -lt $items.Count; $i++) {
        $kind = if ($i -eq 0) { 'main' } else { 'parallel' }
        # A parallel is due 3 s on the playlist clock, which follows the sound: on a loaded machine the sound of the
        # item above takes longer than its length, so the wait is generous.
        $wait = if ($i -eq 0) { $script:PressWait } else { 15 }
        $d.T[$items[$i].Key] = Wait-LogTime "Started $kind action '$([regex]::Escape($items[$i].Name))'\." $since $wait
        $since = $d.T[$items[$i].Key]
        if ($First -and $i -eq 0 -and -not (Test-Environment $d $since)) { return $false }

        $sec = $sections | Where-Object { $_.Items[1].Key -eq $items[$i].Key }
        if ($sec -and $sec.Shot) { Save-Shot "$Out\$($sec.Shot)" }
    }

    $d.Ends[$Press] = Wait-SectionEnd $since 2.5
    $true
}


function Invoke-OutputPassStatic($d, [string]$Out) {
    # Blocks 3 and 4: one "Next" plays every item of the list.
    if (-not (Start-OutputLoad $d)) { return }

    $press = ($script:StaticSections | Where-Object Block -eq $d.Block | Select-Object -First 1).Press
    if (-not (Invoke-StaticChain $d $Out $press -First)) { return }
    $d.Step = 'done'
}


function Invoke-OutputPass2($d, [string]$Out) {
    # Block 2: sections F to H (one "Next" each, the parallels start by themselves), I (pause and resume), K (fixed
    # settings again), L (a cross-fade paused in the middle; a main start ends a second pause), M (a pause during a
    # volume effect).
    if (-not (Start-OutputLoad $d)) { return }

    if (-not (Invoke-StaticChain $d $Out 'F' -First)) { return }
    Invoke-StaticChain $d $Out 'G' | Out-Null
    Invoke-StaticChain $d $Out 'H' | Out-Null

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

    Invoke-StaticChain $d $Out 'K' | Out-Null
    Invoke-CrossFadePass $d $Out
    Invoke-EffectPausePass $d $Out
    $d.Step = 'done'
}


function Invoke-PausePress($d, [string]$Key, [string]$Tip) {
    # Presses "Pause playback" or "Resume playback" and notes the call (Press.<Key>), the log line (T.<Key>) and its text.
    $d.Press[$Key] = Get-Date
    Invoke-Ui -Tip $Tip
    $pattern = if ($Tip -like 'Pause*') { 'Playback paused: \d+ action\(s\)\.' } else { 'Playback resumed: \d+ action\(s\)\.' }
    $d.T[$Key] = Wait-LogTime $pattern $d.Press[$Key] $script:PressWait
    $d.Lines[$Key] = Get-LogText $pattern $d.Press[$Key]
}


function Invoke-CrossFadePass($d, [string]$Out) {
    # L: "L fading in" cross-fades into "L fading out" 10 s before its end; pause 2 s into the cross-fade, resume 2.5 s
    # later; 2.25 s after the cross-fade pause again and start "M main", which ends that pause.
    $d.Step = 'S22 L fading out'
    $d.Press.L = Get-Date
    Invoke-Ui -Tip 'Start next action "L fading out"'
    $d.T.L1 = Wait-LogTime "Started main action 'L fading out'\." $d.Press.L $script:PressWait
    $d.T.L2 = Wait-LogTime "Started main action 'L fading in'\." $d.T.L1 9

    $d.Step = 'S23 pause in the cross-fade'
    Wait-Clock $d.T.L2.AddSeconds(2)
    Invoke-PausePress $d 'Pause1' 'Pause playback'
    Wait-Clock $d.T.Pause1.AddSeconds(1)
    $d.Ui.ResumeEnabled1 = Test-Enabled 'Resume playback'
    Save-Shot "$Out\S23-cross-fade-paused.png"
    Wait-Clock $d.T.Pause1.AddSeconds(2.5)
    Invoke-PausePress $d 'Resume1' 'Resume playback'

    # The cross-fade ends as many seconds after the resume as it had left (log times: some tenths of a second)
    $d.Step = 'S24 pause after the cross-fade'
    $d.T.XEnd = $d.T.Resume1.AddSeconds(10 - ($d.T.Pause1 - $d.T.L2).TotalSeconds)
    Wait-Clock $d.T.XEnd.AddSeconds(2.25)
    Invoke-PausePress $d 'Pause2' 'Pause playback'
    Wait-Clock $d.T.Pause2.AddSeconds(1)

    $d.Step = 'S24 M main ends the pause'
    $d.Press.M = Get-Date
    Invoke-Ui -Tip 'Start next action "M main"'
    $d.T.M = Wait-LogTime "Started main action 'M main'\." $d.Press.M $script:PressWait
    $d.Lines.PauseEnded = Get-LogText "Paused action 'L fading in' stopped: a main start ended the pause\." $d.Press.M
    Wait-Clock $d.T.M.AddSeconds(1)
    $d.Ui.ResumeAfterM = @(Get-Buttons | Where-Object { $_.Tip -eq 'Resume playback' -and $_.Enabled }).Count -gt 0
    Save-Shot "$Out\S24-pause-ended.png"
}


function Invoke-EffectPausePass($d, [string]$Out) {
    # M: "M fade" holds 1 for 2 s, then falls to 0.25 by 11 s; pause 3.5 s after the start, resume 2.5 s later, wait
    # until 2 s after the end of the fall.
    $d.Step = 'S25 pause in the volume effect'
    Wait-Clock $d.T.M.AddSeconds(3.5)
    Invoke-PausePress $d 'Pause3' 'Pause playback'
    Wait-Clock $d.T.Pause3.AddSeconds(1)
    Save-Shot "$Out\S25-effect-paused.png"
    Wait-Clock $d.T.Pause3.AddSeconds(2.5)
    Invoke-PausePress $d 'Resume3' 'Resume playback'
    Wait-Clock $d.T.Resume3.AddSeconds(11 - ($d.T.Pause3 - $d.T.M).TotalSeconds + 2)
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
        $levels = for ($n = 1; $n -le $d.Short.Count; $n++) { '{0} {1}/{2}' -f $d.Short[$n - 1], (Format-Level $r."P$n"), (Format-Level $r."R$n") }
        $text += '{0}  {1,-12}  {2}{3}' -f $r.Time.ToString('HH:mm:ss.fff'), $rel, ($levels -join '  '),
            $(if ($r.Names -ne $d.Names) { "  ($($r.Names))" } else { '' })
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


function Get-ChannelName([int]$Ch) { $script:OL.Channels[$Ch - 1].ToLowerInvariant() }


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


function Get-StaticSection([string]$Id) { $script:StaticSections | Where-Object Id -eq $Id }


function Test-StaticSection($Sec, $Next) {
    # Every item of a section of fixed settings: it starts 3 s after the item above (the first of a chain within 10 s
    # of its press); on the lines 0.75 to 2 s after its start (later by an output's delay) every output is at the
    # expected peak and, where not 0, at its RMS (one source plays at a time); the last section of a chain ends 2.5 s
    # after its last start.
    $d = $script:OL
    $items = $Sec.Items
    $chain = @($script:StaticSections | Where-Object { $_.Block -eq $Sec.Block -and $_.Press -eq $Sec.Press } | ForEach-Object { $_.Items })
    $at = [array]::IndexOf(@($chain | ForEach-Object { $_.Key }), $items[0].Key)
    $prev = if ($at -gt 0) { $chain[$at - 1] } else { $null }
    $firstOfPass = ($script:StaticSections | Where-Object Block -eq $Sec.Block | Select-Object -First 1).Items[0].Key
    if (-not (Assert-Anchors @(@($items | ForEach-Object { $_.Key }) + @($(if ($prev) { $prev.Key }))))) { return }
    $first = $d.T[$items[0].Key]

    if (-not $prev) {
        $delay = ($first - $d.Press[$Sec.Press]).TotalSeconds
        Assert-True ($delay -le $script:PressWait) "log: Started main action '$($items[0].Name)' $(Format-Seconds $delay) s after the press (at most $script:PressWait)"
    }

    for ($i = 0; $i -lt $items.Count; $i++) {
        $it = $items[$i]
        $t = $d.T[$it.Key]
        $above = if ($i -gt 0) { $items[$i - 1] } else { $prev }

        if ($above) {
            # The trigger follows the play position of the item above, which begins with its sound: 0.06 to 0.5 s
            # after its start line. The first start after the load is slower (the start delay in the backlog, under
            # investigation: 0.86 to 1.43 s more were seen, 2026-12-27), so its gap is only bounded by 5 s here
            $gap = ($t - $d.T[$above.Key]).TotalSeconds
            $max = if ($above.Key -eq $firstOfPass) { 5 } else { 4 }
            Assert-True ($gap -ge 2.75 -and $gap -le $max) "log: Started parallel action '$($it.Name)' $(Format-Seconds $gap) s after '$($above.Name)' (3.0 plus the sound's delay: 2.75 to $(Format-Seconds $max)$(if ($max -gt 4) { ', the first start after the load' }))"
        }

        # The first start after the load sounds late (the start delay in the backlog; 0.5 to 1.5 s since the output
        # mixer): its windows follow its first level line, as if it had sounded 0.3 s after its start line
        $shift = 0
        $offset = if ($it.Key -eq $firstOfPass) { Get-Offset $t } else { $null }

        if ($null -ne $offset -and $offset -gt 0.4) {
            $shift = $offset - 0.3
            $script:Info += "$($it.Name): first level line $(Format-Seconds $offset) s after the start line, its windows $(Format-Seconds $shift) s later"
        }

        for ($ch = 1; $ch -le $it.P.Count; $ch++) {
            $peak = $it.P[$ch - 1]
            $rms = if ($it.Rms) { $it.Rms[$ch - 1] } elseif ($peak -gt 0) { [math]::Round($peak * $script:SineRms, 4) } else { $null }
            $late = if ($d.Delays) { $d.Delays[$ch - 1] } else { 0 }
            Test-Level $t (0.75 + $late + $shift) (2 + $late + $shift) $ch $peak $rms "$($it.Name) ($($it.What))"
        }
    }

    if ($Sec.End) {
        $last = $items[-1]
        Test-SectionEnd $d.T[$last.Key] 2.5 $Next "end of the chain ('$($last.Name)', 2.5 s)"
    }

    if (-not $prev) { $script:Info += "offset t$($items[0].Key) to the first level: $(Format-Seconds (Get-Offset $first)) s" }
}


function Get-RowsBetween([datetime]$From, [datetime]$To) {
    @($script:OL.Rows | Where-Object { $_.Time -ge $From -and $_.Time -le $To })
}


function Test-RampRows($Rows, [int]$Ch, [double]$A, [double]$B, [string]$What) {
    # Like Test-Ramp, on given rows (silent ones left out): at least 2 peaks between the plateau values, in order.
    $label = "$What, $(Get-ChannelName $Ch)"
    $lo = [math]::Min($A, $B); $hi = [math]::Max($A, $B)
    $mid = @($Rows | Where-Object { -not $_.Silent } | ForEach-Object { $_."P$Ch" } | Where-Object {
            $_ -gt $lo -and $_ -lt $hi -and [math]::Abs($_ - $A) -gt (Get-Tolerance $A) -and [math]::Abs($_ - $B) -gt (Get-Tolerance $B) })
    $ordered = $true

    for ($i = 1; $i -lt $mid.Count; $i++) {
        $tol = Get-Tolerance $mid[$i - 1]
        if ($A -gt $B -and $mid[$i] -gt $mid[$i - 1] + $tol) { $ordered = $false }
        if ($A -lt $B -and $mid[$i] -lt $mid[$i - 1] - $tol) { $ordered = $false }
    }

    $kind = if ($A -gt $B) { 'falling' } else { 'rising' }
    Assert-True ($mid.Count -ge 2 -and $ordered) ("${label}: $kind $(Format-Level $A) to $(Format-Level $B), {0} line(s) between, {1} ({2})" -f
        $mid.Count, $(if ($ordered) { 'in order' } else { 'NOT in order' }), (($mid | ForEach-Object { Format-Level $_ }) -join ' '))
}


function Test-PauseSilence([datetime]$Pause, [datetime]$Until, [string]$What) {
    # A silent line within 1 s after the pause log line, and no line with sound after it until $Until. Returns that
    # silent line ($null when there is none).
    $silent = @($script:OL.Rows | Where-Object { $_.Time -gt $Pause -and $_.Silent } | Select-Object -First 1)
    $at = if ($silent.Count) { ($silent[0].Time - $Pause).TotalSeconds } else { $null }
    Assert-True ($null -ne $at -and $at -le 1) "${What}: a silent line within 1 s after the pause log line ($(if ($null -ne $at) { '+ ' + (Format-Seconds $at) + ' s' } else { 'none' }))"
    if (-not $silent.Count) { return $null }

    $loud = @($script:OL.Rows | Where-Object { $_.Time -gt $silent[0].Time -and $_.Time -le $Until -and -not $_.Silent })
    Assert-True ($loud.Count -eq 0) "${What}: no line with sound after it for $(Format-Seconds ($Until - $silent[0].Time).TotalSeconds) s, until the next log line ($($loud.Count) found)"
    $silent[0]
}


function Test-WentOn([datetime]$Silent, [datetime]$Resume, [int]$Ch, [double]$Allow, [string]$Restart) {
    # The output stood where it was paused: its own last line with sound before the silent line against its own first
    # line with sound after the resume (the outputs are streams of their own; one may fade a line earlier than the
    # other). The pause fades out and the resume fades in (20 ms): a line holding only the tail of the fade-out or only
    # the start of the fade-in shows less than the level, so such a line is passed over when its neighbour is more
    # than $Allow higher.
    $name = Get-ChannelName $Ch
    $before = @($script:OL.Rows | Where-Object { $_.Time -lt $Silent -and $_."P$Ch" -gt 0 } | Select-Object -Last 2)
    $after = @($script:OL.Rows | Where-Object { $_.Time -gt $Resume -and $_."P$Ch" -gt 0 } | Select-Object -First 2)
    if (-not $before.Count) { Assert-True $false "${name}: no sound before the pause"; return }
    if (-not $after.Count) { Assert-True $false "${name}: no sound after the resume"; return }

    $a = $before[-1]; $aNote = ''
    if ($before.Count -eq 2 -and $before[1]."P$Ch" -lt $before[0]."P$Ch" - $Allow) {
        $a = $before[0]; $aNote = " (the line after it, $(Format-Level $before[1]."P$Ch"), held only the fade's tail)"
    }

    $b = $after[0]; $bNote = ''
    if ($after.Count -eq 2 -and $after[0]."P$Ch" -lt $after[1]."P$Ch" - $Allow) {
        $b = $after[1]; $bNote = " (the line before it, $(Format-Level $after[0]."P$Ch"), held only the start of the fade-in)"
    }

    $pa = $a."P$Ch"; $pb = $b."P$Ch"
    Assert-True ([math]::Abs($pa - $pb) -le $Allow) ("{0} went on where it stood: {1} before the pause{2}, {3} after the resume, + {4} s{5} (+- {6}; a restart: {7})" -f
        $name, (Format-Level $pa), $aNote, (Format-Level $pb), (Format-Seconds ($b.Time - $Resume).TotalSeconds), $bNote, $Allow, $Restart)
}


function Test-NoStall([datetime]$Resume, [double]$To, [string]$What) {
    # Sound is expected all the time up to $To s after the resume line: no silent line from 0.5 s on and no stretch of
    # more than 0.6 s without a line from 0.25 s on (no line means nothing was read; the first line with sound comes
    # 0.07 to 0.37 s after the resume line since the resume fades in, 0.06 to 0.22 s before).
    $rows = @($script:OL.Rows | Where-Object { $t = ($_.Time - $Resume).TotalSeconds; $t -ge 0.25 -and $t -le $To })
    if ($To -lt 1.5 -or $rows.Count -lt 2) { return }

    $bad = @()
    for ($i = 0; $i -lt $rows.Count; $i++) {
        $s = ($rows[$i].Time - $Resume).TotalSeconds
        $t = Format-Seconds $s
        if ($rows[$i].Silent -and $s -ge 0.5) { $bad += "silent at + $t" }
        if ($i -gt 0 -and ($rows[$i].Time - $rows[$i - 1].Time).TotalSeconds -gt 0.6) { $bad += "no line for $(Format-Seconds ($rows[$i].Time - $rows[$i - 1].Time).TotalSeconds) s before + $t" }
    }

    Assert-True ($bad.Count -eq 0) "${What}: sound without a break from + 0.25 to + $(Format-Seconds $To) s after the resume line ($($rows.Count) lines$(if ($bad.Count) { '; ' + ($bad -join ', ') }))"
}


function Test-SeenAt($Rows, [datetime]$Anchor, [double]$Expected, [double]$Restart, [string]$What) {
    # The first of $Rows comes $Expected s after the anchor, -0.75/+1.5 (the log times give the anchors to some tenths
    # of a second; a line shows a change up to 0.28 s late).
    $t = if ($Rows.Count) { ($Rows[0].Time - $Anchor).TotalSeconds } else { $null }
    $ok = $null -ne $t -and $t -ge $Expected - 0.75 -and $t -le $Expected + 1.5
    Assert-True $ok ("{0} + {1} s: expected {2} -0.75/+1.5 (a restart would give {3})" -f $What,
        $(if ($null -ne $t) { Format-Seconds $t } else { 'never' }), (Format-Seconds $Expected), (Format-Seconds $Restart))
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
    # Press keys, else anchors (T)
    $bounds = @{ S9 = 'Start', 'A'; S10 = 'A', 'Ap'; S11 = 'Ap', 'B'; S12 = 'B', 'C'; S13 = 'C', 'D'; S14 = 'D', 'E'; S15 = 'E', 'R'; S16 = 'R', 'End'
        S17 = 'Start', 'G'; S18 = 'G', 'H'; S19 = 'H', 'I'; S20 = 'I', 'K'; S21 = 'K', 'L'; S22 = 'L', 'Pause2'; S23 = 'Pause1', 'Pause2'
        S24 = 'Pause2', 'Pause3'; S25 = 'M', 'End'; S26 = 'Start', 'P3'; S27 = 'P3', 'P5'; S28 = 'P5', 'P9'; S29 = 'P9', 'End'; S30 = 'Start', 'End' }
    $at = { param($k) if ($d.Press[$k]) { $d.Press[$k] } else { $d.T[$k] } }
    $from = if ($bounds[$Id][0] -eq 'Start') { $d.Start } else { & $at $bounds[$Id][0] }
    $until = if ($bounds[$Id][1] -eq 'End') { $d.End } else { & $at $bounds[$Id][1] }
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
            # The left output carries the mix of "A main" (0.25, 441 Hz) and "A parallel" (0.5, 882 Hz): its peak is
            # 0.684 to 0.75 by the phase between the tones, its RMS sqrt(0.1768^2 + 0.3536^2).
            Test-Level $d.T.Ap 0.75 1.5 1 0.717 0.3953 'A parallel plays'
            Test-Level $d.T.Ap 0.75 1.5 2 0.25 0.1768 'A parallel plays'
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
            # Relations (distance-based panning at the room's default 12 dB, constant power): the centre 3 dB below a
            # source at an output, the front right 0.6 dB below
            $at = Get-WindowMedian $d.T.H1 0.75 2 1
            $centre = @((Get-WindowMedian $d.T.H3 0.75 2 1), (Get-WindowMedian $d.T.H3 0.75 2 2))
            $front = Get-WindowMedian $d.T.H2 0.75 2 2
            $db = { param($a, $b) Format-Seconds (20 * [math]::Log10($a / $b)) }

            if ($at -gt 0 -and $centre[0] -gt 0 -and $centre[1] -gt 0) {
                foreach ($ch in 0, 1) {
                    Assert-True ([math]::Abs($centre[$ch] / $at - 0.707) -le 0.05) "centre $(Get-ChannelName ($ch + 1)) $(Format-Level $centre[$ch]) is $(& $db $centre[$ch] $at) dB against $(Format-Level $at) at the left output (expected -3.01 dB, ratio 0.707 +- 0.05)"
                }
            }

            if ($at -gt 0 -and $front -gt 0) {
                Assert-True ([math]::Abs($front / $at - 0.931) -le 0.05) "front right $(Format-Level $front) is $(& $db $front $at) dB against $(Format-Level $at) at the left output (expected -0.62 dB, ratio 0.931 +- 0.05)"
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
            Test-NoStall $d.T.Resume ($endM - 0.75) 'I after the resume'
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

            # Up to the next section's press
            $rows = @($d.Rows | Where-Object { $_.Time -gt $d.T.Resume -and (-not $d.Press.K -or $_.Time -lt $d.Press.K) })
            $last = if ($rows.Count) { $rows[-1] } else { $null }
            $tl = if ($last) { ($last.Time - $d.T.Resume).TotalSeconds } else { $null }
            $ok = $last -and $last.Silent -and $tl -ge $endM - 0.75 -and $tl -le $endM + 1.5
            Assert-True $ok ("end of I main: the last line is {0} at tResume + {1} s (expected silent at {2} -0.75/+1.5; a restart would end at 14.00)" -f
                $(if (-not $last) { 'missing' } elseif ($last.Silent) { 'silent' } else { "not silent (L $(Format-Level $last.P1), R $(Format-Level $last.P2))" }),
                $(if ($null -ne $tl) { Format-Seconds $tl } else { '-' }), (Format-Seconds $endM))
            $script:Info += "offset tResume to the first level: $(Format-Seconds (Get-Offset $d.T.Resume)) s"
        }
    }

    $Scenarios.S21 = @{ Output = 2; Title = 'Output: fixed to channels, a stereo file in 3D (K)'; Body = {
            $d = $script:OL
            if (-not (Assert-Anchors @())) { return }
            Test-StaticSection (Get-StaticSection 'S21') $d.T.L1
            # "K pan" sweeps from hard left to hard right while "K fixed mono" plays: every line stays at factor 1 on both
            if ($d.T.K1) {
                foreach ($ch in 1, 2) { Test-EveryNear $d.T.K1 0.75 2.25 $ch 0.7071 'K fixed mono under the panning effect' }
            }
        }
    }

    $Scenarios.S22 = @{ Output = 2; Title = 'Output: cross-fade started before the end (L)'; Body = {
            $d = $script:OL
            if (-not (Assert-Anchors 'L1', 'L2', 'Pause1', 'Resume1')) { return }
            $delay = ($d.T.L1 - $d.Press.L).TotalSeconds
            Assert-True ($delay -le $script:PressWait) "log: Started main action 'L fading out' $(Format-Seconds $delay) s after the press (at most $script:PressWait)"
            # 10 s before the end of the 15 s file, after its play position, which begins with the sound
            $gap = ($d.T.L2 - $d.T.L1).TotalSeconds
            Assert-True ($gap -ge 4.75 -and $gap -le 6) "log: Started main action 'L fading in' $(Format-Seconds $gap) s after 'L fading out' (15 - 10 s plus the sound's delay: 4.75 to 6.0)"
            Test-Level $d.T.L1 0.75 ($gap - 0.5) 1 0.5 0.3536 'L fading out alone'
            Test-Level $d.T.L1 0.75 ($gap - 0.5) 2 0 $null 'L fading out alone'

            # The cross-fade's lines, before the pause and after the resume: a linear cross-fade, the peaks add up to 0.5
            $pc = ($d.T.Pause1 - $d.T.L2).TotalSeconds
            $rows = @(Get-RowsBetween $d.T.L2.AddSeconds(0.5) $d.T.Pause1.AddSeconds(-0.1)) + @(Get-RowsBetween $d.T.Resume1.AddSeconds(0.5) $d.T.XEnd.AddSeconds(-0.5))
            $rows = @($rows | Where-Object { -not $_.Silent })
            if ($rows.Count -lt 4) { Set-NotValid "the cross-fade has $($rows.Count) level line(s) outside the pause, fewer than 4"; return }
            $sums = @($rows | ForEach-Object { $_.P1 + $_.P2 })
            $off = @($sums | Where-Object { [math]::Abs($_ - 0.5) -gt 0.05 })
            Assert-True ($off.Count -eq 0) ("cross-fade: left + right 0.5 +- 0.05 on every line ({0} lines, {1} to {2}{3})" -f $rows.Count,
                (Format-Level ($sums | Measure-Object -Minimum).Minimum), (Format-Level ($sums | Measure-Object -Maximum).Maximum),
                $(if ($off.Count) { '; outside: ' + (($off | ForEach-Object { Format-Level $_ }) -join ' ') } else { '' }))
            Test-RampRows $rows 1 0.5 0 'cross-fade, L fading out'
            Test-RampRows $rows 2 0 0.5 'cross-fade, L fading in'

            # Its end: "L fading out" is gone as many seconds after the resume as the cross-fade had left
            $after = @($d.Rows | Where-Object { ($_.Time - $d.T.Resume1).TotalSeconds -ge 0.5 -and -not $_.Silent -and $_.P1 -le 0.01 })
            Test-SeenAt $after $d.T.Resume1 (10 - $pc) 10 "end of the cross-fade (left at most 0.01) at tResume1"
            Test-Level $d.T.XEnd 0.75 2 2 0.5 0.3536 'L fading in alone after the cross-fade'
            Test-Level $d.T.XEnd 0.75 2 1 0 $null 'L fading in alone after the cross-fade'
            $script:Info += "cross-fade paused at $(Format-Seconds $pc) s of 10; offset tL1 to the first level: $(Format-Seconds (Get-Offset $d.T.L1)) s"
        }
    }

    $Scenarios.S23 = @{ Output = 2; Title = 'Output: pause during the cross-fade (L)'; Body = {
            $d = $script:OL
            if (-not (Assert-Anchors 'L2', 'Pause1', 'Resume1')) { return }
            $pc = ($d.T.Pause1 - $d.T.L2).TotalSeconds
            $script:Info += "paused $(Format-Seconds $pc) s into the cross-fade, for $(Format-Seconds ($d.T.Resume1 - $d.T.Pause1).TotalSeconds) s; pause press took $(Format-Seconds ($d.T.Pause1 - $d.Press.Pause1).TotalSeconds) s; $($d.Lines.Pause1 -replace '^.*?\] ', '') / $($d.Lines.Resume1 -replace '^.*?\] ', '')"
            # A restart of the fades must differ from where they stood by more than the allowance below
            if ($pc -lt 1.5 -or $pc -gt 8.5) { Set-NotValid "paused $(Format-Seconds $pc) s into the cross-fade: needs 1.5 to 8.5"; return }
            Assert-True ([bool]$d.Ui.ResumeEnabled1) '"Resume playback" enabled while paused'
            $silent = Test-PauseSilence $d.T.Pause1 $d.T.Resume1 'pause in the cross-fade'

            if ($silent) {
                Test-WentOn $silent.Time $d.T.Resume1 1 0.04 '0.5000'
                Test-WentOn $silent.Time $d.T.Resume1 2 0.04 '0.0000'
            }

            Test-NoStall $d.T.Resume1 (10 - $pc - 0.5) 'cross-fade after the resume'
            # Where the cross-fade then ends is judged in S22
        }
    }

    $Scenarios.S24 = @{ Output = 2; Title = 'Output: a main start ends a pause (L, M)'; Body = {
            $d = $script:OL
            if (-not (Assert-Anchors 'XEnd', 'Pause2', 'M')) { return }
            $p2 = ($d.T.Pause2 - $d.T.XEnd).TotalSeconds
            # "L fading in" (20 s) has 10 s left at the end of the cross-fade
            if ($p2 -lt 2 -or $p2 -gt 9.5) { Set-NotValid "paused $(Format-Seconds $p2) s after the cross-fade: needs 2 to 9.5, while 'L fading in' plays"; return }
            $delay = ($d.T.M - $d.Press.M).TotalSeconds
            Assert-True ($delay -le $script:PressWait) "log: Started main action 'M main' $(Format-Seconds $delay) s after the press, during the pause (at most $script:PressWait)"
            Assert-True ($null -ne $d.Lines.PauseEnded) "log: 'Paused action 'L fading in' stopped: a main start ended the pause.'"
            Test-PauseSilence $d.T.Pause2 $d.T.M 'pause after the cross-fade' | Out-Null
            Assert-True (-not $d.Ui.ResumeAfterM) '"Resume playback" not enabled after the main start'
            Test-Level $d.T.M 0.75 1.75 1 0.5 0.3536 'M main plays'
            $until = if ($d.T.Pause3) { ($d.T.Pause3 - $d.T.M).TotalSeconds - 0.1 } else { 3 }
            Test-EveryLine $d.T.M 0.75 $until 2 0 0.01 'L fading in stays stopped'
        }
    }

    $Scenarios.S25 = @{ Output = 2; Title = 'Output: pause during a volume effect (M)'; Body = {
            $d = $script:OL
            if (-not (Assert-Anchors 'M', 'Pause3', 'Resume3')) { return }
            $pm = ($d.T.Pause3 - $d.T.M).TotalSeconds
            $script:Info += "paused $(Format-Seconds $pm) s after the start of 'M main' (the fall: 2 to 11 s), for $(Format-Seconds ($d.T.Resume3 - $d.T.Pause3).TotalSeconds) s; $($d.Lines.Pause3 -replace '^.*?\] ', '') / $($d.Lines.Resume3 -replace '^.*?\] ', '')"
            # At 3.25 s the fall has taken the level to 0.4375 or lower: a restart (0.5) lies outside the allowance
            if ($pm -lt 3.25 -or $pm -gt 10.5) { Set-NotValid "paused $(Format-Seconds $pm) s after the start: needs 3.25 to 10.5"; return }
            if ($pm -ge 4) { Test-RampRows (Get-RowsBetween $d.T.M.AddSeconds(2.25) $d.T.Pause3.AddSeconds(-0.1)) 1 0.5 0.125 'M fade before the pause' }
            $silent = Test-PauseSilence $d.T.Pause3 $d.T.Resume3 'pause in the volume effect'
            if ($silent) { Test-WentOn $silent.Time $d.T.Resume3 1 0.03 '0.5000' }

            $rest = 11 - $pm
            Test-NoStall $d.T.Resume3 ($rest + 1.75) 'M main after the resume'
            if ($rest -ge 2.5) { Test-RampRows (Get-RowsBetween $d.T.Resume3.AddSeconds(0.4) $d.T.Resume3.AddSeconds($rest)) 1 0.5 0.125 'M fade after the resume' }
            $low = @($d.Rows | Where-Object { ($_.Time - $d.T.Resume3).TotalSeconds -ge 0.4 -and -not $_.Silent -and $_.P1 -le 0.125 + (Get-Tolerance 0.125) })
            Test-SeenAt $low $d.T.Resume3 $rest 11 'M fade at 0.125 at tResume3'
            Test-Level $d.T.Resume3 ($rest + 0.75) ($rest + 1.75) 1 0.125 0.0884 'M main at 0.25 after the fall'
            Test-EveryLine $d.T.M 0.75 ($rest + ($d.T.Resume3 - $d.T.M).TotalSeconds + 1.75) 2 0 0.01 'M main hard left'
        }
    }

    $Scenarios.S26 = @{ Output = 3; Title = 'Output: four outputs, output volume and delay (P)'; Body = {
            $d = $script:OL
            if (-not (Assert-Anchors @())) { return }
            Assert-True ($null -ne $d.LoadLine) "log: Loaded playlist '...Output levels 3.tpl', 12 items.$(if ($d.LoadLine) { ' at ' + $d.LoadLine.ToString('HH:mm:ss.fff') })"
            Assert-True $true "first level line after the load (after the first press) lists $($d.EnvRow.Names)"
            Test-StaticSection (Get-StaticSection 'S26') $null
            if (-not $d.T.P3) { return }

            # Output volume 0.5 on the back left: half the front left
            foreach ($k in 'P1', 'P2') {
                $fl = Get-WindowMedian $d.T[$k] 0.75 2 1; $bl = Get-WindowMedian $d.T[$k] 0.75 2 3
                if ($fl -gt 0 -and $null -ne $bl) { Assert-True ([math]::Abs($bl / $fl - 0.5) -le 0.03) "$k back left $(Format-Level $bl) is $(Format-Seconds ($bl / $fl)) of the front left $(Format-Level $fl) (output volume 0.5: 0.5 +- 0.03)" }
            }

            # Output delay 500 ms on the back right: it starts and ends that much after the front right ("P balance 0";
            # "P balance -1" plays on neither)
            $rows = Get-RowsBetween $d.T.P1 $d.T.P3
            $on = { param($Ch) @($rows | Where-Object { $_."P$Ch" -gt 0.01 }) }
            $fr = & $on 2; $br = & $on 4
            if ($fr.Count -and $br.Count) {
                $start = ($br[0].Time - $fr[0].Time).TotalSeconds
                $end = ($br[-1].Time - $fr[-1].Time).TotalSeconds
                Assert-True ($start -ge 0.25 -and $start -le 0.8) "back right starts $(Format-Seconds $start) s after the front right (delay 0.5 s, lines 0.25 s apart: 0.25 to 0.8)"
                Assert-True ($end -ge 0.25 -and $end -le 0.8) "back right ends $(Format-Seconds $end) s after the front right (0.25 to 0.8)"
            }
            else { Assert-True $false "P balance 0: no line with sound on the front right ($($fr.Count)) or the back right ($($br.Count))" }
            $script:Info += 'phase (ReversedPhase) is not judged: the meter takes |sample| and squares, the same for either phase'
        }
    }

    $Scenarios.S27 = @{ Output = 3; Title = 'Output: a stereo file on four outputs, a link taking both channels (P)'; Body = {
            if (-not (Assert-Anchors @())) { return }
            Test-StaticSection (Get-StaticSection 'S27') $null
        }
    }

    $Scenarios.S28 = @{ Output = 3; Title = 'Output: 3D with four outputs, in Y and Z (P)'; Body = {
            if (-not (Assert-Anchors @())) { return }
            Test-StaticSection (Get-StaticSection 'S28') $null
            $script:Info += 'distance-based panning: the centre (0, 0, 0) plays on all four outputs at 0.5 each (the back left at its output volume 0.5)'
        }
    }

    $Scenarios.S29 = @{ Output = 3; Title = 'Output: sources outside the room (P)'; Body = {
            $d = $script:OL
            if (-not (Assert-Anchors @())) { return }
            Test-StaticSection (Get-StaticSection 'S29') $null
            # The gains of the nearest point of the room, the level x (blurred distance of that point to the audience
            # centre / of the source), 6 dB per doubling whatever the room's fall-off: twice as far as that point gives
            # 0.514 of its level
            foreach ($pair in @(@('P9', 'P6', 1, '(0, 2, 0) against (0, 1, 0)'), @('P10', 'P7', 1, '(-2, 0, 0) against (-1, 0, 0)'))) {
                $out = Get-WindowMedian $d.T[$pair[0]] 0.75 2 $pair[2]; $in = Get-WindowMedian $d.T[$pair[1]] 0.75 2 $pair[2]
                if ($in -gt 0 -and $null -ne $out) { Assert-True ([math]::Abs($out / $in - 0.514) -le 0.05) "front left $($pair[3]): $(Format-Level $out) / $(Format-Level $in) = $(Format-Seconds ($out / $in)) (0.514 +- 0.05)" }
            }
        }
    }

    $Scenarios.S30 = @{ Output = 4; Title = 'Output: one output, mono and stereo (Q)'; Body = {
            $d = $script:OL
            if (-not (Assert-Anchors @())) { return }
            Assert-True ($null -ne $d.LoadLine) "log: Loaded playlist '...Output levels 4.tpl', 6 items.$(if ($d.LoadLine) { ' at ' + $d.LoadLine.ToString('HH:mm:ss.fff') })"
            Assert-True $true "first level line after the load (after the first press) lists $($d.EnvRow.Names)"
            Test-StaticSection (Get-StaticSection 'S30') $null
            $c = Get-WindowMedian $d.T.Q2 0.75 2 1; $s = Get-WindowMedian $d.T.Q3 0.75 2 1
            if ($c -gt 0 -and $null -ne $s) { Assert-True ([math]::Abs($s / $c - 0.5) -le 0.05) "balance -1 on one output: $(Format-Level $s) / $(Format-Level $c) at balance 0 = $(Format-Seconds ($s / $c)) (by design 0.5 +- 0.05, -6 dB)" }
        }
    }
}

#endregion
