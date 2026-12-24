# Keep the computer awake during playback

Status: BUILT 2026-12-24 (Claus): request, decision and wiring in place; 662 tests pass, smoke S1, S7, S8 pass
with the log lines in the expected order.
Next: the user confirms the assumed decisions below (each is a one-place change); the manual gets one sentence
(Donald).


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
  isPlaying, isStarting, hasPendingTriggers, isManuallyPaused)`: active, not paused, and something plays, is being
  started or waits for its trigger. One log line (Serilog, information) when the request is taken or released, a warning when Windows
  refuses; nothing in the message list.
- The missing hook was "an action waits for its trigger": `NotificationCollection.HasPendingTriggers` (a trigger
  set and not fired), `AudioPlaybackLibrary.HasPendingTriggers`, stored by `AudioManager` with the other status
  flags (`IAudioManager.HasPendingTriggers`). The library's tick compares it too (`GetStatusFlags`), so a tick
  reports a change of it (a seek does not report the state by itself).
- The second hook is `IAudioManager.IsStarting`: `IsPlaying` flips only on the first tick after the UI thread
  started an item, so a triggered start after a silence (A ended, B waits 1 s after A's end) would leave one tick
  with nothing playing and nothing pending, and the request would drop and be taken again. `AudioManager` counts an
  operation that starts or resumes a sound or an effect (`mStartsInFlight`, up on the worker in `ProcessActions`,
  down on the UI thread once the starts are applied) and stores `StartingFlag` while it is above zero.
- `PlayerWindow` (constructed on the UI thread) holds a `PlaybackKeepAwake` with a `PowerRequest`, calls `Update`
  at the end of `StateChangedHandler` and `Dispose` in `OnWindowClosing`.
- `StateChanged` comes after every manager operation (play, pause, resume, stop, reset, a natural end, a list
  edit) and after a tick that changed the status flags. The request is taken in the `StateChanged` of the start
  itself (`IsStarting`) and released at once on a pause or reset.
- Limits: a start that never plays (the item does not become `IsPlaying`) keeps the request until the next
  `StateChanged`; a failing `Start` on the UI thread leaves the counter up (held until the window closes). Both
  keep the computer awake, never the reverse.
- States (`PlaybackKeepAwakeTest`): a playing file, a running parallel or effect (`IsPlaying`; an effect stops
  itself once its targets stop) and a delay before a triggered action (also passive mode waiting for a clock
  item) hold it. A manual pause, a reset, the end of the last sound with nothing pending and closing the window
  release it. A text or PowerPoint item alone never holds it (non-audio items are not in the library's playing
  list).


## Decisions (assumed, to be confirmed by the user)

- Held while the player plays or waits to play (a running file, a delay between two actions, a running parallel,
  an effect in progress); released on a manual pause, a stop or reset, when playback ends and when the window
  closes. Change: `PlaybackKeepAwake.IsAwakeNeeded`.
- Consequence to confirm: after the last sound has ended and the list waits for the operator's "Next" (a manual
  item), the request is released, so the display may turn off during a long silent scene. Holding it while the
  list is active (`isActive AndAlso Not isManuallyPaused`) is the one-line alternative.
- A text window without sound does not hold the request. Changing it needs the text items' state, which the
  library does not track (they are not in its playing list).
- No setting: always on.


## Open

- Confirmation of the decisions above by the user.
- The manual (`NextPlayer/Resources/LocalHelp.rtf`) does not mention the behaviour yet (Donald).
