Status: 2026-12-25 engine and editor DONE (build clean, 814 tests, smoke 8/8); manual DONE (3.2.4 playlist row,
4.6 editor with 2D and 3D pictures, `[,]` in 3.3, status bar in 3.2.7, 5.2, volume 4.5 text and pictures brought up to
date, window overview with the new frame); offsets no longer clamped (engine, tests). Next: a "Multiply" (offset
from the own position) button in the editor (Wendy), the add bar sub-menus (Anna designs, the command exists already;
then the 3.3 sentence "There is no button for it yet ..." changes), a run with sound on two outputs.

# Panning effect: automate the balance like the volume

## Goal

A panning effect moves a sound between left and right over time, set up the same way as a volume effect: an action
in the playlist with a graphical editor of its curve, the same targets (main line, parallels) and the same ways to
start it.

## Known

- Engine: `PlayerActions/Data models/PlayerActionPanningAutomation.vb`. `PositionMode` (`Balance` / `Coordinates`),
  the curves `AutomationPointList` (balance or X), `YPointList`, `ZPointList` (values -1..1; the collections are
  never replaced, so the editor binds them directly), `EffectivePosition`, `HasUnaffectedTargets`. A file applies
  the effective position without writing its saved `Balance` / coordinates (no save question).
- The volume effect is the model: same targets, operation buttons, start types, duration and "Stop after".
- Editor (`PlayerActionPanningEffectTemplate` in `NextPlayer/Skins/PlayerActionControl.xaml`): header "Panning
  effect"; row of operation (`PanningEffectTypeControlStyle`: Assign, Shift, Bypass) and mode
  (`EffectPositionModeControlStyle`: 2D, 3D) beside the targets; a hint line when a target is in the other mode;
  the graph `PanPointListEditorStyle` with the labels R / C / L (1 / 0 / -1 in 3D), the centre line and the
  playing position; tool row: "Stop after", "Remove selected point", the axis selector (3D only), the duration.
  In 3D one graph edits the selected axis, the other two are drawn as thin labelled lines
  (`PointListReferenceCurves`). The selected axis is editor state (X after another action is shown), not saved.
- The graph: `PointsToPathConverter` with `MinimumY = -1`, `HoldsFirstValue` (flat before the first point, as the
  engine holds it), `EmptyValue = 0`; the area grows from the centre line. A point within 3 px of the centre line
  snaps to 0 (`ZeroSnapDistance`). The graph keeps at least 64 DIP; the action editor scrolls instead of squeezing
  it (`PlayerActionControl.KeepsContentHeight`).
- Both effect editors: the last pressed point is selected (filled ring) and "Remove selected point" removes it;
  the right click still removes the point under the mouse. Point tool tips give time and value
  (`PointToolTipFormat`: "Time {0:f0} ms, panning {1:p0}" in 2D, "... X / Y / Z {1:f2}" in 3D).
- Playlist row `PlaylistItemPanningEffectTemplate`: the curve, in 3D with the Y and Z curves as thin lines; status
  cell: a vertical `BalanceControl` with `EffectivePosition.X`, hidden when bypassed.
- Adding: routed command `AddAutoPanningCommand` ("Panning effect", key `,`, voice "Add panning automation");
  a new effect is a left-to-right sweep (`PlayerActionPanningAutomation.CreateDefault()`). No button on the add
  bar yet; `AddPanningEffectButtonImage` in `Graphics.xaml` is ready for it.

## Decisions

- The user (2026-12-25): "Do the panning effect, automated in the way similar to volume (graphical editor)."
- Operation types (user, 2026-12-25): "assign" ignores all previous panning effects; "multiply" applies after all
  the previous panning effects.
- The effect has a 2D / 3D switch like the file's own panning setting: one balance curve in 2D, three curves
  (X, Y, Z) in 3D.
- "After the previous effects" is an offset: the curve's value is added to what the previous panning effects
  produced ("Multiply": to the target's own position). An offset is not clamped (user, 2026-12-25): stacked effects
  may pass -1..1 and come back. In 2D the file limits the balance once, where it hands it to its output
  (`PlayerActionFile.SetPlaybackInfo`); in 3D a coordinate beyond -1..1 is a source outside the room, which plays
  through the outputs of the nearest point of the room (`Room3D.LimitToRoom`) at the level and delays of its real
  distance.
- Mixed modes do not work: a 2D effect on a target that plays by coordinates, or a 3D effect on a target that
  plays by balance, is ignored for that target; the editor shows a hint.
- The offset mode is called "Shift" in the UI, with a plus image (not the volume effect's two asterisks). Tool
  tips: "Set the position; previous panning effects are ignored", "Shift the position reached by the previous
  panning effects", "Effect is bypassed (no change to the position)".
- Design: `C:\Temp\next-player\panning-effect\round1\panning-effect-design.md` (Anna).

## Open questions

- The add bar: instead of a ninth button, the user proposes sub-menus ("Source -> Audio, Text, PPT", "Effect ->
  Volume, Panning"); Anna designs it.

- Not seen yet: dragging and adding points with the real mouse (hit areas, snapping, selection and removal are
  checked off-screen and in `EffectGraphTest`), the sound of the effect on real outputs, the "Black and white"
  skin's pressed buttons (see `black-and-white-toggle-buttons.md`: the pressed operation, mode and axis buttons
  cannot be told apart there either).

Settled by the user (2026-12-25): right at the top; "Remove selected point" in both effect editors, the right
click stays; a new effect is a left-to-right sweep; one graph with an axis selector in 3D; the volume editor gets
the header "Volume effect" and the position line; an axis without points is not moved; add image D. A saved
`Multiply` (from a hand-written file) shows no operation button pressed.
