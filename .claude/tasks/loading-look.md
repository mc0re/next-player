Status: 2026-12-30 - built (PlayerWindow), the busy frame seen in a live start-up load; files on an unreachable share
no longer stop a load (2193 tests pass, live load 9.3 s with two such files). Next: the user looks at it; the open
questions below.

# Playlist loading look

## Goal

From the press of Load (or a recent playlist, or the start of the player) until the new rows are shown, the window
shows that it is busy: the playlist, editing and settings commands are drawn disabled and the wait cursor is shown.
User: "It's more about the looks."

## Known

- The load runs on the UI thread and blocks it (`PlayerWindow.LoadPlaylist`: XML, `AfterLoad` with the environment and
  a `File.GetLastWriteTime` per file action, the `ActionList` setter, `ResetPlayer`). Nothing is painted meanwhile;
  after about 5 s Windows marks the window "Not responding". The new rows appear at the next layout pass, which asks
  `File.GetLastWriteTime` again per visible row (waveform converter).
- `CommandManager.InvalidateRequerySuggested` requeries at Background priority. A disabled look is painted before the
  load only if the load waits for the requery and the render pass it causes: `Await Dispatcher.Yield(Background)`
  after the requery was queued (Render outranks Background).
- The duration of a load can be read from the log: "Loading playlist '...'" (Information, after the look is painted),
  "Loaded playlist '...', N items." and "Playlist loading ended, the commands are enabled again." (Debug, once the rows
  are drawn).

## As built

- `PlayerWindow.IsPlaylistLoading` (read-only DP) is True while `mLoadingCount` > 0. `BeginPlaylistLoading` counts up
  and requeries; `EndPlaylistLoading` counts down at Background priority (after the layout and the rendering of what
  the step left) and, at 0, clears the state and the wait cursor. Every step ends in a `Finally`.
- `IsPlaylistLocked` = `IsShowRunning OrElse IsPlaylistLoading`: the Load button's `IsEnabled`, the `CanExecute` of
  Load, New, the recent list; the handlers of Load, New and a recent playlist return on it.
- `LoadPlaylistAsync` = begin, wait cursor, "Loading" message, yield, `LoadPlaylist`, end. Callers: the Load command
  (state from the press: the save question and the file dialog are inside it), a recent playlist (state from the
  click: the file check, the question, the load), the start-up (state and wait cursor set in `Loaded`, so the first
  frame is already busy; ended after the voice recognition started). "New" is instant and has no look.
- `Not IsPlaylistLoading` in the `CanExecute` of Save, Print, Export, Settings (new `NotLoadingCommandCanExecute`),
  the add commands, delete / up / down (`ListModificationCommandCanExecute`) and replace; the add bar's flyout button
  binds `IsEnabled` to it. Voice commands follow (`SpeechRecognitionControl` checks `CanExecute`). The transport
  commands are unchanged.
- Seen live (start-up load of a copy with one file on an unreachable share, `C:\Temp\next-player\loading-look\round1\
  slow\shot05.png`, the frame presented while the UI thread was blocked): New, Load, Save, Print, Export and Settings
  dimmed, About bright, "--- Loading <file>" in the message list. The round buttons of the add bar and the transport
  show hardly any disabled look in the default skin (also without this change: up / down / delete without a
  selection). The wait cursor cannot be captured.
- Closed by the state: a recent load finishing inside the open-file dialog of a second load, and a Load pressed before
  the start-up load ran (both found by reading, 2026-12-30).

## Files on an unreachable place (user: "loads, with that file treated as missing")

- Cause: `File.GetLastWriteTime` on an unreachable share throws `IOException` "The network path was not found" after
  about 45 s (.NET Framework; a missing local file gives 1601 instead); `FileUtility.RelPathToAbsolute` did not catch
  it, so `LoadFromFile` failed ("Error loading playlist") after a frozen window. And a file on another share than the
  playlist was saved as a URI ("file://server/share/a.mp3", `AbsPathToRelative` via `Uri.MakeRelativeUri`), which
  `Path.GetFullPath` refuses ("The given path's format is not supported"): such a playlist failed to load even with
  the share present.
- `Common.FileTimestampCheck` (`Default`, replaceable by tests): `GetLastWriteTime(path)` gives Nothing when the place
  (root: `\\server\share` or a drive) did not answer within 5 s (network paths only: UNC or `DriveType.Network`, asked on
  a pool thread, waited with `SpinWait` so the UI thread pumps no COM / UI Automation calls) or failed with an
  `IOException` (not `PathTooLongException`; no permission and a path too long still throw). Such a root is remembered:
  later paths of it answer at once. `Forget()` at the start of every playlist load (`PlayerActionCollection.AfterLoad`),
  `Forget(path)` for a file just chosen (`PlayerActionFile.AfterLoad` without a root: add, drop, replace).
- `RelPathToAbsolute(..., ByRef isReachable)` uses it and reads an old "file://" URI as its UNC path;
  `AbsPathToRelative` keeps a file on another share as its UNC path (the `.tpl` schema is unchanged; such a value was
  unloadable before).
- `PlayerActionFile.AfterLoad` of an unreachable file: `IsLoadingFailed` (red row, warning triangle, as a missing file),
  "File not reachable: <name>" in the message list; saved timestamp, duration and format stay; no duration or format
  request. `PlaylistPresentationFile.AfterLoad` the same. `WaveformStorage.GetGeometry` draws nothing for it.
- Live (`C:\Temp\next-player\loading-look\round4`, copy of the example with two files on `\\192.0.2.1\share`, one saved
  as a URI): "Loading" to "Loaded" 9.3 s (the example alone about 4-5 s, plus one 5 s wait for the share), 24 rows,
  both rows failed with the message, the others with their waveforms (`loaded.png`). With `Task.Wait` instead of
  `SpinWait` the same load took 27 s while UI Automation polled (served inside the wait).
- Open points: the 5 s bound is a guess (a NAS waking from sleep may take longer: its files are then shown missing
  until the next load or a replace); the row's waveform of a share that comes back during the session stays empty
  until the next load (playback finds the file: `CheckCanStart` asks again); `PowerPointReference` still reads slide
  file times directly (only with PowerPoint open).

## Decisions

- Option A (load stays on the UI thread, the look is painted first); reading off the UI thread was rejected: the
  duration and format requests take the synchronization context of the caller, the collection's update switch is
  shared, and the UI would need real reentrancy guards.
- Defaults while the user has not answered: only the tool bar buttons and the add bar are disabled (not the pane);
  "New" has no look; an open settings window is left alone.

## Open questions (user)

1. Grey the whole left pane (the old list too) instead of the buttons only?
2. A "Loading..." text in the playlist area besides the message-list line and the wait cursor?
3. Should a load close or refresh an open settings window?
