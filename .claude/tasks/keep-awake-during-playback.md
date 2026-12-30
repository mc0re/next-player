Status: DONE 2026-12-25, the computer stays awake while the playlist clock runs; the manual describes it (5.1). The
request released while a trigger or parallel plays during a pause is in `Backlog.md`.

# Keep the computer awake during playback


## Goal

The computer must not go to sleep, switch the display off or lock the screen while the player is playing. The
request is released when playback stops or is paused, so an idle player lets the computer sleep as usual.


## What is known

- The playback state reaches the UI through `IAudioManager` (`PlayerActions/Audio manager/IAudioManager.vb`):
  `IsActive` (sound is played or expected, also while paused), `IsPlaying`, `IsManuallyPaused`, and the events
  `PlaybackStarted`, `PlaybackEnded` and `StateChanged`, all raised on the creator's (UI) thread.
  `PlayerWindow` handles them in its `Playback handlers` region (`NextPlayer/Windows/PlayerWindow.xaml.vb`).
- The Win32 call is `SetThreadExecutionState` with `ES_CONTINUOUS Or ES_SYSTEM_REQUIRED Or ES_DISPLAY_REQUIRED`
  to hold and `ES_CONTINUOUS` alone to release. The state belongs to the calling thread: hold and release from the
  same thread (the UI thread), and it ends with the process, so a crash cannot leave the computer awake.


## End state

- `Common/Interfaces/IPowerRequest.vb`: `IsHeld`, `Hold()`, `Release()`; held and released on one thread.
  `Common/NET Utility/PowerRequest.vb` is the Win32 implementation (`SetThreadExecutionState`, `ES_CONTINUOUS Or
  ES_SYSTEM_REQUIRED Or ES_DISPLAY_REQUIRED` to hold, `ES_CONTINUOUS` to release); idempotent, a refusal (return
  value 0) leaves `IsHeld` False. `PlayerTests/Utility/TestPowerRequest.vb` counts the calls.
- `PlayerActions/Audio manager/PlaybackKeepAwake.vb`: `Update(manager)` takes or releases the request from the
  manager's status, `Dispose()` releases it for good. The decision is the shared `IsAwakeNeeded(isActive,
  isManuallyPaused)`: the playlist clock runs. One log line (Serilog, information) when the request is taken or
  released, a warning when Windows refuses; nothing in the message list.
- When the clock runs (`AudioPlaybackLibrary.AdjustPlaybackTime`): it follows the playing main file, otherwise it
  moves on every tick while the list is active and not manually paused, otherwise it stands. A manual pause pauses
  the main file too, so the clock stands during a pause; `IsActive` is set by the first start (also "Start the
  playlist in waiting mode") and stays until a reset, also after the last sound while the list waits for "Next".
  So "the clock runs" is `IsActive AndAlso Not IsManuallyPaused`, the two flags the manager already reports; no
  other hook is needed (the earlier `HasPendingTriggers` and `IsStarting` flags are removed again).
- `PlayerWindow` (constructed on the UI thread) holds a `PlaybackKeepAwake` with a `PowerRequest`, calls `Update`
  at the end of `StateChangedHandler` and `Dispose` in `OnWindowClosing`.
- `StateChanged` comes after every manager operation (play, pause, resume, stop, reset, a natural end, a list
  edit) and after a tick that changed the status flags. Both flags change only by an operation, so the request is
  taken in the `StateChanged` of the first start and released at once on a pause or reset.
- A start by a trigger (time of day) or a parallel start during a pause keeps the pause, so the request stays
  released while that item plays, until "Resume" or a start on the main line by the operator (`Backlog.md`).
- States (`PlaybackKeepAwakeTest`): a playing file, a running parallel, a delay before a triggered action, the
  silence after the last sound while the list waits for "Next", waiting mode and a text or PowerPoint item alone
  hold it. A manual pause, a reset and closing the window release it.


## Decisions

- User, 2026-12-24: "the screen should be on while the playback clock (presentation clock) is running". Held
  from the first start to a reset, also while the list waits for "Next" after the last sound and in waiting mode;
  released on a manual pause, a reset and when the window closes. Change: `PlaybackKeepAwake.IsAwakeNeeded`.
- No setting: always on.


## Manual

- `NextPlayer/Resources/LocalHelp.rtf`, a paragraph of its own at the end of section 5.1 "Start and stop the
  playback" (after `[Z]`): "While the playlist clock (area 5) runs, from the first start until the playlist is
  reset ([R]), the computer does not go to sleep and the display stays on. A pause ([S]) lets them sleep as usual."
  The clock is called "playlist clock" everywhere: manual, tool tips, code and log.
