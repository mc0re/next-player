# Backlog: errors and flaws found along the way

Status: OPEN LIST, started 2026-12-23 (user request: collect everything found while working on other tasks).
Every agent adds what it finds and does not fix; an entry leaves the list when it is fixed or gets a task file.
One entry: what happens, where (`file:line`), how it was found (test, harness, reading), who found it.


## Playback and triggers

- A file that does not exist "plays" for ever: `IsPlaying` stays True, no end is reported, the playlist clock
  freezes (at minus the start position), so dependants and playlist-clock items never start.
  `PlayerActionFile.vb:697-702`, `AudioPlaybackLibrary.vb:603-605`. Harness V5, Rene. It also holds the keep-awake
  request until a pause or reset (`PlaybackKeepAwake` follows `IsPlaying`). Reading, Claus.
- Any start during a pause clears `IsManuallyPaused` (`AudioPlaybackLibrary.Play`, `:340`): a time-of-day trigger,
  and also a parallel key, which has no `CanExecute` (`PlayerWindow.xaml:62`). "Resume" is disabled while the main
  track stays paused and the playlist clock runs on; once the parallel has ended "Stop" is disabled too, so the track
  can only be restarted. The way back (parallel key, Stop, Resume while the parallel plays) reconciles against the
  stale last tick: a dependant whose trigger lies between the pause position and that tick never starts, without a
  message. Fix: keep the flag for parallel and triggered starts, and set `mLastPlayTick` to the clock in
  `ResumeMain` before reconciling. No test starts anything during a pause. Harness V4 and S1
  (`C:\Temp\next-player\playback-controls-review\round1`), Rene.
- A seek of a paused track moves the clock at once (`RecalculateNotifications`). Playlist-clock items no longer
  start during the pause (a tick while paused checks only the wall clock, since `start-offset-after-seek`), but a
  time-of-day item still does, and its `Play` clears `IsManuallyPaused` (the entry above). Not reachable today
  (`PlayPositionControl.xaml:140` seeks only while `IsPlaying`; the "play from here" mark is applied only at a
  start, never to a paused item). Harness V8, V8b, Rene.
- Starting an item again while one of its dependants still plays ("Play again", going back one track): the
  dependant is stopped and gets no new trigger, because `IsPlaying` is still True when the triggers are set.
  `NotificationCollection.vb:320`, `AudioPlaybackLibrary.vb:859`. Harness V10, V16c, Rene. The catch-up of a mark
  start has the same gap (`IsRunning`, `AudioPlaybackLibrary.vb:1195`, used at `:759` and `:1124`): "Play again" of
  a marked file whose dependant still plays from the previous pass stops the dependant (main line) or lets it play
  on at its old position (parallel) instead of starting it at the caught-up position; this is the usual rehearsal
  loop. Fix: treat the items in the call's own `Stopping` as not running. Harness S3, S3b, Rene.
- A main action that stays `IsPlaying` after its start (PowerPoint: only the next slide action or "stop this item"
  stops it; `Reset` stops only `mPlayingList`) is not triggered again, also after a reset: the last slide action
  does not fire in a second run. `PlayerActionPowerPoint.vb:166-167`, `AudioPlaybackLibrary.vb:223-237`. Harness
  V11 with a stand-in class, PowerPoint not run, Rene.
- An item that ends before its natural end (failed file, stop-effect) keeps the predicted end as anchor: "after
  end" dependants wait for the nominal duration. `AudioPlaybackLibrary.vb:423-427`. Harness V9, Rene.
- An automation with execution type Parallel that has finished stays in `mPlayingList` and `IsActive` (no end is
  reported for automations): not triggered again until a stop-all. `AudioPlaybackLibrary.vb:582`. Reading, Rene.
- `Play` accepts an item that is no longer in the list: B deleted, "Next" before the snapshot is applied, B starts
  and stops A, the snapshot then stops B: silence. Needs "Next" within milliseconds of the delete; guard: ignore a
  `Play` of an action neither in `mActionList` nor generated. Harness V12, Rene.
- `ActiveParallels` is set only by `SetActiveActions`, and `ActiveMainAction` stays at the first main item started:
  in normal flow only the global parallels are offered; after an edit the parallels of that first item come first,
  so parallel key 1 starts another item than the one numbered 1. `AudioPlaybackLibrary.vb:194-216`,
  `PlaybackStatus.vb:185-193`. Harness V17, Rene.
- Any structure edit clears `GeneratedEffects` of all producers (`PlaylistStructureLibrary.ClearStructureInfo`): a
  running fade may jump (harness S13, not heard); a pending fade-out stays pending (`AudioPlaybackLibrary.vb:724-726`)
  but `PlayerActionFile.EffectiveVolume` (`:428`) ignores a fade it does not list (harness V1). Rene.
- A cross-fade start returns the previous track in `Stopping` together with the fade-out for it, so the previous
  track may be cut instead of faded. Harness S13b, Rene; not heard. Confirmed with `TestPlaybackDriver` ("PA:20
  PB:30-B5", B cross-fades): at 15 s B, its fade-in and A's fade-out start, and A is stopped in the same tick
  (`AudioPlaybackLibrary.PlayMain`, `MainCrossFade` is in `StopMainKeepParTypes`). Claus.
- An effect paused with its track ("Stop", then "Resume") starts its curve again from the beginning: `Start` on
  resume sets `TimelineStart` to the target's current position (`PlayerActionAutomation.vb:252`), so a fade that was
  half done is applied from its first point once more. Reading, Claus. It also holds for effects that finished long
  ago: a tick during the pause zeroes the effect's position (`:199-202`), and `ResumeMain` resumes everything in
  `mPlayingList`, where a main-line effect stays until the next stop of the main line. Measured with the real
  `PlayerActionEffect`: a 2 s fade to 30 % done at 7 s; Stop and Resume at 60 s put the volume at 1.00, then 0.65,
  then 0.30. Fix: compute `TimelineStart` only after `PrepareStart` / `PrepareStartAt`. Harness S11, S12, Rene.
- A start from the list (Enter, double click, "execute N": all pass `MainStopPrev`, `PlayerWindow.xaml.vb:1283,
  1458, 1320`) of an effect row stops the main-line sound: `PlayMain` applies the stop rule of `interruptType` to
  non-producers too (`AudioPlaybackLibrary.vb:629-639`, against its own comment at `:610-613`). The effect then has
  no playing target, yet is reported started. Text and PowerPoint rows take the same branch (not run). Fix: apply
  `interruptType` only to producers. Harness S5, Rene.
- Without a playing main file the playlist clock runs 7 to 9 % slow: it counts `ticks * Interval`
  (`AudioManager.vb:457`), and a 100 ms `Timers.Timer` fires about every 109 ms (worse at smaller `PlaybackTick`:
  63 % at 20 ms). The player's log shows a 5000 ms clock trigger 5.4 s after "Start the playlist"; 15 minutes become
  about 16:15. Affects "after end + delay", playlist-clock items in waiting mode, delays after a parallel. Fix:
  advance by the time measured with a `Stopwatch`. Log and harness M9, Rene.
- A seek over a trigger loses the offset when a tick reads the new position before the seek's own operation runs:
  the jump then counts as one tick (`AudioPlaybackLibrary.vb:478`), and the dependant starts at 0 instead of at the
  overshoot. Rare (the window is one blocking `Execute` per tick), not measured. Fix: let the seek carry its target
  into the library. Harness S2b by ordering, Rene.
- Smaller, by harness or reading, Rene: a second start of an item that already plays adds a second entry to
  `mPlayingList` (`AudioPlaybackLibrary.vb:683`, `:643`), so after its end it counts as playing until the next
  pause or stop-all and gets no trigger (S6); a second Resume queued before the status is stored restarts playing
  items and so their effects (S10); a chain dependant of a marked file gets an offset below one tick (the clamp at
  `:781` covers only seek-passed triggers, S7); a late `NotifyEndReached` of a previous run stops the restarted run
  (`:507-511`); `PlayerActionPanningAutomation.ApplyEffect` (`:143-162`) sets the target's volume, not its balance,
  and compounds every tick (reachable only from a hand-edited `.tpl`); `NotificationCollection.RecalculateTriggers`
  has no production caller; `TimerTickSource_Stop_NoMoreTicks` relies on a 50 ms sleep.
- When the later of two overlapping main tracks ends first, `NextAction` goes back to that track
  (`PlaybackStatus.SetMainAction`). Harness S20, Rene.
- When the main producer changes after another main producer was seeked, the playlist clock
  (`StartTime + position - StartPosition`) can jump. Reading, Claus.
- The time-of-day anchor is the midnight of the last reset: a session left active overnight sets no time-of-day
  triggers. Reading, Rene.
- A delay typed in the action editor while its reference plays is applied only when the field loses the focus (not
  per keystroke, no trigger dropped while typing); until then the old trigger stays and fires: "Undiscovered
  creature" started at its old 7 s while "00:45" was being typed, and the 45 s were saved after it had started.
  Run 2026-12-23, Vibeke.
- On `master` a playlist-clock trigger throws a `NullReferenceException` on every tick
  (`NotificationCollection.CheckNotifications`, master `NotificationCollection.vb:157`, `notifInfo.Trigger.Action`
  of a "playlist clock" trigger): "Big Ben chime, 5 sec after start" never starts after "Start the playlist in
  passive mode". Fixed on `feature/triggers-survive-edits` (the trigger fires at 5000 ms there); the entry goes with
  that merge. Run (smoke S8 against master), Steve.
- The smoke start waits only 10 s for the tool bar after the "Loaded playlist" log line: on a slow first start of a
  fresh copy (S1 took 78.7 s, S2 42.5 s in that run) S1 failed with "Timed out after 10 s waiting for the tool
  bar", alone and in the next whole run it passed in 28 s. `.claude/tests/ui/smoke-lib.ps1:392`. Run
  (`wasapi-crash\round4\full`), Claus.
- After an aborted scenario `run-smoke.ps1` goes on without a reset: S8 after the aborted S7 failed because
  "Big Ben chime" had already played in S7 and the playlist was still active (in Steve's run S8 passed, although the
  log holds only S7's start of "Big Ben chime" at 16:52:03). `.claude/tests/ui/run-smoke.ps1:288-329`. Run, Vibeke.
- The log has `UnhandledAppDomainException NAudio.MmException: InvalidParameter calling acmStreamClose at
  NAudio.Wave.Compression.AcmStream.Finalize()` (2026-12-23 15:22:46): an MP3 reader or ACM stream is left to the
  finalizer instead of being disposed. Log, Vibeke.
- A WASAPI channel whose device is not set or not present on this machine is skipped without a word:
  `WasapiAudioInterface.CreatePlayer` returns `Nothing` and `NAudioPlayer.CollectLinks` leaves the channel out, so
  that output stays silent and the message list says nothing (ASIO logs "Cannot open ASIO driver"). No fallback to
  the default device. `AudioChannelLibrary/Audio interfaces/WasapiAudioInterface.vb:85`,
  `NextPlayer/Audio/NAudioPlayer.vb:394`. Round-trip harness with an unknown device id, Claus.
- `PlayerActionFile.Stop(True)` without a player takes the stop branch and resets the play position
  (`If intendedResume And mPlayer IsNot Nothing ... Else`). `PlayerActionFile.vb:740-745`. Reading, Rene.
- `PlayerActionCollection` raises every list change twice (two handlers on `mItems.ListChanged`). Test, Telma.
- `PlayerActionCollection.sIsUpdateEventEnabled` is Shared: while a playlist loads, the change events of the
  current playlist are suppressed too. `PlayerActionCollection.vb:160, 924, 948`. Reading, Rene.
- `BindingList(Of PlayerAction)` reports a change of a derived-class property without the property
  (`ChangedProperty = Nothing`), so `CanAffectXml` treats it as "may be saved" and attributes on derived
  properties are not seen. Harness, Rene.


## Audio output, channels and 3D

All from Rene's review of the audio part (2026-12-24; harness `C:\Temp\next-player\audio-part-review\round1\Verify.cs`,
no sound, no hardware). None is caused by NAudio 2.4.0. No test touches `VolumeProvider`, the output interfaces,
`NAudioPlayer.CloseUnsafe` or a second `Open`.

- Wave Out device list: when three or more devices disappear at once the update throws
  `ArgumentOutOfRangeException` on the UI thread and the application ends; one or two leave a wrong list. The loop
  removes ascending from a shrinking list. `WaveOutAudioInterface.vb:162-164`. Fix: remove from the end. Harness V6
  (the arithmetic; the device event needs hardware).
- An exception from an output's Play / Pause / Stop (NAudio throws `MmException` on a waveOut error) kills the
  player thread silently (`NAudioPlayer.BeginExecute` `:209-212` unprotected); `CloseUnsafe` (`:319-353`) then
  aborts at the first failing output: the others keep playing with no handle left, and a blocking `Dispose` queued
  while the thread dies may never return (1 of 30 runs), which freezes the window. Fix: Try/Catch in the delegate
  (log, `MediaFailed`), one Try per player in `CloseUnsafe`, `InvokeShutdown` in a Finally. Harness V10-V12.
- Every started file leaks its `VolumeProvider`s (each keeps 1 s of samples, about 0.35 MB per link at 44.1 kHz
  stereo) and its `NAudioPlayer`: `WithEvents` fields on the long-lived link, physical channel, info and audio
  configuration are never cleared (`VolumeProvider.vb:30, 42, 85`, `NAudioPlayer.vb:33`). The x86 process grows
  with every start, and every settings change runs the handlers of all dead providers. Fix: detach on close.
  Harness V1 (21 handlers after 21 cycles and a GC).
- The file reader is disposed before the player reading from it is stopped (`NAudioPlayer.vb:323` before `:332`;
  the comment "Sometimes a NullReferenceException occurs. Ignore." is this race). The audio thread then prints a
  false "Error playing '<name>'" (`VolumeProvider.vb:200-204`); for MP3 the ACM stream closes during a decode.
  Fix: stop the players first. Reading.
- The test tone runs unprotected on the UI thread: an `Init` / `Play` failure (unsupported rate, more than two
  WASAPI channels) ends the application. `AudioPhysicalChannel.vb:304-330`. Reading.
- With no Wave Out device at all no physical channel can be created (`WaveOutAudioInterface.vb:31-37`:
  `GetCapabilities(-1)` throws), so settings and playlists cannot load. Reading and IL, not run.
- The duration probe and the voice feedback use long-lived players that call `Init` a second time on the same
  output (`NAudioPlayer.vb:388`, `:408`; `PlayerWindow.xaml.vb:454`). `WasapiOut` (run: `COMException` 0x88890002)
  and `AsioOut` (IL) refuse: with such an output on logical channel 1 every probed file after the first gets
  "Cannot open as audio file" and no duration, and the second spoken phrase fails. These players also hold the
  devices for the session and keep the routing of their first open. Fix: fresh players per open, or a duration
  path without `CollectLinks`. Harness V8.
- A logical channel with no usable output (see the WASAPI entry under "Playback and triggers"): the file opens with
  duration 0, which overwrites the saved duration, and never ends, so the clock freezes and dependants never start.
  `NAudioPlayer.vb:72-77, 388-401`. Fix: `MediaFailed` when no output was created. Harness V13.
- 3D: a source exactly on a room wall (relative coordinate -1 or 1, where the spinners stop) or behind the audience
  is silent. `Room2DLayouter.vb:96-102`, `PositionCoefficientGenerator.vb:171`. Harness V2.
- 3D: the level is multiplied by (speaker distance / source distance) squared without a limit: factor 8.84 at the
  default position of the default environment, 22.5 for a source 1 m above the audience centre; the output clips.
  `PositionCoefficientGenerator.vb:221-233`; `SoundPositionUtility.NominalDistance` is unused. `PositionModelTests`
  pins the values, so this needs a decision. Harness V9, V2.
- 3D: delays are computed in seconds and used as milliseconds, so they are never applied (2.3 m path difference:
  0 frames instead of 298). `PositionCoefficientGenerator.vb:253`. Decide with the entry above. Harness V2.
- A total delay above 1000 ms, or a `DeviceChannel` above the interface's channel count, gives a silent output
  without a message. `VolumeProvider.vb:17, 155, 161, 264`. Harness V3.
- A file with more channels than the link's `MaxInputs` adds a mapping to the settings model from the player thread
  (`SoundPositionUtility.vb:298`, `AudioChannelLink.GetOrCreateMapping`). Reading.
- Mute, unmute and disabling a link are hard steps: `VolumeProvider.Read` skips processing when muted, so the ramp
  never runs (`:221`). Reading.
- Wave Out devices are stored by number: a saved number above the current count is clamped to the last device and
  saved so (`WaveOutAudioInterface.vb:34-35`). Reading.
- Each link is its own device stream and reader: links are not sample-aligned after a start or a seek (up to one
  buffer period). `NAudioPlayer.vb:115-119, 417-424`. Reasoning, not measured.
- Smaller: stereo to one output at centre sums to 1.414 (`SoundPositionUtility.vb:114`, pinned by tests); a
  coefficient change at the end of a buffer loses its ramp; a delayed output loses its last `delay` of audio at the
  end of the file; every audio-output property change rebuilds the room layout on the UI thread while player
  threads read it (`PlaylistEnvironmentConfiguration.vb:69-76`), and only the changed link's provider is refreshed;
  ASIO opens every installed driver on each endpoint change (`AsioAudioInterface.vb:165-174`, not verifiable here)
  and leaves the control-panel `AsioOut` (`:33`) to the finalizer; `AudioRouteManager.vb` has no consumer.


## Threading

The proposed cure for most of these is `.claude/tasks/playback-threading.md`; each entry leaves when its step is
built.

- With the environment option `UseNAudio` off, every tick blocks the playback worker on the UI thread
  (`MediaPlayerWrapper.Execute`, a `Dispatcher.Invoke`, `MediaPlayerWrapper.vb:104-106`). The deadlock with
  `IAudioManager.IsPlaying` is gone with step 1 (harness M8), the blocking call is not. Reading, Rene; open question
  of `playback-threading.md`.
- Item properties (`ReferenceAction`, `NextAction`, `Parallels`, the delay properties, `IsEnabled`) are read on
  the playback worker while the UI thread rearranges them; `PlaylistStructureLibrary.GetGlobalParallels`
  (`:52-64`) writes `HasParallelIndex`, `ParallelIndex` and `IsGlobalParallel` from the worker on every call.
  Harness M5, V3, reading; Rene and Claus. Step 2.
- The parallel lists copied by the library while `ArrangeStructure` rebuilds them on the UI thread can hold
  `Nothing` (`AudioPlaybackLibrary.SetParallelActions` / `SetActiveActions`, `act.Parallels.ToList()`):
  `PlaybackStatus.ActiveParallels` then has empty entries. `AudioManager.CreateState` skips them; the library
  itself does not. Harness M5 (2026-12-24, 4 to 14 per 4 s run before the skip), Claus. Step 2.
- An exception on the UI thread ends the application: `DispatcherUnhandledException` is not marked handled
  (`Application.xaml.vb:24-27`). Reading, Rene.
- A late end of the previous run can remove the handlers of a restarted item (removed on the player's thread,
  `AudioManager.EndReachedHandler`; added on the UI thread, `WatchProducer`): its end is never reported and it
  stays active. Only when restarted in the instant it ends by itself. Reading, Rene.
- `DurationLibrary`: `sCurrentInfo` and `ProcessNext` are used by the UI thread and the duration player's thread
  without protection; two requests can run at once and a duration lands on the wrong item and is saved.
  `DurationLibrary.vb:90-100, 116-130`. Reading, Rene.
- Every position update of a playing item raises two list events from the player thread; each walks all items
  (`IsItemSaveNeeded`) and posts dispatcher operations in the window and in `AppConfiguration`.
  `PlayerActionCollection.vb:90-94`, `AppConfiguration.vb:581-582`. Reading, Rene.


## UI

- A right click on a playing waveform sets the control's `Value` to 0 without seeking
  (`PositionedRangeBase.RightButtonPressed`, overridable now; `PlayPositionControl` does not override it). Reading,
  Anna.
- `PositionedRangeBase` captures the mouse only when a subclass asks for it (`CapturesMouseOnDrag`, the "play from
  here" lane): on the waveforms, the volume and the balance bars a drag still ends when the pointer leaves the
  control. Reading, Anna and Wendy.
- `PositionedRangeBase.ShowElementTooltip` (`WpfResources/Controls/PositionedRangeBase.vb:311`) throws a
  `NullReferenceException` when the event's `OriginalSource` is not a `FrameworkElement` (a `ContentElement`).
  Reading, Wendy.
- The waveform tool tip (`PlayPositionWaveformStyle`, `NextPlayer/Skins/PlayPositionControl.xaml:145`) formats the
  output of `MillisecondsToTimeSpanConverter`, which inside a `MultiBinding` probably returns a string already
  (`mm:ss.fff`), so the `mm\\:ss` format is ignored. Reading, not checked in a run, Wendy.
- The editor command handlers take `Playlist.SelectedItem` instead of the command parameter (only
  `ReplaceFileCommandExecuted` reads `args.Parameter`). Reading, Anna.
- A modal dialog blocks a normal close of the main window. Seen with `player.ps1 stop`.
- Delete during a show: the confirmation ("Delete this action?", a message box) opens with "Yes" focused, so Space
  (the "Next" key) or Enter confirms it, and a playing item is deleted and stopped at once; while the box is open
  "Next" is blocked. `NextPlayer/Windows/PlayerWindow.xaml.vb:846`. Run, Vibeke.
- "Increase / Decrease relative volume of the selected action" multiply the saved volume of every other action
  (and the points of volume automations) by 0.95 / 1.05: the pair leaves 0.9975, so repeated use drifts, and the
  whole playlist file changes. `PlayerWindow.xaml.vb:1031-1051`, `PlayerActionFile.ModifyVolume`. Run (smoke S6),
  Vibeke.
- After "Follow: Producer" is unchecked the editor keeps the producer; clicking the row that is already selected
  does not bring it into the editor, so a selected row and another action in the editor are shown together. "Reset
  the list" sets the Follow switches back to the default (`PlayerWindow.xaml.vb:1461`). Run, Vibeke.
- A paused track shows no position (the "Playing position" text is visible only while playing): after "Stop/pause"
  the operator does not see where "Resume" will continue. Run (smoke S7), Vibeke.
- The message list repeats "Voice recognition stopped." and "Presentation is not opened." after the settings
  dialog closes and after a delete: noise for the operator. Run, Vibeke.
- The automatic save writes no log line: `Saved playlist` is logged only when `IsListModified`, which the
  save-on-change path never sets. `PlayerWindow.xaml.vb:658-661`. Run (smoke S6), Vibeke.
- The buttons under the playlist ("Add files", "Remove selected action", "Move selected action up", ...) are not
  in the UI Automation tree: the template of `PlaylistControl` (a list box) exposes only the rows.
  `NextPlayer/Skins/PlaylistControl.xaml:550-580`. Run (`player.ps1 tree`), Vibeke.
- Combo box items without a readable name: the output device selector says `AudioChannelLibrary.WaveOutInterfaceInfo`,
  the environment selector ends with `System.Windows.Controls.ComboBoxItem` and two `WpfResources.NamedCommand`
  (UI Automation names, i.e. what a screen reader says). Run, Vibeke.
- The delay field of a cross-fade item carries the tool tip "Cross fade duration", but it is the start delay
  (`DelayBefore`, shown as "Start + 00:07" in the row). Run, Vibeke.
- The message list drops a line equal to the one before it (`MessageLogControl.AddTextMessage`, `mLastLine`,
  `WpfResources/Controls/MessageLogControl.vb:511`): "Storm: playing from the mark at 01:45." shows once for a
  scene repeated from the same mark, until another line comes in. Reading, Claus; confirmed in a run (Space, then
  Enter on "Flute music" from 00:50: one line), Vibeke.
- Right after loading the example the local parallels "Chime" and "Chime 2" carry the numbers 1 and 2 (beside the
  global "Laughter", also 1), although their comments say "Press 2" and "Press 3"; after "Reset the list" or a start
  they show 2 and 3. Run 2026-12-23 (`play-from-here-mark\round4\00-flute-selected-no-mark.png` against
  `13a-after-reset-marks-stay.png`), Vibeke.
- "Create a new playlist" opens "Save As" for the new, empty playlist at once (`SaveSilentlyOrAsk` runs in a
  `BeginInvoke` after `ActionList` was replaced, `PlayerWindow.xaml.vb:520-525, 1261-1262`); with "Cancel" the empty
  list stays. Run, Vibeke.
- The message list always shows its horizontal scroll bar (`ScrollViewer.HorizontalScrollBarVisibility="Visible"`,
  `NextPlayer/Skins/MessageLogControl.xaml:154`): at its smallest height (80 DIP, when it gives way to the editor of
  a file in a low window) only about two lines are left. Run 2026-12-23 (`play-from-here-mark\round5\07-*`), Wendy.
- `AppConfiguration.ReferenceIconOpacity` (a `Double`, default 0.6) returns `CInt(GetValue(...))`, i.e. 0 or 1: the
  playlist's reference icons bind to the dependency property and show 0.6, but any code reading the CLR property
  (a property grid, a serializer) sees 1; whether the settings save reads it was not checked.
  `NextPlayer/Configuration/AppConfiguration.vb:139`. Reading, Wendy.


## Tests and code hygiene

- No test loads a `.tpl`: the file format has no guard in the suite. Rene.
- `PlayerTests/Audio tests/AudioLibraryTest.vb` and `AudioManagerTest.vb` are `<None Include>`: not compiled and
  stale against the API. Delete or revive. Telma, Rene.
- Doc comments that contradict the code, typos ("THe", region " Uiogger property "), block guard clauses, one
  `And` on Booleans (`AudioPlaybackLibrary.AdjustPlaybackTime`): Karen's pass of 2026-12-23 over the trigger
  files; only the members touched by the trigger fix were corrected.
- `PlayerActionCollection.ArrangeStructure` ignores `data.GlobalParallelCount` and `data.MaxActions`. Karen.
- Mixed tabs and spaces within files (19 of 547 `.vb` files). Measured.
- Every build of `GeometryVisualizers` copies its DLL into `%USERPROFILE%\Documents\Visual Studio 2019\Visualizers`
  (post-build event, `GeometryVisualizers/GeometryVisualizers.vbproj:258-262`): a build of another branch or
  worktree replaces the user's installed visualizer, and the folder name is fixed to Visual Studio 2019 (the machine
  has Visual Studio 18). Build of a master worktree 2026-12-23, Steve.
- `DrawingLibrary` is the one project with a `PackageReference` (HelixToolkit.Wpf); the others use
  `packages.config`. A fresh clone builds only after `msbuild -restore` or `nuget restore`; MSBuild alone fails with
  "Type 'HelixViewport3D' is not defined". Build of a master worktree 2026-12-23, Steve.
- About 45 packages in `RoomDivisionLibrary/packages.config` and `PlayerTests/packages.config` are orphans:
  `NETStandard.Library`, `Microsoft.NETCore.Platforms`, `Microsoft.Win32.Primitives` and the `System.*` 4.3.x
  facades (System.Runtime, System.Net.Http, ...). They came with an older MIConvexHull (1.1.19.1018 needs
  NETStandard.Library); since 1.1.19.1019 nothing depends on them, yet they are referenced by `HintPath` and copied
  to the output. `NuGet.Frameworks` in both test projects is an orphan too (Microsoft.TestPlatform.ObjectModel
  stopped depending on it). Removing them needs a build and test run of their own. Dependency resolution of the
  package upgrade 2026-12-24, Steve.
- The panning model tests (`ConstantPowerModelTests`, `ConstantVolumeModelTests`, `FixedModelTests`, 49 tests) read
  the samples through `ITestDataWriter`, which `VolumeProvider` calls only in a Debug build
  (`AudioChannelLibrary/Sample providers/VolumeProvider.vb:225`, `#If DEBUG`): against a Release build all 49 fail
  with "Missing channel 1 - exist channels .". CI leaves them out of its Release run. CI run and local Release run
  2026-12-24, Steve.
- `Speak_David` and `Speak_Mix` compare the exact length of the synthesized audio, which depends on the voices
  installed; `Speak_Mix` needs a Russian voice for its Cyrillic words (a hosted runner has none: 199718 bytes
  instead of 415274). They could report inconclusive when a voice is missing. CI leaves `Speak_Mix` out.
  `VoiceControlLibraryTests/SpeechSynthesizerTests.cs:52, 77`. CI run 2026-12-24, Steve.
