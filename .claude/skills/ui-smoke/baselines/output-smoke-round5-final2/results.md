# UI smoke tests, 2026-12-27 12:30

Build: NextPlayer.exe of 2026-12-27 12:13:51, 2026-12-27 12:30:37, 2026-12-27 12:32:37 (one entry per build the player started from), tree C:\Dev\next-player, branch feature/window-frame, HEAD 7139352 Settings: ask to save unsaved skin changes on close; a saved skin becomes the current one (plus its working tree; the example playlist as in HEAD of C:\Dev\next-player).
Run from the copy C:\Temp\next-player\run\Debug; playlist C:\Temp\next-player\output-smoke\round5\final2\Examples\Playlists\All features example.tpl; S9 to S16: C:\Temp\next-player\output-smoke\round5\final2\output\Output levels.tpl with -Levels, level lines in C:\Temp\next-player\output-smoke\round5\final2\levels.txt; S17 to S25: C:\Temp\next-player\output-smoke\round5\final2\output\Output levels 2.tpl with -Levels, level lines in C:\Temp\next-player\output-smoke\round5\final2\levels2.txt; S26 to S29: C:\Temp\next-player\output-smoke\round5\final2\output\Output levels 3.tpl with -Levels, level lines in C:\Temp\next-player\output-smoke\round5\final2\levels3.txt; S30: C:\Temp\next-player\output-smoke\round5\final2\output\Output levels 4.tpl with -Levels, level lines in C:\Temp\next-player\output-smoke\round5\final2\levels4.txt.
Windows 10.0.26300.0, PowerShell 7.6.11.

| Scenario | Result | Time |
|---|---|---|
| S9 Output: silence before the start | PASS | 16.3 s |
| S10 Output: main playback (A main) | PASS | 2.6 s |
| S11 Output: parallel playback (A parallel, button 1) | PASS | 15.1 s |
| S12 Output: volume effect on the main (B) | PASS | 11.3 s |
| S13 Output: panning effect on the main (C) | PASS | 11.5 s |
| S14 Output: volume effect on the parallel (D) | PASS | 16.3 s |
| S15 Output: panning effect on the parallel (E) | PASS | 11.1 s |
| S16 Output: silence after "Reset the list" | PASS | 9.1 s |
| S17 Output: a stereo file at four balances (F) | PASS | 26.3 s |
| S18 Output: item volume and balance of a mono file (G) | PASS | 19.7 s |
| S19 Output: 3D positions (H) | PASS | 12.1 s |
| S20 Output: pause and resume of a main with a parallel (I) | PASS | 19 s |
| S21 Output: fixed to channels, a stereo file in 3D (K) | FAIL | 13.3 s |
| S22 Output: cross-fade started before the end (L) | PASS | 22.8 s |
| S23 Output: pause during the cross-fade (L) | PASS | 13.4 s |
| S24 Output: a main start ends a pause (L, M) | PASS | 6.4 s |
| S25 Output: pause during a volume effect (M) | PASS | 17.1 s |
| S26 Output: four outputs, output volume and delay (P) | PASS | 15.9 s |
| S27 Output: a stereo file on four outputs, a link taking both channels (P) | PASS | 6.2 s |
| S28 Output: 3D with four outputs, in Y and Z (P) | PASS | 12.3 s |
| S29 Output: sources outside the room, current rule (P) | PASS | 6.7 s |
| S30 Output: one output, mono and stereo (Q) | PASS | 38.4 s |

## S9 Output: silence before the start

- ok   log: 'Output levels are logged every 250 ms' at 12:30:07.429
- ok   first level line after the load (after the first press) lists 1 'Left'; 2 'Right'
- ok   every level line before the first press is silent (1 line(s))
- ok   no new line for 2 s after the first (0)
- ok   next action 'A main' (found 'A main')
- info: the first level line (12:30:12.401, 1 'Default device'; 2 'Default device') came before the playlist was loaded (12:30:19.491)

## S10 Output: main playback (A main)

- ok   log: Started main action 'A main' 0.58 s after the press (at most 10)
- ok   A main alone, left, t 0.75 to 2.33: peak median 0.2500, expected 0.2500 +- 0.0175 (6 lines)
- ok   A main alone, left, t 0.75 to 2.33: rms median 0.1768, expected 0.1768 +- 0.0153
- ok   A main alone, right, t 0.75 to 2.33: peak median 0.2500, expected 0.2500 +- 0.0175 (6 lines)
- ok   A main alone, right, t 0.75 to 2.33: rms median 0.1768, expected 0.1768 +- 0.0153
- info: offset tA to the first level: 0.98 s

## S11 Output: parallel playback (A parallel, button 1)

- ok   log: Started parallel action 'A parallel' 0.82 s after the press (at most 10), tA + 2.83 s
- ok   A parallel plays, left, t 0.75 to 1.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   A parallel plays, right, t 0.75 to 1.50: peak median 0.2500, expected 0.2500 +- 0.0175 (3 lines)
- ok   A parallel ended, left, t 2.75 to 11.67: peak median 0.2500, expected 0.2500 +- 0.0175 (34 lines)
- ok   A parallel ended, left, t 2.75 to 11.67: rms median 0.1768, expected 0.1768 +- 0.0153
- ok   A parallel ended, right, t 2.75 to 11.67: peak median 0.2500, expected 0.2500 +- 0.0175 (34 lines)
- ok   A parallel ended, right, t 2.75 to 11.67: rms median 0.1768, expected 0.1768 +- 0.0153
- ok   end of A: the last line before the next start is silent at t 15.90 s (expected silent at 14.75 to 16.50)
- ok   after A: next action 'B main' (found 'B main')
- info: offset tAp to the first line with the parallel (left above 0.3): 0.26 s

## S12 Output: volume effect on the main (B)

- ok   B volume 1, left, t 0.75 to 1.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   B volume 1, left, t 0.75 to 1.50: rms median 0.3533, expected 0.3536 +- 0.0206
- ok   B falling, left, t 2.00 to 4.50: falling ramp 0.5000 to 0.1250, 6 line(s) between, in order (0.3969 0.3406 0.3125 0.2562 0.2000 0.1719)
- ok   B volume 0.25, left, t 4.75 to 5.50: peak median 0.1250, expected 0.1250 +- 0.0138 (3 lines)
- ok   B volume 0.25, left, t 4.75 to 5.50: rms median 0.0884, expected 0.0884 +- 0.0127
- ok   B rising, left, t 6.00 to 8.50: rising ramp 0.1250 to 0.5000, 7 line(s) between, in order (0.1531 0.2094 0.2375 0.2937 0.3781 0.3781 0.4344)
- ok   B volume 1 again, left, t 8.75 to 9.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   B volume 1 again, left, t 8.75 to 9.50: rms median 0.3535, expected 0.3536 +- 0.0206
- ok   B volume 1, right, t 0.75 to 1.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   B volume 1, right, t 0.75 to 1.50: rms median 0.3533, expected 0.3536 +- 0.0206
- ok   B falling, right, t 2.00 to 4.50: falling ramp 0.5000 to 0.1250, 6 line(s) between, in order (0.3969 0.3406 0.3125 0.2562 0.2000 0.1719)
- ok   B volume 0.25, right, t 4.75 to 5.50: peak median 0.1250, expected 0.1250 +- 0.0138 (3 lines)
- ok   B volume 0.25, right, t 4.75 to 5.50: rms median 0.0884, expected 0.0884 +- 0.0127
- ok   B rising, right, t 6.00 to 8.50: rising ramp 0.1250 to 0.5000, 7 line(s) between, in order (0.1531 0.2094 0.2375 0.2937 0.3781 0.3781 0.4344)
- ok   B volume 1 again, right, t 8.75 to 9.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   B volume 1 again, right, t 8.75 to 9.50: rms median 0.3535, expected 0.3536 +- 0.0206
- ok   B: left and right equal on every line t 0.75 to 9.5, on the ramps within one effect step more (34 lines, 0 unequal, largest difference 0.0000)
- ok   end of B: the last line before the next start is silent at t 10.29 s (expected silent at 9.75 to 11.50)
- info: B line nearest t 3 s (volume 0.625: 0.3125): t 2.95 L 0.3969 R 0.3969
- info: B line nearest t 7 s (volume 0.625: 0.3125): t 6.90 L 0.2375 R 0.2375
- info: offset tB to the first level: 0.33 s

## S13 Output: panning effect on the main (C)

- ok   C hard left, left, t 0.75 to 1.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   C hard left, left, t 0.75 to 1.50: rms median 0.3533, expected 0.3536 +- 0.0206
- ok   C hard left, right, t 0.75 to 1.50: peak median 0.0000, expected 0.0000 +- 0.0100 (3 lines)
- ok   C to the centre, left, t 2.00 to 4.50: every peak in 0.4750 to 0.5560 (9 lines, min 0.5000, max 0.5297)
- ok   C to the centre, right, t 2.00 to 4.50: rising ramp 0.0000 to 0.5000, 6 line(s) between, in order (0.1326 0.1732 0.2430 0.3364 0.3364 0.4243)
- ok   C centre, left, t 4.75 to 5.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   C centre, left, t 4.75 to 5.50: rms median 0.3535, expected 0.3536 +- 0.0206
- ok   C centre, right, t 4.75 to 5.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   C centre, right, t 4.75 to 5.50: rms median 0.3535, expected 0.3536 +- 0.0206
- ok   C to hard right, left, t 6.00 to 8.50: falling ramp 0.5000 to 0.0000, 7 line(s) between, in order (0.4433 0.4433 0.3563 0.3264 0.2646 0.1976 0.1603)
- ok   C to hard right, right, t 6.00 to 8.50: every peak in 0.4750 to 0.5560 (9 lines, min 0.5000, max 0.5300)
- ok   C hard right, left, t 8.75 to 9.50: peak median 0.0000, expected 0.0000 +- 0.0100 (3 lines)
- ok   C hard right, right, t 8.75 to 9.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   C hard right, right, t 8.75 to 9.50: rms median 0.3535, expected 0.3536 +- 0.0206
- ok   C start: right 0.0000 at most 2 % of left 0.5000
- ok   C middle: left 0.5000 and right 0.5000 equal within 5 %
- ok   C end: left 0.0000 at most 2 % of right 0.5000
- ok   end of C: the last line before the next start is silent at t 10.35 s (expected silent at 9.75 to 11.50)
- info: offset tC to the first level: 0.42 s

## S14 Output: volume effect on the parallel (D)

- ok   log: Trigger 'D parallel' activated at 12:31:06.052
- ok   tDp - tD = 2.07 s (expected 2.0 +- 0.5)
- ok   D main alone, left, t 0.75 to 1.57: peak median 0.0000, expected 0.0000 +- 0.0100 (3 lines)
- ok   D main alone, right, t 0.75 to 1.57: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   D main alone, right, t 0.75 to 1.57: rms median 0.3533, expected 0.3536 +- 0.0206
- ok   D parallel volume 1, left, t 0.75 to 1.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   D parallel falling, left, t 2.00 to 4.50: falling ramp 0.5000 to 0.1250, 6 line(s) between, in order (0.3969 0.3969 0.3406 0.2562 0.2281 0.1719)
- ok   D parallel volume 0.25, left, t 4.75 to 5.50: peak median 0.1250, expected 0.1250 +- 0.0138 (3 lines)
- ok   D parallel rising, left, t 6.00 to 8.50: rising ramp 0.1250 to 0.5000, 8 line(s) between, in order (0.1531 0.2094 0.2375 0.2937 0.3219 0.3781 0.4344 0.4625)
- ok   D parallel volume 1 again, left, t 8.75 to 9.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   D parallel ended, left, t 10.75 to 12.43: peak median 0.0000, expected 0.0000 +- 0.0100 (6 lines)
- ok   D parallel ended, right, t 10.75 to 12.43: peak median 0.5000, expected 0.5000 +- 0.0250 (6 lines)
- ok   D parallel ended, right, t 10.75 to 12.43: rms median 0.3536, expected 0.3536 +- 0.0206
- ok   D main untouched by the effect, right, t 0.75 to 14.50: every peak in 0.4750 to 0.5250 (52 lines, min 0.5000, max 0.5000)
- ok   end of D: the last line before the next start is silent at t 15.33 s (expected silent at 14.75 to 16.50)
- info: offset tD to the first level: 0.34 s; tDp to the parallel (left above 0.01): 0.12 s

## S15 Output: panning effect on the parallel (E)

- ok   tEp - tE = 1.04 s (expected 1.0 +- 0.5)
- ok   no line above 0.01 from tE to tEp (the carrier is silence; 0 found)
- ok   E hard left, left, t 0.75 to 1.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   E hard left, right, t 0.75 to 1.50: peak median 0.0000, expected 0.0000 +- 0.0100 (3 lines)
- ok   E to the centre, left, t 2.00 to 4.50: every peak in 0.4750 to 0.5560 (10 lines, min 0.5000, max 0.5297)
- ok   E to the centre, right, t 2.00 to 4.50: rising ramp 0.0000 to 0.5000, 6 line(s) between, in order (0.1326 0.1732 0.2430 0.2751 0.3364 0.4243)
- ok   E centre, left, t 4.75 to 5.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   E centre, right, t 4.75 to 5.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   E to hard right, left, t 6.00 to 8.50: falling ramp 0.5000 to 0.0000, 7 line(s) between, in order (0.4433 0.3563 0.3264 0.2646 0.2320 0.1603 0.1173)
- ok   E to hard right, right, t 6.00 to 8.50: every peak in 0.4750 to 0.5560 (9 lines, min 0.5000, max 0.5300)
- ok   E hard right, left, t 8.75 to 9.50: peak median 0.0000, expected 0.0000 +- 0.0100 (3 lines)
- ok   E hard right, right, t 8.75 to 9.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- info: offset tEp to the first level: 0.17 s

## S16 Output: silence after "Reset the list"

- ok   reset pressed at tEp + 9.52 s (9.5 to 12)
- ok   a silent line within 1.5 s after the reset press returned (0.39 s; tR + 1.66 s)
- ok   no line after it until tEp + 16.5 s (0 found: the reset stopped the parallel)
- ok   Now panel 'No action' (found 'No action')
- ok   next action 'A main' (found 'A main')
- ok   no playing position on screen ()
- info: the reset press took 1.27 s (UI Automation)

## S17 Output: a stereo file at four balances (F)

- ok   log: Loaded playlist '...Output levels 2.tpl', 20 items. at 12:31:52.117
- ok   next action at the load 'F stereo centre' (found 'F stereo centre')
- ok   first level line after the load (after the first press) lists 1 'Left'; 2 'Right'
- ok   log: Started main action 'F stereo centre' 0.71 s after the press (at most 10)
- ok   F stereo centre (balance 0), left, t 0.75 to 2.00: peak median 0.5000, expected 0.5000 +- 0.0250 (5 lines)
- ok   F stereo centre (balance 0), left, t 0.75 to 2.00: rms median 0.3533, expected 0.3536 +- 0.0206
- ok   F stereo centre (balance 0), right, t 0.75 to 2.00: peak median 0.2500, expected 0.2500 +- 0.0175 (5 lines)
- ok   F stereo centre (balance 0), right, t 0.75 to 2.00: rms median 0.1768, expected 0.1768 +- 0.0153
- ok   log: Started parallel action 'F stereo half left' 3.84 s after 'F stereo centre' (3.0 plus the sound's delay: 2.75 to 5.00, the first start after the load)
- ok   F stereo half left (balance -0.5), left, t 0.75 to 2.00: peak median 0.5303, expected 0.5303 +- 0.0259 (4 lines)
- ok   F stereo half left (balance -0.5), left, t 0.75 to 2.00: rms median 0.3750, expected 0.3750 +- 0.0213
- ok   F stereo half left (balance -0.5), right, t 0.75 to 2.00: peak median 0.1531, expected 0.1531 +- 0.0146 (4 lines)
- ok   F stereo half left (balance -0.5), right, t 0.75 to 2.00: rms median 0.1083, expected 0.1083 +- 0.0132
- ok   log: Started parallel action 'F stereo left' 3.06 s after 'F stereo half left' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   F stereo left (balance -1), left, t 0.75 to 2.00: peak median 0.5000, expected 0.5000 +- 0.0250 (5 lines)
- ok   F stereo left (balance -1), left, t 0.75 to 2.00: rms median 0.3534, expected 0.3536 +- 0.0206
- ok   F stereo left (balance -1), right, t 0.75 to 2.00: peak median 0.0000, expected 0.0000 +- 0.0100 (5 lines)
- ok   log: Started parallel action 'F stereo right' 3.07 s after 'F stereo left' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   F stereo right (balance 1), left, t 0.75 to 2.00: peak median 0.0000, expected 0.0000 +- 0.0100 (5 lines)
- ok   F stereo right (balance 1), right, t 0.75 to 2.00: peak median 0.2500, expected 0.2500 +- 0.0175 (5 lines)
- ok   F stereo right (balance 1), right, t 0.75 to 2.00: rms median 0.1768, expected 0.1768 +- 0.0153
- ok   end of the chain ('F stereo right', 2.5 s): the last line before the next start is silent at t 2.68 s (expected silent at 2.25 to 4.00)
- info: offset tF1 to the first level: 0.91 s
- info: left output at balance -1 0.5000, at balance 0 0.5000: the file's right channel is dropped, not moved to the left

## S18 Output: item volume and balance of a mono file (G)

- ok   log: Started main action 'G volume 0.8' 0.74 s after the press (at most 10)
- ok   G volume 0.8 (volume 0.8, balance 0), left, t 0.75 to 2.00: peak median 0.4000, expected 0.4000 +- 0.0220 (5 lines)
- ok   G volume 0.8 (volume 0.8, balance 0), left, t 0.75 to 2.00: rms median 0.2828, expected 0.2828 +- 0.0185
- ok   G volume 0.8 (volume 0.8, balance 0), right, t 0.75 to 2.00: peak median 0.4000, expected 0.4000 +- 0.0220 (5 lines)
- ok   G volume 0.8 (volume 0.8, balance 0), right, t 0.75 to 2.00: rms median 0.2828, expected 0.2828 +- 0.0185
- ok   log: Started parallel action 'G volume 0.2' 3.34 s after 'G volume 0.8' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   G volume 0.2 (volume 0.2, balance 0), left, t 0.75 to 2.00: peak median 0.1000, expected 0.1000 +- 0.0130 (4 lines)
- ok   G volume 0.2 (volume 0.2, balance 0), left, t 0.75 to 2.00: rms median 0.0707, expected 0.0707 +- 0.0121
- ok   G volume 0.2 (volume 0.2, balance 0), right, t 0.75 to 2.00: peak median 0.1000, expected 0.1000 +- 0.0130 (4 lines)
- ok   G volume 0.2 (volume 0.2, balance 0), right, t 0.75 to 2.00: rms median 0.0707, expected 0.0707 +- 0.0121
- ok   log: Started parallel action 'G half left' 3.08 s after 'G volume 0.2' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   G half left (balance -0.5), left, t 0.75 to 2.00: peak median 0.5303, expected 0.5303 +- 0.0259 (5 lines)
- ok   G half left (balance -0.5), left, t 0.75 to 2.00: rms median 0.3750, expected 0.3750 +- 0.0213
- ok   G half left (balance -0.5), right, t 0.75 to 2.00: peak median 0.3062, expected 0.3062 +- 0.0192 (5 lines)
- ok   G half left (balance -0.5), right, t 0.75 to 2.00: rms median 0.2165, expected 0.2165 +- 0.0165
- ok   log: Started parallel action 'G half right' 3.07 s after 'G half left' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   G half right (balance 0.5), left, t 0.75 to 2.00: peak median 0.3062, expected 0.3062 +- 0.0192 (5 lines)
- ok   G half right (balance 0.5), left, t 0.75 to 2.00: rms median 0.2164, expected 0.2165 +- 0.0165
- ok   G half right (balance 0.5), right, t 0.75 to 2.00: peak median 0.5303, expected 0.5303 +- 0.0259 (5 lines)
- ok   G half right (balance 0.5), right, t 0.75 to 2.00: rms median 0.3748, expected 0.3750 +- 0.0213
- ok   log: Started parallel action 'G left' 3.03 s after 'G half right' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   G left (balance -1), left, t 0.75 to 2.00: peak median 0.5000, expected 0.5000 +- 0.0250 (5 lines)
- ok   G left (balance -1), left, t 0.75 to 2.00: rms median 0.3536, expected 0.3536 +- 0.0206
- ok   G left (balance -1), right, t 0.75 to 2.00: peak median 0.0000, expected 0.0000 +- 0.0100 (5 lines)
- ok   log: Started parallel action 'G right' 3.05 s after 'G left' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   G right (balance 1), left, t 0.75 to 2.00: peak median 0.0000, expected 0.0000 +- 0.0100 (5 lines)
- ok   G right (balance 1), right, t 0.75 to 2.00: peak median 0.5000, expected 0.5000 +- 0.0250 (5 lines)
- ok   G right (balance 1), right, t 0.75 to 2.00: rms median 0.3534, expected 0.3536 +- 0.0206
- ok   end of the chain ('G right', 2.5 s): the last line before the next start is silent at t 2.95 s (expected silent at 2.25 to 4.00)
- info: offset tG1 to the first level: 0.38 s

## S19 Output: 3D positions (H)

- ok   log: Started main action 'H at left output' 2.36 s after the press (at most 10)
- ok   H at left output (3D (-1, 0, 0)), left, t 0.75 to 2.00: peak median 0.7071, expected 0.7071 +- 0.0312 (5 lines)
- ok   H at left output (3D (-1, 0, 0)), left, t 0.75 to 2.00: rms median 0.4998, expected 0.5000 +- 0.0250
- ok   H at left output (3D (-1, 0, 0)), right, t 0.75 to 2.00: peak median 0.0000, expected 0.0000 +- 0.0100 (5 lines)
- ok   log: Started parallel action 'H front right' 3.38 s after 'H at left output' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   H front right (3D (0.5, 1, 0)), left, t 0.75 to 2.00: peak median 0.0000, expected 0.0000 +- 0.0100 (5 lines)
- ok   H front right (3D (0.5, 1, 0)), right, t 0.75 to 2.00: peak median 0.5657, expected 0.5657 +- 0.0270 (5 lines)
- ok   H front right (3D (0.5, 1, 0)), right, t 0.75 to 2.00: rms median 0.3998, expected 0.4000 +- 0.0220
- ok   log: Started parallel action 'H centre' 3.06 s after 'H front right' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   H centre (3D (0, 0, 0)), left, t 0.75 to 2.00: peak median 0.3535, expected 0.3536 +- 0.0206 (5 lines)
- ok   H centre (3D (0, 0, 0)), left, t 0.75 to 2.00: rms median 0.2500, expected 0.2500 +- 0.0175
- ok   H centre (3D (0, 0, 0)), right, t 0.75 to 2.00: peak median 0.3535, expected 0.3536 +- 0.0206 (5 lines)
- ok   H centre (3D (0, 0, 0)), right, t 0.75 to 2.00: rms median 0.2500, expected 0.2500 +- 0.0175
- ok   end of the chain ('H centre', 2.5 s): the last line before the next start is silent at t 2.88 s (expected silent at 2.25 to 4.00)
- ok   centre left 0.3535 is -6.02 dB against 0.7071 at the left output (expected -6.02 dB, ratio 0.5 +- 0.05)
- ok   centre right 0.3535 is -6.02 dB against 0.7071 at the left output (expected -6.02 dB, ratio 0.5 +- 0.05)
- ok   front right 0.5657 is -1.94 dB against 0.7071 at the left output (expected -1.94 dB, ratio 0.8 +- 0.05: 1.118 m instead of 1 m)
- info: offset tH1 to the first level: 0.40 s

## S20 Output: pause and resume of a main with a parallel (I)

- ok   log: Started main action 'I main' 0.87 s after the press (at most 10)
- ok   tIp - tI = 1.05 s (expected 1.0 +- 0.5)
- ok   log: 'Playback paused: 2 action(s).' (found 'Playback paused: 2 action(s).')
- ok   "Resume playback" enabled while paused
- ok   I parallel before the pause, left, t 0.75 to 3.45: peak median 0.5000, expected 0.5000 +- 0.0250 (11 lines)
- ok   I main before the pause, right, t 0.75 to 3.45: peak median 0.5000, expected 0.5000 +- 0.0250 (11 lines)
- ok   a silent line within 1 s after the pause log line (tPause + 0.62 s)
- ok   no line with sound after it until the resume log line, 2.78 s later (0 found)
- ok   log: 'Playback resumed: 2 action(s).' (found 'Playback resumed: 2 action(s).')
- ok   I after the resume: sound without a break from + 0.25 to + 8.66 s after the resume line (32 lines)
- ok   I parallel after the resume, left, t 0.75 to 4.91: peak median 0.5000, expected 0.5000 +- 0.0250 (16 lines)
- ok   I main after the resume, before its step, right, t 0.75 to 4.91: peak median 0.5000, expected 0.5000 +- 0.0250 (16 lines)
- ok   I main after its step, right, t 6.16 to 8.91: peak median 0.2500, expected 0.2500 +- 0.0175 (10 lines)
- ok   I main's step (right peak below 0.375) at tResume + 5.59 s: expected 5.41 -0.75/+1.5 (it went on where it stopped; a restart would give 10.00)
- ok   I parallel's end (left peak at most 0.01) at tResume + 6.64 s: expected 6.46 -0.75/+1.5 (it went on where it stopped; a restart would give 10.00)
- ok   end of I main: the last line is silent at tResume + 9.80 s (expected silent at 9.41 -0.75/+1.5; a restart would end at 14.00)
- info: played before the pause (log times): I main 4.60 s, I parallel 3.55 s; paused 3.40 s; pause press took 1.09 s, resume press 0.89 s
- info: offset tResume to the first level: 0.09 s

## S21 Output: fixed to channels, a stereo file in 3D (K)

- ok   log: Started main action 'K fixed mono' 0.90 s after the press (at most 10)
- ok   K fixed mono (fixed to channels, stored balance -1, a panning effect), left, t 0.75 to 2.00: peak median 0.5000, expected 0.5000 +- 0.0250 (5 lines)
- ok   K fixed mono (fixed to channels, stored balance -1, a panning effect), left, t 0.75 to 2.00: rms median 0.3535, expected 0.3536 +- 0.0206
- ok   K fixed mono (fixed to channels, stored balance -1, a panning effect), right, t 0.75 to 2.00: peak median 0.5000, expected 0.5000 +- 0.0250 (5 lines)
- ok   K fixed mono (fixed to channels, stored balance -1, a panning effect), right, t 0.75 to 2.00: rms median 0.3535, expected 0.3536 +- 0.0206
- ok   log: Started parallel action 'K fixed stereo' 3.22 s after 'K fixed mono' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   K fixed stereo (stereo, fixed to channels, stored balance 1), left, t 0.75 to 2.00: peak median 0.5000, expected 0.5000 +- 0.0250 (5 lines)
- ok   K fixed stereo (stereo, fixed to channels, stored balance 1), left, t 0.75 to 2.00: rms median 0.3534, expected 0.3536 +- 0.0206
- ok   K fixed stereo (stereo, fixed to channels, stored balance 1), right, t 0.75 to 2.00: peak median 0.2500, expected 0.2500 +- 0.0175 (5 lines)
- ok   K fixed stereo (stereo, fixed to channels, stored balance 1), right, t 0.75 to 2.00: rms median 0.1768, expected 0.1768 +- 0.0153
- ok   log: Started parallel action 'K stereo 3D left front' 3.06 s after 'K fixed stereo' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   K stereo 3D left front (stereo, 3D (-0.5, 0.5, 0)), left, t 0.75 to 2.00: peak median 0.7071, expected 0.7071 +- 0.0312 (5 lines)
- ok   K stereo 3D left front (stereo, 3D (-0.5, 0.5, 0)), left, t 0.75 to 2.00: rms median 0.4999, expected 0.5000 +- 0.0250
- ok   K stereo 3D left front (stereo, 3D (-0.5, 0.5, 0)), right, t 0.75 to 2.00: peak median 0.0000, expected 0.0000 +- 0.0100 (5 lines)
- ok   log: Started parallel action 'K stereo 3D front' 3.08 s after 'K stereo 3D left front' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   K stereo 3D front (stereo, 3D (0, 1, 0)), left, t 0.75 to 2.00: peak median 0.3535, expected 0.3536 +- 0.0206 (5 lines)
- ok   K stereo 3D front (stereo, 3D (0, 1, 0)), left, t 0.75 to 2.00: rms median 0.2500, expected 0.2500 +- 0.0175
- ok   K stereo 3D front (stereo, 3D (0, 1, 0)), right, t 0.75 to 2.00: peak median 0.1768, expected 0.1768 +- 0.0153 (5 lines)
- ok   K stereo 3D front (stereo, 3D (0, 1, 0)), right, t 0.75 to 2.00: rms median 0.1250, expected 0.1250 +- 0.0138
- ok   end of the chain ('K stereo 3D front', 2.5 s): the last line before the next start is silent at t 2.72 s (expected silent at 2.25 to 4.00)
- ok   K fixed mono under the panning effect, left, t 0.75 to 2.25: every peak in 0.4750 to 0.5250 (6 lines, min 0.5000, max 0.5000)
- ok   K fixed mono under the panning effect, right, t 0.75 to 2.25: every peak in 0.4750 to 0.5250 (6 lines, min 0.5000, max 0.5000)
- FAIL log errors: 2026-12-27 12:33:03.162 +01:00 [ERR] NAudioPlayer; repeats of this error are counted, not logged || System.Threading.Tasks.TaskCanceledException: A task was canceled. || 2026-12-27 12:33:03.163 +01:00 [ERR] Operation of the player of null failed || System.Threading.Tasks.TaskCanceledException: A task was canceled.
- info: offset tK1 to the first level: 0.34 s

## S22 Output: cross-fade started before the end (L)

- ok   log: Started main action 'L fading out' 2.28 s after the press (at most 10)
- ok   log: Started main action 'L fading in' 5.03 s after 'L fading out' (15 - 10 s plus the sound's delay: 4.75 to 6.0)
- ok   L fading out alone, left, t 0.75 to 4.53: peak median 0.5000, expected 0.5000 +- 0.0250 (15 lines)
- ok   L fading out alone, left, t 0.75 to 4.53: rms median 0.3536, expected 0.3536 +- 0.0206
- ok   L fading out alone, right, t 0.75 to 4.53: peak median 0.0000, expected 0.0000 +- 0.0100 (15 lines)
- ok   cross-fade: left + right 0.5 +- 0.05 on every line (31 lines, 0.5150 to 0.5375)
- ok   cross-fade, L fading out, left: falling 0.5000 to 0.0000, 29 line(s) between, in order (0.4625 0.4550 0.4400 0.4325 0.4175 0.3950 0.3650 0.3500 0.3275 0.3200 0.3050 0.2900 0.2825 0.2600 0.2450 0.2450 0.2225 0.2150 0.2000 0.1850 0.1775 0.1625 0.1550 0.1400 0.1250 0.1025 0.1025 0.0800 0.0650)
- ok   cross-fade, L fading in, right: rising 0.0000 to 0.5000, 31 line(s) between, in order (0.0375 0.0375 0.0600 0.0750 0.0750 0.0975 0.1050 0.1200 0.1725 0.1725 0.1875 0.2100 0.2175 0.2325 0.2400 0.2550 0.2775 0.2775 0.2925 0.3150 0.3225 0.3375 0.3525 0.3600 0.3750 0.3825 0.3975 0.4125 0.4350 0.4350 0.4575)
- ok   end of the cross-fade (left at most 0.01) at tResume1 + 7.51 s: expected 7.23 -0.75/+1.5 (a restart would give 10.00)
- ok   L fading in alone after the cross-fade, right, t 0.75 to 2.00: peak median 0.5000, expected 0.5000 +- 0.0250 (5 lines)
- ok   L fading in alone after the cross-fade, right, t 0.75 to 2.00: rms median 0.3536, expected 0.3536 +- 0.0206
- ok   L fading in alone after the cross-fade, left, t 0.75 to 2.00: peak median 0.0000, expected 0.0000 +- 0.0100 (5 lines)
- info: cross-fade paused at 2.77 s of 10; offset tL1 to the first level: 0.25 s

## S23 Output: pause during the cross-fade (L)

- ok   "Resume playback" enabled while paused
- ok   pause in the cross-fade: a silent line within 1 s after the pause log line (+ 0.53 s)
- ok   pause in the cross-fade: no line with sound after it for 2.68 s, until the next log line (0 found)
- ok   left went on where it stood: 0.3721 before the pause, 0.3650 on its first line after the resume, + 0.19 s (+- 0.04; a restart of the fades: 0.5000)
- ok   right went on where it stood: 0.1425 before the pause, 0.1425 on its first line after the resume, + 0.19 s (+- 0.04; a restart of the fades: 0.0000)
- ok   cross-fade after the resume: sound without a break from + 0.25 to + 6.73 s after the resume line (24 lines)
- info: paused 2.77 s into the cross-fade, for 3.21 s; pause press took 0.74 s; Playback paused: 4 action(s). / Playback resumed: 4 action(s).

## S24 Output: a main start ends a pause (L, M)

- ok   log: Started main action 'M main' 0.90 s after the press, during the pause (at most 10)
- ok   log: 'Paused action 'L fading in' stopped: a main start ended the pause.'
- ok   pause after the cross-fade: a silent line within 1 s after the pause log line (+ 0.42 s)
- ok   pause after the cross-fade: no line with sound after it for 1.49 s, until the next log line (0 found)
- ok   "Resume playback" not enabled after the main start
- ok   M main plays, left, t 0.75 to 1.75: peak median 0.5000, expected 0.5000 +- 0.0250 (4 lines)
- ok   M main plays, left, t 0.75 to 1.75: rms median 0.3535, expected 0.3536 +- 0.0206
- ok   L fading in stays stopped, right, t 0.75 to 4.14: every peak in 0.0000 to 0.0100 (13 lines, min 0.0000, max 0.0000)

## S25 Output: pause during a volume effect (M)

- ok   M fade before the pause, left: falling 0.5000 to 0.1250, 3 line(s) between, in order (0.4583 0.4521 0.4396)
- ok   pause in the volume effect: a silent line within 1 s after the pause log line (+ 0.52 s)
- ok   pause in the volume effect: no line with sound after it for 2.68 s, until the next log line (0 found)
- ok   left went on where it stood: 0.4200 before the pause, 0.4083 on its first line after the resume (+- 0.03; a restart of the effect: 0.5000)
- ok   M main after the resume: sound without a break from + 0.25 to + 8.51 s after the resume line (31 lines)
- ok   M fade after the resume, left: falling 0.5000 to 0.1250, 25 line(s) between, in order (0.4021 0.3896 0.3896 0.3708 0.3646 0.3458 0.3458 0.3271 0.3208 0.3083 0.2958 0.2896 0.2771 0.2646 0.2583 0.2458 0.2271 0.2271 0.2083 0.2021 0.1896 0.1771 0.1708 0.1583 0.1458)
- ok   M fade at 0.125 at tResume3 + 7.25 s: expected 6.76 -0.75/+1.5 (a restart would give 11.00)
- ok   M main at 0.25 after the fall, left, t 7.51 to 8.51: peak median 0.1250, expected 0.1250 +- 0.0138 (4 lines)
- ok   M main at 0.25 after the fall, left, t 7.51 to 8.51: rms median 0.0884, expected 0.0884 +- 0.0127
- ok   M main hard left, right, t 0.75 to 15.95: every peak in 0.0000 to 0.0100 (47 lines, min 0.0000, max 0.0000)
- info: paused 4.24 s after the start of 'M main' (the fall: 2 to 11 s), for 3.20 s; Playback paused: 2 action(s). / Playback resumed: 2 action(s).

## S26 Output: four outputs, output volume and delay (P)

- ok   log: Loaded playlist '...Output levels 3.tpl', 12 items. at 12:34:07.441
- ok   first level line after the load (after the first press) lists 1 'Front left'; 2 'Front right'; 3 'Back left'; 4 'Back right'
- ok   log: Started main action 'P balance 0' 0.49 s after the press (at most 10)
- ok   P balance 0 (balance 0), front left, t 0.75 to 2.00: peak median 0.5000, expected 0.5000 +- 0.0250 (5 lines)
- ok   P balance 0 (balance 0), front left, t 0.75 to 2.00: rms median 0.3533, expected 0.3536 +- 0.0206
- ok   P balance 0 (balance 0), front right, t 0.75 to 2.00: peak median 0.5000, expected 0.5000 +- 0.0250 (5 lines)
- ok   P balance 0 (balance 0), front right, t 0.75 to 2.00: rms median 0.3533, expected 0.3536 +- 0.0206
- ok   P balance 0 (balance 0), back left, t 0.75 to 2.00: peak median 0.2500, expected 0.2500 +- 0.0175 (5 lines)
- ok   P balance 0 (balance 0), back left, t 0.75 to 2.00: rms median 0.1767, expected 0.1768 +- 0.0153
- ok   P balance 0 (balance 0), back right, t 1.25 to 2.50: peak median 0.5000, expected 0.5000 +- 0.0250 (5 lines)
- ok   P balance 0 (balance 0), back right, t 1.25 to 2.50: rms median 0.3534, expected 0.3536 +- 0.0206
- ok   log: Started parallel action 'P balance -1' 4.50 s after 'P balance 0' (3.0 plus the sound's delay: 2.75 to 5.00, the first start after the load)
- ok   P balance -1 (balance -1), front left, t 0.75 to 2.00: peak median 0.5000, expected 0.5000 +- 0.0250 (5 lines)
- ok   P balance -1 (balance -1), front left, t 0.75 to 2.00: rms median 0.3534, expected 0.3536 +- 0.0206
- ok   P balance -1 (balance -1), front right, t 0.75 to 2.00: peak median 0.0000, expected 0.0000 +- 0.0100 (5 lines)
- ok   P balance -1 (balance -1), back left, t 0.75 to 2.00: peak median 0.2500, expected 0.2500 +- 0.0175 (5 lines)
- ok   P balance -1 (balance -1), back left, t 0.75 to 2.00: rms median 0.1767, expected 0.1768 +- 0.0153
- ok   P balance -1 (balance -1), back right, t 1.25 to 2.50: peak median 0.0000, expected 0.0000 +- 0.0100 (5 lines)
- ok   P1 back left 0.2500 is 0.50 of the front left 0.5000 (output volume 0.5: 0.5 +- 0.03)
- ok   P2 back left 0.2500 is 0.50 of the front left 0.5000 (output volume 0.5: 0.5 +- 0.03)
- ok   back right starts 0.25 s after the front right (delay 0.5 s, lines 0.25 s apart: 0.25 to 0.8)
- ok   back right ends 0.52 s after the front right (0.25 to 0.8)
- info: offset tP1 to the first level: 0.94 s
- info: phase (ReversedPhase) is not judged: the meter takes |sample| and squares, the same for either phase

## S27 Output: a stereo file on four outputs, a link taking both channels (P)

- ok   log: Started parallel action 'P stereo balance 0' 3.06 s after 'P balance -1' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   P stereo balance 0 (stereo, balance 0), front left, t 0.75 to 2.00: peak median 0.5000, expected 0.5000 +- 0.0250 (5 lines)
- ok   P stereo balance 0 (stereo, balance 0), front left, t 0.75 to 2.00: rms median 0.3535, expected 0.3536 +- 0.0206
- ok   P stereo balance 0 (stereo, balance 0), front right, t 0.75 to 2.00: peak median 0.2500, expected 0.2500 +- 0.0175 (5 lines)
- ok   P stereo balance 0 (stereo, balance 0), front right, t 0.75 to 2.00: rms median 0.1768, expected 0.1768 +- 0.0153
- ok   P stereo balance 0 (stereo, balance 0), back left, t 0.75 to 2.00: peak median 0.2500, expected 0.2500 +- 0.0175 (5 lines)
- ok   P stereo balance 0 (stereo, balance 0), back left, t 0.75 to 2.00: rms median 0.1767, expected 0.1768 +- 0.0153
- ok   P stereo balance 0 (stereo, balance 0), back right, t 1.25 to 2.50: peak median 0.5303, expected 0.5303 +- 0.0259 (4 lines)
- ok   P stereo balance 0 (stereo, balance 0), back right, t 1.25 to 2.50: rms median 0.2795, expected 0.2795 +- 0.0184
- ok   log: Started parallel action 'P stereo 3D back' 3.10 s after 'P stereo balance 0' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   P stereo 3D back (stereo, 3D (0, -1, 0)), front left, t 0.75 to 2.00: peak median 0.0000, expected 0.0000 +- 0.0100 (4 lines)
- ok   P stereo 3D back (stereo, 3D (0, -1, 0)), front right, t 0.75 to 2.00: peak median 0.0000, expected 0.0000 +- 0.0100 (4 lines)
- ok   P stereo 3D back (stereo, 3D (0, -1, 0)), back left, t 0.75 to 2.00: peak median 0.1768, expected 0.1768 +- 0.0153 (4 lines)
- ok   P stereo 3D back (stereo, 3D (0, -1, 0)), back left, t 0.75 to 2.00: rms median 0.1251, expected 0.1250 +- 0.0138
- ok   P stereo 3D back (stereo, 3D (0, -1, 0)), back right, t 1.25 to 2.50: peak median 0.3750, expected 0.3750 +- 0.0213 (4 lines)
- ok   P stereo 3D back (stereo, 3D (0, -1, 0)), back right, t 1.25 to 2.50: rms median 0.1977, expected 0.1976 +- 0.0159

## S28 Output: 3D with four outputs, in Y and Z (P)

- ok   log: Started parallel action 'P 3D centre' 3.06 s after 'P stereo 3D back' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   P 3D centre (3D (0, 0, 0)), front left, t 0.75 to 2.00: peak median 0.3535, expected 0.3536 +- 0.0206 (5 lines)
- ok   P 3D centre (3D (0, 0, 0)), front left, t 0.75 to 2.00: rms median 0.2500, expected 0.2500 +- 0.0175
- ok   P 3D centre (3D (0, 0, 0)), front right, t 0.75 to 2.00: peak median 0.0000, expected 0.0000 +- 0.0100 (5 lines)
- ok   P 3D centre (3D (0, 0, 0)), back left, t 0.75 to 2.00: peak median 0.0000, expected 0.0000 +- 0.0100 (5 lines)
- ok   P 3D centre (3D (0, 0, 0)), back right, t 1.25 to 2.50: peak median 0.3535, expected 0.3536 +- 0.0206 (5 lines)
- ok   P 3D centre (3D (0, 0, 0)), back right, t 1.25 to 2.50: rms median 0.2500, expected 0.2500 +- 0.0175
- ok   log: Started parallel action 'P 3D front' 3.07 s after 'P 3D centre' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   P 3D front (3D (0, 1, 0)), front left, t 0.75 to 2.00: peak median 0.3535, expected 0.3536 +- 0.0206 (5 lines)
- ok   P 3D front (3D (0, 1, 0)), front left, t 0.75 to 2.00: rms median 0.2501, expected 0.2500 +- 0.0175
- ok   P 3D front (3D (0, 1, 0)), front right, t 0.75 to 2.00: peak median 0.3535, expected 0.3536 +- 0.0206 (5 lines)
- ok   P 3D front (3D (0, 1, 0)), front right, t 0.75 to 2.00: rms median 0.2501, expected 0.2500 +- 0.0175
- ok   P 3D front (3D (0, 1, 0)), back left, t 0.75 to 2.00: peak median 0.0000, expected 0.0000 +- 0.0100 (5 lines)
- ok   P 3D front (3D (0, 1, 0)), back right, t 1.25 to 2.50: peak median 0.0000, expected 0.0000 +- 0.0100 (5 lines)
- ok   log: Started parallel action 'P 3D left wall' 3.06 s after 'P 3D front' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   P 3D left wall (3D (-1, 0, 0)), front left, t 0.75 to 2.00: peak median 0.3535, expected 0.3536 +- 0.0206 (4 lines)
- ok   P 3D left wall (3D (-1, 0, 0)), front left, t 0.75 to 2.00: rms median 0.2500, expected 0.2500 +- 0.0175
- ok   P 3D left wall (3D (-1, 0, 0)), front right, t 0.75 to 2.00: peak median 0.0000, expected 0.0000 +- 0.0100 (4 lines)
- ok   P 3D left wall (3D (-1, 0, 0)), back left, t 0.75 to 2.00: peak median 0.1768, expected 0.1768 +- 0.0153 (4 lines)
- ok   P 3D left wall (3D (-1, 0, 0)), back left, t 0.75 to 2.00: rms median 0.1250, expected 0.1250 +- 0.0138
- ok   P 3D left wall (3D (-1, 0, 0)), back right, t 1.25 to 2.50: peak median 0.0000, expected 0.0000 +- 0.0100 (5 lines)
- ok   log: Started parallel action 'P 3D above front left' 3.07 s after 'P 3D left wall' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   P 3D above front left (3D (-1, 1, 1)), front left, t 0.75 to 2.00: peak median 0.4714, expected 0.4714 +- 0.0241 (5 lines)
- ok   P 3D above front left (3D (-1, 1, 1)), front left, t 0.75 to 2.00: rms median 0.3332, expected 0.3333 +- 0.0200
- ok   P 3D above front left (3D (-1, 1, 1)), front right, t 0.75 to 2.00: peak median 0.0000, expected 0.0000 +- 0.0100 (5 lines)
- ok   P 3D above front left (3D (-1, 1, 1)), back left, t 0.75 to 2.00: peak median 0.0000, expected 0.0000 +- 0.0100 (5 lines)
- ok   P 3D above front left (3D (-1, 1, 1)), back right, t 1.25 to 2.50: peak median 0.0000, expected 0.0000 +- 0.0100 (4 lines)
- info: current rule: the centre (0, 0, 0) plays on the diagonal front left - back right only (room divided into triangles; see the backlog)

## S29 Output: sources outside the room, current rule (P)

- ok   log: Started parallel action 'P 3D outside front' 3.06 s after 'P 3D above front left' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   P 3D outside front (3D (0, 2, 0), current rule), front left, t 0.75 to 2.00: peak median 0.1768, expected 0.1768 +- 0.0153 (5 lines)
- ok   P 3D outside front (3D (0, 2, 0), current rule), front left, t 0.75 to 2.00: rms median 0.1251, expected 0.1250 +- 0.0138
- ok   P 3D outside front (3D (0, 2, 0), current rule), front right, t 0.75 to 2.00: peak median 0.1768, expected 0.1768 +- 0.0153 (5 lines)
- ok   P 3D outside front (3D (0, 2, 0), current rule), front right, t 0.75 to 2.00: rms median 0.1251, expected 0.1250 +- 0.0138
- ok   P 3D outside front (3D (0, 2, 0), current rule), back left, t 0.75 to 2.00: peak median 0.0000, expected 0.0000 +- 0.0100 (5 lines)
- ok   P 3D outside front (3D (0, 2, 0), current rule), back right, t 1.25 to 2.50: peak median 0.0000, expected 0.0000 +- 0.0100 (5 lines)
- ok   log: Started parallel action 'P 3D outside left' 3.02 s after 'P 3D outside front' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   P 3D outside left (3D (-2, 0, 0), current rule), front left, t 0.75 to 2.00: peak median 0.1768, expected 0.1768 +- 0.0153 (5 lines)
- ok   P 3D outside left (3D (-2, 0, 0), current rule), front left, t 0.75 to 2.00: rms median 0.1249, expected 0.1250 +- 0.0138
- ok   P 3D outside left (3D (-2, 0, 0), current rule), front right, t 0.75 to 2.00: peak median 0.0000, expected 0.0000 +- 0.0100 (5 lines)
- ok   P 3D outside left (3D (-2, 0, 0), current rule), back left, t 0.75 to 2.00: peak median 0.0884, expected 0.0884 +- 0.0127 (5 lines)
- ok   P 3D outside left (3D (-2, 0, 0), current rule), back left, t 0.75 to 2.00: rms median 0.0625, expected 0.0625 +- 0.0119
- ok   P 3D outside left (3D (-2, 0, 0), current rule), back right, t 1.25 to 2.50: peak median 0.0000, expected 0.0000 +- 0.0100 (4 lines)
- ok   end of the chain ('P 3D outside left', 2.5 s): the last line before the next start is silent at t 3.30 s (expected silent at 2.25 to 4.00)
- ok   front left (0, 2, 0) against (0, 1, 0): 0.1768 / 0.3535 = 0.50 (current rule 0.5 +- 0.05)
- ok   front left (-2, 0, 0) against (-1, 0, 0): 0.1768 / 0.3535 = 0.50 (current rule 0.5 +- 0.05)

## S30 Output: one output, mono and stereo (Q)

- ok   log: Loaded playlist '...Output levels 4.tpl', 6 items. at 12:35:00.785
- ok   first level line after the load (after the first press) lists 1 'Mono'
- ok   log: Started main action 'Q mono' 3.90 s after the press (at most 10)
- ok   Q mono (mono, balance 0), mono, t 0.75 to 2.00: peak median 0.7071, expected 0.7071 +- 0.0312 (5 lines)
- ok   Q mono (mono, balance 0), mono, t 0.75 to 2.00: rms median 0.4998, expected 0.5000 +- 0.0250
- ok   log: Started parallel action 'Q stereo' 3.85 s after 'Q mono' (3.0 plus the sound's delay: 2.75 to 5.00, the first start after the load)
- ok   Q stereo (stereo, balance 0), mono, t 0.75 to 2.00: peak median 0.7500, expected 0.7500 +- 0.0325 (4 lines)
- ok   Q stereo (stereo, balance 0), mono, t 0.75 to 2.00: rms median 0.3952, expected 0.3953 +- 0.0219
- ok   log: Started parallel action 'Q stereo balance -1' 3.05 s after 'Q stereo' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   Q stereo balance -1 (stereo, balance -1), mono, t 0.75 to 2.00: peak median 0.3750, expected 0.3750 +- 0.0213 (5 lines)
- ok   Q stereo balance -1 (stereo, balance -1), mono, t 0.75 to 2.00: rms median 0.1975, expected 0.1976 +- 0.0159
- ok   log: Started parallel action 'Q stereo 3D outside front' 3.05 s after 'Q stereo balance -1' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   Q stereo 3D outside front (stereo, 3D (0, 2, 0)), mono, t 0.75 to 2.00: peak median 0.1875, expected 0.1875 +- 0.0156 (5 lines)
- ok   Q stereo 3D outside front (stereo, 3D (0, 2, 0)), mono, t 0.75 to 2.00: rms median 0.0988, expected 0.0988 +- 0.0130
- ok   end of the chain ('Q stereo 3D outside front', 2.5 s): the last line before the next start is silent at t 3.03 s (expected silent at 2.25 to 4.00)
- ok   balance -1 on one output: 0.3750 / 0.7500 at balance 0 = 0.50 (by design 0.5 +- 0.05, -6 dB)
- info: offset tQ1 to the first level: 0.89 s

