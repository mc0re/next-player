Status: 2026-12-28 - built: distance-based gains, stereo as two points with the width in the environment, summing
mixer, the distance fall-off as a setting of the environment's room (default 12 dB, 3 to 18 dB, info notes in the
position editor), the automatic delay mode (aligned at the audience centre inside the audience area, from the source
on or outside the outline of the outputs, a mix between), one set of delays per file from its centre (the channel
points keep their own levels; one modifier per output) and delays that glide between frames while they move; tests
(full run 1616 pass, 0 warnings). Not heard on real outputs; the position editor not looked at in a run. The smoke
expectations are those of the smoke files again (K3, K4, P4 back at their values before the delay mode). Next: a
smoke run; by ear on real outputs.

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
- Delays (`DistancePanning.GetDelays`), per source P (the file's centre: all its channels share them), M the middle
  of the audience area (`Room3D.GetAudienceCentre`), c = 343 m/s, A = max(max_j |O_j - M|, |P - M|) (when the first sound reaches M):
  - aligned: a_i = A - |O_i - M| (all outputs arrive at M together);
  - from the source: s_i = A + |P - O_i| - min_j (|P - O_j| + |O_j - M|) (each output plays when a wave from P passes
    it; the output with the shortest way P - O - M keeps its aligned delay, the others come later by their longer
    way; s_i >= a_i always);
  - delay_i = (a_i + w (s_i - a_i)) / c, w = the source share (`GetSourceShare`). In both sets the first sound reaches M
    at A / c, so the mix never moves the overall lateness: inside the speakers' circle the system's own latency, for a
    point farther from M than every output as late as its own way makes it (continuous, as before).
- Source share w, in the floor plan (X, Y; height ignored): d_A = distance of P to the audience rectangle (0 inside),
  d_H = distance of P to the outline of the outputs when inside it (0 on or outside it, and when the outline has no
  area), w = d_A / max(d_A + d_H, `MinimumDelayTransition` 1 m). So: 0 in the audience area, 1 on and outside the
  outline, between by the share of the way from the audience area to the outline; never decreasing along a line from
  any point of the audience area when the area lies inside the outline (d_H is concave there, d_A convex). Where the
  audience area comes within 1 m of the outline, reaches or passes it, or the outputs border no area (one output, two,
  all in a line), w grows from the audience area's edge over 1 m: 0.5 at 0.5 m out, 1 from 1 m out.
- Outline (`GetFloorOutline`): the convex hull of the outputs projected to the floor (monotone chain); points in line
  are no corners, so one output, two, or all in a line give fewer than three points (no area). Computed once per
  factory with the blur. Outputs above each other count once.
- Outside the room: the gains of the nearest point of the room (`LimitToRoom`), the level x (blurred distance of that
  point to M / of the source to M), the inverse distance law whatever the room's fall-off (continuous at the wall),
  the delays (and the share) from the real point.
- A moving delay (a panning effect: each update a new generator, the provider glides to it) is not cross-faded
  between two taps (no comb): `ChannelModifierCollection.Transition` moves the delay itself. The provider rounds the
  delays it gets to whole frames (`ToWholeFrames`, on the thread of the change) and reads a delay a blend moves from
  the two frames around it (linear interpolation), so it glides without a skipped or repeated sample; a delay at rest
  is read from one frame as before.
- File channels are points of their own, `Room3D.StereoWidth` apart along X (metres), centred at the source, N
  channels evenly over the width; a mono file is one point. Each channel takes the constant-power share 1/sqrt(N)
  (0.7071 of a stereo file, the mono mix a link at panning 0 makes), so width 0 is that mono mix. Gains come from
  each point limited to the room (a point beyond a wall plays as at the wall); the delays are the file's, from its
  centre (the source position: the source share and the lateness outside the room too), the same for all its
  channels, for stereo and for more channels. So material alike on the channels adds up on an output without a comb
  (no notches), at the price of the sides' own timing in a wide file. The link's mapping panning does not apply in 3D
  (the points do its work); its channel selection does.
- `PositionCoefficientGenerator`: per output ONE `ChannelModifier` with a coefficient per source channel (each from
  its own point) at the file's delay: one delay line per output, as in 2D. `VolumeProvider.ProcessAndWriteSamples`
  still adds the modifiers of an output (kept for reflections later). A blend pairs modifiers by index: the file's
  one modifier of the old position with the one of the new, coefficients per channel and the delay moving together
  (a moving delay read between two frames once per output, no longer once per channel point); a blend from or to
  2D pairs the same way. A fade scales the mixed output.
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

## Delays: aligned only (old) against automatic (new)

Room 8 x 8 x 3 m, outputs at the corners on the floor, audience area 4 x 4 m in the middle; delays in ms, FL / FR /
BL / BR; w the source share.

| Source (m) | w | Old | New |
|---|---|---|---|
| Centre (0, 0, 0) | 0 | 0 / 0 / 0 / 0 | 0 / 0 / 0 / 0 |
| In the audience (1, 1.5, 0) | 0 | 0 / 0 / 0 / 0 | 0 / 0 / 0 / 0 |
| Between (0, 3, 0) | 0.50 | 0 / 0 / 0 / 0 | 0 / 0 / 5.7 / 5.7 |
| Between, diagonal (-3, 3, 0) | 0.59 | 0 / 0 / 0 / 0 | 0 / 9.7 / 9.7 / 14.5 |
| Front wall (0, 4, 0) | 1 | 0 / 0 / 0 / 0 | 0 / 0 / 14.4 / 14.4 |
| Front wall, left (-2, 4, 0) | 1 | 0 / 0 / 0 / 0 | 0 / 11.7 / 18.2 / 23.3 |
| At FL (-4, 4, 0) | 1 | 0 / 0 / 0 / 0 | 0 / 23.3 / 23.3 / 33.0 |
| Above the audience edge (0, 2, 3) | 0 | 0 / 0 / 0 / 0 | 0 / 0 / 0 / 0 |
| Outside front (0, 6, 0) | 1 | 1.0 / 1.0 / 1.0 / 1.0 | 1.0 / 1.0 / 19.4 / 19.4 |
| Far outside left (-12, 0, 0) | 1 | 18.5 / 18.5 / 18.5 / 18.5 | 18.5 / 40.5 / 18.5 / 40.5 |

While a source moves (1 cm steps, the largest change of any output's delay): through the transition 9.8 ms per m
(centre to the front wall), 14.1 (to a corner); a squeezed transition (audience area 10 x 10 m, beyond the outline)
22.7; along a stage between a pair of outputs 5.2. As a pitch shift at 1 m/s: 1.0 / 1.4 / 2.3 / 0.5 % (a real source
moving at 1 m/s: 0.3 %), largest on the outputs far from the source, which play it quietest.

Moving delay in the mixer (`AudioOutputTest.VolumeProvider_MovingDelay_NoSampleSteps`: a sine, the delay moved by
0.5 ms per 100 ms update with the effect glide, the largest residual of the sine recursion y(n+1) - 2 cos(w) y(n) +
y(n-1), relative to the amplitude; a pure 0.5 % pitch shift alone gives 0.0002 / 0.005 / 0.014):

| Tone | Whole-frame delays (before) | Between two frames (now) |
|---|---|---|
| 1 kHz | 0.142 | 0.0021 |
| 5 kHz | 0.697 | 0.0103 |
| 10 kHz | 1.307 | 0.0258 |

Before, each frame the delay crossed skipped or repeated a sample: a click of -17 dB at 1 kHz, as loud as the tone at
10 kHz, 10 to 20 times per 100 ms update. Now only the linear interpolation's own colouring is left while the delay
moves: up to -0.6 dB at 5 kHz and -2.4 dB at 10 kHz at the half-frame points, nothing at rest.

Harness: `C:\Temp\next-player\auto-delay\round1\` (`AutoDelay.cs`, `build-run.ps1`, `delays.txt`: the table, the sweeps,
the test values and the smoke expectations below).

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
outside level follows the inverse distance law at any fall-off). The playlists need no change.

With the automatic delays (12 dB; the smoke rooms have an audience of 0 x 0) every value of the table above stands,
peaks and RMS: a mono item's delay only shifts it in time, and a stereo file's channels share one delay per output
(the file's centre), so the crests of its 441 Hz and 882 Hz tones still meet. Computed on the sample grid with the
delays rounded to frames as the provider does (`C:\Temp\next-player\stereo-centre-delays\round1\delays.txt`, the
harness of `auto-delay\round1` run against this build; the delay of each output in ms):

| Item | Peak/RMS per output (delay) |
|---|---|
| K stereo 3D left front | Left 0.7244/0.3866 (0), Right 0.1568/0.0826 (1.80) |
| K stereo 3D front | Left 0.5569/0.3150 (0), Right 0.4751/0.2388 (0) |
| P stereo 3D back | FL 0.0897/0.0486 (3.60), FR 0.0841/0.0433 (3.60), BL 0.2746/0.1655 (0), BR 0.4093/0.2062 (500) |
| Q stereo 3D outside front | Mono 0.3750/0.1976 (2.92) |

At 6 dB (`delays-6.txt`) the stereo items are the bracketed values of the table above (K left front 0.6825 / 0.2946,
K front 0.5477 / 0.5054, P stereo back 0.2109 / 0.2042 / 0.2560 / 0.4390). The smoke files hold these values already
(K3, K4, P4 need no change).

The delays differ between outputs where the source is outside the outline (H at the left output: the right output
5.83 ms later; P front: the back outputs 3.60 ms; P outside front: the back outputs 6.80 ms instead of 1.71), nothing
the level lines can see. The back right output's own 500 ms are unchanged.

## Decisions

- User, 2026-12-27: distance-based panning replaces the old model; constant loudness (power over all outputs the
  same wherever the source is); the stereo file in 3D is part of this task; the stereo ("between the ears") width
  belongs to the environment, saved with a default so existing environments load unchanged; the delays are
  calculated too, to the middle of the audience area.
- User, 2026-12-27 (later): the fall-off ("how far a sound spreads") is a saved setting of the environment's room,
  default 12 dB per doubling, with limits and an explanation of what to listen for; the default stereo width stays
  0.5 m (editable); the 2D balance stays as it is (balance is not position: a stereo file at -1 / 1 plays one
  channel); the delays stay aligned at the audience centre for now.
- Claus, 2026-12-27: blur 0.2 of the spread (one place: `DistancePanning`); a channel's share 1/sqrt(N); the link's
  panning ignored in 3D. Fall-off limits 3 to 18 dB: below 3 dB the outputs play a sound nearly alike wherever it is
  (a quarter of the way between two outputs the far one is only 4.8 dB lower), above 18 dB it snaps to the nearest
  output (at a quarter of the way the far one is already 28.6 dB lower; 24 dB would give 38 dB, nothing left to
  tune). F dB means amplitude ~ 1 / distance ^ (F / 6), so 6 and 12 dB are the inverse distance law and its square
  (0.3 % off the exact dB, inaudible). Stereo width at most 20 m: wider than most halls, the channels beyond the
  walls play as at the walls (the delays are the centre's). Outside the room the level falls by the
  inverse distance law from the audience centre whatever the fall-off: the fall-off shapes how a sound spreads over
  the outputs, a source outside is a real source farther away.

- User, 2026-12-28: the delays follow the sound's position automatically, no switch. Inside the audience area:
  aligned at the audience centre (as built; right for a source among the listeners). On or outside the shape the
  outputs border: delays from the source to each output (the output nearest to the source plays first, so every
  seat gets the first arrival from the source's side). In between: a gradual mix, so a sound moved by a panning
  effect crosses without a jump. Built (model above).
- User, 2026-12-28: outside the room the level falls by 6 dB per doubling of the distance (the physical law),
  whatever the room's fall-off; no setting. Walls and reflections are the task `sound-outside-room.md`.
- User, 2026-12-28: one set of delays per file, from its centre, for stereo and for files with more channels; the
  channel points keep their own levels. (With a set per point, the two points of a stereo file reached one output up
  to the stereo width / c apart, 1.46 ms at 0.5 m, and centred stereo material combed there: first notch near 340 Hz.)
- Claus, 2026-12-28: with one delay per output the channels of a file are one modifier per output (a coefficient
  per channel), not one per point: a blend pairs the file's old and new modifier whatever the channel count, the
  audio thread reads one delay line per output, and the mixer's sum over modifiers stays for reflections.

- Claus, 2026-12-28 (automatic delays): the outline and the audience area are compared in the floor plan, because
  the audience area is a rectangle on the floor and outputs are mostly at one or two heights (a 3D hull of them has no
  volume, and every source above it would count as outside); a source above the audience is aligned at its centre.
  The share is the way from the audience area against the way to the outline (distances, not a ray through the
  source: continuous for any outline, also one the audience centre lies outside of). The least transition of 1 m
  where there is no room between the audience area and the outline: it keeps the delays continuous, at the price of
  reaching the full spread up to 1 m beyond the outline (a narrower one would shift the pitch more while a source
  crosses: 29 ms per metre in an 8 m room at 1 m). The two delay sets are mixed per output by the share: at every
  seat the arrival times move in a straight line from one pattern to the other (each arrival is the emission time
  plus a fixed way), no output jumps, the first sound at the audience centre keeps its time, and every mixed delay
  lies at or above the aligned one. The "from the source" set keeps the first arrival at the centre where the aligned
  set has it, so the overall lateness of a far source stays as before. Moving delays glide between frames (linear
  interpolation) instead of whole frames: the whole-frame steps were clicks (measured above), and they would now come
  with every panning effect in the transition and outside the outline.
- When a source sits on a stage whose outputs border an area that does not hold the audience (all outputs in
  front), the share inside that area stays below 1 (it dips towards the middle of the stage, 1 again at its far
  edge). Accepted: it follows the rule as stated, stays continuous, and such a stage mostly has its outputs in a line.

## Open questions

- By ear: the 12 dB default, the 0.2 blur, the 1 m transition and the delays from the source have not been heard on
  real outputs.
