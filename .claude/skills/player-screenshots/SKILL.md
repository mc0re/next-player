---
name: player-screenshots
description: Take screenshots of the running NexT Player that are right even on a locked desktop, with pop-ups, flyouts and tool tips laid into the picture, crop them, switch skins between shots, and shoot the tabs of the Settings dialog from a copy player without taking the focus - for a UI review, a before/after comparison or a picture of the manual. Use when `player.ps1 shot` gives a black, white or stale picture, when a shot must show a pop-up or flyout, or when the Settings tabs must be shown.
---

# Screenshots of the player

`player.ps1 shot` prints the main window with `PrintWindow`. That fails in three ways: on a locked desktop
(`LogonUI` runs; the user locks and unlocks during a session) WPF presents no new frame, so the shot is black, white
or old; during playback the frame can be stale; and pop-ups (flyouts of the add bar, `PopupNoteButton`, tool tips,
menus) are windows of their own and are missing. `shot-lib.ps1` in this folder covers all three.

1. Build (`.claude/scripts/player.ps1 build`) and check that no player runs (`player.ps1 status`).
2. Write a run script in the session scratchpad and run it with Windows PowerShell 5.1:
   `powershell.exe -NoProfile -STA -File <script>`. Start it with
   `. 'C:\Dev\next-player\.claude\skills\player-screenshots\shot-lib.ps1' -Out C:\Temp\next-player\<task>\round<N> -Owner <name>`
   (it loads `.claude\tests\ui\smoke-lib.ps1`: `Start-SmokePlayer`, `Stop-SmokePlayer`, `Find-Ui`, `Invoke-Ui`,
   `Get-PlaylistRowElements`, `Get-MessageList`, `Get-LogErrors`, `Get-CrashEvents`, ...).
3. Start the player on a copy of the example, so that automatic saves do not change the repository:
   `Start-SmokePlayer (New-PlaylistCopy 'My run')` (copy under `<Out>\work\Playlists`, a junction to the sound files
   beside it; `-Copy` player with its own settings). Stop it in a `finally` with `Stop-SmokePlayer`.
4. Shots:
   - `Save-FreshShot <file.png>`: nudges the window height by 1 px and back, then shoots. Right on a locked desktop
     and during playback. It closes open pop-ups.
   - `Save-ShotWithPopups <file.png>`: no nudge; prints the main window and every other visible window of the
     process at its place (returns their number). Open the pop-up first through UI Automation (a flyout: `Invoke`
     its button, for example `Find-Ui -Tip 'Add playlist item'`; the warning mark:
     `Find-Ui -Id 'UnaffectedTargetsMark'`). Worked on a locked desktop.
   - `Save-Crop <shot> <crop.png> x y w h`: a part in pixels of the shot (the Read tool scales down pictures wider
     or higher than about 2000 px; crop to look at details).
   - `Load-Skin 'Black and white'` / `'Rainbow'` / `'default'`: through the settings dialog, the file dialog filled by
     `WM_SETTEXT`. The copy keeps the skin in its own settings: end on `'default'`.
   - Each shot taken while locked adds a line to `<Out>\run.txt`; look at every picture anyway.
5. Drive the player only through UI Automation (select rows with `SelectionItemPattern`, expanders with
   `ExpandCollapsePattern`, toggles with `TogglePattern`, buttons by exact tool tip; `TogglePattern.Toggle` on a
   `ToggleButton` only flips `IsChecked` and runs no `Command`, so a toggle whose action is its command does nothing
   but change its look); never press a transport button
   unless the scenario plays sound on purpose. After the run read `Get-LogErrors` and the message list.

## Tabs of the Settings dialog

`settings-tabs.ps1` in this folder (PowerShell 7; uses `smoke-lib.ps1` only, not `shot-lib.ps1`):

```powershell
pwsh -NoProfile -File .claude\skills\player-screenshots\settings-tabs.ps1 -Out C:\Temp\next-player\<task>\round<N> `
  -Owner <name> [-Tabs 'Playlist settings','Voice control','Audio output']
```

It copies `Examples\` into `<Out>` with the example playlist as committed in HEAD, starts a `-Copy` player, opens the
dialog by Invoke, selects each tab by `SelectionItemPattern` and saves `<Out>\<Tab-name>.png` through
`player.ps1 shot -Window Settings`, then closes the dialog and stops the player. No focus, no key, no transport
button: it may run while the user types. A fresh copy has default settings (the Audio output tab at the default
width shows links, not devices); switch a view first through UI Automation if the shot needs it. On a locked desktop
look at every picture: the dialog gets no `Save-FreshShot` nudge.

## A shot during a playlist load

The load is synchronous on the UI thread. `PrintWindow` (`player.ps1 shot`, `Save-Shot`) blocks until the UI thread
pumps again and then returns the frame presented last, i.e. the busy look painted before the blocking step (commands
disabled, wait cursor). So a shot started during a load shows the loading look, taken when the load is over; the
time of the picture is not the time of the call. For a slow load to look at: a copy of the example with a file action
on an unreachable share (`\\192.0.2.1\share\x.mp3`, inserted after `<Items>`): since `Common.FileTimestampCheck` each
place waits at most 5 s before the file counts as missing.

## Pictures for the manual (Donald's use)

- Take the editor shots with the player at the window size of the old pictures and crop with `Save-Crop`; collapse
  the editor's "Common" expander (`ExpandCollapsePattern` of the Group named "Common") for taller effect graphs.
- Effects that need keys to be added are written into the playlist copy as XML before the start (see
  `.claude/knowledge/agents/donald.md`, "Runs for screenshots").
- Embedding into `NextPlayer/Resources/LocalHelp.rtf` and checking it afterwards: the `rtf-check` skill and
  Donald's knowledge file ("Pictures of the manual").

## What it cannot show

- Mouse hover, pressed looks, drags, the cursor and tool tips that open on hover: no real mouse input reaches the
  player on a locked desktop, posted mouse messages are ignored by WPF. Use `hit-area-check` for hit areas.
- Animations and anything between two frames; the sound itself.
- The window widened beyond the screen or to 1400 px on a locked desktop gave stale or blank shots once: trust shots
  at the normal size, or take wide ones on an unlocked desktop.
- `PrintWindow` blocks while the player's UI thread is busy (loading a playlist): wait for the "Loaded playlist"
  log line (`Start-SmokePlayer` does).
