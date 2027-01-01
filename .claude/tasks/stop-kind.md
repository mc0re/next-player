Status: 2027-01-01, model, file format, conversions, the time boxes' hours (Claus) and the editor's stop row (Wendy)
done, built and tested (2459 / 2459), checked off-screen in four skins and live in a copy player; next: the manual
(Donald: the sentences and pictures listed under "Manual"), the user's look at the row.

# Stop position in three kinds

## Goal

The stop position of a file can be given in three kinds (user's decisions):

- **From start:** the value is where the playback stops. It stays when the start position moves.
- **Length:** the value is how long the file plays from its start position; the stop moves with the start position.
  The default for new files, and for a stop newly set on a file that has none while no kind was chosen.
- **From end:** how much is cut off the end - the only meaning before. Existing files keep it: a `.tpl` without the
  new element loads as "from end".

Changing the kind keeps the stop point where it is and converts the number (3 s from the end of a 60 s file with
start 5 s = 00:57 from start = 00:52 of length). Nothing audible changes. The label of the row is clicked to go to the
next kind (from start, length, from end, round again); the time shown is converted.

## Decisions

- File format (decided): `<StopPosition>` stays as it was - the stop counted from the end in ms, always written - so
  an older player opens a new file and stops at the same place. A stop of the two new kinds adds ONE element after
  it, named by the kind and holding the value in that kind: `<StopFromStart>57000</StopFromStart>` or
  `<StopLength>52000</StopLength>`. "From end" and files without a stop write nothing new; an old file loads and saves
  byte-identical. When a file holds both, the kind element wins, in either order (`StopPositionMilliseconds` does not
  change a stop of another kind).
- Saved truth: the kind and the value in the kind. The value counted from the end is derived from it, the duration
  and the start position whenever it is read (`PlayerActionFile.StopPosition`). So a file replaced by a longer one
  keeps the cut (from end), the point (from start) or the length (length) once the new duration is measured, and the
  written `<StopPosition>` follows at the next save.
- An older player reads only `<StopPosition>`: it stops at the same place as long as the duration is the one it was
  saved with. After the file changed length it keeps the cut from the end (it measures the new duration and stops at
  new duration minus the saved cut), whatever the kind was; if it saves, the kind element is dropped and the stop
  becomes "from end" with that cut.
- No kind chosen (`mStopKind` Nothing; a loaded file): a stop read from the file counts from the end; without a stop
  the kind shown is "length". Setting the value (box) or the point (waveform) chooses the kind shown. A kind chosen
  while there is no stop is not saved (nothing to save).
- Edge rules: a value of zero (or less) removes the stop, in every kind ("length 0" in the box = no stop). A stop
  counted from the start is zero from the end while the duration is not known (file missing, not yet measured): the
  value is kept and resolved when the duration arrives. A point at or beyond the end plays to the end (a length that
  the start pushes past the end: the point is clamped, the entered length kept, `HasStop` stays true). A point at or
  before the start ends the file at once, as a "from end" stop past the start always did. Dragging the stop line puts
  the value in the current kind; dragged to the end it removes the stop; dragged before the start with "length" it
  is a length of 0 with the stop kept. Without a duration a dragged point is kept "from end" (the kind changes). A kind
  change converts the point as shown (at most the end); without a duration a change from or to "from end" keeps the
  number.
- The time boxes show the hours when there are any: `TimeSpanFormatConverter` puts the whole hours in front of a
  format that begins with the minutes (`{0:mm...}`), so 01:10:00 shows "01:10:00.000" and parses back as such. This
  also fixes the row's duration and the status tool tips for files over an hour.

## As built (PlayerActions/Data models/PlayerActionFile.vb)

- `StopPositionKinds` (`StopPositionKinds.vb`): `FromStart`, `Length`, `FromEnd`.
- `StopKind` (notifying, `SerializedAs`, line 426): the kind that applies; a change converts the value.
- `StopValue` (notifying TimeSpan, `SerializedAs`, line 455): the value in the kind; the box binds it two-way.
- `HasStop` (read-only, notifying, line 479): whether a stop is set - for the row's visibility, not "value is not
  zero".
- `StopPosition` (computed, counted from the end, line 508): what every reader uses; its setter = the waveform's stop
  line. Kind, value and "is set" change together under a lock (the player thread reads it while playing).
- `SelectNextStopKind()` (line 1504): from start -> length -> from end -> from start.
- Saved: `StopPositionMilliseconds` (`<StopPosition>`), `StopFromStartMilliseconds` (`<StopFromStart>`),
  `StopLengthMilliseconds` (`<StopLength>`, both `Double?`, `ShouldSerialize...`).
- The start position (with "length") and the duration (with the kinds counted from the start) raise `StopPosition`,
  `StopPositionMilliseconds`, `StopPositionReadOnly` and `IsPlayFromPositionUsable`, so the library's snapshot, the
  triggers and the waveform follow.
- Readers checked, all through `StopPosition`: the end of playback (`UpdatePlayPosition`, now `cut > 0` instead of
  `StopPositionMilliseconds > 0`), the mark (`IsInPlayedPart`: `IsPlayFromPositionUsable`, `UsablePlayFromPosition`,
  "Ended before mark"), `PlayFromMarkRules.CanSetAtPlayPosition`, the library (`ActionValues.StopPosition` ->
  `GetPlayedLength`, `TriggerReference.UpdateEndTime`: after / before end triggers, generated fade-outs, cross-fades),
  the waveform overlay and the mark lane (`PlayPositionControl.xaml`, `PlayerActionControl.xaml`), the reports
  (`ReportPlayerAction.StopPosition`, `Transcript.rdlc`). `PlayRemaining` (the editor's remaining time) never read the
  stop: it counts to the end of the file, as before.
- Tests: `PlayerTests/Audio tests/StopKindTest.vb` (33 methods, 44 cases with the data rows), converter cases in
  `ConverterTest.vb`; the full run 2459 / 2459 on 2027-01-01.

## As built (the view)

- `NextPlayer/Skins/PlayerActionControl.xaml`, row "Start and stop positions as text" of `PlayerActionFileTemplate`:
  six columns (start label, start box, star, stop label, switches, stop box); the stop part is visible by `HasStop`.
  - The label is a `Button` `StopKindLabel` (`LabelButtonStyle`, `Skins/Buttons.xaml`: no frame, no fill, hand cursor,
    content fades under the pointer, keyboard focusable) holding the three words "Stop at" / "Play for" / "Cut end" in
    one cell (the one not in use `Hidden`, so the cell is as wide as the longest and the text's left edge stays put).
    Command `NextStopKindCommand` (`Skins/Commands.xaml`, bound in `PlayerWindow.xaml`, handler
    `NextStopKindCommandExecuted` calls `SelectNextStopKind()` of the passed action). Tool tip "Switch to the next stop
    kind"; automation id `StopKindLabel`, name = the word shown (template triggers).
  - Three `RadioButton`s in `ToggleImageSettingButtonStyle`, `Height` 24 / `Padding` 3 (frame 22, image 16, as "Replace
    file" and the mark buttons), bound to `StopKind`: `DelayAfterStartImage`, the new `PlayLengthImage` (two-headed
    arrow, `Skins/Graphics.xaml`, delay type region), `DelayBeforeEndImage`. Tool tips "Stop at this position", "Play
    for this long", "Stop this long before the end"; ids `StopKindFromStart`, `StopKindLength`, `StopKindFromEnd`,
    names "Stop at", "Play for", "Cut end".
  - The box `StopBox` binds `StopValue` two-way with `{0:mm\:ss\.fff}` (both boxes keep that parameter: the converter
    puts the hours in front when there are any). Tool tip by kind: "Stop position", "Playing time from the start
    position", "Time cut off the end", each "(minutes:seconds.milliseconds)".
- Widths (DIP, 100 %): the row needs 300.6 with a stop and no hours, 335.1 with hours in both boxes (the room at the
  window's minimum with the editor's scroll bar is 336); 26 high with a stop (the switches), 19.7 with the start only.
  Gaps: 2 before the label (only used up at the minimum with hours), label to switch frame 3, switch frame to box 3.
- A first stop: dragging the stop line in (the overlay writes `StopPosition`) on a file without a stop sets "length":
  the row appears as "Play for". An old file's stop shows as "Cut end".
- The waveform overlay keeps binding `StopPosition` (two-way, counted from the end).
- Voice / keys: none decided.

## Manual (for Donald; `NextPlayer/Resources/LocalHelp.rtf`, not changed)

- 4.4 Audio file, bullet "See the waveform, change the cut-off settings (drag the lines from the ends of the waveform
  or enter the values directly)": add the three kinds (label words, switches, a click on the label goes to the next
  kind, the number is converted, "Play for" is the default and moves with the start position).
- 4.4, first bullet "Change the referred file (all settings including cut-off are retained)": with the kinds the cut
  from the end, the stop point or the length is kept, whichever kind the stop has.
- Pictures that show the file editor with a stop set ("Stop by" and its box) need a new shot: the main-window picture
  of section 3 and any file-editor picture of section 4 (not mapped from the RTF; check in Word).

## Open questions

- None for the model. The stop kind is not printed in the reports (they print the stop counted from the end).
- View: whether the label should look clickable at rest too (today only the hand cursor and the fade under the
  pointer show it).
