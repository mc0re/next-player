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

- One worker thread ("Playback operations", `OperationQueue`) runs every library call as an operation, in order.
  Ticks are coalesced (`mPendingTicks`); a tick runs `UpdatePlayPosition` of every playing action, so automations
  apply their effect on the worker. The UI thread never enters the library: `IsPlaying` / `IsActive` /
  `IsManuallyPaused` of `IAudioManager` are stored flags.
- Without a playing main file the playlist clock is `ticks * Interval` and runs 7 to 9 % slow at 100 ms (63 % at
  20 ms); `C:\Temp\NextPlayer*.log` shows it ("waiting mode" to the 5000 ms clock trigger takes about 5.4 s).
- The parallel command has no `CanExecute`, so it works during a pause (and its `Play` clears `IsManuallyPaused`).
- A pause zeroes a running effect's position and `Start` re-bases `TimelineStart`: a resume replays every main-line
  effect still in `mPlayingList`, finished ones included.
- `PlayMain` applies `interruptType` to non-producers; Enter, double click and "execute N" pass `MainStopPrev` for
  any executable row.
- Catch-up: seek-passed triggers come from `GetPassedTriggers` with a one-tick clamp; chain dependants come from
  `GetTriggerInfo` without the clamp. A jump of the clock seen inside a tick counts as a tick: only
  `RecalculateNotifications` marks a seek.
- After-end triggers fire by the clock reaching the predicted end, not by the end event.
- `PlayerActionPanningAutomation` is not created anywhere in the UI.
- Each playing file has its own `NAudioPlayer` thread with a dispatcher. `MediaOpened` / `MediaEnded`, and so
  `HasDuration`, `Duration`, `IsPlaying`, `PlayPosition`, `EndReached` and their list events, come from it.
  `IAudioPlayer.Execute` is a blocking `Invoke` that swallows exceptions; every tick uses it. With `UseNAudio` off
  the player is `MediaPlayerWrapper`, whose `Execute` invokes into the UI thread.
- `DurationLibrary` sets `HasDuration` and `Duration` after a load from its own player thread.
- `NextPlayer/app.config` sets `legacyUnhandledExceptionPolicy`: an exception on a pool thread (a tick, a queued
  operation) is swallowed; the log gets "UnhandledAppDomainException", the message list nothing.
  `DispatcherUnhandledException` is not marked handled, and the handlers in `Application.xaml.vb` call
  `Debugger.Break()` without checking for a debugger.

## Audio output

- One `NAudioPlayer` (thread + dispatcher) per file start; one reader + `VolumeProvider` per link. The device
  players belong to the device hosts (`IOutputDeviceHosts`, one `OutputDeviceHost` with its own thread and mixer per
  device, for every output type): a file's links on one device form one input of that device's mixer.
  `mInfoList` is built at the first open and cleared only on dispose. The duration player
  (`PlayerWindow.xaml.vb:454`) and the voice player are long-lived and open the real outputs of logical channel 1.
- `PlayerActionFile` changes `PlaybackInfo` only inside `Execute`, so `CreateGenerator` runs on the player thread.
  Link and channel changes reach `VolumeProvider.UpdateCoefficients` on the UI thread; `Read` runs on NAudio's
  thread.
- `Dispatcher.Invoke(Action)` is Send priority and overtakes queued `BeginInvoke` items: `Dispose` can run before a
  queued `Stop`. An exception in a `BeginExecute` lambda kills the player thread silently; a blocking `Execute`
  queued while it dies never returns.
- `PropertyChangedHelper` events are strong: a `WithEvents` field on a settings object keeps the subscriber alive
  until the field is cleared. `AudioPlaybackInfo.CoefficientGenerator` is an auto-property and raises nothing.
- Every property change of the audio storage runs
  `PlaylistEnvironmentConfiguration.AudioOutputPropertyChangedHandler` (`AfterLoad` + `SetRoom`).
- Units: link and channel `Delay` and `ChannelModifier.Delay` are milliseconds; `DelayedBuffer` counts interleaved
  source samples; `PositionCoefficientGenerator.CalculateDelays` returns seconds.
- UI limits: link delay 0..1000 ms, `DeviceChannel` 1..`Channels`, coordinates -1..1. Only Wave Out and ASIO set
  `Channels`; WASAPI and DirectSound stay at 2.
- NAudio's players call `Read` through `SampleToWaveProvider`: the `Single()` buffer is a byte array, `Length` is
  the byte count.
- NAudio 2.4.0: a second `Init` works on `WaveOutEvent` only when stopped and on `DirectSoundOut`; `WasapiOut` and
  `AsioOut` throw. All four post `PlaybackStopped` to the `SynchronizationContext` captured in the constructor.
- Verifying: the harness recipe below extends to audio (`TestUtilities.SetupTestIo()`,
  `TestAudioEnvironmentStorage("1;1")`, `TestInputStreamProvider`, `IVolumeConfiguration` = `TestConfig`; a custom
  `AudioOutputInterfaceBase` on `storage.Physical(i).AudioInterface` injects a player that throws or returns
  Nothing); example `C:\Temp\next-player\audio-part-review\round1\Verify.cs`. NAudio behaviour is read with
  `ildasm.exe` (NETFX 4.8 Tools, `-utf8 -nobar -out=`, `MSYS2_ARG_CONV_EXCL='*'` from Git Bash); a diff of two
  versions' IL of one method shows whether an upgrade changed it. `Init` without `Play` is a silent check of the
  open behaviour on the default device. Run anything that may block with a join timeout.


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
- `C:\Temp\next-player\playback-controls-review\round1\`: `Rene3.cs` (a C# copy of `TestPlaybackDriver` with
  producer and effect stand-ins and the real `PlayerActionEffect`), `Rene3Mgr.cs` (random transport stress against
  the production queue and timer), `Tpl.cs` (loads playlist items). A harness needs `[assembly: AssemblyProduct]`
  (else `PlaylistMetadata` throws) and references to `WindowsBase.dll` and `Facades/netstandard.dll` of the 4.8
  reference assemblies; the helpers in `PlayerTests.dll` are `Friend` and cannot be used from C#.
- The items of a `.tpl` deserialize with a plain `XmlSerializer(GetType(PlayerActionCollection), namespace)` once
  `IVolumeConfiguration` and `IEffectDurationConfiguration` are registered; `<EnvironmentList>` needs the
  application's set-up.
- Never construct and start a `PlayerActionPowerPoint` in a harness: `Start` opens PowerPoint.
- `PlayerTests/Audio tests/AudioLibraryTest.vb` and `AudioManagerTest.vb` are `<None Include>` in
  `PlayerTests.vbproj`: not compiled, and they do not match the current API.
- Other tasks may edit the tree during a review: compare `git status` with the one given at the start, and name a
  place by its member; line numbers move.
- After `AudioManager.ProcessActions` the worker runs the queued tick before or while the UI thread applies the
  batch: anything the library reads from an item in that tick is the state before the batch. `TestPlaybackDriver`
  and `AudioManagerQueueTest.RunInTurn` apply the UI callbacks first, so a rule pinned only there is pinned for one
  order only.
- `PlayerAction.Stop(True)` writes `IsPlaying`, then `IsPaused`, with the change notification between them.
  `PlayerActionAutomation.Start` order of `ApplyEffect` and `MyBase.Start()` decides whether a resumed effect is in
  the chain of its file at the first report.
- A main start with "Stop all" reaches `StopAllSounds`, which also stops text and slide actions; "Play again"
  restarts with `MainStopPrev`. The "Now" panel binds `ActiveMainProducer`.
- Review harness as a test class: a detached worktree under `C:\Temp` (`git worktree add <path> <commit>`), copy
  `packages`, `MSBuild NextPlayer.sln -t:restore -p:RestorePackagesConfig=true`, then build the solution (building
  `PlayerTests.vbproj` alone makes `NextPlayer` x86 and vstest x64 cannot load it); run vstest with its own
  `/ResultsDirectory`. Remove the worktree with `git worktree remove --force <path>` afterwards.
- To fix an interleave, run `TestOperationQueue` before `TestSynchronizationContext`, or act from a
  `PropertyChanged` handler. To measure a race, use the real `OperationQueue` with a context on a `ConcurrentQueue`
  pumped by the test thread.
- Since the snapshot work the library reads item values through `ValuesOf` (a `PlaylistSnapshot` taken on the UI
  thread); live reads left on the worker: `IsPlaying`, `IsActive`, `PlayPosition`, `UpdatePlayPosition` (effects read
  `TargetList`, files read `Effects`) and `CheckCanStart`.
- In the manager the immediate tick is always queued before `ActionsStarted`: the real orders are tick, apply,
  report and apply, tick, report. The default order of `TestPlaybackDriver` (apply, report, tick) cannot happen;
  `IsTickFirst` and `RunInTurn` cover the two real ones.
- `AudioManager.ApplyPlaylistSnapshot` skips any snapshot that is not the newest, also one a start flushed.
- A get-only interface-typed collection property is not written by `XmlSerializer`; a read/write one makes the
  serializer throw unless it carries `XmlIgnore`.
- A dispatcher exception from the main window constructor reaches `DispatcherUnhandledException`; marked handled,
  the application runs on without a window. A layout exception marked handled repeats about 24 000 times a second;
  input still runs.
- The example playlist deserializes in a test once `<EnvironmentList>` is cut out of the text.
- Harness: move the `packages` copy between worktrees instead of copying it, and delete it at the end (568 MB).
- Harness example: `C:\Temp\next-player\audio-config-review\round1\` (`build.sh`, four `.cs`); copies of `NextPlayer\bin\Debug` serve when the libraries there are newer than their last source commit (no worktree build).
- Environment model objects in a harness need `IVolumeConfiguration` and `ISpeechSynthesizer` stubs, `SetType(Of IAudioOutputInterface, WaveOutAudioInterface)`, `SetType(Of ITextOutputInterface, RenderTextInterface)`, and `RenderTextInterface` as an extra type of the `XmlSerializer`. A silent device is a subclass of `AudioOutputInterfaceBase` returning a fake `IWavePlayer`.
- `AppConfiguration.Instance` in a console harness: register the `ISpeechSynthesizer` stub first; set `System.Windows.Application._resourceAssembly` by reflection to the NextPlayer assembly, touch `PackUriHelper.UriSchemePack`, create an `Application`; copy `NextPlayer.exe.config` as `<harness>.exe.config`; with `[assembly: AssemblyCompany("X")]` its `user.config` goes to `%LOCALAPPDATA%\X\` (delete afterwards). `PlayerActionCollection.CreateEmpty()` works after `SetUpAudioLib`, `SetUpTextLib` and the four `SetInstance` calls.
- WPF selector behaviour can be checked without a window: a `ComboBox` with `ItemsSource`, `SetBinding`, and a pumped dispatcher frame.
- Audio configuration facts (findings in `.claude/tasks/audio-configuration-review.md`): every storage change runs `AfterLoad`; link cells cache `Link`; `SetEnvironments` clears and re-clones at every load; `PropertyChangedHelper.Clone` is shallow; the settings window is non-modal and several can be open; dispatcher exceptions are handled and reported, not fatal; `DirectSoundOut` opens its device only in `Play`; `DeleteEnvironmentCommand` is dead code.
- Multi-channel panning facts (findings in `.claude/tasks/multichannel-panning-review.md`): the link model is always ConstantPower, normalised to sum of squares 1 for any number of ticks (`NormalizeCoefficients`); Fixed mode ignores the file's balance and the output's place (factor 1 on every output), other 2D modes apply the speaker factor; only outputs that play the file (link and output enabled, a tick) set the X range; link coefficients depend on the number and order of ticks only; 3D share is 1/sqrt(channels ticked on the link) and the link balance is unused; a clicked link has all ticks and the balance of its output's place (`GetOutputPlace`), never recomputed later; a file ignores a panning effect that is not in its `Effects`; `MeasureLevel` runs after `TrimSample`; `VolumeProvider.Read` clears beyond `count`; `PanningEffectTest` uses a target double, the real file chain is in `PanningEffectFileTest`.
- Harness: VB parameterised properties are `get_Volume(i)` from C#; a silent environment needs a `FakeInterface` in `AudioPhysicalChannel.AudioInterfaceTypeList` plus `SetType`, then `Physical.CreateNewChannel`, `Links.CreateNewLink` (the index and count arguments are gone), `AfterLoad`, `SetRoom` for 3D; a real `PlayerActionFile` with effects runs with four stubs (`IVolumeConfiguration`, `IEffectDurationConfiguration`, `ITimeService`, `IMessageLog`) and a missing file path. Example: `C:\Temp\next-player\multichannel-panning-review\round1\`.
- Voice facts (2027-01-01): the player has no capture path; the recogniser's `SetInputToDefaultAudioDevice` (`SpeechRecognitionControl.vb`) is the only microphone use and only its text is read. Feedback goes `MessageLogControl.AddVoiceMessage` -> `SpeechSynthesizerControl.Speak` -> `NAudioPlayer.PlayAndForget(stream, VoiceControlFeedbackChannel)`; channel 0 (unset, the default) means logical channel 1 (`NAudioPlayer.PlayUnsafe`); an unlinked channel is silent with a log warning only; `ISpeechSynthesizer.Setup` drops the voice `NAudioPlayer` without `Dispose`. "Listen to this device" is the value `{24dbb0fc-9311-4b3d-9cf0-18ff155639d4},1` under `HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\MMDevices\Audio\Capture\<id>\Properties` (`reg query` from Git Bash with `MSYS2_ARG_CONV_EXCL='*'`). User settings: `%LOCALAPPDATA%\MC\NextPlayer.exe_Url_*\<version>\user.config`.
- Cues (2027-01-02): a main-line text or slide is in `mRunningCues` / `mPausedCues`, a parallel one in `mPlayingList`; the manager reports an end once per start number (`AudioManager.WatchCue`). Texts end on the UI thread (`DispatcherTimer`; `TextLogicalChannel.SetClient` stops the previous text). A slide action ends only when another takes the presenter; its refresh timer is a `System.Timers.Timer` on a pool thread. A scroll-ended text sets `IsPaused` itself (`[Stop](True)`); with auto-hide its timer runs on while `IsPlaying` is False. `StopPaused` -> `ResumeCues` puts a paused cue into `Resuming` even when the same call starts it.
- Posts from the UI thread reach the worker in UI order, so an end report always precedes a later command; the only races are decisions the worker made before the UI-side event (pause, tick trigger).
- `AudioManagerQueueTest` and `PlaybackKeepAwakeTest` are the only tests with a real `AudioManager`; `TestPlaybackDriver` and `PlaybackSnapshotThreadTest.OnWorker` re-implement the batch (they can drift from `ApplyActions`).
- `NextPlayer.exe` is AnyCPU and runs 64-bit here (the solution maps `Debug|x86` to `Debug|Any CPU`).
- Load path: the playlist list is not virtualized (`PlaylistControl.xaml`, `CanContentScroll="False"`); every file row asks `WaveformStorage.GetGeometry` on the UI thread; every finished waveform re-asks all rows through `UpdatedCount`; `ProcessorCount - 1` waveform workers read each file whole into `FileCache` and hold every sample (about 170 MB per file in flight); `FileTimestampCheck` costs a pool hop per call for a network path and remembers only a time-out of 5 s. The message list posts: a "Message list:" log line marks when the dispatcher next ran Normal items; `EndPlaylistLoading` logs at the first idle moment. The user's `E:` and `P:` are shares of a NAS.
- Harnesses: `.claude/skills/review-harness/StressMgr.cs` compiles against a copy of `PlayerTests\bin\Debug` and runs cues, stress, missing and fades in about 4 minutes. A waveform load harness needs a real `Dispatcher`, `WaveformStorage`, `FileCache`, an `IMessageLog` stub, a reference to `NextPlayer.exe`, compiled AnyCPU. Pass Windows paths (`C:/...`) to `csc` from Git Bash. Check the machine's commit charge before a memory-heavy run. The tree can move during a review: re-check `git log` and `git status` before quoting a state.
