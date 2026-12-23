# "Play from here" mark on a file

Status: BUILT 2026-12-23 on `feature/triggers-survive-edits`, committed together with `triggers-survive-edits`: UI
(Wendy) and model (Claus), 45 tests, full suite 583 of 583, UI smoke suite 8 of 8. Checked in the player through
UI Automation (Vibeke, 19 checks; the defects found are fixed). Next: the user's word on skipped cross-fades (see
Open); the checks that need the real mouse (hover, drag, right click, double click, tab order, a `Ctrl+M` key
press: `C:\Temp\next-player\play-from-here-mark\round4\scripts\round5-mouse.ps1`, on an unlocked desktop nobody
touches); the manual text (`LocalHelp.rtf` does not mention the mark).
Accepted by the user as they are: the Black and white skin's weaker "marks exist" signal, "▶ mm:ss" in the Next
panel, a mark below one second shown as 00:00.
Design and mock-up: `C:\Temp\next-player\play-from-here-mark\round1\design.md` (Anna; the decided state, with the
hand-offs and the checks).


## Goal

The operator puts a mark on a file action: "play from here". The next "Play" of that file starts at the mark
instead of at the beginning of the file. Meant for rehearsals: repeat a scene from a given place without touching
the show's own start position.


## What is known

- A file action (`PlayerActions/Data models/PlayerActionFile.vb`) has `StartPosition` and `StopPosition`: the
  trimmed part of the file, saved in the playlist (`StartPositionMilliseconds`, `StopPositionMilliseconds`), shown
  on the waveform by `StartStopOverlayControl` (`NextPlayer/Skins/PlayPositionControl.xaml`).
- Where the playback starts: `PlayerActionFile.PrepareStart` / `PrepareStartAt(position)` set the play position,
  `Start` then sets the player's position from it. `Stop` (not a pause) and the natural end put the position back
  to `StartPosition` (before, the base class set it to zero afterwards).
- The waveform with the position is `PlayPositionControl` (`WpfResources/Controls`), used in the playlist row
  (`NextPlayer/Skins/PlaylistControl.xaml`) and in the action editor (`NextPlayer/Skins/PlayerActionControl.xaml`),
  bound to `PlayPosition`. Setting `PlayPosition` from the UI seeks a playing file and raises `PositionChanged`,
  after which `AudioManager` recalculates the triggers.
- The playlist clock is `StartTime + (PlayPosition - StartPosition)` of the main producer
  (`AudioPlaybackLibrary.AdjustPlaybackTime`); the anchor of an action keeps its start time and an end base.
- "Play" in the window is one of: next (`PlayNextCommandExecuted`), again (`PlayAgainCommandExecuted`, restarts the
  active main action), start of the selected item (`SetActiveCommandExecuted`, double click). All go through
  `IAudioManager.Play` / `Restart`, so the mark works for all of them when it lives in the action.
- A mark for "start the playlist from this item" exists already: "set next" (`SetNextCommandExecuted`).


## Decisions (user, 2026-12-23)

- The mark is a position on the waveform of a file action. It is a rehearsal tool, not used in production.
- It is temporary: never saved in the playlist (`<XmlIgnore>`, the `.tpl` format does not change, setting it does
  not make the playlist "modified").
- It stays until the operator removes it; playing from it does not clear it.
- Only a manual "Play" honours it (next, again, start of the selected item). A file started by a trigger or a
  cross-fade starts at its start position as always.
- Setting, removing and showing the mark must work without a right click.
- Design answers (Anna's questions 1-9): the mark is set by eye in a lane above the editor waveform, and the lane
  changes its background slightly on mouse-over; a parallel file started by hand starts at its mark; a file
  started by a trigger or cross-fade may carry a mark, shown hollow; the "remove all marks" button sits in the
  transport bar, red while marks exist; no reminder line after "reset the list" or "start the playlist"; keys
  (below) and phrases "Mark here", "Remove mark", "Remove all marks"; no per-environment
  switch; a stopped, marked file keeps its indicator at the start position, only the flag shows the mark;
  "replace file" keeps the mark.
- Keys: `Ctrl+M` sets the mark (a bare `M` is too easy to hit during a show), `Shift+M` removes it, `Ctrl+Shift+M`
  removes all marks.
- A "from start" trigger of a dependant whose time the mark skipped is not started (user, confirmed): a start from
  the mark has no clock jump to catch up on, and a rehearsal from the middle would otherwise fire every skipped
  cue at once.


## What exists

UI (Wendy): controls `WpfResources/Controls/PlayFromMarkLane.vb` with its automation peer (id `PlayFromMarkLane`,
a range value in ms) and the flag in `StartStopOverlayControl`; skins `NextPlayer/Skins/PlayFromMarkLane.xaml` and
the mark styles in `PlayPositionControl.xaml`, `PlaylistControl.xaml`, `PlayerActionControl.xaml`, `Graphics.xaml`,
`Buttons.xaml`; the three commands with keys and voice phrases (`Common/Voice commands/CommandList.vb`). With no
mark the window looks as before. A mark set or removed without a command (the lane, the editor field, UI
Automation) re-queries the mark buttons at once: the list reports `HasPlayFromPosition` and
`PlayerWindow.ActionListChangedHandler` calls `CommandManager.InvalidateRequerySuggested` (seen in a run, no input).
Beside the mark, on the same waveform: the start and stop lines of the trimmed part are grabbed 3 DIP on each side
of the 1 DIP line (`StartStopOverlayControl.StartLineGrabMargin` / `StopLineGrabMargin`, `WaveSplitterTemplate` in
`Skins/GridSplitter.xaml`); never outside the waveform, and between close lines only up to the middle.

Model (Claus):

- `PlayerActionFile`, all `<XmlIgnore>`, `<IgnoreForReport>`: `PlayFromPosition As TimeSpan?` (Nothing = no mark;
  written two-way by the lane and the editor field), `HasPlayFromPosition` (overrides a base property of
  `PlayerAction`, so the list reports it by name and the window re-queries the mark commands),
  `CanSetPlayFromPosition` (the file can play: not `IsLoadingFailed`, `HasDuration`, duration above zero; the lane
  and the mark buttons bind their enabled state to it), `IsPlayFromPositionUsable` (`CanSetPlayFromPosition` and
  start position <= mark <= duration - stop position; notified also when those change), and
  `UsablePlayFromPosition` for the library. Not saved, not copied by `Clone`, not "modified" (the item's
  `IsSaveNeeded` ignores `XmlIgnore` properties, and the list sees a derived property without attributes, which
  does not count as a structure or trigger change). A new mark on an item whose `DelayType` is not Manual writes
  "<name>: the mark is used only for a manual start." to the message list and speaks it.
- `ISoundProducer.UsablePlayFromPosition` and `PrepareStartAt(position)`; `AudioActions.StartPositions` carries
  the decided position from the library to the UI thread (`AudioManager.ProcessActions`, mirrored by
  `TestPlaybackDriver`).
- `AudioPlaybackLibrary`: `Play(act, interruptType)` is the manual path (next, again, start of the selected item, a
  parallel's key or button), `Play(act)` the trigger path; only the manual path uses the mark. A start from the
  mark sets the action's `StartTime` back by the skipped part (as a start followed by a seek): the playlist clock
  goes on from now, "after end" and "before end" dependants count from what is left after the mark, a "from start"
  dependant whose time lies after the mark fires in step with the file, one whose time the mark skipped is not set.
  The library writes "<name>: playing from the mark at mm:ss." (and speaks "Playing <name> from the mark.")
  through `IMessageLog.LogCommandExecuted(CommandMessages.StartedFromMark, ...)`; the window then does not speak its
  own "Playing <name>." (`PlayerWindow.LogStarted`).
- `PlayerWindow.xaml.vb`: `HasMark`, `SetMark` ("Mark at mm:ss."), `RemoveMark` ("Mark removed."),
  `RemoveAllMarks` ("{n} mark(s) removed."); texts in `MessageLogControl.LogCommandExecuted`.
- The play position of a paused item is never set; the mark applies only at a start.
- Tests: `PlayerTests/Audio tests/PlayFromMarkPlaybackTest.vb` (driver: manual starts main, parallel, selected,
  again; trigger, cross-fade and clock starts ignore the mark; mark outside the played part or removed; stop and
  pause; the dependants' triggers; a cross-fade successor, also with the example's values; seek after a start
  from the mark) and `PlayFromMarkModelTest.vb` (the three
  notifications, the played-part rule, "modified", the XML of a saved list, the warning, stop).
- Not seen in a run yet: the mark with the mouse and the keys, the hollow and dimmed states, the other two skins,
  the voice texts.


## Open

- A skipped cross-fade (the user expected it to start). In `All features example.tpl` "Undiscovered creature" is
  `MainCrossFade`, `TimedFromStart`, `LastProducer` (= "Love letters"; the parallels do not count), `DelayBefore`
  7 s, which is also its fade-in length: it starts 7 s after "Love letters" starts and, as every cross-fade start,
  stops "Love letters" at once (Backlog: the cross-fade cut). The comment above it ("15 seconds before ... is
  finished") does not match the data. So the show plays "Love letters" 0-7 s only; a mark at 00:30 skips the
  cross-fade (and the "Fade effect" at 0 s) by the decided rule, and "Love letters" plays 30-43.2 s alone, then
  nothing follows until "Next". A mark before 7 s cross-fades in step (tests `CrossFadeExample_*`). The same loss
  hits a "before end" cross-fade when the mark lies inside its window (mark at 58 s of 60, cross-fade 5 s before
  the end): not set, no message, the next item never starts; untested, as the rule is open. Options for the user:
  - A, as built: skipped cues of any kind are not started (the before-end window case included); add a message
    line per skipped cue ("<name>: skipped by the mark.") so it is not silent.
  - B, a skipped cue that starts a main item (cross-fade or not) starts at once: "Undiscovered creature" fades in
    at the start and cuts "Love letters" at once, so nothing of the marked part is heard; effects stay skipped
    (the "Fade effect" curve would otherwise run at 00:30, a place the show never plays it at).
  - C, every skipped cue starts at once (the seek-forward rule): B plus the "Fade effect" running from 00:30.
  - D, a skipped cue that starts a main item starts when the marked file ends: "Love letters" plays 30-43.2 s,
    then "Undiscovered creature" starts with its fade-in, without overlap; effects stay skipped.
  Claus recommends D for main items, with A's message line for the skipped effects.
- The mark survives "Reset the list" (nothing but the operator removes it), as the design says.
- Marks on other actions with a duration (text, automation): out of scope unless asked.
