Status: 2026-12-26 - the level measurement and its log for test runs are built (Claus); `player.ps1 start -Copy -Levels` and `Get-OutputLevels` in `smoke-lib.ps1` are built (Steve). Next: the playlist with generated tones and the scenarios (Vibeke), the level meter in the "Physical channel" editor (Anna, Wendy).

# Smoke test on the real output

## Goal

The UI smoke test (`.claude/tests/ui/run-smoke.ps1`) must detect whether these work, by checking what really goes
to the outputs, not what the rows and the log say:

- main playback and parallel playback;
- a volume effect on a main action and on a parallel action;
- a panning effect on a main action and on a parallel action.

## Why

Unit tests and the smoke test passed while the user could not hear the panning effect of the example playlist and a
manual start ignored its marks (2026-12-26). The present scenarios read row states, positions and log lines; none
reads the signal.

## The measurement (built)

- Each physical channel has a meter: `AudioPhysicalChannel.LevelMeter` (`OutputLevelMeter`,
  `AudioChannelLibrary/Audio channels`). Every `VolumeProvider.Read` adds the samples it has just written for its
  device channel (after volume, effects, panning, link volume, delay and mute; silence counts too): the peak and the
  sum of squares, once per buffer, lock-free, without allocation, on NAudio's playback thread. Files, the test tone
  of the channel editor and the voice feedback all play through a `VolumeProvider`, so all are measured.
- `LevelMeter.ReadAndReset()` (any thread) returns an `OutputLevel` (`Peak`, `Rms`, 1 = full scale) of everything
  played since the last read and starts again from silence. With one source on the channel both values are exact;
  with several at once the peak is the largest of their samples and the RMS that of all their samples together, not
  of the mix the device makes.
- One reader at a time: a second reader takes away what the first would have seen. The level log below and a meter
  in the editor must not run together; if both are wanted, a sampler that reads every channel on a timer and keeps
  the last values for any number of readers goes in between.

## How a script reads it (built)

- The application setting `outputLevels:logIntervalMs` in `NextPlayer.exe.config` (`<appSettings>`) switches on
  `NextPlayer/Audio/OutputLevelLog.vb`: every that many milliseconds (250 is a good value) it reads all meters of
  the current audio environment on a pool thread and writes a Debug line to the Serilog log
  (`C:\Temp\NextPlayer*.log`). Without the setting nothing runs. Set it only in a test copy
  (`C:\Temp\next-player\run\<Configuration>\NextPlayer.exe.config`), never in `NextPlayer/app.config`.
- At start: `Output levels are logged every 250 ms (peak/rms per physical channel).` Then lines like
  `Output levels: 1 'Left' 0.5000/0.3536; 2 'Right' 0.0250/0.0177`: per physical channel its number, its
  description in quotes and `peak/rms` with four decimals (invariant culture), separated by `; `.
- A line is written while any channel has a level above zero, and once more after all have fallen silent (also the
  first line after the start). No line for a while means silence.
- The log rolls at 100 KB (`app.config`): a line is about 80 bytes plus 40 per channel, so at 4 lines a second a
  file lasts a few minutes; read all `NextPlayer*.log` files. The time stamps of the level lines and of the start
  lines ("Started main action ...") come from the same log, so a script can attribute levels to starts.
- `player.ps1 start <tpl> -Copy -Levels [-LevelInterval <ms>]` (default 250) writes the setting into the copy's
  config; `status` shows `levels: logged every 250 ms`. In a smoke script `$script:SmokeLevels = 250` before
  `Start-SmokePlayer` does the same, and `Get-OutputLevels [since]` (`smoke-lib.ps1`) returns the lines as objects,
  one per channel and line: `Time`, `Channel`, `Name`, `Peak`, `Rms`.

## The tests (built)

- `OutputLevelMeterTest`: peak, RMS, reset, NaN, many threads at once.
- `AudioOutputTest.VolumeProvider_*Level*`, `_Muted_SilenceMeasured`: level 0 before a read, the level of the
  written samples, the level follows the volume (half the volume, half the peak and RMS), muted is silence.
- `FilePlaybackTest.OutputLevel_*`: the example's set-up (a real `NAudioPlayer`, two test outputs left and right):
  zero before the start; the panning effect moves the level from the left channel to the right one.

## Approach of the smoke test (proposed)

- A playlist of its own with generated tones (a different frequency or a one-sided file per action), so a level on
  the left or right output can be attributed: silence before the start, level while playing, the level following
  the volume effect's curve, the left/right ratio following the panning effect's curve, for main and for parallel.
- The computer volume stays 0: the measurement sits before the device, so no sound is needed.

## Open questions

- Is a loopback capture of the device wanted as well (proves the device really received the signal, but depends on
  the device and on the volume setting)?
- Tolerances of the level comparison on a loaded or locked machine.
- Does the editor's meter need a peak hold or a decay? The meter gives the raw values per read; the view decides.
