Status: 2026-12-27 - built: distance-based gains, delays to the audience centre, stereo as two points with the width
in the environment, summing mixer, tests (full run 1539 pass, 0 warnings). Not heard on real outputs. Next: Steve updates the smoke
expectations (S19, S21, S26 to S30, table below) and runs them; the user answers the open questions.

# Distance-based panning in 3D

## Goal

3D positioning places a sound by the distance of each output to the source, not by the direction from a listener
point over a triangulated room. It replaces the old model (`Room3DFlattenedLayouter` triangles, weights by direction
from the audience), it is not a choice per environment.

## The model (`AudioChannelLibrary/Room layout/`)

- `DistancePanning` holds the law and its constants. Gain of output i ~ 1 / sqrt(d_i^2 + b^2) ^ `RollOff`, d_i its
  distance to the source, normalised over the enabled outputs of the logical channel so the squares add up to 1
  (constant power wherever the source is in the room). `RollOff` 1 = 6 dB per doubling of the distance, the
  free-field law: every seat of an audience area hears the outputs near it about as loud, relative to the others,
  as a real source there would sound. Blur b = `BlurFraction` 0.2 x the outputs' spread (mean distance from their
  centroid), at least 0.01 m: a source at an output is finite, that output dominates (four corners: the others
  17 dB and more lower), and a source passing an output has no kink. The output's and link's volume, phase and delay
  apply on top.
- Delays: to the middle of the audience area M (`Room3D.GetAudienceCentre`): delay_i = (max(max_j |O_j - M|,
  |P - M|) - |O_i - M|) / c. The outputs arrive together at M; a point farther from M than every output arrives as
  late as its own way makes it.
- Outside the room: the gains of the nearest point of the room (`LimitToRoom`), the level x (blurred distance of that
  point to M / of the source to M) ^ `RollOff` (continuous at the wall), the delays from the real point.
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
  written. Edited in the position editor ("Sound sources", "Stereo width", m). `VolumeProvider.HeadSize` (0.215 m)
  is the same idea (two ears) but as a width it is nearly a mono mix: at the front between two outputs 2 m apart,
  0.549 / 0.446 per channel against 0.603 / 0.370 at 0.5 m and 0.5 / 0.5 at 0.
- The triangulating layouters stay for the position editor's division view; see the Backlog.

## Old against new gains (four outputs at the corners, room 1 m each way, mono)

| Source | Old FL / FR / BL / BR | New FL / FR / BL / BR |
|---|---|---|
| Centre (0, 0, 0) | 0.5 / 0 / 0 / 0.5 (power 0.707) | 0.500 / 0.500 / 0.500 / 0.500 |
| (0.01, 0.01, 0) | 0 / 1.0 / 0 / 0 | 0.500 / 0.505 / 0.495 / 0.500 |
| (0.3, 0.3, 0) | 0 / 1.0 / 0 / 0 | 0.457 / 0.667 / 0.369 / 0.457 |
| Front wall (0, 1, 0) | 0.5 / 0.5 / 0 / 0 | 0.642 / 0.642 / 0.296 / 0.296 |
| At FL (-1, 1, 0) | 1.0 / 0 / 0 / 0 | 0.976 / 0.137 / 0.137 / 0.097 |
| Ceiling centre (0, 0, 1) | 0.5 / 0 / 0 / 0.5 | 0.500 / 0.500 / 0.500 / 0.500 |
| (-0.41, 0.4, 1) / (-0.39, 0.4, 1) | .535/0/.465/0 / .534/.466/0/0 | .645/.466/.468/.385 / .641/.470/.467/.387 |
| Outside front (0, 2, 0) | 0.25 / 0.25 / 0 / 0 | 0.330 / 0.330 / 0.152 / 0.152, 1.7 ms later |

Harness: `C:\Temp\next-player\distance-panning\round1\` (`DistGains.cs`, `build-run.ps1`, `gains.txt`).

## New smoke expectations (computed, peak/RMS; "0" = at most 0.01)

| Item | Outputs |
|---|---|
| H at left output (-1, 0, 0) | Left 0.7036/0.4975, Right 0.0700/0.0495 |
| H front right (0.5, 1, 0) | Left 0.3753/0.2654, Right 0.5993/0.4238 |
| H centre (0, 0, 0) | Left 0.5000/0.3536, Right 0.5000/0.3536 |
| K stereo 3D left front (-0.5, 0.5, 0) | Left 0.6825/0.3668, Right 0.2946/0.1474 |
| K stereo 3D front (0, 1, 0) | Left 0.5477/0.2988, Right 0.5054/0.2588 |
| P stereo 3D back (0, -1, 0) | FL 0.2109/0.1127, FR 0.2042/0.1063, BL 0.2560/0.1445, BR 0.4390/0.2208 |
| P 3D centre (0, 0, 0) | FL 0.3536/0.2500, FR 0.3536/0.2500, BL 0.1768/0.1250, BR 0.3536/0.2500 |
| P 3D front (0, 1, 0) | FL 0.4541/0.3211, FR 0.4541/0.3211, BL 0.1047/0.0740, BR 0.2094/0.1480 |
| P 3D left wall (-1, 0, 0) | FL 0.4541/0.3211, FR 0.2094/0.1480, BL 0.2270/0.1605, BR 0.2094/0.1480 |
| P 3D above front left (-1, 1, 1) | FL 0.5690/0.4024, FR 0.2624/0.1855, BL 0.1312/0.0928, BR 0.1962/0.1388 |
| P 3D outside front (0, 2, 0) | FL 0.2336/0.1652, FR 0.2336/0.1652, BL 0.0539/0.0381, BR 0.1077/0.0762 |
| P 3D outside left (-2, 0, 0) | FL 0.2336/0.1652, FR 0.1077/0.0762, BL 0.1168/0.0826, BR 0.1077/0.0762 |
| Q stereo 3D outside front (0, 2, 0) | Mono 0.3750/0.1976 (was 0.1875/0.0988) |

Relations that change: S19 the centre is 0.711 of the left output's level at the left output (-3 dB, constant
power; was 0.5), front right 0.852 (was 0.8); S29 the front left outside is 0.514 of its value at the nearest point
of the room (was 0.5). The 3D delays stay below 2 ms (the back right output's 500 ms are its own). The playlists
need no change.

## Decisions

- User, 2026-12-27: distance-based panning replaces the old model; constant loudness (power over all outputs the
  same wherever the source is); the stereo file in 3D is part of this task; the stereo ("between the ears") width
  belongs to the environment, saved with a default so existing environments load unchanged; the delays are
  calculated too, to the middle of the audience area, each point of a stereo file with its own delays.
- Claus, 2026-12-27: roll-off 6 dB per doubling and blur 0.2 of the spread (reasons above, one place:
  `DistancePanning`); default stereo width 0.5 m (a quarter of the default room's width); a channel's share
  1/sqrt(N); the link's panning ignored in 3D; outside the room the level falls by the same law from the audience
  centre (the room inside stays constant).

## Open questions

- Default stereo width: 0.5 m, or the head size 0.215 m (nearly a mono mix)?
- Roll-off and blur by ear: 6 dB spreads a source at a wall into the far outputs (back pair 6.7 dB below the front
  pair); 12 dB would hold it closer.
- Seats away from the audience centre: the outputs are aligned only at the centre; a seat near the back hears the back
  outputs first and may pull a front source back (precedence). Delays from the source to each output would hold the
  image for every seat (theatre delay-matrix practice), but replace the centre as reference.
- 2D balance at -1 / 1 of a stereo file still plays one channel (as it was).
