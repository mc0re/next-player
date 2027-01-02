<#
.SYNOPSIS
    Scenario S31 of the UI smoke tests: how long a large playlist takes to load (dot-sourced by run-smoke.ps1).

.DESCRIPTION
    Add-LoadScenarios $Scenarios adds S31. It generates the load playlists with make-load-playlist.ps1 (defaults:
    72 rows of 40 mono WAV files of 180 s, 606 MB, 8 of them through \\localhost\<drive>$) into the shared folder
    $script:LoadFolder (C:\Temp\next-player\load-playlist; the WAV files are kept between runs, about 30 s to write
    the first time, the playlists are written anew every run because the player saves "Load fresh.tpl" after
    measuring it), then starts a player of its own (-Copy, no -Levels) on "Load fresh.tpl" and one on
    "Load saved.tpl", one after the other. Nothing is pressed: silent.

    Measured by the player itself: after "Loading playlist '<path>'." it logs
    "Playlist load: <moment> after <N> ms; <R> waveform requests took <T> ms on the UI thread, <C> waveforms computed."
    for the moments "rows shown" (1, the UI responds), "commands enabled" (2, the playlist can be used), "UI idle",
    "waveforms done" and "background work done" (3; "background work still running" after 10 minutes). The lines are
    matched to this run's load by the path and by their time (the log is shared with other players): a line counts
    only when its time after the "Loading playlist" line agrees with its <N> within $script:LoadLineSlack ms.

    Judged against $script:LoadLimits (see smoke-tests.md, S31, for the measured values behind them). NOT VALID when
    less than $script:LoadMinFreeMemoryGB of memory is free, the network path does not answer, the files cannot be
    written, or the player logs no "Playlist load:" line for the load (a build without the measurement).
#>

$script:LoadDir = $PSScriptRoot
$script:LoadFolder = 'C:\Temp\next-player\load-playlist'
$script:LoadRows = 72
$script:LoadFileCount = 40
$script:LoadFileDuration = '03:00'
$script:LoadMinFreeMemoryGB = 2
$script:LoadMinFreeDiskGB = 2
$script:LoadLineSlack = 500
# Measured on this machine (2027-01-02, 16 logical processors): rows shown 3.0 to 4.0 s, commands enabled 0.1 to
# 1.7 s later, background work done 3.5 to 6.3 s (saved) and about 29 s (fresh: the true peaks are measured on
# three workers, about 2 s a file; 80 to 88 s with one worker), 213 to 222 waveform requests taking 17 to 25 ms on the UI thread, 41 computed.
# Before the load-time work: 13.7 to 14.2 s for (1) and (2), 3139 requests taking 6.7 to 7.4 s, (3) 13.8 s saved.
# The times get a factor of about 2.5 to 3 (a loaded machine must not fail them; they catch a stall or the old
# 14 s); the waveform requests' count and UI time are the load-independent signal (10 and 2.7 times the measured).
$script:LoadLimits = [ordered]@{
    RowsShownMs       = 10000
    CommandsEnabledMs = 12000
    BackgroundDoneMs  = @{ fresh = 240000; saved = 20000 }
    RequestUiMs       = 250
    Requests          = 600
}


function Initialize-LoadPlaylists {
    # Writes the WAV files when missing and both playlists anew; returns a reason when it cannot (NOT VALID), else
    # $null. Sets $script:LoadGenerated to whether WAV files were written now (their bytes are then in the file cache).
    $files = Join-Path $script:LoadFolder 'files'
    $have = @(Get-ChildItem $files -Filter '*.wav' -ErrorAction Ignore).Count
    $script:LoadGenerated = $have -lt $script:LoadFileCount

    if ($script:LoadGenerated) {
        $free = (Get-PSDrive ($script:LoadFolder.Substring(0, 1))).Free / 1GB
        if ($free -lt $script:LoadMinFreeDiskGB) { return "only $([math]::Round($free, 1)) GB free on the disk of $script:LoadFolder; the files need 0.6 GB (at least $script:LoadMinFreeDiskGB GB required)" }
    }

    Get-ChildItem $script:LoadFolder -Filter '*.bak' -ErrorAction Ignore | Remove-Item
    $summary = & (Join-Path $script:LoadDir 'make-load-playlist.ps1') -Folder $script:LoadFolder
    $script:Info += "load playlists: $summary$(if ($script:LoadGenerated) { ' (WAV files written in this run)' } else { ' (WAV files kept from an earlier run)' })"

    $net = Get-ChildItem $files -Filter 'net-*.wav' | Select-Object -First 1
    $unc = "\\localhost\$($net.FullName.Substring(0, 1).ToLowerInvariant())`$" + $net.FullName.Substring(2)
    if (-not (Test-Path $unc)) { return "the network path $unc does not answer (administrative share off?)" }

    $null
}


function Read-LoadTiming([string]$Playlist, [datetime]$Since) {
    # The "Playlist load:" lines of the last load of $Playlist since $Since: one object with the load's start and, per
    # moment, the first line whose log time agrees with its own elapsed time (other players may log meanwhile).
    $inv = [Globalization.CultureInfo]::InvariantCulture
    $time = '^(\d{4}-\d\d-\d\d \d\d:\d\d:\d\d\.\d{3}) '
    $lines = @(Get-LogSince $Since)
    $loading = "Loading playlist '$([regex]::Escape($Playlist))'\."
    $first = -1

    for ($i = $lines.Count - 1; $i -ge 0; $i--) {
        if ($lines[$i] -match $loading -and $lines[$i] -match $time) { $first = $i; break }
    }

    if ($first -lt 0) { return $null }

    $start = [datetime]::ParseExact(([regex]::Match($lines[$first], $time)).Groups[1].Value, 'yyyy-MM-dd HH:mm:ss.fff', $inv)
    # The counts are running totals: Total keeps the largest of each
    $r = [ordered]@{ Start = $start; Moments = [ordered]@{}; Total = [pscustomobject]@{ Requests = 0; RequestMs = 0; Computed = 0 }; Lines = @() }
    $pattern = $time + '.*?\] Playlist load: (?<m>.+?) after (?<ms>\d+) ms; (?<r>\d+) waveform requests took (?<t>\d+) ms on the UI thread, (?<c>\d+) waveforms computed\.'

    for ($i = $first + 1; $i -lt $lines.Count; $i++) {
        if ($lines[$i] -match "Loading playlist '") { break }
        if ($lines[$i] -notmatch $pattern) { continue }

        $at = [datetime]::ParseExact($Matches[1], 'yyyy-MM-dd HH:mm:ss.fff', $inv)
        $m = [pscustomobject]@{ Moment = $Matches['m']; Ms = [int]$Matches['ms']; Requests = [int]$Matches['r']
            RequestMs = [int]$Matches['t']; Computed = [int]$Matches['c'] }
        if ([math]::Abs(($at - $start).TotalMilliseconds - $m.Ms) -gt $script:LoadLineSlack) { continue }
        if ($r.Moments.Contains($m.Moment)) { continue }

        $r.Moments[$m.Moment] = $m
        foreach ($k in 'Requests', 'RequestMs', 'Computed') { $r.Total.$k = [math]::Max($r.Total.$k, $m.$k) }
        $r.Lines += $lines[$i]
    }

    [pscustomobject]$r
}


function Wait-LoadTiming([string]$Playlist, [datetime]$Since, [int]$Seconds) {
    # Polls the log until the load's background work is done (or reported still running) and the window was idle, or
    # the time is up.
    $deadline = (Get-Date).AddSeconds($Seconds)

    do {
        $t = Read-LoadTiming $Playlist $Since
        $ended = $t -and ($t.Moments.Contains('background work done') -or $t.Moments.Contains('background work still running'))
        if ($ended -and $t.Moments.Contains('UI idle')) { return $t }
        Start-Sleep -Milliseconds 500
    } while ((Get-Date) -lt $deadline)

    Read-LoadTiming $Playlist $Since
}


function Test-PlaylistLoad([string]$Label, [string]$Playlist) {
    # Starts a player of this run on the playlist, reads its load lines and judges them; adds an info line with the
    # numbers. $false when the load could not be judged (NOT VALID set).
    $L = $script:LoadLimits
    if (Get-PlayerPid) { Stop-SmokePlayer }
    $script:PlayerPlaylist = $null
    $since = Get-Date
    Use-Player $Playlist
    $seen = ((Get-Date) - $since).TotalSeconds
    $bgLimit = $L.BackgroundDoneMs[$Label]
    $wait = [math]::Ceiling($bgLimit / 1000) + 15
    $t = Wait-LoadTiming $Playlist $since $wait
    $name = [IO.Path]::GetFileName($Playlist)

    if (-not $t) { Set-NotValid "${Label}: no line `"Loading playlist '$Playlist'.`" in the log"; return $false }
    if (-not $t.Moments.Contains('rows shown')) {
        Set-NotValid "${Label}: no 'Playlist load: rows shown' line after the load of $name (a build without the load measurement?)"
        return $false
    }

    $loaded = @(Get-LogSince $since | Where-Object { $_ -match "Loaded playlist '.*$([regex]::Escape($name))', (\d+) items\." })
    $items = if ($loaded.Count) { [int]([regex]::Match($loaded[-1], ', (\d+) items\.')).Groups[1].Value } else { 0 }
    Assert-True ($items -eq $script:LoadRows) "${Label}: log 'Loaded playlist ''...$name'', $script:LoadRows items.' (found $items)"
    $rows = @(Get-PlaylistRows)
    Assert-True ($rows.Count -eq $script:LoadRows) "${Label}: the playlist shows $script:LoadRows rows (found $($rows.Count))"

    $mo = $t.Moments
    $rowsMs = $mo['rows shown'].Ms
    Assert-True ($rowsMs -le $L.RowsShownMs) "${Label}: (1) rows shown after $rowsMs ms (at most $($L.RowsShownMs))"

    if ($mo.Contains('commands enabled')) {
        $cmdMs = $mo['commands enabled'].Ms
        Assert-True ($cmdMs -le $L.CommandsEnabledMs) "${Label}: (2) commands enabled after $cmdMs ms, $($cmdMs - $rowsMs) ms after the rows (at most $($L.CommandsEnabledMs))"
    }
    else { Assert-True $false "${Label}: (2) no 'commands enabled' line" }

    if ($mo.Contains('background work done')) {
        $bgMs = $mo['background work done'].Ms
        Assert-True ($bgMs -le $bgLimit) "${Label}: (3) background work done after $bgMs ms (at most $bgLimit)"
    }
    elseif ($mo.Contains('background work still running')) { Assert-True $false "${Label}: (3) background work still running after $($mo['background work still running'].Ms) ms" }
    else { Assert-True $false "${Label}: (3) no 'background work done' line within $wait s of the start (at most $bgLimit ms)" }

    $last = $t.Total
    Assert-True ($last.RequestMs -le $L.RequestUiMs) "${Label}: $($last.Requests) waveform requests took $($last.RequestMs) ms on the UI thread (at most $($L.RequestUiMs) ms)"
    Assert-True ($last.Requests -le $L.Requests) "${Label}: $($last.Requests) waveform requests (at most $($L.Requests))"
    Assert-True ($last.Computed -ge $script:LoadFileCount) "${Label}: $($last.Computed) waveforms computed (at least one per file, $script:LoadFileCount)"

    # The durations are measured (fresh) or read (saved) in the background: every row on screen shows 03:00.
    $durations = @(Get-PlaylistDurations)
    $wrong = @($durations | Where-Object { $_ -ne $script:LoadFileDuration })
    Assert-True ($durations.Count -ge 1 -and $wrong.Count -eq 0) "${Label}: every duration on screen reads $script:LoadFileDuration ($($durations.Count) rows on screen$(if ($wrong.Count) { ", others: $(($wrong | Select-Object -Unique) -join ', ')" }))"

    $peak = (Get-Process -Id (Get-PlayerPid)).PeakWorkingSet64 / 1MB
    $fmt = { param($k) if ($mo.Contains($k)) { "$($mo[$k].Ms)" } else { '-' } }
    $script:Info += "${Label}: rows shown $(& $fmt 'rows shown') ms, commands enabled $(& $fmt 'commands enabled') ms, UI idle $(& $fmt 'UI idle') ms, waveforms done $(& $fmt 'waveforms done') ms, background work done $(& $fmt 'background work done') ms; $($last.Requests) waveform requests / $($last.RequestMs) ms on the UI thread, $($last.Computed) computed; peak working set $([math]::Round($peak)) MB; the script found the tool bar $([math]::Round($seen, 1)) s after its start call (copy and start included)"
    $true
}


function Add-LoadScenarios($Scenarios) {
    $Scenarios.S31 = @{ Title = 'Load time of a large playlist (72 rows, 606 MB)'; OwnPlayer = $true; Body = {
            $os = Get-CimInstance Win32_OperatingSystem
            $freeGb = [math]::Round($os.FreePhysicalMemory / 1MB, 1)
            $script:Info += "free memory at the start: $freeGb GB of $([math]::Round($os.TotalVisibleMemorySize / 1MB, 1)) GB; logical processors: $([Environment]::ProcessorCount)"
            if ($freeGb -lt $script:LoadMinFreeMemoryGB) { Set-NotValid "only $freeGb GB of memory free (at least $script:LoadMinFreeMemoryGB GB: the player holds about 1 GB of samples)"; return }

            $why = Initialize-LoadPlaylists
            if ($why) { Set-NotValid $why; return }

            if (Test-PlaylistLoad 'fresh' (Join-Path $script:LoadFolder 'Load fresh.tpl')) { Save-Shot "$Out\S31-load-fresh.png" }
            [void](Test-PlaylistLoad 'saved' (Join-Path $script:LoadFolder 'Load saved.tpl'))
            Stop-SmokePlayer
            $script:PlayerPlaylist = $null
        }
    }
}
