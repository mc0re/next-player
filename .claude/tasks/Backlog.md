# Backlog: errors and flaws found along the way

Status: OPEN LIST, started 2026-12-23 (user request: collect everything found while working on other tasks).
Every agent adds what it finds and does not fix; an entry leaves the list when it is fixed or gets a task file.
One entry: what happens, where (`file:line`), how it was found (test, harness, reading), who found it.


## Open decisions and loose ends

Not defects: things waiting for the user's word or for a free moment. An entry leaves when decided or done.

- Before tagging `v3.0.0`: the new assembly version moves the user settings to a new folder
  (`%LOCALAPPDATA%\MC\NextPlayer.exe_Url_<hash>\3.0.0.0\user.config`; the folder is named after `AssemblyVersion`,
  not the informational version, so the commit stamp does not move it). `My.Settings.Upgrade()`
  (`NextPlayer/Configuration/AppConfiguration.vb:1013`) carries the `My.Settings` values over, but not the
  `EnvironmentSection` of the same file (`NextPlayer/AppConfig/EnvironmentConfigurationSection.vb:54`): the named
  environments ("Headset", "Full room": window position, splits, edit / position / voice switches) fall back to one
  default environment on the first start of 3.0.0, also for an installed 2.x upgraded by the msi. Fix: on
  `Not .Upgraded`, copy the section from the newest older version folder. Found by reading and by the user's
  `user.config` files (all `2.1.2.0`, with environments); a probe exe showed the folder follows `AssemblyVersion`.
  Steve, 2026-12-31.
- Relative volume: "down" raises the other actions while they can take it and lowers the selected action only
  for the rest (seen in the live run: "This action lowered by 4.8%."). To be confirmed by the user, or "down" does
  nothing then. Below the maxima up-then-down leaves everything one step louder with the ratios restored.
- The voice phrase "Stop" pauses (the pause command answers to "Pause; Stop"); ending everything is "Reset
  playlist". The user may prefer "Stop" on the reset.
- "Reset playlist" ends the slide show but leaves the PowerPoint application open (closing it could lose unsaved
  work). User said "potentially close the application": not done.
- `Examples/Playlists/All features example.tpl` carries the user's local edits of 2026-12-26 (two items disabled, a
  pan point, a delay, window positions): restore it or keep it? Not to be committed as it is.
- Rene has not reviewed the commits after `7f0a56c` (fixes of his second review, relative volume, the live-run
  fixes, the start-position fix, pause for parallels, the level measurement). Only on the user's word.
- The rest of threading step 3 (`playback-threading.md`, Rene's narrower plan). Not urgent.
- Wording still open: "Out ch" or "device channel"; the position editor's list "Outputs" or "Physical channels".
- A point table or keyboard access for the effect graphs; the HelixToolkit version (3 held back,
  `update-nuget-packages.md`); the numbers on disabled parallel buttons (hide them?).
- Task files not started: `position-editor-test-point.md` (Anna first), `sound-outside-room.md`.
- Never verified by anyone: the sound by ear (cross-fade, fades, pan, stacked shifts, a start at a mark, a seek over
  a trigger, an edit or seek while a cross-fade item is pending, deleting the playing file, typing a delay while its
  reference plays); a real mouse or touch (window drag / resize / snap, seek on a paused waveform, flyout hover and the
  add mark following the pointer, the landing mark at "end", the balance bar and its number field, the file dialog,
  dragging effect graph points, the "play from here" lane and its keys and tool tips, the hover look of the inverted
  "Black and white" toggles, the channel table switches by click and keyboard); voice commands; PowerPoint and text
  windows; an unreachable network share; a deleted logical channel; the closing box after a worker failure; a
  survived UI-thread error in a live player; daylight saving; a real double key press of "Next" (decided: left as it
  is). Tasks `add-bar.md`, `panning-effect.md`, `play-from-here-mark.md`, `start-offset-after-seek.md`,
  `triggers-survive-edits.md`, `black-and-white-toggle-buttons.md`, `channel-link-matrix.md`.
- Playlist loading look (`loading-look.md`), questions to the user: grey the whole left pane (the old list too)
  instead of the buttons only? A "Loading..." text in the playlist area? Should a load close or refresh an open
  settings window? Meanwhile only the tool bar and the add bar are disabled, "New" has no look, an open settings
  window is left alone.
- `Common.FileTimestampCheck` gives a network place 5 s: a guess (a NAS waking from sleep may take longer; its files
  are then shown missing until the next load or a replace). The waveform of a file whose share comes back during the
  session stays empty until the next load (playback finds the file: `CheckCanStart` asks again).
  `PowerPointReference` still reads slide file times directly (only with PowerPoint open). Claus, `loading-look.md`.
- "Play from here" mark in the example: with a mark at 00:30 on "Love letters" the catch-up lets the cross-fade
  "Undiscovered creature" (7 s after the start) play from 23 s in, and "Love letters" is not heard at all ("by the
  mark at 00:30 it has already ended"). To be confirmed by the user, or the mark wins over a cross-fade of the marked
  file (the successor waits for its end or for "Next"). `play-from-here-mark.md` (Open).
- Seek catch-up, decisions taken as "assumed" and not confirmed by the user: offset only above one tick; an item whose
  offset passes its end is not started but its end effects apply; a seek back changes nothing; no message-list line;
  playlist-clock items passed by a seek are caught up; a parallel's seek catches up its dependants.
  `start-offset-after-seek.md` (Decisions).
- "Next" after an edit is the item after the main item started last (before: after the first main item started); a
  manual start of a disabled item still plays it (only triggers check `IsEnabled`). To be confirmed by the user.
  `triggers-survive-edits.md` (Open).
- Keep-awake: a start by a trigger or a parallel during a manual pause keeps the pause, so the computer may sleep while
  that item plays, until "Resume" or a main start (`PlaybackKeepAwake.IsAwakeNeeded`: the playlist clock runs).
  `keep-awake-during-playback.md`, Claus.
- Output smoke test: is a loopback capture of the device wanted as well (proves what the device received, but
  depends on the device and its volume)? `output-smoke-test.md` (Open questions).
- The environment drop-down of the settings window lists every environment name of every playlist opened since
  2026-12-29 (`EnvironmentSelector.xaml` binds `AppConfiguration.EnvironmentSettingsList`, the per-computer settings,
  which a load only extends: decision 2 of `audio-configuration-review.md`, "none removed"). Choosing a name the open
  playlist lacks adds a default environment of that name (default device, default links) to the playlist
  (`PlayerActionCollection.EnvironmentName` setter), which auto-save writes into the file: "НГ 2019.tpl" got "Headset"
  and "Full room" for MC-ASPIRE that way (saved 2026-12-30 18:16; the example playlist's names). Options: (a) leave it;
  (b) the drop-down lists only the open playlist's environments (any computer) and the current one, the local
  settings of the others kept in `user.config` (recommended; data in `AppConfiguration`, binding Wendy's); (c) a load
  replaces the local list again (the per-environment settings of the others are lost, as before 2026-12-29). The
  junk environments of "НГ 2019.tpl" can be deleted in "Manage..." (not touched). Claus, 2026-12-30.
- The current environment is not kept across a restart: `AppConfiguration.SaveSettings` does not write
  `My.Settings.EnvironmentName` (`AppConfiguration.vb:1061-1078`), so every start opens "Default" (the app.config
  default). On purpose or not? Reading, Claus, 2026-12-30.


## Playback and triggers

- A file keeps the VOLUME of a volume effect that leaves its effects while playing (target removed, effect
  deleted): nothing recomposes its volume chain, as `PlayerActionFile.Effects`'s setter now does for the panning
  chain (`PlayerActionFile.vb`, `Effects` setter and `SetEffectiveVolume`, which takes a value from an effect outside
  the list as it is). Reading while fixing the panning case, Claus.
- `BackgroundWorkerPool` keeps its duplicate list in a `ConcurrentBag` and removes with `TryTake(workItem)`, which
  takes any item (and overwrites the variable): a finished waveform request may stay "queued" for good and never be
  asked again, while another one is forgotten. `Common/NET Utility/BackgroundWorkerPool.vb` (`Worker`). Reading,
  Claus.
- A `System.Timers.Timer` swallows every exception of its `Elapsed` handler without a trace: the PowerPoint refresh
  (`PlayerActionPowerPoint.RefreshTimerElapsed`, COM calls, no Try) can fail unnoticed. Reading, Claus.
- Every start opens its output devices first, and the first start of the process opens them slowly: sound and play
  position both begin late by the open. `NAudioPlayer.OpenUnsafe` creates a new device player per link and `Init`s
  them one after the other on the player thread (`NextPlayer/Audio/NAudioPlayer.vb:674`, `waveOutOpen` for Wave
  Out); `Play` waits behind it. Measured (stopwatch build, `start-delay\round1`): library start to first buffer read
  0.30 to 0.60 s on the first start of a process, 0.10 to 0.31 s on later ones, also on the first start after a
  reset (so after a load too); a fresh process's first `waveOutOpen` takes 140 to 925 ms, later the first output
  of a start 110 to 170 ms and each further one 12 to 40 ms, 11 to 60 ms while another output of the process is
  open (`harness\OpenTiming.exe`, no sound). The playlist clock follows the main producer's reader from the anchor
  set at the library's start (`AudioPlaybackLibrary.vb:581`, `AdjustPlaybackTime`), so its "from start" dependants
  come late by the same open (S17's 3.86 s); the clock even runs on by wall time during the open and jumps back
  (594 -> 300 ms) when the start is reported. Meanwhile the tick (`PlayerActionFile.UpdatePlayPosition`'s `Execute`,
  `PlayerActionFile.vb:856`) and the UI thread (`Start`'s `Execute`, `PlayerActionFile.vb:1001`) wait for the open.
  S17's extra 0.1 to 0.3 s on every gap is the test's shape, not a delay: the clock holds at the 2.5 s reference's
  end until the device has played out its buffers, and the dependant is 3 s from its start. No start ramp exists in
  the player (the tones have 10 ms fades). Proposed fix: open and close one output per device in the background
  when a playlist or environment is applied (removes the cold first open), optionally hold one silent output per
  device open, and let the tick and the UI not wait for an open. Reading and runs, Claus. Since the output mixer the
  smoke runs see the first sound after a load 0.5 to 1.5 s after the start line (`offset tF1`/`tP1` in
  `output-mixer\round12` to `round19`; 0.18 to 0.45 s in the distance-panning baselines with the warm-up); with
  `Output levels 3.tpl`'s two Wave Out devices the warm-up at the load logged "1 output device(s)". Runs, Vibeke.
  Both devices are warm: the line counts only the devices not opened before in the process (`OutputWarmUp.Run`,
  `mWarmDevices`, `NextPlayer/Audio/OutputWarmUp.vb:271`), and the start-up environment's "Default device" had
  opened the other one (keys `WaveOut -1` / `WaveOut 0`). Since stage 2 the late first sound comes from the show
  start: unless "Keep shared devices open between shows" is on, it opens every device of the environment and the
  first sound waits for all of them up to `OutputDeviceHosts.ShowStartWait` (1500 ms default,
  `AudioChannelLibrary/Output hosts/OutputDeviceHosts.vb:340` to `373`); the 1.53 to 1.6 s offsets are that cap
  reached on a loaded machine. Reading, Claus.
- The smoke start waits only 10 s for the tool bar after the "Loaded playlist" log line: on a slow first start of a
  fresh copy (S1 took 78.7 s, S2 42.5 s in that run) S1 failed with "Timed out after 10 s waiting for the tool
  bar", alone and in the next whole run it passed in 28 s. `.claude/tests/ui/smoke-lib.ps1:392`. Run
  (`wasapi-crash\round4\full`), Claus.
- The smoke start also gives the player only 30 s to show its window: S1 takes 21 to 57 s from run to run, and right
  after a full test run the first start failed with "The player started but showed no window within 30 seconds"
  (S2 to S4 then failed with it, S5 to S8 passed); the rerun passed 8 of 8. Run (`bw-toggles\round2\smoke` against
  `round3\smoke`), top-level agent.
- Smoke S7 failed once on a loaded machine (all scenarios took twice their usual time) with "after next: Now panel
  'Love letters' (not within 5 s)"; two reruns passed. Whether the wait is too short or the start was really late
  was not found out. Run (`backlog\round5\smoke` against `smoke-s7`, `smoke-s7b`), top-level agent.
- One test of the full run failed once (1241 of 1242) while another player was being driven on the machine; the next
  two full runs passed. `player.ps1 test` printed only the totals and no `.trx` was kept, so the test is not known:
  the script should list the failed tests with their messages and keep the result file. Run 2026-12-26, top-level
  agent.
- `MissingFilePlaybackTest.MissingMainFile_Started_OneMessage` failed once in a full
  run (580 ms; 1268 of 1269) and passed alone and in the next five full runs. Probably the 250 ms bound of
  `BoundedFileCheck.Default.Exists` on a loaded machine (the check then answers "not reachable", not "File not
  found"). Message not kept (see the entry above). Run 2026-12-26, Claus.
- After an aborted scenario `run-smoke.ps1` goes on without a reset: a scenario after an aborted S7 in the same
  player (S7 listed twice, or S7 before S1) finds the list still playing. S8 is no longer affected: it runs in a
  player of its own on the copy with "Big Ben chime" enabled. `.claude/tests/ui/run-smoke.ps1` (run loop). Run,
  Vibeke.
- Smoke S1 "no error in the message list" matches the error pattern against the whole line, so the "--- Loading
  <path>" line fails it when the `-Out` folder's name contains "error" (`ui-thread-errors\round1\smoke` failed S1,
  the same build passed under `ui-thread-faults`). `.claude/tests/ui/run-smoke.ps1:109`. Run 2026-12-25, Wendy.
- The log has `UnhandledAppDomainException NAudio.MmException: InvalidParameter calling acmStreamClose at
  NAudio.Wave.Compression.AcmStream.Finalize()` (2026-12-23 15:22:46): an MP3 reader or ACM stream is left to the
  finalizer instead of being disposed. Log, Vibeke.
- `PlayerActionFile.Stop(True)` without a player takes the stop branch and resets the play position
  (`If intendedResume And mPlayer IsNot Nothing ... Else`). `PlayerActionFile.vb:740-745`. Reading, Rene.
- `PlayerActionCollection.sIsUpdateEventEnabled` is Shared: while a playlist loads, the change events of the
  current playlist are suppressed too. `PlayerActionCollection.vb:160, 924, 948`. Reading, Rene.
- `AudioPlaybackLibrary.PlayMain`'s doc says `MainStopAll` is "used for Again command"; "Play again" goes through
  `Restart` with `MainStopPrev`, and `StartWaiting`'s `MainStopAll` stops nothing. `AudioPlaybackLibrary.vb:939`.
  Reading, Claus.
- `PlayerActionCollection.CanAffectStructure` and `CanAffectTriggers` answer False for a change without a property
  (an item replaced with `Items(i) = x`, `ResetItem`): the structure is not arranged and no snapshot is taken. No
  code replaces items today. `PlayerActionCollection.vb` (`Notifications checkers`). Reading, Claus.
- The effect rows below a disabled or deleted track act on the track above it: the structure attaches a main-line
  effect row to the previous main producer (targets, "Last producer" reference) and, since the parallel fix, gives
  the parallels below it to the action above as well. In the example, disabling only "Love letters" makes "Fade
  effect" and "Pan effect" start with "Flute music" and fade and pan it; with manual rows "Next" lands on them.
  Should a disabled (deleted) track take its effect rows with it? Needs the user. `PlaylistStructureLibrary.vb`
  (`ArrangeMainAction`, `SetEffectTargets`); pinned as it is by `DisabledTrack_EffectRowsBelow_ActOnTrackAboveAndAreNext`
  and `DeletedTrack_NextGivenForIt_StartsTheNextTheEditShows`. Reading, Claus.
- When the track whose parallels are on offer is deleted and "Next" becomes an effect row (now attached to the track
  above), only the global parallels are offered until the next main start: the offer reads the parallels of "Next",
  and an effect row owns none. `AudioPlaybackLibrary.OfferParallels`. Reading, Claus.
- The two outputs of one source may take a volume step one buffer apart: each link's `LinkWriter` takes its
  coefficients under its own lock at its own `Write` (`AudioChannelLibrary/Sample providers/LinkWriter.vb`, since the
  output mixer one read for all links, but the writers still latch one after the other, and the change thread updates
  them one after the other), so an effect tick between them reaches one side a buffer later. Seen once in four runs of smoke
  S12 (rising volume ramp on a centred main): `tB + 7.78 L 0.4344/0.2922 R 0.4062/0.2870`, next line equal peaks
  0.4906, RMS 0.3275 and 0.3128 (`C:\Temp\next-player\output-smoke\round2\full\levels.txt`). One effect step
  (about 0.6 dB) on one side for part of a second: probably inaudible; whether the panning effect shows the same is
  not measured. S12 allows one step on its ramps. Run 2026-12-26, Steve.
- A main start that fails still stops the track before it: with "Love letters" missing, "Next" on it ends "Flute
  music" and the hall is silent until the operator presses "Next" again ("Now: No action"). Keeping the previous track
  (or saying in the message line that it was stopped) would leave the operator time to react. Run 2026-12-26
  (live-run round 1 and 2, S3), Vibeke.
- A starting file waits for every cue of its batch: `AudioManager.ApplyActions` starts the non-producers between the
  producers' prepare and start (so effects apply at once), and a slide cue opens PowerPoint synchronously on the UI
  thread (`PlayerActionPowerPoint.Start` -> `OpenApplication`): the sound of a track whose slide starts with it is late
  by as long as PowerPoint takes. `PlayerActions/Audio manager/AudioManager.vb:747-766`. Reading (start-position
  defect), Claus.
- An added, dropped or replaced file never gets its file time: those paths call `AfterLoad(String.Empty)`, and
  `FileUtility.RelPathToAbsolute` returns at once for an empty root (`Common/NET Utility/FileUtility.vb:26`) without
  the time, so `FileTimestamp` becomes `Date.MinValue` (saved so) and the next load measures duration and true peak
  again (the time now differs). Found when two tests of the editor's ceiling failed with an empty root (2026-12-31),
  Claus.


## Audio output, channels and 3D

The entries of Rene's review of the audio part (2026-12-24) are fixed on `feature/review-fixes`; the first
three entries below are design notes that stay, by design, not changed:

- Links are not sample-aligned: each link is its own device stream and reader, so after a start or a seek the
  outputs of one logical channel may be up to one buffer period apart. By design, not changed. `NAudioPlayer.vb`.
  Reasoning, not measured; Rene. Since the output mixer's stage 2 every output type is aligned inside one device (one
  input per device, measured to the frame on Wave Out, DirectSound and WASAPI); devices still drift apart.
- Output mixer stage 2, left open (Claus, 2026-12-29): outputs on Wave Out device -1 (the default) and on the device
  number of the same endpoint get two hosts, two streams that Windows mixes, not sample-aligned
  (`WaveOutAudioInterface.GetDeviceKey`; the same for DirectSound's empty GUID); a default device changed during a show
  keeps the open hosts on the old endpoint until the show ends (`OutputDeviceHosts.Refresh` renews kept hosts only
  between shows); `OutputWarmUp` requests a `Refresh` on every storage change, which during playback means every
  500 ms (cheap: a lock and a list copy). Reading. A host already opening when the show starts (a test tone's) is not
  among the show-start opens, so the first show sound does not wait for it (`OutputDeviceHosts.GetOrCreateHost`,
  Telma). WASAPI and DirectSound outputs take the endpoint's channel count at load: an output whose `DeviceChannel` is
  above it (a playlist from a machine with more channels) plays nothing and no message says why
  (`DeviceInput.AddToMix`); `CheckDevice` could report it (Telma, reading).
- Output mixer stage 1, left open (Claus, 2026-12-29): a hosted file cannot be played again after `NAudioPlayer.Stop` (the
  input ends after the fade; no caller does it, `PlayerActionFile` disposes after `Stop`); a seek of a hosted file
  jumps without a fade, as on the old path (`DeviceInput.ApplySeek`);
  `IsDeviceInUse` is set only on the outputs of the environment current when the host opens or closes
  (`OutputDeviceHosts.SetDeviceInUse`).
- Stereo to one output at centre sums to 1.414 (constant-power panning of both channels into one speaker). By
  design, not changed; pinned by the panning tests. `SoundPositionUtility.vb`. Rene.
- The 2D panning law loses level away from the centre: a mono file on one output gets 1.0 at balance 0 and 0.5
  at -1 / 1 (-6 dB); on two outputs (X -1 and 1) 0.7071 per output at the centre, 0.7071 on one output at full
  right (-3 dB of power); on four outputs the power drops by 4.3 dB. A left-to-right panning effect dips at both
  ends. By design, not changed (user, 2026-12-25): the first factor (the file's panning model applied to `|P| / 2`,
  on top of the speaker factor) emulates moving the sound to the sides from a central output; a stereo file loses
  the same level, its image moves as a whole. `AudioChannelLibrary/Panning/PanningCoefficientGenerator.vb:46-49`.
  Throw-away measurement test, Claus.
- The room division of the position editor ("Channel to show the room division",
  `NextPlayer/Windows/AudioPositionEditorWindow.xaml` combo box, `AudioPositionEditorControl.vb` `ShowDivision`)
  shows the triangles of `Room3DFlattenedLayouter`, which 3D playback no longer uses (distance-based panning):
  misleading. The layouters (`RoomDivisionLibrary`: `Room3DFlattenedLayouter`, `Room2DLayouter`, `Room3DLayouter`,
  `RoomLayouterOld`, MIConvexHull) now serve only that view and their tests; `AudioEnvironmentStorage.SetRoom` still
  triangulates per logical channel, and `PositionCoefficientGeneratorFactory` takes only `GetLayouter(..).Room`.
  Decide whether the view goes (then the layouters, their tests and the room handed to the factory directly) or
  shows something of the new model (the gains over the floor). Reading, Claus.
- The setters of `Room3D` let NaN through (`If value < 0` and `Math.Max` / `Math.Min` keep it): a hand-edited `.tpl`
  with `<StereoWidth>NaN</StereoWidth>` or `<DistanceFalloff>NaN</DistanceFalloff>` would give NaN gains (silence or
  noise) in 3D. Only by editing the file. `Common/Positioning/3D/Room3D/Room3D.vb` (all size setters). Reading,
  Claus.
- Whether an edit of the room in the position editor (stereo width, distance fall-off, walls) reaches a file that is
  playing at once depends on the environment raising `PropertyChanged` for it (`NAudioPlayer.AudioConfigChangedHandler`
  rebuilds the factory); not checked. At the latest the file's next start or position change uses it. Reading, Claus.
- Resume during a cross-fade stalled once: after `Playback resumed: 4 action(s).` (12:26:31.384) the right output
  read a few samples (peak 0.1425 in the line at + 0.04 s), then neither output read anything for 1.06 s, then both
  went on from about where they stood (left 0.3875 before the pause, 0.365 at + 1.36 s). The "Resume playback"
  press took 3.8 s to reach the player (2 s for the other presses of that run, unlocked desktop), so the player's
  threads may have been held up; nothing in the log. Seen once in five passes (build of 12:13:51); smoke S23 now
  fails on such a break ("sound without a break"). `NAudioPlayer.vb:692` (`Play` on every output in turn).
  `C:\Temp\next-player\output-smoke\round5\final-b2\levels2.txt` lines 277 to 281, Steve.
  Claus (2026-12-27, reading, not reproduced): the level log itself has no line for 1.06 s, so the thread that
  writes it was held, most likely the UI thread: on resume each file's `Start` waited in `Execute` (the position
  set) for its player thread, which was restarting paused Wave Out devices (`waveOutRestart`), and the effects of a
  cross-fade wait the same way. Since the pause fix the devices are never paused (the outputs fade and keep reading
  silence) and a resume sets no position, so this path is gone; effects still `Execute` on the UI thread (entry
  below). Watch S23 for it.
- A seek during playback moves the readers at once (`NAudioPlayer.SetPositionUnsafe`): the waveform jumps, a click
  like the cut of a pause. Not changed. Recommendation: fade out (the provider's `Pause`), move the readers while
  the output is silent, fade in. `NextPlayer/Audio/NAudioPlayer.vb` (`Position` setter). Reading, Claus.
- Abrupt cuts left: a file started again while its player is still open (`PrepareStartAt` reuses the player,
  `OpenUnsafe` closes its outputs at once) and a new voice-feedback phrase (`PlayUnsafe`) cut what plays without a
  fade. Rare; `NAudioPlayer.vb` `OpenUnsafe` / `PlayUnsafe`. Reading, Claus.
- Effects still call the player's `Execute` on the UI thread (`PlayerActionFile.SetEffectivePlayerParameters`): an
  effect row that starts with its track waits there until the track's output has opened (0.1 to 0.9 s on the first
  start of a process; the warm-up shortens it). A queued variant of `IAudioPlayer.Execute` would remove the wait.
  Reading, Claus.
- A numbered parallel pressed while paused starts again from its start point (not where it was paused) while the
  rest stays paused, and "Resume" does not resume it again (`PlayStopParallelCommandExecuted`; pinned by
  `PlayParallel_PausedParallel_StartsAgainPauseKept`). By design, not changed (user, 2026-12-27: restarting is
  fine). Wendy.
- An environment saved without outputs loads with the default outputs again: the file cannot tell it from a new
  environment (no marker, by the "no other format change" rule). `AudioEnvironmentStorage.vb` `AfterLoad`. Reading,
  Claus, 2026-12-29.
- A Wave Out output whose named device is missing plays on whatever device has its number now (reported once in the
  message list); silence instead is a user decision. `WaveOutAudioInterface.vb` `CheckDevice`. Claus.
- Runs with real devices, never done: a Wave Out device unplugged or switched while the player runs (lists follow,
  the device name resolves), the WASAPI and ASIO device boxes, layout import, a WASAPI, DirectSound or ASIO output
  playing on a saved device, a released Windows build (this machine is an Insider build). `audio-configuration-review.md`,
  `wasapi-crash.md` (Verification); the output mixer's listening checks are in `output-mixer.md`.
- 3D distance panning not heard on real outputs: the 12 dB default fall-off, the 0.2 blur, the 1 m transition and the
  delays from the source; the position editor's new rows not looked at in a run. `distance-based-panning.md`.
- No warning for a text channel without outputs or links (audio only, by decision 1's wording). Claus.
- `ChannelCollection.Channel` uses `SingleOrDefault`: two outputs with one number (an imported layout file, a hand
  edit) throw, also on the player thread. `ChannelCollection.vb` `Channel`. Reading, Claus.
- `PlayerActionCollection.Clone` (export, printing) sets `EnvironmentName` on the clone, whose `CurrentEnvironment`
  setter maps the clone's storages in `InterfaceMapper` (and stops the test tones): after an export the player may
  use the clone's outputs. `PlayerActionCollection.vb` `Clone`, `CurrentEnvironment`. Reading, Claus.
- Renaming an environment to an existing name in "Manage environments" is refused without a word (the box shows the
  old name). `NamedEnvironmentInfo.vb`. Wendy / Donald: a message or a validation mark.
- The text characterisation tests and the audio configuration tests set `InterfaceMapper` globals per test class;
  `PlayerActionCollection.CreateEmpty` in a test maps itself as `IPlaylist`. Harmless today (tests run one at a time).
- Waveform work queued for the previous playlist still runs after a playlist switch and stores its samples and
  figures (and reads its files into the file cache) after `PlaylistCaches.Clear`: the cache size then includes files
  of the old list until the next switch. `NextPlayer/Waveform/WaveformStorage.vb` (`EnqueueTask`, `ClearCache`).
  Reading, Claus.
- The message list has no level: warnings ("Logical channel N 'x' is linked to no output in environment 'y': it
  cannot be heard.", clipping, resampling) go through `IMessageLog.LogAudioError` like errors, are spoken by the voice
  feedback, and are not in the Serilog log. The smoke check S1 accepts the "linked to no output" warning by its
  text (`.claude/tests/ui/run-smoke.ps1`). Reading, Claus.
- The duration measuring and the file format probe open each file separately (`DurationLibrary` through the player
  and the file cache, `AudioFileFormatProbe` from the file header). Could be one probe. Reading, Claus.


## Threading

The proposed cure for most of these is `.claude/tasks/playback-threading.md`; each entry leaves when its step is
built.

- A file whose logical channel no longer exists throws in its prepare (`PlayerActionFile.PrepareStartAt`,
  `mPlaylistAudioConfig.Logical.Channel(Channel)` is Nothing, `ChannelCollection.Channel` returns Nothing for an
  unknown number). The UI can leave such a file: the settings dialog deletes a logical channel without touching the
  files that use it (`AudioOutputEditorControl.DeleteLogicalCommandOverride`), and a playlist made with another
  environment keeps its channel numbers. Since N2 the start is passed over with "Playback operation failed"; it
  should say which channel is missing (or fall back to channel 1). Reading, Claus.
- Overloads and constructors only tests call: `PlaylistStructureLibrary.GetFirstAction(IEnumerable(Of
  IPlayerAction))`, `AudioPlaybackLibrary.SetPlaylist(IReadOnlyList(Of IPlayerAction))`, `PlaybackStatus.New()`,
  `NotificationCollection.New(status)` (and `TriggerReference.New(act)` behind it): they read the items on the
  calling thread. Moving their tests to the snapshot path touches about 100 tests (`NotificationCollectionTest`,
  `AudioPlaybackLibraryTriggerTest`, the old `IPlayerAction` lists). Karen, Claus.
- `PlayerTests/AudioLib helpers/TestAction.vb`: the guarded properties have backing fields but no property regions
  (conventions). Karen.

- A late end of the previous run can remove the handlers of a restarted item (removed on the player's thread,
  `AudioManager.EndReachedHandler`; added on the UI thread, `WatchProducer`): its end is never reported and it
  stays active. Only when restarted in the instant it ends by itself. Reading, Rene.
- `AppConfiguration.CurrentPlaylistPropertyChanged` posts `InvalidateProperty(CurrentActionCollectionProperty)` for
  every property change of the playlist; the value is the same instance, so it raises nothing (the playlist
  bindings follow the playlist's own `PropertyChanged`). Its list events no longer reach it.
  `NextPlayer/Configuration/AppConfiguration.vb:602`. Reading, Claus.
- `BackgroundWorkerPool.Worker` removes a finished item from its duplicate list with `mWorkItemList.TryTake(workItem)`
  (`Common/NET Utility/BackgroundWorkerPool.vb:152`, `:157`): `ConcurrentBag.TryTake` takes ANY item and overwrites
  `workItem` with it, so the list can lose a still queued request (a duplicate of it is then queued again) and keep
  the finished one (a new request for it is dropped as a duplicate). Affects every pool with a dedupe comparer (format
  probe, duration, waveforms, true peaks). Reading, Claus.


## UI

- "Devices only" in the Audio output table needs about 1 DIP more than a 480 window gives while the vertical scroll
  bar shows (six outputs, a "Default windows device" name; the number column is squeezed from 31 to 29). The switch
  rule only decides between links and devices, so nothing hides it. Off-screen render
  (`C:\Temp\next-player\channel-link-matrix\round5\renders\scroll-devices-480.png`), Wendy.
- A right click on a playing waveform sets the control's `Value` to 0 without seeking
  (`PositionedRangeBase.RightButtonPressed`, overridable now; `PlayPositionControl` does not override it). Reading,
  Anna.
- `PositionedRangeBase` captures the mouse only when a subclass asks for it (`CapturesMouseOnDrag`, the "play from
  here" lane): on the waveforms, the volume and the balance bars a drag still ends when the pointer leaves the
  control. Reading, Anna and Wendy.
- `PositionedRangeBase.ShowElementTooltip` (`WpfResources/Controls/PositionedRangeBase.vb:349`) throws a
  `NullReferenceException` when the event's `OriginalSource` is not a `FrameworkElement` (a `ContentElement`).
  Reading, Wendy.
- The waveform tool tip (`PlayPositionWaveformStyle`, `NextPlayer/Skins/PlayPositionControl.xaml:145`) formats the
  output of `MillisecondsToTimeSpanConverter`, which inside a `MultiBinding` probably returns a string already
  (`mm:ss.fff`), so the `mm\\:ss` format is ignored. Reading, not checked in a run, Wendy.
- The editor command handlers take `Playlist.SelectedItem` instead of the command parameter (only
  `ReplaceFileCommandExecuted` and the mark commands read the parameter). Reading, Anna.
- A modal dialog blocks a normal close of the main window. Seen with `player.ps1 stop`.
- A phrase used by two enabled voice commands stops voice control as a whole: `PrepareGrammar` adds every phrase to
  a dictionary, the second `Add` throws, the message list shows "Error when preparing voice recognition: An item with
  the same key has already been added." and no grammar is loaded (an earlier one stays). Since the pause's default is
  "Pause; Stop", a user whose stored pause phrase is the old default "Stop" gets "Pause; Stop"; if another command of
  theirs already answers to "Pause", voice control fails after the update. The settings tab does not check for
  repeats. `VoiceControlLibrary/Speech recognition/SpeechRecognitionControl.vb` (`PrepareGrammar`). Reading, Claus.
- The voice command "Cancel dialog" (`CancelWindowCommand`) is passed by the main window to the dialog opened last,
  but only the settings window handles it: with About or print open it does nothing ("Close dialog" closes them).
  `NextPlayer/Windows/AboutWindow.xaml:25`, `PrintListWindow.xaml:21`. Reading, Wendy.
- A damaged `user.config` (cut off, as a power cut while saving can leave it) stops the player at start
  (`AppConfiguration`'s type initializer): the box names the XML error ("Name cannot begin with the '<' character
  ... Line 9") but not the file, which only the log names. Offer to rename the file and start with the defaults?
  `NextPlayer/Application.xaml.vb` (`UnhandledDispatcherException`). Run (copy run with a cut `user.config`), Wendy.
- Closing the player with a playlist that has no file and unexpected errors in the session: the queued "Save As"
  dialog (`SaveSilentlyOrAsk`) opens inside the message loop of the closing note, over it. Both work; the order is
  odd. `NextPlayer/Windows/PlayerWindow.xaml.vb` (`OnWindowClosing`). Reading, Wendy.
- The volume keys ("Volume up / down", `VolumeUpCommandExecuted` / `VolumeDownCommandExecuted`) add or subtract
  `VolumeStep` (0.05) without limits: "down" at 0.02 saves -0.03, "up" goes past 1; the bar shows 0..1 only.
  `NextPlayer/Windows/PlayerWindow.xaml.vb:1327-1345`. Reading, Claus.
- After "Follow: Producer" is unchecked the editor keeps the producer; clicking the row that is already selected
  does not bring it into the editor, so a selected row and another action in the editor are shown together. "Reset
  the list" sets the Follow switches back to the default (`PlayerWindow.xaml.vb:1461`). Run, Vibeke.
- The message list repeats "Voice recognition stopped." and "Presentation is not opened." after the settings
  dialog closes and after a delete: noise for the operator. Run, Vibeke.
- Image buttons without `AutomationProperties.Name` are named `System.Windows.Media.DrawingImage` in the UI
  Automation tree (what a screen reader says): the toolbar above the playlist, "Move selected action up / down",
  "Remove selected action", the transport buttons. Their tool tips (help text) are right; the add bar's group
  buttons carry names. `NextPlayer/Windows/PlayerWindow.xaml`. Run (`player.ps1 tree`), Wendy.
- Combo box items without a readable name: the output device selector says `AudioChannelLibrary.WaveOutInterfaceInfo`,
  the environment selector ends with `System.Windows.Controls.ComboBoxItem` and two `WpfResources.NamedCommand`
  (UI Automation names, i.e. what a screen reader says). Run, Vibeke.
- The delay field of a cross-fade item carries the tool tip "Cross fade duration", but it is the start delay
  (`DelayBefore`, shown as "Start + 00:07" in the row). Run, Vibeke.
- The message list drops a line equal to the one before it (`MessageLogControl.AddTextMessage`, `mLastLine`,
  `WpfResources/Controls/MessageLogControl.vb:511`): "Storm: playing from the mark at 01:45." shows once for a
  scene repeated from the same mark, until another line comes in. Reading, Claus; confirmed in a run (Space, then
  Enter on "Flute music" from 00:50: one line), Vibeke.
- The message list always shows its horizontal scroll bar (`ScrollViewer.HorizontalScrollBarVisibility="Visible"`,
  `NextPlayer/Skins/MessageLogControl.xaml:154`): at its smallest height (80 DIP, when it gives way to the editor of
  a file in a low window) only about two lines are left. Run 2026-12-23 (`play-from-here-mark\round5\07-*`), Wendy.
- `AppConfiguration.ReferenceIconOpacity` is no longer read: the reference icons of the playlist are drawn at full
  strength (skin streamlining). The property is still saved in the user settings and its getter returns
  `CInt(GetValue(...))`, i.e. 0 or 1. It can go (Claus). `NextPlayer/Configuration/AppConfiguration.vb:128-150`.
  Wendy.
- A skin file loaded at start-up reports its ignored attributes to nobody: `LoadSkinFromAppConfig` runs in the
  constructor of `AppConfiguration.Instance`, before `PlayerWindow` registers the `IMessageLog`
  (`PlayerWindow.xaml.vb:498`); only a skin chosen later in the settings dialog lists them in the message list.
  `NextPlayer/Configuration/AppConfiguration.vb:938`. Reading, Wendy.
- The 12 px effect buttons on a file row (`EffectListControl.xaml`) use the playing template of the large parallel
  button scaled down: band, gap and cut are below a pixel each, the digit unreadable (off-screen
  `C:\Temp\next-player\skin-streamline\round3\*-controls.png`, last two buttons). The design wanted "a ring in the
  playing colour around the dot" without the gap; needs its own small template. `NextPlayer/Skins/Buttons.xaml`
  (`ParallelPlayingEffectTemplate`). Wendy.
- A text action with "Scroll" and "Hide" on and a hide time of 0 hides the text at the first tick of its timer,
  although the tool tip says "Hide the text after this period (0 means 'forever')"; without "Scroll" a 0 keeps it
  shown. `PlayerActions/Data models/PlayerActionText.vb:287, 366`. Reading, not run, Donald.
- Voice command descriptions (second column, shown in the "Voice control" tab): `CoordinateZDownCommand` /
  `CoordinateZUpCommand` say "Move the sound location up" / "down" for the phrases "Position down" / "Position up",
  and the Y pair reads "forward" for `YDown` while the position editor calls +Y "In front".
  `Common/Voice commands/CommandList.vb:36-41`. Which direction is meant needs Claus; the phrases (third column) are
  recognised and stay. Reading, Donald.
- Loading the playlist at start-up blocks the UI thread for 5 to 20 s on this machine (the window does not answer,
  Windows may mark it "Not responding"); the window now shows the empty player in the skin's colours meanwhile.
  `NextPlayer/Windows/PlayerWindow.xaml.vb` (`LoadStartPlaylist`, `LoadPlaylist`). Start-up capture of task
  window-frame-and-startup, Wendy.
- The volume effect's graph (row and editor) draws a slope from 0 up to a first point that is not at time 0, while
  the engine holds the first point's value from the start. The panning graph holds it
  (`PointsToPathConverter.HoldsFirstValue`); the volume graph was left as it was.
  `WpfResources/Value converters/PointsToPathConverter.vb:88`. Reading, Anna; Wendy.
- In the "Black and white" skin the lines over the played part of an effect graph (panning centre line, stop bar,
  both `GraphicsMarkBrush`) are white on the white played part (`EffectPlainBrush`); on the grey area (#808080) they
  show. Not rendered since the skin streamlining. `NextPlayer/Skins/PointListEditor.xaml:155`, `:162-164`, `:195`.
  Wendy.
- The export window opens at 300 x 300 DIP with a large empty area above the "Export..." button
  (`NextPlayer/Windows/ExportListWindow.xaml:9`); the manual's picture (6.2) shows it so. Donald.
- A paused track is not marked as paused: its row and the "Now" panel lose the play triangle and look like an idle
  row with a position; only the frozen clock and the enabled "Resume" tell. The status bar says "Triggers: 0" during
  the pause although a trigger waits ("Triggers: 1 Next: ..." again after "Resume"). Run 2026-12-26 (live-run
  `S2a-paused.png`), Vibeke.
- The editor shows the stored volume and balance (90 % / 70 % for "Love letters") while its effects drive the
  sound; the effective volume is only in the row's small bar, the effective balance of a file nowhere (only the
  panning effect's own row shows its value). Run 2026-12-26 (live-run S1, `S1b-indicators.png`), Vibeke.
- The editor of a cross-fade item shows no start type: "Undiscovered creature" in the example keeps
  `TimedFromStart` and starts by itself 7 s after the track before it, and neither its editor nor a control lets
  the operator see or change that (its delay field doubles as the fade length). Run 2026-12-26, Vibeke.
- A missing file is reported in two wordings: at load "Cannot open as audio file '<full path>'" (cut off at the
  message list's width), at the start "File not found: <name>". Its round parallel button stays enabled. Run
  2026-12-26 (live-run S3), Vibeke.
- The add bar's flyouts do not open by UI Automation while the desktop is locked (invoking the group buttons does
  nothing after the lock); unlocked they open. Whether an inactive, unlocked window refuses too is not known. Opened
  by UI Automation, two flyouts can be open at once (nothing closes the first). Run 2026-12-25 23:58, Vibeke.
- The round button beside the editor's volume bar (set to maximum) has no help text in UI Automation; the duration
  text of an effect row ("Bounce") has no tool tip while those of the files have. Run (`tree`), Vibeke.
- Log wording: "Trigger 'X' activated because 'Love letters' position is between 1650 and 1650" gives the playlist
  clock, not the named track's position (`NotificationCollection.vb:210`). Run 2026-12-26, Vibeke. On 1f022da some
  of these lines carry raw doubles: "between 113.785499999998 and 735.4254, must be 500", "between 4991.2419 and
  5099.3012" (live-run round 2).
- A disabled parallel button says nothing about when it will be offered: all carry the tip "Press to start / stop".
  In the example "2" and "3" are grey until "Love letters" plays, right under the comments "Press 2 to play...";
  before the start the buttons of the next track are offered (in a copy where "Flute music" owns them, 2 and 3 are
  enabled before the start). A tip such as "Offered while 'Love letters' plays" would explain it. Run 2026-12-26
  (live-run round 2, S5), Vibeke.
- The balance of a file can be changed through UI Automation neither by its bar (`BalanceControl` has no automation
  peer) nor by its number field (a collapsed `TextBox` that commits on losing the focus, opened by a mouse-up), and
  "Panning left / right" have no key or button (voice only): the balance limits are not testable in a scripted run.
  Reading and run (live-run round 2), Vibeke.
- UI Automation calls make the player the foreground window on an unlocked desktop: Toggle of "Follow: Producer"
  (`FollowActionTypeChanged` calls `SetPlaylistInFocus`, `NextPlayer/Windows/PlayerWindow.xaml.vb:363`), the 1 px
  resize of `Save-FreshShot` (TransformPattern), a ScrollPattern scroll of the editor and some row selections. Once
  it has the foreground, a `SetForegroundWindow` back from a script fails while the script runs (the player had it
  for 5 s at a time). So `Set-Check`, `Save-FreshShot` and `Load-Skin` (`smoke-lib.ps1`,
  `skills/player-screenshots/shot-lib.ps1`) are not safe while the user types. Run 2026-12-27 (skin-streamline-live
  round 1), Vibeke.
- The level bar of the physical channel window is not in the UI Automation tree (`LevelBarControl` has no automation
  peer, `WpfResources/Controls/LevelBarControl.vb:8`): its `AutomationProperties.Name` "Output level" and the
  `ItemStatus` "Player silent; device ..." (`AudioChannelEditorWindow.xaml:26-28`) reach neither scripts nor screen
  readers. Idle, the two read-outs are empty text: nothing says "silent". Run 2026-12-27, Vibeke.
- The add mark (the line where an add lands) is not scrolled into view when its gap is out of view, and its heads are
  half clipped at the very top and bottom of the list. `PlaylistControl.AddMarkIndex`, `PART_AddMarkHost`
  (`NextPlayer/Skins/PlaylistControl.xaml`). `add-bar.md` (Known), Wendy.
- "Black and white": an inverted toggle decides its look when it is toggled or laid out, not when the skin colours
  change in place: after loading a skin or editing a colour, a toggle shown at that moment keeps its look until it is
  toggled or the editor is rebuilt (`ColorsAlikeConverter` binding on `InvertedContent.Tag`, `Skins/Buttons.xaml`).
  `black-and-white-toggle-buttons.md` (Known limits), Wendy.
- Skin editor: the swatches have no captions any more (Back / Frame / Colour): a row with three swatches is read by
  position only, its tool tip sits on the grid around the swatch. The colour pop-up does not name what it edits, and
  for the lower rows it opens upwards over the row names. The frame of "Secondary buttons" also frames the mark
  buttons, the "Now" / "Next" arrows and "Clear message log"; the row "Buttons of the marks" does not say so. Run
  2026-12-27 (`skin-streamline-live\round1\rainbow-E-secframe-*`), Vibeke.
- Volume wedge of a playlist row: in Rainbow its fill is the file colour `#FF000000` (`Rainbow.tps:53`) on the row's
  `#FF282828`, the level cannot be read; in "Black and white" the wedge of the next item is white on its white back.
  Run 2026-12-27 (`crop-rainbow-rows.png`, `crop-bw-rows.png`), Vibeke.
- "Play from here" mark: a click on the lane sets the mark and "Remove mark" removes it without a line in the message
  list, while the button and Ctrl+M write one. Run 2026-12-27 (lane by RangeValue), Vibeke.
- UI Automation names show type names: rows `PanningAutomation 'Pan effect'`, `PowerPoint '...' SetByIndex 2`, device
  items `AudioChannelLibrary.WaveOutInterfaceInfo`, image buttons `System.Windows.Media.DrawingImage`; the skin
  editor's samples are exposed as working buttons ("1", "Press to start / stop"). Run 2026-12-27, Vibeke.


- A file dropped on the middle band of a playlist row, before either drop mark appears, is inserted before that row
  with no mark shown. `WpfResources/Controls/PlaylistControl.vb:209-218, 329-346`. Read, not tried; Anna.
- The drop mark of the playlist takes 2 px of layout height, so the rows shift while dragging.
  `NextPlayer/Skins/PlaylistControl.xaml:486-511`. Read; Anna.
- The colour swatches of the skin editor (the toolkit's `PART_ColorPickerToggleButton`) have no tool tip of their
  own: "Back: #FF282828" sits on the grid around them, so UI Automation reports an empty help text and scripts find
  a swatch only by its index. `WpfTemplates/Skins/SkinEditorControl.xaml` (`ColorEditorTemplate`, `Grid.ToolTip`).
  Run 2026-12-26 (skin preview round 2), Wendy.
- Skin colours of the main window: Anna's design (`C:\Temp\next-player\skin-streamline\round1\design.md`, five
  rules, schemes A and B, seven decisions for the user) covers the entries above about "Black and white" (playing
  parallel button, next row, effect graphs), Rainbow's point colour, the pressed setting toggle, the framed toggles
  after a skin load, the reference icon that looks disabled and the disabled number field. Found while taking the
  inventory (reading, and the screenshot `C:\Temp\next-player\bw-toggles\round1\after\dark-01-file-main.png`; Anna,
  2026-12-26):
  - The playing / next mark of a row is drawn over the line type icon, which shows behind it (both in row 0,
    column 0). `NextPlayer/Skins/ActionStatusIndicator.xaml:68-104`.
  - `IconOutlinePen` has no thickness, so the outline of the playing, next, stop and mark images is 1/100 of the
    image (0.16 px at 16 px): the images have no visible edge. `NextPlayer/Skins/Graphics.xaml:20`.
  - "Clear message log" draws its cross with the pen of the playlist icons (the main button colour) on a square
    button; the other square buttons use `ActionButtonImagePen`. `NextPlayer/Skins/Graphics.xaml:1171`,
    `NextPlayer/Skins/MessageLogControl.xaml:154`.
  - `FileErrorImage` and `ErrorPen` are used nowhere; a file that failed to load is told only by the colour and
    weight of its name, which in "Black and white" is the look of a manual item. `NextPlayer/Skins/Graphics.xaml:37,
    408`, `NextPlayer/Skins/PlaylistControl.xaml:186`.
  - The name of a failed file keeps the attention colour on the next and the selected item (`FailedTextStyle` is
    not `PlaylistTextStyle`): 1.82 on the next item in DarkSkin. `NextPlayer/Skins/Texts.xaml:38`.
- An inactive numbered parallel button keeps the tool tip "Press to start / stop" although pressing it does
  nothing (`NextPlayer/Skins/Buttons.xaml`, `ParallelPlayFileButtonStyle`). Reading, Wendy.
- "Black and white", "next" row: the graph line of a panning effect row is white on white. Render
  `C:\Temp\next-player\paused-button\round1\after\bw-rows-PanningEffect-reference-on.png`, Wendy.
- The manual is to be reworked as a whole later (user, 2026-12-25); until then it is not kept in step. Known gaps:
  4.5 / 4.6 name the operations Multiply, Shift, Chain shift and show their pictures (now Apply to original / Apply
  on top with the layer images), the quoted hint sentences in 4.6 (now a warning mark beside "Effect settings" whose
  text says "not affected"), 4.4 has no "(Default)" on the panning bullet,
  3.3 does not describe the add bar's groups and places, 6.3.2 "Audio libraries" describes the removed Media Player
  mode and its switch (NAudio is the only player), 6.3.8 quotes the playlist setting "Update slides" with an "update
  interval" (now the check box "Refresh the shown slide" with its "Interval" in minutes on the same row).
- The settings dialog's tabs scroll (`ScrollViewerAutoStyle`), but their number fields take the mouse wheel whenever
  the pointer is over them (`MouseWheelActiveTrigger` `MouseOver` in `IntegerUpDownStyle` / `SingleUpDownStyle`,
  `NextPlayer/Skins/NumericUpDown.xaml:163`, `:173`): scrolling a tab past a field may change its value. The position
  editor's fields take the wheel only after a click into them (`FocusedMouseOver`). Not tried with a real mouse. Wendy.
- The position editor's hint "Rotate RC, move S+RC, zoom wheel" under the 3D view is cut at the default width (the
  row is a `UniformGrid` with the division combo, each gets half of the left column; about 410 DIP needed),
  `NextPlayer/Windows/AudioPositionEditorWindow.xaml` (the bottom `UniformGrid` of `LowerEditor`). Seen in the
  off-screen renders, Wendy.

## Manual

What the manual (`NextPlayer/Resources/LocalHelp.rtf`) says and could not be checked in the update of 2026-12-25
(Donald; UI Automation run with `-Copy`, no PowerPoint, no playback):

- 4.10 Auto follow: "The flags are cleared upon manual selection of an item in the list" (see the "Follow" entry
  under UI: unchecking keeps the producer in the editor).
- 4.4: "Set the volume to the maximum ... The maximum sample value ... is shown in the tooltip".
- The keys: the manual names MediaPlayPause and MediaStop for "Stop"; now "Stop" is "Pause" (S, voice "Pause; Stop"),
  MediaPlayPause pauses or resumes, MediaStop resets the playlist, "Resume" continues the parallels too, and the reset
  ends the slide show. Claus.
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
- The pictures pic006, pic109 and pic111 show the old system window frame (the windows have the skin's own frame
  since `window-frame-and-startup.md`). Donald.


## Tests and code hygiene

- No test loads a `.tpl`: the file format has no guard in the suite. Rene.
- `PlayerTests/Audio tests/AudioLibraryTest.vb` and `AudioManagerTest.vb` are `<None Include>`: not compiled and
  stale against the API. Delete or revive. Telma, Rene.
- Typo "THe" in doc comments (`AudioPlaybackLibrary.vb`, `ISoundProducer.vb`, `NotificationInfo.vb`,
  `TriggerReference.vb`); doc comments that contradict the code and block guard clauses in the trigger files were
  not all corrected (Karen's pass of 2026-12-23).
- `PlayerActionCollection.ArrangeStructure` ignores `data.GlobalParallelCount` and `data.MaxActions`. Karen.
- `PlayerActionFile.Stop` tests `intendedResume And mPlayer IsNot Nothing` (`And` on Booleans), and
  `CommandMessages.StartPassive` (with its text in `WpfResources/Controls/MessageLogControl.vb:465`) is no longer
  used since "Next" does nothing without a next action. Reading, Claus.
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
- `player.ps1 shot` of a window resized by UI Automation on a monitor with scaling returns a cropped picture (800 x
  752 of a 1000 x 940 window): the size is read DPI-unaware, the window is printed in physical pixels.
  `.claude/scripts/player.ps1` (`shot`). Run 2026-12-25, Donald.
- The four `*InterfaceInfo.vb` classes (`AudioChannelLibrary/Audio interfaces/`) still pass the property name as
  `NameOf(...)` to `SetField` instead of the lambda form `Function() X` the conventions ask for. Reading, Karen and
  Claus.
- `Speak_David` and `Speak_Mix` compare the exact length of the synthesized audio, which depends on the voices
  installed; `Speak_Mix` needs a Russian voice for its Cyrillic words (a hosted runner has none: 199718 bytes
  instead of 415274). They could report inconclusive when a voice is missing. CI leaves `Speak_Mix` out.
  `VoiceControlLibraryTests/SpeechSynthesizerTests.cs:52, 77`. CI run 2026-12-24, Steve.
- Smoke S2 takes 33 to 45 s only while the desktop is locked: every UI Automation pattern call into the player
  (Invoke, Select, Expand, Collapse) then takes about 2.0 s (0.1 to 0.4 s unlocked; property reads and `FindAll`
  stay fast), and S2 makes about 14 of them. All S2 times since 2026-12-23 follow the lock state (7 to 13 s while
  unlocked, 33 to 45 s while locked); not a regression of the player. The timeouts of S1 and S7 above may have the
  same cause. Timed step by step, run 2026-12-26 (live-run S10b, S10d), Vibeke.
- The output level read-out shows "0 dB" for a held peak between about -0.5 dB and the full-scale threshold (0.98,
  -0.18 dB) without the full-scale look: `FormatReadOut` rounds to whole dB (`CInt(Math.Round(...))`), so "0 dB"
  appears in two looks. Needs a wording decision ("-0.2 dB", or "-1 dB" below full scale).
  `WpfResources/Controls/LevelBarBallistics.vb:186`; pinned by `LevelBarBallistics_JustBelowThreshold_NotFullScale`.
  Reading, Lars and Wendy.
- `ToggleTextContentTemplate` is no longer used by any style or window since the text switches took
  `FlatToggleTextContentTemplate`; remove it. `NextPlayer/Skins/Buttons.xaml:29`. Reading (search of the sources),
  Wendy.
- `CoordinateEditorControl.CanBeNegative` is set by no row since `Minimum` exists (a negative `Minimum` does the
  same), and its description reads "Coordinate value". `NextPlayer/Settings/CoordinateEditorControl.vb:46-62` and the
  trigger in `CoordinateEditorControl.xaml`. Reading, Wendy.
- After "Load skin from file" with a file that cannot be read the default skin is shown, but `CurrentSkinPath` keeps
  pointing at the bad file. `NextPlayer/Configuration/AppConfiguration.vb:1074`. Reading, Wendy.
- Conventions in the audio configuration path (old code; Karen, read-only pass of 2026-12-28):
  - `WpfResources/Controls/ChannelLinkCell.vb`: two types in one file (`ShowLinkEditorCommandArgs`, `:8`); `And` on
    Booleans (`:83`); a leftover `Debug.Assert` (`:203`); the doc of `DeleteLinkCommandExecuted` says "Add a new
    logical channel" (`:198`).
  - `NextPlayer/Settings/AudioOutputEditorControl.xaml:216,225,231,333` and `ChannelEditorControlBase.xaml:160,167`:
    skin images and `MainTextStyle` by `StaticResource`; the editor templates live in `Settings/*.xaml` and
    `ManageEnvironmentsWindow.xaml:31-130`, not under `Skins/`.
  - `AudioOutputEditorControl.vb:40,69,108`: three "a hack of a sort" comments.
  - `DuplicateChannelNumberException` is promised by `IChannelCollection.vb:68-70` and never thrown; its protected
    constructor throws `NotImplementedException`.
  - `AudioPhysicalChannel.vb:312-315` fields in the `API` region; `:300-302` and `AudioEnvironmentStorage.vb:124-126`
    guard clauses as blocks.
  - The four output interfaces use the string "DevicesUpdated" instead of `NameOf` (`WaveOutAudioInterface.vb:74`,
    `AsioAudioInterface.vb:108`, `DirectSoundAudioInterface.vb:69`, `WasapiAudioInterface.vb:69`); the docs of
    `DeviceList` in the DirectSound and WASAPI ones read "Maximum device number"; " Latency property " regions hold
    auto-properties; `AsioAudioInterface.vb:12` region " Commands ".
  - Region names and docs: `ChannelEnvironmentStorage.vb:13` ("read-only" on a read-write property), empty
    `<returns>` (`:20`, `:60`, `IChannelEnvironmentStorage.vb:20`), " General API " / " Room API " in
    `AudioEnvironmentStorage.vb`, auto-properties in own regions in `PlaylistEnvironmentConfiguration.vb:40-51`,
    "propery" in `ManageEnvironmentsWindow.xaml.vb:49,68,97`, `MouseMoveHander` in
    `AudioPositionEditorControl.vb:311`; missing summaries on `IAudioEnvironmentStorage`, `LogicalChannelBase`,
    `ChannelLinkCollection`, the four `*AudioInterface` classes, `AudioLogicalChannel.PlayTestSound`.
  - `NextPlayer/Environment editor/DataGridTemplateBoundColumn.vb:56-89`: about 30 lines of commented-out code.
  - No UTF-8 BOM: `AudioChannelLinkMapping.vb`, `NamedEnvironmentInfo.vb`, `PlaylistEnvironmentDescription.vb`,
    `Settings/ModelReference.vb`.
  - `NextPlayer/My Project/DesignTimeResources.xaml` is not listed in its project.
- `PlayerActionCollection.LoadFromFile`: `newList.IsLoadingFailed = False` after the `Return` is unreachable.
  `PlayerActions/Collections/PlayerActionCollection.vb:947`. Reading, Claus.
- The view changes of the audio configuration fixes were never reviewed by Wendy: `AudioOutputEditorControl.xaml`
  (WASAPI / ASIO boxes one way + `i:` trigger), `AudioOutputEditorControl.vb` (import, test tone stop on delete),
  `EnvironmentSelector.vb`, `ManageEnvironmentsWindow.xaml.vb`, `NamedEnvironmentInfo.vb`, `SettingsWindow.xaml.vb`
  ("Make a copy"). `audio-configuration-review.md` (end of file).
- CI, not shown by any run: a `pull_request` run, `workflow_dispatch`, a run on `master`; the `.msi` artifact was never
  downloaded or installed; the installer's bootstrapper asks for the .NET Framework 4.6 prerequisite, which is not in
  the runner's `ClickOnce Bootstrapper\Packages` (what devenv said about it is only in the log, which needs a login).
  `ci-pipeline.md` (Open), Steve.
- No smoke scenario for "Create a new playlist" and the recent playlists: load a playlist, then "New"; the list after
  two loads and a restart. `recent-playlists.md`, Vibeke.
- `shot-lib.ps1` `New-PlaylistCopy` copies the working copy of `All features example.tpl`, which may hold the user's
  edits, not the version in HEAD as the smoke test and `settings-tabs.ps1` do (`git show HEAD:...`).
  `.claude/skills/player-screenshots/shot-lib.ps1:74`. Reading, 2026-12-30, Steve.
- Manual gaps: the skin editor (drag a colour to another box, "Set default skin" restores the built-in skin, the
  save question on load and restore), the Light skin. Wendy, Anna.
- A voice command whose routed command cannot execute answers "No item is selected in the playlist, command
  ignored." (`SpeechRecognitionControl.OnSpeechRecognized`, `VoiceMessages.NoItemSelected`): "Load list" or "New list"
  during playback (locked since the recent playlists) gets that wrong reason. Reading, Claus.
- "Create a new playlist" makes `New PlayerActionCollection()` without `AfterLoad` (no name "Unsaved playlist", no
  default channels, environments not applied), while start-up uses `PlayerActionCollection.CreateEmpty()`.
  `NextPlayer/Windows/PlayerWindow.xaml.vb` (`NewPlaylistCommandExecuted`). Reading, Claus.
- `SavePlaylist` renames the file to `.bak` before writing: a write that fails leaves no file under the playlist's
  name, only the `.bak`. `NextPlayer/Windows/PlayerWindow.xaml.vb` (`SavePlaylist`). Reading, Claus.
- The printed voice command list (`Reports/Templates/Action list for voice.rdlc:1831`) appends the range only for
  parallel and item numbers: "Load a recent playlist by its number" shows no "1-N". Reading, Claus.
- `TestAudioEnvironmentStorage` / `ParseLinkMapping` parse volumes, delays and pannings with the current culture: on a
  comma culture "0.8" reads as 8. `PlayerTests/AudioLib helpers/TestAudioEnvironmentStorage.vb:82`,
  `TestUtilities.vb:40`. Reading, Claus.
- Flaky test: `Matches_ButtonFocused_True` failed once in a full run and passed three times alone; it depends on the
  keyboard focus, which another test run or the user at the machine can take. Probably the unidentified single
  failure of 2026-12-28. `PlayerTests/Common tests/OutsideTextKeyGestureTest.vb:43`. Full run of the merged tree.
- Flaky tests: `Duration_OneFile_Error` and `Duration_TwoFile_ErrorOk` failed once in a full run on a busy machine
  (2026-12-30) and passed in the runs before and after: they wait 500 ms for an outcome their test player signals after
  100 ms on a thread of its own, and passed at 375 to 484 ms. That thread also indexes `mOutcomeList(mItemIndex)` after
  its test has moved on: every full run (master too) prints an `Unhandled Exception: ArgumentOutOfRangeException` from
  `TestDurationPlayer` (`PlayerTests/Audio tests/DurationLibraryTest.vb:67`). Full runs of output mixer stage 3, Claus.
- The examples of a test filter and a test name in `.claude/CLAUDE.md` (`FullyQualifiedName~DelayedBuffer`,
  `DelayedBuffer_MaxZero_ReuseBuffers`), `.claude/agents/telma.md:49` and the header of `.claude/scripts/player.ps1`
  name the `DelayedBuffer` tests, which went with the class in output mixer stage 3 (the history tests are
  `InputSource_*`). Claus.
- `player.ps1`'s `Get-PlayerWindows` (`status`, `tree`, `invoke`, `shot -Window`) finds the player by UI
  Automation's walk of the whole desktop (`RootElement.FindAll(Children, ProcessId)`, `.claude/scripts/player.ps1:196`),
  which is as slow as the slowest program on the machine: 2026-12-30 it took 15 to 112 s or timed out (0x80131505)
  with or without a player, while every window alone answered in under 0.9 s; presses of the smoke runner came up to
  94 s late (S7, S23 to S25 lost). The machine was loaded by other sessions (an orphaned Git Bash `find / -name
  mp4edit*` at one full core since 15:36, processor queue 300 to 490). `smoke-lib.ps1` now finds the windows by
  `EnumWindows` on the process id plus `AutomationElement.FromHandle` (S7 then passed in 70 s); `player.ps1` should do
  the same. Run (`output-mixer\round15`, `round16`), Vibeke; for Steve.
- S26 waits only 5 s after the start line for "Started parallel action 'P balance -1'"
  (`.claude/tests/ui/output/output-levels.ps1:134`, `Wait-LogTime`), but that trigger is 3 s on the playlist clock,
  which follows the main's reader: it comes after the show-start wait (up to 1.5 s) plus 3 s of read sound. Round16
  needed 4.75 s; in round17 and round18 (2026-12-30 17:16:58, 17:19:43) the main was still being read 7 s after its
  start (level lines with sound up to the close) when the abort closed the player (`Stop-SmokePlayer` in the
  `finally` of `Start-OutputBlock`, which is the "Keep-awake request released"): the trigger was not lost, the player
  was closed before its time. Wait from the end of the main's sound, or longer. Reading of the runs, Claus; for
  Vibeke and Steve.
- On a starved machine the sound is stretched, and the playlist clock, its triggers and the effects with it: they
  follow the play position of the main / target producer, which is its reader's position
  (`AudioPlaybackLibrary.AdjustPlaybackTime`, `PlayerActionAutomation.UpdatePlayPosition`, both as before the mixer),
  never the tick count or the wall clock. When the device thread is starved the reads come slower than real time
  and what is heard has gaps: the 2.5 s tone of "P balance 0" gave level lines over 2.5 s in round16 but over 4 to
  6 s in round17 / round18; round19's 10 s cross-fade (S22) and S25's fall ran at 50 to 75 %. A level line at full
  RMS every 0.26 s does not prove gapless sound: a line averages whatever was read in its window. Since stage 2 a
  Wave Out output buffers 100 ms in 3 buffers (`WaveOutAudioInterface.Latency` / `NumberOfBuffers`, commit
  7598c50; NAudio's default before: 300 ms in 2). The user chose the priority: the device threads are raised to
  MMCSS "Pro Audio" since 2026-12-30 (`DeviceThreadPriority`). A/B under 64 busy threads on 16 processors
  (`C:\Temp\next-player\output-mixer\round22\starve`, audio read per wall time): WASAPI 50 ms 91 -> 98 %, Wave Out
  100 ms / 3 66 -> 79 % (spread 52 to 96 %), Wave Out 300 ms / 2 95 % plain and 101 % raised. Wave Out's buffer
  completions come through winmm's own threads, which stay at normal priority: the raise alone does not make a
  100 ms Wave Out output sturdy. Open for the user: Wave Out back to 300 ms in 2 buffers (saved per output: a new
  default reaches only files without `Latency`), or WASAPI for shows. `LateTickPlaybackTest` pins that late ticks
  lose no trigger and that effects follow the target. Claus.
- A device is assumed to hold at most two reads (`AudioChannelLibrary/Sample providers/InputSource.vb:218`,
  `IsFadedOut`; `LinkWriter.vb:543`, `GetChangeFrames`), but Wave Out with 3 buffers holds three: a stop can count as
  faded out while the read with the end of the fade is still queued, and a host that closes then (test tone, voice
  feedback) drops it in `waveOutReset`. Not reproduced; a 2-buffer setting avoids it. Found while measuring the
  Wave Out buffer sizes (round 24). Claus.
