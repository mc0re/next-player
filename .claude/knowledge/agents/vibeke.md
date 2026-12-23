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
  20 items.`, then the tool bar is on screen; right after the title the buttons may still report off screen).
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
- Transport tips: `Start next action "<name>"`, `Stop/pause the playback`, `Resume playback (main line only)`,
  `Reset the list`, `Start the playlist in passive mode`, `Restart the last action`. Tool bar: `Open settings dialog`,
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
- Settings dialog (`Settings`, top level): tabs `Playlist settings` (check box `Use NAudio (Media Player if
  unchecked)`, environment combo `Dropdown`), `Audio output` (combos per physical channel: interface, device with
  tip `Default windows device`; buttons `Test channel`, `Setup channel`, `Define channel locations`). Print:
  window `Print playlist`, report viewer tool bar (WinForms) with `Print`, `Current Page`. Export: `Export playlist`.
  About: `About NexT Player`, document `AboutText`.
- The editor follows the producer while "Follow: Producer" is checked, and "Reset the list" checks it again;
  uncheck after the reset, then select another row and back to get the selected action into the editor.
- Delay field of an action in the editor: an Edit without tip (cross-fade items: tip `Cross fade duration`); it
  commits on losing the focus (send Tab).

## Locked desktop (check first: foreground process `LockApp`)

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

- Command buttons show `CanExecute` from the last re-query; after a "Next" through UIA, "Stop/pause" stays disabled
  until some focus change or input (see `Backlog.md`). Read `IsEnabled` after a focus change when it matters.
- Selecting a row unchecks the "Follow" switches; to show the active file with another row selected, select the
  row first, then check "Active". "Reset the list" checks "Producer" again.
- "Play from here" lane: automation id `PlayFromMarkLane` (Slider, RangeValue in ms; Max = duration). The peer
  refuses values outside the played part ("out of range"); a mark outside it arises by moving "Start at" / "Stop by"
  afterwards (the fields have no tool tip: find them by their value).
- The message list drops a line equal to the previous one; read the log (`starts from its mark`) to count starts.
- Local parallels are numbered 1.. right after loading and 2.. after a reset or a start; key 2 starts "Chime" only
  while its section is active.
- The settings dialog's tab "Appearance" has "Set default skin" and "Load skin from file" (the `.tps` files are in
  `NextPlayer\Resources\Skins\`).

## Traps of this machine (2026-12-23)

- The example playlist crashes the player about a second after any playback start (MMDevAPI, see `wasapi-crash.md`);
  remove the environment with a `WasapiAudioInterface` from the copy to play (`run-smoke.ps1 -DropWasapiEnvironment`).
- For trigger experiments also disable "Show PowerPoint slide" and the two text actions in the copy: they start
  PowerPoint and text windows on the user's screen after "Undiscovered creature".
- Windows 10.0.26300 (Insider), the player runs as a 64-bit process (Any CPU build), computer volume 0.
