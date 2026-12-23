# Start a triggered item at an offset after a seek over its trigger

Status: NEW 2026-12-23 (user: "probably a separate task"), not started. Depends on `triggers-survive-edits`.


## Goal

When the operator seeks forward in a playing file over a pending trigger, the triggered item starts at once
(decided in `triggers-survive-edits`). It should start at the offset by which the trigger was overshot, so that
it is where it would have been without the seek, instead of at its start position.


## What is known (Claus, 2026-12-23)

About half a day with tests. The library knows the overshoot when the trigger fires
(`PlaylistTime - notif.Position`). It touches:

- `AudioActions`: an offset per starting action.
- `AudioPlaybackLibrary.GetTriggeredActions` / `Play`: the anchor of the started item gets the trigger time as its
  start time and `StartPosition + offset` as its base position, which keeps the playlist clock formula right.
- `AudioManager.ProcessActions` and `TestPlaybackDriver`: set the play position after `PrepareStart`.
- `PlayerActionFile`: start at a position (`PrepareStart` sets the position asynchronously through
  `mPlayer.Execute`). The "play from here" mark needs the same "start at a position"; build this after it.
- Automations have their own timeline and would have to skip ahead; text and PowerPoint actions ignore the offset.


## Open

- Only for overshoots larger than one tick, otherwise every trigger starts a few milliseconds into the file.
- An offset beyond the end of the item: do not start it at all?
- The same for a trigger that an edit makes due "now"? Today an edit into the past drops the trigger (decided).
