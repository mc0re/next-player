Status: 2026-12-25 STARTED. Claus builds the engine part in a worktree, Anna designs the editor; next: Wendy builds
the editor after the window frame task.

# Panning effect: automate the balance like the volume

## Goal

A panning effect moves a sound between left and right over time, set up the same way as a volume effect: an action
in the playlist with a graphical editor of its curve, the same targets (main line, parallels) and the same ways to
start it.

## Known

- `PlayerActions/Data models/PlayerActionPanningAutomation.vb` exists and computes `EffectiveBalance` from its
  points, but the value goes nowhere: a producer has an effective volume, no effective balance. Nothing in the UI
  creates the action; it can only come from a hand-edited `.tpl`.
- The volume effect is the model: `PlayerActionVolumeAutomation` / `PlayerActionEffect`, its editor and its row in
  the playlist, the generated fades, `EffectOperationTypes`.
- The saved `Balance` of a file must not be written by an effect: it would change the playlist and ask for a save.

## Decisions

- The user (2026-12-25): "Do the panning effect, automated in the way similar to volume (graphical editor)."
- Operation types (user, 2026-12-25): "assign" ignores all previous panning effects; "multiply" applies after all
  the previous panning effects.
- The effect has a 2D / 3D switch like the file's own panning setting: one balance curve in 2D, three curves
  (X, Y, Z) in 3D.
- "After the previous effects" is an offset: the curve's value is added to what the previous panning effects
  produced, limited to -1..1.
- Mixed modes do not work: a 2D effect on a target that plays by coordinates, or a 3D effect on a target that
  plays by balance, is ignored for that target; the editor shows a hint.
- The offset mode is called "Shift" in the UI, with a plus image (not the volume effect's two asterisks). Tool
  tips: "Set the position; previous panning effects are ignored", "Shift the position reached by the previous
  panning effects", "Effect is bypassed (no change to the position)".
- Design: `C:\Temp\next-player\panning-effect\round1\panning-effect-design.md` (Anna).

## Open questions

- The add bar: instead of a ninth button, the user proposes sub-menus ("Source -> Audio, Text, PPT", "Effect ->
  Volume, Panning"); Anna designs it.

Settled by the user (2026-12-25): right at the top; "Remove selected point" in both effect editors, the right
click stays; a new effect is a left-to-right sweep; one graph with an axis selector in 3D; the volume editor gets
the header "Volume effect" and the position line; an axis without points is not moved; add image D.
- Whether an existing `.tpl` with a hand-written panning action must keep loading unchanged (the format must not
  break either way).
