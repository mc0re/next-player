# UI smoke tests, 2026-12-27 02:54

Build: NextPlayer.exe of 2026-12-27 01:45:14 (one entry per build the player started from), tree C:\Dev\next-player, branch feature/window-frame, HEAD 909331b Knowledge: live check of the skin streamlining (plus its working tree; the example playlist as in HEAD of C:\Dev\next-player).
Run from the copy C:\Temp\next-player\run\Debug; playlist C:\Temp\next-player\output-smoke\round4\final2\Examples\Playlists\All features example.tpl; S9 to S16: C:\Temp\next-player\output-smoke\round4\final2\output\Output levels.tpl with -Levels, level lines in C:\Temp\next-player\output-smoke\round4\final2\levels.txt; S17 to S20: C:\Temp\next-player\output-smoke\round4\final2\output\Output levels 2.tpl with -Levels, level lines in C:\Temp\next-player\output-smoke\round4\final2\levels2.txt.
Windows 10.0.26300.0, PowerShell 7.6.11.

| Scenario | Result | Time |
|---|---|---|
| S9 Output: silence before the start | PASS | 7.4 s |
| S10 Output: main playback (A main) | PASS | 4.7 s |
| S11 Output: parallel playback (A parallel, button 1) | PASS | 14 s |
| S12 Output: volume effect on the main (B) | PASS | 13 s |
| S13 Output: panning effect on the main (C) | PASS | 12.9 s |
| S14 Output: volume effect on the parallel (D) | PASS | 17.8 s |
| S15 Output: panning effect on the parallel (E) | PASS | 12.6 s |
| S16 Output: silence after "Reset the list" | PASS | 8.3 s |
| S17 Output: a stereo file at four balances (F) | PASS | 21.4 s |
| S18 Output: item volume and balance of a mono file (G) | PASS | 20.9 s |
| S19 Output: 3D positions (H) | PASS | 11.8 s |
| S20 Output: pause and resume of a main with a parallel (I) | PASS | 21.8 s |

## S9 Output: silence before the start

- ok   log: 'Output levels are logged every 250 ms' at 02:54:04.747
- ok   first level line after the load (after the first press) lists 1 'Left'; 2 'Right'
- ok   every level line before the first press is silent (1 line(s))
- ok   no new line for 2 s after the first (0)
- ok   next action 'A main' (found 'A main')
- info: the first level line (02:54:09.155, 1 'Default device'; 2 'Default device') came before the playlist was loaded (02:54:09.747)

## S10 Output: main playback (A main)

- ok   log: Started main action 'A main' 2.66 s after the press (at most 10)
- ok   A main alone, left, t 0.75 to 4.00: peak median 0.2500, expected 0.2500 +- 0.0175 (12 lines)
- ok   A main alone, left, t 0.75 to 4.00: rms median 0.1768, expected 0.1768 +- 0.0153
- ok   A main alone, right, t 0.75 to 4.00: peak median 0.2500, expected 0.2500 +- 0.0175 (12 lines)
- ok   A main alone, right, t 0.75 to 4.00: rms median 0.1768, expected 0.1768 +- 0.0153
- info: offset tA to the first level: 0.33 s

## S11 Output: parallel playback (A parallel, button 1)

- ok   log: Started parallel action 'A parallel' 2.49 s after the press (at most 10), tA + 4.50 s
- ok   A parallel plays, left, t 0.75 to 1.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   A parallel plays, right, t 0.75 to 1.50: peak median 0.2500, expected 0.2500 +- 0.0175 (3 lines)
- ok   A parallel ended, left, t 2.75 to 10.00: peak median 0.2500, expected 0.2500 +- 0.0175 (27 lines)
- ok   A parallel ended, left, t 2.75 to 10.00: rms median 0.1767, expected 0.1768 +- 0.0153
- ok   A parallel ended, right, t 2.75 to 10.00: peak median 0.2500, expected 0.2500 +- 0.0175 (27 lines)
- ok   A parallel ended, right, t 2.75 to 10.00: rms median 0.1767, expected 0.1768 +- 0.0153
- ok   end of A: the last line before the next start is silent at t 15.30 s (expected silent at 14.75 to 16.50)
- ok   after A: next action 'B main' (found 'B main')
- info: offset tAp to the first line with the parallel (left above 0.3): 0.29 s

## S12 Output: volume effect on the main (B)

- ok   B volume 1, left, t 0.75 to 1.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   B volume 1, left, t 0.75 to 1.50: rms median 0.3536, expected 0.3536 +- 0.0206
- ok   B falling, left, t 2.00 to 4.50: falling ramp 0.5000 to 0.1250, 7 line(s) between, in order (0.3969 0.3969 0.3125 0.2562 0.2281 0.1719 0.1437)
- ok   B volume 0.25, left, t 4.75 to 5.50: peak median 0.1250, expected 0.1250 +- 0.0138 (3 lines)
- ok   B volume 0.25, left, t 4.75 to 5.50: rms median 0.0884, expected 0.0884 +- 0.0127
- ok   B rising, left, t 6.00 to 8.50: rising ramp 0.1250 to 0.5000, 8 line(s) between, in order (0.1531 0.1812 0.2375 0.2656 0.3219 0.3781 0.4062 0.4625)
- ok   B volume 1 again, left, t 8.75 to 9.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   B volume 1 again, left, t 8.75 to 9.50: rms median 0.3535, expected 0.3536 +- 0.0206
- ok   B volume 1, right, t 0.75 to 1.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   B volume 1, right, t 0.75 to 1.50: rms median 0.3536, expected 0.3536 +- 0.0206
- ok   B falling, right, t 2.00 to 4.50: falling ramp 0.5000 to 0.1250, 7 line(s) between, in order (0.3969 0.3969 0.3125 0.2562 0.2281 0.1719 0.1437)
- ok   B volume 0.25, right, t 4.75 to 5.50: peak median 0.1250, expected 0.1250 +- 0.0138 (3 lines)
- ok   B volume 0.25, right, t 4.75 to 5.50: rms median 0.0884, expected 0.0884 +- 0.0127
- ok   B rising, right, t 6.00 to 8.50: rising ramp 0.1250 to 0.5000, 8 line(s) between, in order (0.1531 0.1812 0.2375 0.2656 0.3219 0.3781 0.4062 0.4625)
- ok   B volume 1 again, right, t 8.75 to 9.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   B volume 1 again, right, t 8.75 to 9.50: rms median 0.3535, expected 0.3536 +- 0.0206
- ok   B: left and right equal on every line t 0.75 to 9.5, on the ramps within one effect step more (33 lines, 0 unequal, largest difference 0.0000)
- ok   end of B: the last line before the next start is silent at t 10.39 s (expected silent at 9.75 to 11.50)
- info: B line nearest t 3 s (volume 0.625: 0.3125): t 3.05 L 0.3969 R 0.3969
- info: B line nearest t 7 s (volume 0.625: 0.3125): t 6.96 L 0.2656 R 0.2656
- info: offset tB to the first level: 0.16 s

## S13 Output: panning effect on the main (C)

- ok   C hard left, left, t 0.75 to 1.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   C hard left, left, t 0.75 to 1.50: rms median 0.3533, expected 0.3536 +- 0.0206
- ok   C hard left, right, t 0.75 to 1.50: peak median 0.0000, expected 0.0000 +- 0.0100 (3 lines)
- ok   C to the centre, left, t 2.00 to 4.50: every peak in 0.4750 to 0.5560 (10 lines, min 0.5000, max 0.5297)
- ok   C to the centre, right, t 2.00 to 4.50: rising ramp 0.0000 to 0.5000, 7 line(s) between, in order (0.1326 0.1732 0.2430 0.2751 0.3364 0.3954 0.4243)
- ok   C centre, left, t 4.75 to 5.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   C centre, left, t 4.75 to 5.50: rms median 0.3536, expected 0.3536 +- 0.0206
- ok   C centre, right, t 4.75 to 5.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   C centre, right, t 4.75 to 5.50: rms median 0.3536, expected 0.3536 +- 0.0206
- ok   C to hard right, left, t 6.00 to 8.50: falling ramp 0.5000 to 0.0000, 7 line(s) between, in order (0.4433 0.3563 0.3563 0.2646 0.2320 0.1173 0.1173)
- ok   C to hard right, right, t 6.00 to 8.50: every peak in 0.4750 to 0.5560 (9 lines, min 0.5000, max 0.5300)
- ok   C hard right, left, t 8.75 to 9.50: peak median 0.0000, expected 0.0000 +- 0.0100 (3 lines)
- ok   C hard right, right, t 8.75 to 9.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   C hard right, right, t 8.75 to 9.50: rms median 0.3535, expected 0.3536 +- 0.0206
- ok   C start: right 0.0000 at most 2 % of left 0.5000
- ok   C middle: left 0.5000 and right 0.5000 equal within 5 %
- ok   C end: left 0.0000 at most 2 % of right 0.5000
- ok   end of C: the last line before the next start is silent at t 10.38 s (expected silent at 9.75 to 11.50)
- info: offset tC to the first level: 0.26 s

## S14 Output: volume effect on the parallel (D)

- ok   log: Trigger 'D parallel' activated at 02:55:00.700
- ok   tDp - tD = 1.98 s (expected 2.0 +- 0.5)
- ok   D main alone, left, t 0.75 to 1.48: peak median 0.0000, expected 0.0000 +- 0.0100 (3 lines)
- ok   D main alone, right, t 0.75 to 1.48: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   D main alone, right, t 0.75 to 1.48: rms median 0.3535, expected 0.3536 +- 0.0206
- ok   D parallel volume 1, left, t 0.75 to 1.50: peak median 0.5000, expected 0.5000 +- 0.0250 (2 lines)
- ok   D parallel falling, left, t 2.00 to 4.50: falling ramp 0.5000 to 0.1250, 6 line(s) between, in order (0.3969 0.3406 0.3406 0.2562 0.2000 0.1719)
- ok   D parallel volume 0.25, left, t 4.75 to 5.50: peak median 0.1250, expected 0.1250 +- 0.0138 (3 lines)
- ok   D parallel rising, left, t 6.00 to 8.50: rising ramp 0.1250 to 0.5000, 8 line(s) between, in order (0.1531 0.2094 0.2375 0.2937 0.3219 0.3781 0.4625 0.4625)
- ok   D parallel volume 1 again, left, t 8.75 to 9.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   D parallel ended, left, t 10.75 to 12.52: peak median 0.0000, expected 0.0000 +- 0.0100 (7 lines)
- ok   D parallel ended, right, t 10.75 to 12.52: peak median 0.5000, expected 0.5000 +- 0.0250 (7 lines)
- ok   D parallel ended, right, t 10.75 to 12.52: rms median 0.3535, expected 0.3536 +- 0.0206
- ok   D main untouched by the effect, right, t 0.75 to 14.50: every peak in 0.4750 to 0.5250 (53 lines, min 0.5000, max 0.5000)
- ok   end of D: the last line before the next start is silent at t 15.24 s (expected silent at 14.75 to 16.50)
- info: offset tD to the first level: 0.31 s; tDp to the parallel (left above 0.01): 0.18 s

## S15 Output: panning effect on the parallel (E)

- ok   tEp - tE = 0.89 s (expected 1.0 +- 0.5)
- ok   no line above 0.01 from tE to tEp (the carrier is silence; 0 found)
- ok   E hard left, left, t 0.75 to 1.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   E hard left, right, t 0.75 to 1.50: peak median 0.0000, expected 0.0000 +- 0.0100 (3 lines)
- ok   E to the centre, left, t 2.00 to 4.50: every peak in 0.4750 to 0.5560 (9 lines, min 0.5000, max 0.5303)
- ok   E to the centre, right, t 2.00 to 4.50: rising ramp 0.0000 to 0.5000, 7 line(s) between, in order (0.0810 0.1732 0.2093 0.2751 0.3661 0.3954 0.4243)
- ok   E centre, left, t 4.75 to 5.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   E centre, right, t 4.75 to 5.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   E to hard right, left, t 6.00 to 8.50: falling ramp 0.5000 to 0.0000, 7 line(s) between, in order (0.4147 0.3857 0.3264 0.2959 0.2320 0.1603 0.1173)
- ok   E to hard right, right, t 6.00 to 8.50: every peak in 0.4750 to 0.5560 (9 lines, min 0.5000, max 0.5302)
- ok   E hard right, left, t 8.75 to 9.50: peak median 0.0000, expected 0.0000 +- 0.0100 (3 lines)
- ok   E hard right, right, t 8.75 to 9.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- info: offset tEp to the first level: 0.14 s

## S16 Output: silence after "Reset the list"

- ok   reset pressed at tEp + 9.51 s (9.5 to 12)
- ok   a silent line within 1.5 s after the reset press returned (0.44 s; tR + 2.71 s)
- ok   no line after it until tEp + 16.5 s (0 found: the reset stopped the parallel)
- ok   Now panel 'No action' (found 'No action')
- ok   next action 'A main' (found 'A main')
- ok   no playing position on screen ()
- info: the reset press took 2.27 s (UI Automation)

## S17 Output: a stereo file at four balances (F)

- ok   log: Loaded playlist '...Output levels 2.tpl', 20 items. at 02:55:41.185
- ok   next action at the load 'F stereo centre' (found 'F stereo centre')
- ok   first level line after the load (after the first press) lists 1 'Left'; 2 'Right'
- ok   log: Started main action 'F stereo centre' 2.26 s after the press (at most 10)
- ok   F stereo centre (balance 0), left, t 0.75 to 2.00: peak median 0.5000, expected 0.5000 +- 0.0250 (5 lines)
- ok   F stereo centre (balance 0), left, t 0.75 to 2.00: rms median 0.3534, expected 0.3536 +- 0.0206
- ok   F stereo centre (balance 0), right, t 0.75 to 2.00: peak median 0.2500, expected 0.2500 +- 0.0175 (5 lines)
- ok   F stereo centre (balance 0), right, t 0.75 to 2.00: rms median 0.1768, expected 0.1768 +- 0.0153
- ok   log: Started parallel action 'F stereo half left' 3.84 s after 'F stereo centre' (3.0 plus the sound's delay: 2.75 to 4.0)
- ok   F stereo half left (balance -0.5), left, t 0.75 to 2.00: peak median 0.5303, expected 0.5303 +- 0.0259 (5 lines)
- ok   F stereo half left (balance -0.5), left, t 0.75 to 2.00: rms median 0.3750, expected 0.3750 +- 0.0213
- ok   F stereo half left (balance -0.5), right, t 0.75 to 2.00: peak median 0.1531, expected 0.1531 +- 0.0146 (5 lines)
- ok   F stereo half left (balance -0.5), right, t 0.75 to 2.00: rms median 0.1082, expected 0.1083 +- 0.0132
- ok   log: Started parallel action 'F stereo left' 3.06 s after 'F stereo half left' (3.0 plus the sound's delay: 2.75 to 4.0)
- ok   F stereo left (balance -1), left, t 0.75 to 2.00: peak median 0.5000, expected 0.5000 +- 0.0250 (4 lines)
- ok   F stereo left (balance -1), left, t 0.75 to 2.00: rms median 0.3536, expected 0.3536 +- 0.0206
- ok   F stereo left (balance -1), right, t 0.75 to 2.00: peak median 0.0000, expected 0.0000 +- 0.0100 (4 lines)
- ok   log: Started parallel action 'F stereo right' 3.08 s after 'F stereo left' (3.0 plus the sound's delay: 2.75 to 4.0)
- ok   F stereo right (balance 1), left, t 0.75 to 2.00: peak median 0.0000, expected 0.0000 +- 0.0100 (5 lines)
- ok   F stereo right (balance 1), right, t 0.75 to 2.00: peak median 0.2500, expected 0.2500 +- 0.0175 (5 lines)
- ok   F stereo right (balance 1), right, t 0.75 to 2.00: rms median 0.1768, expected 0.1768 +- 0.0153
- ok   end of F ('F stereo right', 2.5 s): the last line before the next start is silent at t 2.65 s (expected silent at 2.25 to 4.00)
- info: offset tF1 to the first level: 0.85 s
- info: left output at balance -1 0.5000, at balance 0 0.5000: the file's right channel is dropped, not moved to the left

## S18 Output: item volume and balance of a mono file (G)

- ok   log: Started main action 'G volume 0.8' 2.33 s after the press (at most 10)
- ok   G volume 0.8 (volume 0.8, balance 0), left, t 0.75 to 2.00: peak median 0.4000, expected 0.4000 +- 0.0220 (5 lines)
- ok   G volume 0.8 (volume 0.8, balance 0), left, t 0.75 to 2.00: rms median 0.2827, expected 0.2828 +- 0.0185
- ok   G volume 0.8 (volume 0.8, balance 0), right, t 0.75 to 2.00: peak median 0.4000, expected 0.4000 +- 0.0220 (5 lines)
- ok   G volume 0.8 (volume 0.8, balance 0), right, t 0.75 to 2.00: rms median 0.2827, expected 0.2828 +- 0.0185
- ok   log: Started parallel action 'G volume 0.2' 3.18 s after 'G volume 0.8' (3.0 plus the sound's delay: 2.75 to 4.0)
- ok   G volume 0.2 (volume 0.2, balance 0), left, t 0.75 to 2.00: peak median 0.1000, expected 0.1000 +- 0.0130 (4 lines)
- ok   G volume 0.2 (volume 0.2, balance 0), left, t 0.75 to 2.00: rms median 0.0707, expected 0.0707 +- 0.0121
- ok   G volume 0.2 (volume 0.2, balance 0), right, t 0.75 to 2.00: peak median 0.1000, expected 0.1000 +- 0.0130 (4 lines)
- ok   G volume 0.2 (volume 0.2, balance 0), right, t 0.75 to 2.00: rms median 0.0707, expected 0.0707 +- 0.0121
- ok   log: Started parallel action 'G half left' 3.06 s after 'G volume 0.2' (3.0 plus the sound's delay: 2.75 to 4.0)
- ok   G half left (balance -0.5), left, t 0.75 to 2.00: peak median 0.5303, expected 0.5303 +- 0.0259 (5 lines)
- ok   G half left (balance -0.5), left, t 0.75 to 2.00: rms median 0.3748, expected 0.3750 +- 0.0213
- ok   G half left (balance -0.5), right, t 0.75 to 2.00: peak median 0.3062, expected 0.3062 +- 0.0192 (5 lines)
- ok   G half left (balance -0.5), right, t 0.75 to 2.00: rms median 0.2164, expected 0.2165 +- 0.0165
- ok   log: Started parallel action 'G half right' 3.06 s after 'G half left' (3.0 plus the sound's delay: 2.75 to 4.0)
- ok   G half right (balance 0.5), left, t 0.75 to 2.00: peak median 0.3062, expected 0.3062 +- 0.0192 (5 lines)
- ok   G half right (balance 0.5), left, t 0.75 to 2.00: rms median 0.2165, expected 0.2165 +- 0.0165
- ok   G half right (balance 0.5), right, t 0.75 to 2.00: peak median 0.5303, expected 0.5303 +- 0.0259 (5 lines)
- ok   G half right (balance 0.5), right, t 0.75 to 2.00: rms median 0.3749, expected 0.3750 +- 0.0213
- ok   log: Started parallel action 'G left' 3.09 s after 'G half right' (3.0 plus the sound's delay: 2.75 to 4.0)
- ok   G left (balance -1), left, t 0.75 to 2.00: peak median 0.5000, expected 0.5000 +- 0.0250 (5 lines)
- ok   G left (balance -1), left, t 0.75 to 2.00: rms median 0.3536, expected 0.3536 +- 0.0206
- ok   G left (balance -1), right, t 0.75 to 2.00: peak median 0.0000, expected 0.0000 +- 0.0100 (5 lines)
- ok   log: Started parallel action 'G right' 3.09 s after 'G left' (3.0 plus the sound's delay: 2.75 to 4.0)
- ok   G right (balance 1), left, t 0.75 to 2.00: peak median 0.0000, expected 0.0000 +- 0.0100 (5 lines)
- ok   G right (balance 1), right, t 0.75 to 2.00: peak median 0.5000, expected 0.5000 +- 0.0250 (5 lines)
- ok   G right (balance 1), right, t 0.75 to 2.00: rms median 0.3536, expected 0.3536 +- 0.0206
- ok   end of G ('G right', 2.5 s): the last line before the next start is silent at t 2.73 s (expected silent at 2.25 to 4.00)
- info: offset tG1 to the first level: 0.24 s

## S19 Output: 3D positions (H)

- ok   log: Started main action 'H at left output' 2.33 s after the press (at most 10)
- ok   H at left output (3D (-1, 0, 0)), left, t 0.75 to 2.00: peak median 0.7071, expected 0.7071 +- 0.0312 (5 lines)
- ok   H at left output (3D (-1, 0, 0)), left, t 0.75 to 2.00: rms median 0.4999, expected 0.5000 +- 0.0250
- ok   H at left output (3D (-1, 0, 0)), right, t 0.75 to 2.00: peak median 0.0000, expected 0.0000 +- 0.0100 (5 lines)
- ok   log: Started parallel action 'H front right' 3.21 s after 'H at left output' (3.0 plus the sound's delay: 2.75 to 4.0)
- ok   H front right (3D (0.5, 1, 0)), left, t 0.75 to 2.00: peak median 0.0000, expected 0.0000 +- 0.0100 (5 lines)
- ok   H front right (3D (0.5, 1, 0)), right, t 0.75 to 2.00: peak median 0.5657, expected 0.5657 +- 0.0270 (5 lines)
- ok   H front right (3D (0.5, 1, 0)), right, t 0.75 to 2.00: rms median 0.3998, expected 0.4000 +- 0.0220
- ok   log: Started parallel action 'H centre' 3.06 s after 'H front right' (3.0 plus the sound's delay: 2.75 to 4.0)
- ok   H centre (3D (0, 0, 0)), left, t 0.75 to 2.00: peak median 0.3535, expected 0.3536 +- 0.0206 (5 lines)
- ok   H centre (3D (0, 0, 0)), left, t 0.75 to 2.00: rms median 0.2500, expected 0.2500 +- 0.0175
- ok   H centre (3D (0, 0, 0)), right, t 0.75 to 2.00: peak median 0.3535, expected 0.3536 +- 0.0206 (5 lines)
- ok   H centre (3D (0, 0, 0)), right, t 0.75 to 2.00: rms median 0.2500, expected 0.2500 +- 0.0175
- ok   end of H ('H centre', 2.5 s): the last line before the next start is silent at t 2.74 s (expected silent at 2.25 to 4.00)
- ok   centre left 0.3535 is -6.02 dB against 0.7071 at the left output (expected -6.02 dB, ratio 0.5 +- 0.05)
- ok   centre right 0.3535 is -6.02 dB against 0.7071 at the left output (expected -6.02 dB, ratio 0.5 +- 0.05)
- ok   front right 0.5657 is -1.94 dB against 0.7071 at the left output (expected -1.94 dB, ratio 0.8 +- 0.05: 1.118 m instead of 1 m)
- info: offset tH1 to the first level: 0.38 s

## S20 Output: pause and resume of a main with a parallel (I)

- ok   log: Started main action 'I main' 2.29 s after the press (at most 10)
- ok   tIp - tI = 0.91 s (expected 1.0 +- 0.5)
- ok   log: 'Playback paused: 2 action(s).' (found 'Playback paused: 2 action(s).')
- ok   "Resume playback" enabled while paused
- ok   I parallel before the pause, left, t 0.75 to 4.89: peak median 0.5000, expected 0.5000 +- 0.0250 (16 lines)
- ok   I main before the pause, right, t 0.75 to 4.89: peak median 0.5000, expected 0.5000 +- 0.0250 (16 lines)
- ok   a silent line within 1 s after the pause log line (tPause + 0.30 s)
- ok   no line with sound after it until the resume log line, 4.53 s later (0 found)
- ok   log: 'Playback resumed: 2 action(s).' (found 'Playback resumed: 2 action(s).')
- ok   I parallel after the resume, left, t 0.75 to 3.60: peak median 0.5000, expected 0.5000 +- 0.0250 (11 lines)
- ok   I main after the resume, before its step, right, t 0.75 to 3.60: peak median 0.5000, expected 0.5000 +- 0.0250 (11 lines)
- ok   I main after its step, right, t 4.85 to 7.60: peak median 0.2500, expected 0.2500 +- 0.0175 (11 lines)
- ok   I main's step (right peak below 0.375) at tResume + 4.33 s: expected 4.10 -0.75/+1.5 (it went on where it stopped; a restart would give 10.00)
- ok   I parallel's end (left peak at most 0.01) at tResume + 5.12 s: expected 5.01 -0.75/+1.5 (it went on where it stopped; a restart would give 10.00)
- ok   end of I main: the last line is silent at tResume + 8.49 s (expected silent at 8.10 -0.75/+1.5; a restart would end at 14.00)
- info: played before the pause (log times): I main 5.90 s, I parallel 4.99 s; paused 4.83 s; pause press took 2.39 s, resume press 2.32 s
- info: offset tResume to the first level: 0.15 s

