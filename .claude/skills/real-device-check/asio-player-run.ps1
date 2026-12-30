# AUDIBLE. The smoke's block 1 (S9 to S16, sections A to E and the reset) in a -Copy player whose environment
# "Default" uses two ASIO outputs on ASIO4ALL channels 1 and 2; tones at 1/8 of the smoke's amplitude (0.0884, the
# loudest output peak 0.094 in A). Only UI Automation Invoke, as the smoke does. Needs the user's agreement for the
# day and the output (SKILL.md). Writes run-b.txt, levels.txt and the shots into -Out.
# pwsh -NoProfile -File asio-player-run.ps1 -Out <dir> [-Owner <name>] [-ProbeExe <Round7.exe>]
param([Parameter(Mandatory)][string]$Out, [string]$Owner = 'claus', [string]$ProbeExe)
$ErrorActionPreference = 'Stop'
$out = $Out
$runOwner = $Owner   # smoke-lib, dot-sourced below, sets $script:Owner, which is this parameter
$ui = Join-Path $PSScriptRoot '..\..\tests\ui'
$k = 2896 / 23170
New-Item -ItemType Directory -Force $out | Out-Null

# The playlist copy with ASIO outputs
$tpl = Join-Path $out 'Output levels.tpl'
$text = [IO.File]::ReadAllText((Join-Path $ui 'output\Output levels.tpl'))
$pattern = '<AudioInterface xsi:type="WaveOutAudioInterface">\s*<Channels>2</Channels>\s*<DeviceNumber>-1</DeviceNumber>\s*</AudioInterface>'
$n = [regex]::Matches($text, $pattern).Count
if ($n -ne 2) { throw "expected 2 Wave Out interfaces, found $n" }
$text = [regex]::Replace($text, $pattern, '<AudioInterface xsi:type="AsioAudioInterface"><Channels>2</Channels><DriverName>ASIO4ALL v2</DriverName></AudioInterface>')
[IO.File]::WriteAllText($tpl, $text, (New-Object Text.UTF8Encoding($false)))

# Quiet tones: the smoke's generator with the amplitudes divided by 8
$mk = [IO.File]::ReadAllText((Join-Path $ui 'output\make-tones.ps1'))
if ($mk -notmatch '\$amplitude = 23170' -or $mk -notmatch '\$half = 11585') { throw 'make-tones.ps1 changed' }
$mk = $mk.Replace('$amplitude = 23170', '$amplitude = 2896').Replace('$half = 11585', '$half = 1448')
[IO.File]::WriteAllText((Join-Path $out 'make-tones-quiet.ps1'), $mk)
& (Join-Path $out 'make-tones-quiet.ps1') -Folder $out | Out-Null
foreach ($f in Get-ChildItem (Join-Path $out 'tones') -Filter *.wav) {
    $b = [IO.File]::ReadAllBytes($f.FullName)
    $max = 0
    for ($i = 44; $i -lt $b.Length - 1; $i += 2) { $v = [math]::Abs([BitConverter]::ToInt16($b, $i)); if ($v -gt $max) { $max = $v } }
    if ($max -gt 2896) { throw "$($f.Name) peaks at $max" }
}
"Tones written, every file at most 2896 / 32768 = $((2896 / 32768).ToString('0.0000'))"

. (Join-Path $ui 'smoke-lib.ps1')
. (Join-Path $ui 'output\output-levels.ps1')
$script:Owner = $runOwner

# Every screenshot of the pass also notes whether the clipped-outputs mark is on screen
$script:MarkChecks = @()
$origShot = ${function:Save-Shot}
function Save-Shot([string]$File, [string]$Window) {
    $mark = @(Find-Ui -Id 'ClippedOutputsMark').Count + @(Find-Ui -Id 'ClippedOutputsText').Count
    $script:MarkChecks += [pscustomobject]@{ Time = (Get-Date).ToString('HH:mm:ss.fff'); Shot = (Split-Path $File -Leaf); MarkElements = $mark }
    & $origShot $File $Window
}

$def = $script:OutputBlocks[1]
$d = [ordered]@{ Block = 1; Scenarios = $def.Scenarios; Playlist = $tpl; Start = $null; End = $null; Error = $null
    Step = 'start'; Invalid = @(); Press = @{}; T = [ordered]@{}; Ends = @{}; Ui = @{}; Rows = @(); Windows = @{}
    Names = Get-ExpectedNames 1; Channels = $def.Channels; Short = $def.Short; Delays = $def.Delays; Lines = @{} }
$script:OL = $d
$report = New-Object System.Collections.Generic.List[string]
function Note([string]$s) { $report.Add($s); $s }

try {
    $script:SmokeLevels = 250
    Start-SmokePlayer $tpl
    $d.Start = $script:StartTime
    Note "Player started $($d.Start.ToString('HH:mm:ss.fff')) (pid $(Get-PlayerPid))"
    Invoke-OutputPass $d $out
}
catch { $d.Error = "$($d.Step): $($_.Exception.Message)" }

$d.End = Get-Date
Note "Pass: step $($d.Step), error: $($d.Error), not valid: $($d.Invalid -join ' | ')"
foreach ($key in $d.T.Keys) { Note ("  anchor {0,-8} {1}" -f $key, $(if ($d.T[$key]) { $d.T[$key].ToString('HH:mm:ss.fff') } else { 'none' })) }
Note "  UI: next at load '$($d.Ui.NextAtLoad)', after A '$($d.Ui.NextAfterA)', after reset now '$($d.Ui.NowAfterReset)' next '$($d.Ui.NextAfterReset)', positions '$($d.Ui.PositionsAfterReset -join ',')'"
foreach ($m in $script:MarkChecks) { Note "  clipped-outputs mark at $($m.Time) ($($m.Shot)): $($m.MarkElements) elements on screen" }

# Levels: the smoke's windows, expected values x k
$rows = @(Get-LevelRows $d.Start)
Write-LevelFile $d (Join-Path $out 'levels.txt')
function Judge([string]$What, [datetime]$Anchor, [double]$From, [double]$To, $L, $R) {
    if (-not $Anchor) { Note "  $What : NOT VALID (no anchor)"; return }
    $w = @($rows | Where-Object { $t = ($_.Time - $Anchor).TotalSeconds; $t -ge $From -and $t -le $To })
    if ($w.Count -lt 2) { Note "  $What : NOT VALID ($($w.Count) lines)"; return }
    $res = foreach ($pair in @(@(1, $L), @(2, $R))) {
        $ch = $pair[0]; $exp = $pair[1]
        $vals = @($w | ForEach-Object { $_."P$ch" } | Sort-Object)
        $med = $vals[[int][math]::Floor(($vals.Count - 1) / 2)]
        if ($exp -lt 0) { $ok = $med -le 0.00125; "ch$ch median $($med.ToString('0.0000')) (silent: <= 0.0013) $(if ($ok) { 'ok' } else { 'FAIL' })" }
        else { $tol = 0.00125 + 0.03 * $exp; $ok = [math]::Abs($med - $exp) -le $tol; "ch$ch median $($med.ToString('0.0000')) vs $($exp.ToString('0.0000')) $(if ($ok) { 'ok' } else { 'FAIL' })" }
    }
    Note ("  {0,-34} {1} lines: {2}" -f $What, $w.Count, ($res -join '; '))
}
$c = 0.5 * $k; $h = 0.25 * $k; $q = 0.125 * $k
Note "Levels (expected = smoke x $($k.ToString('0.00000')); tolerance 0.00125 + 3 %; -1 = silent):"
$tA = $d.T.A; $tAp = $d.T.Ap
if ($tA -and $tAp) { Judge 'A main alone' $tA 0.75 (($tAp - $tA).TotalSeconds - 0.5) $h $h }
Judge 'A parallel plays' $tAp 0.75 1.5 $c $h
if ($tA -and $tAp) { Judge 'A parallel ended' $tAp 2.75 (($tA - $tAp).TotalSeconds + 14.5) $h $h }
Judge 'B volume 1' $d.T.B 0.75 1.5 $c $c
Judge 'B volume 0.25' $d.T.B 4.75 5.5 $q $q
Judge 'B volume 1 again' $d.T.B 8.75 9.5 $c $c
Judge 'C hard left' $d.T.C 0.75 1.5 $c -1
Judge 'C centre' $d.T.C 4.75 5.5 $c $c
Judge 'C hard right' $d.T.C 8.75 9.5 -1 $c
if ($d.T.D -and $d.T.Dp) { Judge 'D main alone' $d.T.D 0.75 (($d.T.Dp - $d.T.D).TotalSeconds - 0.5) -1 $c }
Judge 'D parallel volume 1' $d.T.Dp 0.75 1.5 $c $c
Judge 'D parallel volume 0.25' $d.T.Dp 4.75 5.5 $q $c
Judge 'D parallel volume 1 again' $d.T.Dp 8.75 9.5 $c $c
Judge 'E hard left' $d.T.Ep 0.75 1.5 $c -1
Judge 'E centre' $d.T.Ep 4.75 5.5 $c $c
Judge 'E hard right' $d.T.Ep 8.75 9.5 -1 $c
foreach ($key in 'A', 'B', 'C', 'D', 'E') {
    $a = $d.T[$key]
    if (-not $a) { continue }
    $first = @($rows | Where-Object { $_.Time -gt $a -and -not $_.Silent }) | Select-Object -First 1
    if ($first) { Note "  first sounding line after the anchor of $key : +$((($first.Time - $a).TotalSeconds).ToString('0.00')) s" }
}
$peakAll = ($rows | ForEach-Object { $_.P1, $_.P2 } | Where-Object { -not [double]::IsNaN($_) } | Measure-Object -Maximum).Maximum
Note "  largest peak of any line: $($peakAll.ToString('0.0000')) ($((20 * [math]::Log10($peakAll)).ToString('0.0')) dBFS)"
if ($d.T.RDone) {
    $after = @($rows | Where-Object { $_.Time -gt $d.T.R })
    $silent = $after | Where-Object Silent | Select-Object -First 1
    $loud = @($after | Where-Object { -not $_.Silent -and $silent -and $_.Time -gt $silent.Time })
    Note "  reset: first silent line $(if ($silent) { '+' + (($silent.Time - $d.T.RDone).TotalSeconds).ToString('0.00') + ' s after the call returned' } else { 'none' }); sounding lines after it: $($loud.Count)"
}

# Messages, the mark after the reset, the device sample rate, the log, crashes, the driver
try {
    $msgs = Get-MessageList
    Note "Message list ($($msgs.Count) lines):"
    foreach ($m in $msgs) { Note "  $m" }
    Note "Clipped-outputs mark after the reset: $(@(Find-Ui -Id 'ClippedOutputsMark').Count) elements"

    Invoke-Ui -Tip 'Open settings dialog'
    Start-Sleep -Seconds 2
    $wins = @(Get-PlayerWindowElements | ForEach-Object { $_.Current.Name })
    Note "Windows after opening the settings: $($wins -join ' | ')"
    $settings = @($wins | Where-Object { $_ -notlike '*NexT Player' }) | Select-Object -First 1
    Select-UiItem 'Audio output' -Window $settings
    Start-Sleep -Milliseconds 800
    $setup = @(Find-Ui -Tip 'Setup channel' -Type 'Button' -Window $settings)
    Note "Setup channel buttons: $($setup.Count)"
    $setup[0].GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
    Start-Sleep -Seconds 2
    $wins2 = @(Get-PlayerWindowElements | ForEach-Object { $_.Current.Name })
    $chWin = @($wins2 | Where-Object { $_ -like 'Audio *' -and $_ -ne $settings }) | Select-Object -First 1
    Note "Channel window: '$chWin'"
    $rate = @(Find-Ui -Id 'DeviceSampleRateText' -Window $chWin)
    Note "Device sample rate text: '$(if ($rate.Count) { $rate[0].Current.Name } else { 'not found' })'"
    Save-Shot (Join-Path $out 'B-channel-window.png') $chWin
    Close-PlayerDialog $chWin
    Close-PlayerDialog $settings
}
catch { Note "Dialog step failed: $($_.Exception.Message)" }

$errs = @(Get-LogErrors $d.Start)
Note "Log ERR/WRN/FTL/Exception lines since the start: $($errs.Count)"
foreach ($e in $errs | Select-Object -First 20) { Note "  $e" }
$crash = @(Get-CrashEvents $d.Start)
Note "Crash events: $($crash.Count)"
foreach ($e in $crash) { Note "  $e" }
if ($ProbeExe) { Note "Second process on the driver after the reset: $(& $ProbeExe probe)" }

Stop-SmokePlayer
Note "Player stopped: $(-not (Get-PlayerPid))"
$report | Set-Content (Join-Path $out 'run-b.txt') -Encoding utf8
