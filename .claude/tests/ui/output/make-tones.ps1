<#
.SYNOPSIS
    Writes the tone files of "Output levels.tpl" (the output level smoke tests S9 to S16) into <Folder>\tones.

.DESCRIPTION
    Mono, 16 bit PCM, 44 100 Hz. The tones are cosines of amplitude 23170 / 32768 (0.7071, -3 dBFS) whose crests
    fall on samples (441 Hz: 100 samples a period, 882 Hz: 50), so the peak of any 250 ms window is the amplitude
    itself; 10 ms fades at both ends keep the starts free of clicks. Same bytes on every run, about 6 MB in all:
    generated for each run, not committed (tones/ is ignored by git).

.PARAMETER Folder
    The folder of the playlist (copy); the files go to its subfolder "tones". Default: this script's folder.

.EXAMPLE
    & .\.claude\tests\ui\output\make-tones.ps1 -Folder C:\Temp\next-player\output-smoke-test\round1\output
#>
param([string]$Folder = $PSScriptRoot)

$ErrorActionPreference = 'Stop'

$rate = 44100
$amplitude = 23170
$fadeSamples = 441

$files = @(
    @{ Name = 'main-441Hz-10s.wav'; Hz = 441; Seconds = 10 }
    @{ Name = 'main-441Hz-15s.wav'; Hz = 441; Seconds = 15 }
    @{ Name = 'parallel-882Hz-2s.wav'; Hz = 882; Seconds = 2 }
    @{ Name = 'parallel-882Hz-10s.wav'; Hz = 882; Seconds = 10 }
    @{ Name = 'parallel-882Hz-15s.wav'; Hz = 882; Seconds = 15 }
    @{ Name = 'silence-20s.wav'; Hz = 0; Seconds = 20 }
)


function New-Samples([int]$Hz, [int]$Seconds) {
    $count = $rate * $Seconds
    $samples = New-Object 'int16[]' $count
    if ($Hz -eq 0) { return , $samples }

    # One period, then copied over the whole length
    $period = $rate / $Hz
    $one = New-Object 'int16[]' $period
    for ($k = 0; $k -lt $period; $k++) {
        $one[$k] = [int16][Math]::Round($amplitude * [Math]::Cos(2 * [Math]::PI * $k / $period))
    }

    for ($start = 0; $start -lt $count; $start += $period) {
        [Array]::Copy($one, 0, $samples, $start, [Math]::Min($period, $count - $start))
    }

    # Raised-cosine fades
    for ($i = 0; $i -lt $fadeSamples; $i++) {
        $gain = 0.5 - 0.5 * [Math]::Cos([Math]::PI * $i / $fadeSamples)
        $samples[$i] = [int16][Math]::Round($samples[$i] * $gain)
        $samples[$count - 1 - $i] = [int16][Math]::Round($samples[$count - 1 - $i] * $gain)
    }

    , $samples
}


function Write-Wave([string]$Path, [int16[]]$Samples) {
    $dataBytes = $Samples.Length * 2
    $stream = [IO.File]::Create($Path)
    $w = New-Object IO.BinaryWriter($stream)

    try {
        $w.Write([Text.Encoding]::ASCII.GetBytes('RIFF'))
        $w.Write([int](36 + $dataBytes))
        $w.Write([Text.Encoding]::ASCII.GetBytes('WAVEfmt '))
        $w.Write([int]16)                # fmt chunk size
        $w.Write([int16]1)               # PCM
        $w.Write([int16]1)               # mono
        $w.Write([int]$rate)
        $w.Write([int]($rate * 2))       # bytes a second
        $w.Write([int16]2)               # block align
        $w.Write([int16]16)              # bits a sample
        $w.Write([Text.Encoding]::ASCII.GetBytes('data'))
        $w.Write([int]$dataBytes)

        $bytes = New-Object 'byte[]' $dataBytes
        [Buffer]::BlockCopy($Samples, 0, $bytes, 0, $dataBytes)
        $w.Write($bytes)
    }
    finally {
        $w.Dispose()
    }
}


$target = Join-Path $Folder 'tones'
$null = New-Item -ItemType Directory -Force $target

foreach ($f in $files) {
    $path = Join-Path $target $f.Name
    Write-Wave $path (New-Samples $f.Hz $f.Seconds)
    '{0,-24} {1,9:N0} bytes' -f $f.Name, (Get-Item $path).Length
}
