Status: 2026-12-27 - built: distance-based gains, delays to the audience centre, stereo as two points with the width
in the environment, summing mixer, the distance fall-off as a setting of the environment's room (default 12 dB, 3 to
18 dB, info notes in the position editor), tests (full run 1577 pass, 0 warnings). Not heard on real outputs; the
position editor not looked at in a run. The smoke test expects the 12 dB table below and passes (S1 to S30,
`C:\Temp\next-player\distance-panning-smoke\round3\`). Next: Wendy reviews the position editor's new fields; the
user answers the open question on the delays.

# Distance-based panning in 3D

## Goal

3D positioning places a sound by the distance of each output to the source, not by the direction from a listener
point over a triangulated room. It replaces the old model (`Room3DFlattenedLayouter` triangles, weights by direction
from the audience), it is not a choice per environment.

## The model (`AudioChannelLibrary/Room layout/`)

- `DistancePanning` holds the law and its constants. Gain of output i ~ 1 / sqrt(d_i^2 + b^2) ^ (F / 6), d_i its
  distance to the source, F the room's `Room3D.DistanceFalloff` in dB per doubling of the distance (6 = the inverse
  distance law of a real source, 6.02 dB exactly, `DistancePanning.FreeFieldFalloff`; 12 its square), normalised over
  the enabled outputs of the logical channel so the squares add up to 1 (constant power wherever the source is in the
  room, at any fall-off). Blur b = `BlurFraction` 0.2 x the outputs' spread (mean distance from their centroid), at
  least 0.01 m: a source at an output is finite, that output dominates (four corners: the others 8.5 dB lower at
  3 dB, 17 dB at 6 dB, 34 dB at 12 dB, 51 dB at 18 dB), and a source passing an output has no kink. The output's and
  link's volume, phase and delay apply on top.
- `Room3D.DistanceFalloff` (saved under `<Room>` as `<DistanceFalloff>`): default `DefaultDistanceFalloff` 12 dB,
  `DefaultValue`, so environments without it load with 12 and a default is not written; clamped to 3..18 dB and
  rounded to 0.1 dB in the setter (a file with a value outside loads clamped). Edited in the position editor
  ("Sound sources", "Distance fall-off", dB, spinner 3..18 in steps of 1) with an info mark that explains what to
  listen for. The left wall of the four corners plays the right pair 6.7 / 13.4 / 20.2 dB below the left pair at
  6 / 12 / 18 dB (F / 6 x 6.72 dB).
- Delays: to the middle of the audience area M (`Room3D.GetAudienceCentre`): delay_i = (max(max_j |O_j - M|,
  |P - M|) - |O_i - M|) / c. The outputs arrive together at M; a point farther from M than every output arrives as
  late as its own way makes it.
- Outside the room: the gains of the nearest point of the room (`LimitToRoom`), the level x (blurred distance of that
  point to M / of the source to M), the inverse distance law whatever the room's fall-off (continuous at the wall),
  the delays from the real point.
- File channels are points of their own, `Room3D.StereoWidth` apart along X (metres), centred at the source, N
  channels evenly over the width; a mono file is one point. Each channel takes the constant-power share 1/sqrt(N)
  (0.7071 of a stereo file, the mono mix a link at panning 0 makes), so width 0 is that mono mix. Gains come from the
  point limited to the room, delays from the point itself (a point beyond a wall is a little later, not quieter).
  The link's mapping panning does not apply in 3D (the points do its work); its channel selection does.
- `PositionCoefficientGenerator`: per output one `ChannelModifier` per channel point, each with its own delay;
  `VolumeProvider.ProcessAndWriteSamples` adds the modifiers of an output (it used to keep the last one only). Blends
  and fades are unchanged: a blend pairs modifiers by index, a fade scales the mixed output.
- Unchanged: "fixed to channels", the 2D balance, the panning effect in 3D (moves the position, each change a new
  generator, blended over `VolumeBlendMilliseconds`).
- `Room3D.StereoWidth` (the environment's room, saved in the `.tpl` under `<Room>`): default
  `Room3D.DefaultStereoWidth` 0.5 m, `DefaultValue`, so environments without it load with 0.5 and a default is not
  written; clamped to 0..`MaximumStereoWidth` 20 m. Edited in the position editor ("Sound sources", "Stereo width", m,
  with an info mark). `VolumeProvider.HeadSize` (0.215 m)
  is the same idea (two ears) but as a width it is nearly a mono mix: at the front between two outputs 2 m apart
  (12 dB), 0.590 / 0.390 per channel against 0.662 / 0.249 at 0.5 m and 0.5 / 0.5 at 0.
- The triangulating layouters stay for the position editor's division view; see the Backlog.

## Gains: old model, 6 dB and 12 dB (four outputs at the corners, room 1 m each way, mono)

| Source | Old FL / FR / BL / BR | 6 dB | 12 dB (default) |
|---|---|---|---|
| Centre (0, 0, 0) | 0.5 / 0 / 0 / 0.5 (power 0.707) | .500 / .500 / .500 / .500 | .500 / .500 / .500 / .500 |
| (0.01, 0.01, 0) | 0 / 1.0 / 0 / 0 | .500 / .505 / .495 / .500 | .500 / .510 / .490 / .500 |
| (0.3, 0.3, 0) | 0 / 1.0 / 0 / 0 | .457 / .667 / .369 / .457 | .379 / .807 / .247 / .379 |
| Front wall (0, 1, 0) | 0.5 / 0.5 / 0 / 0 | .642 / .642 / .296 / .296 | .692 / .692 / .147 / .147 |
| Left wall (-1, 0, 0) | 0.5 / 0 / 0.5 / 0 | .642 / .296 / .642 / .296 | .692 / .147 / .692 / .147 |
| At FL (-1, 1, 0) | 1.0 / 0 / 0 / 0 | .976 / .137 / .137 / .097 | 1.000 / .020 / .020 / .010 |
| Front wall (-0.5, 1, 0) | | .887 / .334 / .245 / .203 | .986 / .140 / .075 / .051 |
| Ceiling centre (0, 0, 1) | 0.5 / 0 / 0 / 0.5 | .500 / .500 / .500 / .500 | .500 / .500 / .500 / .500 |
| (-0.41, 0.4, 1) / (-0.39, 0.4, 1) | .535/0/.465/0 / .534/.466/0/0 | .645/.466/.468/.385 / .641/.470/.467/.387 | .772/.403/.408/.275 / .766/.412/.407/.279 |
| Outside front (0, 2, 0) | 0.25 / 0.25 / 0 / 0 | .330 / .330 / .152 / .152 | .356 / .356 / .076 / .076, 1.7 ms later |

At the limits: 3 dB front wall .585 / .585 / .397 / .397, at FL .851 / .319 / .319 / .269; 18 dB front wall .704 / .704 /
.069 / .069, at FL 1.000 / .003 / .003 / .001, (-0.5, 1, 0) .998 / .053 / .021 / .012. Power 1 everywhere inside, no
kink anywhere (the blur keeps every gain smooth at any fall-off).

Harness: `C:\Temp\next-player\distance-panning\round2\` (`DistGains.cs <falloff>`, `build-run.ps1`, `gains-<F>.txt`
for 3, 6, 12, 18 dB; `gains-6.txt` reproduces round 1).

## Smoke expectations at 12 dB (computed, peak/RMS; "0" = at most 0.01)

| Item | Outputs (6 dB in brackets where they differ) |
|---|---|
| H at left output (-1, 0, 0) | Left 0.7071/0.5000 (0.7036/0.4975), Right 0 (peak 0.0070; 0.0700/0.0495) |
| H front right (0.5, 1, 0) | Left 0.2581/0.1825 (0.3753/0.2654), Right 0.6583/0.4655 (0.5993/0.4238) |
| H centre (0, 0, 0) | Left 0.5000/0.3536, Right 0.5000/0.3536 |
| K stereo 3D left front (-0.5, 0.5, 0) | Left 0.7244/0.3866 (0.6825/0.3668), Right 0.1568/0.0826 (0.2946/0.1474) |
| K stereo 3D front (0, 1, 0) | Left 0.5569/0.3150 (0.5477/0.2988), Right 0.4751/0.2388 (0.5054/0.2588) |
| P stereo 3D back (0, -1, 0) | FL 0.0897/0.0486, FR 0.0841/0.0433, BL 0.2746/0.1655, BR 0.4093/0.2062 (0.2109/0.1127, 0.2042/0.1063, 0.2560/0.1445, 0.4390/0.2208) |
| P 3D centre (0, 0, 0) | FL 0.3536/0.2500, FR 0.3536/0.2500, BL 0.1768/0.1250, BR 0.3536/0.2500 |
| P 3D front (0, 1, 0) | FL 0.4891/0.3458, FR 0.4891/0.3458, BL 0.0520/0.0368, BR 0.1040/0.0735 (0.4541/0.3211 twice, 0.1047/0.0740, 0.2094/0.1480) |
| P 3D left wall (-1, 0, 0) | FL 0.4891/0.3458, FR 0.1040/0.0735, BL 0.2445/0.1729, BR 0.1040/0.0735 (0.4541/0.3211, 0.2094/0.1480, 0.2270/0.1605, 0.2094/0.1480) |
| P 3D above front left (-1, 1, 1) | FL 0.6728/0.4757, FR 0.1430/0.1011, BL 0.0715/0.0506, BR 0.0800/0.0566 (0.5690/0.4024, 0.2624/0.1855, 0.1312/0.0928, 0.1962/0.1388) |
| P 3D outside front (0, 2, 0) | FL 0.2516/0.1779, FR 0.2516/0.1779, BL 0.0267/0.0189, BR 0.0535/0.0378 (0.2336/0.1652 twice, 0.0539/0.0381, 0.1077/0.0762) |
| P 3D outside left (-2, 0, 0) | FL 0.2516/0.1779, FR 0.0535/0.0378, BL 0.1258/0.0890, BR 0.0535/0.0378 (0.2336/0.1652, 0.1077/0.0762, 0.1168/0.0826, 0.1077/0.0762) |
| Q stereo 3D outside front (0, 2, 0) | Mono 0.3750/0.1976 (one output: no change) |

Relations: S19 the centre is 0.707 of the left output's level at the left output (6 dB: 0.711), front right 0.931
(6 dB: 0.852); S29 the front left outside is 0.514 of its value at the nearest point of the room (unchanged: the
outside level follows the inverse distance law at any fall-off). Delays unchanged (below 2 ms; the back right output's
500 ms are its own). The playlists need no change.

## Decisions

- User, 2026-12-27: distance-based panning replaces the old model; constant loudness (power over all outputs the
  same wherever the source is); the stereo file in 3D is part of this task; the stereo ("between the ears") width
  belongs to the environment, saved with a default so existing environments load unchanged; the delays are
  calculated too, to the middle of the audience area, each point of a stereo file with its own delays.
- User, 2026-12-27 (later): the fall-off ("how far a sound spreads") is a saved setting of the environment's room,
  default 12 dB per doubling, with limits and an explanation of what to listen for; the default stereo width stays
  0.5 m (editable); the 2D balance stays as it is (balance is not position: a stereo file at -1 / 1 plays one
  channel); the delays stay aligned at the audience centre for now.
- Claus, 2026-12-27: blur 0.2 of the spread (one place: `DistancePanning`); a channel's share 1/sqrt(N); the link's
  panning ignored in 3D. Fall-off limits 3 to 18 dB: below 3 dB the outputs play a sound nearly alike wherever it is
  (a quarter of the way between two outputs the far one is only 4.8 dB lower), above 18 dB it snaps to the nearest
  output (at a quarter of the way the far one is already 28.6 dB lower; 24 dB would give 38 dB, nothing left to
  tune). F dB means amplitude ~ 1 / distance ^ (F / 6), so 6 and 12 dB are the inverse distance law and its square
  (0.3 % off the exact dB, inaudible). Stereo width at most 20 m: a channel half of it beyond a wall arrives up to
  about 30 ms later, still fused with the other channel rather than an echo. Outside the room the level falls by the
  inverse distance law from the audience centre whatever the fall-off: the fall-off shapes how a sound spreads over
  the outputs, a source outside is a real source farther away.

- User, 2026-12-28: the delays follow the sound's position automatically, no switch. Inside the audience area:
  aligned at the audience centre (as built; right for a source among the listeners). On or outside the shape the
  outputs border: delays from the source to each output (the output nearest to the source plays first, so every
  seat gets the first arrival from the source's side). In between: a gradual mix, so a sound moved by a panning
  effect crosses without a jump. Not built yet.
- User, 2026-12-28: outside the room the level falls by 6 dB per doubling of the distance (the physical law),
  whatever the room's fall-off; no setting. Walls and reflections are the task `sound-outside-room.md`.

## Open questions

- By ear: the 12 dB default and the 0.2 blur have not been heard on real outputs.
