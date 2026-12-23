# UI smoke tests of NexT Player

Eight short scenarios that fail when a package the player ships with breaks: NAudio (decoding, the device list,
the output), Serilog (the log file), Extended.Wpf.Toolkit and the WPF windows (settings), ReportViewer (print
preview), `XmlSerializer` (load and save). Written for the NuGet upgrade (`.claude/tasks/update-nuget-packages.md`);
rerun them after every change of packages, the build or the output code.

## How to run

```powershell
& .\.claude\scripts\player.ps1 build                                   # the scenarios run the last Debug build
& .\.claude\tests\ui\run-smoke.ps1 -Task update-nuget-packages -Round 2   # all; about 80 s
& .\.claude\tests\ui\run-smoke.ps1 -Round 2 -DropWasapiEnvironment       # all, on a copy without the WASAPI environment
& .\.claude\tests\ui\run-smoke.ps1 -Scenario S1,S2 -Round 2               # some
& .\.claude\tests\ui\run-smoke.ps1 -Silent -Round 2                       # without the two that play sound
```

**Known crash (2026-12-23):** with the example as it is, the player dies about a second after any playback starts
(`MMDevAPI.dll` access violation, or a call to address 0), so S7 and S8 fail. The example holds one environment
(not this machine's) with a WASAPI output; without it nothing crashes. `-DropWasapiEnvironment` removes it from the
copy (results go to `round<N>\no-wasapi\`). Run both until the defect is fixed: the plain run shows the defect,
the other one the playback.

- The runner copies `Examples\` to `C:\Temp\next-player\<task>\round<N>\Examples\` (fresh each run: S6 changes
  the copy) and starts the player with `player.ps1 start <copy> -Copy`: the user's settings, last playlist and the
  example in the repository are not touched.
- It refuses to start while another player runs from `C:\Temp\next-player\run\` or `player.ps1` still records a
  running player (another agent's run): one player per machine. Wait and retry. It starts the player with
  `-Owner run-smoke`.
- `-PlayerExe <NextPlayer.exe>` runs the scenarios against another build (a worktree of another branch); `-Out
  <folder>` puts the results elsewhere than `<task>\round<N>`. A scenario may be listed twice (`-Scenario S7,S7`).
- Output in the round folder: `results.md` (every check with its value), one screenshot per scenario, the
  `Examples\` copy. Exit code 0 when all passed. The console prints `PASS`/`FAIL` per scenario and the failed checks.
- **S7 and S8 play sound** (`All features example.tpl`, quietly): turn the computer's volume down first or use
  `-Silent`. Both end with "Reset the list".
- Every scenario also fails when the player crashes (Windows "Application Error" or ".NET Runtime" event for
  `NextPlayer.exe` since the scenario started) or when `C:\Temp\NextPlayer.log` gets an `[ERR]`, `[WRN]` or
  exception line in that time. The log is shared: a player another agent runs at the same time can add lines.
- After a crash the next scenario starts a new player.

## Scenarios

Each scenario lists what the runner does with plain `player.ps1` where possible, so that a step can be repeated
by hand. "Tip" is the tool tip `player.ps1 invoke` matches. Times are from the baseline run (2026-12-23,
`C:\Temp\next-player\update-nuget-packages\round1\baseline.md`). The helpers the runner needs beyond `player.ps1`
are in `smoke-lib.ps1` (dot-source it to drive the player by hand: `Get-NowName`, `Get-MessageList`,
`Select-PlaylistRow`, `Get-LogSince`, ...).

### S1 Start and load the example playlist (20 s, incl. the copy and the start)

1. `player.ps1 start "C:\Temp\next-player\<task>\round<N>\Examples\Playlists\All features example.tpl" -Copy`;
   wait until `player.ps1 status` shows the window `All features example - NexT Player` (2 s warm, 35 s on a cold
   first start) and the log has `Loaded playlist '...All features example.tpl', 20 items.`
2. Pass when: the log has `Starting NextPlayer`; the list `Playlist` has 20 rows; the duration texts
   (`textDuration`, tip `Duration (minutes:seconds)`) of the playlist read `01:16 00:01 02:06 03:28 00:03 00:03 03:02`;
   the status bar `Cache size: n` is above 10 000 000 (17 770 166 in the baseline: the files were decoded); the
   button tip `Start next action "Flute music"` exists; the "Now" panel shows `No action`; `ClockText` is
   `00:00:00`; the status bar says `Triggers: 0`; the message list (`PART_Scroller`) starts with
   `--- Loading ...All features example.tpl` and has no line with error, fail, cannot, not found, exception, missing.
   (The baseline lines: `Voice recognition stopped.`, `Presentation is not opened.`)
3. Evidence: `S1-loaded.png`.

### S2 Settings dialog: audio channels and output devices (8 s)

1. `invoke "Open settings dialog"`; window `Settings`; on the tab `Playlist settings` the check box
   `Use NAudio (Media Player if unchecked)` is checked (otherwise S7 and S8 would not test NAudio); select the tab
   `Audio output`.
2. Pass when: the environment selector (combo box `Dropdown`) shows `Default` and lists `Headset` (environments of
   the playlist); two physical channels whose interface selector shows `Wave Out: WaveOutAudioInterface` and lists
   `ASIO`, `Direct Sound`, `WASAPI`, `Wave Out`; the device selectors (tip `Default windows device`) list at least one
   device (NAudio's Wave Out enumeration; 3 in the baseline); five `Test channel` buttons (3 logical, 2 physical).
3. Close the window (title bar close). Evidence: `S2-settings-audio.png`.

### S3 About dialog (3 s)

1. `invoke "Open about dialog"`; window `About NexT Player`.
2. Pass when: texts `NexT Player` and a version `n.n.n.n` (2.1.2.0) are shown; the document `AboutText` starts
   with "NexT Player is a (mainly) music player".
3. Close. Evidence: `S3-about.png`.

### S4 Print preview (ReportViewer) (8 s)

1. `invoke "Print playlist"`; window `Print playlist`. Nothing is printed.
2. Pass when: the report viewer's tool bar shows a `Print` button (within 20 s); the combo box `TemplateList` lists
   at least one template; the page box `Current Page` reads `1` (the report was rendered: "Action list" with the 20
   actions in the screenshot).
3. Close. Evidence: `S4-print-preview.png`.

### S5 Export dialog (3 s)

1. `invoke "Export playlist"`; window `Export playlist`. "Export..." is not pressed (it asks for a target file).
2. Pass when: the dialog reads `Number of audio file actions: 7`, `Number of audio files to write: 7`,
   `Number of presentations to write: 1`.
3. Close. Evidence: `S5-export.png`.

### S6 Edit and automatic save (5 s)

The player saves a changed playlist by itself one second after the change (setting `SavePlaylistOnChange`, on by
default); it writes into the copy under `C:\Temp`, never into the repository.

"Increase relative volume of the selected action" leaves the selected action alone and multiplies the volume of
every other action by 0.95; "Decrease" multiplies them by 1.05. The pair does not restore the old values (x 0.9975).

1. Select the row `Flute music` (UI Automation selection; `player.ps1` cannot do this).
2. `invoke "Increase relative volume of the selected action"`.
3. Pass when: within 10 s the copy's `.tpl` is newer and a `.tpl.bak` exists (the automatic save writes no log
   line), the file parses with 20 items, `Big Ben chime, 5 sec after start` has `Volume` 0.361 (0.38 x 0.95) and
   `Flute music` still 0.24.
4. `invoke "Decrease relative volume of the selected action"`; pass when the file is saved again with `Big Ben`
   at 0.37905 (x 1.05).
5. Evidence: `S6-saved.png`.

### S7 Playback: next, pause, resume, next, reset (21 s, plays sound)

1. `invoke 'Start next action "Flute music"'`. Pass when: within 5 s the log says `Started main action 'Flute music'`,
   the "Now" panel shows `Flute music`, the next button's tip is `Start next action "Love letters"`, the
   `Playing position` texts change within 2 s, `ClockText` runs. Evidence `S7a-playing.png`.
2. `invoke "Stop/pause the playback"`. Pass when: `Resume playback (main line only)` becomes enabled; the clock
   stands still for 2 s; no `Playing position` text is on screen (it shows only while playing); "Now" still shows
   `Flute music`. Evidence `S7b-paused.png`.
3. `invoke "Resume playback (main line only)"`. Pass when the clock runs again.
4. `invoke 'Start next action "Love letters"'`. Pass when the "Now" panel shows `Love letters` and the log says
   `Started main action 'Love letters'`. Evidence `S7c-next.png`.
5. `invoke "Reset the list"`. Pass when: "Now" shows `No action`, next is `Flute music`, clock `00:00:00`, no
   `Playing position` text on screen. Evidence `S7d-reset.png`.

### S8 Triggered start: "Big Ben chime" at playlist clock 5 s (10 s, plays sound)

1. `invoke "Start the playlist in passive mode"`. Pass when the log says `Playlist started in waiting mode.`
2. Pass when within 9 s the log says `Trigger 'Big Ben chime, 5 sec after start' activated because 'playlist clock'
   position is between ... must be 5000.` and `Started parallel action 'Big Ben chime, 5 sec after start'.`, and
   2 s later a `Playing position` text other than `00:00` is on screen. Evidence `S8-big-ben.png`.
3. `invoke "Reset the list"`; pass when nothing plays.

## Not covered

- The text window ("Show text line after 10 seconds") and the PowerPoint slide: both come only after "Undiscovered
  creature", 17 s into the list, and the slide action starts PowerPoint. Check by hand when the text window
  library or NetOffice changes.
- Voice control (System.Speech, no NuGet package), the 3D position editor (HelixToolkit: "Define channel locations"
  in the settings), ASIO and WASAPI output, the export itself (asks for a file name).
- Whether the sound is right: listen once by hand after an NAudio upgrade.
