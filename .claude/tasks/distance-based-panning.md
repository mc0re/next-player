Status: 2026-12-27 - decided, not started. Next: Claus designs the generator and the stereo rule, Telma the tests; starts after the paused look / effect row icon work.

# Distance-based panning in 3D

## Goal

3D positioning places a sound by the distance of each output to the source, not by the direction from a listener
point over a triangulated room. It replaces the current model (`PositionCoefficientGenerator` with
`Room3DFlattenedLayouter` / `Room2DLayouter`), it is not a choice per environment.

## Known (Claus's investigation, 2026-12-27; harness and numbers in `C:\Temp\next-player\3d-centre-stereo\round1\`)

- Current model: outputs chosen by the 2D triangle the source falls in (Z dropped), weighted by direction from the
  audience. A source at the centre of four corner outputs plays on one diagonal; 1 cm beside it on one corner only;
  inside an audience area the source's position is ignored; above the floor every triangle edge is a jump.
- Amplitudes add up to 1 today: -3 dB between two outputs, -6 dB across four.
- A stereo file in 3D: each output carries the file channels its link maps, the position only scales the outputs, so
  an off-centre source loses one channel with links at panning -1 / +1.
- `VolumeProvider.ProcessAndWriteSamples` assigns the output sample per modifier instead of adding: a
  `ChannelModifierCollection` with several modifiers plays only the last. It must add before one output can carry
  two points (stereo as two points, reflections later).
- The panning effect in 3D moves the position; each change makes a new generator and the output blends over
  `VolumeBlendMilliseconds`.

## Decisions (user, 2026-12-27)

- Distance-based panning replaces the current model.
- Constant loudness: the power over all outputs stays the same wherever the source is (not amplitudes adding to 1).
- The stereo file in 3D is part of this task.

## Open questions

- Stereo in 3D: mono mix (A) or two points a width apart (B, width 0 = A); where the width lives (one setting, or a
  property per item, which adds a saved property to the `.tpl`).
- Roll-off and blur of the distance law (how sharply a source at an output is that output alone); whether the
  delay model (distance to the listener) stays as it is.
- 2D balance at fully left or right also plays one channel of a stereo file: same rule or as it is.
- What the audience definition of an environment still means (delays only?).
- The smoke expectations S21, S26 to S29 change with the model.
