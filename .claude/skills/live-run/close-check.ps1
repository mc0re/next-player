# Closes the player of the run through its window (as a user would), notes every box that appears on the way,
# then the log's warnings and errors since the start, crash events and the copy's saved settings.
# Dot-source live-lib.ps1 and box-lib.ps1 first.
param([string]$Tag = 'close', [int]$AnswerBoxWith = 0)

$id = Get-PlayerPid
if (-not $id) { throw 'No player of this run is running.' }
$started = (Get-Process -Id $id).StartTime
$cfg = Get-ChildItem "$env:LOCALAPPDATA\MC\NextPlayer.exe_Url_*\*\user.config" -ErrorAction Ignore |
    Sort-Object LastWriteTime -Descending | Select-Object -First 1
$cfgBefore = if ($cfg) { $cfg.LastWriteTime }
$t0 = Get-Date
Write-J "=== $Tag (player $id, running since $($started.ToString('HH:mm:ss')))"
(Get-PlayerWindow).GetCurrentPattern([System.Windows.Automation.WindowPattern]::Pattern).Close()
$seen = @{}
while (((Get-Date) - $t0).TotalSeconds -lt 30) {
    $p = Get-Process -Id $id -ErrorAction Ignore
    if (-not $p -or $p.HasExited) { break }
    try {
        foreach ($box in Get-MessageBox) {
            $info = Get-BoxInfo $box
            if ($seen.ContainsKey($info)) { continue }
            $seen[$info] = $true
            Write-J ("  +{0:0.0}s box: {1}" -f ((Get-Date) - $t0).TotalSeconds, $info)
            if ($AnswerBoxWith) { Press-BoxButton $box $AnswerBoxWith; Write-J "  pressed button $AnswerBoxWith" }
        }
    }
    catch { }
    Start-Sleep -Milliseconds 300
}
$p = Get-Process -Id $id -ErrorAction Ignore
Write-J ("  process ended: {0} after {1:0.0} s" -f (-not $p -or $p.HasExited), ((Get-Date) - $t0).TotalSeconds)
Start-Sleep -Seconds 1
$errs = @(Get-LogSince $started | Where-Object { $_ -match '\[(ERR|FTL|WRN)\]|Exception' })
Write-J "  log warnings and errors since the start: $($errs.Count)"
$errs | Select-Object -First 15 | ForEach-Object { Write-J "   $_" }
$crash = @(Get-CrashEvents $started)
Write-J "  crash events: $($crash.Count) $($crash -join ' / ')"
if ($cfg) {
    $cfg.Refresh()
    Write-J "  $($cfg.FullName) written: before $($cfgBefore.ToString('HH:mm:ss')), now $($cfg.LastWriteTime.ToString('HH:mm:ss'))"
    foreach ($n in 'LastPlaylistFile', 'AddPlace') {
        $v = Select-String -Path $cfg.FullName -Pattern "name=`"$n`"" -Context 0, 1 | ForEach-Object { $_.Context.PostContext.Trim() }
        Write-J "  $n = $v"
    }
}
