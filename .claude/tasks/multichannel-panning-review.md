Status: DONE 2027-01-02. Every finding is fixed or documented: 2, 3, 4, 6, 7, 9 to 13 fixed and tested, 1 (clip
warning) and 8 (live test tone) done with `output-mixer.md`, 5 (the row rule) stays as it is and is stated in the
manual (6.3.3.3 Audio link).

# Multi-channel mapping and panning: review findings

## Goal

Every file channel reaches the outputs at the level the operator expects from the link editor (ticks, balance), the
file's balance and mode, and the 3D position; nothing clips unnoticed.

## Known

Rene's findings were proved by console harnesses on the real classes
(`C:\Temp\next-player\multichannel-panning-review\round1\`: `Pan.cs` with `Pan.out`, `Fx.cs`, `Extra.cs`).

### The law as it is

Gain of file channel c on output o = file volume x link volume x output volume x L x P.

- L, the link: the row of the file's channel count applies (a file with more channels than "Maximum number of inputs"
  gets every channel ticked with the mono row's balance). With T ticks the ticked channels sit evenly from -1 to +1 in
  tick order; d_i = |place_i - balance| / 2; g_i = sqrt(1 - d_i) / sqrt(sum_j (1 - d_j)): constant power for any T
  (`SoundPositionUtility.CalculatePanningCoefficients` / `NormalizeCoefficients`; constant volume would divide by the
  sum, no link uses it). T = 1: 1. T = 2: sqrt(1 - d), the sum is always 1 (balance 0: 0.707 / 0.707). T = 3 at
  balance 0: 0.5 / 0.707 / 0.5, at -1: 0.816 / 0.577 / 0; the ends still do not isolate a channel for T >= 3.
- P, the output in 2D: the X of the outputs that play the file (link and output enabled, at least one tick for the
  file's channel count) is scaled to -0.5..0.5 (`GetOutputPlace`, 0 when all X are equal); with file balance b
  P = sqrt(1 - |b|/2) x sqrt(1 - |x - b/2|). Left / right at b = 0: 0.707 each; an output between them up to 1.0.
  "Fixed to channels": P = 1 on every output (neither the balance nor the place counts; ticks, link balance and link
  volume do).
- 3D: 1/sqrt(channels ticked on the link) per ticked channel x the distance gain of the channel's point; the link
  balance is unused.
- A new link (a click in the link matrix, or the default environment) takes the balance of its output's place:
  `GetOutputPanning` (= 2 x `GetOutputPlace`) over the enabled outputs of the enabled links of its logical channel,
  itself included, for every mapping row it creates (`AudioChannelLink.DefaultPanning`, not saved, set by
  `AudioEnvironmentStorage.PrepareLinks` for a link without mappings after the load). Existing links, and links loaded
  without mappings, are not changed; nothing is recomputed when outputs move.

Level changes for existing shows (power, uncorrelated channels): 3 ticks +2.7 to +3.9 dB, 4 ticks +3.9 to +5.2 dB,
6 ticks +5.5 to +6.9 dB (the coherent sum of 6 ticks at balance 0 rises from 1.29 to 2.43: more clipping, finding 1);
"fixed to channels" end outputs +3 dB; 3D links with one of two channels ticked +3 dB; 2D shows with a disabled
output or an unticked link at an end of the X range: the other outputs spread over the full range.

### Findings

1. Summed channels clip hard and silently: two ticks near balance 0 on an output with P = 1 (one output, a centre
   output, outputs never placed) sum to 1.414; more ticks up to 2.43 (6 at balance 0); 3D up to 1.71. The level bar
   reads after the clamp (`VolumeProvider.vb:470`, `:551`, `:638`) and shows a clean "0 dB". Done with the output
   mixer: the mix is counted before the clamp, a warning and the clipped mark (no limiter, the user's decision).
2. Fixed: a link made by a click takes its output's place (question 1). An output added by hand still gets X 0
   (`AudioOutputEditorControl.vb:195`); a link to it then plays at the place of X 0 among the others.
3. Fixed: "fixed to channels" no longer applies the output's X factor (`PanningCoefficientGenerator`); the
   `PanningModels.Fixed` description says so.
4. Fixed: constant power for any number of ticks; the ends still do not isolate a channel for three or more ticks.
5. Files with three or more channels are a row from left to right in file order: in WAV 5.1 order the right channel
   is louder on the left speaker; also the 3D spread (`PositionCoefficientGenerator.vb:63`). Documented (the user's
   decision: the behaviour stays): manual 6.3.3.3 Audio link, two paragraphs after the "Input channel mapping" one -
   the row along the balance control, no equal levels with three or more ticks, the 5.1 WAV order, the remedy of
   ticking per physical channel in 2D, the row of points in 3D that the ticks do not move.
6. Fixed: the 3D share counts the channels ticked on the link (`PositionCoefficientGeneratorFactory`).
7. Fixed: a panning effect that leaves a file's chain while playing (mode switched, target removed) no longer holds
   the file's position: the file composes its chain again (`PlayerActionFile.SetEffectivePosition`, `Effects` setter;
   `PlayerActionPanningAutomation.PositionMode`). The same flaw of the volume chain is in the Backlog.
8. Fixed with the output mixer: the test tone uses a live coefficient generator (`TestSoundCoefficientGenerator`).
9. Fixed (user's decision: ask before deleting): lowering "Maximum number of inputs" in the link editor asks "Remove
   the mapping row(s) for N channels?" (`ContentModifiedWindow` with "Remove" / "Cancel", Cancel the default) when a
   row to be removed differs from the one the link would create again (all ticked, the mono row's balance); untouched
   rows go without a question. "Cancel" puts the number back. The field's binding is `Explicit`; the link editor
   window applies it through `MappingRowsRules.SetMaxInputs` (`NextPlayer/Configuration`), so loads and other code
   still set `AudioChannelLink.MaxInputs` directly and never ask. Tests `MappingRowsRulesTest`; checked live in two
   skins (`C:\Temp\next-player\mapping-confirm\round1\`).
10. Fixed: `GetMappingOrDefault` reads a snapshot of the mappings taken after every change on the UI thread.
11. Fixed: a NaN balance plays at the centre (`PlayerActionFile.SetPlaybackInfo`), `TrimSample` turns NaN into 0.
12. Fixed: a disabled output or a link without ticks no longer stretches the 2D X range.
13. Fixed: `GetMaxModelValue` is gone (`NormalizeCoefficients`).

Tests: `LinkPanningLawTest` (the law for 1, 2, 3, 4, 6 ticks at balance -1, 0, 0.3, +1; a file above "Maximum number
of inputs"; NaN; the 2D range and fixed mode on outputs at different X; the 3D share), `AudioEnvironmentTest`
(clicked links, default links of a three-channel device), `PanningEffectFileTest` (effects leaving the chain, NaN
balance). `FixedModelTests` pins the ignored balance in fixed mode. `PanningCoefTests` still pins a file-side model
production never sets.

### For the output mixer

The per-provider clamp must go for hosted outputs (or the mixer's count misses the overs of finding 1);
`VolumeProvider.Read` clears beyond `count` (`:430`): a scratch buffer per input; delays and blends count frames of the
provider's rate: the resampler sits before it; the final clamp turns NaN into 0; the test tone needs a live generator.

## Decisions (user, 2026-12-29)

1. A link made by a click takes its balance from its output's place among the linked outputs, by one general rule
   shared with the default environment: yes.
2. "Fixed to channels" plays every ticked channel at the link's level regardless of X: yes (end outputs +3 dB).
3. Constant power for any number of ticks, one formula for all T: yes.
4. Surround files: none are played at the moment; in 2D the remedy is ticking per output; the row rule is documented
   in the manual rework.
5. 3D share by the channels ticked on the link (one tick = full level): yes.
6. "Max volume before clipping" stays as it is: the stereo routing is the most common case.
