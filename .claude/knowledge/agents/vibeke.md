# Vibeke - notes about testing the UI of NexT Player

## Running

- UI smoke tests: `.claude/tests/ui/run-smoke.ps1` (scenarios in `smoke-tests.md`, helpers in `smoke-lib.ps1`).
  Dot-source `smoke-lib.ps1` to drive the player by hand from a scratch script.
- Always `player.ps1 start <copy of the playlist under C:\Temp> -Copy`. Copy all of `Examples\` (the playlist refers
  to `../Source files/`). The player saves a changed playlist by itself a second or more after the change
  (`SavePlaylistOnChange`, default on; up to 7 s seen while playing) and keeps `<file>.tpl.bak`.
- `player.ps1` records one player for the machine (`C:\Temp\next-player\player.json`): `start` refuses while it
  runs, and with `-Owner` another agent's `invoke`/`stop` refuse too. `run-smoke.ps1` uses the owner `run-smoke`.
- The scratchpad is shared with other agents of the session: give scratch scripts unique names (`vibeke-*.ps1`).
- Start to usable: 7 to 10 s (title `All features example - NexT Player`, then the log line `Loaded playlist ...,
  22 items.`, then the tool bar is on screen; right after the title the buttons may still report off screen).
- Crash check: Windows writes "Application Error" / ".NET Runtime" events for `NextPlayer.exe`
  (`player.ps1 crashes`, `Get-CrashEvents`). `Get-Process` still finds a crashed player for about 20 s while Windows
  Error Reporting dumps it: do not use it as the alive check.
- The log `C:\Temp\NextPlayer.log` is shared by every player on the machine; filter by time (`Get-LogSince`).
  Useful lines: `Starting NextPlayer`, `Loaded playlist`, `Started main|parallel action '<name>'`,
  `Trigger '<name>' activated because ... must be <ms>`, `Deleted item`, `Playlist started in waiting mode`.
  Pause, resume, reset and the automatic save are not logged.

## Reading the UI (UI Automation)

- Never walk the whole tree while something plays: the moving waveforms make a walker crawl or fail ("Unrecognized
  error", E_UNEXPECTED). Use `FindAll` with property conditions (tool tip = `HelpTextProperty`, automation id,
  control type, `IsOffscreen = false`) and a `CacheRequest`; even so a query takes about a second during playback.
- Texts in the status bar ("Triggers: n", "Cache size: n") are only in the raw view.
- Main window: clock `ClockText`; message list `PART_Scroller` (an Edit, ValuePattern); playlist `Playlist` (rows are
  ListItems: file row name = "<name><file name>", parallel "(n) <name>...", comment "Comment '<text>'"); durations
  `textDuration` with tip "Duration (minutes:seconds)"; positions: Text with tip "Playing position
  (minutes:seconds)", on screen only while playing (row and "Now" panel).
- "Now" panel = the first `textName` (or "No action") after the Text "Now". The next action is in the tool tip of
  the next button: `Start next action "<name>"` (no next: "No next action").
- Transport tips: `Start next action "<name>"`, `Pause playback`, `Resume playback`,
  `Reset the list`, `Start the playlist in passive mode`, `Restart "<name>"`. "Pause playback" pauses the main line
  and the parallels. Tool bar: `Open settings dialog`,
  `Open about dialog`, `Print playlist`, `Export playlist`. Parallels: Button name `1`..`n`, tip
  `Press to start / stop` (disabled ones match too: `player.ps1 invoke` then finds several).
- The buttons under the playlist (add, remove, move) are not in the UI Automation tree; use the keys (Delete,
  Ctrl+Up/Down) on a focused row.
- Message boxes and other owned windows sit under the main window in UI Automation, not at the top level
  (`player.ps1 status` does not list them). Answer them with a key after activating the box's own window handle;
  their buttons are Panes without InvokePattern.
- Keys: activate the player window first, then focus the target element (a focus set before the activation is
  lost), check that the foreground window belongs to the player, then send (`keybd_event` and `SendKeys` both work).
  Enter on a row is "play this": a key meant for a dialog that lands on the list starts playback.
- Settings dialog (`Settings`, top level): tabs `Playlist settings` (no `Use NAudio` check box since 2026-12-25;
  environment combo `Dropdown`), `Audio output` (combos per physical channel: interface, device with
  tip `Default windows device`; buttons `Test channel`, `Setup channel` (shown also with the devices hidden),
  `Define channel locations`; switches with automation ids `ShowLinksSwitch` / `ShowDevicesSwitch`, UIA Toggle flips
  them). Print:
  window `Print playlist`, report viewer tool bar (WinForms) with `Print`, `Current Page`. Export: `Export playlist`.
  About: `About NexT Player`, document `AboutText`.
- The editor follows the producer while "Follow: Producer" is checked, and "Reset the list" checks it again;
  uncheck after the reset, then select another row and back to get the selected action into the editor.
- Delay field of an action in the editor: an Edit without tip (cross-fade items: tip `Cross-fade duration`); it
  commits on losing the focus (send Tab).

## Sampling during playback

- The procedure, its scripts (round set-up, fast sampling, message boxes, close check) and its pitfalls are the
  skill `.claude/skills/live-run/SKILL.md`; use it instead of copying old round scripts from `C:\Temp`.
- Relative volume: the buttons "Increase / Decrease relative volume of the selected action" act on the selected
  row; read the volumes from the saved `.tpl` (every edit saves once). "Down" raises the others when they can take
  it, otherwise lowers the selected track; the message line says which.
- The repository's `Examples\Playlists\All features example.tpl` was found modified in the working tree on
  2026-12-26 03:39 (items disabled, file time stamps changed: a player run saved into it). Copy playlists from HEAD
  (`setup-round.ps1` does) and report such a change; do not revert it yourself.

## Scripting traps

- The user may be at the machine and unmute or raise the speakers mid-run (2026-12-26: muted at 13:02, 0.26 at
  13:05, 0.48 at 13:08). Re-read the default endpoint (`IAudioEndpointVolume` via NAudio from the build output,
  read-only; scratchpad `vibeke-endpoint.ps1`) right before every press that plays, not only at the start.
- `Select-Like` / `Select-PlaylistRow` no longer call `SetFocus` (only with `-AllowFocus`), but other pattern calls
  still bring the player to the front (see "Foreground on an unlocked desktop"). Before that change they did: on 2026-12-26 typed text reached the playlist (" player." = Space Next
  started a track, R reset, "." added a volume effect "Fade out"). When the desktop is unlocked, select with
  `SelectionItemPattern` only, check the foreground process after every focus step, and stop the scenario if it is
  the player.
- Posted mouse messages (WM_MOUSEMOVE / LBUTTONDOWN / UP to the main window) are ignored by WPF also on an unlocked
  desktop: lane and waveform clicks need the real mouse.
- UI Automation's walk of the desktop (`RootElement.FindAll(Children, ...)`) asks every top-level window and is as
  slow as the slowest program on the machine: on 2026-12-30 it took 15 to 112 s or timed out ("Operation timed out",
  0x80131505) while each window alone answered in under 0.9 s, with or without a player. Cause seen: the machine
  under load from other sessions (an orphaned Git Bash `find / -name mp4edit*` at one full core since 15:36, System
  43 %, processor queue up to 119; another repository's `dotnet test`). `smoke-lib.ps1` therefore finds the player's
  windows by `EnumWindows` on its process id (visible, unowned) and `AutomationElement.FromHandle`; `player.ps1`'s
  `Get-PlayerWindows` (status, tree, invoke, shot -Window) still walks the desktop. Probe: `Get-Process` with
  `Responding`, `SendMessageTimeout(WM_NULL)` per top-level window, `\System\Processor Queue Length`.
- Under such load the first start after a load played slower than real time: "F stereo centre" (2.5 s) sounded for
  4.7 s and its trigger at 3000 ms came 5.8 s after the start line (normally 3.8 s).
- `close-check.ps1` failed from a one-liner ("Cannot bind argument to parameter 'Path'"); `player.ps1 stop -Owner`
  closes cleanly.

- `shot-lib.ps1` compiles only in Windows PowerShell 5.1; in 5.1 the add bar's flyouts closed again at once. While
  the desktop is unlocked a screen capture (`Graphics.CopyFromScreen` of the window rectangle) in PowerShell 7 shows
  flyouts; check the lock first (a capture of the lock screen holds private data: delete it).
- Another agent may rebuild during a run: `player.ps1 status` shows the build time of each start.

## Foreground on an unlocked desktop (2026-12-27)

- Measure, do not assume: poll the foreground process every 20-50 ms around each step. Safe (never took it):
  `FindAll`, property reads, `player.ps1 shot` (PrintWindow), posted keys. Took it: Toggle of "Follow: Producer"
  (calls `SetPlaylistInFocus`), TransformPattern resize (`Save-FreshShot`, `Load-Skin`'s callers), ScrollPattern on
  the editor, some `SelectionItemPattern` row selections. Starting the player did not take it.
- Once the player has the foreground, `SetForegroundWindow` back to the terminal fails from the script's process
  tree while it runs (`LockSetForegroundWindow` did not help); it works from a fresh PowerShell tool call (handle of
  the terminal: `(Get-Process -Id <WindowsTerminal pid>).MainWindowHandle`).
- What works: run every pattern call only while locked (`LogonUI` running; check before each step and abort when
  it unlocks), restore the window to Normal at the start of a batch and minimise it at the end
  (`WindowPattern.SetWindowVisualState`): an unlock then finds another window in front. Idle time of the user:
  `GetLastInputInfo`. This user locked and unlocked every 5 to 15 minutes at night: batches of 1 to 2 minutes.
- Posted keys need keyboard focus inside the player: posted to a window that was never active they did nothing;
  after locked batches (the window had been activated) Ctrl+M arrived.
- `player.ps1 shot` / `Save-Shot` print `MainWindowHandle`, which can be a tool tip window (a tool tip opens on a
  radio button selected by UI Automation): print the handle of the UI Automation window instead
  (`Save-MainShot` in the round scripts `C:\Temp\next-player\skin-streamline-live\round1\scripts\`).
- PowerShell variables are case-insensitive: `$o` in a helper overwrote the output folder `$O`.

## Locked desktop (check first: foreground process `LockApp`)

- The desktop locks by itself about 27 minutes after an unlock when nobody works at the machine: re-check the lock
  before every step that needs it (Winlogon event 811 `<Sens>`, 4 = lock, 5 = unlock).
- While locked every UI Automation pattern call into the player (Invoke, Select, Expand, Collapse) takes about
  2.0 s; property reads and `FindAll` stay fast. That is why smoke S2 takes 33 to 45 s locked and 7 to 13 s unlocked.
- While locked the add bar's flyouts do not open by UI Automation at all; use the keys (`;` `.` `,`,
  Ctrl+Shift+Up / Down / End) by posted messages.

- Lock times: Winlogon/Operational event 811 from `<Sens>`, notification 4 = lock, 5 = unlock.
- While locked: no hardware input reaches the player, `SetForegroundWindow` and UIA `SetFocus` on the window fail,
  posted mouse messages (`PostMessage` WM_LBUTTONDOWN...) are ignored by WPF even with `SetCursorPos` first. So
  click, drag, hover, right click, double click and tool tips cannot be tested; hand them to a later run.
- Posted keys work: `PostMessage` WM_KEYDOWN/WM_KEYUP to the main window reach the focused element (playlist key
  bindings: Space, Enter, Z, S, M, digits). Modifiers: `AttachThreadInput` to the player's UI thread plus
  `SetKeyboardState` (Shift+M and Ctrl+Shift+M worked). Tab via posted message does not move the focus.
- UIA `SetFocus` on a row works only on the row that already has the focus or sometimes not at all ("Operation is
  not valid"); selecting with `SelectionItemPattern` works. A focus change re-queries the commands' `CanExecute`.
- Screenshots (`PrintWindow`) show a stale frame during playback: nudge the window height by 1 px (TransformPattern
  `Resize`) before each shot. Width cannot be changed: 875 px is the 700 DIP minimum at 125 % scaling.
- Common file dialogs (Replace file, Load skin): their UIA elements are Panes without patterns; fill the name with
  `WM_SETTEXT` to the `Edit` inside control 1148 and `BM_CLICK` on control 1 (Open) or 2 (Cancel).
- Helpers: `C:\Temp\next-player\play-from-here-mark\round4\scripts\` (`vibeke-lib.ps1`, `vibeke-post.ps1`,
  `vibeke-skin.ps1`, `vibeke-setup-copy.ps1`, `vibeke-crop.ps1` to enlarge a part of a shot, `round5-mouse.ps1`).

## Player facts learned by trial

- Command buttons show `CanExecute` from the last re-query (on 2026-12-26 the pause button was enabled right after a
  UIA "Next"). Invoking a disabled button throws "Unrecognized error".
- Transport tips change with the state: `Restart "<name>"` once something played (not "Restart the last action"),
  `No next action` on the next button, which stays enabled and then starts the passive mode (during a pause that
  stops the paused track). Editor buttons `Start "<name>"` (disabled while that item plays), `Stop "<name>"`,
  `Set "<name>" as next`. The editor of a cross-fade item has no start-type radios (`radioManual` is absent).
- Parallel numbers (since "globals, then the locals of the current track"): 1 Laughter, 2 Chime, 3 Chime 2, stable
  through start, "Next" and reset; timed parallels carry "(0)" in their row name and have no button. Offered: the
  globals always, plus the locals of the playing track (before the start: of the next track); parallels below a
  track's effect rows belong to the track (since 1f022da), so 2 and 3 are offered while "Love letters" plays.
- Effective values: the row's status icon has a vertical volume bar (`EffectiveVolume`); a panning effect's row
  shows its balance; the editor's "90%" / "70%" (raw-view texts) are the stored values. Effect rows show a position
  but not with the tip "Playing position (minutes:seconds)".
- Useful log lines: `Main action 'X' fades out for the cross-fade of 'Y'`, `... was fading out: stopped by a new main
  start`, `Parallel 'X' of the previous pass of 'Y' stopped by the restart`, `Paused action 'X' stopped: a main start
  ended the pause`, `[WRN] Action 'X' cannot start: passed over with its dependants`, `Effect 'X' ended: its targets
  have stopped`, `New actions go to place Before|After|End`, `Added item 'X' at index n`, `Deleted item 'X'`,
  `Keep-awake request taken|released`. Trigger lines give playlist-clock ms even where they name a track.
- Missing files: red name, no waveform; at load "Cannot open as audio file '<path>'", at start "File not found:
  <name>". Edit the copy's `FileToPlay` to a path that does not exist. A file on an unreachable share
  (`\\192.0.2.1\share\x.mp3`) loads as missing too, after at most 5 s per place (`Common.FileTimestampCheck`), and logs
  "File not reachable: <name>".
- Add bar (ids): `AddFilesItem`, `AddTextItem`, `AddPowerPointItem`, `AddAutoVolumeItem`, `AddAutoPanningItem`,
  `AddCommentItem`, each plus `Before` / `After` / `End`; the default place carries ItemStatus `default`. The flyout
  is in the main window's UIA tree; invoking a group button toggles its flyout, and UIA can leave two open. Keys on a
  row: `;` comment, `.` volume effect (named "Auto fade out"), `,` panning effect, Ctrl+Shift+Up / Down / End set the
  default (posted with `Post-KeyMod`).
- Delete box: a Win32 `#32770` titled "NexT Player" ("Delete this action?\n\n<name>"); `No` is id 7 and
  `BS_DEFPUSHBUTTON` (`DM_GETDEFID` = 7), `Yes` id 6. Enter posted to the box answers No, `BM_CLICK` on 6 deletes.
  `player.ps1 shot -Window 'NexT Player'` fails there (two windows match).
- Closing by `WindowPattern.Close`: the process ends in under a second; nothing is logged about the close. The copy
  run's settings are `%LOCALAPPDATA%\MC\NextPlayer.exe_Url_jktqk5m0rvx4bltoqxsnfbytihevuhhv\2.1.2.0\user.config`
  (`LastPlaylistFile`, `AddPlace`), written at the load and at the close and shared by every agent's `-Copy` run
  (the default place may be another run's).
- A selection through `SelectionItemPattern` does not uncheck "Follow: Producer" (a click does): uncheck it with
  `Set-Check 'Producer' $false` before selecting a row for the editor. "Reset the list" checks "Producer" again.
- "Play from here" lane: automation id `PlayFromMarkLane` (Slider, RangeValue in ms; Max = duration). The peer
  refuses values outside the played part ("out of range"); a mark outside it arises by moving "Start at" / "Stop by"
  afterwards (the fields have no tool tip: find them by their value).
- The lane accepts any value between "Start at" and the end minus "Stop by", also on a never-started item: the
  scripted path to a mark without sound is `RangeValuePattern.SetValue(ms)` on `PlayFromMarkLane`. Ctrl+M posted
  (Post-KeyMod) on a never-started item writes "No playback position: mark not set."; the Set mark button stays
  disabled with the tip "No playback position: play or pause the file, or click the lane above the waveform".
- Skin editor (Appearance tab): swatches are `PART_ColorPickerToggleButton` (no tip, find by index inside the Group
  of the section: Buttons 0-2 main back/frame/colour, 3-5 secondary; Playlist 0-2 selected, 3-5 next, 6 manual,
  7 active, 8 playing, 9 comment). Toggle opens the pop-up also while locked; it is a window of its own
  (`AutomationElement.FromHandle`), with R/G/B/A sliders (RangeValue, Maximum 255) and buttons "Close and keep the
  colour" / "Close and put back the previous colour"; Esc posted to the pop-up window cancels. Closing the settings
  window reloads the skin file (edits gone). A skin's ignored attribute shows in the message list as
  `Skin: setting "X" not known or not readable, ignored.`
- File dialogs: `WM_GETTEXT` on the Edit in control 1148 returned an empty name; take a PrintWindow of the dialog.
- Physical channel window: "Setup channel" (tip) in Audio output opens `Audio <n>`; read-outs `OutputLevelText`,
  `DeviceLevelText` (empty when idle); the level bar itself is not in the tree.
- Playlist row names in UI Automation: effects `Effect '<name>'`, panning `PanningAutomation '<name>'`, slide
  `PowerPoint '<name>' SetByIndex <n>`, parallels `(<n>) <name><file>`.
- Mark controls in the editor: button tips `Set "play from here" mark at the playback position` / `Remove "play from
  here" mark`, position text tip `Playback position`, mark field tip `"Play from here" mark
  (minutes:seconds.milliseconds)` (ValuePattern). The button needs PlayPosition > StartPosition, so it is disabled on a
  never-started item; Ctrl+M there writes "No playback position: mark not set.". On a paused item
  (2026-12-26) button, Ctrl+M on the focused row and lane all set the mark at the paused position; the row's mark
  text is hidden while playing or paused (the pennant on the row waveform shows). Probe script: scratchpad
  `vibeke-mark-lib.ps1` (copy in `C:\Temp\next-player\mark-paused\round1\scripts\`).
- The editor's waveform (`PlayPositionControl`) has no automation peer: a seek cannot be done by UI Automation.
- The message list drops a line equal to the previous one; read the log (`starts from its mark`) to count starts.
- The settings dialog's tab "Appearance" has "Set default skin" and "Load skin from file" (the `.tps` files are in
  `NextPlayer\Resources\Skins\`).

## Output levels (smoke S9 to S16)

- Playlist `.claude/tests/ui/output/Output levels.tpl`, tones from `make-tones.ps1 -Folder <copy folder>` (not
  committed, `tones/` ignored). Cosines whose crests fall on samples (441 / 882 Hz at 44.1 kHz), amplitude
  23170/32768: the peak of a window is exact.
- Expected peak per output = 0.7071 x volume x g; g for two outputs at X -1 / 1 (constant power): balance 0 ->
  0.7071 / 0.7071, -1 -> 0.7071 / 0, -0.5 -> 0.75 / 0.4330. So a -3 dBFS mono tone at volume 1 gives 0.5 per side
  in the centre and 0.5 on one side when hard panned.
- The meter reads the mix of its DEVICE CHANNEL (one mixer per device since output mixer stage 2,
  `DeviceMixer` feeds `LinkWriter`'s `physical.LevelMeter` per device channel): two sources on one output give the
  mix (S11), and two outputs on one device channel log the same sum on both. `Output levels 3.tpl` therefore puts
  its back pair on Wave Out device 0 and the front pair on -1 (device key `WaveOut <n>`: separate hosts even on one
  endpoint). A 500 ms output delay is 220.5 periods of 441 Hz: summed with the undelayed copy it cancels to 0.
- "Fixed to channels" (decision 2026-12-29): factor 1 on every output, only the link counts: the mono tone 0.7071
  per output, the stereo file at link balance -1 / 1 its left / right channel alone (0.7071 / 0.3536). The law with
  the formulas: `.claude/tasks/multichannel-panning-review.md`, "The law as it is".
- A log line is written when any peak > 0, plus one zero line after; a reader period without samples writes a zero
  line mid-play.
- This machine has one active render endpoint (Realtek speakers, mix format 48 kHz): the hosts run at 48 kHz and the
  44.1 kHz tones are resampled; the peaks stay within 0.0005 of the 44.1 kHz values.
- Effects on a parallel: `ExecutionType Parallel`, `EffectTargetMain None`, `EffectTargetParallel Last`, placed below
  the parallel; `DelayReference LastProducer` then refers to that parallel. Global parallels get no effect targets.
- Comment rows are skipped by the structure (not "next"); a parallel keeps playing through a "Next"
  (`StopMainKeepPar`).

## Checking a playlist file without the player

- Windows PowerShell 5.1, a copy of `NextPlayer\bin\Debug\*.dll` in the scratchpad, `LoadFrom` (no AssemblyResolve
  handler: it overflowed the stack), `New XmlSerializer(PlayerActions.PlayerActionCollection,
  "http://nextplayer.nikitins.dk")`. Setters need `Common.IVolumeConfiguration` registered (Add-Type a C# class,
  `InterfaceMapper.SetInstance` by reflection with `.psobject.BaseObject`); a cross-fade item needs
  `IEffectDurationConfiguration`; an environment's `AudioPhysicalChannel` constructor needs more: strip
  `<EnvironmentList>` to check the items. Script: scratchpad `vibeke-deser.ps1` (2026-12-26).
- The same set-up computes panning gains with the real `PanningCoefficientGenerator` (`AudioPlaybackInfo` +
  `SourcePanningInfo(Of Single)` with `SourceToMono = {1}`, speaker positions -0.5 / 0.5; `ChannelModifier.Volume` is
  indexed: `get_Volume(0)`).
- The environment is chosen by name and machine fingerprint; a missing current name switches to the playlist's first
  environment (`AppConfiguration.SetEnvironments`, saved into the copy's shared user.config). Without `MachineId` and
  `MachineName` in the file the constructor's values bind the environment to the loading machine. This machine is
  `MC-ASPIRE`; HEAD's example names its two outputs `Default device` there.
- A `FileTimestamp` that differs from the file re-reads the duration and marks the playlist changed (one automatic
  save of the copy).

## Traps of this machine (2026-12-23)

- Builds before the fix of `wasapi-crash.md` die about a second after any playback start with the example playlist
  (MMDevAPI); for such a build remove its WASAPI environment from the copy (`run-smoke.ps1 -DropWasapiEnvironment`).
- For trigger experiments also disable "Show PowerPoint slide" and the two text actions in the copy: they start
  PowerPoint and text windows on the user's screen after "Undiscovered creature".
- Windows 10.0.26300 (Insider), the player runs as a 64-bit process (Any CPU build), computer volume 0.
