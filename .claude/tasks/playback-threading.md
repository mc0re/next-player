# Playback threading

Status: 2027-01-02: steps 0 to 3 built and reviewed (Rene), the review's follow-ups fixed (branch
`feature/playback-threading-step3`); the UI-thread error is survived (decided, built earlier). Left on purpose: the
position update of a tick still writes the play positions (player thread) and an effect's value (worker), see "Step 3
as built"; three review items are in the Backlog. Next: the later clean-ups under "Steps".


## Goal

Playback operations run in the order they were given; the UI thread never waits for the playback library; a
failure is logged and shown in the message list and does not lose the show.


## What is known (Rene, 2026-12-23)

This describes the code before step 1; for what step 1 changed see "Step 1 as built".

Source: `C:\Temp\next-player\triggers-survive-edits\round2\rene-review.md`, part 2. M1 to M8 ran the real
`AudioManager` in a harness (`round2\Verify2Mgr.cs`: thread pool and timer as in production, a pumped
`SynchronizationContext` as the UI thread, stand-in producers, no sound); V scenarios ran the library on one thread.

### Who runs what

- **UI thread:** list edits and `ArrangeStructure` (it owns the items); the `AudioManager` API calls, each queued to
  the pool; `TakePlaylistSnapshot`; the `ProcessActions` lambda (`Stop`, `PrepareStart`, `Start`, the events to the
  window). It also enters the library: `IsPlaying` / `IsActive` / `IsManuallyPaused` (`AudioManager.vb:137-162`,
  asked by every `CanExecute`), `CreateState` (`:435`) and the second half of `Restart` (`:240`, a full `Play`).
- **Thread pool:** every library operation (`StartOperation`, `:376-379`), one work item each, not ordered. The
  timer queues a tick every interval, also while the previous tick runs (`:356-366`). A tick runs
  `UpdatePlayPosition` of every playing action, so automations apply their effect on the pool thread.
- **Library context** (`<Synchronization>`): one caller at a time; no order between queued operations, no
  protection for anything outside the library.
- **Player thread, one per playing file** (`NAudioPlayer.vb:153-171`): open, play, pause, position; `MediaOpened`,
  `MediaEnded`, `MediaFailed`, so `HasDuration`, `Duration`, `IsPlaying`, `PlayPosition`, `EndReached` and their
  list events. `Execute` is a blocking `Dispatcher.Invoke` that swallows exceptions (`:269-277`); every tick uses
  it for every file (`PlayerActionFile.vb:617-626`). NAudio is the only player (the Media Player mode, whose
  `Execute` invoked into the UI thread, is removed).
- **NAudio audio threads:** `VolumeProvider.Read`, with its own Try/Catch and log. **Duration player thread:**
  `DurationLibrary.OnMediaOpened` sets `HasDuration` and `Duration` after a load.
- **Back to the UI:** `mCallbackSc.Post`; the window and the message log use `BeginInvoke`. With NAudio no blocking
  call into the UI thread on the playback path.

### Shared without protection

- The order of operations: only the playlist snapshots are ordered; "Play", "Stop", "Reset", ticks, seeks and ends
  are separate pool items.
- Structure read live on pool threads: `ReferenceAction`, `NextAction`, `Parallels`, the delay properties,
  `IsEnabled` (`AudioPlaybackLibrary.vb:200, 214, 681-699, 721, 784`; `NotificationCollection.vb:316-359`;
  `PlaybackStatus.vb:174, 190`). References are read atomically; `Parallels` is an enumerated list.
- Writes to the items from pool threads: `GetGlobalParallels` (`PlaylistStructureLibrary.vb:52-64`) toggles
  `HasParallelIndex` of every manual global parallel on each call (V3: one `PlaylistChanged` raised 2 property
  changes and 4 list events on the pool thread, each walking the whole `BindingList`); `UpdateFadeOuts` and the
  effect generator change `GeneratedEffects` (`AudioPlaybackLibrary.vb:730`, `EffectGenerator.vb:25`). Since the
  trigger fix `SetActiveActions` runs on the pool on every edit burst.
- State the library decides on, written later by other threads: `IsPlaying` (UI and player thread), `IsActive`
  (two posts later), `PlayPosition`. V10 (a dependant just put into `Stopping` still reads as playing and got no
  trigger) is closed: the library counts what the current call stops as not running.
- `PlaybackStatus` outside the context: `CreateState` (`AudioManager.vb:382-390`) reads it on pool and UI threads;
  `Reset` clears `ActiveParallels` in place (`PlaybackStatus.vb:149`).
- `mPlayer` of `PlayerActionFile`: used by the UI thread, the pool and the player thread with check-then-use
  (`PlayerActionFile.vb:618-620, 790-798`).
- Effect targets: `TargetList` and `Effects` are refilled by `ArrangeStructure` while a tick enumerates them
  (`PlayerActionAutomation.vb:211`, `PlayerActionVolumeAutomation.vb:143`).

### What can bite in a show

1. **The UI freezes while a tick waits for a player thread** (opening a file: `FileCache` reads it whole, then the
   device starts). Ticks pile up behind it and the UI thread joins the queue at the next `CanExecute`. Measured
   (M7): 400 ms per tick at a 20 ms timer made `IsPlaying` on the UI thread take 5.3 to 6.9 s. Real files and
   devices not measured.
2. **Two commands close together run in the other order** ("Reset" then "Next", "Stop" then "Resume" from a key, a
   voice command or a controller). By reading; the window grows to the length of case 1.
3. **An exception loses an operation halfway, silently for the operator.** Measured (M5): `PlaylistChanged`
   enumerates `Parallels` (`AudioPlaybackLibrary.vb:214`) while the UI thread rearranges it; 7 and 8 failed
   operations in two runs of about 4470 moves in 4 s, swallowed on the pool. A `Play` or a tick that throws loses
   its starts (by reading). The log gets "UnhandledAppDomainException", the message list nothing.
4. **`Debugger.Break()` in the unhandled-exception handlers** (`Application.xaml.vb:26, 32, 39`): without a debugger
   Windows Error Reporting may show a dialog or end the process. Not run.
5. **An exception on the UI thread ends the application** (`DispatcherUnhandledException` not marked handled). One
   candidate: "Next" in the instant a track ends by itself, `StopPlayer` on two threads, `NullReferenceException`.
   By reading.
6. **An orphan sound:** a `PlaylistChanged` that fails after taking the new list never stops a deleted playing
   item (case 3). By reading, on the M5 failures.
7. **A deadlock with `UseNAudio` off:** the tick holds the library context and waits for the UI thread; the UI
   thread waits for the library in `IsPlaying`. Measured (M8) with a stand-in for the blocking call: frozen after 281
   `IsPlaying` calls, within two seconds. Not run with WPF itself.

Also measured (M6): after `SetPlaylist`, a structural edit of the new list was lost in 7 of 1000 runs, because the
queued switch clears `mPendingSnapshot` (`AudioManager.vb:187-199`); no window flow does that today.


## Proposed design

One ordered worker in `AudioManager`; the UI thread never enters the library; the library reads nothing the UI
thread owns; failures are caught, logged and shown as a message.

- `IOperationQueue` (`Post(action)`), injected. Production: one background thread with a queue, operations strictly
  in the order posted, each in a Try/Catch. Test: runs on the test thread when told.
- `ITickSource`, injected. Production: the timer, which posts a tick only when none is waiting. Test: fired by hand.
- Everything that touches the library is an operation, also the second half of `Restart`. The three status
  properties return a copy the worker stores after each operation; `CreateState` runs on the worker and travels by
  value.
- The snapshot carries values: per item `IsEnabled`, `CanExecute`, `ExecutionType`, the three delay properties,
  `HasDuration`, `Duration`, start and stop position, and the arranged `ReferenceAction`, `NextAction`,
  `Parallels`; plus the global parallels. Copied on the UI thread right after `ArrangeStructure`; the library reads
  structure and trigger settings only from it and no longer calls `GetGlobalParallels`.
- The library keeps its own set of running actions, also the silent ones, told "started" by an operation posted
  from the UI lambda; it stops reading `IsPlaying` and `IsActive` (closes V10, V11).
- A failed operation is logged with its stack and gives one message in the message list; the worker goes on; never
  a dialog. `Debugger.Break()` only when a debugger is attached.
- The library computing the structure itself (`ArrangeStructure` split into a pure "compute" and an "apply to the
  items") is the end state, not the next step: copying the arranged fields gives the same safety for a tenth of the
  work.

### Steps

- **Step 0, built** (within `triggers-survive-edits`): Rene's finding 1 (the started action's own trigger is
  removed in `Play`); the parallel lists copied at the top of `PlaylistChanged`, before anything changes, so a
  failure changes nothing (case 6; test `DeletePlaying_StructureChangedDuringReconcile_StoppedByNextReconcile`);
  `If Debugger.IsAttached` in `Application.xaml.vb` (case 4); `StopPlayer` takes the player with
  `Interlocked.Exchange`, so only one thread stops it, and `UpdatePlayPosition` reads it once (the candidate of
  case 5). Case 5 is closed too: an error on the UI thread after the main window has loaded is logged, shown in the
  message list, counted for the closing box and marked handled (`Application.UnhandledDispatcherException`, commit
  `e47e125`, 2026-12-25; the user decided "yes" on 2027-01-02, which it already does, during a show and outside it).
- **Step 1, built:** see "Step 1 as built" below. Removed `mSnapshotLock`, the lost snapshot after `SetPlaylist`
  (M6), cases 1 (the UI part and the pile-up), 2, 3 (for the manager's operations) and 7 (the deadlock; the Media
  Player mode, whose ticks blocked on the UI thread, is removed since).
- **Step 2, built:** the snapshot with values, see "Step 2 as built". Removed the M5 failure.
- **Step 3, built:** the library's own record and the "started" and "ended by itself" reports, see "Step 3 as
  built".
- **Later:** remove `<Synchronization>` and `ContextBoundObject` (dead weight with one caller thread); let
  `ArrangeStructure` replace its lists instead of clearing them. (`DurationLibrary` has one thread of its own: done.)

### Step 1 as built

- `PlayerActions/Audio manager`: `IOperationQueue` (`Post`, `IDisposable`) and `OperationQueue` (one background
  thread "Playback operations", strictly in order; `Dispose` takes no more posts, runs what is queued, then the
  thread ends, without waiting; a last-resort Try/Catch logs); `ITickSource` and `TimerTickSource` (a
  `Timers.Timer`; `Start` after `Dispose` is ignored). `AudioManager` takes both in a second constructor
  `New(actionList, queue, tickSource)`; the old one creates the production pair. No change to `IAudioManager`, the
  library, the window or the `.tpl` format.
- Every library call is an operation; `RunOperation` catches, logs ("Playback operation failed", Serilog with the
  stack) and shows `LogAudioError("Playback operation failed: {0}")`, then stores and reports (`StateChanged`) the
  status the failed operation left, in a guarded second step; the next operation runs. A tick after a reset starts
  nothing, a tick after `Dispose` is ignored by the disposed queue, which drops posts only then. `PlayerActions` now
  references Serilog (same package as `AudioPlayerLibrary`).
- Status: after every operation, and in `ProcessActions` before the UI lambda is posted, the worker stores the
  three flags (one `Integer`) and a fresh `PlaylistState`; `IsActive`, `IsPlaying`, `IsManuallyPaused` read the
  flags, the UI lambda raises `StateChanged` with the stored state. The UI thread no longer enters the library.
  `CreateState` skips `Nothing` in `ActiveParallels` (the library copies a parallel list the UI thread is
  rebuilding: M5 gave such entries, which made the status copy throw).
- Ticks: every `Tick` adds one to a counter; a tick operation is queued only when the counter goes from 0 to 1, and
  it clears the counter. When no main producer plays, the clock moves by the time measured since the last tick
  operation (`ITickSource.Time`: a `Stopwatch` in `TimerTickSource`, moved by `Fire` in `TestTickSource`), not by
  `count * Interval` (a 100 ms `Timers.Timer` fires about every 109 ms: the clock ran 7 to 9 % slow, Rene's M9). An
  operation that finds the clock standing (inactive or paused) restarts the measurement when it ends, so the time
  before a start or during a pause does not count, and the tick right after an operation (`ProcessActions`, same
  counter) adds only the time since the last tick, no longer one interval per operation. `TimerTickSource` raises a
  tick under its lock and only while enabled: no tick comes after `Stop` has returned.
- Ends: the worker numbers the runs of each producer it starts, the UI lambda records the number it applied; an end
  reported for an applied run older than the last issued one belongs to a run a later start has already stopped
  and is ignored (a late `NotifyEndReached` stopped the restarted run).
- Snapshots carry their list in the operation and a number; one that a newer snapshot follows is skipped.
  `SetPlaylist` no longer clears anything, so an edit right after it is applied (M6: 0 of 1000 lost).
- `Restart`: the stop is an operation; after the UI thread has stopped the item, the start is posted as a new
  operation (the old code ran `Play` on the UI thread). Operations given in between run before the start.
- `Reset` stops the tick source on the calling thread (as before) and once more inside its operation, because an
  operation queued before it may have started it again.
- `AudioManager` implements `IDisposable`; the window does not call it (the worker is a background thread, the
  close calls `Reset` as before).
- Not changed (conservative): recalculations after seeks are not coalesced; the UI lambda (`ProcessActions` on the
  creator's thread) and its exceptions are as before (case 5 stays); the handlers of a producer are still removed
  on the player's thread.
- Tests: `TimerTickSourceTest` (3, the real timer); `AudioManagerQueueTest` (15, the real manager and library on the test thread with `TestOperationQueue`,
  `TestTickSource`, `TestSynchronizationContext`) and `OperationQueueTest` (3, the real thread), category
  "Audio manager". Rene's harness, adapted to the current API: `C:\Temp\next-player\playback-threading\round1\harness`
  (M1 to M4 as before; M5 0 failures in 3 runs; M6 0 lost; M7 `IsPlaying` 0 ms instead of 5 to 7 s; M8 no
  deadlock in 40258 calls). UI smoke (`round1\smoke`): all eight pass, S7 and S8 three more times, no crash
  event; S7 alone takes 43 to 44 s, the build before step 1 45 to 46 s on the same machine.


### Step 2 as built

- `ActionValues` (per item: name, text, enabled, executable, execution type, the delay type, reference and delay,
  duration, start and stop position, the arranged `ReferenceAction` and `NextAction`, copies of `Parallels` and of an
  effect's targets) and `PlaylistSnapshot` (the items in order, their values, the global parallels), both in
  `AudioPlayerLibrary/Audio library`, taken on the UI thread: `AudioManager.SetPlaylist` and `TakePlaylistSnapshot`
  (after `ArrangeStructure`, which runs inside the edit). `SetPlaylist` / `PlaylistChanged` take a snapshot; the
  list overload of `SetPlaylist` takes one on the calling thread (tests).
- The library reads values only through `ValuesOf` (`mValues`: the last snapshot, the last values of a deleted
  item, the values of each generated effect taken when it is made). `NotificationCollection`, `PlaybackStatus` and
  `TriggerReference` read through the same resolver; on their own (old tests) they read the item at once.
  `GetGlobalParallels` / `GetFirstAction` have overloads on values. The copies of the parallel lists at the top of
  `PlaylistChanged` are gone (the snapshot holds them). Messages pass the item's text, not the item.
- The "play from here" mark travels with the command: `AudioManager.Play` reads `UsablePlayFromPosition` on the UI
  thread, `AudioPlaybackLibrary.Play(act, interrupt, command, mark)`. `SetNextAction` flushes a pending snapshot too.
- Writes onto items by the worker: `StartTime` is gone (the anchor holds the start time, `TriggerReference(values,
  startTime)`; `IPlayerAction.StartTime` stays for the old single-thread tests); `GeneratedEffects` is a list
  never changed once set (`IReadOnlyList`, set whole, read whole by anyone). What step 2 left on the worker is moved
  or decided in "Step 3 as built".
- Tests: `PlaybackSnapshotThreadTest` (`TestAction.Guard()` records a read of an owned value from another thread;
  every library operation on a pool thread reads none), `ChangeDelayBefore_NotYetGiven_TickUsesSnapshot`,
  `..._GivenBetweenTicks_NextTickUsesIt`, `AudioManagerQueueTest.Edit_DuringTick_SeenAfterIt`. The driver gives
  pending edits before `Play` / `Restart` (as the manager does) and has `TargetsChanged()` for targets set by hand.
  Harness M5 (`round2\harness`, rebuilt for the current API): 0 failures in 4 runs; M1 to M8 as before.


### Step 3 as built

- The "started" report: every anchored start gets a number (`AudioActions.StartNumbers`); the UI batch reports them
  back (`AudioPlaybackLibrary.ActionsStarted`, an operation of its own); until then the clock and a seek do not
  follow the producer (`mApplied`). It also sets the playback flags: a start counts as playing from this report on
  (it returns whether the flags changed, the manager then reports the state). A resume counts from the next tick.
- Effects end by the library's record: an effect that `EndsWithTargets` ends once none of its targets (the
  snapshot's) is in `mPlayingList` (Rene's R1, R2, R5). The effect no longer pauses itself in `UpdatePlayPosition`.
- The library reads no `IsPlaying` / `IsActive` of an item (Rene's plan of the second review): the status flags
  (`VerifyPlayingStatus`: in `mPlayingList`, start applied, anchor running), the leader after an end (not paused),
  `FadedOut` (`mPlayingList`), `IsRunning` (`mPlayingList`, `mRunningCues`, `mPausedCues`; an item the library has
  stopped is not running, also before the UI thread has stopped it), `IsTriggerUsable` ("already playing" = in
  `mPlayingList` and not paused, or a running cue), the pause and the reset of text and slide actions
  (`mRunningCues`), `NotificationCollection.SetNotification` (a resolver).
- Text and slide actions ("cues") that end by themselves (a text hidden, or shown without a scroll or auto-hide timer;
  a slide action once it has set its slide, user's decision 2027-01-02): `AudioManager.WatchCue`, set in
  `ApplyActions` after the start or resume of a cue, watches `IsPlaying` and posts `NotifyCueEnded(act, startNumber)`
  once and raises `PlaybackEnded` (the window clears the row's `IsActive`); the library drops it from its sets (a
  parallel cue from `mPlayingList`); a report of an older start, or of a cue stopped or reset meanwhile, is ignored;
  one that ended before a pause that came first is not resumed. A pause or stop by the library unwatches first. A
  slide action's kiosk refresh belongs to its presenter (`PlayerActionPowerPoint.StartRefresh`: one timer per
  presenter, refreshing the slide shown, restarted by each slide start, stopped by `PlayerActionPowerPoint.Reset`).
  A text with a scroll or auto-hide timer plays until the timer has ended (its duration is part of its job: a pause
  pauses it, a reset stops it).
- The clock and the seeks follow the library's own positions (`mPositions`): `IPlayerAction.UpdatePlayPosition`
  returns the position it read (a file reads its player once, on the player thread; Nothing without a player, so a
  leader that has ended gave none and the clock runs on), the start position until the first tick after the start
  is applied, and the position the operator set, which `AudioManager.PositionChangedHandler` reads on the thread
  that moved it (`RecalculateNotifications(producer, position)`). This replaces the pair "read the position, then
  `IsPlaying`" and no longer reads a position the player thread may have put back to the start.
- Moved to the UI thread: the generated effects of a producer (`AudioActions.GeneratedEffects`, set before anything of
  the batch starts; `EffectGenerator.Generate` no longer touches the target) and the report of a producer the
  library passed over (`ISoundProducer.CheckCanStart` returns `StartChecks` and changes nothing;
  `ReportCannotStart` marks `IsLoadingFailed` and says "File not found" / "File not reachable").
- A reset (`AudioActions.StopsAll`) also stops on the UI thread every item of the list still playing that the library
  does not know (left playing by a failed operation): the safety net the reset had when it read `IsPlaying`.
- Left on purpose (task step "the last writes"): the position update of a tick. A file's position is written on its
  own player thread inside `Execute` (the worker waits), not by the worker; an effect computes its value from its
  timeline and hands it to its targets and their players on the worker. Moving either to the UI thread would make the
  clock, the fades and the pans follow the UI thread's load: a layout of a long list or a dialog opening would hold a
  fade or step a pan. The library does not depend on those writes any more (it follows the returned positions).
- Real orders in the manager: the immediate tick is always queued before `ActionsStarted`, so a batch is either
  tick, apply, report or apply, tick, report. `TestPlaybackDriver` takes the second by default and the first with
  `IsTickFirst`; a cue end is given before the next tick.
- Built along the way: a starting producer whose prepare or start throws is not reported started and is passed over
  as a failed open; a stop that throws still unwatches and raises the end; every snapshot is applied;
  `ArrangeStructure` replaces `TargetList` and `Effects` whole and only when they change; `CheckCanStart` asks the
  disk through `BoundedFileCheck` (250 ms).
- Behaviour that changes: a text or slide action that ended by itself can be triggered again (before, the window's
  `IsActive` stayed True and its trigger was ignored as "already playing", also in a later run); an operator's stop
  of a paused cue is no longer resumed by "Resume"; the playing flag turns on with the start report instead of the
  next tick (no later than before).
- Tests: `PlaybackRecordTest` (cues ending by themselves in both tick orders, the late report, the seek after an
  unreported end, the reset's safety net, the missing-file report), `PlaybackSnapshotThreadTest` (the guard now also
  covers `IsPlaying`, `IsActive`, `PlayPosition` and `GeneratedEffects`), `AudioManagerQueueTest.Cue_EndsByItself_
  PauseLeavesIt`, `LateTickPlaybackTest.Clock_EndBetweenStateAndPositionReads_KeepsPosition` (the end right after the
  position read, `TestEndingProducer`). Each new rule was shown caught by a mutation (the report's number check, the
  pause race, the seek's own position, a live `IsPlaying` read, the generator writing the target).
- Rene's review of step 3 (2027-01-02), fixed: a cue the library resumes is started on the UI thread only while it is
  paused (`AudioManager.IsResumable`: one that ended before the pause, or that the same batch starts, would show its
  text again); a tick that gets no position from an applied producer drops it from `mPositions` (a seek before its
  end report no longer sets the clock back); `PlayerAction.PlayPosition` is kept as ticks read and written with
  `Interlocked` (the process is AnyCPU and runs 64-bit today, so a torn read was theoretical); the manager forgets
  its runs, cue starts and cue watches of the old list in `SetPlaylist`. Tests on the real manager for every part of
  `ApplyActions` the driver only copies (the missing-file report, the generated effects, the reset's safety net, a
  cue ending inside its start or after a resume) and for the positions `PlayerActionFile.UpdatePlayPosition`
  returns. Left in the Backlog: a cue ending on another thread between `WatchCue`'s check and its handler, the
  early anchor of a parallel applied late. The auto-save after each main start (2027-01-02, fixed): a file's first
  open for playback replaced an older player's saved duration (26 ms, one MP3 frame, longer) with the player's, and
  a shown text set the text channels' `IsActive`, which `ChannelCollection` relayed as a change of the playlist's
  saved channel lists; now `PlayerAction.ChangeWithoutSaveMark` (the duration at open, the slide a next / previous
  slide action went to) and `ChannelCollection` passes no change of a property that is not saved. The review's case
  "a paused cue started by hand during the pause is started twice" does not happen: `AudioActions.Merge` drops the
  resume of an item the same call starts (a test pins it). Stress after the fixes: seeds 55 and 66, `all`, PASS; with
  the resume guard removed the `cues` scenario fails ("cue started again without a prepare or a pause").
- Stress (`.claude/skills/review-harness/StressMgr.cs`, the real manager, production queue and timer, the successor
  of Rene's M5 loop): seeds 11, 22, 33, `all` (stress 20 x 2 s of random commands and edits, cues 60, missing 60,
  fades 60 rounds): PASS, no failed operation, no unexpected report, no first-chance exception, no library read of
  item state off the UI thread; cues seed 44 150 rounds PASS. Its first run found a race, fixed since: a cue that
  ended by itself after the library had decided a pause was paused by the UI thread all the same (`IsPaused` stayed
  True, never resumed, not cleared by a reset); `ApplyActions` now pauses a cue only while it is watched or playing
  (tests `CueEndedBeforePause_ReportAfterIt_NotResumed`, `Cue_EndsAfterLibraryPausedIt_NotPausedNorResumed`).


### Tests for step 1 (Telma)

All on one thread with `TestOperationQueue`, `TestTickSource` and a queueing context:

- Operations posted together are applied in that order ("Play", "Stop", "Reset").
- A burst of list changes gives one `PlaylistChanged` with the final list; a move of the playing item does not stop
  it; a delete stops it once on the callback context and leaves no handler.
- A playlist switch followed at once by an edit: the library has the edit (M6 gives zero).
- Ticks fired while one waits give one operation.
- An operation that throws: the next one runs, one message, nothing escapes.
- All four events arrive on the callback context, in order.
- The status properties answer while the queue holds unprocessed operations.
- Five restarts and one seek give one recalculation.
- One stress test outside the normal run (the M5 loop against the production queue): zero failures after step 2.


## Open

- Decided (user, 2027-01-02): build all of step 3; a UI-thread exception during a show is logged, shown and marked
  handled (already so, see step 0). Nothing open for the user.
- Not part of steps 2 and 3, and done: `DurationLibrary` measures on one thread of its own ("Duration measuring",
  requests queued and measured one at a time, each result applied on the request's context); a position update
  raises no list event any more (the playlist reports only saved properties and those that affect the structure,
  the triggers or the commands), so the player thread no longer walks the list or posts to the UI. The position
  update itself still writes item state (kept, see "Step 3 as built"). The Media Player mode (`UseNAudio` off, a
  UI-thread call per tick) is removed: NAudio is the only player.
- `CheckCanStart` and `PlayerActionFile.CreatePlayer` check the file through `BoundedFileCheck`: the worker and the
  UI thread wait at most 250 ms. The UI-thread check was kept (bounded), not dropped: without it a missing file
  creates a player (or none, when no `IAudioPlayer` is mapped) and the "no player" path that tests and the
  start-failed report rely on would change.
