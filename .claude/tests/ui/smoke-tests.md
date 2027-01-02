# UI smoke tests of NexT Player

Eight short scenarios that fail when a package the player ships with breaks: NAudio (decoding, the device list,
the output), Serilog (the log file), Extended.Wpf.Toolkit and the WPF windows (settings), ReportViewer (print
preview), `XmlSerializer` (load and save). Written for the NuGet upgrade (`.claude/tasks/update-nuget-packages.md`);
rerun them after every change of packages, the build or the output code.

S9 to S16 check the signal itself: main and parallel playback, a volume effect and a panning effect on each, read
from the level of each output (`.claude/tasks/output-smoke-test.md`), on a playlist of generated tones of their own
(see "Output level scenarios" below). S17 to S20 do the same for fixed settings without effects (a stereo file, the
item's volume and balance, 3D positions) and for pause and resume, on a second playlist.

S31 measures how long a large generated playlist takes to load (`.claude/tasks/load-time.md`): until the UI
responds, until the playlist can be used, until the waveforms and the rest of the background work are done. Silent.

## How to run

```powershell
& .\.claude\scripts\player.ps1 build                                   # the scenarios run the last Debug build
& .\.claude\tests\ui\run-smoke.ps1 -Task update-nuget-packages -Round 2   # all S1 to S31; about 11 minutes
& .\.claude\tests\ui\run-smoke.ps1 -Scenario S1,S2 -Round 2               # some
& .\.claude\tests\ui\run-smoke.ps1 -Silent -Round 2                       # S1 to S6 and S31: no sound
```

Builds before the fix of `.claude/tasks/wasapi-crash.md` die in `MMDevAPI.dll` about a second after a playback
start with the example as it is; `-DropWasapiEnvironment` removes its WASAPI environment from the copy (results go
to `round<N>\no-wasapi\`) for such a build.

- The runner copies `Examples\` to `C:\Temp\next-player\<task>\round<N>\Examples\` (fresh each run: S6 changes
  the copy) and starts the player with `player.ps1 start <copy> -Copy`: the user's settings, last playlist and the
  example in the repository are not touched. The playlist is the one committed in HEAD, not the working copy (the
  user edits it), checked byte for byte against the HEAD blob; a warning names local changes of `Examples`.
- S8 plays `Examples\Playlists\Big Ben enabled.tpl` beside it: the same copy with the one line
  `<IsEnabled>false</IsEnabled>` of "Big Ben chime, 5 sec after start" set to `true` (disabled in the committed
  example). The runner checks that exactly that line differs and that the file parses, and runs S8 in a player of
  its own on it (S1 to S7 keep the unmodified copy); `results.md` names the changed line.
- Nothing in the runner takes the keyboard focus or the foreground: rows are selected by UI Automation selection
  only, buttons pressed by Invoke. The user can type beside a run without the keys reaching the player. The
  helpers that need the focus (`Select-PlaylistRow -AllowFocus`, `Send-PlayerKey`, `Send-PlayerVirtualKey
  -FocusElement`) refuse on an unlocked desktop unless `-AllowFocus` is passed.
- It refuses to start while another player runs from `C:\Temp\next-player\run\` or `player.ps1` still records a
  running player (another agent's run): one player per machine. Wait and retry. It starts the player with
  `-Owner run-smoke`.
- `-PlayerExe <NextPlayer.exe>` runs the scenarios against another build (a worktree of another branch); `-Out
  <folder>` puts the results elsewhere than `<task>\round<N>`. A scenario may be listed twice (`-Scenario S7,S7`).
- Output in the round folder: `results.md` (every check with its value), one screenshot per scenario, the
  `Examples\` copy. Exit code 0 when all passed. The console prints `PASS`/`FAIL` per scenario and the failed checks.
- **S7 and S8 play sound** (`All features example.tpl` and its S8 copy, quietly): turn the computer's volume down
  first or use `-Silent`. Both end with "Reset the list".
- **S9 to S30 play sound** (generated tones at -3 dBFS, louder than the example): the computer's volume can stay 0,
  the measurement sits before the device. `-Silent` leaves them out. They run as four blocks, each in one player of
  its own (`output/output-levels.ps1`): selecting any of S9 to S16 plays `Output levels.tpl` once (about 2 minutes,
  the start included), any of S17 to S25 `Output levels 2.tpl` (about 2.5 minutes), any of S26 to S29
  `Output levels 3.tpl` (about 45 s), S30 `Output levels 4.tpl` (about 25 s); the selected ones are judged on that
  pass. The level lines go to `levels.txt`, `levels2.txt`, `levels3.txt` and `levels4.txt` in the round folder,
  with each line's time after the latest anchor. Besides PASS and FAIL a scenario can be NOT VALID (the measurement
  is missing or does not apply; the reasons are listed); the exit code is 1 then as well.
- Every scenario also fails when the player crashes (Windows "Application Error" or ".NET Runtime" event for
  `NextPlayer.exe` since the scenario started) or when `C:\Temp\NextPlayer.log` gets an `[ERR]`, `[WRN]` or
  exception line in that time. Warnings of the message list are in the log too (`[WRN] Message list: ...`); those
  the example playlists give on any machine are allowed by their text (`$ExpectedLogWarnings` in `smoke-lib.ps1`: a
  logical channel linked to no output, the presentation not opened, PowerPoint not running). The log is shared: a
  player another agent runs at the same time can add lines.
- After a crash the next scenario starts a new player.

## Scenarios

Each scenario lists what the runner does with plain `player.ps1` where possible, so that a step can be repeated
by hand. "Tip" is the tool tip `player.ps1 invoke` matches. Times are from the run of 2026-12-23. The baselines
are kept in `.claude/skills/ui-smoke/baselines/` (the skill `ui-smoke` names them): S1 to S16 `output-mixer-round8`
and `output-mixer-round9` (2026-12-30, output mixer stage 2; all pass), all thirty `distance-panning-smoke-round5`
(2026-12-28) and `distance-panning-smoke-round3` (2026-12-27, HEAD b012538: 3D at the room's default fall-off of
12 dB, effects gliding between updates; all pass). The helpers the
runner needs beyond `player.ps1` are in `smoke-lib.ps1` (dot-source it to drive the player by hand: `Get-NowName`,
`Get-MessageList`, `Select-PlaylistRow`, `Get-LogSince`, ...).

The committed example has "Big Ben chime, 5 sec after start" disabled (so that its chime does not cover the pan
effect on "Love letters"). S1 to S7 run on it as committed; only S8 needs the chime and enables it in a copy.

### S1 Start and load the example playlist (20 s, incl. the copy and the start)

1. `player.ps1 start "C:\Temp\next-player\<task>\round<N>\Examples\Playlists\All features example.tpl" -Copy`;
   wait until `player.ps1 status` shows the window `All features example - NexT Player` (2 s warm, 35 s on a cold
   first start) and the log has `Loaded playlist '...All features example.tpl', 22 items.`
2. Pass when: the log has `Starting NextPlayer`; the list `Playlist` has 22 rows; the duration texts
   (`textDuration`, tip `Duration (minutes:seconds)`) of the playlist read `01:16 00:01 02:06 03:28 00:03 00:03 03:02`
   (the first is the disabled "Big Ben chime": a disabled file row keeps its duration, read when the file is loaded);
   the status bar `Cache size: n` is above 10 000 000 (17 716 934 in the baseline with "Big Ben chime" disabled,
   17 770 166 when it was enabled: the files were decoded, the disabled one apparently too); the
   button tip `Start next action "Flute music"` exists; the "Now" panel shows `No action`; `ClockText` is
   `00:00:00`; the status bar says `Triggers: 0`; the message list (`PART_Scroller`) starts with
   `--- Loading ...All features example.tpl` and has no line with error, fail, cannot, not found, exception, missing.
   (The baseline lines: `Voice recognition stopped.`, `Presentation is not opened.`)
3. Evidence: `S1-loaded.png`.

### S2 Settings dialog: audio channels and output devices (8 s)

1. `invoke "Open settings dialog"`; window `Settings`; on the tab `Playlist settings` there is no check box
   `Use NAudio ...` (NAudio is the only player since the Media Player mode was removed); select the tab `Audio output`.
   Evidence `S2-settings-audio-opening.png`; the switch states at opening go to the results (a fresh copy at 480:
   links on, devices off). If `ShowDevicesSwitch` is off, toggle it (UI Automation `TogglePattern`): without room
   for both the links switch goes off with it (recorded).
2. Pass when: `ShowDevicesSwitch` is on; the environment selector (combo box `Dropdown`) shows `Default` and lists
   `Headset` (environments of the playlist); two physical channels whose interface selector shows
   `Wave Out: WaveOutAudioInterface` and lists `ASIO`, `Direct Sound`, `WASAPI`, `Wave Out`; the device selectors
   (tip `Default windows device`) list at least one device (NAudio's Wave Out enumeration; 3 in the baseline); five
   `Test channel` buttons (3 logical, 2 physical).
3. Close the window (title bar close). Evidence: `S2-settings-audio.png`.

### S3 About dialog (3 s)

1. `invoke "Open about dialog"`; window `About NexT Player`.
2. Pass when: texts `NexT Player` and a version `n.n.n.n` (2.1.2.0) are shown; the document `AboutText` starts
   with "NexT Player is a (mainly) music player".
3. Close. Evidence: `S3-about.png`.

### S4 Print preview (ReportViewer) (8 s)

1. `invoke "Print playlist"`; window `Print playlist`. Nothing is printed.
2. Pass when: the report viewer's tool bar shows a `Print` button (within 20 s); the combo box `TemplateList` lists
   at least one template; the page box `Current Page` reads `1` (the report was rendered: "Action list" with the 22
   actions in the screenshot).
3. Close. Evidence: `S4-print-preview.png`.

### S5 Export dialog (3 s)

1. `invoke "Export playlist"`; window `Export playlist`. "Export..." is not pressed (it asks for a target file).
2. Pass when: the dialog reads `Number of audio file actions: 7`, `Number of audio files to write: 7`,
   `Number of presentations to write: 1` (the export counts every file action, the disabled "Big Ben chime" too).
3. Close. Evidence: `S5-export.png`.

### S6 Edit and automatic save (5 s)

The player saves a changed playlist by itself one second after the change (setting `SavePlaylistOnChange`, on by
default); it writes into the copy under `C:\Temp`, never into the repository.

"Increase relative volume of the selected action" raises the selected action by one step (x 1.05); only what it
cannot take at full volume lowers all the others. "Decrease" raises all the others by the step; only what the
loudest of them cannot take at full volume lowers the selected action. Every save writes the log line
`Saved playlist '<file>', <n> items.`

1. Select the row `Flute music` (`Select-PlaylistRow`: UI Automation selection only, no focus; `player.ps1` cannot do
   this). The window re-queries its commands when a selection appears without input (`UpdateAddPlacement`), so the
   volume buttons become enabled without a focus change.
2. `invoke "Increase relative volume of the selected action"`.
3. Pass when: within 10 s the copy's `.tpl` is newer, a `.tpl.bak` exists and the log has `Saved playlist '...', 22
   items.`; the file parses with 22 items, `Flute music` has `Volume` 0.252 (0.24 x 1.05) and every other action
   keeps its volume (`Love letters` 0.9, `Laughter` 0.69, the disabled `Big Ben chime, 5 sec after start` 0.38, ...;
   the step scales all the other actions, disabled ones included, so all are compared).
4. `invoke "Decrease relative volume of the selected action"`; other actions are at full volume, so `Flute music`
   is lowered back. Pass when the file is saved again with `Flute music` at 0.24 and the other actions unchanged, and
   a second `Saved playlist` line is logged.
5. Evidence: `S6-saved.png`.

### S7 Playback: next, pause, resume, next, reset (21 s, plays sound)

1. `invoke 'Start next action "Flute music"'`. Pass when: within 5 s the log says `Started main action 'Flute music'`,
   the "Now" panel shows `Flute music`, the next button's tip is `Start next action "Love letters"`, the
   `Playing position` texts change within 2 s, `ClockText` runs. Evidence `S7a-playing.png`.
2. `invoke "Pause playback"`. Pass when: `Resume playback` becomes enabled; the clock
   stands still for 2 s; the `Playing position` texts of the paused track (row and "Now" panel) stay on screen and
   do not change; "Now" still shows `Flute music`. Evidence `S7b-paused.png`.
3. `invoke "Resume playback"`. Pass when the clock runs again.
4. `invoke 'Start next action "Love letters"'`. Pass when the "Now" panel shows `Love letters` and the log says
   `Started main action 'Love letters'`. Evidence `S7c-next.png`. Its "Fade effect" (a 2 s fade-in) and "Pan
   effect" start with it; "Undiscovered creature" would cross-fade in only 15 s before its end (3:13 after its
   start), long after the reset. Nothing else starts by itself: "Big Ben chime" is disabled in the committed example.
   Pass when the log has no `Started parallel action 'Big Ben chime, 5 sec after start'` since S7 began (the clock
   reading at this step is reported: the check means something only when it is past 5 s; not measured yet).
5. `invoke "Reset the list"`. Pass when: "Now" shows `No action`, next is `Flute music`, clock `00:00:00`, no
   `Playing position` text on screen. Evidence `S7d-reset.png`.

### S8 Triggered start: "Big Ben chime" at playlist clock 5 s (about 20 s with the player's restart, plays sound)

The item is disabled in the committed example, so S8 runs in a player of its own on the copy with it enabled:

0. The runner stops the example's player and starts one on `round<N>\Examples\Playlists\Big Ben enabled.tpl`
   (`player.ps1 start <that file> -Copy`; window `Big Ben enabled - NexT Player`). The copy is the HEAD example with
   the `<IsEnabled>false</IsEnabled>` line of "Big Ben chime, 5 sec after start" (line 29 today) set to `true`: one
   line, checked when the round is set up. A fresh player also means S8 no longer depends on how S7 ended.
1. `invoke "Start the playlist in passive mode"`. Pass when the log says `Playlist started in waiting mode.`
2. Pass when within 9 s the log says `Trigger 'Big Ben chime, 5 sec after start' activated because 'playlist clock'
   position is between ... must be 5000.` and `Started parallel action 'Big Ben chime, 5 sec after start'.`, and
   2 s later a `Playing position` text other than `00:00` is on screen. Evidence `S8-big-ben.png`.
3. `invoke "Reset the list"`; pass when nothing plays.

## Output level scenarios (S9 to S16)

**They play sound** (about 75 s, generated tones). They read what the player writes to each output instead of what
the rows show: the level of every physical channel, logged every 250 ms by a test copy
(`.claude/tasks/output-smoke-test.md`, "How a script reads it"). They run in this order in one player; each section
of the playlist is one "Next".

### The playlist and its set-up

1. Copy `.claude/tests/ui/output/Output levels.tpl` to `C:\Temp\next-player\<task>\round<N>\output\` and run
   `.claude/tests/ui/output/make-tones.ps1 -Folder <that folder>`: it writes `tones\` (six mono 16-bit 44.1 kHz WAV
   files, 6 MB, under a second). The tones are not committed; `tones/` is ignored by git.
2. `player.ps1 start "<round>\output\Output levels.tpl" -Copy -Levels -Owner run-smoke` (interval 250 ms). Wait for
   the window `Output levels - NexT Player` and the log line `Loaded playlist '...Output levels.tpl', 18 items.` The
   player saves the copy once (the file times of the tones are filled in): expected, not a failure.
3. Read the levels with `Get-OutputLevels -Since <start>` (`smoke-lib.ps1`). Go by channel number: 1 is left, 2 is
   right (the playlist names them `Left` and `Right`).

| Item | Kind, how it starts | File (tone) | Volume | Balance | Effect curve (from its start) |
|---|---|---|---|---|---|
| A main | main, Next | 441 Hz, 15 s | 0.5 | 0 | |
| A parallel | parallel, button `1` | 882 Hz, 2 s | 1 | -1 | |
| B main | main, Next | 441 Hz, 10 s | 1 | 0 | |
| B volume | volume effect on B main, starts with it | | | | 1, 1 at 2 s, 0.25 at 4 s, 0.25 at 6 s, 1 at 8 s |
| C main | main, Next | 441 Hz, 10 s | 1 | 0 | |
| C pan | panning effect on C main, starts with it | | | | -1, -1 at 2 s, 0 at 4 s, 0 at 6 s, 1 at 8 s |
| D main | main, Next | 441 Hz, 15 s | 1 | 1 | |
| D parallel | parallel, trigger 2 s after D main | 882 Hz, 10 s | 1 | -1 | |
| D volume | volume effect on D parallel only, starts with it | | | | as B volume |
| E carrier | main, Next | silence, 20 s | 1 | 0 | |
| E parallel | parallel, trigger 1 s after E carrier | 882 Hz, 15 s | 1 | 0 | |
| E pan | panning effect on E parallel only, starts with it | | | | as C pan |

The effects hold their last value. Comment rows head each section; the only numbered parallel is `A parallel`.

### The expected levels

- Tone amplitude a = 23170 / 32768 = 0.7071; peak of an output = a x volume x g, RMS = peak x 0.7071 (a sine).
- g is the panning gain to the two outputs (X -1 and 1, constant power, `PanningCoefficientGenerator`): balance 0:
  0.7071 left and right; -1: 0.7071 left, 0 right; 1: 0 left, 0.7071 right; -0.5: 0.75 left, 0.4330 right.
- So at volume 1: centre 0.5000/0.3536 on each output, hard left 0.5000/0.3536 left and 0 right, balance -0.5
  0.5303 left and 0.3062 right; at volume 0.5 centre 0.2500/0.1768, at volume 0.25 centre 0.1250/0.0884. These were
  computed with the library's own generator class, not measured in the player yet.

### Judging the lines

- Anchor: the time of the log line `Started main action '<name>'.` or `Started parallel action '<name>'.`; t is a
  level line's time minus the anchor, in seconds.
- A level line covers the 250 ms before its time. A plateau from Ta to Tb is judged on the lines with
  Ta + 0.75 <= t <= Tb - 0.5 (0.5 s allowance for the device buffer, the effect tick and a late log line). Judge the
  median per channel; fewer than 2 lines is NOT VALID (the level log was starved: report the line times).
- Tolerance: |median - expected| <= 0.01 + 0.03 x expected (0.5: 0.025, 0.25: 0.0175, 0.125: 0.0138). Expected 0
  means at most 0.01.
- A meter reads the mix of its device channel (one mixer per device since the output mixer): two sources on one
  output, or two outputs on one device channel, give the peak and RMS of their sum. S11 judges such a mix; the
  output scenarios otherwise play one source at a time and give each output a device channel of its own.
- A ramp from one plateau value to another passes with at least 2 lines in Ta <= t <= Tb + 0.5 whose peak is more
  than the tolerance away from both plateau values, in order (falling: each at most the one before plus the
  tolerance; rising the other way). A jump gives one such line at most.
- A line with every peak 0.0000 inside a plateau is a gap of the reader (no samples in that period): ignore one,
  two in a row fail.
- End of a section: within 1.5 s after the anchor plus the file length a line with every peak 0.0000, then no line
  until the next anchor. Wait for that line before the next "Next": "Next" keeps parallels playing.
- Report the offset of the first non-zero line after each main anchor; it tells whether 0.5 s allowance is enough.
- S17 to S30: the first item of a pass sounds late (the start delay in the backlog; 0.5 to 1.5 s after its start
  line since the output mixer, 0.2 to 0.45 s before). When its first level line comes more than 0.4 s after the
  anchor, its windows move by (offset - 0.3) s, as if it had sounded 0.3 s after the anchor (an info line says so);
  the levels, not the start delay, are judged there.

### S9 Silence before the start

1. Load as above; press nothing.
2. Pass when: the log has `Output levels are logged every 250 ms (peak/rms per physical channel).` after the start
   (else NOT VALID: the copy was started without `-Levels`); every level line until the first press has every peak
   0.0000 (normally there is one, the first tick); no new line for 2 s; the next button's tip is
   `Start next action "A main"`.
3. The first level line after `Loaded playlist` lists exactly `1 'Left'` and `2 'Right'` (else S9 to S16 are NOT
   VALID: the playlist's environment `Default` is not in use and the numbers do not apply). That line comes only
   after the start of "A main": the first tick's line is written about a second before the playlist has loaded and
   names the channels of the environment used before (`1 'Default device'; 2 'Default device'`), and after it
   nothing sounds until the press.
4. Evidence: `S9-loaded.png`; the level lines of S9 to S16 go into `levels.txt`.

### S10 Main playback (A main alone)

1. `invoke 'Start next action "A main"'`. Pass when the log has `Started main action 'A main'.` within 10 s (tA;
   every start of S10 to S15 is awaited 10 s: on a locked desktop a press alone took 2.3 to 6 s).
2. Pass when, on the lines from tA + 0.75 to 0.5 s before the parallel's anchor (at least 1.5 s after tA: S11
   presses at tA + 2 s): left 0.2500/0.1768, right 0.2500/0.1768 (rms).
3. Evidence: `S10-main.png`.

### S11 Parallel playback (A parallel, button 1)

1. At tA + 2 s or later invoke the button named `1` (tip `Press to start / stop`). Pass when the log has
   `Started parallel action 'A parallel'.` within 10 s of the press (tAp; tAp + 2.75 must be before tA + 14.5, else
   NOT VALID: pressed too late). On a locked desktop this press took 3.3 to 6 s to reach the player (tAp at tA +
   5.3 to 8.0).
2. Pass when:

   | Lines (t after tAp) | Left | Right |
   |---|---|---|
   | 0.75 to 1.5 (the parallel plays; the left output is the mix of both tones, peak 0.684 to 0.75 by their phase) | 0.7170/0.3953 (rms) | 0.2500/0.1768 (rms) |
   | 2.75 to tA + 14.5 (it has ended) | 0.2500/0.1768 (rms) | 0.2500/0.1768 (rms) |

3. End of A (file 15 s after tA). The next button's tip is `Start next action "B main"`. Evidence:
   `S11-parallel.png`, taken while the parallel plays.

### S12 Volume effect on the main (B)

1. `invoke 'Start next action "B main"'`; tB from `Started main action 'B main'.`
2. Pass when:

   | Lines (t after tB) | Left | Right |
   |---|---|---|
   | 0.75 to 1.5 (volume 1) | 0.5000/0.3536 (rms) | 0.5000/0.3536 (rms) |
   | 2 to 4.5 (falling to 0.25) | a falling ramp between 0.5 and 0.125 | the same |
   | 4.75 to 5.5 (volume 0.25) | 0.1250/0.0884 (rms) | 0.1250/0.0884 (rms) |
   | 6 to 8.5 (rising to 1) | a rising ramp between 0.125 and 0.5 | the same |
   | 8.75 to 9.5 (volume 1) | 0.5000/0.3536 (rms) | 0.5000/0.3536 (rms) |
   | every line 0.75 to 9.5 | left and right equal within the tolerance, on the ramps (2 to 4.5, 6 to 8.5) within the tolerance + 0.03 | |

   The ramp allowance is one effect step (the volume moves in steps of 0.05625 every 150 ms tick: 0.0281 peak). In
   one of four runs the two outputs took a step one buffer apart (2026-12-26: L 0.4344, R 0.4062 at t 7.78; the next
   line equal peaks, RMS 0.3275 and 0.3128); see the backlog entry. Since 14df4df an effect glides from one update to
   the next instead of stepping (its value comes up to about 0.3 s later); the allowance stays. Measured
   (`distance-panning-smoke\round3`): every window of S12 to S15 as before, plateaus 0.1250 and 0.5000 exactly, left
   and right equal on all 34 lines of B (largest difference 0.0000).

   For the report, not judged: the lines nearest t = 3 and t = 7 (volume 0.625: 0.3125).
3. End of B (10 s). Evidence: `S12-volume.png`.

### S13 Panning effect on the main (C)

1. `invoke 'Start next action "C main"'`; tC.
2. Pass when:

   | Lines (t after tC) | Left | Right |
   |---|---|---|
   | 0.75 to 1.5 (hard left) | 0.5000/0.3536 (rms) | at most 0.01 |
   | 2 to 4.5 (to the centre) | every peak 0.475 to 0.556 | a rising ramp between 0 and 0.5 |
   | 4.75 to 5.5 (centre) | 0.5000/0.3536 (rms) | 0.5000/0.3536 (rms) |
   | 6 to 8.5 (to hard right) | a falling ramp between 0.5 and 0 | every peak 0.475 to 0.556 |
   | 8.75 to 9.5 (hard right) | at most 0.01 | 0.5000/0.3536 (rms) |

   Left/right at the start, the middle and the end: right at most 2 % of left; equal within 5 %; left at most 2 % of
   right. The louder side keeps 0.5 to 0.53 on the way (balance -0.5: 0.5303 left, 0.3062 right).
3. End of C (10 s). Evidence: `S13-pan.png`.

### S14 Volume effect on the parallel (D)

1. `invoke 'Start next action "D main"'`; tD. The parallel starts by itself: pass when the log has
   `Trigger 'D parallel' activated ...` and `Started parallel action 'D parallel'.` (tDp) with tDp - tD = 2.0 +- 0.5.
2. Pass when:

   | Lines | Left | Right |
   |---|---|---|
   | tD + 0.75 to tDp - 0.5 (main alone) | at most 0.01 | 0.5000/0.3536 (rms) |
   | tDp + 0.75 to 1.5 (volume 1) | peak 0.5000 | peak 0.5000 |
   | tDp + 2 to 4.5 | a falling ramp between 0.5 and 0.125 | peak 0.5000 |
   | tDp + 4.75 to 5.5 (volume 0.25) | peak 0.1250 | peak 0.5000 |
   | tDp + 6 to 8.5 | a rising ramp between 0.125 and 0.5 | peak 0.5000 |
   | tDp + 8.75 to 9.5 (volume 1) | peak 0.5000 | peak 0.5000 |
   | tDp + 10.75 to tD + 14.5 (parallel ended) | at most 0.01 | 0.5000/0.3536 (rms) |
   | every line tD + 0.75 to tD + 14.5 | | peak 0.5000: the effect leaves the main alone |

3. End of D (15 s after tD). Evidence: `S14-parallel-volume.png`.

### S15 Panning effect on the parallel (E)

1. `invoke 'Start next action "E carrier"'`; tE. Pass when `Started parallel action 'E parallel'.` follows (tEp) with
   tEp - tE = 1.0 +- 0.5, and no line from tE to tEp has a peak above 0.01 (the carrier is silence). Not up to
   tEp + 0.25: the line written 0.14 s after tEp already held the parallel's first samples (a line covers the
   250 ms before it).
2. Pass when:

   | Lines (t after tEp) | Left | Right |
   |---|---|---|
   | 0.75 to 1.5 (hard left) | peak 0.5000 | at most 0.01 |
   | 2 to 4.5 (to the centre) | every peak 0.475 to 0.556 | a rising ramp between 0 and 0.5 |
   | 4.75 to 5.5 (centre) | peak 0.5000 | peak 0.5000 |
   | 6 to 8.5 (to hard right) | a falling ramp between 0.5 and 0 | every peak 0.475 to 0.556 |
   | 8.75 to 9.5 (hard right) | at most 0.01 | peak 0.5000 |

   RMS is not judged: the carrier's silent samples count on both outputs (about 0.25 instead of 0.3536).
3. Evidence: `S15-parallel-pan.png`. Go on with S16 at once: the parallel still plays.

### S16 Silence after "Reset the list"

1. Between tEp + 9.5 and tEp + 12 note the time tR and `invoke "Reset the list"`; note when the call returns (tRd;
   about 2.5 s later on a locked desktop). The reset writes no log line of its own.
2. Pass when: a line with every peak 0.0000 comes within 1.5 s after tRd (measured from tR the press's own delay
   counts: tR + 2.68 and 2.77 s were seen against a bound of 3 s); after it no line until tEp + 16.5 (the parallel
   would have played to tEp + 15: the reset stopped it, not its end); "Now" shows `No action`, the next button's tip
   is `Start next action "A main"`, no `Playing position` text is on screen. Evidence: `S16-reset.png`.
3. `player.ps1 stop -Owner run-smoke`.

## Output level scenarios, part 2 (S17 to S20)

**They play sound** (about 80 s with the player's start, generated tones). Fixed settings of an item, without
effects, and pause and resume, measured and judged as S9 to S16 ("Judging the lines" above: anchors, windows, median,
tolerance 0.01 + 3 %, gaps, NOT VALID). They run in a player of their own on a second playlist: S16 ends with "Reset
the list", which makes "A main" the next action again, and the runner cannot choose another next action without the
keyboard focus. The environment is the same as in `Output levels.tpl` (outputs `1 'Left'` at X -1 and `2 'Right'` at
X 1, links panned -1 and 1, room 1 m to each side, front, back and up).

### The playlist and its set-up

1. Copy `.claude/tests/ui/output/Output levels 2.tpl` beside the first (`<round>\output\`); `make-tones.ps1` writes
   its tones as well: `main-441Hz-2.5s.wav`, `stereo-441Hz-L-882Hz-R-2.5s.wav` (left channel 441 Hz at 0.7071, right
   channel 882 Hz at 0.3536), `step-441Hz-14s.wav` (441 Hz at 0.7071 for 10 s, then 0.3536, so the level shows the
   playing position), `parallel-882Hz-10s.wav`.
2. `player.ps1 start "<round>\output\Output levels 2.tpl" -Copy -Levels -Owner run-smoke`. Wait for the window
   `Output levels 2 - NexT Player` and `Loaded playlist '...Output levels 2.tpl', 32 items.` (sections K to M belong
   to S21 to S25, part 3) The player leaves this
   copy as it is (no save, no `.bak`; checked 2026-12-27).
3. The first level line after the load must list `1 'Left'; 2 'Right'` (else S17 to S20 are NOT VALID); as in S9 it
   comes only after the first press.

| Item | Kind, how it starts | File | Volume | Position |
|---|---|---|---|---|
| F stereo centre | main, Next | stereo, 2.5 s | 1 | balance 0 |
| F stereo half left | parallel, 3 s after the item above | stereo, 2.5 s | 1 | balance -0.5 |
| F stereo left | parallel, 3 s after the item above | stereo, 2.5 s | 1 | balance -1 |
| F stereo right | parallel, 3 s after the item above | stereo, 2.5 s | 1 | balance 1 |
| G volume 0.8 | main, Next | 441 Hz, 2.5 s | 0.8 | balance 0 |
| G volume 0.2 | parallel, 3 s after the item above | 441 Hz, 2.5 s | 0.2 | balance 0 |
| G half left, G half right | parallel, 3 s after the item above | 441 Hz, 2.5 s | 1 | balance -0.5, 0.5 |
| G left, G right | parallel, 3 s after the item above | 441 Hz, 2.5 s | 1 | balance -1, 1 |
| H at left output | main, Next | 441 Hz, 2.5 s | 1 | 3D (-1, 0, 0) |
| H front right | parallel, 3 s after the item above | 441 Hz, 2.5 s | 1 | 3D (0.5, 1, 0) |
| H centre | parallel, 3 s after the item above | 441 Hz, 2.5 s | 1 | 3D (0, 0, 0) |
| I main | main, Next | step, 14 s | 1 | balance 1 |
| I parallel | parallel, 1 s after I main | 882 Hz, 10 s | 1 | balance -1 |

The parallels of F to H start "from start" of the sound producer above them (`TimedFromStart`, `LastProducer`, 3000
ms), so each section takes one press and its items play one after another, never two at once: one source per
output, so the RMS is judged as well (peak x 0.7071) wherever the peak is not 0.

### Where the numbers come from

The gains were read from a real `VolumeProvider` with the library's own coefficient generators and this environment
(a scratch harness on the `PlayerTests` doubles, 2026-12-27, the `review-harness` way), not taken from a run. The
2D ones agree with S13 and with Claus's earlier harness (balance +-0.7: 0.7433 / 0.3122).

- Mono, 2D (`PanningCoefficientGenerator`): gain of an output = `model(|p| / 2) x ConstantPower(|s - p / 2|)`, s =
  the output's place (-0.5 left, 0.5 right). Balance 0: 0.7071 / 0.7071; -0.5: 0.75 / 0.4330; -1: 0.7071 / 0; and
  mirrored. Peak = 0.7071 x volume x gain.
- Stereo, 2D: the source channels reach an output through its link's mapping (`SoundPositionUtility.CreatePanningInfo`);
  the links are panned -1 (left output) and 1 (right), so the file's left channel goes to the left output only and
  its right channel to the right one only. The balance then scales each output by the gain a mono source would get:
  the image moves as a whole. At balance -1 the right channel is gone, not folded into the left (the left output
  keeps 0.5, a fold-down would raise it); at 1 the left channel is gone.
- 3D (`PositionCoefficientGenerator`, `DistancePanning`; `.claude/tasks/distance-based-panning.md`): the gain of an
  output falls with its distance d to the source, 1 / (d^2 + b^2) (the room's distance fall-off, 12 dB per doubling
  by default; the playlists store none; blur b = 0.2 of the outputs' spread, here 0.2 m), normalised so the squares
  add up to 1 over the outputs (constant power wherever the source is). (-1, 0, 0), at the left output: 1.000 /
  0.0099; (0.5, 1, 0): 0.365 / 0.931; (0, 0, 0): 0.7071 on each, 3 dB below a source at an output. The delays (to the
  audience centre) stay below 2 ms here.

### S17 Stereo file at four balances (F)

1. `invoke 'Start next action "F stereo centre"'`; tF1 from `Started main action 'F stereo centre'.` (within 10 s).
   The others start by themselves: tF2 to tF4 from `Started parallel action '<name>'.`, each 2.75 to 4.0 s after the
   one before. The trigger follows the play position of the item above, which begins with its sound, 0.06 to 0.5 s
   after its start line, and the clock holds at a file's end until the device has played out its buffers. The first
   start after the load is the slow one (the start delay in the backlog): tF2 - tF1 = 3.86 and 4.43 s were seen (the
   sound of F stereo centre 0.8 and 1.36 s after its line), so that one gap is only bounded by 5 s; later gaps 3.02
   to 3.41 s.
2. Pass when the log has `Loaded playlist '...Output levels 2.tpl', 32 items.`, the next action at the load was
   `F stereo centre`, and on the lines 0.75 to 2 s after each item's anchor:

   | Item | Left | Right |
   |---|---|---|
   | F stereo centre (0) | 0.5000/0.3536 | 0.2500/0.1768 |
   | F stereo half left (-0.5) | 0.5303/0.3750 | 0.1531/0.1083 |
   | F stereo left (-1) | 0.5000/0.3536 | at most 0.01 |
   | F stereo right (1) | at most 0.01 | 0.2500/0.1768 |

3. End of F: the last line before tG1 is silent, 2.25 to 4 s after tF4. Evidence `S17-stereo.png` (taken after the
   second start).

   Swapped channels (left 0.25, right 0.5), a fold-down to mono (the 0.5 tone on both outputs) or a balance that
   moves only one channel all fail here.

### S18 Item volume and balance of a mono file (G)

1. `invoke 'Start next action "G volume 0.8"'`; tG1 to tG6 as in S17.
2. Pass when, on the lines 0.75 to 2 s after each item's anchor:

   | Item | Left | Right |
   |---|---|---|
   | G volume 0.8 (balance 0) | 0.4000/0.2828 | 0.4000/0.2828 |
   | G volume 0.2 (balance 0) | 0.1000/0.0707 | 0.1000/0.0707 |
   | G half left (-0.5) | 0.5303/0.3750 | 0.3062/0.2165 |
   | G half right (0.5) | 0.3062/0.2165 | 0.5303/0.3750 |
   | G left (-1) | 0.5000/0.3536 | at most 0.01 |
   | G right (1) | at most 0.01 | 0.5000/0.3536 |

3. End of G: the last line before tH1 is silent, 2.25 to 4 s after tG6. Evidence `S18-volume-balance.png`.

### S19 3D positions (H)

1. `invoke 'Start next action "H at left output"'`; tH1 to tH3 as in S17.
2. Pass when, on the lines 0.75 to 2 s after each item's anchor:

   | Item | Left | Right |
   |---|---|---|
   | H at left output (-1, 0, 0) | 0.7071/0.5000 | 0.0070/0.0049 |
   | H front right (0.5, 1, 0) | 0.2581/0.1825 | 0.6583/0.4655 |
   | H centre (0, 0, 0) | 0.5000/0.3536 | 0.5000/0.3536 |

   and the relations, on the medians: the centre on each output is 0.707 +- 0.05 of the left output's level at the
   left output (-3.01 dB, constant power), front right (right output) 0.931 +- 0.05 of it (-0.62 dB).

   The right output at the left output (0.0070) lies below the meter's "at most 0.01": judged against 0.0070 with
   the usual tolerance (0.0102), it passes from 0 to 0.0172, so it cannot tell that level from silence; what it
   catches is the 6 dB fall-off (0.0700) or a source that leaks to the far output.
3. End of H: the last line before tI is silent, 2.25 to 4 s after tH3. Evidence `S19-3d.png`.

### S20 Pause and resume of a main with a parallel (I)

1. `invoke 'Start next action "I main"'` (tI); `Started parallel action 'I parallel'.` follows 1.0 +- 0.5 s later
   (tIp). I main plays on the right output, I parallel on the left.
2. At tI + 3.5 s `invoke "Pause playback"`; tPause from the log `Playback paused: 2 action(s).` (within 10 s): both
   are paused. pm = tPause - tI and pp = tPause - tIp are what each had played. NOT VALID unless pp >= 2.5 and
   pm <= 8.25 (a press reaches the player at once on an unlocked desktop, 2.3 to 6 s later on a locked one: presses
   up to about 4.7 s fit).
3. At tPause + 1 s: "Resume playback" is enabled; evidence `S20-paused.png`.
4. At tPause + 2.5 s `invoke "Resume playback"`; tResume from `Playback resumed: 2 action(s).`
5. Pass when (peaks only: each output also carries the other source's silent samples, so no RMS):

   | Lines | Left (I parallel) | Right (I main) |
   |---|---|---|
   | tIp + 0.75 to tPause - 0.1 (before the pause) | 0.5000 | 0.5000 |
   | after tPause | a silent line within 1 s, then no line with sound until tResume | the same |
   | tResume + 0.75 to the step or the parallel's end - 0.5 | 0.5000 | 0.5000 |
   | tResume + (10 - pm) + 0.75 to tResume + (14 - pm) - 0.5 (after the step) | | 0.2500 |

   and both went on where they stopped (a restart would put each of these at the full length after tResume):
   - the first line from tResume + 0.75 with a right peak below 0.375 (the step) comes at tResume + (10 - pm),
     -0.75 / +1.5 s; a restart: + 10;
   - the first line with sound and a left peak of at most 0.01 (the parallel's end) at tResume + (10 - pp),
     -0.75 / +1.5 s; a restart: + 10;
   - the last line before the press of S21 is silent at tResume + (14 - pm), -0.75 / +1.5 s; a restart: + 14;
   - sound without a break (S23) from tResume + 0.25 to tResume + (14 - pm) - 0.75.

   The bounds are wider late than early: pm and pp come from log times, the sound starts 0.06 to 0.5 s after a start
   line and stops or resumes a little after the pause and resume lines, and a line shows a change up to 0.28 s late.
   With pp >= 2.5 a restart lies at least 1 s outside them (the parallel's end; the main's step and end 2 s).
   Measured (2026-12-27, locked desktop, presses 2.3 to 2.5 s): silence 0.21 s after the pause line, sound 0.22 s
   after the resume line, the step and the ends 0.2 to 0.3 s after their computed times. With the fades of 3d19e9a
   (baseline round 6): the first silent line 0.50 s after the pause line, sound 0.23 s after the resume line, the
   step and the ends 0.16 to 0.32 s after their computed times. With the blend of 30 ms and the fade of 20 ms
   (38c4f6c, `distance-panning-smoke\round2`, unlocked desktop, presses 0.6 s): silent 0.56 s after the pause line,
   sound 0.09 s after the resume line, the step and the end 0.26 and 0.35 s after their computed times.
6. Go on with S21 (same player); the last line before the press of S21 must be silent.

## Output level scenarios, part 3 (S21 to S30)

**They play sound.** S21 to S25 go on in the player of S17 to S20 (sections K to M of `Output levels 2.tpl`, about
70 s more); S26 to S29 play `output/Output levels 3.tpl` (four outputs, 12 items, about 45 s with the player's start)
and S30 `output/Output levels 4.tpl` (one output, 6 items, about 25 s), each in a player of its own: the outputs
belong to the playlist's environment `Default`, and an item always plays on logical channel 1. Judged as S9 to S20
("Judging the lines"); `make-tones.ps1` writes one more tone, `parallel-882Hz-20s.wav`.

### Where the numbers come from

As in part 2: the gains and delays were read from the library's own generators and a real `VolumeProvider` with each
playlist's environment (scratch harness on the `PlayerTests` doubles, 2026-12-27). Peak = 0.7071 x gain for the mono
tone; for the stereo file 0.7071 x (gain of its left channel) + 0.3536 x (gain of its right channel) on an output that
takes both (the crests of 441 and 882 Hz fall on the same samples), RMS = the root of the sum of the two squared
RMS values. Rules found there (3D: distance-based panning, `.claude/tasks/distance-based-panning.md`, harness
`.claude\skills\ui-smoke\expected-gains\`, `gains-12.txt`, section "Smoke expectations"):

- "Fixed to channels" (the model "Fixed", user's decision of 2026-12-29, `multichannel-panning-review.md`): factor 1
  on every output, so only the link counts (its ticks, balance and volume); the stored balance, the coordinates, the
  output's X and a panning effect are ignored. The mono tone (mono row, one tick: 1) gives 0.7071 on each of the two
  outputs; the stereo file's stereo row (two ticks) at link balance -1 gives the left channel alone (sqrt(1 - 0) /
  sqrt(1 + 0) = 1, the right channel 0), at 1 the right channel alone: 0.7071 left, 0.3536 right. Up to output mixer
  stage 2 balance 0 applied (0.7071 x 0.7071 = 0.5).
- A stereo file in 3D: its channels are sources of their own, the environment's stereo width apart along X (default
  0.5 m; the playlists store none), each at 0.7071 (constant power), each with the gains of its own point. The
  link's mapping panning does not apply in 3D, so with the links of part 2 both outputs take both tones: left front
  (-0.5, 0.5, 0) 0.7244 / 0.1568, front (0, 1, 0) 0.5569 / 0.4751 (peaks).
- An output's volume multiplies its gains, an output's delay adds to its coefficients' delay (up to 1000 ms); the
  phase flips the sign, which the meter cannot see (|sample| and squares).
- A link mapping both channels of a stereo file with link panning 0 gives each 0.7071 (constant power), so a stereo
  file at balance 0 on one output is 0.5 + 0.25 = 0.75.
- One output: a balance away from 0 lowers the level (the virtual source moves away from the one output: balance -1
  gives 0.5 of balance 0, -6 dB). By design (backlog, "The 2D panning law loses level away from the centre").
- 3D with four outputs at the corners of the room (-1/1, -1/1, 0), at the room's default fall-off of 12 dB per
  doubling: every output plays, by its distance; the centre (0, 0, 0) and a point straight above it 0.5 on each
  (before the output volumes), a source on a wall mostly on the two outputs of that wall (front (0, 1, 0): 0.692 /
  0.692 / 0.147 / 0.147), above an output (-1, 1, 1) 0.951 on it.
- Outside the room: the gains of the nearest point of the room, the level x (blurred distance of that point to the
  audience centre / of the source), 6 dB per doubling whatever the room's fall-off: (0, 2, 0) plays like (0, 1, 0) at
  0.514 of it, (-2, 0, 0) like (-1, 0, 0) at 0.514 of it; the delays from the real point (1.7 ms later).
- The blend at every start (30 ms, setting `VolumeBlendMilliseconds`) and the fades of a pause, a resume and a stop
  (20 ms, `StopFadeMilliseconds`) lie inside the 0.75 s allowance of every window and do not change a peak judged
  there. They matter only where a single line is compared, before a pause and after a resume (S23, S25): a line
  holding only the tail of the fade-out or only the start of the fade-in shows less than the level. The run copy's
  `user.config` keeps the values of the run that saved it: a changed default reaches a run only when the copy's
  settings hold none.

### S21 Fixed to channels, a stereo file in 3D (K)

1. After the end of I: `invoke 'Start next action "K fixed mono"'`; tK1 to tK4 as in S17 (each item 2.5 s, the next
   3 s after the one above). "K pan", a panning effect on "K fixed mono", sweeps from -1 to 1 in 2.5 s.
2. Pass when, on the lines 0.75 to 2 s after each anchor:

   | Item | Left | Right |
   |---|---|---|
   | K fixed mono (fixed to channels; stored balance -1, X -1) | 0.7071/0.5000 | 0.7071/0.5000 |
   | K fixed stereo (fixed to channels; stored balance 1) | 0.7071/0.5000 | 0.3536/0.2500 |
   | K stereo 3D left front (-0.5, 0.5, 0) | 0.7244/0.3866 | 0.1568/0.0826 |
   | K stereo 3D front (0, 1, 0) | 0.5569/0.3150 | 0.4751/0.2388 |

   and every line of K fixed mono from 0.75 to 2.25 s is 0.7071 +- 0.031 on both outputs (the panning effect would
   take one of them to 0, balance 0 gains to 0.5). End of K: the last line before tL1 is silent, 2.25 to 4 s after
   tK4. Evidence `S21-fixed.png`. The 3D rows keep 1/sqrt(2) per file channel: the links tick both channels.

### S22 Cross-fade started before the end (L)

"L fading out" (15 s, hard left) is followed by "L fading in" (`MainCrossFade`, `TimedBeforeEnd` 10 000 ms, 20 s at
882 Hz, hard right): it starts 10 s before the end of the first, which fades out over those 10 s (generated "Auto
fade out") while it fades in (generated "Auto fade in"), both linear.

1. `invoke 'Start next action "L fading out"'`; tL1; tL2 from `Started main action 'L fading in'.`
2. At tL2 + 2 s pause, 2.5 s after the pause line resume (S23 judges the pause); pc = tPause1 - tL2 is the part of
   the cross-fade played before it, and the cross-fade ends at tXEnd = tResume1 + (10 - pc).
3. Pass when:
   - tL2 - tL1 is 4.75 to 6.0 s (15 - 10 s, plus the delay of the first item's sound, after its play position);
   - L fading out alone, tL1 + 0.75 to tL2 - 0.5: left 0.5000/0.3536, right at most 0.01;
   - on every line with sound from tL2 + 0.5 to tPause1 - 0.1 and from tResume1 + 0.5 to tXEnd - 0.5 (at least 4,
     else NOT VALID): left + right = 0.5 +- 0.05 (a linear cross-fade; a constant-power one would reach 0.71, a
     missing fade-out 1.0); left a falling ramp from 0.5 to 0, right a rising one from 0 to 0.5 (at least 2 lines
     between, in order);
   - the first line after tResume1 + 0.5 with the left at most 0.01 comes at tResume1 + (10 - pc), -0.75 / +1.5
     (a restart of the fades: + 10);
   - after the cross-fade, tXEnd + 0.75 to 2: right 0.5000/0.3536, left at most 0.01.

   Measured (2026-12-27): the sum 0.515 to 0.530 (a line's peak is the falling side's value at its start and the
   rising side's at its end), 31 and 33 lines on the ramps, the end 0.26 s after its computed time.

### S23 Pause during the cross-fade (L)

1. The pause and the resume of S22 (`Playback paused: 4 action(s).`: both files and both generated fades).
   NOT VALID unless pc is 1.5 to 8.5 s (a press reaches the player 1.6 to 6 s after the call on a locked desktop).
2. Pass when "Resume playback" is enabled 1 s after the pause line (evidence `S23-cross-fade-paused.png`); a silent
   line comes within 1 s after the pause line and no line with sound until the resume line; both outputs went on
   where they stood, judged per output: the output's own last line with sound before that silent line and its own
   first line with sound after the resume differ by at most 0.04 (the outputs are streams of their own: one may fade
   out a line earlier than the other and start a buffer apart; a restart of the fades would put the left back at 0.5
   and the right at 0, at least 0.075 away with pc >= 1.5). A line that holds only the tail of the 20 ms fade-out
   is passed over when the output's line before it is more than 0.04 higher, and a line that holds only the start
   of the fade-in when the output's line after it is more than 0.04 higher (the same in S25 with 0.03);
   and the sound goes on without a break up to tXEnd - 0.5: no silent line from tResume1 + 0.5 and no stretch of
   more than 0.6 s without a line from tResume1 + 0.25 (no line means nothing was read). Where the cross-fade then
   ends is judged in S22.

   Seen once (2026-12-27 12:26, unlocked desktop, the resume press took 3.8 s): after the resume the right output
   read a few samples, then neither output read anything for 1.06 s before both went on (`final-b2`); not in the
   other runs. The same no-break check is made after the resumes of S20 and S25.

### S24 A main start ends a pause (L, M)

1. At tXEnd + 2.25 s pause again ("L fading in" alone; it has 10 s left); NOT VALID unless the pause line comes 2 to
   9.5 s after tXEnd. 1 s after the pause line `invoke 'Start next action "M main"'` (the next button stays enabled
   while paused); tM.
2. Pass when: `Started main action 'M main'.` within 10 s of the press; the log has `Paused action 'L fading in'
   stopped: a main start ended the pause.`; a silent line within 1 s after the pause line and none with sound until
   tM; at tM + 1 no enabled "Resume playback" button (evidence `S24-pause-ended.png`); M main (hard left) plays,
   tM + 0.75 to 1.75: left 0.5000/0.3536; every line from tM + 0.75 to the next pause has the right at most 0.01
   ("L fading in" does not come back).

### S25 Pause during a volume effect (M)

"M main" plays 15 s hard left; "M fade" (`ChainMultiply`) holds 1 for 2 s, then falls linearly to 0.25 at 11 s: the
left output 0.5 to 0.125.

1. At tM + 3.5 s pause (tPause3; pm = tPause3 - tM), 2.5 s after the pause line resume (tResume3). NOT VALID unless
   pm is 3.25 to 10.5 (at 3.25 s the fall has reached 0.4375, so a restart at 0.5 lies outside the allowance below).
2. Pass when:
   - (pm >= 4) tM + 2.25 to tPause3 - 0.1: a falling ramp between 0.5 and 0.125;
   - a silent line within 1 s after the pause line, none with sound until the resume line;
   - the left output's own last line with sound before the silent line and its first after the resume differ by at
     most 0.03, a line holding only a fade's tail or start passed over as in S23 (the effect stood still; a
     restart: 0.5); sound without a break (as in S23) up to tResume3 + (11 - pm) + 1.75;
   - (11 - pm >= 2.5) the falling ramp goes on after the resume;
   - the first line from tResume3 + 0.4 with the left at most 0.1388 (0.125 + tolerance) comes at tResume3 +
     (11 - pm), -0.75 / +1.5 (a restart of the effect: + 11);
   - tResume3 + (11 - pm) + 0.75 to 1.75: left 0.1250/0.0884; every line of M: right at most 0.01.
3. Evidence `S25-effect-paused.png`. The pass ends 2 s after the end of the fall; `player.ps1 stop -Owner run-smoke`
   (M main still plays).

   Measured (2026-12-27): 0.3583 before the pause, 0.3521 after the resume; the fall ended 0.56 s after its computed
   time.

### The four outputs (S26 to S29)

`Output levels 3.tpl`, environment `Default`, every output a Wave Out interface: the front pair on the default device
(-1), the back pair on device 0 (on a machine with one audio device the same speakers). Since the output mixer
(stage 2) a level meter reads the mix of its device channel, not one output: with all four on the two channels of
one device (the layout up to 2026-12-30, as in the example's "Full room") the front left and back left showed one
sum (0.5 + 0.25 = 0.75) and the back right's 500 ms delay turned the 441 Hz tone (220.5 periods) against the front
right's, cancelling it to 0 while both played. Two devices give each output a device channel and a meter of its own,
so the scenarios still tell a wrong output volume, delay, link or 3D share apart by output. Each device is a stream
of its own: the two pairs start up to a buffer apart.

| Output | Position | Device, channel | Output volume | Output delay | Link: stereo file | Link: mono file |
|---|---|---|---|---|---|---|
| 1 Front left | (-1, 1, 0) | -1, 1 | 1 | 0 | panning -1 (left channel) | panning -1 |
| 2 Front right | (1, 1, 0) | -1, 2 | 1 | 0 | panning 1 (right channel) | panning 1 |
| 3 Back left | (-1, -1, 0) | 0, 1 | 0.5 | 0 | panning -1 | panning -1 |
| 4 Back right | (1, -1, 0) | 0, 2 | 1 | 500 ms | panning 0 (both channels, 0.7071 each) | panning 1 |

Room as in part 2. The first level line after the load must list `1 'Front left'; 2 'Front right'; 3 'Back left';
4 'Back right'` (else NOT VALID). One `invoke 'Start next action "P balance 0"'` plays the whole list: ten items of
2.5 s, each 3 s after the one above (tP1 to tP10). The back right output is judged 0.5 s later than the others
(1.25 to 2.5 s after the anchor). Evidence `S26-four-outputs.png` after the second start.

| Item | Front left | Front right | Back left | Back right |
|---|---|---|---|---|
| P balance 0 | 0.5000/0.3536 | 0.5000/0.3536 | 0.2500/0.1768 | 0.5000/0.3536 |
| P balance -1 | 0.5000/0.3536 | 0 | 0.2500/0.1768 | 0 |
| P stereo balance 0 | 0.5000/0.3536 | 0.2500/0.1768 | 0.2500/0.1768 | 0.5303/0.2795 |
| P stereo 3D back (0, -1, 0) | 0.0897/0.0486 | 0.0841/0.0433 | 0.2746/0.1655 | 0.4093/0.2062 |
| P 3D centre (0, 0, 0) | 0.3536/0.2500 | 0.3536/0.2500 | 0.1768/0.1250 | 0.3536/0.2500 |
| P 3D front (0, 1, 0) | 0.4891/0.3458 | 0.4891/0.3458 | 0.0520/0.0368 | 0.1040/0.0735 |
| P 3D left wall (-1, 0, 0) | 0.4891/0.3458 | 0.1040/0.0735 | 0.2445/0.1729 | 0.1040/0.0735 |
| P 3D above front left (-1, 1, 1) | 0.6728/0.4757 | 0.1430/0.1011 | 0.0715/0.0506 | 0.0800/0.0566 |
| P 3D outside front (0, 2, 0) | 0.2516/0.1779 | 0.2516/0.1779 | 0.0267/0.0189 | 0.0535/0.0378 |
| P 3D outside left (-2, 0, 0) | 0.2516/0.1779 | 0.0535/0.0378 | 0.1258/0.0890 | 0.0535/0.0378 |

("0": at most 0.01.) The first start after the load is slow (the start delay in the backlog): tP2 - tP1 = 4.06 and
4.49 s were seen (4.75 s with the two devices, 2026-12-30), so that one gap is only bounded by 5 s, the others by 4;
the windows of P balance 0 follow its first level line ("Judging the lines").

### S26 Four outputs, output volume and delay (P1, P2)

Pass when: the log has `Loaded playlist '...Output levels 3.tpl', 12 items.`; the rows P balance 0 and P balance -1
above; in both the back left is 0.5 +- 0.03 of the front left (output volume 0.5); and the back right output starts
0.25 to 0.8 s after the front right and ends 0.25 to 0.8 s after it (its first and last line with sound from tP1 to
tP3; output delay 500 ms, lines 0.25 s apart). Measured: the end 0.51 to 0.53 s; the start 0.25 to 0.52 s, because
the four outputs are streams of their own that start up to a buffer apart (by design), so the end is the firmer of
the two.

### S27 A stereo file on four outputs, a link taking both channels (P3, P4)

Pass when the rows P stereo balance 0 and P stereo 3D back hold, with the RMS of the two-tone outputs as listed (the
back right one takes both file channels).

### S28 3D with four outputs, in Y and Z (P5 to P8)

Pass when the rows P 3D centre to P 3D above front left hold (the centre on all four outputs).

### S29 Sources outside the room (P9, P10)

Pass when the rows P 3D outside front and P 3D outside left hold, and the front left output of each is 0.514 +- 0.05
of its value for the nearest point of the room (P 3D front, P 3D left wall). End of the list: the last line is silent
2.25 to 4 s after tP10.

### S30 One output (Q)

`Output levels 4.tpl`: one output `1 'Mono'` at (0, 1, 0), device channel 1 of the default device; its link takes
both channels of a stereo file (link panning 0). One `invoke 'Start next action "Q mono"'` plays all four items (as
above). Pass when the log has `Loaded playlist '...Output levels 4.tpl', 6 items.`, the first level line after the
load lists `1 'Mono'`, and:

| Item | Mono |
|---|---|
| Q mono (balance 0) | 0.7071/0.5000 |
| Q stereo (balance 0) | 0.7500/0.3953 |
| Q stereo balance -1 | 0.3750/0.1976 |
| Q stereo 3D outside front (0, 2, 0) | 0.3750/0.1976 |

and balance -1 is 0.5 +- 0.05 of balance 0 (by design, -6 dB). Evidence `S30-one-output.png`.

## Load time (S31)

### S31 Load time of a large playlist (about 2 minutes, silent; 30 s more the first time)

Script `load/load-time.ps1`; the playlists come from `load/make-load-playlist.ps1` (defaults: 40 mono 16-bit WAV
files of 180 s, 606 MB, the 32 local files twice and 8 more once through `\\localhost\c$`, 72 manual rows on the
environment of `Output levels.tpl`). Nothing is pressed.

1. NOT VALID when less than 2 GB of memory is free (the player holds about 1 GB of samples; the times would measure
   the paging). Generate into the shared folder `C:\Temp\next-player\load-playlist` (not the round folder: the WAV
   files are kept between runs; written the first time in about 30 s, NOT VALID with less than 2 GB free on the disk).
   Both playlists are written anew every run: the player saves "Load fresh.tpl" while it measures it. NOT VALID when
   the network path of `net-01.wav` does not answer (administrative share off).
2. `player.ps1 start "C:\Temp\next-player\load-playlist\Load fresh.tpl" -Copy -Owner run-smoke` (nothing about the
   files saved: durations, true peaks and formats are measured). Wait for the window `Load fresh - NexT Player`,
   the tool bar, and in the log, after `Loading playlist '<that path>'.`, the lines `Playlist load: <moment> after
   <N> ms; <R> waveform requests took <T> ms on the UI thread, <C> waveforms computed.` up to `background work
   done` and `UI idle` (at most the limit of (3) plus 15 s). The log is shared: a line counts only when its time
   after the `Loading playlist` line agrees with its N within 0.5 s. No `rows shown` line: NOT VALID (a build
   without the measurement). Evidence `S31-load-fresh.png`.
3. Stop it, the same with "Load saved.tpl" (time stamps, durations and true peaks saved: only the waveforms and the
   format probes are computed), stop.
4. Pass when, for each of the two loads:

   | Check | Limit | Measured 2027-01-02 (fresh / saved) | Before the load-time work |
   |---|---|---|---|
   | log `Loaded playlist '...', 72 items.`; the list shows 72 rows | | | |
   | (1) `rows shown` | at most 10 s | 3.0 to 4.1 s / 3.4 to 4.8 s | 13.7 s |
   | (2) `commands enabled` | at most 12 s | 3.7 to 5.0 s / 3.8 to 4.9 s (0.1 to 1.7 s after the rows) | 13.7 to 14.2 s |
   | (3) `background work done` | fresh at most 240 s, saved at most 20 s | 80.6 to 88.0 s / 3.9 to 6.3 s | 115 s / 13.8 s |
   | waveform requests' time on the UI thread (the largest of the lines) | at most 250 ms | 17 to 25 ms | 6.7 to 7.4 s |
   | waveform requests | at most 600 | 222 | 3139 |
   | waveforms computed | at least 40 (one per file) | 41 | 41 |
   | duration text of every row on screen | `03:00` | | |

   The times get a factor of about 2.5 to 3 over the measured, so that a loaded machine does not fail them: they
   catch a stall and the old 14 s. The count and the UI time of the waveform requests do not depend on the load of
   the machine (no disk or network access on the UI thread) and are the firm signal of a regression. The fresh
   background time is the true peak pass: one file at a time, about 2 s per file here (see the backlog).
5. `results.md` lists per load all five moments, the request count and UI time, the player's peak working set (about
   1.5 GB fresh, 0.95 GB saved) and the free memory at the start. Baseline:
   `.claude/skills/ui-smoke/baselines/load-time-round2/results.md` (2027-01-02, exe 03:09:41, S1 and S31 pass).

## Not covered

- The text window ("Show text line after 10 seconds") and the PowerPoint slide: both come only with "Undiscovered
  creature", which cross-fades in 15 s before the end of "Love letters" (3:13 after its start; the text 10 s
  later), and the slide action starts PowerPoint. Check by hand when the text window library or NetOffice changes.
- The effects of the example: "Fade effect" and "Pan effect" on "Love letters" start in S7, which resets about 2 s
  later; the cross-fade to "Undiscovered creature" is never reached. Volume and panning effects are measured on
  tones in S12 to S15 instead.
- A disabled item: S7 checks only the log (no start line of "Big Ben chime" while its clock passes 5 s), not the
  output.
- Voice control (System.Speech, no NuGet package), the 3D position editor (HelixToolkit: "Define channel locations"
  in the settings), ASIO and WASAPI output, the export itself (asks for a file name).
- Whether the sound is right: listen once by hand after an NAudio upgrade.
- S9 to S30 measure what the player hands to NAudio, not what the device plays: a wrong or muted device, the
  Windows volume, a driver that drops the stream, swapped left and right in the device or the cabling, and clicks
  (also at a pause), distortion or an uneven fade by ear are not seen. Nor are: the sum of two outputs on one device
  channel (the meter reads the mix of its device channel, two sources on one output are judged in S11; S26 to S29
  give each output a device channel of its own), the clip warning of the mix, timing finer than half a second (the
  blend of 30 ms at a start or a change, the 3D delays of a few milliseconds between outputs), the phase of an output
  or a link (the meter takes |sample| and squares), the link's own volume and delay (the output's are covered in
  S26), and ASIO, WASAPI and DirectSound.
- A seek while paused: the player has no seek control (the play-from mark only applies to the next start).
- Limits of S17 to S30: stereo mappings only "one channel per side" and "both channels at panning 0"; one
  four-output layout (corners of the room, one height) and one single output; Z only above an output and at the
  centre; outside the room only in the plane of the outputs; a main start ending a pause only with a main paused
  alone; the media key; the clock during the pause (S7 checks it on the example).
