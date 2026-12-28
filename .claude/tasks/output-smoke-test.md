Status: 2026-12-27 - the level measurement and its log (Claus), `player.ps1 start -Copy -Levels`, the playlist of tones and the scenarios S9 to S16 (Vibeke, scripted by Steve) are built; S17 to S20 (stereo file, item volume and balance, 3D positions, pause and resume; Steve) added on a second playlist; S21 to S30 (fixed to channels, stereo in 3D, a paused cross-fade, a main start ending a pause, a paused volume effect, four outputs with output volume and delay, sources outside the room, one output; Steve) on the second and two more playlists. Next: the level meter in the "Physical channel" editor (Anna, Wendy).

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

## The smoke scenarios S9 to S16 (built)

- Specification: `.claude/tests/ui/smoke-tests.md`, "Output level scenarios (S9 to S16)" (Vibeke): playlist
  `.claude/tests/ui/output/Output levels.tpl` (18 items, sections A to E), tones written for each run by
  `output/make-tones.ps1` (git-ignored), expected levels, judging rules (median per window, tolerance
  0.01 + 3 %, ramps, gaps, NOT VALID apart from FAIL).
- Script: `.claude/tests/ui/output/output-levels.ps1`, dot-sourced by `run-smoke.ps1`; part of the plain run
  (S1 to S16, about 4 minutes; S9 to S16 about 2 of them), `-Scenario` selects, `-Silent` leaves them out. Any of
  them plays the whole list once in a player of its own (`start -Copy -Levels`) and judges the selected ones;
  `levels.txt` in the round folder holds every level line with its time after the latest anchor.
- The computer volume stays 0: the measurement sits before the device.
- Corrections of the specification on first contact (2026-12-26): the channels of the playlist are checked on the
  first level line after the load (the first tick's line comes before the load and names the previous
  environment's channels); S15's silent carrier is checked up to tEp, not tEp + 0.25 (a line covers the 250 ms
  before it); starts are awaited 10 s after a press and the reset is timed from the return of its press (a UI
  Automation press on a locked desktop takes 2.3 to 6 s); S12's left = right allows one effect step on the ramps
  (see the backlog entry on the two outputs taking a step a buffer apart).
- Measured (2026-12-26, nine passes): every plateau at its computed value (0.5000/0.3536, 0.2500/0.1768,
  0.1250/0.0884; panned side 0.0000); the louder side on a pan ramp 0.5000 to 0.5302 (constant power); start log
  line to first level line 0.06 to 0.49 s, except the first start after the load ("A main": 0.23 to 0.95 s, more
  than the 0.75 s allowance, harmless with the median); section ends 0.2 to 0.4 s after the file's length; the
  effect moves the volume in 150 ms steps of 0.05625, irregularly (a 250 ms window may hold no step); the reset's
  silence 0.2 to 0.4 s after its press returned.
- Results: `C:\Temp\next-player\output-smoke\round3\` (`run1` to `run3` S9 to S16, `full` S1 to S16, all PASS).

## The smoke scenarios S17 to S20 (built)

- User's wish (2026-12-27): the output level of pause and resume, stereo files and fixed settings (volume, panning,
  3D). Specification: `smoke-tests.md`, "Output level scenarios, part 2"; playlist `output/Output levels 2.tpl`
  (20 items, sections F to I), three more tones from `make-tones.ps1` (a 2.5 s tone, a stereo file with 441 Hz at
  0.7071 left and 882 Hz at 0.3536 right, a 14 s tone whose level halves at 10 s).
- A second playlist in a second player: "Reset the list" at the end of S16 makes "A main" next again, and the runner
  has no way to set another next action without the keyboard focus. Same environment as the first, so the same rules.
- F to H: one "Next" per section, the parallels start 3 s after the item above (`TimedFromStart`, `LastProducer`),
  2.5 s each: one source at a time, so the RMS is judged too. I: a main hard right and a parallel hard left, paused
  and resumed by the buttons; anchors from `Playback paused: 2 action(s).` and `Playback resumed: 2 action(s).`;
  the step of the main's tone and the two ends prove that both went on where they stopped.
- Expected values from the library itself: a scratch C# harness against the `PlayerTests` doubles reads a real
  `VolumeProvider` with the playlist's environment (gains per output and source channel for balance and 3D).
- Measured (2026-12-27, two passes of S17 to S20 and a pass of S9 to S20, locked desktop): every level at its
  computed value to four digits (stereo 0.5000/0.2500, 0.5303/0.1531; 3D 0.7071, 0.5657, 0.3535 = -6.02 dB);
  silence 0.21 to 0.30 s after the pause line, nothing until the resume, sound 0.15 to 0.22 s after the resume line;
  the step and the ends 0.1 to 0.4 s after their computed times. The first start after the load sounds 0.6 to
  0.95 s after its log line, and a "from start" trigger on it follows the sound (Backlog).
- Results: `C:\Temp\next-player\output-smoke\round4\` (`dev1` S17 to S20, `final` S9 to S20 with the start-gap bound
  still too tight, `final2` S9 to S20 all PASS: the baseline).

## The smoke scenarios S21 to S30 (built)

- User's wish (2026-12-27): cover what S9 to S20 left out, as far as the level log sees it. Specification:
  `smoke-tests.md`, "Output level scenarios, part 3"; sections K to M appended to `Output levels 2.tpl` (32 items),
  `output/Output levels 3.tpl` (four outputs, 12 items) and `output/Output levels 4.tpl` (one output, 6 items), each
  of the last two in a player of its own (the outputs belong to the playlist's environment; every item plays on
  logical channel 1, its `Channel` is not saved). One more tone: `parallel-882Hz-20s.wav`.
- Covered: "fixed to channels" (balance 0 gains; stored balance and a panning effect ignored), a stereo file in 3D,
  a cross-fade started before the end (linear: the two peaks add up to 0.5), a pause in the middle of it, a main
  start that ends a pause, a pause during a volume effect (stands still, goes on), four outputs (balance, stereo
  through a link taking both channels, 3D in Y and Z, sources outside the room), an output's volume and delay, one
  output with mono and stereo files.
- Expected values from the library through a scratch harness (generators and a real `VolumeProvider` per output).
  Current rules recorded, not judged right or wrong: the centre of four corner outputs plays on one diagonal
  (backlog), a source outside the room plays through the nearest point of the room at its own distance
  (`sound-outside-room.md`).
- Left out: the phase (the meter takes |sample| and squares), a seek while paused (no seek control), a blend of one
  read (about 150 ms) at a start or change (below the 250 ms log interval), the mix of outputs on one device channel.
- No start ramp exists in the player (Claus; the first level line after a start is at the plateau). Claus is adding
  a blend at the start and a short fade at pause and resume (2026-12-27): the windows start 0.75 s after an anchor
  and the pause checks use peaks, so neither changes a judged value.
- Measured (2026-12-27): every new level at its computed value to four digits; the back right output's delay 0.52 s
  at the start and 0.51 s at the end; cross-fade sums 0.515 to 0.530; the effect and the cross-fade went on within
  0.015 of where they stood. The first start after a load: the first "from start" gap 3.31 to 4.49 s (F1's sound
  up to 1.36 s after its start line), so that one gap is bounded by 5 s (the start delay in the backlog). One stall
  of 1.06 s after a resume in a cross-fade (backlog); S20, S23 and S25 now check for a break after the resume.
- Results: `C:\Temp\next-player\output-smoke\round5\` (`dev1` S26 to S30, `dev2` S17 to S25, `final` S9 to S30 with
  block 2 aborted by a start that did not come from the runner, on an unlocked desktop; `final-b2` S17 to S25, S23
  failed on the stall after the resume; `final2` S9 to S30 in one run, 5 min 22 s, all pass but S21: a log error
  of the work-in-progress build 12:30:37, see the backlog).

## Open questions

- Is a loopback capture of the device wanted as well (proves the device really received the signal, but depends on
  the device and on the volume setting)?
- Does the editor's meter need a peak hold or a decay? The meter gives the raw values per read; the view decides.
