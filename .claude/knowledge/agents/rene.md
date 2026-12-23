# Rene: what is known about this repository

Written for Rene from his reviews of the trigger code and the playback threading (2026-12-23); Rene has no Write
tool.

## Playback and triggers

- The notification list is only reached through the library, so it is protected. The library gets a copy of the
  list (snapshot taken on the UI thread), but reads the items' structure (`ReferenceAction`, `NextAction`,
  `Parallels`, the delay properties, `IsEnabled`) live on pool threads; `Parallels` is enumerated while
  `ArrangeStructure` clears and refills it.
- `IsPlaying` is set on the UI thread at a start (`AudioManager.ProcessActions` posts `PrepareStart` / `Start`) and
  on the player thread at an end; `IsActive` two posts later; `PlayPosition` on the player thread. Inside `Play`
  they are still the old values.
- `Play` clears `IsManuallyPaused`, also for a triggered start. `ActiveMainAction` stays at the first main item
  started; `ActiveParallels` changes only in `SetActiveActions`. A cross-fade start returns the previous track in
  `Stopping`.
- A seek comes only from the mouse on `PlayPositionControl` (one-way binding), and only while `IsPlaying`.
- A clock anchor (`PlaybackStatus.ActiveTimeAnchor`, `WallTimeAnchor`) is a `TriggerReference` without an action:
  every `Trigger.Action` access needs a Nothing check.
- The playlist clock follows the active main producer: `StartTime + (PlayPosition - StartPosition)`.
- `mPlayingList` holds producers and automations only; main-line non-audio actions are never in it.

## Threads

- There is no playback thread: `AudioManager.StartOperation` queues every operation to the thread pool, one work
  item each. The library (`AudioPlaybackLibrary`, a `ContextBoundObject` with `<Synchronization>`) serializes the
  calls but does not order them; only the playlist snapshots are kept in order (`mSnapshotLock`).
- The timer (`Timers.Timer.Elapsed`) queues a tick every interval, also while the previous one still runs: ticks
  are not coalesced. A tick runs `UpdatePlayPosition` of every playing action, so automations apply their effect
  on the pool thread.
- The UI thread enters the library context through `IAudioManager.IsPlaying` / `IsActive` / `IsManuallyPaused`
  (every `CanExecute`), `CreateState` in the `ProcessActions` lambda and the second half of `Restart`.
- Each playing file has its own `NAudioPlayer` thread with a dispatcher. `MediaOpened` / `MediaEnded`, and so
  `HasDuration`, `Duration`, `IsPlaying`, `PlayPosition`, `EndReached` and their list events, come from it.
  `IAudioPlayer.Execute` is a blocking `Invoke` that swallows exceptions; every tick uses it. With `UseNAudio` off
  the player is `MediaPlayerWrapper`, whose `Execute` invokes into the UI thread.
- `DurationLibrary` sets `HasDuration` and `Duration` after a load from its own player thread.
- `NextPlayer/app.config` sets `legacyUnhandledExceptionPolicy`: an exception on a pool thread (a tick, a queued
  operation) is swallowed; the log gets "UnhandledAppDomainException", the message list nothing.
  `DispatcherUnhandledException` is not marked handled, and the handlers in `Application.xaml.vb` call
  `Debugger.Break()` without checking for a debugger.

## Playlist change events

- `PlayerActionCollection` handles `mItems.ListChanged` twice, so every list change is raised twice. The handlers
  run on whatever thread changed the item.
- A property change arrives as `Replace` with `OldItems = [item]`; a Remove carries `[Nothing]`; a move in the
  window is `RemoveAt` + `Insert`.
- `BindingList(Of PlayerAction)` knows base-class properties only: a change of a `PlayerActionFile` property
  arrives with `ChangedProperty = Nothing`, and an attribute on the derived property is not seen.
- The collection's own `Handles Me.CollectionChanged` (which runs `ArrangeStructure`) is attached first, so
  `ReferenceAction` is current when other subscribers run.
- `ArrangeStructure` skips disabled items without clearing their `ReferenceAction` / `NextAction`, and only sets
  `NextAction` forward: the last main item keeps a stale one.
- `PlaylistStructureLibrary.GetGlobalParallels` toggles `HasParallelIndex` of every manual global parallel False
  and True on each call, so each call raises property and list events on the calling (pool) thread.

## Verifying without the player

- A scratch C# console harness, compiled with the Roslyn `csc` of Visual Studio (`-platform:x86`) against copies of
  the DLLs of `PlayerTests\bin\Debug`, with `PlayerTests.dll.config` copied as `<harness>.exe.config` (it needs
  `legacyUnhandledExceptionPolicy` as the application has it), drives the real code without sound. Examples in
  `C:\Temp\next-player\triggers-survive-edits\`: `round1\Verify.cs`; `round2\Verify2.cs` (the library,
  `PlayerActionCollection` and `PlayerActionFile` on one thread); `round2\Verify2Mgr.cs` (the real `AudioManager`
  with a pumped `SynchronizationContext` as the UI thread, producers that follow a stopwatch, and
  `AppDomain.FirstChanceException` to see what pool threads swallow).
- The items of a `.tpl` deserialize with a plain `XmlSerializer(GetType(PlayerActionCollection), namespace)` once
  `IVolumeConfiguration` and `IEffectDurationConfiguration` are registered; `<EnvironmentList>` needs the
  application's set-up.
- Never construct and start a `PlayerActionPowerPoint` in a harness: `Start` opens PowerPoint.
- `PlayerTests/Audio tests/AudioLibraryTest.vb` and `AudioManagerTest.vb` are `<None Include>` in
  `PlayerTests.vbproj`: not compiled, and they do not match the current API.
- Other tasks may edit the tree during a review: compare `git status` with the one given at the start, and name a
  place by its member; line numbers move.
