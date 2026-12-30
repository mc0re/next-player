# UI smoke tests, 2026-12-30 02:33

Build: NextPlayer.exe of 2026-12-30 00:49:26 (one entry per build the player started from), tree C:\Dev\next-player, branch feature/output-mixer, HEAD 1f02bac Smoke: S1 accepts the 'linked to no output' warning, S11 expects the mix on the left output (plus its working tree; the example playlist as in HEAD of C:\Dev\next-player).
Run from the copy C:\Temp\next-player\run\Debug; playlist C:\Temp\next-player\output-mixer\round9\Examples\Playlists\All features example.tpl; S8: C:\Temp\next-player\output-mixer\round9\Examples\Playlists\Big Ben enabled.tpl; S9 to S16: C:\Temp\next-player\output-mixer\round9\output\Output levels.tpl with -Levels, level lines in C:\Temp\next-player\output-mixer\round9\levels.txt.
Windows 10.0.26300.0, PowerShell 7.6.11.

| Scenario | Result | Time |
|---|---|---|
| S7 Playback: next, pause, resume, next, reset (plays sound) | PASS | 54.8 s |
| S8 Triggered start: "Big Ben chime" at playlist clock 5 s (plays sound) | PASS | 29.1 s |
| S9 Output: silence before the start | PASS | 11.2 s |
| S10 Output: main playback (A main) | PASS | 3.1 s |
| S11 Output: parallel playback (A parallel, button 1) | PASS | 16.1 s |
| S12 Output: volume effect on the main (B) | PASS | 11.6 s |
| S13 Output: panning effect on the main (C) | PASS | 11.3 s |
| S14 Output: volume effect on the parallel (D) | PASS | 16.3 s |
| S15 Output: panning effect on the parallel (E) | PASS | 10.9 s |
| S16 Output: silence after "Reset the list" | PASS | 8.5 s |

## S7 Playback: next, pause, resume, next, reset (plays sound)

- ok   log: "Started main action 'Flute music'"
- ok   Now panel: 'Flute music'
- ok   next action: 'Love letters' (found 'Love letters')
- ok   playing position advances (00:07,00:07 -> 00:10,00:10)
- ok   clock runs (13 s)
- ok   after pause: "Resume" enabled
- ok   after pause: clock stands (14 -> 14)
- ok   after pause: the paused position is shown and stands (00:14,00:14 -> 00:14,00:14)
- ok   after pause: Now panel still 'Flute music'
- ok   after resume: clock runs again (14 -> 19)
- ok   after next: Now panel 'Love letters'
- ok   log: "Started main action 'Love letters'"
- ok   disabled 'Big Ben chime' not started (clock at 22 s, its trigger at 5 s)
- ok   after reset: Now panel 'No action'
- ok   after reset: next action 'Flute music' (found 'Flute music')
- ok   after reset: clock 00:00:00 (0)
- ok   after reset: nothing plays

## S8 Triggered start: "Big Ben chime" at playlist clock 5 s (plays sound)

- ok   log: "Playlist started in waiting mode."
- ok   log: trigger of "Big Ben chime" activated at 5000 ms
- ok   log: "Started parallel action 'Big Ben chime...'"
- ok   Big Ben plays (position 00:02)
- ok   after reset: nothing plays
- info: S8 plays C:\Temp\next-player\output-mixer\round9\Examples\Playlists\Big Ben enabled.tpl, the copy with line 29 changed ('Big Ben chime, 5 sec after start' enabled), 22 items.

## S9 Output: silence before the start

- ok   log: 'Output levels are logged every 250 ms' at 02:34:46.127
- ok   first level line after the load (after the first press) lists 1 'Left'; 2 'Right'
- ok   every level line before the first press is silent (1 line(s))
- ok   no new line for 2 s after the first (0)
- ok   next action 'A main' (found 'A main')
- info: the first level line (02:34:50.331, 1 'Default device'; 2 'Default device') came before the playlist was loaded (02:34:51.535)

## S10 Output: main playback (A main)

- ok   log: Started main action 'A main' 1.11 s after the press (at most 10)
- ok   A main alone, left, t 0.75 to 3.12: peak median 0.2500, expected 0.2500 +- 0.0175 (8 lines)
- ok   A main alone, left, t 0.75 to 3.12: rms median 0.1768, expected 0.1768 +- 0.0153
- ok   A main alone, right, t 0.75 to 3.12: peak median 0.2500, expected 0.2500 +- 0.0175 (8 lines)
- ok   A main alone, right, t 0.75 to 3.12: rms median 0.1768, expected 0.1768 +- 0.0153
- info: offset tA to the first level: 1.23 s

## S11 Output: parallel playback (A parallel, button 1)

- ok   log: Started parallel action 'A parallel' 1.61 s after the press (at most 10), tA + 3.62 s
- ok   A parallel plays, left, t 0.75 to 1.50: peak median 0.7391, expected 0.7170 +- 0.0315 (3 lines)
- ok   A parallel plays, left, t 0.75 to 1.50: rms median 0.3953, expected 0.3953 +- 0.0219
- ok   A parallel plays, right, t 0.75 to 1.50: peak median 0.2500, expected 0.2500 +- 0.0175 (3 lines)
- ok   A parallel plays, right, t 0.75 to 1.50: rms median 0.1768, expected 0.1768 +- 0.0153
- ok   A parallel ended, left, t 2.75 to 10.89: peak median 0.2500, expected 0.2500 +- 0.0175 (31 lines)
- ok   A parallel ended, left, t 2.75 to 10.89: rms median 0.1768, expected 0.1768 +- 0.0153
- ok   A parallel ended, right, t 2.75 to 10.89: peak median 0.2500, expected 0.2500 +- 0.0175 (31 lines)
- ok   A parallel ended, right, t 2.75 to 10.89: rms median 0.1768, expected 0.1768 +- 0.0153
- ok   end of A: the last line before the next start is silent at t 16.45 s (expected silent at 14.75 to 16.50)
- ok   after A: next action 'B main' (found 'B main')
- info: offset tAp to the first line with the parallel (left above 0.3): 0.26 s

## S12 Output: volume effect on the main (B)

- ok   B volume 1, left, t 0.75 to 1.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   B volume 1, left, t 0.75 to 1.50: rms median 0.3536, expected 0.3536 +- 0.0206
- ok   B falling, left, t 2.00 to 4.50: falling ramp 0.5000 to 0.1250, 7 line(s) between, in order (0.4539 0.4091 0.3581 0.3073 0.2561 0.2054 0.1541)
- ok   B volume 0.25, left, t 4.75 to 5.50: peak median 0.1250, expected 0.1250 +- 0.0138 (3 lines)
- ok   B volume 0.25, left, t 4.75 to 5.50: rms median 0.0884, expected 0.0884 +- 0.0127
- ok   B rising, left, t 6.00 to 8.50: rising ramp 0.1250 to 0.5000, 7 line(s) between, in order (0.1604 0.2071 0.2624 0.3071 0.3582 0.4027 0.4602)
- ok   B volume 1 again, left, t 8.75 to 9.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   B volume 1 again, left, t 8.75 to 9.50: rms median 0.3535, expected 0.3536 +- 0.0206
- ok   B volume 1, right, t 0.75 to 1.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   B volume 1, right, t 0.75 to 1.50: rms median 0.3536, expected 0.3536 +- 0.0206
- ok   B falling, right, t 2.00 to 4.50: falling ramp 0.5000 to 0.1250, 7 line(s) between, in order (0.4539 0.4026 0.3581 0.3073 0.2561 0.2054 0.1541)
- ok   B volume 0.25, right, t 4.75 to 5.50: peak median 0.1250, expected 0.1250 +- 0.0138 (3 lines)
- ok   B volume 0.25, right, t 4.75 to 5.50: rms median 0.0884, expected 0.0884 +- 0.0127
- ok   B rising, right, t 6.00 to 8.50: rising ramp 0.1250 to 0.5000, 7 line(s) between, in order (0.1604 0.2071 0.2624 0.3071 0.3582 0.4027 0.4602)
- ok   B volume 1 again, right, t 8.75 to 9.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   B volume 1 again, right, t 8.75 to 9.50: rms median 0.3535, expected 0.3536 +- 0.0206
- ok   B: left and right equal on every line t 0.75 to 9.5, on the ramps within one effect step more (33 lines, 0 unequal, largest difference 0.0065)
- ok   end of B: the last line before the next start is silent at t 10.33 s (expected silent at 9.75 to 11.50)
- info: B line nearest t 3 s (volume 0.625: 0.3125): t 3.00 L 0.4091 R 0.4026
- info: B line nearest t 7 s (volume 0.625: 0.3125): t 6.95 L 0.2624 R 0.2624
- info: offset tB to the first level: 0.14 s

## S13 Output: panning effect on the main (C)

- ok   C hard left, left, t 0.75 to 1.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   C hard left, left, t 0.75 to 1.50: rms median 0.3536, expected 0.3536 +- 0.0206
- ok   C hard left, right, t 0.75 to 1.50: peak median 0.0000, expected 0.0000 +- 0.0100 (3 lines)
- ok   C to the centre, left, t 2.00 to 4.50: every peak in 0.4750 to 0.5560 (9 lines, min 0.5000, max 0.5303)
- ok   C to the centre, right, t 2.00 to 4.50: rising ramp 0.0000 to 0.5000, 7 line(s) between, in order (0.1203 0.1910 0.2476 0.3045 0.3526 0.4056 0.4576)
- ok   C centre, left, t 4.75 to 5.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   C centre, left, t 4.75 to 5.50: rms median 0.3536, expected 0.3536 +- 0.0206
- ok   C centre, right, t 4.75 to 5.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   C centre, right, t 4.75 to 5.50: rms median 0.3536, expected 0.3536 +- 0.0206
- ok   C to hard right, left, t 6.00 to 8.50: falling ramp 0.5000 to 0.0000, 8 line(s) between, in order (0.4706 0.4296 0.3729 0.3255 0.2694 0.2176 0.1501 0.0238)
- ok   C to hard right, right, t 6.00 to 8.50: every peak in 0.4750 to 0.5560 (10 lines, min 0.5000, max 0.5303)
- ok   C hard right, left, t 8.75 to 9.50: peak median 0.0000, expected 0.0000 +- 0.0100 (3 lines)
- ok   C hard right, right, t 8.75 to 9.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   C hard right, right, t 8.75 to 9.50: rms median 0.3535, expected 0.3536 +- 0.0206
- ok   C start: right 0.0000 at most 2 % of left 0.5000
- ok   C middle: left 0.5000 and right 0.5000 equal within 5 %
- ok   C end: left 0.0000 at most 2 % of right 0.5000
- ok   end of C: the last line before the next start is silent at t 10.53 s (expected silent at 9.75 to 11.50)
- info: offset tC to the first level: 0.06 s

## S14 Output: volume effect on the parallel (D)

- ok   log: Trigger 'D parallel' activated at 02:35:41.355
- ok   tDp - tD = 2.02 s (expected 2.0 +- 0.5)
- ok   D main alone, left, t 0.75 to 1.52: peak median 0.0000, expected 0.0000 +- 0.0100 (3 lines)
- ok   D main alone, right, t 0.75 to 1.52: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   D main alone, right, t 0.75 to 1.52: rms median 0.3536, expected 0.3536 +- 0.0206
- ok   D parallel volume 1, left, t 0.75 to 1.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   D parallel falling, left, t 2.00 to 4.50: falling ramp 0.5000 to 0.1250, 7 line(s) between, in order (0.4603 0.4130 0.3644 0.3138 0.2688 0.2241 0.1670)
- ok   D parallel volume 0.25, left, t 4.75 to 5.50: peak median 0.1250, expected 0.1250 +- 0.0138 (3 lines)
- ok   D parallel rising, left, t 6.00 to 8.50: rising ramp 0.1250 to 0.5000, 7 line(s) between, in order (0.1414 0.1986 0.2391 0.2880 0.3388 0.3900 0.4346)
- ok   D parallel volume 1 again, left, t 8.75 to 9.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   D parallel ended, left, t 10.75 to 12.48: peak median 0.0000, expected 0.0000 +- 0.0100 (7 lines)
- ok   D parallel ended, right, t 10.75 to 12.48: peak median 0.5000, expected 0.5000 +- 0.0250 (7 lines)
- ok   D parallel ended, right, t 10.75 to 12.48: rms median 0.3535, expected 0.3536 +- 0.0206
- ok   D main untouched by the effect, right, t 0.75 to 14.50: every peak in 0.4750 to 0.5250 (53 lines, min 0.5000, max 0.5000)
- ok   end of D: the last line before the next start is silent at t 15.42 s (expected silent at 14.75 to 16.50)
- info: offset tD to the first level: 0.26 s; tDp to the parallel (left above 0.01): 0.08 s

## S15 Output: panning effect on the parallel (E)

- ok   tEp - tE = 1.09 s (expected 1.0 +- 0.5)
- ok   no line above 0.01 from tE to tEp (the carrier is silence; 0 found)
- ok   E hard left, left, t 0.75 to 1.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   E hard left, right, t 0.75 to 1.50: peak median 0.0000, expected 0.0000 +- 0.0100 (3 lines)
- ok   E to the centre, left, t 2.00 to 4.50: every peak in 0.4750 to 0.5560 (10 lines, min 0.5000, max 0.5303)
- ok   E to the centre, right, t 2.00 to 4.50: rising ramp 0.0000 to 0.5000, 7 line(s) between, in order (0.0697 0.1501 0.2250 0.2766 0.3300 0.3792 0.4317)
- ok   E centre, left, t 4.75 to 5.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   E centre, right, t 4.75 to 5.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   E to hard right, left, t 6.00 to 8.50: falling ramp 0.5000 to 0.0000, 7 line(s) between, in order (0.4513 0.4032 0.3460 0.2954 0.2401 0.1855 0.0968)
- ok   E to hard right, right, t 6.00 to 8.50: every peak in 0.4750 to 0.5560 (9 lines, min 0.5004, max 0.5303)
- ok   E hard right, left, t 8.75 to 9.50: peak median 0.0000, expected 0.0000 +- 0.0100 (3 lines)
- ok   E hard right, right, t 8.75 to 9.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- info: offset tEp to the first level: 0.25 s

## S16 Output: silence after "Reset the list"

- ok   reset pressed at tEp + 9.51 s (9.5 to 12)
- ok   a silent line within 1.5 s after the reset press returned (0.31 s; tR + 0.68 s)
- ok   no line after it until tEp + 16.5 s (0 found: the reset stopped the parallel)
- ok   Now panel 'No action' (found 'No action')
- ok   next action 'A main' (found 'A main')
- ok   no playing position on screen ()
- info: the reset press took 0.38 s (UI Automation)

