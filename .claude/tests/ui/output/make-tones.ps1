<#
.SYNOPSIS
    Writes the tone files of "Output levels.tpl" to "Output levels 4.tpl" (the output level smoke tests S9 to S30)
    into <Folder>\tones.

.DESCRIPTION
    16 bit PCM, 44 100 Hz, mono unless named "stereo". The tones are cosines of amplitude 23170 / 32768 (0.7071,
    -3 dBFS) whose crests fall on samples (441 Hz: 100 samples a period, 882 Hz: 50), so the peak of any 250 ms
    window is the amplitude itself and the RMS the amplitude x 0.7071; 10 ms fades at both ends keep the starts free
    of clicks. Besides plain tones: "stereo-..." has 441 Hz at 0.7071 on the left channel and 882 Hz at 0.3536
    (11585) on the right; "step-..." falls from 0.7071 to 0.3536 at 10 s (in 10 ms), so its level shows the playing
    position. Same bytes on every run, about 10 MB in all: generated for each run, not committed (tones/ is ignored
    by git).

.PARAMETER Folder
    The folder of the playlist (copy); the files go to its subfolder "tones". Default: this script's folder.

.EXAMPLE
    & .\.claude\tests\ui\output\make-tones.ps1 -Folder C:\Temp\next-player\output-smoke-test\round1\output
#>
param([string]$Folder = $PSScriptRoot)

$ErrorActionPreference = 'Stop'

$rate = 44100
$amplitude = 23170
$half = 11585
$fadeSamples = 441

$files = @(
    @{ Name = 'main-441Hz-10s.wav'; Hz = 441; Seconds = 10 }
    @{ Name = 'main-441Hz-15s.wav'; Hz = 441; Seconds = 15 }
    @{ Name = 'parallel-882Hz-2s.wav'; Hz = 882; Seconds = 2 }
    @{ Name = 'parallel-882Hz-10s.wav'; Hz = 882; Seconds = 10 }
    @{ Name = 'parallel-882Hz-15s.wav'; Hz = 882; Seconds = 15 }
    @{ Name = 'silence-20s.wav'; Hz = 0; Seconds = 20 }
    @{ Name = 'main-441Hz-2.5s.wav'; Hz = 441; Seconds = 2.5 }
    @{ Name = 'stereo-441Hz-L-882Hz-R-2.5s.wav'; Hz = 441; Seconds = 2.5; RightHz = 882; RightAmplitude = $half }
    @{ Name = 'step-441Hz-14s.wav'; Hz = 441; Seconds = 14; StepAt = 10; StepAmplitude = $half }
    @{ Name = 'parallel-882Hz-20s.wav'; Hz = 882; Seconds = 20 }
)


function New-Period([int]$Hz, [int]$Amplitude) {
    $period = $rate / $Hz
    $one = New-Object 'int16[]' $period
    for ($k = 0; $k -lt $period; $k++) {
        $one[$k] = [int16][Math]::Round($Amplitude * [Math]::Cos(2 * [Math]::PI * $k / $period))
    }

    , $one
}


function Copy-Period([int16[]]$One, [int16[]]$Samples, [int]$From, [int]$To) {
    # Repeats the period over $From (a period boundary) to $To (exclusive).
    for ($start = $From; $start -lt $To; $start += $One.Length) {
        [Array]::Copy($One, 0, $Samples, $start, [Math]::Min($One.Length, $To - $start))
    }
}


function New-Samples([int]$Hz, [double]$Seconds, [int]$Amplitude = $amplitude, [double]$StepAt = 0, [int]$StepAmplitude = 0) {
    $count = [int]($rate * $Seconds)
    $samples = New-Object 'int16[]' $count
    if ($Hz -eq 0) { return , $samples }

    # One period, then copied over the whole length
    $period = $rate / $Hz
    Copy-Period (New-Period $Hz $Amplitude) $samples 0 $count

    if ($StepAt -gt 0) {
        # From $StepAt on the lower amplitude, reached in a raised-cosine ramp of 10 ms
        $step = [int]($rate * $StepAt)
        Copy-Period (New-Period $Hz $StepAmplitude) $samples $step $count

        for ($i = 0; $i -lt $fadeSamples; $i++) {
            $a = $Amplitude + ($StepAmplitude - $Amplitude) * (0.5 - 0.5 * [Math]::Cos([Math]::PI * $i / $fadeSamples))
            $samples[$step + $i] = [int16][Math]::Round($a * [Math]::Cos(2 * [Math]::PI * (($step + $i) % $period) / $period))
        }
    }

    # Raised-cosine fades
    for ($i = 0; $i -lt $fadeSamples; $i++) {
        $gain = 0.5 - 0.5 * [Math]::Cos([Math]::PI * $i / $fadeSamples)
        $samples[$i] = [int16][Math]::Round($samples[$i] * $gain)
        $samples[$count - 1 - $i] = [int16][Math]::Round($samples[$count - 1 - $i] * $gain)
    }

    , $samples
}


function Join-Stereo([int16[]]$Left, [int16[]]$Right) {
    $both = New-Object 'int16[]' ($Left.Length * 2)
    for ($i = 0; $i -lt $Left.Length; $i++) {
        $both[2 * $i] = $Left[$i]
        $both[2 * $i + 1] = $Right[$i]
    }

    , $both
}


function Write-Wave([string]$Path, [int16[]]$Samples, [int]$Channels = 1) {
    $dataBytes = $Samples.Length * 2
    $stream = [IO.File]::Create($Path)
    $w = New-Object IO.BinaryWriter($stream)

    try {
        $w.Write([Text.Encoding]::ASCII.GetBytes('RIFF'))
        $w.Write([int](36 + $dataBytes))
        $w.Write([Text.Encoding]::ASCII.GetBytes('WAVEfmt '))
        $w.Write([int]16)                    # fmt chunk size
        $w.Write([int16]1)                   # PCM
        $w.Write([int16]$Channels)
        $w.Write([int]$rate)
        $w.Write([int]($rate * 2 * $Channels))   # bytes a second
        $w.Write([int16](2 * $Channels))     # block align
        $w.Write([int16]16)                  # bits a sample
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
    $step = if ($f.StepAt) { @{ StepAt = $f.StepAt; StepAmplitude = $f.StepAmplitude } } else { @{} }
    $samples = New-Samples $f.Hz $f.Seconds @step

    if ($f.RightHz) { Write-Wave $path (Join-Stereo $samples (New-Samples $f.RightHz $f.Seconds $f.RightAmplitude)) 2 }
    else { Write-Wave $path $samples }

    '{0,-32} {1,9:N0} bytes' -f $f.Name, (Get-Item $path).Length
}
