# Keep the computer awake during playback

Status: NEW 2026-12-23 (user request), not started.


## Goal

The computer must not go to sleep, switch the display off or lock the screen while the player is playing. The
request is released when playback stops or is paused, so an idle player lets the computer sleep as usual.


## What is known

- Nothing in the solution asks Windows to stay awake today (no `SetThreadExecutionState`, no power request).
- The playback state reaches the UI through `IAudioManager` (`PlayerActions/Audio manager/IAudioManager.vb`):
  `IsActive` (sound is played or expected, also while paused), `IsPlaying`, `IsManuallyPaused`, and the events
  `PlaybackStarted`, `PlaybackEnded` and `StateChanged`, all raised on the creator's (UI) thread.
  `PlayerWindow` handles them in its `Playback handlers` region (`NextPlayer/Windows/PlayerWindow.xaml.vb`).
- The Win32 call is `SetThreadExecutionState` with `ES_CONTINUOUS Or ES_SYSTEM_REQUIRED Or ES_DISPLAY_REQUIRED`
  to hold and `ES_CONTINUOUS` alone to release. The state belongs to the calling thread: hold and release from the
  same thread (the UI thread), and it ends with the process, so a crash cannot leave the computer awake.


## Proposed shape

A small class in `Common` behind an interface (so `PlayerTests` can replace the Win32 call), told "playing" or
"not playing"; `PlayerWindow` calls it from the playback handlers and releases on closing. The decision
"playing or not" is a function of the `IAudioManager` state and is what the unit tests cover.


## Open

- Which states count as playing: a delay between two actions and a running parallel line should hold the request;
  a manual pause and a stopped list should release it. Confirm against `PlaybackStatus`
  (`AudioPlayerLibrary/Audio library/PlaybackStatus.vb`).
- Whether `StateChanged` is raised on a manual pause and on resume, or another hook is needed.
- A text window shown on a second screen without sound: should it keep the display on as well?
- A setting to switch the behaviour off, or always on (proposed: always on, no setting).
