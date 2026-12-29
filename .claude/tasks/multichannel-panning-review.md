Status: 2026-12-29 OPEN. Rene reviewed the multi-channel mapping and panning code (as of `b88d8a5`); nothing is fixed.
Next: the user's decisions below; the clipping part goes with `output-mixer.md`.

# Multi-channel mapping and panning: review findings

## Goal

Every file channel reaches the outputs at the level the operator expects from the link editor (ticks, balance), the
file's balance and mode, and the 3D position; nothing clips unnoticed.

## Known

Proved by console harnesses on the real classes (`C:\Temp\next-player\multichannel-panning-review\round1\`: `Pan.cs`
with `Pan.out`, `Fx.cs`, `Extra.cs`) unless marked "read". All long-standing behaviour.

### The law as it is

Gain of file channel c on output o = file volume x link volume x output volume x L x P.

- L, the link: the row of the file's channel count applies (a file with more channels than "Maximum number of inputs"
  gets every channel ticked with the mono row's balance). With T ticks the ticked channels sit evenly from -1 to +1 in
  tick order; d = |channel place - balance| / 2. T = 1: 1.0. T = 2: sqrt(1 - d) (balance 0: 0.707 / 0.707; -1:
  1 / 0). T >= 3: sqrt(1 - d) / (0.642 T): three ticks at balance 0 give 0.367 / 0.519 / 0.367, at -1 they give
  0.519 / 0.367 / 0; total power -2.7 to -6.9 dB against two ticks; no end isolates a channel.
- P, the output in 2D: the X of the linked outputs is scaled to -1..+1; with file balance b (fixed to channels: b = 0)
  P = sqrt(1 - |b|/2) x sqrt(1 - |x - b|/2). Left / right at b = 0: 0.707 each; an output between them up to 1.0.
- 3D: 1/sqrt(file channels) per ticked channel x the distance gain of the channel's point; the link balance is unused.

### Findings

1. Summed channels clip hard and silently: two ticks near balance 0 on an output with P = 1 (one output, a centre
   output, outputs never placed) sum to 1.414; three or more ticks 1.25 to 1.31; 3D up to 1.71. The level bar reads
   after the clamp (`VolumeProvider.vb:470`, `:551`, `:638`) and shows a clean "0 dB". "Set the volume to the maximum
   before clipping" (`PlayerWindow.xaml.vb:1671-1677`) ignores the route.
2. A link made by a click (balance 0, all ticked; `ChannelLinkCell.vb:212`) and an output added by hand (X 0;
   `AudioOutputEditorControl.vb:195`) play stereo files as mono on every such output.
3. "Fixed to channels" still applies the output's X factor (`PanningCoefficientGenerator.vb:50-51`): end outputs
   0.707, a centre output 1.0. `PanningModels.vb:10` documents "1/N", which is neither.
4. Three or more ticks: the level steps down (`GetMaxModelValue`, `SoundPositionUtility.vb:113`) and the ends do not
   isolate a channel.
5. Files with three or more channels are a row from left to right in file order: in WAV 5.1 order the right channel
   is louder on the left speaker; also the 3D spread (`PositionCoefficientGenerator.vb:63`).
6. 3D uses 1/sqrt(file channels) whatever is ticked (`PositionCoefficientGeneratorFactory.vb:88`): one tick of a
   stereo file is 3 dB down, and L-only / R-only links lose a channel near the other side.
7. A file keeps the position of a panning effect that leaves its chain while playing (mode switched or target
   removed): `PlayerActionPanningAutomation.vb:52-55`, `PlayerActionFile.vb:559-576`; the existing test uses a double.
8. The test tone ignores volume changes while it plays (`AudioPhysicalChannel.vb:429-442`).
9. Lowering "Maximum number of inputs" deletes the mappings above it at once (`AudioChannelLink.vb:117-122`, read).
10. `GetMappingOrDefault` copies the list while the UI may change it (`AudioChannelLink.vb:235`): a file start can
    fail in that moment.
11. NaN passes the balance clamp and the sample clamp (`PlayerActionFile.vb:1185`, `TrimSample`): only from a
    hand-edited file, but with a mixer it would poison a device channel.
12. A disabled output or a link without ticks still stretches the 2D X range
    (`PanningCoefficientGeneratorFactory.vb:30`).
13. `GetMaxModelValue` for ConstantVolume and Angular is unreachable and wrong.

Tests: unpinned are four or more ticks, three ticks off centre, a file above "Maximum number of inputs", any 2D gain
with outputs at different X, fixed mode on placed outputs, the 3D share with partial ticks. `PanningCoefTests` pins a
file-side model production never sets.

### For the output mixer

The per-provider clamp must go for hosted outputs (or the mixer's count misses the overs of finding 1);
`VolumeProvider.Read` clears beyond `count` (`:430`): a scratch buffer per input; delays and blends count frames of the
provider's rate: the resampler sits before it; the final clamp turns NaN into 0; the test tone needs a live generator.

## Open questions

1. Balance of a link made by a click: from the output's place among the linked outputs (as the default environment
   does)? Rene: yes.
2. "Fixed to channels" plays every ticked channel at the link's level regardless of X (existing fixed-mode shows get
   3 dB louder on end outputs)? Rene: yes.
3. Three or more ticks: constant power for any number of ticks (larger correlated sums, relies on the clip warning)?
   Rene: yes.
4. Are surround files (more than two channels) played in shows, and in which layouts? If not: document the row rule.
5. 3D share by the channels ticked on the link (one tick = full level)? Rene: yes.
6. "Max volume before clipping" true for the route? Rene: yes, with the mixer warning.
