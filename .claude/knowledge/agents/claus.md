# Claus - notes about the NexT Player code

## Playback and triggers (`AudioPlayerLibrary/Audio library`, `PlayerActions/Audio manager`)

- `AudioPlaybackLibrary` is a `ContextBoundObject` with `<Synchronization>` (dead weight now: one caller thread).
  `AudioManager.StartOperation` posts every call to its `IOperationQueue` (production `OperationQueue`: one
  background thread, in order); `RunOperation` catches, logs and shows "Playback operation failed". Results are
  posted to the creator's `SynchronizationContext` (`ProcessActions`), so `IsPlaying`, `PlayPosition`
  (`PrepareStart`) and `IsActive` of a started action change later, on the UI thread.
- The manager's `IsActive` / `IsPlaying` / `IsManuallyPaused` are flags the worker stores (`StoreStatus`) after every
  operation and in `ProcessActions` before posting the UI lambda; store before posting, or the lambda's
  `StateChanged` can carry an older state than the operation's own. Ticks: a counter, one tick operation per
  0-to-1 step; the step given to the library is the time measured on `ITickSource.Time` since the last tick
  operation (`mLastTickTime`, reset by `RunOperation` after any operation that found the clock standing).
  `TestTickSource.Fire()` adds one `Interval` to its time, `Fire(ms)` a late tick. The library's `TickInterval` (set
  by the manager, 0 in `TestPlaybackDriver`) is the floor of a tick step and the jitter allowed before a clock
  jump counts as a seek. A late end of an earlier run is ignored by run numbers (`mIssuedRuns` on the worker,
  `mAppliedRuns` in the UI lambda, compared in `ProcessEnd`). A failed operation still stores and reports the status: the
  library may have changed before the throw (`Play` sets `IsActive` before it reads the item's start position;
  `TestFailingProducer` throws there on demand).
- Test the manager with `TestOperationQueue`, `TestTickSource`, `TestSynchronizationContext` and
  `AudioManagerQueueTest.RunInTurn` (one operation, then the UI callbacks): running all operations before any UI
  callback skips the started reports and the cue ends the UI thread posts.
- The stress harness of the real manager is `.claude/skills/review-harness/StressMgr.cs` (+ `build-harness.ps1`;
  scenarios stress, cues, missing, fades; see its SKILL.md). It replaces Rene's lost `Verify2Mgr.cs`. C# doubles
  re-implement `IPlayerAction.IsPlaying` explicitly to catch the library reading it off the UI thread.
- The library works on a `PlaylistSnapshot` taken on the UI thread (items + `ActionValues` per item); it reads values
  only through `ValuesOf` (deleted items keep their last values, generated effects are taken when made). Since step 3
  it reads no `IsPlaying`, `IsActive`, `PlayPosition` or `GeneratedEffects` of an item: its own record is
  `mPlayingList`, `mRunningCues` / `mPausedCues` (main-line text and slide actions), the anchors, `mApplied`,
  `mPositions` (start position, then what `UpdatePlayPosition` returned, or the seek's position) and `mGeneratedOf`.
  Item code it still calls on the worker: `UpdatePlayPosition` (writes positions and effect values: kept on purpose),
  `CheckCanStart` (the disk, changes nothing). A test that edits an item must give the edit (`mDriver.EditsDone()`;
  the driver flushes before `Play`); targets set by hand need `mDriver.TargetsChanged()`. `TestAction.Guard()` +
  `PlaybackSnapshotThreadTest` prove no owned value (also `IsPlaying`, `IsActive`, `PlayPosition`,
  `GeneratedEffects` of `TestActionProducer`) is read on another thread. The mark travels with the command.
- Cues (text, slide: `AudioPlaybackLibrary.IsCue`) end by themselves unseen by the library: `AudioManager.WatchCue`
  (set in `ApplyActions` after a cue's start or resume, removed before the library's pause or stop) posts
  `NotifyCueEnded(act, startNumber)` once; the driver mirrors it and gives it before the next tick. End a test cue
  "by itself" with `cue.Stop(False)` from the test. `TestPlaybackDriver.StartNumbers` has the applied numbers.
- UI-side guards of cues (`ApplyActions`, mirrored in the driver): pause a cue only while it is watched or plays; resume
  one only while `IsPaused` (`AudioManager.IsResumable`). A tick that gets Nothing from an applied producer drops it
  from `mPositions`. `PlayerAction.PlayPosition` is `Interlocked` ticks. `SetPlaylist` clears the manager's runs and
  cue watches. `NextPlayer.exe` is AnyCPU and runs 64-bit (Rene, 2027-01-02).
- Reports to the UI thread in `AudioActions`: `GeneratedEffects` (set first in `ApplyActions`), `CannotStart`
  (`ISoundProducer.ReportCannotStart(StartChecks)` marks and tells), `StopsAll` (a reset also stops what plays
  unknown to the library). `ActionsStarted` returns whether the flags changed; the manager then reports the state.
- Starts are numbered (`AudioActions.StartNumbers`); the UI batch reports them (`ActionsStarted`); the clock and a
  seek follow a producer only after that (`mApplied`). The manager queues the immediate tick before that report, so
  the real orders are apply, tick, report (the driver's default) and tick, apply, report
  (`TestPlaybackDriver.IsTickFirst`): pin any rule that reads item state in a tick in both. A producer whose prepare
  or start throws is not reported but passed to `ProcessStartFailed`. Every snapshot is applied (none skipped).
- `ArrangeStructure` sets `TargetList` / `Effects` whole and only when they change (`ApplyEffectLinks`); both setters
  replace the collection instance. An effect never pauses itself in `UpdatePlayPosition`.
- `Common.BoundedFileCheck.Default.Exists(path)`: `File.Exists` on a pool thread, 250 ms, Nothing = not reachable,
  one check per path at a time, no cache. Used by `PlayerActionFile.CheckCanStart` and `CreatePlayer`.
- Effects end when `EndsWithTargets` and none of their snapshot targets is in `mPlayingList` (`EndFinishedEffects`);
  test effects (`TestPlayerEffect`, `TestActionEffect`) answer False, so they play until stopped.
- `AudioManager.ApplyActions` applies each item of a batch guarded (`ApplySafely`); only tick failures are
  deduplicated (`RepeatedErrorFilter.Forget` after a tick that runs through). "Next" for `mLastStartedMain` that is
  no longer `NextAction` is dropped (a double press). Patch series without commits: a private index
  (`GIT_INDEX_FILE=<scratch>/idx git read-tree HEAD`, `git add` the state, `git diff` = the next step).
- Anchors: `mAnchors` holds one `TriggerReference` per action started since the reset, with `State`
  (`AnchorStates`: Running, Paused, Ended, Stopped). Only Running and Ended anchors trigger dependants
  (`GetAnchor`, passed to `NotificationCollection` as its anchor resolver). The end time comes from a base
  (playlist time, play position): the start (`StartTime`, `StartPosition`) until a seek rebases it
  (`CalculateEndTime(now)`); `UpdateEndTime` recomputes it from the current duration and stop position.
- Two ways to set triggers: `Play` adds the dependants of the starting action and the clock items with `>=` the
  last tick (a zero-delay dependant fires in the same call); the reconcile (`ReconcileTriggers` ->
  `NotificationCollection.ReplaceTriggers`) replaces all pending triggers and sets only those strictly after the
  last tick. Never rebuild everything inside `Play`: within one tick a fired, not yet playing item would be set again.
- The reconcile runs on `PlaylistChanged`, `ResumeMain` and `RecalculateNotifications` (seek); never while
  `PlaybackStatus.IsActive` is False. A seek first moves `PlaylistTime` with the main producer and lowers
  `mLastPlayTick` on a seek back.
- "Next" (`PlaybackStatus.NextAction`) changes only at a main start (`PlayMain`) or when the operator sets it
  (`SetNextAction`, through `IAudioManager.SetNextAction` from the window's "set next" command; the window used to
  keep it only locally, and every state report overwrote it). An end keeps it (`NotifyEndReached`, `EndCaughtUp`
  restore it around `SetMainProducer` / `SetMainAction`, which recompute it). An edit keeps a chosen next while it
  is in the list and can play (`KeepChosenNext`); otherwise the edit rule (`SetNextAfterLastStarted`) applies.
- `ActiveMainAction` is not "the main action started last": `SetMainProducer` never overwrites it, so for files it
  stays at the first main item. `SetActiveActions` alone gives a wrong "Next" after an edit; `PlaylistChanged`
  uses `mLastStartedMain` and the position in the list instead.
- Generated fades (`EffectGenerator`, which names them "Auto fade in / out"; a volume effect made with the
  `PlayerActionEffect(genType)` constructor, as the add bar does, is "Fade out" / "Fade in"): `ReferenceAction` is the
  target, fade-in from start, fade-out before end with
  `DelayBefore` = fade length, `ExecutionType` Parallel (a pause pauses them with their track); they live
  in `mGeneratedList` and in the producer's `GeneratedEffects`. The structure no longer clears `GeneratedEffects`:
  the library drops them for producers at rest (`DropGeneratedAtRest` in `PlaylistChanged` / `Reset`, pending =
  `NotificationCollection.IsPending`) and stale ones at the producer's next start. A fade-out keeps its length
  through an edit; `UpdateFadeOuts` only adds or drops one when the follower becomes / stops being a cross-fade.
- Cross-fade (`MainCrossFade`): `DelayBefore` is both the start delay and the fade length (fade-in of the item,
  fade-out of the producer before it). Setting the execution type forces `TimedBeforeEnd` / `LastProducer`
  (`PlayerAction.ExecutionType`), but a loaded file applies its own `DelayType` afterwards, so a `.tpl` can hold a
  "from start" cross-fade (the example's "Undiscovered creature"). A fade-out is generated when the next main
  PRODUCER after the track (`GetNextMainProducer`, `GetCrossFadeAfter`) cross-fades: effect rows and text /
  PowerPoint cues between are passed (comments, disabled rows, parallels are never in the `NextAction` chain); a
  main producer between (MainContinuePrev) takes the fade-out, the first track is cut. A cross-fade start by its trigger or
  "Next" (`FadeOutPrevious`) keeps a previous track with a fade-out playing (`mFadingOut`; a waiting fade-out starts
  now, in a catch-up from the cross-fade's time); the fade-out's "Stop after" ends it (`SimulateEndReached`). A track
  without a fade-out and the other main rows stop at once, except effects on a fading track (`mFadeCompanions`, stop
  when it has ended). Any later main producer start ends a running fade at once (`EndFadingOut`); a double-click or
  "Play again" (`MainStopPrev`) cuts as before. `GetTriggeredActions` skips an action of the batch already playing.
- `SetNotification` sets no trigger before the last tick; a start from the mark catches those up itself
  (`CatchUpSkipped` with the marked action as the chain: skipped triggers in time order via the Friend
  `NotificationCollection.GetTriggerInfo`, each started by its own start path anchored at its trigger time).
- The same `CatchUpSkipped` (empty chain) runs at the start of every `GetTriggeredActions`: pending playlist-time
  triggers before `Max(PlaylistTime - tickStep, mLastPlayTick)` (`GetPassedTriggers`) were passed by a seek (only a
  seek moves the clock between ticks) and are caught up. `tickStep` = `Max(timeStep, clock advance of this tick)`
  in `AdvancePlaylistTime`, so a normal tick (also a jittery one) never catches up; between ticks `mTickStep`.
  `RecalculateNotifications` reconciles with `keepPassed` (a parallel seek moves its dependants before the last
  tick: kept, not dropped). While `IsManuallyPaused` a tick keeps `mLastPlayTick` and checks only the wall clock.
- `TestPlaybackDriver.Seek(prod, ms, tickStep)`: the default step 0 catches up every overshoot; pass a step (100)
  to test "within a tick".
- `AudioActions.Merge` cancels a start when a later merged result stops the same item (`CancelStart`): a
  cross-fade fired in the same call no longer leaves its predecessor playing.
- Effects: an effect with `HasDuration` ("Stop after") calls `SimulateEndReached` on all its targets at its end;
  without it, it holds its last value while its targets play. Effects never get `NotifyEndReached`. The test
  helpers make every item `HasDuration = True`, effects too: set it False for a plain effect.
  `TestPlayerEffect.TargetList` stays empty (its `EffectTargetMain` is None): add targets by hand.
- Non-audio main items (text, PowerPoint) are never in `mPlayingList` and never get `NotifyEndReached`.
- `Play(act, interruptType, command As ManualStarts)` is the manual path (window, `Restart`), `Play(act,
  interruptType)` the same as "Next", `Play(act)` the trigger path; all go to a private `Play(act, interruptType,
  useMark)`. `AudioPlaybackLibrary.IsMarkUsedBy(command)` is the one switch point for the mark; positions travel
  to the UI thread in `AudioActions.StartPositions` and are applied by `PrepareStartAt` (producers and effects).
  Whether the marked action really starts is known only after `CatchUpSkipped` (a caught-up cross-fade or stopping
  effect cancels it; `CancelStart` also drops its `StartPositions` entry): `Play` keeps the mark from `StartFromMark`
  and `ReportStartFromMark` sends `StartedFromMark` or `EndedBeforeMark` afterwards.
- Time of day: `NotificationCollection.GetStartTime` asks `PlaybackStatus.GetTimeOfDay(act)`: the next time the wall
  clock shows the action's time, worked out the first time it is asked in the run and kept (memo per action and
  delay; cleared by `PlaybackStatus.Reset`, which every new run calls). No grace period; a fired one is not armed
  again in the run (its target is in the past). The time services count local wall time naively (`GetTime(Date.Now)`
  as if UTC), so DST moves the clock, not the target. Time-of-day triggers are never caught up (absolute).
- The log line "Trigger 'X' activated because 'Y' position is between a and b, must be c" gives the playlist clock
  (ticks before and after), not Y's play position. Only the main producer's reader drives the clock; a parallel's
  "from start" dependants run on the clock from the parallel's anchor, so its own open does not delay them.
- The playlist clock follows the leading main producer from its anchor's start (`GetClockStart`), not from the
  item's `StartTime`: a seek rebases every playing anchor (`RecalculateNotifications`), so a later change of the
  leader (an end, a failed start, a deletion) does not move the clock.
- `IPlayerAction.StartTime` is "when the start position was (or would have been) played": a start from a mark sets
  it back by the skipped part, a seek moves the anchor's start along (`TriggerReference.CalculateEndTime`). With
  that one rule the clock, the ends and the "from start" dependants stay right.
- `NotificationCollection.ActionStarted` removes the starting action's own trigger and remembers the anchor of a
  pending one (started ahead): `GetTriggerInfo` skips that anchor until the reference starts again.
- `PlaylistChanged` copies every `Parallels` list it needs at its top: the UI thread rebuilds them in place
  (`ArrangeStructure` clears and refills), and a failure must happen before any state changes.
- `PlaybackStatus.IsPlaying` flips with the started report (`ActionsStarted` -> `VerifyPlayingStatus`: in
  `mPlayingList`, applied, anchor running), a resume at the next tick, not in `Play`. Every manager operation raises
  `StateChanged`; a tick only with actions or `TimerTickResult.IsStatusChanged`; the started report when it changed
  the flags. The window re-queries the commands (`CommandManager.InvalidateRequerySuggested`)
  in `StateChangedHandler`; the transport `CanExecute` handlers read the live flags.
- Between a start and the next tick nothing "plays" (`IsPlaying` False) and a fired trigger is no longer pending:
  a state built on `IsPlaying` and the pending triggers flickers there (an `IsStarting` counter bridged it; removed
  with the keep-awake rule). `IsActive` stays True after the last sound until a reset.
- The playlist clock runs while `IsActive AndAlso Not IsManuallyPaused` (`AdjustPlaybackTime`). The operator's
  pause (`PauseAll`, user's decision 2026-12-26) pauses everything in `mPlayingList` (main, parallels, their effects,
  generated fades) and the main-line cues still `IsPlaying` (texts, slides: not in `mPlayingList`, kept in
  `mPausedCues`; `IsRunning` counts them). `ResumeAll` (was `ResumeMain`) resumes anchors in state Paused and the
  cues, lowers `mLastPlayTick` to the clock and reconciles; nothing unless paused. Any start on the main line (or
  waiting) ends a pause, by the operator or a time-of-day trigger: `StopPaused` stops what is paused in
  `mPlayingList` (parallels too) and resumes the paused cues (a main start leaves cues alone). A parallel start keeps
  the pause. `AudioActions.Merge`: a start of an item another part resumes drops the resume (no double `Start`).
- Items on resume: `Start()` without `PrepareStart` = resume. `PlayerActionText` restarts its timer from its
  position without showing the text again. `PlayerActionPowerPoint` ends inside its `Start` (`MyBase.Stop(False)` in
  a `Finally`, user's decision 2027-01-02), so it is never paused; its kiosk refresh is one shared timer per
  presenter (`StartRefresh`, refreshes `CurrentSlideNumber`), stopped by `PlayerActionPowerPoint.Reset`. A cue's own
  end raises `PlaybackEnded` (`AudioManager.ReportCueEnded`), which clears the row's `IsActive`. A slide action
  cannot be tested without PowerPoint (`Start` would call `OpenApplication`): test cue rules with `TestPlayerCue`.
- Pause and seek: `PlayerAction.IsPaused` (base, XmlIgnore) is set by `Stop(True)`, cleared by `PrepareStart`,
  `Start`, `Stop(False)`. A seek of a paused file moves its paused player (`OnPlayPositionChanged`) and, through
  `RecalculateNotifications`, the clock; a paused tick fires no playlist-time trigger, and `ResumeMain` + its tick
  catch up what the seek passed. The library needed no change for it; only the views bind to `IsPlaying`.
- Manual restart (`IsRestartBy`: PlaySelected, PlayAgain = double-click, "set active", replay): `Play` stops the
  playing parallels in the item's dependant chain (`StopParallelDependants`, before the anchor and `AddTriggers`),
  so they are triggered again or caught up from the mark. Main-line dependants follow the interrupt type.
- Only a reset also stops every action of `mActionList` still `IsPlaying` or paused (`StopListedStillPlaying`:
  a main-line text with a scroll or auto-hide timer plays on after its start and is never in `mPlayingList`; slide
  actions and plain texts end inside their start). The window's
  `ResetPlayer` (reset, load, new list) also hides the text windows (`PlayerActionText.Reset`; the renderer windows
  are hidden and reused per channel, not closed) and ends the slide shows the player connected to
  (`PlayerActionPowerPoint.Reset` -> `PresenterFactory.EndSlideShows` -> `PowerPointReference.EndSlideShow`,
  `View.Exit` of the show windows of its presentation; PowerPoint stays open; the next slide runs the show again,
  `RestartSlideShow`, reusing the open presentation). Not verified with PowerPoint.
  A "Stop all" start (`StopAllSounds` from `PlayMain`) stops only `mPlayingList` (user's rule: a scrolling text,
  an auto-hide text, the slide refresh go on). `StopAll_CuePlaying_KeepsPlaying`, `Reset_CuePlaying_Stopped`.
- Operator commands vs the library: "Pause" (routed command and voice key still `StopCommand`: it is the key of
  the stored voice settings; button, S, voice "Pause; Stop") is `PauseAll`; Media keys: Play/Pause =
  `MediaCommands.TogglePlayPause` (`TogglePauseCommandExecuted`: resume when paused, else pause), Next track =
  `PlayNextCommand`, Stop = `ResetPlaylistCommand`, Previous unbound (window `InputBindings`, focus needed).
  "Play again" goes through `Restart` with `MainStopPrev` (the `MainStopAll` it passes is dropped);
  "Start playlist" / `StartWaiting` passes `MainStopAll` with no action, which stops nothing. So `MainStopAll` acts
  only as an item's own execution type (and in tests as an interrupt). "Next" (button, keys, voice, parallel key 0)
  is disabled and does nothing without a next action (user's decision 2026-12-26; it used to start the waiting mode
  when the list has global parallels, which ended a pause).
- Decided (user): a triggered main-line effect row replaces the operator's chosen "Next" (Rene's R7): "until a main
  start" stands. Do not raise it again.
- An end cut short (`NotifyEndReached` more than `mTickStep` before the anchor's predicted end, or a target of a
  caught-up stopping effect): `TriggerReference.EndAt(now)` and `ReconcileTriggers(True)`, so "after end" counts
  from the real end and a passed "before end" is caught up as after a seek. A stopped or skipped item keeps its rules.
- Effects (parallel and main-line) end by the library's record (see above), checked each tick; a paused target
  stays in `mPlayingList`, so a pause keeps the effect for "Resume". An effect that was the active main action hands
  that on; "Next" stays. `PlayerActionAutomation.Start` plays (`MyBase.Start`) before it applies its value.
- A start of an item no longer in `mActionList`: "Next" starts `GetMainAfter` (its old followers), anything else
  nothing. `AudioManager.Play`/`Restart` flush a posted snapshot first (`FlushPlaylistSnapshot`), or the library would
  not know of the delete yet.
- Driver tests: one `AdvanceTo` over a trigger starts the item at that tick, anchored there: step through the
  trigger time (`AdvanceTo(5000)`, `AdvanceTo(8000)`) when a dependant of the dependant must fire at its own time.
- `IsRunning(act)` is the library's record (`mPlayingList`, `mRunningCues`, `mPausedCues`): an item the library has
  stopped is not running, also before the UI thread stopped it, so "Play again" re-triggers or catches up its
  main-line dependants. `GetTriggerInfo` does not check it: its callers filter (`SetNotification` through the
  collection's `isRunning` resolver, `IsRunning`).
- `PlayMain` applies `interruptType` only to producers; an effect, text or PowerPoint row stops only by its own
  execution type. `mPlayingList` holds an item once.
- Effects: `PlayerActionAutomation.Start` after `PrepareStart` / `PrepareStartAt` is a new start, without it a
  resume (goes on from `PlayPosition`, which a paused tick keeps); after `Stop(False)` (by command or its own end) a
  resume does nothing. The panning automation passes the volume on (`GetEffectiveVolume`) and applies no balance.
- `PlaybackControlsTest` (driver) covers pause/resume, starts from the list, restarts, seeks seen first by a tick
  and effect resumes; `PlayerActionEffect` lives in `PlayerActionVolumeAutomation.vb` and needs an
  `IVolumeConfiguration` (`TestConfig`).
- A producer that cannot start: the library asks `ISoundProducer.CheckCanStart` on the worker (`PlayMain` after its
  stops, `PlayParallel`); False = passed over: `ActionStarted` (its trigger is used up), `SkipDependants` (anchor
  Stopped, dependants' triggers dropped), on the main line `ContinueMainWithout` (clock follows the main producer
  still playing, `LastMainProducer` = it for "Play again") and `NextAction` = its follower. An open that fails later
  raises `StartFailed` (UI or player thread); the manager passes it on run-checked like an end, `NotifyStartFailed`
  always returns the producer in `Stopping`. `PlayerActionFile.CheckCanStart` = has a player or the file exists
  (a playing/paused file restarts from memory), as `StartChecks`; the UI thread marks `IsLoadingFailed` and logs
  "File not found: <file>" (`ReportCannotStart`, from `AudioActions.CannotStart`).
  A producer passed over (either way) goes into `mPassedOver` until it starts; "Next" (pass-over branch, failed open
  unless chosen, the edit rule and "Next" on a deleted item, all through `GetMainAfter` / `PassOverIdleRows`) passes
  the main-line effect rows whose targets are all passed over. Rows that refer to a disabled track are out of play
  (`IsDisabledByReference`, see "Playlist change events"); a deleted track's rows are disabled by
  `PlayerActionCollection.Delete`.
  "Started main/parallel action" is logged only for an action that really starts (`Play`, after `PlayMain`).
- Keep-awake: `PlaybackKeepAwake.IsAwakeNeeded(isActive, isManuallyPaused, isSounding)` is the one
  decision (user: held while the clock runs or a sound plays); the window updates it in `StateChangedHandler`.
  `IsSounding` (library `PlaybackStatus`, manager flag 8) = a sound producer in `mPlayingList` plays; unlike
  `IsPlaying` it ignores a parallel text / slide cue (those are in `mPlayingList` when started as parallels).
  A change of it reports the state on the next tick (`GetStatusFlags`); a parallel's end reports through
  `ProcessActions`. `powercfg /requests`
  needs an elevated prompt (not available to agents): prove it with the log lines "Keep-awake request taken" /
  "released". `IsActive` turns False only in `PlaybackStatus.Reset`: a "released" line without a reset is the window
  closing (a smoke abort runs `Stop-SmokePlayer` in its `finally`), not the playlist judged finished.
- Late ticks lose nothing: `CheckNotifications` fires whatever lies between the last and this tick, and an end
  reported before the clock caught up keeps the "from start" triggers (`LateTickPlaybackTest`, with a `Run(wallMs,
  position)` helper that moves the wall clock and the reader apart). The clock, the triggers and the effects follow
  the reader, never the wall clock or the tick count: on a starved machine they stretch with the sound.
  `AdjustPlaybackTime` follows the position this tick's `UpdatePlayPosition` returned (read once on the player
  thread; Nothing once the player is gone), never the item's `PlayPosition`, which an end puts back to the start.
  `TestEndingProducer` overrides `UpdatePlayPosition` to end the item right after the read: the way to test "between
  the read and the end report" races.
- A smoke "trigger never started" on a loaded machine: first measure how long the reference's sound really lasted in
  the level lines (a 2.5 s tone over 2.5 s of lines in a good run, 4 to 6 s when starved); lines at full RMS do not
  prove gapless sound, a line averages what was read in its window.

- Worker errors: `Common.RepeatedErrorFilter` (`IsNew`: same type and throw site - method and IL offset of the
  first stack frame - as the last reported one is not new; `IsFatal`: OOM, stack overflow, thread abort, access
  violation). Used by `AudioManager.RunOperation` / `ReportFailure` (repeats only as a Debug line),
  `OperationQueue` (backstop), `NAudioPlayer` (dispatcher `UnhandledException`, `Execute`) and
  `BackgroundWorkerPool` (per item; Common has no Serilog, so its stack goes to `Trace`). Catches use
  `When Not RepeatedErrorFilter.IsFatal(ex)` (checks the whole inner chain). The UI-thread side (Wendy,
  `NextPlayer/Diagnostics`) has its own.
- Those generic catches also call `IUnexpectedErrorReport.Report(ex, source)` (optional in `InterfaceMapper`;
  `Application` implements it), every occurrence and before their repeat filter: `UnexpectedErrorLog.Add` counts a
  repeat cheaply by its site key, so the closing box shows "(N times)". It logs the first one and adds no
  message-list line. Expected failures (missing file, `StartFailed`) never reach it. Test double:
  `TestUnexpectedErrorReport` (PlayerTests/Utility).
- `Dispatcher.Invoke` of a throwing action (.NET Framework 4.8): the caller catches it, the dispatcher's
  `UnhandledException` is not raised (probed in Windows PowerShell with an `Add-Type` C# class).
  `BackgroundWorkerPool.Dispose` (any thread, no wait) sets the closed flag and `CompleteAdding` under one lock
  that `QueueWorkItem` also takes (a later request is dropped), cancels, and releases the queue and the token source
  only when all workers have ended (`ContinueWhenAll`); `ShutdownToken` is a cached token, readable afterwards.
  `System.Timers.Timer` swallows exceptions of `Elapsed` handlers; NAudio's WaveOut / WASAPI / DirectSound playback
  loops catch `Read` exceptions and stop with `PlaybackStopped`.

## Playback items (`PlayerActions/Data models`)

- `PlayerAction.Stop(False)` sets `PlayPosition` to zero: a derived `Stop` that wants another resting position
  must set it after the base call (`PlayerActionFile` puts it at the start position, also at the natural end).
- `PlayerActionFile.StopPlayer` claims the player with `Interlocked.Exchange`; the UI, the tick and the player
  thread all reach it.
- The item flag `IsSaveNeeded` is set in `PlayerAction.RaisePropertyChanged` for saved properties (no `XmlIgnore`,
  or `SerializedAs`), also when the value did not change (a raise is enough: `RaiseStopPointChanged` raises the
  saved `StopPositionMilliseconds`); not inside `ChangeWithoutSaveMark` (ThreadStatic depth), which playback uses
  (the duration at a file's open, the slide of a next / previous slide action). The collection only ORs in the
  changed item's flag. Any raise of a saved property of the collection marks it too: `EnvironmentList` (a relay of
  every environment / storage / channel change), `TextLogicalChannels`, `AudioLogicalChannels`, `PresentationFile`
  (also its `XmlIgnore` properties). `ChannelCollection` passes no item change of an `XmlIgnore` property (the
  text channels' `IsActive`, which a shown text sets, saved the playlist before).
- Proving what an auto-save wrote: the window writes `<playlist>.tpl.bak` (the previous version) at each save; diff
  it with the `.tpl`. That found the playback save: an MP3 duration saved by an older player 26 ms (one frame)
  longer than NAudio's, replaced at the file's first open for playback. NAudio's `TotalTime` under PowerShell 7
  (.NET Core) keeps fractions of a millisecond; .NET Framework's `TimeSpan.FromSeconds` rounds to whole ms.
- Off-screen probe of bindings that write back (details pane, Now / Next panes): `offscreen-style-check`'s
  `app-load.ps1` + an `HwndSource`, `PlayerTests.dll` copied into the `-Bin` copy for `TestMessageLog`
  (`IMessageLog` is needed), real `PlayerActionFile`s, switch the content and count `IsSaveNeeded` flips. The
  overlays and editors wrote nothing back (2027-01-02). The collection's `IsSaveNeeded` setter is
  private; `Save(stream, path)` clears it in a test (only with real action types: the test doubles are not public,
  the serializer refuses them).
- "Play from here" on `PlayerActionFile`: `CanSetPlayFromPosition` (not `IsLoadingFailed`, `HasDuration`,
  `Duration > 0`) gates `IsPlayFromPositionUsable` / `UsablePlayFromPosition`. A file missing at load gets
  `IsLoadingFailed = True` and `HasDuration = False` from `DurationLibrary` at once (the saved `Duration` stays).
  `HasPlayFromPosition` is an overridable base property, so the list (and the window's re-query) sees its change.
- Effects on a file form chains per kind, composed by the file itself (no play-position key): volume =
  saved volume through the playing `PlayerActionEffect`s of `Effects` (list order) then `GeneratedEffects` (fades on
  top), each step `PlayerActionEffect.ChainVolume(previous, own)`; position = own position through the playing
  panning effects of its mode (`ChainPosition`). The value an effect passes is ignored for chain members; the result
  is effectuated when the last playing member reports, or a member that no longer plays (a stop). So the order in
  which a tick applies the effects (start order) does not matter. `GetEffectiveVolume` / `GetEffectivePosition` of a
  file return the saved volume / own position; test doubles keep the simple pass-through.
- Panning effect: curves hold -1..1 (`AutomationPointCollection.MinimumY = -1`, set by the effect when it creates
  its lists; `Add` clamps, the serializer adds through the getter's list); a curve without points leaves its axis
  (`GetAnimationValue` alone would give 1 for an empty list). Offsets (`Multiply` from the own position,
  `ChainMultiply` from the chain) are not clamped; the one 2D clamp is `PlayerActionFile.SetPlaybackInfo`
  (also catches an own `Balance` beyond -1..1, which the keyboard panning commands can produce). 3D coordinates
  beyond -1..1 reach `PositionCoefficientGenerator`, which takes the gains of `Room3D.LimitToRoom(source)` and
  the real distance to the audience centre (quieter, later). Effective positions never touch the saved
  `Balance`/`X`/`Y`/`Z`; `PrepareStartAt` and a `SoundPositionMode` change reset them. An effect moves only targets
  of its own mode (`ISoundProducer.PositionMode`: Nothing for a file fixed to channels); the others count in
  `HasUnaffectedTargets` (user's rule: mixed modes are ignored).
- A start runs over three threads: `PrepareStartAt` (UI) creates the `NAudioPlayer`, sets `PlayPosition` in an
  `Execute` and queues `Open`; the non-producers of the batch start (an effect's `Start` reads its target's
  `PlayPosition` for `TimelineStart`; a slide cue may open PowerPoint, an effect's `Execute` waits for the queued open);
  only then `Start` puts the player at `PlayPosition` and plays. A tick in that window used to read the not yet
  positioned player (0) into `PlayPosition`: every start at a position began at 0 and its effect rows lagged by the
  start position. Now `mIsStartPending` stops the reads until `Start`, and `NAudioPlayer.Position` reads back a set
  position until the player thread applied it. Test doubles (`TestPlayerProducer`, `TestAudioPlayer`) are
  synchronous and cannot show such races: `FilePlaybackTest` plays real `PlayerActionFile`s on a real `NAudioPlayer`
  through the driver (shared `NAudioPlayer` instance via `SetInstance`, so one started file per test; a
  `PlayerActionCollection` maps itself as `IAudioChannelStorage`: set `TestAudioChannelStorage` after creating it;
  `TestPlayerCue.StartHook` = a tick while a cue holds the UI thread; `TestFailingWavePlayer.Provider` lets a test
  read what an output would play).
- `NAudioPlayer.Execute` is `Dispatcher.Invoke` (Send priority): it runs before queued `Open` / position / `Play`
  operations, so a read in it sees the state before them.
- `PlayerActionFile` can "play" in a test without a player: a path that does not exist, `PrepareStart`, `Start`
  (IsPlaying True, `mPlayer` Nothing, `StartFailed` raised to nobody), then move `PlayPosition` by hand. Through
  the library (driver, manager) such a file is passed over instead.
- `ActionType` is the class name minus "PlayerAction" ("Effect", "PanningAutomation"); the report templates
  (`Reports/Templates/*.rdlc`) choose rows by it, and `ReportPlayerAction` mirrors properties by name (a source
  property marked `IgnoreForReport` is skipped).
- Relative volume ("Emphasize up / down"): `RelativeVolume` (PlayerActions/Helper classes) is the rule, the window
  handlers only call it. A step raises one side (x (1 + VolumeStep)); only what would pass full volume lowers the
  other side; the others share one factor. Levels: `PlayerAction.VolumeTop` / `ScaleVolume` (file `Volume`, "Set"
  effect points; Apply effects, panning and text have none). Saved volumes are rounded to 4 decimals
  (`RoundVolume`): on that grid x k then / k is exact, / k then x k may move one unit once, then cycles exactly.
  `PlayerActionFile.Volume` compares exactly (it used to drop changes below VolumePrecision, also on load).
- Playlist save decision: `PlayerActionCollection.CanAffectXml` (item args and list-property args) on the one rule
  `ActionPropertyInfo.IsSavedProperty`; `PropertyInfo.CustomAttributes` holds `CustomAttributeData`, never the
  attribute: use `GetCustomAttribute(Of T)()`.
- `Enumerable.ToList` on an `ICollection` uses `CopyTo`, and not even that for an empty one: a failing test list
  must throw there too and must not be empty.
- Stop kinds (task `stop-kind.md`): the truth is `mStopKind` (Nothing = never chosen) + `mStopValue` + `mHasStop`
  (under `mStopLock`: the player thread reads `StopPosition` in `UpdatePlayPosition`); `StopPosition` (from the end) is
  computed from them, the duration and the start position, and its setter is the waveform's stop line. Saved:
  `<StopPosition>` always (older players), plus `<StopFromStart>` / `<StopLength>` after it; the kind element wins in
  any order because `StopPositionMilliseconds`' setter ignores a chosen kind counted from the start (that also keeps
  `PlayerAction.Clone`, which copies properties in reflection order, right). `New PlayerActionFile(file)` chooses
  Length; the serializer's constructor chooses nothing.
- `StartStopOverlayControl` writes `StopPosition` back through its two-way binding after every layout (pixel round
  trip, whole ms): a model setter must return on an equal value, or a layout pass would edit the playlist.
- A stop line at the end while the file plays: `UpdatePlayPosition` stops only for a cut > 0. With cut 0 it would
  stop when the reader reaches the duration, 0.3-0.6 s before the buffered sound has played out.
- The standalone `XmlSerializer(GetType(PlayerActionFile))` writes `xmlns:xsd` before `xmlns:xsi` on the root; a
  byte-identical test string must too (`StopKindTest.OldXml`).
- Reports: `ReportDataMirror.CopyFields` copies same-named properties and runs the `AddPropertyMap` mappers (computed
  texts like `StopText`, `StartText`, `OperationType`). Silent render of a template (no viewer): a C# exe compiled INTO
  a copy of the build output with `NextPlayer.exe.config` beside it (`C:\Temp\next-player\stop-kind\round3\
  RenderReport.cs`: fakes from `PlayerTests.dll` by reflection, `LocalReport.Render("IMAGE", PNG DeviceInfo)`). From
  PowerShell it fails: the expression host loads in a sandbox domain that probes the host exe's folder only
  (ReportViewer.Common 10.0.0.0 not found), and `ExecuteReportInCurrentAppDomain` needs legacy CAS. An exe needs an
  `AssemblyProduct` attribute (`PlaylistMetadata` reads it from the entry assembly).
- `wt-run.ps1` keeps the files' times: a `PreserveNewest` content file (the `.rdlc` templates) edited before a build of
  the worktree's HEAD is not copied by the next build; touch it in the worktree.
- `x:Shared="False"` breaks the tests that parse the skin dictionaries with `XamlReader` ("can be used only in compiled
  resource dictionaries"). A `TextDecorationCollection` resource whose `Pen` has `{DynamicResource MainTextBrush}` works
  shared by several text blocks (resolved, follows the skins: brushes change in place).
- `TimeSpanFormatConverter`: `{3}` = whole hours, put before a `{0:mm` format when there are hours (the boxes, the row's
  duration and the tool tips used to drop them; `ConvertBack` already parsed "hh:mm:ss.fff").

## Playlist change events

- `BindingList(Of PlayerAction)` names only base-class properties (descriptor from `typeof(PlayerAction)`); the
  collection takes a derived one from `PlayerAction.RaisedProperty` (`<ThreadStatic>`, set around the raise; the
  binding list relays synchronously on the raising thread). `ActionPropertyInfo` (cached per type and name) says
  `IsSaved` and `IsReported`; the collection raises an item change only when reported: saved, or
  `<AffectsStructure>` / `<AffectsTriggers>` / `<AffectsCommands>` (`HasPlayFromPosition`, which the window's
  command re-query needs). Play state (position, effective volume / position, `IsPlaying`, `IsNext`, ...) raises no
  list event; rows bind to the items directly. A property with its attribute on a base name is still relayed under it
  (`StartPositionReadOnly`). Each list change is raised once (one `ListChanged` handler).
- Measured (500 items, 4 playing files with a volume effect, 100 ms tick): before 240 list events/s, 480 UI posts/s,
  3.3 ms/s on the raising thread, 3.7 ms/s on the UI; after 0, 0, 0.33 ms/s, 0 (throw-away MSTest with a real
  `Dispatcher` and a `DispatcherFrame` to run the posts).
- `AudioManager.ActionListChangedHandler` only posts `TakePlaylistSnapshot` once per burst; the snapshot is taken on
  the UI thread when the post runs and travels in its operation with a number; an older one is skipped when a newer
  one is queued. `SetPlaylist` must not clear anything of a later snapshot (Rene's M6).
- `PlayerActions` references Serilog (since playback-threading step 1).
- `PlaylistStructureLibrary.ArrangeStructure` clears `ReferenceAction` and `NextAction` of skipped (disabled) items
  and the `NextAction` of the last main item.
- Disabled tracks (user 2027-01-02: "Only effects and parallels are disabled"): `GetCutOffRows(list, isCutting)`
  (pure, `ReferenceSlots` mirrors the structure's slots with dead rows included) gives the enabled EFFECTS and
  PARALLELS belonging to / starting from / "Last"-targeting a cutting track or a cut row, transitively
  (`RefersToDead` returns False at once for a main-line row that is no effect: tracks, cross-fades, cues re-anchor
  above and own their rows below); `ArrangeStructure` stores it in `IsDisabledByReference` first and then skips those
  rows like disabled ones (`IsInPlay`); `ActionValues.IsEnabled` = enabled and not cut, so the library needs no
  change. A disabled non-producer is transparent (rows below re-anchor). `PlayerActionCollection.Delete` uses the same
  function with the deleted tracks as seeds and sets the result disabled for real; window moves are remove + insert,
  so a removal handler must never do that. Task `triggers-survive-edits.md`, "Disabled and deleted tracks".
- Structure of the real example without the player: a throw-away test that `LoadFromFile`s a copy of
  `git show HEAD:<example>` (in `C:\Temp\next-player\disabled-track\round2\Playlists`) needs `IPresenterStaticConfiguration`
  (no test double: a private class in the test) besides the `SetupLoad` mappings; edit, `ArrangeStructure`, then
  `Assert.Fail` with Name / `IsDisabledByReference` / `ReferenceAction` / `NextAction` per row.

## Tests

- `TestPlaybackDriver` mirrors `AudioManager`: list changes set a flag, `EditsDone()` calls `PlaylistChanged`
  without a tick, `PositionChanged` calls `RecalculateNotifications`. Ends and failed starts are queued and given to
  the library after the current tick or `Process` (an effect's `SimulateEndReached` inside `AdvancePlaylistTime`
  must not re-enter the library before the clock moved). `Reset()` mirrors `AudioManager.Reset`.
- Parallel offer: `OfferParallels` sets `ActiveParallels` = globals (`mGlobalParallels`) + parallels of
  `mParallelOwner` (last main track or cue started, not an effect row; before any start / when deleted: `NextAction`);
  `AudioManager.CreateState` keeps the manual, enabled, executable ones, so key N = `ParallelIndex` N.
  `PlaylistStructureLibrary.GetGlobalParallels` is pure (the worker calls it); `ArrangeStructure` numbers globals.
  A main-line effect row owns no parallels: those below it belong to the last main action above that is not an
  effect row (`StructureDataDuringCalc.ParallelOwner`; `ParallelParent` too), numbered on across the rows. Only
  `EffectTargetParallel = All` still means "the parallels since the last main row" (`ParallelsBelowLastMain`); trigger
  references of parallels are unchanged (an effect row is still "the last action").
- Tests of playback rules must use the example's shape: a track, its main-line effect rows (targets through
  `EffectTargetMain = Last` + `ArrangeStructure`, or by hand + `TargetsChanged`), then its parallels or the next
  track. Tests without effect rows between let the cross-fade, parallel-offer and "Next" defects of the live run
  (2026-12-26) pass; two `PlayFromMarkPlaybackTest.CrossFadeExample_*` tests had even pinned the wrong cut.
- To show that a test catches a fault: comment out the one call, `player.ps1 build`, run the named tests, restore.
- `TestPlaybackDriver.Restart` mirrors "Again"; `TestMessageLog.Commands` records `LogCommandExecuted` as
  "Message arg1 arg2"; `TestFailingList` throws on enumeration on demand.
- A worktree of my own branch beside another agent's main tree (2027-01-02): `git worktree add C:\Temp\next-player\
  wt-<task> <branch>`, junction `packages`, restore; build with MSBuild `-p:PostBuildEvent=` (the GeometryVisualizers
  post-build copies into the user's Documents) and run vstest with a `/ResultsDirectory` of its own (the scratch
  `wt.ps1 restore|build|test` pattern); `player.ps1` of the worktree builds with the post-build event.
- A new worktree may sit on an older commit than the branch with the latest fixes: compare with
  `git log HEAD..feature/<branch>` before starting and fast-forward (`git merge --ff-only`) while it is clean.
  A fresh worktree needs `MSBuild NextPlayer.sln -t:restore -p:RestorePackagesConfig=true` before the first build.
- The Write tool writes UTF-8 without BOM and LF line ends: convert a new file with
  `[IO.File]::WriteAllText(path, text -replace "(?<!\r)\n", "\r\n", (New-Object Text.UTF8Encoding($true)))`.
- Lars may edit in parallel when told not to build: two agents building the same solution at once collide.
- A player the user runs from `NextPlayer\bin\Debug` locks `NextPlayer.exe`: the solution build fails, and
  `PlayerTests` references `NextPlayer`. Report it; to go on with tests meanwhile build the test project alone:
  `MSBuild PlayerTests\PlayerTests.vbproj -p:BuildProjectReferences=false -p:Configuration=Debug` (no `Platform`),
  then `player.ps1 test`. It compiles against the outputs as they are.
- Patches per step while others edit the same tree: `make-patch.ps1` pattern = a private index
  (`GIT_INDEX_FILE`), `git add` the files that are only mine, for shared files hash a blob of the base content with
  my exact replacements (`git hash-object -w`, `git update-index --cacheinfo`), `git diff --cached`; the next step's
  base is the previous step's index (`git write-tree` of it).
- `player.ps1 build` takes 2-4 s when the output is up to date (after Lars built): compare the timestamps of the
  DLLs with the sources rather than rebuild.
- To learn what the library does in a case, add a throw-away `Assert.Fail($"pending={...}; started={...}")` test,
  build, run it by name, delete it; `driver.Started` lists non-producers before producers of one call.
- `TestPlayerCue` is a non-audio item (stands for text / PowerPoint); `Assert.AreSame(Of Object)` when comparing a
  `PlayerAction` with an interface-typed status property (type inference fails otherwise).
- Missing / failing sources in tests: `TestPlayerProducer.IsSourceMissing` (CheckCanStart False) and `IsOpenFailing`
  (Start raises StartFailed); the driver passes failed starts to the library after its tick, as the manager does;
  `TestMessageLog.FileErrors` records `LogFileError`. Tests: `MissingFilePlaybackTest`, `AudioManagerQueueTest`.
- `TestPlaylistUtility.CreateCollection` names cannot hold spaces; set `ExecutionType = MainCrossFade` before the
  delay type, which it overwrites. Build the list, change it, then create the driver. `EffectTargetMain` of the test
  effects does not notify: call `mList.ArrangeStructure()` after setting it.
- Log lines in a test: `New LoggerConfiguration().WriteTo.Sink(New InMemorySink())` (`Serilog.Sinks.InMemory`,
  referenced by PlayerTests) set as `ILogger` before the driver; `sink.LogEvents` + `RenderMessage()`.

## Durations (`AudioPlayerLibrary/Duration library`)

- `DurationLibrary` has one measuring thread ("Duration measuring"): requests are queued (`BlockingCollection`) and
  measured one at a time; each result is applied on the request's `SynchronizationContext` and dropped when the
  item's file was replaced meanwhile. `Shutdown` completes the queue (pending requests are skipped) and cannot be
  undone, so no test calls it.

## Window, settings and commands (`NextPlayer`)

- NAudio is the only player (`MediaPlayerWrapper` and the environment option `UseNAudio` are gone).
  `EnvironmentConfigurationElement.UseNAudio` stays as an `<Obsolete>` `ConfigurationProperty`: `user.config`
  (`EnvironmentSection`, `<Environment ... UseNAudio="true">`) of older versions carries it, and an unknown attribute
  throws `ConfigurationErrorsException`. An element property never set is not written (Modified save). Test a
  configuration section without the user's files: `OpenMappedExeConfiguration` on a temp file that declares the
  section (`EnvironmentConfigurationTest`; `ConfigurationManager` is ambiguous with `NextPlayer.ConfigurationManager`).
  `.tpl` files never held the option (`PlaylistEnvironmentConfiguration`).
- A new `AssemblyVersion` means a new `user.config` folder (`...\NextPlayer.exe_Url_<hash>\<version>\`).
  `My.Settings.Upgrade()` carries only `userSettings`; `EnvironmentConfigurationSection.Upgrade()` (called in the same
  `Not .Upgraded` branch of `LoadSettings`) copies `EnvironmentSection` by XML from the newest older version folder
  (`UserConfigUpgrade.CarrySection`, validated with `EnvironmentConfigurationSection.Validate` =
  `DeserializeSection` on a fresh instance). No other section lives in `user.config`; `RecentPlaylists.xml` sits in
  the parent folder and needs nothing. A live check of an environment carry-over needs environment names the
  playlist does not have: the playlist's environments are recreated locally with defaults, which hides the loss.
  Seed an extra version folder (`2.9.0.0`) beside the `-Copy` run's (`jktqk5m0...`) instead of editing its 2.1.2.0.
- `InvalidateProperty` of a dependency property whose value is the same instance raises nothing.

- A per-computer setting needs four places: `My Project/Settings.settings`, `Settings.Designer.vb` (generated, edit
  by hand in its style), `app.config` `<userSettings>`, and `AppConfiguration` (`LoadSettings` / `SaveSettings`
  copy each one). `MySettings` is `Friend`: a test reaches it by reflection (`Assembly.GetType("NextPlayer.MySettings")`)
  and round-trips a value with `SettingsProperty` / `SettingsPropertyValue` (`SerializeAs.String`), without files.
  `AppConfiguration.Instance` cannot be created in a test (speech synthesizer, interface mappings).
- Plain saved properties of `AppConfiguration` (`DefaultFollowAction`, `AddPlace`) do not notify: bind the UI to a
  notifying owner (`PlayerWindow.AddPlacement`), not `{res:ConfigBinding ...}`.
- New voice commands reach existing settings disabled (`CheckVoiceCommands`). A voice command without an index
  executes with parameter Nothing.
- Playlist keys belong in `ItemsPresenter.InputBindings` (`Skins/PlaylistControl.xaml`): they are seen before
  `ListBox.OnKeyDown`, which handles Up / Down / End (also with Ctrl, which only moves the focus). A gesture on the
  window or on the command comes too late. The list box adjusts `SelectedIndex` on an insert above the selection
  without raising `SelectionChanged`: read it live, or refresh after list changes.
- Add placement: `AddPlacement` (`NextPlayer/Configuration`) holds the rules and is tested without the window;
  the add handlers in `PlayerWindow.xaml.vb` only pass `args.Parameter` and `Playlist.SelectedIndex`. A property
  named like its type (`AddPlacement As AddPlacement`) still reaches the type's Shared members without a warning.
- `AppConfiguration.LastPlaylistFile` is two things: the file opened at start-up and the target of the auto-save
  (`SaveSilentlyOrAsk`). Set in `PlayerWindow.LoadPlaylist` on success (also for an empty list), in
  `SavePlaylistInteractive` after a successful save, cleared by "New" and by a failed start-up load. `<SaveOnChange>`:
  every change writes the whole `user.config` (`SaveSettings` assigns all mirrored settings, so each instance writes
  its own values). Its change callback sets `RecentPlaylists.CurrentPath`.
- Opening: `LoadFromFile` returns Nothing for a missing or broken file (message "Error loading playlist: ..."); the
  open playlist is then kept (`LoadPlaylist` replaces only on success). Every `New PlayerActionCollection()` maps
  itself as `IPlaylist` / `IAudioChannelStorage` / `ITextChannelStorage` (also the one a failed deserialisation
  built): the kept list calls `RegisterAsCurrent()`. Only `LoadStartPlaylist` reads the result (clears the setting).
- `CanProceedWithReplacement` (load, new, recent): with auto-save (`SavePlaylistOnChange`, default True) it first
  writes pending changes to the file (`SavePendingChanges`, stops `mSaveTimer`); the question only for a list
  without a file or a failed save. In auto-save mode `IsListModified` is never set; `ActionList.IsSaveNeeded` is the
  flag. A posted `SaveSilentlyOrAsk` that runs after the list was replaced acts on the NEW list (old "New" bug).
- Playlist lock ("is the show running"): `IAudioManager.IsActive` (playing, paused, passive start, pending triggers,
  and also after the last sound until a reset). The window mirrors it in `IsShowRunning` (set last in
  `StateChangedHandler`), `PlaybackLockNote` (tool tip suffix), `PlaylistReplacementCommandCanExecute`.
- Recent playlists (`NextPlayer/Configuration/RecentPlaylist(s).vb`, `IRecentPlaylistStore`,
  `RecentPlaylistFileStore`): owned by `AppConfiguration.RecentPlaylists` (limit = `RecentPlaylistCount`, coerced
  1..30). File `RecentPlaylists.xml` in the parent of the version folder of `user.config` (per exe path, shared by
  versions; the `-Copy` run has its own). Each change = exclusive open (FileShare.None, 10 x 20 ms retries), read,
  apply, write; failures log once and the change is shown from memory. `Show` keeps the item objects per path
  (availability survives a refresh). Window: `IsRecentPlaylistsOpen` (TwoWay, coerced False while running; opening
  refreshes from disk and runs `CheckAvailability(BoundedFileCheck.Default.Exists)`), `RecentPlaylistsShowRequested`
  event, routed commands Show/Load/Remove/PinRecentPlaylistCommand (Load takes the item or a number).
- Voice numbers: `VoiceCommandDescription.GetIndexCount(maxPars, maxItems, maxRecent)`; the parallels' bare numbers
  are left out of the grammar while the recent list is open (`maxRecent > 0`). `RestartVoiceControl` passes
  `GetRecentVoiceCount()`; restart the grammar only when voice is on (an off grammar logs "Voice recognition
  stopped." each time).
- Jump list: `System.Windows.Shell.JumpList.AddToRecentCategory` (write the namespace: `Shell` alone is VB's
  `Interaction.Shell`); shown only for a registered file type (the installer's `.tpl` verb `"%1"`).
- VB: a parameter cannot share its function's name (`Change(change ...)` is BC30530); `ObservableCollection.Count(pred)`
  does not bind (property `Count` wins): use `.Where(...).Count()`.
- `LoadFromFile` in a test (`ActionCollectionTest.SetupLoad`): `IMessageLog`, `IConfiguration` (`TestConfiguration`),
  `ISpeechSynthesizer` (`TestSpeechSynthesizer`: `PlaylistEnvironmentConfiguration.AfterLoad` calls `Setup`),
  `IVolumeConfiguration`, `SetType(Of ITextOutputInterface, RenderTextInterface)` (harmless without a window) and
  `SetupTestIo()`: the load creates the default physical channels of a new environment. PlayerTests references
  TextChannelLibrary for it.
- Playlist load (`PlayerWindow.LoadPlaylist`) is fully synchronous on the UI thread, nothing pumps inside it:
  `LoadFromFile` (XML, then `AfterLoad`: environments, `env.AfterLoad` of the outputs, `File.GetLastWriteTime` per
  file action, duration and format requests queued), `ActionList` setter (`SetPlaylist`, grammar rebuild, warm-up
  request), `ResetPlayer`. The old list stays painted (with the loading look below: commands disabled,
  `Mouse.OverrideCursor` wait); the new rows appear at the next layout pass, whose waveform converter reads the file
  time per visible row. `LoadStartPlaylist` runs at Background
  priority after the first frame (Input outranks it). `CommandManager.InvalidateRequerySuggested` requeries at
  Background priority: to paint a disabled look before a blocking step, yield at ContextIdle (after Background and
  Render), or bind `IsEnabled` directly. The recent load awaits `BoundedFileCheck` (UI free meanwhile).
  `WpfResources.WaitCursor` (Using) exists; only the export uses it (the load sets `Mouse.OverrideCursor` itself).
- Loading look (task `loading-look.md`): `IsPlaylistLoading` (counter `mLoadingCount`, `Begin/EndPlaylistLoading`, the
  end posted at Background after the render), `IsPlaylistLocked` = show running or loading. `LoadPlaylistAsync` yields
  at Background after queuing the requery: Render outranks Background, so the disabled look is painted first
  (ContextIdle measured no different). VB allows no `Await` in `Finally`: post the end instead. Log: "Loading
  playlist" -> "Loaded playlist" -> "Playlist loading ended" (Debug). The example's start-up load took 5.1-5.8 s
  between the first two lines in the smoke runs, 3-4 s more until the end (voice start, rows, waveforms).
- A frame painted before a blocking load can be captured: `player.ps1 shot` (PrintWindow) blocks until the UI thread
  pumps again and then returns the frame presented last, i.e. the busy look. Slow load for a test: a file action on
  `\\192.0.2.1\share\x.mp3` inserted after `<Items>` of a copy of the example, started with `-Copy -Owner claus`
  (`File.GetLastWriteTime` blocks ~45 s, then throws `IOException`).
- File times of playlist files go through `Common.FileTimestampCheck.Default` (network paths bounded at 5 s, dead
  roots remembered until the next load or a chosen file; tests replace `Default`). Never `Task.Wait` on the UI thread
  for it: an STA wait pumps COM, and UI Automation calls ran inside the playlist load (27 s instead of 9 s while a UI
  script polled); `SpinWait.SpinUntil(task.IsCompleted)` does not pump.
- `Uri.MakeRelativeUri` (.NET Framework 4.8, probed in Windows PowerShell) gives an absolute URI for a file on another
  share ("file://server/share/a.mp3") and a RELATIVE "E:/x%20y.mp3" for another drive (also a mapped one): saved as
  "E:/x y.mp3", it loads through `Path.Combine`. `Path.GetFullPath` refuses "file:" values ("The given path's format is
  not supported"). `FileUtility` writes the absolute path for any absolute relative URI and reads any `file:` URI
  (UNC or drive) as its local path; round trips in `UnreachableFileTest` (Cyrillic, "[]", "#", "%20" in names).
- `AfterLoad(String.Empty)` (added, dropped, replaced files) reads the time of an ABSOLUTE path (since 2026-12-31);
  a relative one (the export's archive names) is returned unchanged with `lastDate` = `Date.MinValue`.
- Background results per action: `AudioFileFormatProbe` and the true peak (`TruePeakCache.Request(file, time, ended)`
  + `PlayerActionFile.RequestTruePeak`) capture `SynchronizationContext.Current` at the request and post the result;
  without a context they apply on the worker. `TestSynchronizationContext` is not thread-safe: keep a second worker's
  post away while a test reads `Count` (the format probe's `ReadFormatDelayMilliseconds = 2000`).
- `PlayerActionFile.TruePeak` (`.tpl` `<TruePeak>`, `ShouldSerializeTruePeak`) is saved like the duration: a value
  measured after the load sets `IsSaveNeeded` (so does a measured duration: `DurationLibrary.ApplyDuration` sets saved
  properties on the UI thread after `LoadFromFile`'s `Saved()`); with auto-save the window writes it about 1 s later
  ("Saved playlist" log line). Log line per measurement: Debug "True peak measurement of '<file>' ended" (none for a
  valid saved peak). `TruePeakCache` measures on `GetWorkerCount` = Min(3, Max(2, processors \ 4)) threads (not
  FIFO any more); `IsMeasuring` (queued, measuring or calling back) and `MeasurementsEnded` (after the last
  callbacks) end a pass; the window saves once then (`PlayerActionCollection.IsMeasuredPeak` keeps the per-file
  change from scheduling the auto-save). Wait in a test with `SpinUntil(Not IsMeasuring)`; a measurement that takes
  long: `TestInputStreamProvider.FileStreamHook`. Duplicates are kept out by the cache's `mQueued`, not by the pool
  (a re-request while the pool still lists the ending item would be dropped for good).
- Live check of a playlist's saved values without the repository example: copy `Examples\Source files` (times kept)
  and `git show HEAD:<example>` into `C:\Temp\...\Playlists\`, `start -Copy`; the auto-save of the copy player writes
  the playlist (`round29\peak-live.ps1` pattern in the scratchpad: wait for "Playlist loading ended", 15 s, stop).
- Tool tip text of a style checked off-screen: `offscreen-style-check`'s `app-load.ps1` with a C# fake data context,
  read `TextBlock.ToolTip` after `Dispatcher.Invoke(DataBind)` (a `ToolTip` cannot be rendered inside a `Border`).
  `{0:p1}` through `StringFormatConverter` follows the thread culture ("85.5%" in that process).
- The player is not single-instance (no mutex): a double-click on a `.tpl` (installer's file type, `"%1"`) starts a
  second process. A `.tpl` dropped on the playlist becomes a file action, it is not opened. The command line's
  first argument replaces the last playlist at start-up (`LoadStartPlaylist`), unnormalized.


## Running the player

- `player.ps1 start ... -Copy`, then a scratch UI Automation script: select a row (`SelectionItemPattern`), set the
  mark with `RangeValuePattern.SetValue(ms)` on id `PlayFromMarkLane`, `invoke 'Start next action'`. Find the
  window with `FindAll` on the root's children filtered by process id.
- `run-smoke.ps1` can fail S1 ("waiting for the tool bar") on a slow first start of a fresh copy: rerun S1 alone,
  then the whole suite, before suspecting the change. The log rolls: read `C:\Temp\NextPlayer*.log`, not only
  `NextPlayer.log`; check crashes with `Get-WinEvent` (Application Error).
- A native crash without a managed trace: add a throw-away `IO.File.AppendAllText` of `Environment.StackTrace` to
  the suspect constructor and a `Finalize` that logs, build, run one smoke scenario, restore the file with
  `git checkout --`. That is how the WASAPI crash was pinned (`.claude/tasks/wasapi-crash.md`).

## Audio devices (`AudioChannelLibrary/Audio interfaces`)

- MMDevAPI keeps no reference to a registered `IMMNotificationClient`: a registered client (and its enumerator)
  that becomes garbage crashes the process in `MMDevAPI.dll` at the next notification. All device notifications go
  through the one `AudioChangedListener.Instance` (a Shared singleton); it raises `DevicesUpdated` on a thread pool
  thread, coalesced. Never register another client; interfaces subscribe with `WeakEventManager`.
- `AudioPhysicalChannel`: `AudioInterface` and `AudioInterfaceType` set each other. The type setter creates a fresh
  interface only when the type differs from the current interface's, so the instance the `XmlSerializer` loads is
  kept (`AudioPhysicalChannelTests`). The constructor first creates the default type, which the load then replaces.
- A device missing at load is only found at playback: WASAPI, DirectSound (GUID not listed) and a nameless Wave Out
  number above the count: `CreatePlayer` returns `Nothing`; ASIO logs "Cannot open ASIO driver" and returns `Nothing`
  (the `OutputDeviceHost` throws "The device of '...' is not available.", the output left out of the sound with
  "cannot be opened", a sound on it alone fails).
- Wave Out with a saved name (user, 2027-01-01: silence, not the device that took the number): `CheckDevice` (UI
  thread, at load and on `DevicesUpdated` via `OutputWarmUp`) sets `IsDeviceMissing` (Overridable on the base, read
  only: `AudioPhysicalChannel` relays only writable properties, so no save flag and no warm-up request). Missing =
  key "WaveOut missing <name>" and `CreatePlayer` = `SilentWavePlayer` (Output hosts: own thread, 50 ms reads, 100 ms
  lead, drops the data), so sounds and the clock run and end; host `IsSilent` -> `DeviceMixer.IsMeasured` False.
  Test seams: Friend `CheckDevice(names)` and `CreateDevicePlayer(names)` (a `WaveOutEvent` is safe to create and
  dispose without `Init`). The `DeviceNumber` setter fills `DeviceName` from the device now at the number: a nameless
  old file gets a name at the load when its number is present; `TakeNameFromNumber` (Friend, cleared by any
  `DeviceName` set) lets `AudioEnvironmentStorage.AfterLoad` say "Physical channel 'X' uses device 'Y'." once. A test must not
  assume a device (CI has none): the name of number 0 here is `New WaveOutAudioInterface With {.DeviceNumber = 0}.DeviceName`.
- `OutputDeviceHosts.HostClosed` releases `IsDeviceInUse` of every output whose CURRENT key has no open host
  (`ReleaseUnheldOutputs`): comparing with the closing host's key left outputs "in use" after a key change.
- The real interfaces need `Application.Current` (their constructors post to the dispatcher) and WaveOut queries the
  devices: unit tests use `TestMono/Stereo/TripleOutputInterface` (`SetupTestIo`) and an `XmlSerializer` with those
  as extra types.
- `.tpl` round trip outside the player: 32-bit Windows PowerShell (STA), `New-Object System.Windows.Application`,
  `LoadFrom` Common, AudioChannelLibrary, TextChannelLibrary, PlayerActions and a copied `PlayerTests.dll` from one
  folder; map `IAudioOutputInterface` -> WaveOut, `ITextOutputInterface` -> `RenderTextInterface`, instances of
  `TestConfig` (IVolumeConfiguration), `TestEffectDurationConfiguration`, `TestMessageLog`; take the private Shared
  `PlayerActionCollection.Serializer` by reflection (no `AfterLoad`, so no `IConfiguration`). Output differs from
  the file only in the root's namespace order and `Metadata` player name / version.
- A playback start sends about 13 property notifications to every endpoint client.

## Audio output (`NextPlayer/Audio/NAudioPlayer.vb`, `AudioChannelLibrary/Sample providers`)

- Since output mixer stage 3 (2026-12-30) `VolumeProvider` and `DelayedBuffer` are gone. Per device and sound one
  `DeviceInput` (source given at construction: `New DeviceInput(format, name, reader As WaveStream [, isReporting])`
  or `(..., source As ISampleProvider)`), one `InputSource` (Friend: reader -> `ToSampleProvider` -> `SincResampler`
  when the rate differs; sliding linear history with `MaxDelayFrames` of zeros before the first frame; pause / resume
  / stop fade as one gain array per read; tail = longest delay of all writers; seek = reader + resampler reset, history
  kept) and one `LinkWriter` per link (`AddLink(info, physical, link)`: coefficient latch under its lock, blends in
  `CoefficientSet`s, adds its column straight into the mix). In the lines below "provider" means that pair; its
  methods moved: `Pause`/`Resume` are the input's requests, `IsFadedOut` is `DeviceInput.IsFadedOut` (Friend),
  `Detach` is `LinkWriter.Detach` / `DeviceInput.DetachWriters`, the constants are on `DeviceInput`. The input owns
  the reader (`DeviceInput.Reader`; `NAudioPlayer` disposes it after the detach).
- The old stand-alone provider is the test helper `TestLinkProvider` (PlayerTests/AudioLib helpers): one input with
  one link read like a device of the output's channels (clamp, level, `ITestDataWriter`); `AudioOutputTest` uses it.
- Same arithmetic as the old chains: the writer keeps the order of the operations (sum of modifiers, `* share`, then
  `* fade gain`), and the stage 2 build gives bit-identical mixes (`C:\Temp\next-player\output-mixer\round10\cpu\
  build-run.ps1`: `MixCost.cs` compiled against `before-bin` (master's build) and with `-define:NEW` against the
  current build, 8 stereo files on 4 outputs; also the CPU and allocation per read).
- Allocation checks: `GC.GetAllocatedBytesForCurrentThread()` exists in the 4.8 reference assemblies and is exact per
  thread. NAudio's `WdlResampler` allocates a new input buffer after every `Reset` (about 2 KB: `ResamplePrepare`
  `newarr` when `m_samples_in_rsinbuf` is 0), i.e. on each seek of a resampled input; NAudio's MP3 decoder allocates
  per frame. Measure only around `mixer.Read`: coefficient changes allocate on the change thread.
- The counter is not moved by garbage collections of other threads (probed on 4.8.1 x64 and x86, workstation
  concurrent and not, server GC; gen0, gen2, background; the measuring thread waiting or running:
  `C:\Temp\next-player\alloc-flake\` and the scratch `gcp\Spin.cs` pattern). `DeviceInput_SteadyMixerReads_AllocateNothing`
  showed one read of 328 bytes once on CI (read 130); 15 local full Release runs (x64, 9 of them three at a time) and
  ~550 runs of its body (in and outside the suite, with allocating / collecting threads) never did. The test now runs
  its schedule twice and tolerates one allocating read per run that the other run does not repeat. A reflection
  snapshot of the mixer's object graph before each read, diffed after an allocating one, names the field that got a
  new array (the probe of 2027-01-01, not kept). A spinning thread (`Thread.SpinWait` in a tight loop) starves every
  GC of the test host: never use one as stress.
- `git hash-object --no-filters` of a CRLF working copy stores CRLF in the index (whole-file diffs of the LF-stored
  `.vbproj` files): hash `tr -d '\r' < file | git hash-object -w --stdin --no-filters` instead.

- `NAudioPlayer` opens no device itself: every open attaches its inputs to the device hosts (`IOutputDeviceHosts`,
  one `OutputDeviceHost` per device, which owns the device player; WASAPI and ASIO accept one `Init` only), and
  `CloseUnsafe(False)` detaches them and releases the readers. `Open(file, 0)` reads the duration from the stream and
  opens no output (the duration probe). No usable output = `MediaFailed`; `mDispatcher` is `WithEvents` and its
  `UnhandledException` keeps the thread alive.
- `Dispatcher.Invoke` (`Execute`) runs at Send priority, ahead of queued `BeginExecute` operations: it is no barrier
  for a test. Wait with `SpinWait.SpinUntil` on an observable state instead.
- Errors of the voice-feedback player must not go to the message list: `LogAudioError` is also spoken through that
  same player (loop). `NAudioPlayer.mIsMessageListUsed` and the `isReporting` argument of `VolumeProvider` say so.
- `AudioPlaybackInfo.CoefficientGenerator` notifies; every `VolumeProvider` of a file takes the new generator. Mute
  and disabled link/output give empty coefficients in `UpdateCoefficients`, so they blend like any change. The blend
  is a TIME (`IVolumeConfiguration.VolumeBlendMilliseconds`, app setting, default 30), not one read: the audio
  thread keeps `mBlendFrom` / `mBlendTarget` / `mBlendFrame` across reads, a change mid-blend starts from what is
  heard (`GetBlendedCoefficients`); the first read with frames blends from silence (start blend). From or to
  silence the delay of a modifier stays (`ChannelModifierCollection.Transition`). `TestConfig` blends 100 ms (= one
  4410-frame read of the tests), `PlaybackTestUtility.TestPlayback` sets 0, `FilePlaybackTest` 20 (its 20 ms reads).
- Pause / resume / stop (2026-12-27): `NAudioPlayer.Pause` never pauses a device; each `VolumeProvider.Pause` fades
  (raised cosine, `StopFadeMilliseconds`, default 20) and then returns full-length silence without reading the
  source, so the device keeps running and the reader holds where the fade ended (counts as played; a resume does
  not set the position again, `PlayerActionFile.Start` sets it only for a prepared start). `Stop` / `Dispose` fade
  first (`FadeOutThen`, a `DispatcherTimer` on the player thread polls `DeviceInput.IsFadedOut` = never read, or
  faded and then the device's held reads of silence read; 2 s fallback) and close later; `Dispose` closes at once when
  nothing sounds. `Execute` drops an action the closing player cancels (`OperationCanceledException When
  HasShutdownStarted`).
- NAudio passes the device buffer to `ISampleProvider.Read` as a `WaveBuffer` (byte array seen as Single):
  `buffer.Length` and `Array.Clear` count BYTES there. Clear or fill sample by sample; the old
  `Array.Clear(buffer, offset, buffer.Length - offset)` only works because offset is 0. A partial clear replays old
  samples (seen as 135 ms bursts every 300 ms during a pause). Test with a real `WaveBuffer`.
- A short source read at the end used to return a short read: the device pads its buffer with zeros, a gap in the
  delayed rest of an output with a delay (50 ms hole on the 500 ms delayed output of smoke section P). `ReadSource`
  now fills the read with the source and then the tail.
- Start latency (measured 2026-12-27 before the device hosts, `C:\Temp\next-player\start-delay\round1`; today each
  host opens its device on its own thread, see "NAudio internals"): a start opened every link's device
  (`Init` = `waveOutOpen`) one after the other on the player thread; library start to first buffer read 0.3-0.6 s on
  the first start of a process, 0.1-0.3 s later (also after a reset or load: nothing is held). Fresh process's first
  `waveOutOpen` 140-925 ms; then the first output of a start 110-170 ms, others 12-40 ms, 11-60 ms while any output of
  the process is open (WASAPI shared about the same). `harness\OpenTiming.exe [waveout|wasapi]` times it silently
  (Init only). `instrumentation.diff` there = the stopwatch marks (`SW.Mark` module in Common) that showed it.
- WaveOutEvent (300 ms, 2 buffers of 150 ms) reads both buffers at `Play` on a pool thread, then one per 150 ms: the
  reader (and `PlayPosition`, and the playlist clock that follows the main producer) leads the sound by up to 300 ms
  and moves in 150 ms steps; at the end it holds at the duration until the buffers have played out (0.3-0.6 s).
  The level meter counts at read time, not at hearing time. Every start blends in from silence (see above); the
  smoke tones have 10 ms raised-cosine fades (first window RMS 0.3498 instead of 0.3536).
- Hearing what the device gets, without ears: WASAPI loopback of the default endpoint
  (`C:\Temp\next-player\pause-click\round1\harness\LoopCap.exe record|analyze|dump`): it records the engine mix
  AFTER the endpoint's APO (the Realtek one cross-feeds L/R and adds gain), and delivers nothing while no stream
  plays, so keep a silent WASAPI stream open during the capture or the timeline shrinks and every stop looks like a
  step to zero. `analyze` lists onsets/ends (5 ms envelope) and second-difference spikes. A cut while the engine
  runs shows as a kink and a 10-15 ms decay; a device click after the engine (DAC, driver) is invisible to it.
  `run-capture.ps1` there plays sections A to E of `Output levels.tpl` with cuts, pause, resume and reset.
- Start latency fixes: `PlayerActionFile.mIsOpening` (set before `Open`, cleared by MediaOpened / MediaFailed /
  StopPlayer) keeps the tick's `UpdatePlayPosition` from waiting in `Execute` for a device open; `Start` sets the
  player position without `Execute` (the setter queues it); the library holds the playlist clock while the active
  main producer's start is not yet reported applied (`IsStartPending` in `AdjustPlaybackTime`). `OutputWarmUp`
  (NextPlayer/Audio) opens and closes one output per device in the background on playlist / environment / channel
  change, each device once per process until `DevicesUpdated` (the storage's `PropertyChanged` fires during
  playback: a `BindingList` relays item changes). Measured (loopback, log line to first sound): first start 0.47 s
  before, 0.19 s after (later starts 0.13-0.17 s both). `TestAudioPlayer` raises `MediaOpened` in `Open` unless
  `IsOpenDeferred` (`CompleteOpen`), counts `Execute`.
- Gains below 0.01 used to be cut in two places (`ChannelModifierCollection.Transition` held the ends of a
  transition within 1 %, `ProcessAndWriteSamples` skipped a source gain below `RelativeVolumePrecision`): with
  time-based blends that made a 1 % step at a start from silence. Both now treat only exact 0 / 1 specially.
- A scratch stopwatch build: `git worktree add --detach <scratch>\wt HEAD`, a junction `wt\packages` to the repo's
  `packages`, `MSBuild wt\NextPlayer.sln -t:restore -p:RestorePackagesConfig=true` (DrawingLibrary's Helix package),
  then `wt\.claude\scripts\player.ps1 build`; run it with `player.ps1 start <tpl> -Exe wt\...\NextPlayer.exe` (no
  `-Copy`: that would overwrite `run\Debug`) and put `outputLevels:logIntervalMs` into wt's `NextPlayer.exe.config`
  by hand. Remove the junction (`cmd /c rmdir`) BEFORE `git worktree remove --force`, or it may delete the repo's
  packages. Press items with `player.ps1 invoke 'Start next action "<name>"'` (the tip carries the name).
- Levels: the `DeviceMixer` adds what each device channel got (peak, sum of squares, frames) to
  `AudioPhysicalChannel.LevelMeter` (`OutputLevelMeter`, CAS on Doubles, no lock, no allocation; NaN left out);
  `ReadAndReset()` is for one reader. `NextPlayer/Audio/OutputLevelLog.vb` logs all meters (Debug, "Output levels:
  1 'Left' 0.5000/0.3536; ...") when the app setting `outputLevels:logIntervalMs` is set (test copies only).
  `PanningCoefficientGenerator` bakes volume and panning in at construction: a volume change of an
  `AudioPlaybackInfo` reaches the provider only with a new `CoefficientGenerator` (the player sets one).
- `LinkWriter.Detach` must be called when a writer is dropped (link, output and info outlive it). The test
  data writer (`ITestDataWriter`) is used whenever one is registered (Debug and Release); `TestAudioWriter` zeroes
  what it records, so tests that read a provider's output set `ITestDataWriter` to `Nothing` first.
- The skill's silent harnesses (`real-device-check`, `SharedHost.cs`, `AsioHost.cs`) report "device released False"
  unless they set `IsShowRunning` True and False after the files (a file opened while no show runs holds the devices):
  fixed in the skill copies 2026-12-30.
- VB: a member or local named `Single` (any case) is the type keyword: compile error.
- "Warm-up: N output device(s)" counts only devices not yet opened in the process (`mWarmDevices`; keys
  `WaveOut -1` and `WaveOut 0` differ; a fresh channel's Wave Out device is 0). The first sound of a show waits for
  every device the show start opens, up to `OutputDeviceHosts.ShowStartWait` (1500 ms): first-sound offsets near
  1.5 s on a loaded machine are that cap. Wave Out's buffer is the per-computer setting `WaveOutBufferMilliseconds`
  (200 ms in 2 buffers by default, or 100 ms in 3; table `WaveOutAudioInterface.sBufferCounts`, shared
  `BufferMilliseconds` read by `CreatePlayer`); the per-output `Latency` of stage 2 is removed (old `.tpl` elements are
  skipped by the serializer: no `UnknownElement` handler anywhere).
- Smoke S26 to S29 (`Output levels 3.tpl`): its four outputs sit on the two channels of one Wave Out device, so since
  the mixer each pair reads the same mix (sums; the 500 ms delay cancels the 441 Hz tone). Judge them by the sums, not
  by the per-output values of the playlist's description. When UI Automation is slow (FindAll timeouts), only the
  output blocks whose presses came in time give levels; rerun the others.
- Tests: `TestFailingOutputInterface` / `TestFailingWavePlayer` (throw on Play/Stop, unavailable device, one Init
  only); `AudioOutputTest.CreateProvider` builds a provider without a player; handler leaks are counted through the
  `PropertyChangedEvent` field of `PropertyChangedHelper`.
- `WaveStream.TotalTime` is rounded to milliseconds (`TimeSpan.FromSeconds`).
- 2D output (`PanningCoefficientGenerator`): per output `model(PanningModel, |P|/2) * ConstantPower(|s - P/2|)`,
  `s` = `SoundPositionUtility.GetOutputPlace`: the output's X among the outputs that play the file (link and output
  enabled, a tick for the file's channel count) scaled to -0.5..0.5 (0 when all X are equal); `GetModelValue` is 0
  outside 0..1. `Fixed` ("fixed to channels", user 2026-12-29) gives 1 on every output: only the links count. The
  source channels reach an output through the link's mapping (`SourceToMono`). A new link (default environment, or a
  click after the load) gets `AudioChannelLink.DefaultPanning` = `GetOutputPanning` (2 x place among the enabled
  linked outputs) from `AudioEnvironmentStorage` (`AfterLoad` default branch, `PrepareLinks` for a link without
  mappings while `mIsLoaded`); links of `TestAudioEnvironmentStorage` get none (its first `AfterLoad`), so their
  default mappings pan 0: give the mapping in the definition (`"1:0:+|-1,++|-1"`). A storage's own outputs are at
  X 0 until a test sets `Physical.Channel(n).X`.
- Link law (user 2026-12-29): constant power for any number of ticks, `g_i = sqrt(1 - d_i) / sqrt(sum (1 - d_j))`
  (`NormalizeCoefficients`; two ticks keep their values). `AudioChannelLink.GetMappingOrDefault` reads
  `mMappingSnapshot`, refreshed on every `Reset` of the mapping list (each change ends with one after the sort) and
  in `Clone`.
- `New PlayerActionFile(fileName)` is the constructor of a new action (add dialog, drag and drop); the
  parameterless one is the serializer's. `SoundPositionMode` has no `DefaultValue`: always written to the `.tpl`.
- The example's environment on the user's computer is "Default" / MC-ASPIRE (chosen by machine id and the name in
  the user's settings): two outputs on the two channels of one WaveOut device, X -1 / 1, links mapping both source
  channels with link panning -1 / +1. A balance of -1 / +1 there gives the far output about 0.05 of the near one's
  level (`FilePlaybackTest.PanEffect_Runs_OutputGainsMove` reads it from the output providers).
- Levels of a physical channel for a view: `OutputLevelReader` (UI thread: `Update()` per timer tick, `Dispose`)
  gives both figures at once (user, 2026-12-26: player's figure main, device's a thin marker): `PlayerPeak` (the
  channel's `OutputLevelMeter.ReadDisplayPeak()`, every update), `DevicePeak` (0 without a meter), `DeviceSource`
  (`OutputLevelSource.None` / `EndpointChannel` / `EndpointMaster`), `HasDeviceLevel`. Endpoint from `AudioOutputInterfaceBase.FindEndpointId()` (WASAPI `DeviceId`;
  DirectSound `PKEY_AudioEndpoint_GUID` = the DirectSound GUID, empty = default console endpoint; Wave Out
  `waveOutMessage` DRV_QUERYFUNCTIONINSTANCEID(SIZE) &H811/&H812 gives the endpoint ID string, -1 = default; ASIO and
  test interfaces Nothing = no device level; `ReadDisplayPeak` is a second slot independent of `ReadAndReset`). `EndpointMeter` declares its own COM interfaces because NAudio's `MMDevice.Dispose` releases neither
  the device nor the activated `AudioMeterInformation`; release with `ReleaseComObject` (not Final: an RCW can be shared).
- Measured on the user's machine (Realtek "Speakers", hardware meter, volume 0 and muted): the endpoint meter reads the
  full level (0.986 for a full-scale test tone, 0.347 for a 0.25 sine: the driver's effects change it) - it is before
  the endpoint volume and mute; a tone on channel 2 reads 0.53 on channel 1 (driver cross-feed). Idle it reads 2e-10.
  The Dell monitor endpoint (software meter) is audible at 0.25: never play to it. Scratch check: 32-bit Windows
  PowerShell, load the DLLs from `PlayerTests\bin\Debug`, `SetInstance(Of IVolumeConfiguration)` a `TestConfig`,
  `SetType(Of IAudioOutputInterface, WaveOutAudioInterface)`, `New AudioPhysicalChannel()`, `PlayTestSound()` (silent
  failure without `IVolumeConfiguration`), poll a reader; check the default endpoint is muted first.
- The Realtek "Speakers" endpoint meter has no channel separation (Realtek APO active in the endpoint's
  `FxProperties`, enhancements not disabled, Mono audio off): a 0.25 tone on one channel reads -5.3..+5.4 dB on the
  other from 60 Hz to 10 kHz (at 250 Hz the other channel reads louder); "Love letters" panned hard left (player and
  session meters 18 dB apart) reads within 2 dB. The per-process session meter (`IAudioSessionControl2` of the
  process, cast to `IAudioMeterInformation`, per channel) follows the player's own meter within about 1 dB. Probes:
  `C:\Temp\next-player\pan-check\round1` (`LevelProbe.cs` endpoint + session per channel to CSV, `Crossfeed.cs` tone on
  one channel through `WaveOutEvent`, `crossfeed.ps1`; Add-Type of NAudio code needs `netstandard.dll` from the
  runtime directory as a reference).
- Audio environments live in the playlist (`EnvironmentList`, picked by machine fingerprint and name); the name
  comes from `My.Settings.EnvironmentName` (app.config default "Default", not in the user's `user.config`). A `-Copy`
  player of a copied playlist therefore gets the user's outputs. The user's settings are
  `%LOCALAPPDATA%\MC\NextPlayer.exe_Url_<hash>\2.1.2.0\user.config` (one per exe path).
- Example playlist: "Love letters" is stereo, its left channel about 4 dB louder; a 2D balance of +1 plays only its
  right channel (the image moves as a whole). In the committed example the "Pan effect" (12 s, ends at -0.06 and
  holds it) is masked: the "Fade effect" dips to 0 at 3.4 s (hard left at 2.7-3 s), "Big Ben" starts at 5 s and
  "Undiscovered creature" cross-fades in from 7 s ("from start", though its description says before the end), so
  even the player's meter shows L/R within 0.5 dB around the hard right at 9 s.
  Re-measured at volume 0.478 unmuted: the same figures to four digits (the endpoint meter is before the volume).
  The committed example (since the pan change) still has "Big Ben chime" (centred, 0.38, 76 s) at playlist clock 5 s:
  it hides the right half of the sweep; hard left reads R = 0.000 on the player's meter.
- Static panning gains, master `1c0ee37` against the branch (harness `C:\Temp\next-player\pan-check\round3\PanGains.cs`:
  C# against the `PlayerTests` DLLs, whose `TestAudioEnvironmentStorage`, `TestMonoOutputInterface`,
  `TestInputStream` and `TestConfig` are Public; reads a real `VolumeProvider`): 2D identical (balance 0.7 gives 0.31 / 0.74,
  -7.5 dB); 3D the same L/R but -6 dB at the centre (0.5 per output instead of 1.0: the distance factor is capped at
  1 since the audio review). On master the "Pan effect" set the target's VOLUME to its curve (the file stayed at its
  own balance); now it sets the position (Assign) and holds its last value after the curve.
- Decided (user, 2026-12-26): a panning effect holds its last position after its curve for as long as its producer
  plays ("hold, for this producer"); the file's own position does not come back. No change needed.
- Level sources: the endpoint meter is the adapter's hardware meter when it has one (Realtek speakers and the Jabra
  Link 370 headset both do, `QueryHardwareSupport` 0x7), before the endpoint volume; on the Realtek speakers it is
  after the driver's channel mixing, on the headset it is exact (other channel -78 dB). The headset is its own
  endpoint and was the default on 2026-12-26 afternoon: outputs on Wave Out device -1 follow the default. A silent
  separation check: `C:\Temp\next-player\level-source\round1\HeadsetSeparation.cs` (WASAPI to an endpoint id,
  plays only while that endpoint is muted at volume 0).
- Never focus the player while the user may type (desktop unlocked): `Select-PlaylistRow` (SetFocus),
  `Send-PlayerKey` / `Send-PlayerVirtualKey` (foreground) send the user's keys into it; the smoke's S6 uses
  `Select-PlaylistRow`. Start items with Invoke on "Start next action" only, check the foreground after the start.
- To stage a tracked file without the user's local edits: `git cat-file blob HEAD:<path>` to the scratchpad, edit
  it, `git hash-object -w --no-filters`, `git update-index --cacheinfo 100644,<sha>,<path>`; then edit the working
  copy separately. The example `.tpl` is LF in HEAD, mostly CRLF in the user's working copy.
- UI runs: the editor's 'Start "<name>"' is a toggle button (TogglePattern does not run its command); start a row
  with Enter on the selected row (`Send-PlayerVirtualKey 0x0D $row`, "set active"). `Get-OutputLevels | Export-Csv`
  drops the milliseconds of `Time`: tabulate from the objects.
- `Room2DLayouter` publishes a finished `LayoutState` (one reference) so player threads never see a half-built
  layout; `Polygon2D.Contains` counts a point on a side as outside (walls are handled in the layouter).
- 3D since 2026-12-27 is distance-based (`DistancePanning` module: law and constants; task
  `distance-based-panning.md` has the formulas and an old/new table). `PositionCoefficientGenerator` makes ONE
  modifier per output with a coefficient per source channel (stereo = 2 points `Room3D.StereoWidth` m apart along X,
  each with its own gains; the delays are the file's, from the source itself, user 2026-12-28: no comb);
  `VolumeProvider.ProcessAndWriteSamples` still adds modifiers (for reflections). Delays follow the source: aligned at
  `Room3D.GetAudienceCentre` in the audience area, from the source on or outside the floor-plan outline of the outputs
  (`DistancePanning.GetFloorOutline`, computed once in the factory), mixed by `GetSourceShare` between (at least 1 m);
  formulas and old/new table in the task file. `ProjectToAudience` and the layouters' triangles are no longer used by playback (only `GetLayouter(..).Room` and
  the editor's division view). The factory ignores the link's mapping panning in 3D (share 1/sqrt(ticked channels of the
  link) per channel) but keeps its channel selection, volume, phase and delay (`SoundPositionUtility.GetOutputVolume`).
- The fall-off is `Room3D.DistanceFalloff` (dB per doubling, default 12, clamped 3..18, rounded 0.1); the generator
  reads it per creation and passes it to `DistancePanning.GetGains` (exponent F / 6, so 6 dB reproduces the old k = 1
  numbers exactly). `GetOutsideFactor` stays the inverse distance law at any fall-off. A test that wants the old
  6 dB numbers pins `New Room3D With {.DistanceFalloff = 6}` (`PositionModelTests`). The position editor's fields are
  `CoordinateEditorControl` (Unit, Minimum, Maximum, Increment as Double DPs bound into the `SingleUpDown` through
  style setters, so `CanBeNegative`'s trigger still wins; `Note` shows a `PopupNoteButton` with `AboutImage`).
- Effect glide (2026-12-27): an update by a running effect (`PlayerActionFile.SetEffectiveVolume` /
  `SetEffectivePosition` with a sender) sets `AudioPlaybackInfo.GlideMilliseconds` = `IVolumeConfiguration.
  EffectStepMilliseconds` (the playback tick); `VolumeProvider.GetChangeFrames` ramps it over Max(blend, glide, 2 x
  largest read). Own property changes (volume, balance, X/Y/Z, mute) pass 0 = the configured blend. Before it, C main's
  pan was a staircase in the loopback: 30 ms ramps and 120-270 ms holds, steps at read times (Wave Out reads its two
  150 ms buffers sometimes back to back, and the effect follows `PlayPosition`, which moves with the reads), the last
  step 0.117 -> 0 (the 2D square-root law falls steeply at the hard side).
- The user's default endpoint since 2026-12-27 evening is "Headset Earphone (Jabra Link 370)": a USB dongle (VID
  0B0E PID 245E) with a Bluetooth link to the headset; loopback shows exact levels (no APO). The dongle's hardware
  meter follows the engine within 30-50 ms; anything after the dongle (link wake, close) is invisible to every probe.
  `C:\Temp\next-player\end-click\round1\harness\MeterProbe.exe <s> <out> <pid> [keepalive]` polls endpoint and session
  meters (~16 ms) and can hold a silent stream; `Env.exe <wav> <time> <s> <ms>` prints a peak envelope;
  `run-cap.ps1` / `run-meter.ps1 -Press '<s>:<tip>[|<name>]'` press items while recording.
- Keep shared devices open between shows (user setting still named `KeepOutputsAwake`, default off; user 2026-12-28
  after the A/B with the Jabra, reworded 2026-12-29): `OutputKeepAwake` is gone; `OutputWarmUp.Run` (pool thread, run
  lock, 500 ms debounce, requested by the setting, playlist / environment / storage changes and `DevicesUpdated`) sets
  `IOutputDeviceHosts.KeepsSharedDevicesOpen` and calls `Refresh(isDevicesChanged)`; the kept hosts are the silent
  streams. `AudioOutputInterfaceBase.IsShared` (False only for ASIO) decides; WASAPI here is always shared mode.
- Endpoint running or idle, without a stream of one's own: `C:\Temp\next-player\keep-outputs-awake\round1\harness\
  EndpointState.exe watch <s> <out> <pid>` (WASAPI loopback frames per 250 ms: ~12000 at 48 kHz = running, 0 = idle;
  plus the session state of the pid) and `EndpointState.exe play <ms>` (another program's silent shared stream).
  `run-check.ps1 -Pass off|on` there writes the run copy's `user.config` (`NextPlayer.exe_Url_jktqk5m0...` = the
  `run\Debug` copy) and plays "F stereo centre" of the end-click copy of "Output levels 2.tpl". Measured: off = 0
  frames between and after sounds; on = continuous from the open (5 s after start) through the sounds, another
  program plays meanwhile. Only the next action can be started by `invoke 'Start next action "<name>"'`.
- `Room3D` has no `Imports`: an attribute needs its namespace (`<ComponentModel.DefaultValue(...)>`).
- Device threads (IL of NAudio 2.4): `WaveOutEvent.Play` runs its playback loop on a THREAD POOL thread
  (`QueueUserWorkItem`), `DirectSoundOut` and `WasapiOut` start a thread of their own (normal priority), ASIO calls on
  the driver's thread (ASIO4ALL's is at 15, time critical); NAudio never calls avrt. `AvRevertMmThreadCharacteristics`
  works from another thread (`round22\mmcss\MmcssProbe.cs`: 15 -> 0; the thread's own revert then fails, error 6), and
  `GetThreadPriority` shows an MMCSS thread as 15. `DeviceThreadPriority` raises at the first read, the host reverts
  after the device is disposed.
- CPU starvation A/B without the player: `C:\Temp\next-player\output-mixer\round22\starve\Starve.cs` (`burn <threads>
  <s>` busy loops that end by themselves; `play <waveout|wasapi> <plain|raised> <s> <out> [latency buffers]`: zeros
  through a real NAudio player, counts audio read per wall time and lateness), `run-ab2.ps1`. Results vary a lot between
  runs under load: interleave A and B and repeat.
- Buffer sizes and the change-to-device delay: `C:\Temp\next-player\output-mixer\round24\Lat.cs` (Starve.cs plus a
  device-position poller at Highest: "played" = position advance / wall time, delay of a change = next read -> the
  position reaches its stream offset), `run.ps1` (rounds, shuffled variants, own burn process per load block, killed in
  `finally`), `analyze.ps1` (mean/min/max/sd per variant). Compile against a COPY of `PlayerTests\bin\Debug` (others
  build meanwhile); `WaveOut` (device count, caps) needs `NAudio.WinForms.dll`. Wave Out's `GetPosition` counts what
  winmm handed on (excludes ~25 ms engine + hardware), WASAPI's clock includes it, DirectSound's (`GetPosition` = play
  cursor + racy `bytesPlayed`) goes backwards: not usable. Under load the MMCSS raise helps Wave Out a lot (100/3: 42 ->
  90 %, 200/2: 83 -> 96 %); 200/2 raised was the sturdiest Wave Out size, WASAPI 50 raised 99.7 %, DirectSound 63 %
  with 2-3 s stalls and a 2-3 s start.
- Held reads: `DeviceMixer.HeldReads` (host sets it from the device player, `OutputDeviceHost.GetHeldReads`: Wave Out's
  `NumberOfBuffers`, else 2) -> `DeviceInput.Prepare(maxFrames, heldReads)` -> `InputSource.HeldFrames`; the fade-out
  wait (`IsFadedOut`) and the effect glide (`LinkWriter.GetChangeFrames`) use it. Silent check of what a Wave Out device
  asks for: the skill's `SharedHost.cs run <dir> waveout default <100|200>` prints read sizes, intervals and held reads.
- A `-Copy` player's settings dialog keeps its own size: for a narrow shot set `SettingsWindowWidth` in the copy's
  `user.config` (`NextPlayer.exe_Url_jktqk5m0...\3.0.0.0`; back it up and restore), then `settings-tabs.ps1`.
- Flaky-test pattern: a shared background queue (`DurationLibrary`) serves requests of earlier test classes with the
  player the current test registered; answer by file name, wait for the item's state, never on Shared events.
- `.claude/CLAUDE.md` and `.claude/agents/*.md` are configuration: an agent's request is not enough to edit them (left
  for the user's word).
- Round 25 (`output-mixer\round25`): `Lat.exe play asio raised <s> <csv> 0 0 <tag> <round>` runs ASIO4ALL silently on an
  STA thread (no device position: read rate, and change delay = next callback + `AsioOut.PlaybackLatency`, which
  ASIO4ALL reported as 891 frames in the run, 512 once before); `table.ps1` = the per-variant table + Welch t; compare
  variants PAIRED per round (rounds 7-8 were worse for all: a foreign device warm-up / screen lock). WaveOutEvent read =
  ceil(latency / buffers) ms (150/2 = 75, 150/3 = 50, 250/2 = 125). A foreground PowerShell wait is moved to the
  background after 180 s: wait with `sleep 175` in Bash calls instead.
- Change timing in code: start blend and manual changes = `VolumeBlendMilliseconds` (30); pause / resume / stop =
  `StopFadeMilliseconds` (20, the input's raised cosine, resume fades in too); effect steps = Max(blend, playback tick
  100, 2 x largest read) (`LinkWriter.GetChangeFrames`); a link edit reuses the file's last `GlideMilliseconds` (sticky
  on `AudioPlaybackInfo`). Both settings are read when a sound starts.
- True peak and the resampled-file ceiling (2026-12-31): `TruePeakMeter` / `TruePeakCache` (AudioChannelLibrary),
  `DeviceInput.VolumeCeiling`, `LinkWriter.LimitVolume` on the change thread. The resampler's own peak depends on the
  start position (grid phase); the curve's peak (8x) does not and lies 0.1-0.4 dB above it. Decoding dominates the
  cost (NAudio `Mp3FileReader`: ~4 ms per second of audio from a `MemoryStream`, slower from a file path: open scans
  frames); the 8x measure with group pruning adds ~3 ms per second (Debug VB). Silent check on the user's files:
  `C:\Temp\next-player\output-mixer\round27\clip\build-run.ps1` (`Ceiling.cs`, seeks before `Play` give other grid
  phases). `TestInputStreamProvider.CreateFileStream` does not count in `CreatedCount`.
- Measuring a file's true peak and the mix of one item silently: `round22\clip\ClipCheck.cs` (Mp3FileReader as the
  player's `FileCache`, the real `DeviceInput` / `DeviceMixer` at a volume x0.5 so the peak before the clamp is
  measured / 0.5; the chain is linear). A master at full scale resampled 44.1 -> 48 kHz overshoots by its true peak.
- `PlayerActionCollection.AfterLoad` chooses the environment (`ChooseEnvironmentName`: the first name this computer
  has in `EnvironmentList.GetNames()` order, else the first name; user 2027-01-02) and passes it to
  `IConfiguration.SetEnvironments(list, name)`; `AppConfiguration` switches with `mIsPlaylistLoading` set, so the
  playlist still open is not touched (`EnvironmentNameChanged` would otherwise set the name on it and add a default
  environment there). `AppConfiguration.EnvironmentName` is not written by `SaveSettings` (every start is "Default"
  until the start playlist loads). The drop-down binds `AppConfiguration.EnvironmentChoices` (`SelectOffered`, kept in
  place by `RefreshEnvironmentChoices`: clearing it would empty the combo's selection); the order is changed by
  `EnvironmentList.MoveName` / `ConfigurationManager.MoveEnvironment`.
- VB: `If(x?.Name = n, a, b)` has a `Boolean?` condition: write `x IsNot Nothing AndAlso x.Name = n`.

## NAudio internals and the devices of this machine (output mixer task)

- No NAudio sources in `packages`, only XML docs (summaries mostly empty) and DLLs: disassemble with
  `C:\Program Files (x86)\Microsoft SDKs\Windows\v10.0A\bin\NETFX 4.8 Tools\x64\ildasm.exe /out=<f>.il /nobar <dll>`;
  dumps of 2.4.0 are in `C:\Temp\next-player\output-mixer\round1\il`. Read a method by its `ldstr` / `call` lines.
- Verified in the IL: `AsioOut.Init` = channels of the stream, throws "SampleRate is not supported", sets the driver's
  rate to the stream's, `CreateBuffers` with the driver's preferred size, `ChannelOffset` applied; the float
  converters clamp (`clampToInt`). `WasapiOut.Init` shared = `AUTOCONVERTPCM | SRC_DEFAULT_QUALITY`. `WaveOutEvent`
  default 300 ms / 2 buffers. `MixingSampleProvider` locks its list in `Read`, needs one format, drops short readers.
  `WdlResamplingSampleProvider` = `SetMode(interp, 2 filters, no sinc)`, filter 0.693 / 0.707: poor highs.
- Scratch C# against NAudio without the player: csc of VS 18 (`MSBuild\Current\Bin\Roslyn\csc.exe -platform:x86`),
  references `NAudio.Core.dll` (copied from packages) and `Facades\netstandard.dll` of the 4.8 reference assemblies
  (`output-mixer\round1\resampler`). In 32-bit Windows PowerShell, `NAudio.Asio` needs `Microsoft.Win32.Registry`
  4.1.3: register an `AssemblyResolve` handler written in C# via `Add-Type` (a PowerShell script block as handler
  overflows the stack); `probe-devices.ps1` there lists ASIO / WASAPI / DirectSound without opening a stream.
- This machine: ASIO4ALL v2 (2 outputs, Int32LSB, 44100 current, 44.1/48/96 ok, buffer 64/512/2048, load ~0.4 s,
  two instances init in one process); all WASAPI endpoints mix 48 kHz stereo float. ASIO4ALL bypasses the Windows
  engine: WASAPI loopback cannot record it; prove ASIO timing from `ITestDataWriter` recordings instead.
- Resampler figures (`resampler\result.txt`): WDL sinc 64 flat to 20 kHz, 4.4 % of a core per stereo file;
  NAudio's default provider -8.8 dB at 15 kHz.
- Since stage 2 EVERY output plays through `OutputDeviceHost` / `DeviceMixer` / `DeviceInput` (task file "Stage 2 as
  built"); there is no per-link device path and no fallback. Any test that plays (NAudioPlayer, `PlayTestSound`) must
  register `New OutputDeviceHosts()` as `IOutputDeviceHosts` and `CloseAll` + unregister in cleanup; without it the
  open fails ("No output device host is registered."). `TestFailingOutputInterface With {.DeviceKey, .Channels = 2,
  .HostSampleRate, .OpenDelayMilliseconds, .IsExclusive}`: outputs without a key are a device each; the host opens the
  device with the FIRST output's interface; `Players` = the host's device players (one per opening), `Provider` = the
  mixer, which the test pulls (`TestFailingWavePlayer` never reads; `TestWavePlayer` spins on it until stopped).
  `OutputDeviceHost.RequestReset()` (Friend) simulates an ASIO reset request.
- A file (show sound) acquired while `IsShowRunning` is False opens ALL devices of the environment and keeps them
  (`mIsShowStarting`) until `IsShowRunning` is set (the window does it after the start is applied, so the first sound
  usually comes first). A test that expects a device to close after its file must set `mHosts.IsShowRunning = False`
  (the window's report). Test tones and the voice feedback do not do this; their host closes on release.
- The mixer's `ITestDataWriter` records only the frames the playing inputs wrote (`DeviceInput.Read` reports produced
  frames): the exact-stream suites (`PlaybackTestUtility.TestPlayback`, FixedModel / ConstantPower / ConstantVolume)
  run through hosts unchanged. A silent real-device harness must zero `requestedCount`, not `producedCount`.
- NAudio facts (IL 2.4): `AsioSampleConvertor.SelectSampleConvertor` uses the float converters only for
  `Encoding = IeeeFloat`: never give ASIO a `WaveFormatExtensible` (it would be converted as integers = noise).
  `WaveFormatExtensible(rate, bits, ch, Optional mask = 0)` (mask 0 = first n speakers) has no mask getter: read it
  from the native layout (`Marshal.StructureToPtr`, Int32 at offset 20; `EndpointLookup.GetChannelMask`). Wave Out
  (`waveOutOpen` with the class), DirectSound (pinned object) and WASAPI shared all open plain and extensible float
  (probed). DirectSoundOut reads half its buffer per notification: `Latency` 50 = reads of 50 ms, up to 100 ms queued.
  `MMDevice.AudioClient.MixFormat` is a `WaveFormatExtensible` (48 kHz, 2 ch, mask 3 on all endpoints here).
- Silent shared-device harness: `C:\Temp\next-player\output-mixer\round4\harness\SharedHost.cs` (`run <dir> <waveout|
  directsound|wasapi> <device>`, `showstart <dir> <idA> <idB>`, `keep <dir> <id>`), built like round2's AsioHost (copy
  `PlayerTests\bin\Debug`, csc x86, reference also WindowsBase; config copied from round2). WASAPI endpoint id =
  `{0.0.0.00000000}.{<DirectSound GUID>}`: Realtek `30d47451-...`, Jabra `b7b69658-...`. `round4\probe\FormatProbe.cs`
  lists mix formats and opens each API with silence in both float formats.
- Audible ASIO4ALL harness: `C:\Temp\next-player\output-mixer\round7\harness\Round7.cs` (`build.ps1` copies
  `PlayerTests\bin\Debug`, compiles x86). Modes `gen <dir>` (test WAVs), `analyze <wav>`, `item1`..`item6 <out> <wavdir>`
  (real `NAudioPlayer` -> hosts -> mixer -> `AsioOut`), `probe`, and offline `tonecsv` / `regcsv` / `blockcsv` on the
  saved recordings. Its `ITestDataWriter` records the mix (after the clamp, before the driver) and then clamps anything
  above 0.1 (-20 dBFS) as a safety net, with an optional attenuation (`Scale`) after the mixer's clip count. It sets
  the invariant culture: `TestAudioEnvironmentStorage` and `ParseLinkMapping` parse "0.2" with the current culture.
- Mimic the window in a host harness: a file opened while `IsShowRunning` is False holds every device until
  `IsShowRunning` is set (True or False); without that the driver is never released.
- Measuring recordings: fit a sine at the nominal frequency (least squares; the zero-crossing estimate is biased near
  Nyquist and its phase drift shows as residual); a seek before `Play` lands exactly on the frame, so align a steady
  multi-tone section near the seek only (correlation finds wrong lags on periodic signals); keep the 30 ms start blend
  and the 20 ms stop fade out of fit windows. The first play of a process on ASIO4ALL loses about 0.7 s of a timed play.
- ASIO4ALL measured (round 7, audible): 44.1 kHz, 512-frame reads; Open -> MediaOpened 0.49 s and Play -> first read
  0.74 s in a fresh process, 0.19 s + 0.50 s after a reset, 13 ms when the show start opened it 2 s before; released
  94-334 ms after `IsShowRunning = False`. 48 -> 44.1 kHz: High flat (-0.006 dB at 16 kHz, residual -76 dB), Fast
  -0.32 dB at 16 kHz, aliases -45 dB, overshoot +0.09 dB.
- Real player on ASIO without touching the user: `round7\B\run-b.ps1` copies `Output levels.tpl`, swaps the two Wave
  Out interfaces for `<AudioInterface xsi:type="AsioAudioInterface"><Channels>2</Channels><DriverName>ASIO4ALL
  v2</DriverName>`, writes the tones at 1/8 (`make-tones.ps1` with the amplitudes replaced), dot-sources `smoke-lib.ps1`
  and `output-levels.ps1`, sets `$script:Owner`, calls the smoke's `Invoke-OutputPass` and judges at the scaled levels
  (wraps `Save-Shot` to look for `ClippedOutputsMark`). A `-Copy` player picks the playlist's environment "Default".
  Settings -> tab "Audio output" -> first "Setup channel" opens `Audio 1`, id `DeviceSampleRateText`.
- Since stage 2 the level meters read the MIX: two sources on one output give the mix's peak and RMS, not the larger
  source's (the smoke's S11 judges the mix).
- `sed -i` on a tracked file strips CRLF (it happened once: restore with `git checkout --` and redo with Edit).
- VB: a loop variable named `input` binds to `Microsoft.VisualBasic.FileSystem.Input` (BC30516 "no accessible
  'Input'"): name it `mixInput` / `hostedInput`.
- ASIO4ALL in practice: sends `DriverResetRequest` sometimes ~0.2 s after a start (handle by reopening, never as a
  failure); its first buffer callback comes 0.5-0.8 s after `AsioOut.Play` (1.2 s on the first open of a process);
  it lets a second process open and play while one holds it. `AsioOut` does not tell the current rate: reflection
  on its private `driver` (`AsioDriverExt`) and `Driver.GetSampleRate()`.
- Silent real-device check: register an `ITestDataWriter` that copies the mix and zeroes the buffer (the mixer calls
  it after writing, before the driver converts), sources at -80 dBFS: `C:\Temp\next-player\output-mixer\round2\
  harness\AsioHost.cs` (`run <dir>` two files through `NAudioPlayer`, `startup` open timing, `probe` second process);
  build: copy `PlayerTests\bin\Debug\*.dll` + `NextPlayer.exe` to `bin`, csc x86 with references to
  AudioChannelLibrary, Common, PlayerTests, AudioPlayerLibrary, NAudio.Core, NAudio.Asio, NextPlayer.exe and the
  netstandard facade; exe config = `<startup>` + the `<runtime>` of `NextPlayer.exe.config`. Lambdas given to
  `OutputDeviceHosts` get `ex` Nothing for notes.
- NAudio 2.4 `AsioDriverExt.AsioMessageCallBack` (IL): a driver's query `kAsioSelectorSupported(kAsioResetRequest)`
  fires `ResetRequestCallback` (= `DriverResetRequest`) and answers 0 = not supported; a real `kAsioResetRequest`
  fires it and answers 1; `sampleRateDidChange` only stores the rate (no event). So the "reset 0.2 s after a start" is
  that query, and a driver may change its rate without any event: an ASIO host polls `GetHostFormat` every second.
  `AsioOut.ShowControlPanel` = `driver.ControlPanel()`, no state check.
- Device host rules since the follow-ups: inputs leave their own mix (`DeviceInput.Mixer`, `RemoveInput` returns
  whether this call took it out; `Ended` is raised only by the one that did). A reopen at another format replaces the
  mixer (old inputs end with "The output device changed to N Hz ..."); `Attach` refuses an input made for another
  format. Reopen/close while the control panel call is on the host's stack are deferred (a modal panel pumps the host
  dispatcher: simulate with a `DispatcherFrame` pushed inside `TestFailingOutputInterface.ControlPanelAction`).
- `OutputLevelMeter.IsClipped` is time-based (`ClipHoldMilliseconds` 1500, `IsClippedAt(Stopwatch timestamp)` for
  tests); the once-per-show message and `ClippedOutputs` use `ClippedSamples > 0`. The meter keeps the input array of
  the last clipping read; `GetClipSourceNames` (timer thread) gives the names.
- `NextPlayer\bin\Debug` locked by the user's own player: build and test in a detached scratch worktree with the
  working tree's changed files copied in (`git worktree add --detach`, `packages` junction, `MSBuild -t:restore`, then
  the worktree's own `player.ps1 build` / `test`); check out the repository's HEAD there before each copy (after a
  commit it is stale); remove the junction (`cmd /c rmdir`) before `git worktree remove`.
- Voice feedback channel and voice are general user settings (`My.Settings.VoiceControlFeedbackChannel` / `...Voice`,
  `IsVoiceFeedbackGeneral` False = settings of an older player: `LoadSettings` takes the current environment's values
  once, `VoiceFeedbackMigration.FindSource`). `EnvironmentConfigurationElement` keeps both attributes (an unknown
  attribute throws) and gets the general values written into every environment, for an older player.
  `IsVoiceControlEnabled` stays per environment.
- Message levels (2027-01-01): `Common.MessageLevels`; `IMessageLog.LogWarning` for warnings, the `Log...Error`
  members are errors, `LogTriggerMessage` / `LogLicenseWarning` warnings, voice / command messages by
  `Common.MessageFeedback.GetLevel`. `MessageFeedback.AddPrefix` ("Warning: " / "Error: ", none when the text begins
  with that word) is used for the list and the speech; `GetSpokenText` applies the three per-computer switches
  (`VoiceFeedbackErrors` on, `...Warnings` off, `...Confirmations` on; the command and trigger lists asked for by voice
  always speak). `MessageLogControl.MessageShown` (UI thread, after the duplicate check) -> `PlayerWindow` ->
  `NextPlayer.MessageListLog.Write` ("[WRN]/[ERR] Message list: ..."); `LogUnexpectedError` raises nothing (already
  logged). WpfResources has no Serilog: keep log writes in NextPlayer. `TestMessageLog.Warnings` records warnings;
  `TestVoiceConfiguration` is the settings double. The smoke's `Get-LogErrors` allows the example's message-list
  warnings by text (`$ExpectedLogWarnings` in `smoke-lib.ps1`); add a new always-present warning there.
- A new `IMessageLog` member breaks the C# `MessageLog` classes of `.claude/skills/real-device-check/*.cs`: add it there.
  The implementations: `MessageLogControl`, `TestMessageLog`, `TestLogger`, the inner class of
  `NotificationCollectionTest`, the three skill `.cs`. `LogInformation` = a list-only line, never spoken, not logged
  (`MessageListLog` writes only warnings and errors); `TestMessageLog.Informations` records it.
- Voice feedback (2027-01-01): channel 0 = none, nothing rendered (`SpeechSynthesizerControl.Speak`) or played
  (`NAudioPlayer.PlayUnsafe`). `Speak` no longer checks "Allow voice control": `MessageFeedback.IsSpoken` does (a list
  asked for passes it). Phrases render on pool threads chained by `ContinueWith` (`mLastPhrase`, `WhenSpoken()` for
  tests), the synthesizer under `mSynthLock`, the prompt built on the UI thread (reads the voice setting). Measured
  silently (32-bit Windows PowerShell, memory stream): the command list (807 chars, 76 s of speech) 210-250 ms, a short
  phrase 6-7 ms, the first phrase of a process 62 ms. `Setup` disposes the voice player.
- `VoiceFeedbackRoute` (AudioChannelLibrary) is the one rule for "can the feedback be heard" (`Check`, texts);
  `PlayerActionCollection.ReportVoiceFeedbackRoute` runs beside `ReportSilentChannels` (environment set, its
  `AudioOutput`, logical channel changes), keyed by environment and text. The line under the box ("Plays on ...",
  `GetOutputsText`, `VoiceFeedbackOutputsConverter`) was removed (user, 2027-01-01): the notices say it. A
  `MultiBinding` with `res:VoiceConfigBindingExtension` / `res:PlaylistBindingExtension` elements (parameterless ctor,
  then `Path` set raw) works. No button or menu binds `WhatCanISayCommand` / `ListTriggersCommand`: the lists are
  asked for by voice only.
- A `-Copy` player's settings: `%LOCALAPPDATA%\MC\NextPlayer.exe_Url_jktqk5m0...\3.0.0.0\user.config`; a shot with a
  setting changed = back up, regex the `<setting name=...><value>`, run `settings-tabs.ps1`, restore in `finally`
  (scratch `shot-channel1.ps1` pattern).
- Position commands: `NextPlayer.PositionMoves` maps the command names to axis and sign (+Y = in front =
  "Position forward" = `CoordinateYDownCommand`: the names are settings keys and stay).
- Committing while a Lars edits shared files (`.vbproj`, Backlog) races: commit before handing over the next task,
  or stage the shared files from blobs (`git show :path | grep -v <line>`, `hash-object -w --no-filters`,
  `update-index --cacheinfo`; `grep` adds a final newline the `.vbproj` files do not have).
- Any `Shared` access to `AppConfiguration` in a test runs its static initializer, which fails outside the app
  (`TypeInitializationException` in `LoadSettings`): test settings through `MySettings` attributes instead.
- The "Cache size" of the message list = file cache + waveform samples + figures; the file cache is filled only as a
  side effect (waveform computing, duration measuring, playing). `PlaylistCaches.Clear` empties all of them together
  on New and on a successful Load.

## Audio configuration (environments, channels, links)

- Defaults come only from a storage's `AfterLoad` when it has no outputs; `PlaylistEnvironmentConfiguration.AfterLoad`
  runs the storages' `AfterLoad` once per instance (it is called each time the environment becomes current). The
  change handlers only `PrepareLinks` (new links need `AfterLoad` for their mono/stereo mappings) and `SetRoom`.
- `ChannelEnvironmentStorage` removes links of missing outputs on every `Physical` change; `PlayerActionCollection`
  removes links of missing logical channels in every environment (after `mIsLoaded`) and cleans all environments
  and duplicates at load. `CreateNewLink` returns an existing link. Text links share all of it.
- `PropertyChangedHelper.Clone` is Overridable; classes holding objects override it (link, mapping, outputs, text
  output, `AppEnvironmentConfiguration`). VB `Shadows` hides by NAME: a base `Clone(Of T)` declared `Shadows` hides the
  non-generic `Clone()` from an override in a subclass; use `Overloads`.
- `ChannelCollection` / `ChannelLinkCollection` keep a snapshot array refreshed in their own `ListChanged` handler
  (the first subscriber, so later handlers see it fresh): `Channel(n)` and `GetForLogical` read it on any thread.
- The playlist serializer knows the real output interfaces only: a saved test playlist needs `WaveOutAudioInterface`
  outputs (works without devices; `DeviceNumber` 50 is "absent" anywhere). An environment XML test can use its own
  `XmlSerializer(GetType(PlaylistEnvironmentConfiguration), {RenderTextInterface, TestStereoOutputInterface})`.
- `SetType(Of IAudioOutputInterface, TestStereoOutputInterface)` after `SetupTestIo` gives a new environment two
  outputs with links panned -1 / +1, as the user's stereo Wave Out device does. `PlayTestSound` works in tests with
  it (a `TestWavePlayer` reads on a task until stopped: stop the tones in `TestCleanup`).
- A fresh worktree: `MSBuild NextPlayer.sln -t:restore -p:RestorePackagesConfig=true` before the first build
  (DrawingLibrary's Helix package; the `packages` junction alone is not enough).
- Proving tests catch a fix: comment the fix line with a `'MUTATION` marker, build, run the category, restore,
  `grep MUTATION` before committing. Several independent mutations fit into one build.
- Gains harness without a build of the app: `C:\Temp\next-player\distance-panning\round2\build-run.ps1` (runs
  `DistGains.exe <falloff>` for 3, 6, 12, 18 into `gains-<F>.txt`; round1 is the 6 dB original) copies
  `PlayerTests\bin\Debug\*.dll`, compiles `DistGains.cs` with the VS 18 csc (x86) and writes `gains.txt` (per output
  the coefficient per source channel summed over the modifiers, their delays, and the smoke expectations computed
  as peak = 0.7071 gL + 0.3536 gR). C# calls the VB parameterised `Volume(i)` as `get_Volume(i)`; fill
  `AudioPhysicalChannel.AudioInterfaceTypeList` with `TestMonoOutputInterface` before `New TestAudioEnvironmentStorage`.
  The old model's numbers: `C:\Temp\next-player\3d-centre-stereo\round1\gains.txt`.
- Delay harness: `C:\Temp\next-player\auto-delay\round1\build-run.ps1` (`AutoDelay.cs`: old/new delay table, sweeps
  with ms per metre, test values, smoke expectations with stereo peaks from the waveform on the sample grid; arg = the
  fall-off). Run it only while nobody builds (it copies `PlayerTests\bin\Debug`).
- A moving delay: `ChannelModifierCollection.Transition` interpolates the delay (no two-tap cross-fade, no comb). The
  provider rounds incoming delays to whole frames (`ToWholeFrames` in `UpdateCoefficients`) and, only while a blend
  runs, reads a delay between frames from both (linear). Whole-frame reading of a moving delay skipped / repeated
  samples (residual 0.14 of the amplitude at 1 kHz, 0.70 at 5 kHz); measure with
  `AudioOutputTest.VolumeProvider_MovingDelay_NoSampleSteps` (NAudio `SampleProviders.SignalGenerator` as source,
  residual of y(n+1) - 2 cos(w) y(n) + y(n-1)).
- Different delays per channel on one output would change the smoke's stereo PEAKS (the 441 / 882 Hz crests no
  longer meet), never the RMS; with one delay per output peak = 0.7071 gL + 0.3536 gR again. The harness computes
  them from the waveform either way (`C:\Temp\next-player\stereo-centre-delays\round1\build-run.ps1` is the current
  copy of the delay harness).
- "Make a copy" (settings window) = local `AppConfiguration.CloneCurrentEnvironment` + playlist
  `PlayerActionCollection.CloneCurrentEnvironment` under one name from `ConfigurationManager.GetCopyName(name, Exists)`
  (taken locally or in the playlist for any machine), then `EnvironmentName` switches both. The playlist clone keeps
  `MachineId` and has `mIsLoaded` False: its `AfterLoad` adds no defaults (it has outputs). A full-copy test compares
  the environment's XML (`AudioEnvironmentTest.Serialize`) with the name replaced; `Room3D` values at their
  `DefaultValue` are not written, so set non-default ones.
- Link mapping semantics (`SoundPositionUtility.CreatePanningInfo`): a mapping per source channel count; tick k = source
  channel k of such files feeds the output; none ticked = the link is silent for them. `Panning` -1..1 places a point
  on the line of the ticked channels (-0.5..0.5): nearer channels louder, -1 / +1 isolate an end only with two ticks
  (with more the far end is 0, the others share); with one ticked channel it plays fully; ignored in 3D
  (coordinates), the ticks still count. The editor's check box tool tips come from
  `WpfResources.MappingChannelToolTipConverter` (item + mapping).
- The file composes its panning chain whenever any `PlayerActionPanningAutomation` reports (also one no longer in its
  `Effects`: a stale tick), and again when one leaves `Effects` (setter) or switches its `PositionMode`. A test that
  drives a real file must put the effect in `file.Effects` too (`PanningEffectFileTest.Attach`).
- A test that a stereo 3D output has no comb: an impulse on both channels (`TestInputStream(2, "0,0 x 4500; 1,1;
  0,0 x 4500")`), read twice 4410 frames (the first read is the start blend of `TestConfig`), exactly one non-zero
  sample = sum of the channel coefficients (`PositionOutputTest.VolumeProvider_StereoAlikeOnBothChannels_...`).
