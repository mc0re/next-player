# Backlog: errors and flaws found along the way

Status: OPEN LIST, started 2026-12-23 (user request: collect everything found while working on other tasks).
Every agent adds what it finds and does not fix; an entry leaves the list when it is fixed or gets a task file.
One entry: what happens, where (`file:line`), how it was found (test, harness, reading), who found it.


## Playback and triggers

- A file that does not exist "plays" for ever: `IsPlaying` stays True, no end is reported, the playlist clock
  freezes (at minus the start position), so dependants and playlist-clock items never start.
  `PlayerActionFile.vb:697-702`, `AudioPlaybackLibrary.vb:603-605`. Harness V5, Rene. It also holds the keep-awake
  request until a pause or reset (`PlaybackKeepAwake` follows `IsPlaying`). Reading, Claus.
- A seek of a paused track moves the clock at once (`RecalculateNotifications`). Playlist-clock items do not start
  during the pause (a tick while paused checks only the wall clock); a time-of-day item does, and keeps the pause.
  Not reachable today (`PlayPositionControl.xaml:140` seeks only while `IsPlaying`; the "play from here" mark is
  applied only at a start, never to a paused item). Harness V8, V8b, Rene.
- "Play again" (or going back one track) while a parallel dependant of the item still plays from the previous
  pass: a main start keeps the parallels, so the dependant plays on at its old position and gets no new trigger
  (a main-line dependant is stopped and triggered again, or caught up from the mark). Whether "Play again" should
  restart it is open. Harness S3 (parallel), Rene.
- "Next" (`MainContinuePrev`) during a pause starts the next main item and ends the pause; the paused main item
  stays paused in the library with "Resume" disabled, until a "Stop" and "Resume" resume it along with the new one.
  A time-of-day main item that starts during a pause keeps the pause, plays and drives the playlist clock, and the
  keep-awake request stays released while it plays. `AudioPlaybackLibrary.Play`, `AdjustPlaybackTime`. Reading,
  Claus.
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
- A volume effect with `ChainMultiply` after an `Assign` effect on the same target starts from the saved volume, not
  from the assigned one. `PlayerActions/Data models/PlayerActionVolumeAutomation.vb:151`. Reading, Claus.
- With two volume effects on one target, the first one's intermediate value is stored in `mEffectiveVolume` and can
  be applied for a moment before the second one of the same tick has run.
  `PlayerActions/Data models/PlayerActionFile.vb:469-470` (`SetEffectiveVolume`). Reading, Claus.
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
- The smoke start also gives the player only 30 s to show its window: S1 takes 21 to 57 s from run to run, and right
  after a full test run the first start failed with "The player started but showed no window within 30 seconds"
  (S2 to S4 then failed with it, S5 to S8 passed); the rerun passed 8 of 8. Run (`bw-toggles\round2\smoke` against
  `round3\smoke`), top-level agent.
- After an aborted scenario `run-smoke.ps1` goes on without a reset: S8 after the aborted S7 failed because
  "Big Ben chime" had already played in S7 and the playlist was still active (in Steve's run S8 passed, although the
  log holds only S7's start of "Big Ben chime" at 16:52:03). `.claude/tests/ui/run-smoke.ps1:288-329`. Run, Vibeke.
- The log has `UnhandledAppDomainException NAudio.MmException: InvalidParameter calling acmStreamClose at
  NAudio.Wave.Compression.AcmStream.Finalize()` (2026-12-23 15:22:46): an MP3 reader or ACM stream is left to the
  finalizer instead of being disposed. Log, Vibeke.
- `PlayerActionFile.Stop(True)` without a player takes the stop branch and resets the play position
  (`If intendedResume And mPlayer IsNot Nothing ... Else`). `PlayerActionFile.vb:740-745`. Reading, Rene.
- `PlayerActionCollection` raises every list change twice (two handlers on `mItems.ListChanged`). Test, Telma.
- `PlayerActionCollection.sIsUpdateEventEnabled` is Shared: while a playlist loads, the change events of the
  current playlist are suppressed too. `PlayerActionCollection.vb:160, 924, 948`. Reading, Rene.
- `BindingList(Of PlayerAction)` reports a change of a derived-class property without the property
  (`ChangedProperty = Nothing`), so `CanAffectXml` treats it as "may be saved" and attributes on derived
  properties are not seen. Harness, Rene.


## Audio output, channels and 3D

The entries of Rene's review of the audio part (2026-12-24) are fixed on `feature/review-fixes`; two design notes
stay, by design, not changed:

- Links are not sample-aligned: each link is its own device stream and reader, so after a start or a seek the
  outputs of one logical channel may be up to one buffer period apart. By design, not changed. `NAudioPlayer.vb`.
  Reasoning, not measured; Rene.
- Stereo to one output at centre sums to 1.414 (constant-power panning of both channels into one speaker). By
  design, not changed; pinned by the panning tests. `SoundPositionUtility.vb`. Rene.
- The 2D panning law loses level away from the centre: a mono file on one output gets 1.0 at balance 0 and 0.5
  at -1 / 1 (-6 dB); on two outputs (X -1 and 1) 0.7071 per output at the centre, 0.7071 on one output at full
  right (-3 dB of power); on four outputs the power drops by 4.3 dB. A left-to-right panning effect dips at both
  ends. `AudioChannelLibrary/Panning/PanningCoefficientGenerator.vb:48-49` (the first factor applies the model to
  `|P| / 2` on top of the speaker factor). Throw-away measurement test, Claus.
- The keyboard commands "pan left / right" add a step to `Balance` without a limit
  (`NextPlayer/Windows/PlayerWindow.xaml.vb:1155, 1168`): the saved balance can pass -1..1 and the opposite key
  needs extra presses to come back. The output limits it (`PlayerActionFile.SetPlaybackInfo`). Reading, Claus.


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
- A text action with "Scroll" and "Hide" on and a hide time of 0 hides the text at the first tick of its timer,
  although the tool tip says "Hide the text after this period (0 means 'forever')"; without "Scroll" a 0 keeps it
  shown. `PlayerActions/Data models/PlayerActionText.vb:287, 366`. Reading, not run, Donald.
- Voice command descriptions (second column, shown in the "Voice control" tab): `AddCommentCommand` says "Add
  command to playlist" (comment); `CoordinateZDownCommand` / `CoordinateZUpCommand` say "Move the sound location up"
  / "down" for the phrases "Position down" / "Position up", and the Y pair reads "forward" for `YDown` while the
  position editor calls +Y "In front". `Common/Voice commands/CommandList.vb:36-41, 51`. Which direction is meant
  needs Claus; the phrases (third column) are recognised and stay. Reading, Donald.
- Loading the playlist at start-up blocks the UI thread for 5 to 20 s on this machine (the window does not answer,
  Windows may mark it "Not responding"); the window now shows the empty player in the skin's colours meanwhile.
  `NextPlayer/Windows/PlayerWindow.xaml.vb` (`LoadStartPlaylist`, `LoadPlaylist`). Start-up capture of task
  window-frame-and-startup, Wendy.
- The voice command "Accept and close dialog" (`CloseWindowCommand`) with the settings window open sets
  `DialogResult` on a window shown with `Show()`, which throws `InvalidOperationException`: the main window passes
  the command to the last dialog, and the settings window's handler sets `DialogResult = True` (its Ok and Cancel
  buttons are commented out). `NextPlayer/Windows/PlayerWindow.xaml.vb` (`CloseWindowCommandExecuted`),
  `NextPlayer/Windows/SettingsWindow.xaml.vb` (`CloseSettingsWindowCommandExecuted`,
  `CancelSettingsWindowCommandExecuted`). Reading, not run (needs voice control), Wendy.
- Closing the player a few seconds after the playlist is loaded logs `UnhandledDispatcherException` and
  `UnhandledAppDomainException` (`ObjectDisposedException` of the `BlockingCollection`): a waveform binding still
  asks for a geometry after the worker pool is disposed, and the process ends with an error code.
  `NextPlayer/Waveform/WaveformStorage.vb:148, 210`, `Common/NET Utility/BackgroundWorkerPool.vb:180`. Seen on the
  build before the window frame change (log 2026-12-25 02:34:19), Wendy.
- The volume effect's graph (row and editor) draws a slope from 0 up to a first point that is not at time 0, while
  the engine holds the first point's value from the start. The panning graph holds it
  (`PointsToPathConverter.HoldsFirstValue`); the volume graph was left as it was.
  `WpfResources/Value converters/PointsToPathConverter.vb:88`. Reading, Anna; Wendy.
- In the "Black and white" skin a playing parallel's round button looks exactly like an idle one: producer,
  effect and attention colours are all white, so `ButtonPlayingBackgroundBrush` equals the idle fill (off-screen
  renders identical). An inverted disc (black fill, white number) would look like the inactive ring, so a third look
  for a two-colour skin needs a design (Anna). `NextPlayer/Skins/Buttons.xaml:136` (`IsPlaying` trigger of
  `ParallelPlayFileButtonStyle`), `NextPlayer/Resources/Skins/Black and white.tps`. Off-screen render
  (`C:\Temp\next-player\bw-toggles\round1\offscreen-after\bw-sheet.png`, rows "parallel"), Wendy.
- In the "Black and white" skin the next row of the playlist has no frame (`NextFrameColor="#00FFFFFF"`): it is
  marked only by its status icon and the "Next" panel. `NextPlayer/Resources/Skins/Black and white.tps:10`. Reading,
  Wendy.
- In DarkSkin the image of a pressed setting toggle (effect operations, modes, line and start types) has a contrast
  of only 1.4 on its fill: orange `ActionButtonPlainBrush` (#EF8316) on grey `FrameBrush` (#8B8681), 5.6 on the
  background. Thin images such as `**` and `++` suffer most; the pressed state itself is carried by the fill.
  `NextPlayer/Skins/Buttons.xaml:281` (`ToggleImageSettingButtonStyle`). Measured by Anna on
  `C:\Temp\next-player\bw-toggles\round1\after\dark-04-volume-effect.png`.
- Voice command description "Add command to playlist" for adding a comment (`Common/Voice commands/CommandList.vb:52`,
  second column, shown in the voice settings). Reading, Donald.
- The export window opens at 300 x 300 DIP with a large empty area above the "Export..." button
  (`NextPlayer/Windows/ExportListWindow.xaml:9`); the manual's picture (6.2) shows it so. Donald.


- Several files added with nothing selected land in the wrong order: the first is appended, the rest are inserted
  from index 0 (three files into an empty playlist end up as 2, 3, 1). `PlayerWindow.xaml.vb:830-837`
  (`AddFilesToPlaylist`). A series added by button or key also comes out reversed, because each new row is inserted
  before the selection and then selected. Read, not run; Anna (add placement design).
- A file dropped on the middle band of a playlist row, before either drop mark appears, is inserted before that row
  with no mark shown. `WpfResources/Controls/PlaylistControl.vb:209-218, 329-346`. Read, not tried; Anna.
- The drop mark of the playlist takes 2 px of layout height, so the rows shift while dragging.
  `NextPlayer/Skins/PlaylistControl.xaml:486-511`. Read; Anna.

- The voice settings describe `AddCommentCommand` as "Add command to playlist"; meant is "Add comment to playlist".
  `Common/Voice commands/CommandList.vb:52`. Read; Donald and Anna.
- The settings row of the panning editor at 100 % scaling needs 356.5 DIP against about 353 at the right pane's
  minimum (it fits at 125 % only by rounding): the 2D / 3D switch and the first target button probably touch or
  overlap by a pixel. Computed from the XAML (`EffectTargetControl.xaml:23`), not run; Anna.
- The manual is to be reworked as a whole later (user, 2026-12-25); until then it is not kept in step. Known gaps:
  4.5 / 4.6 name the operations Multiply, Shift, Chain shift and show their pictures (they become Apply / Chain
  apply), the quoted hint sentences in 4.6 (the hint becomes a mark), 4.4 has no "(Default)" on the panning bullet,
  3.3 does not describe the add bar's groups and places.

## Manual

What the manual (`NextPlayer/Resources/LocalHelp.rtf`) says and could not be checked in the update of 2026-12-25
(Donald; UI Automation run with `-Copy`, no PowerPoint, no playback):

- 4.10 Auto follow: "The flags are cleared upon manual selection of an item in the list" (see the "Follow" entry
  under UI: unchecking keeps the producer in the editor).
- 4.4: "Set the volume to the maximum ... The maximum sample value ... is shown in the tooltip".
- 4.7 Slide and 6.3.8 PowerPoint definition (video format, "Browse by individual", kiosk time-out, the three
  buttons): PowerPoint was not run; the pictures of the slide row and the slide preview are the old ones.
- 6.1: report templates "under Resources/Templates", edited with "Visual Studio 2013 Community Edition".
- 6.3.4: what the drop-down at the bottom of the position editor ("Speakers only") shows per logical channel.
- 6.3.6: the microphone set-up path "Control Panel, Sound, Recording" on current Windows.
- Pictures kept without a check of the expanded state: the environment drop-down (6.3.1, could not be opened by UI
  Automation), the print and export windows (6.1, 6.2: same layout, other numbers in the example).
- The window overview in section 2 (pic006) shows the message list's "Loading ..." line with the path of the
  playlist copy the picture was taken from (`C:\Temp\next-player\manual-panning\...`), not an installation path.
  Donald.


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
- `player.ps1 invoke` fails with "Unable to find type [System.Windows.Automation.AutomationElement]" when the script
  is started as `pwsh -NoProfile -File` or from `powershell.exe -Command` (it works from an interactive PowerShell 7
  session, where the type is loaded already). `player.ps1 shot` of a window resized by UI Automation on a monitor
  with scaling returns a cropped picture (800 x 752 of a 1000 x 940 window): the size is read DPI-unaware, the
  window is printed in physical pixels. `.claude/scripts/player.ps1` (`invoke`, `shot`). Run 2026-12-25, Donald.
- The four `*InterfaceInfo.vb` classes (`AudioChannelLibrary/Audio interfaces/`) still pass the property name as
  `NameOf(...)` to `SetField` instead of the lambda form `Function() X` the conventions ask for. Reading, Karen and
  Claus.
- `Speak_David` and `Speak_Mix` compare the exact length of the synthesized audio, which depends on the voices
  installed; `Speak_Mix` needs a Russian voice for its Cyrillic words (a hosted runner has none: 199718 bytes
  instead of 415274). They could report inconclusive when a voice is missing. CI leaves `Speak_Mix` out.
  `VoiceControlLibraryTests/SpeechSynthesizerTests.cs:52, 77`. CI run 2026-12-24, Steve.
