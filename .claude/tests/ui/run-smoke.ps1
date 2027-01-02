<#
.SYNOPSIS
    UI smoke tests of NexT Player: start, dialogs, save, playback, a triggered start, the level of each output.
    Prints PASS / FAIL / NOT VALID per scenario.

.DESCRIPTION
    run-smoke.ps1 [-Scenario S1,S2,...] [-Task update-nuget-packages] [-Round 1] [-Out <folder>] [-Silent]
                  [-DropWasapiEnvironment] [-PlayerExe <NextPlayer.exe>]

    Copies Examples\ to C:\Temp\next-player\<Task>\round<Round>\Examples (or <Out>\Examples), the example playlist
    as committed in HEAD (a warning names local changes of Examples, which the run ignores for the playlist only),
    starts the built player (Debug) with "player.ps1 start -Copy -Owner run-smoke" on that copy, runs the scenarios
    (see smoke-tests.md in this folder; a scenario may be listed more than once), takes one screenshot per scenario
    into the round folder, writes results.md there and stops the player.
    S8 needs "Big Ben chime, 5 sec after start", which the committed example has disabled: it runs in a player of its
    own on "Big Ben enabled.tpl" beside the copy, the copy with that one item enabled (a text replacement checked to
    change exactly one line). The other scenarios use the copy that is byte-identical to HEAD.
    Nothing takes the keyboard focus or the foreground (smoke-lib.ps1): the user can type beside a run.
    S9 to S16 (output/output-levels.ps1) need a player of their own: "Output levels.tpl" with generated tones in
    <Out>\output, started with -Levels. Any of them plays that list once (about 2 minutes) and judges the pass; the
    level lines go to <Out>\levels.txt. S17 to S25 do the same with "Output levels 2.tpl" (stereo file, item volume
    and balance, 3D positions, pause and resume, fixed to channels, a paused cross-fade, a main start ending a pause,
    a paused volume effect; about 2.5 minutes) in another player, lines in <Out>\levels2.txt; S26 to S29 with
    "Output levels 3.tpl" (four outputs; about 45 s), lines in levels3.txt; S30 with "Output levels 4.tpl" (one
    output; about 25 s), lines in levels4.txt.
    S31 (load\load-time.ps1) measures the load of a large generated playlist (72 rows, 606 MB of WAV files in
    C:\Temp\next-player\load-playlist, written the first time in about 30 s), in two players of its own ("Load
    fresh.tpl", then "Load saved.tpl"; about 2 minutes), from the player's "Playlist load:" log lines. Silent.
    NOT VALID: the measurement could not be judged (no level log, another environment, a starved reader, a press too
    late, no load lines, too little free memory); the exit code is 1 then as well.
    S7 to S30 play sound: the computer's volume must be down. -Silent skips them (it keeps S1 to S6 and S31).
    -DropWasapiEnvironment removes from the copy the one environment that holds a WASAPI output: with it the player
    crashed in MMDevAPI.dll about a second after any playback started (2026-12-23, see .claude/tasks/wasapi-crash.md).
    -PlayerExe starts another build, for example C:\Temp\next-player\master-check\NextPlayer\bin\Debug\NextPlayer.exe
    of a worktree (the examples are still copied from this repository).
    Build first ("player.ps1 build"). Exit code 0 when every scenario passed.
#>
param(
    [string[]]$Scenario = @('S1', 'S2', 'S3', 'S4', 'S5', 'S6', 'S7', 'S8', 'S9', 'S10', 'S11', 'S12', 'S13', 'S14', 'S15', 'S16',
        'S17', 'S18', 'S19', 'S20', 'S21', 'S22', 'S23', 'S24', 'S25', 'S26', 'S27', 'S28', 'S29', 'S30', 'S31'),
    [string]$Task = 'update-nuget-packages',
    [int]$Round = 1,
    [string]$Out,
    [switch]$Silent,
    [switch]$DropWasapiEnvironment,
    [string]$PlayerExe
)

. (Join-Path $PSScriptRoot 'smoke-lib.ps1')
. (Join-Path $PSScriptRoot 'output\output-levels.ps1')
. (Join-Path $PSScriptRoot 'load\load-time.ps1')

if (-not $Out) { $Out = "C:\Temp\next-player\$Task\round$Round" + $(if ($DropWasapiEnvironment) { '\no-wasapi' } else { '' }) }
if ($PlayerExe) { $script:SmokeExe = (Resolve-Path $PlayerExe).Path }
$SourceTree = if ($PlayerExe) { git -C (Split-Path -Parent $script:SmokeExe) rev-parse --show-toplevel } else { $script:Repo }
$Examples = Join-Path $Out 'Examples'
$PlaylistFile = Join-Path $Examples 'Playlists\All features example.tpl'
# S8's playlist: beside the example, so that its relative file paths hold
$BigBenItem = 'Big Ben chime, 5 sec after start'
$BigBenFile = Join-Path $Examples 'Playlists\Big Ben enabled.tpl'
$ErrorPattern = 'error|fail|cannot|could not|not found|exception|missing'
# "pwsh -File run-smoke.ps1 -Scenario S7,S8" passes one string: split it
$Scenario = @($Scenario | ForEach-Object { $_ -split ',' } | ForEach-Object { $_.Trim() } | Where-Object { $_ })


function Initialize-WorkCopy {
    # The source files come from the working tree, the playlist from the last commit: the working tree's copy may
    # hold the user's edits or those of a player run on it.
    New-Item -ItemType Directory -Force $Out | Out-Null
    robocopy (Join-Path $script:Repo 'Examples') $Examples /MIR /R:2 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "Copying the examples failed (robocopy $LASTEXITCODE)." }
    $global:LASTEXITCODE = 0
    Remove-Item "$PlaylistFile.bak" -ErrorAction Ignore
    $changed = git -C $script:Repo status --short -- Examples
    if ($changed) { Write-Warning "The repository's Examples differ from HEAD; the playlist is taken from HEAD, the other files as they are:`n$($changed -join "`n")" }

    # cmd's redirection keeps the bytes (PowerShell's may re-encode); the hash proves it
    $blob = 'HEAD:Examples/Playlists/All features example.tpl'
    cmd /c "git -C `"$($script:Repo)`" show `"$blob`" > `"$PlaylistFile`""
    if ($LASTEXITCODE) { throw "git show $blob failed." }
    $want = git -C $script:Repo rev-parse $blob
    $got = git -C $script:Repo hash-object --no-filters $PlaylistFile
    if ($want -ne $got) { throw "The copied playlist is not byte-identical to $blob ($got, expected $want)." }

    if ($DropWasapiEnvironment) {
        $x = [xml](Get-Content $PlaylistFile -Raw)
        $drop = @($x.DocumentElement.EnvironmentList.ChildNodes | Where-Object { $_.OuterXml -match 'WasapiAudioInterface' })
        $drop | ForEach-Object { $_.ParentNode.RemoveChild($_) | Out-Null }
        $x.Save($PlaylistFile)
        "Copy without the $($drop.Count) environment(s) with a WASAPI output."
    }

    New-BigBenCopy
}


function New-BigBenCopy {
    # S8's playlist: the work copy with "Big Ben chime" enabled, made by replacing the one IsEnabled value in the
    # text (bytes, line ends and the rest of the file stay as they are). Throws unless exactly that line changed and
    # the result parses; an item already enabled in HEAD gives an identical copy.
    $bytes = [IO.File]::ReadAllBytes($PlaylistFile)
    $bom = $bytes.Length -ge 3 -and $bytes[0] -eq 0xEF -and $bytes[1] -eq 0xBB -and $bytes[2] -eq 0xBF
    $enc = New-Object System.Text.UTF8Encoding($bom)
    $text = $enc.GetString($bytes, $(if ($bom) { 3 } else { 0 }), $bytes.Length - $(if ($bom) { 3 } else { 0 }))
    $pattern = '(?<=<IsEnabled>)false(?=</IsEnabled>\r?\n[ \t]*<Name>' + [regex]::Escape($BigBenItem) + '</Name>\r?\n)'
    $hits = [regex]::Matches($text, $pattern).Count
    if ($hits -gt 1) { throw "'$BigBenItem' is disabled $hits times in $PlaylistFile; expected one item." }

    $new = [regex]::Replace($text, $pattern, 'true')
    [IO.File]::WriteAllBytes($BigBenFile, [byte[]]($enc.GetPreamble() + $enc.GetBytes($new)))

    $old = $text -split "`n"
    $now = [IO.File]::ReadAllText($BigBenFile, $enc) -split "`n"
    if ($old.Count -ne $now.Count) { throw "$BigBenFile has $($now.Count) lines, the copy $($old.Count)." }
    $diff = @(0..($old.Count - 1) | Where-Object { $old[$_] -cne $now[$_] })
    if ($diff.Count -ne $hits) { throw "$BigBenFile differs from the copy in $($diff.Count) line(s) ($($diff -join ', ')), expected $hits." }

    $x = [xml]($now -join "`n")
    $items = @($x.PlayerActionCollection.Items.ChildNodes)
    $ben = @($items | Where-Object { $_.Name -eq $BigBenItem })
    if ($ben.Count -ne 1 -or $ben[0].IsEnabled -ne 'true') { throw "$BigBenFile does not hold '$BigBenItem' once and enabled." }

    $script:BigBenNote = if ($hits) { "S8 plays $BigBenFile, the copy with line $($diff[0] + 1) changed ('$BigBenItem' enabled), $($items.Count) items." }
    else { "S8 plays $BigBenFile, identical to the copy ('$BigBenItem' is enabled in HEAD)." }
    $script:BigBenNote
}


function Use-Player([string]$Playlist) {
    # Start the player on the given playlist unless it already runs on it; this run's player on another playlist is
    # stopped first (anyone else's makes the start refuse). A crashed player is started again, so a crash in one
    # scenario does not block the next.
    if (Get-PlayerPid) {
        if ($script:PlayerPlaylist -eq $Playlist) { return }
        if ($script:PlayerPlaylist) { Stop-SmokePlayer }
    }

    $script:PlayerPlaylist = $null
    Start-SmokePlayer $Playlist
    $script:PlayerPlaylist = $Playlist
    # Other agents may build while the run goes on: every start copies the build output again.
    $script:Builds += (Get-Item 'C:\Temp\next-player\run\Debug\NextPlayer.exe').LastWriteTime.ToString('yyyy-MM-dd HH:mm:ss')
}


function Read-Playlist {
    # The player may be writing the file (it saves a second after a change): retry a locked or half-written file.
    for ($i = 0; $i -lt 20; $i++) {
        try { return [xml](Get-Content $PlaylistFile -Raw) } catch { Start-Sleep -Milliseconds 250 }
    }

    [xml](Get-Content $PlaylistFile -Raw)
}


function Assert-True([bool]$Condition, [string]$Text) {
    $script:Checks += [pscustomobject]@{ Ok = $Condition; Text = $Text }
}


function Set-NotValid([string]$Text) {
    # The scenario cannot be judged (the measurement is missing or does not apply): NOT VALID, not FAIL.
    $script:Invalid += $Text
}


function Wait-Pass([scriptblock]$Condition, [int]$Seconds, [string]$Text) {
    # A check that may need a moment: polls until true or the time is up, records the result.
    try { Wait-Until -Seconds $Seconds -What $Text $Condition | Out-Null; Assert-True $true $Text }
    catch { Assert-True $false "$Text (not within $Seconds s)" }
}


#region Scenarios

$Scenarios = [ordered]@{}

$Scenarios.S1 = @{ Title = 'Start and load the example playlist'; Body = {
        Assert-True ((Get-LogSince | Where-Object { $_ -match '\[INF\] Starting NextPlayer' }).Count -ge 1) 'log: "Starting NextPlayer" (Serilog file sink works)'
        Assert-True ((Get-LogSince | Where-Object { $_ -match "Loaded playlist '.*All features example\.tpl', 22 items\." }).Count -ge 1) 'log: "Loaded playlist ..., 22 items."'
        $rows = Get-PlaylistRows
        Assert-True ($rows.Count -eq 22) "playlist shows 22 rows (found $($rows.Count))"
        $durations = Get-PlaylistDurations
        Assert-True (($durations -join ' ') -eq '01:16 00:01 02:06 03:28 00:03 00:03 03:02') "durations of the 7 files: $($durations -join ' ')"
        Wait-Pass { (Get-CacheSize) -gt 10000000 } 20 'status bar: audio cache filled (decoded by NAudio)'
        $script:Info += "cache size: $(Get-CacheSize) bytes"
        Assert-True ((Get-NextName) -eq 'Flute music') "next action is 'Flute music' (found '$(Get-NextName)')"
        Assert-True ((Get-NowName) -eq 'No action') "Now panel shows 'No action' (found '$(Get-NowName)')"
        Assert-True ((Get-ClockSeconds) -eq 0) 'clock 00:00:00'
        Assert-True ((Get-TriggerCount) -eq 0) "status bar: Triggers: 0 (found $(Get-TriggerCount))"
        $msgs = Get-MessageList
        Assert-True ($msgs[0] -like '--- Loading *All features example.tpl') "message list starts with '--- Loading ...' (found '$($msgs[0])')"
        # The example's 'Default' environment has logical channels without an output; the player warns about each.
        $unlinked = @($msgs | Where-Object { $_ -match 'is linked to no output' })
        $script:Info += "channels without an output: $($unlinked.Count)"
        $bad = @($msgs | Where-Object { $_ -match $ErrorPattern -and $_ -notmatch 'is linked to no output' })
        Assert-True ($bad.Count -eq 0) "no error in the message list ($($bad -join ' / '))"
        $script:Info += "messages: $($msgs -join ' / ')"
        Save-Shot "$Out\S1-loaded.png"
    }
}

$Scenarios.S2 = @{ Title = 'Settings dialog: audio channels and output devices'; Body = {
        Invoke-Ui -Tip 'Open settings dialog'
        Wait-Window 'Settings'
        Select-UiItem -Name 'Playlist settings' -Window 'Settings'
        Start-Sleep -Milliseconds 500
        $null = Find-One -Name 'Allow drag-and-drop in the playlist' -Type 'CheckBox' -Window 'Settings'
        $checks = @(Find-Ui -Type 'CheckBox' -Window 'Settings' | ForEach-Object { $_.Current.Name })
        Assert-True (@($checks -like 'Use NAudio*').Count -eq 0) "no 'Use NAudio' check box: the output always goes through NAudio (check boxes: $($checks -join ', '))"
        Select-UiItem -Name 'Audio output' -Window 'Settings'
        Start-Sleep -Milliseconds 800
        # At the default width the links are shown and the device columns hidden: switch to the devices.
        $switch = Find-One -Id 'ShowDevicesSwitch' -Window 'Settings'
        $toggle = $switch.GetCurrentPattern([System.Windows.Automation.TogglePattern]::Pattern)
        $linksToggle = (Find-One -Id 'ShowLinksSwitch' -Window 'Settings').GetCurrentPattern([System.Windows.Automation.TogglePattern]::Pattern)
        $script:Info += "switches at opening: links $($linksToggle.Current.ToggleState), devices $($toggle.Current.ToggleState)"
        Save-Shot "$Out\S2-settings-audio-opening.png" -Window 'Settings'
        if ($toggle.Current.ToggleState -ne 'On') {
            $toggle.Toggle(); Start-Sleep -Milliseconds 500
            # Without room for both the links give way: a switch is pressed exactly when its part is shown
            $script:Info += "switches after 'Show devices': links $($linksToggle.Current.ToggleState), devices $($toggle.Current.ToggleState)"
        }
        Assert-True ($toggle.Current.ToggleState -eq 'On') "'Show devices' is on"
        $combos = @(Get-ComboInfo -Window 'Settings')
        $env = @($combos | Where-Object { $_.Id -eq 'Dropdown' })
        Assert-True ($env.Count -eq 1 -and $env[0].Selected -eq 'Default') "environment selector shows 'Default' (found '$($env.Selected)')"
        Assert-True ($env.Count -eq 1 -and ($env[0].Items -contains 'Headset')) 'environment list holds the playlist environments (Headset, ...)'
        $ifaces = @($combos | Where-Object { $_.Items -contains 'Wave Out: WaveOutAudioInterface' })
        Assert-True ($ifaces.Count -eq 2) "two physical channels with an interface selector (found $($ifaces.Count))"
        Assert-True (@($ifaces | Where-Object { $_.Selected -eq 'Wave Out: WaveOutAudioInterface' }).Count -eq 2) 'both physical channels use Wave Out'
        Assert-True ((@($ifaces[0].Items) -join '|') -eq 'ASIO: AsioAudioInterface|Direct Sound: DirectSoundAudioInterface|WASAPI: WasapiAudioInterface|Wave Out: WaveOutAudioInterface') "interface kinds: $(@($ifaces[0].Items) -join ', ')"
        $devices = @($combos | Where-Object { $_.Tip -eq 'Default windows device' })
        Assert-True ($devices.Count -eq 2 -and $devices[0].Items.Count -ge 1) "device selector lists the Wave Out devices (found $($devices[0].Items.Count))"
        $script:Info += "Wave Out devices listed: $($devices[0].Items.Count)"
        $tests = @(Find-Ui -Tip 'Test channel' -Type 'Button' -Window 'Settings')
        Assert-True ($tests.Count -eq 5) "3 logical + 2 physical channels have a 'Test channel' button (found $($tests.Count))"
        Save-Shot "$Out\S2-settings-audio.png" -Window 'Settings'
        Close-PlayerDialog 'Settings'
        Assert-True $true 'settings dialog closed'
    }
}

$Scenarios.S3 = @{ Title = 'About dialog'; Body = {
        Invoke-Ui -Tip 'Open about dialog'
        Wait-Window 'About NexT Player'
        Start-Sleep -Milliseconds 500
        $texts = @(Get-Texts -Window 'About NexT Player' | ForEach-Object { $_.Name })
        Assert-True ($texts -contains 'NexT Player') 'application name shown'
        $version = @($texts | Where-Object { $_ -match '^\d+\.\d+\.\d+( \([0-9a-f]{7,}\+?\))?$' })
        Assert-True ($version.Count -eq 1) "version shown ($($version -join ','))"
        $doc = Find-One -Id 'AboutText' -Window 'About NexT Player'
        $about = $doc.GetCurrentPattern([System.Windows.Automation.TextPattern]::Pattern).DocumentRange.GetText(2000)
        Assert-True ($about -match 'NexT Player is a') 'about text loaded (rich text resource)'
        Save-Shot "$Out\S3-about.png" -Window 'About NexT Player'
        Close-PlayerDialog 'About NexT Player'
    }
}

$Scenarios.S4 = @{ Title = 'Print preview (ReportViewer)'; Body = {
        Invoke-Ui -Tip 'Print playlist'
        Wait-Window 'Print playlist'
        Wait-Pass { @(Find-Ui -Name 'Print' -Type 'Button' -Window 'Print playlist').Count -eq 1 } 20 'report viewer tool bar with "Print" button'
        $tpl = @(Get-ComboInfo -Window 'Print playlist' | Where-Object { $_.Id -eq 'TemplateList' })
        Assert-True ($tpl.Count -eq 1 -and $tpl[0].Items.Count -ge 1) "report templates listed ($($tpl[0].Items.Count))"
        $page = @(Find-Ui -Name 'Current Page' -Type 'Edit' -Window 'Print playlist')
        $pageNo = if ($page.Count -eq 1) { $page[0].GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).Current.Value } else { '' }
        Assert-True ($pageNo -eq '1') "report rendered, page box shows '1' (found '$pageNo')"
        Start-Sleep 2
        Save-Shot "$Out\S4-print-preview.png" -Window 'Print playlist'
        Close-PlayerDialog 'Print playlist'
    }
}

$Scenarios.S5 = @{ Title = 'Export dialog (counts only, nothing written)'; Body = {
        Invoke-Ui -Tip 'Export playlist'
        Wait-Window 'Export playlist'
        Start-Sleep -Milliseconds 500
        $texts = (@(Get-Texts -Window 'Export playlist' | ForEach-Object { $_.Name }) -join "`n")
        Assert-True ($texts -match 'Number of audio file actions: 7') 'audio file actions: 7'
        Assert-True ($texts -match 'Number of audio files to write: 7') 'audio files to write: 7'
        Assert-True ($texts -match 'Number of presentations to write: 1') 'presentations to write: 1'
        Save-Shot "$Out\S5-export.png" -Window 'Export playlist'
        Close-PlayerDialog 'Export playlist'
    }
}

$Scenarios.S6 = @{ Title = 'Edit and automatic save (XML round trip)'; Body = {
        # "Increase relative volume" raises the selected action by one step (x 1.05); only what it cannot take at full
        # volume lowers the others. "Decrease" raises the others by the step; only what the loudest of them cannot take
        # at full volume lowers the selected action. 'Flute music' (0.24) takes the raise; other actions are at full
        # volume, so "Decrease" lowers it back: the file holds the old values again. Every save writes a log line.
        # The others (disabled ones included: the step scales every other action) are compared as one text.
        $before = (Get-Item $PlaylistFile).LastWriteTime
        $volume = { param($n) (Read-Playlist).PlayerActionCollection.Items.ChildNodes | Where-Object { $_.Name -eq $n } | ForEach-Object { [double]$_.Volume } }
        $others = { @((Read-Playlist).PlayerActionCollection.Items.ChildNodes | Where-Object { $_.Name -ne 'Flute music' -and $_.Volume } | ForEach-Object { "$($_.Name) $([double]$_.Volume)" }) -join '; ' }
        $saves = { @(Get-LogSince $script:ScenarioStart | Where-Object { $_ -match "Saved playlist '.*', 22 items\." }).Count }
        $flute0 = & $volume 'Flute music'
        $others0 = & $others
        $script:Info += "volumes of the other actions: $others0"
        # Selection only: the volume buttons follow a selection without input (no focus, the user may be typing)
        Select-PlaylistRow 'Flute music*' | Out-Null
        Wait-Pass { Test-Enabled 'Increase relative volume of the selected action' } 5 'volume buttons enabled for the selected file'
        Invoke-Ui -Tip 'Increase relative volume of the selected action'
        Wait-Pass { (Get-Item $PlaylistFile).LastWriteTime -gt $before } 10 'playlist saved to its file within 10 s of the change'
        Wait-Pass { (& $saves) -ge 1 } 5 'log: "Saved playlist ''...'', 22 items."'
        $x = Read-Playlist
        Assert-True ($x.PlayerActionCollection.Items.ChildNodes.Count -eq 22) 'saved file parses, 22 items'
        Assert-True (Test-Path "$PlaylistFile.bak") 'previous version kept as .tpl.bak'
        $others1 = & $others
        $flute1 = & $volume 'Flute music'
        Assert-True ([math]::Abs($flute1 - $flute0 * 1.05) -lt 0.0001) "selected action raised: 'Flute music' $flute0 -> $flute1 (x 1.05)"
        Assert-True ($others0 -and $others1 -eq $others0) "the other actions unchanged$(if ($others1 -ne $others0) { ": $others1" })"
        Save-Shot "$Out\S6-saved.png"
        $mid = (Get-Item $PlaylistFile).LastWriteTime
        Invoke-Ui -Tip 'Decrease relative volume of the selected action'
        Wait-Pass { (Get-Item $PlaylistFile).LastWriteTime -gt $mid -and (& $volume 'Flute music') -eq $flute0 -and (& $others) -eq $others0 } 10 "after 'Decrease': saved again, 'Flute music' back to $flute0, the other actions still unchanged"
        Wait-Pass { (& $saves) -ge 2 } 5 'log: a second "Saved playlist" line for the second change'
    }
}

$Scenarios.S7 = @{ Title = 'Playback: next, pause, resume, next, reset (plays sound)'; Sound = $true; Body = {
        Invoke-Ui -Tip 'Start next action "Flute music"'
        Wait-Pass { Get-LogSince $script:ScenarioStart | Where-Object { $_ -match "Started main action 'Flute music'" } } 5 'log: "Started main action ''Flute music''"'
        Wait-Pass { (Get-NowName) -eq 'Flute music' } 5 "Now panel: 'Flute music'"
        Assert-True ((Get-NextName) -eq 'Love letters') "next action: 'Love letters' (found '$(Get-NextName)')"
        $p1 = Get-PlayingPositions; Start-Sleep 2; $p2 = Get-PlayingPositions
        Assert-True ($p1.Count -ge 1 -and ($p1 -join ',') -ne ($p2 -join ',')) "playing position advances ($($p1 -join ',') -> $($p2 -join ','))"
        Assert-True ((Get-ClockSeconds) -ge 1) "clock runs ($(Get-ClockSeconds) s)"
        Save-Shot "$Out\S7a-playing.png"

        Invoke-Ui -Tip 'Pause playback'
        Wait-Pass { Test-Enabled 'Resume playback' } 5 'after pause: "Resume" enabled'
        $c1 = Get-ClockSeconds; $q1 = Get-PlayingPositions; Start-Sleep 2; $c2 = Get-ClockSeconds; $q2 = Get-PlayingPositions
        Assert-True ($c1 -eq $c2) "after pause: clock stands ($c1 -> $c2)"
        Assert-True ($q1.Count -ge 1 -and ($q1 -join ',') -eq ($q2 -join ',')) "after pause: the paused position is shown and stands ($($q1 -join ',') -> $($q2 -join ','))"
        Assert-True ((Get-NowName) -eq 'Flute music') "after pause: Now panel still 'Flute music'"
        Save-Shot "$Out\S7b-paused.png"

        Invoke-Ui -Tip 'Resume playback'
        Start-Sleep 2
        Assert-True ((Get-ClockSeconds) -gt $c2) "after resume: clock runs again ($c2 -> $(Get-ClockSeconds))"

        Invoke-Ui -Tip 'Start next action "Love letters"'
        Wait-Pass { (Get-NowName) -eq 'Love letters' } 5 "after next: Now panel 'Love letters'"
        Wait-Pass { Get-LogSince $script:ScenarioStart | Where-Object { $_ -match "Started main action 'Love letters'" } } 5 'log: "Started main action ''Love letters''"'
        Save-Shot "$Out\S7c-next.png"
        # "Big Ben chime" (trigger at playlist clock 5 s) is disabled in the committed example: it must not start
        $clock = Get-ClockSeconds
        $ben = @(Get-LogSince $script:ScenarioStart | Where-Object { $_ -match "Started parallel action 'Big Ben chime, 5 sec after start'" })
        Assert-True ($ben.Count -eq 0) "disabled 'Big Ben chime' not started (clock at $clock s, its trigger at 5 s$(if ($ben.Count) { ": $($ben[0])" }))"

        Invoke-Ui -Tip 'Reset the list'
        Wait-Pass { (Get-NowName) -eq 'No action' } 5 "after reset: Now panel 'No action'"
        Assert-True ((Get-NextName) -eq 'Flute music') "after reset: next action 'Flute music' (found '$(Get-NextName)')"
        Assert-True ((Get-ClockSeconds) -eq 0) "after reset: clock 00:00:00 ($(Get-ClockSeconds))"
        Assert-True ((Get-PlayingPositions).Count -eq 0) 'after reset: nothing plays'
        Save-Shot "$Out\S7d-reset.png"
    }
}

$Scenarios.S8 = @{ Title = 'Triggered start: "Big Ben chime" at playlist clock 5 s (plays sound)'; Sound = $true; Playlist = $BigBenFile; Body = {
        # A player of its own on the copy with "Big Ben chime" enabled (disabled in the committed example)
        $script:Info += $script:BigBenNote
        Invoke-Ui -Tip 'Start the playlist in passive mode'
        Wait-Pass { Get-LogSince $script:ScenarioStart | Where-Object { $_ -match 'Playlist started in waiting mode' } } 5 'log: "Playlist started in waiting mode."'
        Wait-Pass { Get-LogSince $script:ScenarioStart | Where-Object { $_ -match "Trigger 'Big Ben chime, 5 sec after start' activated because 'playlist clock' position is between .* must be 5000\." } } 9 'log: trigger of "Big Ben chime" activated at 5000 ms'
        Wait-Pass { Get-LogSince $script:ScenarioStart | Where-Object { $_ -match "Started parallel action 'Big Ben chime, 5 sec after start'" } } 3 'log: "Started parallel action ''Big Ben chime...''"'
        Start-Sleep 2
        $pos = Get-PlayingPositions
        Assert-True ($pos.Count -ge 1 -and ($pos -join ',') -ne '00:00') "Big Ben plays (position $($pos -join ','))"
        Save-Shot "$Out\S8-big-ben.png"
        Invoke-Ui -Tip 'Reset the list'
        Wait-Pass { (Get-PlayingPositions).Count -eq 0 } 5 'after reset: nothing plays'
    }
}

# S9 to S30: output\output-levels.ps1 (all play sound); S31: load\load-time.ps1 (a player of its own, silent)
Add-OutputScenarios $Scenarios
Add-LoadScenarios $Scenarios

#endregion


#region Run

# -Silent: only the scenarios that press no transport button (no Sound flag, no output block); unknown names stay
if ($Silent) { $Scenario = @($Scenario | Where-Object { -not $Scenarios.Contains($_) -or -not ($Scenarios[$_].Sound -or $Scenarios[$_].Output) }) }
$unknown = @($Scenario | Where-Object { -not $Scenarios.Contains($_) })
if ($unknown.Count -gt 0) { throw "Unknown scenario(s): $($unknown -join ', '); known: $($Scenarios.Keys -join ', ')." }
if ($Scenario.Count -eq 0) { throw 'No scenario to run.' }

$results = @()
$script:Builds = @()
$runStart = Get-Date
Initialize-WorkCopy

foreach ($s in $Scenario) {
    $def = $Scenarios[$s]
    if (-not $def) { Write-Warning "Unknown scenario $s"; continue }

    $script:Checks = @()
    $script:Info = @()
    $script:Invalid = @()
    $t0 = Get-Date
    $script:ScenarioStart = $t0
    $err = $null
    $until = $null

    try {
        if ($def.Output) {
            # One pass per output playlist ("Output levels.tpl" for S9 to S16, "Output levels 2.tpl" for S17 to S25,
            # "... 3.tpl" for S26 to S29, "... 4.tpl" for S30), judged scenario by scenario. A pass stops the example's
            # player and starts one of its own.
            $script:PlayerPlaylist = 'output'
            if (Use-OutputBlock $def.Output $Out) {
                $script:Builds += (Get-Item 'C:\Temp\next-player\run\Debug\NextPlayer.exe').LastWriteTime.ToString('yyyy-MM-dd HH:mm:ss')
            }

            $t0, $until = Get-OutputWindow $s
            if (-not $t0) { $t0 = $script:ScenarioStart }
            if ($script:OL.Error) { $script:Info += "pass aborted at $($script:OL.Error)" }
        }
        elseif (-not $def.OwnPlayer) {
            # An OwnPlayer scenario (S31) starts and stops its players itself (Use-Player)
            Use-Player $(if ($def.Playlist) { $def.Playlist } else { $PlaylistFile })
        }

        & $def.Body
    }
    catch { $err = "$($_.Exception.Message) [$($_.InvocationInfo.ScriptLineNumber)]" }

    if (-not $def.Output) { Start-Sleep -Milliseconds 500 }
    $crash = @(Get-CrashEvents $t0)
    $logErr = @(Get-LogErrors $t0 $until)
    if ($crash.Count -gt 0) {
        Assert-True $false "player crashed: $($crash -join ' || ')"
        # Windows Error Reporting keeps a crashed process for a while; the next scenario needs a new player.
        $id = Get-PlayerPid
        if ($id) { Wait-Process -Id $id -Timeout 90 -ErrorAction Ignore }
    }

    if ($logErr.Count -gt 0) { Assert-True $false "log errors: $($logErr -join ' || ')" }
    if ($err) { Assert-True $false "aborted: $err" }

    $failed = @($script:Checks | Where-Object { -not $_.Ok })
    $pass = $failed.Count -eq 0 -and $script:Checks.Count -gt 0
    $r = [pscustomobject]@{
        Id      = $s
        Title   = $def.Title
        Pass    = $pass -and $script:Invalid.Count -eq 0
        Result  = if ($script:Invalid.Count -gt 0) { 'NOT VALID' } elseif ($pass) { 'PASS' } else { 'FAIL' }
        Seconds = [math]::Round(($(if ($until) { $until } else { Get-Date }) - $t0).TotalSeconds, 1)
        Checks  = $script:Checks
        Invalid = $script:Invalid
        Info    = $script:Info
    }
    $results += $r
    '{0} {1}  {2} ({3} s)' -f $r.Result, $s, $def.Title, $r.Seconds
    $r.Invalid | ForEach-Object { "     - not valid: $_" }
    $failed | ForEach-Object { "     - $($_.Text)" }

    # A crashed player is gone; close whatever dialog is still open before the next scenario.
    try {
        if (Get-PlayerPid) {
            Get-PlayerWindowElements | Where-Object { $_.Current.Name -notlike '*NexT Player' } | ForEach-Object {
                try { $_.GetCurrentPattern([System.Windows.Automation.WindowPattern]::Pattern).Close() } catch { }
            }
        }
    }
    catch { Write-Warning "Closing the dialogs after $s failed: $_" }
}

Stop-SmokePlayer
$branch = git -C $SourceTree rev-parse --abbrev-ref HEAD
$head = git -C $SourceTree log -1 --format='%h %s'
$md = @("# UI smoke tests, $($runStart.ToString('yyyy-MM-dd HH:mm'))", '',
    "Build: NextPlayer.exe of $(($script:Builds | Select-Object -Unique) -join ', ') (one entry per build the player started from), tree $SourceTree, branch $branch, HEAD $head (plus its working tree; the example playlist as in HEAD of $($script:Repo)).",
    "Run from the copy C:\Temp\next-player\run\Debug; playlist $PlaylistFile$(if ($DropWasapiEnvironment) { ' without its WASAPI environment' })$(if ($Scenario -contains 'S8') { "; S8: $BigBenFile" })$(if ($Scenario -contains 'S31') { "; S31: Load fresh.tpl and Load saved.tpl in $script:LoadFolder" })$(($script:OutputPasses.Keys | Sort-Object | ForEach-Object { $p = $script:OutputPasses[$_]; "; $($p.Scenarios): $($p.Playlist) with -Levels, level lines in $(Join-Path $Out $script:OutputBlocks[$_].LevelFile)" }) -join '')."
    "Windows $([Environment]::OSVersion.Version), PowerShell $($PSVersionTable.PSVersion).", '',
    '| Scenario | Result | Time |', '|---|---|---|')
$md += $results | ForEach-Object { "| $($_.Id) $($_.Title) | $($_.Result) | $($_.Seconds) s |" }
$md += ''
foreach ($r in $results) {
    $md += "## $($r.Id) $($r.Title)", ''
    $md += $r.Invalid | ForEach-Object { "- NOT VALID $_" }
    $md += $r.Checks | ForEach-Object { "- $(if ($_.Ok) { 'ok  ' } else { 'FAIL' }) $($_.Text)" }
    $md += $r.Info | ForEach-Object { "- info: $_" }
    $md += ''
}
$md | Set-Content (Join-Path $Out 'results.md') -Encoding utf8
"Results: $(Join-Path $Out 'results.md')"
if (@($results | Where-Object { -not $_.Pass }).Count -gt 0) { exit 1 }
exit 0

#endregion
