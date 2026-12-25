Status: 2026-12-25 OPEN, not started. A stopgap is in place (see "What is known"); the model itself waits for a design.

# Sound positioned outside the room

## Goal

A 3D position outside the room (reached by a panning effect's shift, or entered for a file) is played the way such
a sound would be heard in the room: the walls and the reflection of the sound are taken into account. The user's
words: "The position outside the room, to be correct, shall take room walls and sound reflection into account;
probably a task on its own."

## What is known

- Panning effect offsets are not limited to -1..1, so a coordinate can leave the room
  (`PlayerActions/Data models/PlayerActionPanningAutomation.vb`, `CombineAxis`).
- Stopgap since commit `83bc000`: the outputs are chosen at the nearest point of the room
  (`Room3D.LimitToRoom`, `AudioChannelLibrary/Room layout/PositionCoefficientGenerator.vb`); level and delay come
  from the real distance (level factor `min(1, d_out²/d_src²)`), so farther is quieter and later. Before that a
  source outside `Room.Borders` got no outputs and was silent (`Room2DLayouter.GetReferences`).
- The layouter ignores Z: a Z beyond the room only adds distance.
- Delays above 1000 ms are limited and reported by `VolumeProvider`.
- Nothing of this was heard on real outputs; it is known from the computed coefficients and unit tests
  (`PlayerTests/Audio tests/PositionOutputTest.vb`).

## Open questions

- What the model should be: attenuation by a wall, openings (doors), the first reflections inside the room, a
  low-pass for a sound behind a wall; how much of it the present per-output level and delay can express.
- Whether the room description needs more data (wall material, openings), which would change the environment file
  format.
- Whether inside the room reflections should be modelled as well, or only for sources outside.
