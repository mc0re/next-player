Status: DONE 2026-12-26, the mark with its catch-up, skin colour, keys, voice and manual (5.3), on `master`. The
user's confirmation of the example's outcome (Open) and the real mouse and key checks are in `Backlog.md`.

# "Play from here" mark on a file

State of 2026-12-24: the first version is on `master` (UI by Wendy, model by Claus). On `feature/mark-catch-up`
(since committed) the library catches up what the mark skipped, "Next" no longer uses the mark (Claus), the mark has
its own skin colour and one look (Wendy; 81 tests in "Play from mark", 6 in "Skins"), and a marked file that the
catch-up cuts at once is reported as ended (Claus). Donald's wording pass is done and the manual has section 5.3
"Play from here" mark (see "Manual"). Next: the user's confirmation of the catch-up outcome in the example (see
Open); the checks that need the real mouse (hover, drag, right click, double click, tab order, the tool tips, a `Ctrl+M` key
press: `C:\Temp\next-player\play-from-here-mark\round4\scripts\round5-mouse.ps1`, on an unlocked desktop nobody
touches).
Accepted by the user as they are: a mark below one second shown as 00:00.
Design and mock-up: `C:\Temp\next-player\play-from-here-mark\round1\design.md` (Anna; the decided state, with the
hand-offs and the checks); the colour: `round7\colours.md` with `mockup.png` (Anna, accepted 2026-12-23).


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
- Only a start from the list and a restart use it: the start of the selected item (Enter, double click, the
  editor's start button, "Play this") and "Play again" (restart, `Z`) start at the mark; "Next", a parallel's key or button, triggers, cross-fades and clock starts
  start at the start position (user, 2026-12-23). The one switch point is `AudioPlaybackLibrary.IsMarkUsedBy`.
- There is no difference in behaviour between a file started by hand and one started by a trigger, so there is
  one look of the mark (no hollow mark, no warning when the mark is set on a triggered file).
- The mark has its own skin colour `PlayFromMarkColor` (DarkSkin `#FFFF7AE0` pink, Rainbow `#FFFF2BD0` magenta,
  Black and white `#FFFFFFFF` white, the user's choice: that skin uses two colours only). It paints the line and pennant fill, the mark time in the row, the fill of the
  "set mark" image and the "Remove all marks" button while marks exist (no longer red). Edges stay
  `ButtonTextBrush`; lane frame and hover, editor field, start and stop lines keep their brushes. Skin editor:
  group "General settings", last row `"Play from here" mark`. A skin file without the colour shows the DarkSkin
  pink (field initializer), so the mark is never transparent.
- "Next" does not use the mark, so the "Next" panel shows no mark time; its waveform keeps the line and pennant
  (they show where the mark is, as the start and stop lines do; the position indicator still shows where "Next"
  starts). The "Now" panel shows the time ("Play again" uses the mark).
- Setting, removing and showing the mark must work without a right click.
- Design answers (Anna's questions 1-9): the mark is set by eye in a lane above the editor waveform, and the lane
  changes its background slightly on mouse-over; a file started by a trigger or cross-fade may carry a mark; the
  "remove all marks" button sits in the transport bar, in the mark's colour while marks exist; no reminder line
  after "reset the list" or "start the playlist"; keys (below) and phrases "Mark here", "Remove mark", "Remove all
  marks"; no per-environment switch; a stopped, marked file keeps its indicator at the start position, only the
  flag shows the mark; "replace file" keeps the mark.
- Keys: `Ctrl+M` sets the mark (a bare `M` is too easy to hit during a show), `Shift+M` removes it, `Ctrl+Shift+M`
  removes all marks.
- A start from the mark behaves as if the file had played from its start position up to the mark: every trigger
  of its chain whose time the mark skipped (effects included) starts at once, as far along as it would be by now
  ("the state the show would be in at this moment"). The edges as built:
  - A file that would have ended by now is not started; its dependants count from that end (chain).
  - An effect without "Stop after" starts that far along its curve (past its end it holds its last value). An
    effect with "Stop after" that would have ended is not started, and the targets it would have stopped (playing
    then, started before its end) end now, as by a natural end.
  - Dependants of caught-up items (from start, before end, after end) follow the same rule, in time order: a later
    trigger sees what an earlier one did.
  - A skipped start of a main item has happened: a cross-fade stops the marked file in the same call (it is then
    not started at all), the successor plays caught up and becomes the main producer; "Next" follows it.
  - A "before end" trigger whose window holds the mark starts that far into it.
  - Text, PowerPoint and other items without a position start at once.
  - The playlist clock goes on from now; playlist-clock and time-of-day items are not part of the chain, nothing
    jumps.
  - The message list gets nothing per caught-up item (as for a trigger); the log gets one line each.
  - The message comes after the catch-up (user, 2026-12-24): "<name>: playing from the mark at mm:ss." (spoken
    "Playing <name> from the mark.") while the marked file still starts; when the catch-up cut it at once (a
    cross-fade or a stopping effect whose time the mark skipped) instead "<name>: by the mark at mm:ss it has
    already ended; the show goes on from there." (spoken "<name> has already ended at the mark.").
- Wording (Donald, 2026-12-24): the thing is the `"play from here" mark` in tool tips and the manual, "the mark"
  where the context is clear; its picture is "a line with a small flag". The starts that use it are "a start from
  the list" (Enter, double click, the editor's start button, whose tool tip is `Start "<name>"`) and "a restart"
  (`Restart "<name>"`, `Z`), not "direct" or "manual" starts: "Next" and the parallel keys are manual too. The trimmed
  part is bounded by the "start point" and "stop point" (the manual's words; the editor labels are "Start at" and
  "Stop by"), not "the played part". Row tool tips: `"Play from here" mark (minutes:seconds); used when started
  from the list or restarted`, `Mark before the start or after the stop point: not used`, `File not loaded: mark
  not used`; skin editor row tool tip `Line, flag and time of the mark; the "Remove all marks" button while marks
  exist`. The button tool tips are unchanged (the UI scripts find buttons by them).


## Manual

`NextPlayer/Resources/LocalHelp.rtf` (shown by `AboutWindow` through a WPF `TextRange.Load` as RTF): a new section
5.3 after 5.2 "Controls during the playback", one bullet at the end of 4.4 "Audio file" and the `[Z]` line of 5.1.
Inserted by hand in Word's own RTF (paragraph styles copied from 5.2 and the bullets of list `\ls7`); checked by
loading into a WPF `FlowDocument` and a WinForms `RichTextBox` (text and list structure as expected, nothing else
changed). When the manual is next saved from Word, the text should be the same:

- 4.4, last bullet: Set, move and remove the "play from here" mark for rehearsals (section 5.3 "Play from here"
  mark).
- 5.1, the `[Z]` line: [Z] Restart the last played action from the beginning, or from its "play from here" mark
  (section 5.3 "Play from here" mark).
- 5.3 "Play from here" mark (heading 2):

  The "play from here" mark is meant for rehearsals: it lets a scene be repeated from a given place in a file
  without changing the start and stop points of the show. The mark is shown on the waveform as a line with a small
  flag, and its time is shown under the duration in the playlist. It is not saved with the playlist and stays until
  it is removed.

  Only file actions can have a mark.

  - [Ctrl+M] Set the mark at the playback position of the selected file; the file must be playing or paused past
    its start point. The mark button under the waveform in the action editor does the same.
  - Click or drag in the narrow lane above the waveform in the action editor to set or move the mark. The exact
    time can be typed into the field next to the mark buttons.
  - [Shift+M] Remove the mark of the selected file. The remove button next to the mark button does the same.
  - [Ctrl+Shift+M] Remove the marks of all files. The "Remove all marks" button in area 7 does the same; it has the
    colour of the mark while any mark exists.
  - The voice commands "Mark here", "Remove mark" and "Remove all marks" do the same (section 6.3.6 Voice
    commands).

  The mark is used when the file is started from the list ([Enter], a double click, or the start button in the
  action editor) and when it is restarted ([Z]). "Next", the parallel keys and buttons, and automatic starts
  (section 4.3 Playback start) begin at the start point, as during the show; that is why the next action in area 6
  shows no mark time. A mark before the start point or after the stop point is not used and is shown dimmed.

  A start from the mark brings the show to where it would be at that moment: the actions that the file would have
  started automatically before the mark, effects included, start at once, as far along as they would be by now.
  Actions that would already have ended are not started, but what they would have done, such as stopping a file,
  still happens.

  The colour of the mark is set in the Settings dialog, tab "Appearance", group "General settings", row "Play from
  here" mark (section 6.3.7 Appearance).


## What exists

UI (Wendy): controls `WpfResources/Controls/PlayFromMarkLane.vb` with its automation peer (id `PlayFromMarkLane`,
a range value in ms) and the flag in `StartStopOverlayControl`; skins `NextPlayer/Skins/PlayFromMarkLane.xaml` and
the mark styles in `PlayPositionControl.xaml`, `PlaylistControl.xaml`, `PlayerActionControl.xaml`, `Graphics.xaml`,
`Buttons.xaml`; the three commands with keys and voice phrases (`Common/Voice commands/CommandList.vb`). With no
mark the window looks as before. One pennant, filled, on every mark (line and pennant styles
`PlayFromMarkLineStyle`, `PlayFromMarkPennantStyle`, the shared grid `PlayFromMarkStyle`); a mark outside the
played part is dimmed with the skipped audio, its row time at `SkippedAudioBgOpacity`. The colour:
`SkinConfiguration.PlayFromMarkColor` (default DarkSkin pink), `PlayFromMarkBrush` and
`PlayFromMarkButtonBackgroundBrush` in `WpfTemplates/Skins/Colors.xaml`, the attribute in the three `.tps` files,
the row in `SkinEditorControl.xaml`; tests `PlayerTests/Common tests/SkinConfigurationTest.vb` (default, the three
files, a file without the attribute, save and read back). The "Next" panel hides the mark time by a trigger on
the name of its `ContentControl` (`NextActionPresenter`, `PlayerWindow.xaml`). A mark set or removed without a
command (the lane, the editor field, UI Automation) re-queries the mark buttons at once: the list reports
`HasPlayFromPosition` and `PlayerWindow.ActionListChangedHandler` calls `CommandManager.InvalidateRequerySuggested`
(seen in a run, no input).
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
  does not count as a structure or trigger change).
- `ISoundProducer.UsablePlayFromPosition` and `PrepareStartAt(position)`, `ISoundAutomation.PrepareStartAt(position)`
  (a position on the effect's curve; `PlayerActionAutomation.Start` uses it once); `AudioActions.StartPositions`
  (keyed by `IPlayerAction`) carries the decided positions from the library to the UI thread
  (`AudioManager.PrepareProducer` / `PrepareNonProducer`, mirrored by `TestPlaybackDriver`).
- `AudioPlaybackLibrary`: `Play(act, interruptType, command As ManualStarts)` is the manual path,
  `Play(act, interruptType)` the same as "Next", `Play(act)` the trigger path. `IsMarkUsedBy(command)` decides
  whether a command uses the mark (`ManualStarts.PlaySelected` and `PlayAgain` only). A start from the mark sets
  the action's `StartTime` back by the skipped part (as a start followed by a seek): the playlist clock goes on
  from now, "after end" and "before end" dependants count from what is left after the mark, a dependant whose time
  lies after now fires in step. `CatchUpSkipped` (shared with the seek catch-up, `start-offset-after-seek.md`)
  then takes the skipped triggers of the chain in time order and
  starts each through `CatchUp` (the trigger's own start path, anchored at its trigger time, with its catch-up
  position) or ends it at once (`EndCaughtUp`, `StopTargetsOfEnded`). `AudioActions.Merge`: a stop that comes
  after a start of the same item in one call cancels that start (`CancelStart`), so a cross-fade fired in the same
  call does not leave its predecessor playing.
- A dependant skipped by no more than one tick (`TickInterval`, the last tick's step) starts at its beginning, as a
  tick would start it: an offset only above one tick, for chain dependants as for seek-passed triggers.
- "Play again" (and any start from the mark) while a main-line dependant still plays from the previous pass: the
  restart stops it, and since the library counts what the call itself stops as not running
  (`IsRunning(act, playActions)`, `SetNotificationTriggers(..., stopping)`), it is caught up at the new position (or
  triggered again without a mark). A parallel dependant is not stopped by a main start and plays on at its old
  position (see the Backlog).
- The library reports a start from the mark after `CatchUpSkipped` (`ReportStartFromMark`, called from `Play`):
  `CommandMessages.StartedFromMark` when `playActions.GetStartingActions()` still holds the marked action,
  `CommandMessages.EndedBeforeMark` when the catch-up cancelled its start; both through
  `IMessageLog.LogCommandExecuted(message, name, mark)`, texts in `MessageLogControl`. The window then does not
  speak its own "Playing <name>." (`PlayerWindow.LogStarted`, which asks `IsMarkUsedBy`). The window passes the command
  (`SetItemActiveAndPlay`, `IAudioManager.Play` / `Restart`).
- `PlayerWindow.xaml.vb`: `HasMark`, `SetMark` ("Mark at mm:ss."), `RemoveMark` ("Mark removed."),
  `RemoveAllMarks` ("{n} mark(s) removed."); texts in `MessageLogControl.LogCommandExecuted`.
- The play position of a paused item is never set; the mark applies only at a start.
- Tests: `PlayerTests/Audio tests/PlayFromMarkPlaybackTest.vb` (driver: which command uses the mark; manual starts
  main, parallel, selected, again, "Next"; trigger, cross-fade and clock starts ignore the mark; mark outside the
  played part or removed; stop and pause; the dependants' triggers; every catch-up edge: from start, ended,
  chains, effects with and without "Stop after", non-audio, clocks, the example's cross-fade before and after the
  mark, the "before end" window; the message, once, played or ended), `PlaybackControlsTest` ("Play again" with a
  dependant still playing, a chain dependant within and past one tick) and `PlayFromMarkModelTest.vb` (the three notifications, the played-part rule,
  "modified", the XML of a saved list, no message on a triggered file, stop, an effect started along its curve).
  `TestPlayerCue` stands for a non-audio item.
- Seen in a run (UI Automation, 2026-12-24, `C:\Temp\next-player\play-from-here-mark\round10\`): the three skins
  with and without marks, a trigger-started and a cross-faded file with the same pennant, the dimmed state, the
  pennant turned near the end, the "Next" panel without the mark time, the "Remove all marks" button, the skin
  editor row, an old skin file without the colour (pink, no message box). Not seen yet: the mark with the mouse and
  the keys, the tool tips (hover), the "Now" panel (needs playback), the voice texts.


## Open

- The user to confirm the example's outcome. In `All features example.tpl` "Undiscovered creature" is
  `MainCrossFade`, `TimedFromStart`, `LastProducer` (= "Love letters"), `DelayBefore` 7 s (also its fade-in
  length), and every cross-fade start stops "Love letters" at once (Backlog: the cross-fade cut). The show plays
  "Love letters" 0-7 s only. With a mark at 00:30 the catch-up gives that state: "Undiscovered creature" plays from
  23 s into its played part (file position 59.775 s) at full volume (its 7 s fade-in is over), "Love letters" and
  its "Fade effect" are not heard at all, "Next" follows "Undiscovered creature". The message list says "Love
  letters: by the mark at 00:30 it has already ended; the show goes on from there." Alternatives if this is not
  wanted: the mark wins over a cross-fade of the marked file (the successor waits for its end or for "Next"), or
  the cut is fixed first (Backlog), so that the successor fades in over a fading "Love letters".
- The mark survives "Reset the list" (nothing but the operator removes it), as the design says.
- Marks on other actions with a duration (text, automation): out of scope unless asked.
