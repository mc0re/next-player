<#
.SYNOPSIS
    Writes a large playlist for measuring the load time of NexT Player: many file rows of long WAV files, some of them
    through a network path, and nothing that plays by itself.

.DESCRIPTION
    Into <Folder>\files: <Files> local WAV files and <NetworkFiles> more (16 bit PCM, 44 100 Hz, mono, <Seconds> s
    each): a tone under a slow, file-specific swell with short noise bursts, so each waveform has a shape of its own.
    Same bytes on every run; files already there with the right size are kept.
    Into <Folder>: two playlists built on the environment of ".claude/tests/ui/output/Output levels.tpl":
    - "Load fresh.tpl": nothing saved about the files (like a playlist of new files): durations, true peaks and
      formats are measured at the load;
    - "Load saved.tpl": time stamps, durations and true peaks saved (like a show that was opened before): only the
      waveforms and the format probes are computed at the load.
    Rows: every local file twice (main items, manual), then the network files once each, read through
    \\localhost\<drive>$ (an SMB path: the player treats it as a network place). All items are manual: nothing plays
    unless "Next" is pressed.

.PARAMETER Folder
    Where the playlists and the subfolder "files" go. Default C:\Temp\next-player\load-time\round1.

.EXAMPLE
    & .\.claude\tests\ui\load\make-load-playlist.ps1
    & .\.claude\scripts\player.ps1 start 'C:\Temp\next-player\load-time\round1\Load saved.tpl' -Copy -Owner wendy
#>
param(
    [string]$Folder = 'C:\Temp\next-player\load-time\round1',
    [int]$Files = 32,
    [int]$NetworkFiles = 8,
    [int]$Seconds = 180
)

$ErrorActionPreference = 'Stop'

$rate = 44100
$filesFolder = Join-Path $Folder 'files'
New-Item -ItemType Directory -Force $filesFolder | Out-Null

Add-Type -TypeDefinition @'
using System;
using System.IO;

public static class LoadTones
{
    // Writes one mono 16 bit WAV file; returns the largest absolute sample (0..1).
    public static double Write(string path, int index, int rate, int seconds)
    {
        int count = rate * seconds;
        double freq = 180.0 + 37.0 * index;
        double swell = 6.0 + (index % 7) * 3.5;
        uint seed = (uint)(12345 + index * 7919);
        short[] samples = new short[count];
        double peak = 0;

        for (int i = 0; i < count; i++)
        {
            double t = (double)i / rate;
            double env = 0.15 + 0.7 * Math.Abs(Math.Sin(Math.PI * t / swell));
            double v = env * Math.Sin(2 * Math.PI * freq * t);

            // A noise burst of 0.2 s every 5 s, shifted per file
            if (((int)(t * 5) + index) % 25 == 0)
            {
                seed = seed * 1664525 + 1013904223;
                v += 0.25 * ((seed >> 8) / 16777216.0 - 0.5);
            }

            // Fades of 10 ms at both ends
            double fade = Math.Min(1.0, Math.Min(i, count - 1 - i) / (rate * 0.01));
            v = Math.Max(-0.95, Math.Min(0.95, v * fade));
            short s = (short)Math.Round(v * 32767);
            samples[i] = s;
            peak = Math.Max(peak, Math.Abs(s / 32768.0));
        }

        using (var w = new BinaryWriter(File.Create(path)))
        {
            int bytes = count * 2;
            w.Write(new[] { 'R', 'I', 'F', 'F' }); w.Write(36 + bytes);
            w.Write(new[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' }); w.Write(16);
            w.Write((short)1); w.Write((short)1); w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16);
            w.Write(new[] { 'd', 'a', 't', 'a' }); w.Write(bytes);
            var buf = new byte[bytes];
            Buffer.BlockCopy(samples, 0, buf, 0, bytes);
            w.Write(buf);
        }

        return peak;
    }
}
'@

$expectedSize = 44 + $rate * $Seconds * 2
$all = @()

for ($i = 1; $i -le $Files + $NetworkFiles; $i++) {
    $isNetwork = $i -gt $Files
    $name = if ($isNetwork) { 'net-{0:00}.wav' -f ($i - $Files) } else { 'tone-{0:00}.wav' -f $i }
    $path = Join-Path $filesFolder $name
    $peakFile = "$path.peak"

    if (-not (Test-Path $path) -or (Get-Item $path).Length -ne $expectedSize -or -not (Test-Path $peakFile)) {
        $peak = [LoadTones]::Write($path, $i, $rate, $Seconds)
        Set-Content -Path $peakFile -Value $peak.ToString([Globalization.CultureInfo]::InvariantCulture)
    }

    $peak = [double]::Parse((Get-Content $peakFile), [Globalization.CultureInfo]::InvariantCulture)
    $full = (Resolve-Path $path).Path
    $drive = $full.Substring(0, 1).ToLowerInvariant()
    $all += [pscustomobject]@{
        Name = $name
        Path = if ($isNetwork) { "\\localhost\$drive`$" + $full.Substring(2) } else { "files/$name" }
        Time = (Get-Item $path).LastWriteTime
        Peak = $peak
        IsNetwork = $isNetwork
    }
}

$local = @($all | Where-Object { -not $_.IsNetwork })
$rows = @($local) + @($local) + @($all | Where-Object { $_.IsNetwork })

# The environment and the channels of the smoke playlist, the items replaced
$template = Get-Content -Raw (Join-Path $PSScriptRoot '..\output\Output levels.tpl')
$head = $template.Substring(0, $template.IndexOf('<Items>') + '<Items>'.Length)
$tail = $template.Substring($template.IndexOf('</Items>'))


function Get-Item-Xml($row, [int]$number, [bool]$saved) {
    $e = [Security.SecurityElement]
    $durationMs = $Seconds * 1000
    $saveLines = if ($saved) {
        $time = [Xml.XmlConvert]::ToString($row.Time, [Xml.XmlDateTimeSerializationMode]::Local)
        $peak = $row.Peak.ToString('R', [Globalization.CultureInfo]::InvariantCulture)
        "      <HasDuration>true</HasDuration>`r`n      <Duration>$durationMs</Duration>`r`n" +
        "      <FileToPlay>$($e::Escape($row.Path))</FileToPlay>`r`n      <FileTimestamp>$time</FileTimestamp>`r`n" +
        "      <TruePeak>$peak</TruePeak>`r`n"
    } else {
        "      <HasDuration>false</HasDuration>`r`n      <Duration>0</Duration>`r`n" +
        "      <FileToPlay>$($e::Escape($row.Path))</FileToPlay>`r`n"
    }

    @"

    <PlayerAction xsi:type="PlayerActionFile">
      <IsEnabled>true</IsEnabled>
      <Name>$number $($row.Name)</Name>
      <ExecutionType>MainStopPrev</ExecutionType>
      <DelayType>Manual</DelayType>
      <DelayReference>LastProducer</DelayReference>
      <DelayBefore>0</DelayBefore>
$saveLines      <IsMuted>false</IsMuted>
      <Volume>0.5</Volume>
      <SoundPositionMode>Panning</SoundPositionMode>
      <Balance>0</Balance>
      <X>0</X>
      <Y>0</Y>
      <Z>0</Z>
      <StartPosition>0</StartPosition>
      <StopPosition>0</StopPosition>
    </PlayerAction>
"@
}


foreach ($variant in @(@{ Name = 'Load fresh.tpl'; Saved = $false }, @{ Name = 'Load saved.tpl'; Saved = $true })) {
    $items = New-Object Text.StringBuilder
    $n = 0

    foreach ($row in $rows) {
        $n++
        [void]$items.Append((Get-Item-Xml $row $n $variant.Saved).TrimEnd("`r", "`n"))
    }

    $text = $head + $items.ToString() + "`r`n  " + $tail
    [IO.File]::WriteAllText((Join-Path $Folder $variant.Name), $text, (New-Object Text.UTF8Encoding($true)))
}

$bytes = ($all | ForEach-Object { (Get-Item (Join-Path $filesFolder $_.Name)).Length } | Measure-Object -Sum).Sum
"{0} rows, {1} files ({2} through \\localhost), {3:N0} MB in all, in {4}" -f $rows.Count, $all.Count, $NetworkFiles, ($bytes / 1MB), $Folder
