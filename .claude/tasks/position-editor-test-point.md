Status: 2026-12-27 - requested by the user, not started. Next: Anna designs the view (test point, moving outputs by
mouse), then Wendy builds it; Claus gives the numbers of the model.

# Position editor: test point, audience default, outputs moved by mouse

## Goal

The drawing of the position editor (`NextPlayer/Windows/AudioPositionEditorWindow.xaml`) shows what playback does
with a sound in 3D and lets the operator arrange the room on it:

- A test point the operator drags in the room: for that position each output's level (dB) and delay, from the
  model playback uses (`DistancePanning`, `PositionCoefficientGenerator`). It replaces the "room division" view,
  which still draws the triangles of the old model.
- The default audience area of a new environment is not 0 x 0.
- Outputs (speakers) can be moved with the mouse on the drawing, not only by typing coordinates.
- An output can be selected in the 2D view, the 3D view or the table; the selected one stands out in all three, so
  the operator sees which speaker a table row is and which row a drawn speaker is.

## Known

- Playback no longer uses the triangulating layouters (`Room3DFlattenedLayouter`, `Room2DLayouter`,
  `RoomDivisionLibrary`); only the division view and their tests keep them. With the view replaced they can go
  (Backlog, "Audio output, channels and 3D").
- The channel selector of the division view is still useful: which outputs a logical channel uses.
- The model: `.claude/tasks/distance-based-panning.md`. The audience centre is the reference of the delays; the room's
  stereo width and distance fall-off shape the gains.
- The drawing is 2D (floor plan); outputs and sources have a height.

## Open questions

- How the height of the test point and of a dragged output is set (a second view, a field, a modifier key).
- What the default audience size is (a share of the room, centred?) and whether existing environments with 0 x 0
  are changed when loaded or only new ones.
- Whether dragging an output snaps (grid, walls) and how it is undone.
- How the selected output stands out (colour, size, a ring, its name shown) within the skin colours, and whether a
  click on the table's number field already selects (the fields take the wheel only after a click).
- Whether the test point also plays a test sound at that position (it would be sound from an editor).
- Whether the levels are shown as numbers beside the outputs, as bars, or as a colouring of the floor.
