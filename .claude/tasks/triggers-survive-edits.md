Status: DONE 2026-12-23, one reconcile of the pending triggers after every edit, seek and resume, on `master`. The
seek offset came with `start-offset-after-seek.md`, the threading findings belong to `playback-threading.md`; the
rest of Open is in `Backlog.md`. 2027-01-02: disabled and deleted tracks take the effects and parallels that refer to them along.

# Triggers survive playlist edits


## Goal

An automatic start (trigger) stays meaningful when the playlist is edited, also while it is playing: items moved
up or down, added, deleted, enabled or disabled; the anchor of a trigger changed (reference, delay type, delay);
the start or stop position of the file a trigger hangs on changed; the play position moved by the operator.
"Meaningful" means: after the edit the set of pending triggers is what a fresh start in the same state would give,
no trigger fires for an item that is gone or no longer asks for it, and none is lost.


## How it works

- An action describes its trigger with `DelayType` (manual, from start, before end, after end), `DelayReference`
  (playlist clock, action above, sound producer above, time of day) and `DelayBefore`
  (`PlayerActions/Data models/PlayerAction.vb`). The reference is positional: `PlaylistStructureLibrary.ArrangeStructure`
  resolves it to `ReferenceAction` on every list change (skipped, disabled items get none, the last main item has
  no `NextAction`).
- **Anchor records.** `AudioPlaybackLibrary` keeps one `TriggerReference` per action started since the reset
  (`mAnchors`), with a state (`AnchorStates`): Running, Paused (by Stop), Ended (by itself; the end time is final),
  Stopped (by a command or deleted). Dependants trigger only from Running and Ended anchors. The end time is
  computed from a base (playlist time and play position: the start and the start position, moved by a seek) and
  the current duration and stop position; the clock anchors (playlist clock, time of day) are unchanged. A seek
  moves the start time along with the base (now minus what has been played since the start position), so the
  "from start" dependants of a parallel or older reference follow its sound, not the jump of the playlist clock.
- **On start** (`Play`) the dependants of the starting action and the clock items get a trigger at or after the
  last tick, so a zero-delay dependant fires at once. "Next" with "stop previous" drops only the dependants of the
  stopped items; the parallels that keep playing keep theirs.
- **The started action's own trigger** is removed when it starts (`NotificationCollection.ActionStarted`). If it
  was still pending (started by hand ahead of it), its anchor is remembered: neither a reconcile nor another start
  sets that trigger again while the reference keeps that anchor; a new start of the reference (a new anchor) sets
  it again. A reset forgets these records.
- **The reconcile rule** (`ReconcileTriggers`): replace every pending trigger by those a fresh start in the current
  state would give: for every enabled item of the list and every generated fade that is not playing or paused,
  computed from the anchor of its current reference or from its clock, kept only if strictly after the last tick.
  A pending trigger that is no longer in the future is dropped with one trigger message. Nothing happens while the
  playlist is not active.
- **When it runs:** after a burst of edits (`PlaylistChanged`), on resume (`ResumeMain`) and after a seek
  (`RecalculateNotifications`, which first moves the playlist clock with the main producer and recalculates every
  playing or paused end as now plus what is left; a seek back lowers the last tick, so a passed trigger is pending
  again; a trigger passed by a seek forward stays pending and fires on the next tick).
- **Edits** (`PlaylistChanged(snapshot)`): the parallel lists (of the playing items, of the active main action and
  the global ones) are copied first, before anything changes, because the UI thread may rebuild them meanwhile; if
  that fails the library is unchanged and the next snapshot finds the same deletions. Deleted items are found by
  comparing with the previous snapshot; a
  deleted playing or paused item is stopped with its generated fades, forgotten as active or last producer, and
  the clock follows the newest main producer still playing. "Next" becomes the first enabled main item after the
  main item started last (after its first surviving follower if it was deleted). Fade-outs not yet started are
  regenerated when the cross-fade of the following item changed.
- **AudioManager** never calls the library from the change handler: a change that can affect the triggers or the
  structure (`<AffectsTriggers>` now also on `HasDuration`, `Duration`, `StartPositionReadOnly`,
  `StopPositionReadOnly`, which `PlayerActionFile` raises with its start and stop position) posts one
  `TakePlaylistSnapshot` to the UI thread per burst; it copies the list after the edit command has finished, and the
  newest snapshot is given to the library (`mSnapshotLock` keeps them in order). The seek and end handlers are
  attached once per producer and removed when it stops or ends.
- **Robustness** (step 0 of `playback-threading.md`): the unhandled-exception handlers break only when a debugger
  is attached; `PlayerActionFile.StopPlayer` takes the player with `Interlocked.Exchange`, so a "Next" in the
  instant a track ends stops it once, and `UpdatePlayPosition` reads the player once.
- Tests: `PlayerTests/Audio tests/PlaylistEditTriggerTest.vb` through `TestPlaybackDriver` (which mirrors
  `AudioManager`; regions "Started by hand before its trigger" and the seek tests of a parallel reference),
  `AudioPlaybackLibraryTriggerTest.vb`, `NotificationCollectionTest.vb`. `TestFailingList` stands in for a
  parallel list the UI thread changes during a reconcile.


## Disabled and deleted tracks (2027-01-02)

- **Disabled.** A disabled track (an enabled-flag-off sound producer, main or parallel) takes out of play only effects
  and parallels (user 2027-01-02: "Only effects and parallels are disabled"): the main-line effect rows and the
  parallels below it up to the next main row that is not an effect row (they belong to it), the effects and parallels
  whose trigger starts from it ("last action" / "last producer" above; a parallel's from the parallel above in its
  block), the effects whose "last" main or parallel target it is, and in a chain the effects and parallels that
  refer in one of these ways to a row taken out (an effect on a cut parallel, a parallel after a cut parallel).
  `PlaylistStructureLibrary.GetCutOffRows` finds them, `ArrangeStructure` sets `IPlayerAction.IsDisabledByReference`
  (not saved) and arranges them as disabled rows: no reference, no "Next" link, not among the owner's parallels, no
  number, no targets. `ActionValues.IsEnabled` is False for them, so the library sets no trigger, "Next" and the
  chosen "Next" pass them, the offer leaves them out. Their own enabled flag is kept: enabling the track brings them
  back. The row is dimmed like a disabled one, with the tool tip "Not played: it refers to a disabled track".
- Not cut: any main-line row that is no effect (a track, also a cross-fade item starting from the disabled track, a
  text, a slide): its reference re-anchors to the row above (the 2026-12-23 rule), a cross-fade item fades from the
  track above (which gets the fade-out), and its own effect rows and parallels belong to it and stay in play. Not cut
  either: a manual row (its reference is not used), a row on the playlist clock or time of day on the main line, rows
  below a disabled row that is no track (effect, text, slide: rows below re-anchor above), an effect's "All" targets
  (they are the playing rows of the line; only an effect row belonging to the track or with it as its "Last" target is
  cut).
- **Deleted.** `PlayerActionCollection.Delete` (the window's delete command) computes the same rows with the deleted
  tracks as the cutting ones, sets them disabled for real (a saved edit) and writes one line "Disabled N rows that
  referred to 'X'." (`LogInformation`). Rows out of play by another disabled track stay as they are. A move (remove and
  insert) disables nothing; a moved track does not take its rows along.
- A track disabled while it plays keeps playing; its running effect rows lose it as a target and end, its playing
  parallels play on (not offered any more), as before when they moved to the track above.
- The example with "Love letters" disabled (loaded and arranged, 2027-01-02): out of play are "Fade effect", "Pan
  effect", "Chime" and "Chime 2"; "Undiscovered creature" starts from "Flute music" and is its "Next", with "Bounce",
  the slide and the two texts in play.
- Tests: `DisabledTrackTest`, `MissingFilePlaybackTest` ("Effect rows of a track that cannot start"),
  `PlaylistEditTriggerTest` (`DisableReference_*`), `AudioManagerQueueTest` ("Parallel offer").


## Decisions (user, 2026-12-23)

- A trigger that an edit moves into the past is dropped: the item does not start by itself.
- A deleted item that is playing is stopped.
- References are positional: after a move "the item above" is the new neighbour. No change of the `.tpl` format.
- Order of work: full tests around the triggers (Telma), Rene's review of the trigger code, then the fix (Claus).
- All "must be fixed" findings of Rene's review are in scope, also those that need no edit (a clock trigger that
  throws on every tick, stop that throws while a clock trigger is pending, pause and resume, "Next" with playing
  parallels, disabled items, the end time of a start-trimmed file, "Next" to a deleted item).
- A seek forward over a pending trigger starts the item at once. Starting it at the offset by which the trigger
  was overshot is welcome if it is simple; otherwise it starts at its start position.
- A seek back before a trigger that already fired, or an edit that moves a fired trigger into the future, makes
  it pending again: it fires again.
- A playing reference that is disabled keeps playing. Its main-line dependants that are no effects (tracks, also a
  cross-fade, texts, slides) re-anchor to the new neighbour above. Its effects and parallels (user 2027-01-02: "The
  tracks referring to a track being disabled or deleted should be disabled", narrowed the same day to "Only effects
  and parallels are disabled") are taken out of play, and disabled when it is deleted (see "Disabled and deleted
  tracks").
- A manual start of a disabled item still plays it; only triggers check `IsEnabled` (confirmed 2027-01-02).


## Open

- Starting a trigger passed by a seek at the overshot offset is not built (asked as "maybe").
- "Next" after an edit is the item after the main item started last; before, an edit set it to the item after the
  first main item started (a defect found here). To be confirmed by the user.
- Left of Rene's threading findings: queued library calls other than the snapshots can still run out of order (12);
  item properties are read on pool threads while the UI edits them, and `SetActiveActions` writes parallel indices
  from a pool thread (13); the collection still raises every change twice, now harmless (14).
- To check by ear: an edit and a seek while a cross-fade item is pending; deleting the playing file; typing a delay
  in the action editor while its reference plays (every keystroke is an edit).


## Rene's review (2026-12-23)

`C:\Temp\next-player\triggers-survive-edits\round1\rene-review.md`, with his harness `Verify.cs` beside it.
Suspects 1, 3, 4, 5 and 6 are confirmed, 2 and 8 refuted, 7 partly (the notification list is protected, the
playlist itself is read on pool threads while the UI edits it). The fix shape he accepts: one reconcile entry
point in `AudioPlaybackLibrary`, fed with a snapshot of the list taken on the UI thread after the edit command
has finished, run also on resume, after "Next", on seek and on position or duration changes; the nine points
Claus must not get wrong are in the report. Left for separate tasks: generated effects cleared by any structure
edit, the cross-fade cutting the previous track, `NextAction` after overlapping main tracks, time-of-day triggers
after midnight.

Round 2 (`C:\Temp\next-player\triggers-survive-edits\round2\rene-review.md`): one regression (an item started by
"Next" after its reference had ended kept its own trigger and started again), fixed with findings 2 to 4 as
described under "How it works"; his threading part became `playback-threading.md`.
