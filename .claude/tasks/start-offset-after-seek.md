# Start a triggered item at an offset after a seek over its trigger

Status: 2026-12-25, built (Claus; tests typed by Lars); on `feature/review-fixes` a seek that a tick reads first is
caught up too, and the tick step follows the measured time (Rene's S2b, S7). The manual describes it (section
5.2). Next: the user confirms the decisions marked "assumed". Not heard in a run (see "Not verified").


## Goal

When the operator seeks forward in a playing file over a pending trigger, the triggered item starts at once, at the
offset by which the trigger was overshot, so that it is where it would have been without the seek. A seek over
triggers ends in the same state as a start from the "play from here" mark at that position
(`.claude/tasks/play-from-here-mark.md`, the catch-up rules).


## What exists

- One catch-up for both: `AudioPlaybackLibrary.CatchUpSkipped(chain, playActions, tickStep)` (was
  `CatchUpWithMark`). It takes the skipped triggers earliest first, a later one seeing what an earlier one did, and
  starts each through `CatchUp` (its own start path, anchored at its trigger time, `AudioActions.StartPositions` for
  the offset, `PrepareStartAt` on the UI thread) or ends it at once (`EndCaughtUp`, `StopTargetsOfEnded`). Skipped
  are:
  - the triggers of the chain whose time has passed: the marked action (a start from the mark) and every action
    caught up, with their dependants from start, before end and after end;
  - the pending triggers on the playlist time that the clock has passed by more than a tick, or that a seek moved
    before the last tick (`NotificationCollection.GetPassedTriggers`). Between two ticks only a seek moves the
    clock, so these are the triggers a seek passed.
- When it runs: at the start of every `GetTriggeredActions` (each tick, each start) with an empty chain, and after a
  start from the mark with the marked action as the chain. The tick step: `timeStep` is the time measured since the
  last tick (`AudioManager` reads `ITickSource.Time`), at least `AudioPlaybackLibrary.TickInterval` (the playback
  tick, set by the manager; 0 in `TestPlaybackDriver` unless a test sets it); the clock's own advance counts up to
  one interval more (jitter). A larger advance is a seek that the tick read before the seek's own operation ran:
  what it passed is caught up as after the seek, not consumed as one tick. A start between ticks uses the last
  tick's step (`mTickStep`, at least the interval). A trigger passed by no more than the step fires as before, at
  its start position; the same holds for a chain dependant of a start from the mark.
- The seek (`RecalculateNotifications`) reconciles with `keepPassed`: a pending trigger that the seek of its
  reference (a parallel file) moved before the last tick stays pending instead of being dropped with "its time has
  passed", and the next tick catches it up. An edit still drops it (`triggers-survive-edits`).
- While the operator pauses, the playlist clock stands: a tick checks only the wall clock and keeps the last tick
  (`GetTriggeredActions`), so a trigger a seek passes during the pause is caught up after the resume. Before, a tick
  during the pause moved the last tick past it and the resume dropped it without a word.
- `SetCatchUpPosition` sets no start position for an offset of zero: the item starts as usual.
- No new message: the message list gets nothing per caught-up item, the log one line each ("Action 'X' starts n ms
  along, caught up." or "... would have ended n ms ago: not started."), as for the mark.
- No `.tpl` or settings format change; `AudioManager` is unchanged (it already applies `StartPositions`).
- `TestPlaybackDriver.Seek(prod, position, tickStep)`: the tick after the seek has the given step (default 0, so any
  overshoot is caught up).
- Tests: `PlayerTests/Audio tests/SeekCatchUpPlaybackTest.vb` (over one trigger, under and over a tick, a parallel
  seek, two chained triggers, an item that would have ended with its after-end dependant, a cross-fade, a stopping
  effect ended and running, a plain effect, a cue, pause-seek-resume, no message),
  `AudioManagerQueueTest.Seek_OverTrigger_DependantPreparedAtOvershoot` (the real manager: the offset reaches
  `PrepareStartAt` in `ProcessActions`) and `PlaybackControlsTest.Seek_SeenFirstByTick_StartsAtOvershoot`,
  `Tick_ClockAheadWithinInterval_StartsAtBeginning` (a seek a tick reads first; jitter).


## Decisions

- Offset only when the overshoot is larger than one tick; a trigger fired by a normal tick starts at its start
  position as before (assumed). One place: the tick step passed to `GetTriggeredActions` by `AdvancePlaylistTime`
  (`TickInterval` 0 and a step of 0 catch up every overshoot).
- A seek is recognised by the clock alone, not marked by the seek: the new position can be read by a tick before
  `PositionChanged` is raised (the setter stores it before it seeks the player), so no mark set by the seek would
  be in time. A main file whose position moves more than one interval beyond the measured time was seeked.
- An offset beyond the end of the item: as the mark catch-up, not started; its end effects (a stopping effect stops
  its targets) and its after-end dependants apply (assumed).
- A trigger that an edit makes due now or in the past: unchanged, dropped with a message (assumed; decided in
  `triggers-survive-edits`).
- A seek back: unchanged (assumed). The clock moves back with the main file, the last tick is lowered, every
  trigger after the new time is set again: an item that fired and no longer plays fires again when the clock
  reaches it; one still playing keeps playing and gets no new trigger; nothing is stopped.
- Message list: nothing new, as for the mark (assumed).
- Playlist-clock items passed by a seek of the main file are caught up too, as far along as they would be
  (assumed: the clock jumps with a seek, unlike a start from the mark, where they are not part of the chain).
  Time-of-day items are not affected by a seek.
- A seek of a parallel file over a pending trigger of its dependant: caught up as well, no longer dropped (assumed).


## Not verified

- Not heard in a run: a seek over a trigger through the waveform needs the mouse (the position indicator is moved
  by a drag; `PlayPositionControl` has no automation peer that sets the value) or a value set through UI Automation
  if one exists.
- A seek during a pause (the waveform of a paused file accepts a click: `IsIndicatorMoveable` follows `IsPlaying` or
  `IsPaused`) has not been done in a run either, for the same reason; the library handles it.


## Manual

In `NextPlayer/Resources/LocalHelp.rtf`, section 5.2 "Controls during the playback", appended to the paragraph of
the waveform bar (Donald): "Moving the position forward brings the show to where it would be had the file played
on: the actions that would have started automatically in the skipped part start at once, as far along as they
would be by now. The rules are those of a start from the mark (section 5.3 "Play from here" mark)." Section 5.3
keeps the full rule (actions that would already have ended are not started, their effects still happen); it is
not repeated in 5.2.
