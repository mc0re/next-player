# UI smoke tests, 2026-12-30 17:11

Build: NextPlayer.exe of 2026-12-30 15:31:57 (one entry per build the player started from), tree C:\Dev\next-player, branch feature/output-mixer-stage3, HEAD 943d760 Output mixer stages 3-4: results, knowledge, device harnesses (plus its working tree; the example playlist as in HEAD of C:\Dev\next-player).
Run from the copy C:\Temp\next-player\run\Debug; playlist C:\Temp\next-player\output-mixer\round16\Examples\Playlists\All features example.tpl; S17 to S25: C:\Temp\next-player\output-mixer\round16\output\Output levels 2.tpl with -Levels, level lines in C:\Temp\next-player\output-mixer\round16\levels2.txt; S26 to S29: C:\Temp\next-player\output-mixer\round16\output\Output levels 3.tpl with -Levels, level lines in C:\Temp\next-player\output-mixer\round16\levels3.txt.
Windows 10.0.26300.0, PowerShell 7.6.11.

| Scenario | Result | Time |
|---|---|---|
| S7 Playback: next, pause, resume, next, reset (plays sound) | PASS | 69.8 s |
| S17 Output: a stereo file at four balances (F) | PASS | 32.2 s |
| S18 Output: item volume and balance of a mono file (G) | PASS | 21.5 s |
| S19 Output: 3D positions (H) | PASS | 12.4 s |
| S20 Output: pause and resume of a main with a parallel (I) | PASS | 23.1 s |
| S21 Output: fixed to channels, a stereo file in 3D (K) | PASS | 15.4 s |
| S22 Output: cross-fade started before the end (L) | PASS | 25.4 s |
| S23 Output: pause during the cross-fade (L) | PASS | 15.7 s |
| S24 Output: a main start ends a pause (L, M) | PASS | 10.3 s |
| S25 Output: pause during a volume effect (M) | PASS | 21.2 s |
| S26 Output: four outputs, output volume and delay (P) | FAIL | 23.7 s |
| S27 Output: a stereo file on four outputs, a link taking both channels (P) | PASS | 6 s |
| S28 Output: 3D with four outputs, in Y and Z (P) | PASS | 12.1 s |
| S29 Output: sources outside the room (P) | PASS | 6.9 s |

## S7 Playback: next, pause, resume, next, reset (plays sound)

- ok   log: "Started main action 'Flute music'"
- ok   Now panel: 'Flute music'
- ok   next action: 'Love letters' (found 'Love letters')
- ok   playing position advances (00:06,00:06 -> 00:08,00:08)
- ok   clock runs (10 s)
- ok   after pause: "Resume" enabled
- ok   after pause: clock stands (13 -> 13)
- ok   after pause: the paused position is shown and stands (00:13,00:13 -> 00:13,00:13)
- ok   after pause: Now panel still 'Flute music'
- ok   after resume: clock runs again (13 -> 16)
- ok   after next: Now panel 'Love letters'
- ok   log: "Started main action 'Love letters'"
- ok   disabled 'Big Ben chime' not started (clock at 22 s, its trigger at 5 s)
- ok   after reset: Now panel 'No action'
- ok   after reset: next action 'Flute music' (found 'Flute music')
- ok   after reset: clock 00:00:00 (0)
- ok   after reset: nothing plays

## S17 Output: a stereo file at four balances (F)

- ok   log: Loaded playlist '...Output levels 2.tpl', 20 items. at 17:12:25.403
- ok   next action at the load 'F stereo centre' (found 'F stereo centre')
- ok   first level line after the load (after the first press) lists 1 'Left'; 2 'Right'
- ok   log: Started main action 'F stereo centre' 3.55 s after the press (at most 10)
- ok   F stereo centre (balance 0), left, t 0.75 to 2.00: peak median 0.5000, expected 0.5000 +- 0.0250 (4 lines)
- ok   F stereo centre (balance 0), left, t 0.75 to 2.00: rms median 0.3535, expected 0.3536 +- 0.0206
- ok   F stereo centre (balance 0), right, t 0.75 to 2.00: peak median 0.2500, expected 0.2500 +- 0.0175 (4 lines)
- ok   F stereo centre (balance 0), right, t 0.75 to 2.00: rms median 0.1768, expected 0.1768 +- 0.0153
- ok   log: Started parallel action 'F stereo half left' 3.96 s after 'F stereo centre' (3.0 plus the sound's delay: 2.75 to 5.00, the first start after the load)
- ok   F stereo half left (balance -0.5), left, t 0.75 to 2.00: peak median 0.5303, expected 0.5303 +- 0.0259 (5 lines)
- ok   F stereo half left (balance -0.5), left, t 0.75 to 2.00: rms median 0.3750, expected 0.3750 +- 0.0213
- ok   F stereo half left (balance -0.5), right, t 0.75 to 2.00: peak median 0.1531, expected 0.1531 +- 0.0146 (5 lines)
- ok   F stereo half left (balance -0.5), right, t 0.75 to 2.00: rms median 0.1082, expected 0.1083 +- 0.0132
- ok   log: Started parallel action 'F stereo left' 3.05 s after 'F stereo half left' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   F stereo left (balance -1), left, t 0.75 to 2.00: peak median 0.5000, expected 0.5000 +- 0.0250 (5 lines)
- ok   F stereo left (balance -1), left, t 0.75 to 2.00: rms median 0.3536, expected 0.3536 +- 0.0206
- ok   F stereo left (balance -1), right, t 0.75 to 2.00: peak median 0.0000, expected 0.0000 +- 0.0100 (5 lines)
- ok   log: Started parallel action 'F stereo right' 3.06 s after 'F stereo left' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   F stereo right (balance 1), left, t 0.75 to 2.00: peak median 0.0000, expected 0.0000 +- 0.0100 (4 lines)
- ok   F stereo right (balance 1), right, t 0.75 to 2.00: peak median 0.2500, expected 0.2500 +- 0.0175 (4 lines)
- ok   F stereo right (balance 1), right, t 0.75 to 2.00: rms median 0.1768, expected 0.1768 +- 0.0153
- ok   end of the chain ('F stereo right', 2.5 s): the last line before the next start is silent at t 3.03 s (expected silent at 2.25 to 4.00)
- info: offset tF1 to the first level: 1.06 s
- info: left output at balance -1 0.5000, at balance 0 0.5000: the file's right channel is dropped, not moved to the left

## S18 Output: item volume and balance of a mono file (G)

- ok   log: Started main action 'G volume 0.8' 2.73 s after the press (at most 10)
- ok   G volume 0.8 (volume 0.8, balance 0), left, t 0.75 to 2.00: peak median 0.4000, expected 0.4000 +- 0.0220 (5 lines)
- ok   G volume 0.8 (volume 0.8, balance 0), left, t 0.75 to 2.00: rms median 0.2829, expected 0.2828 +- 0.0185
- ok   G volume 0.8 (volume 0.8, balance 0), right, t 0.75 to 2.00: peak median 0.4000, expected 0.4000 +- 0.0220 (5 lines)
- ok   G volume 0.8 (volume 0.8, balance 0), right, t 0.75 to 2.00: rms median 0.2829, expected 0.2828 +- 0.0185
- ok   log: Started parallel action 'G volume 0.2' 3.12 s after 'G volume 0.8' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   G volume 0.2 (volume 0.2, balance 0), left, t 0.75 to 2.00: peak median 0.1000, expected 0.1000 +- 0.0130 (5 lines)
- ok   G volume 0.2 (volume 0.2, balance 0), left, t 0.75 to 2.00: rms median 0.0707, expected 0.0707 +- 0.0121
- ok   G volume 0.2 (volume 0.2, balance 0), right, t 0.75 to 2.00: peak median 0.1000, expected 0.1000 +- 0.0130 (5 lines)
- ok   G volume 0.2 (volume 0.2, balance 0), right, t 0.75 to 2.00: rms median 0.0707, expected 0.0707 +- 0.0121
- ok   log: Started parallel action 'G half left' 3.08 s after 'G volume 0.2' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   G half left (balance -0.5), left, t 0.75 to 2.00: peak median 0.5303, expected 0.5303 +- 0.0259 (4 lines)
- ok   G half left (balance -0.5), left, t 0.75 to 2.00: rms median 0.3751, expected 0.3750 +- 0.0213
- ok   G half left (balance -0.5), right, t 0.75 to 2.00: peak median 0.3062, expected 0.3062 +- 0.0192 (4 lines)
- ok   G half left (balance -0.5), right, t 0.75 to 2.00: rms median 0.2165, expected 0.2165 +- 0.0165
- ok   log: Started parallel action 'G half right' 3.06 s after 'G half left' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   G half right (balance 0.5), left, t 0.75 to 2.00: peak median 0.3062, expected 0.3062 +- 0.0192 (5 lines)
- ok   G half right (balance 0.5), left, t 0.75 to 2.00: rms median 0.2165, expected 0.2165 +- 0.0165
- ok   G half right (balance 0.5), right, t 0.75 to 2.00: peak median 0.5303, expected 0.5303 +- 0.0259 (5 lines)
- ok   G half right (balance 0.5), right, t 0.75 to 2.00: rms median 0.3751, expected 0.3750 +- 0.0213
- ok   log: Started parallel action 'G left' 3.01 s after 'G half right' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   G left (balance -1), left, t 0.75 to 2.00: peak median 0.5000, expected 0.5000 +- 0.0250 (5 lines)
- ok   G left (balance -1), left, t 0.75 to 2.00: rms median 0.3536, expected 0.3536 +- 0.0206
- ok   G left (balance -1), right, t 0.75 to 2.00: peak median 0.0000, expected 0.0000 +- 0.0100 (5 lines)
- ok   log: Started parallel action 'G right' 3.06 s after 'G left' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   G right (balance 1), left, t 0.75 to 2.00: peak median 0.0000, expected 0.0000 +- 0.0100 (5 lines)
- ok   G right (balance 1), right, t 0.75 to 2.00: peak median 0.5000, expected 0.5000 +- 0.0250 (5 lines)
- ok   G right (balance 1), right, t 0.75 to 2.00: rms median 0.3536, expected 0.3536 +- 0.0206
- ok   end of the chain ('G right', 2.5 s): the last line before the next start is silent at t 3.01 s (expected silent at 2.25 to 4.00)
- info: offset tG1 to the first level: 0.15 s

## S19 Output: 3D positions (H)

- ok   log: Started main action 'H at left output' 2.71 s after the press (at most 10)
- ok   H at left output (3D (-1, 0, 0)), left, t 0.75 to 2.00: peak median 0.7071, expected 0.7071 +- 0.0312 (5 lines)
- ok   H at left output (3D (-1, 0, 0)), left, t 0.75 to 2.00: rms median 0.5000, expected 0.5000 +- 0.0250
- ok   H at left output (3D (-1, 0, 0)), right, t 0.75 to 2.00: peak median 0.0070, expected 0.0070 +- 0.0102 (5 lines)
- ok   H at left output (3D (-1, 0, 0)), right, t 0.75 to 2.00: rms median 0.0050, expected 0.0049 +- 0.0101
- ok   log: Started parallel action 'H front right' 3.05 s after 'H at left output' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   H front right (3D (0.5, 1, 0)), left, t 0.75 to 2.00: peak median 0.2581, expected 0.2581 +- 0.0177 (5 lines)
- ok   H front right (3D (0.5, 1, 0)), left, t 0.75 to 2.00: rms median 0.1825, expected 0.1825 +- 0.0155
- ok   H front right (3D (0.5, 1, 0)), right, t 0.75 to 2.00: peak median 0.6583, expected 0.6583 +- 0.0297 (5 lines)
- ok   H front right (3D (0.5, 1, 0)), right, t 0.75 to 2.00: rms median 0.4655, expected 0.4655 +- 0.0240
- ok   log: Started parallel action 'H centre' 3.09 s after 'H front right' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   H centre (3D (0, 0, 0)), left, t 0.75 to 2.00: peak median 0.5000, expected 0.5000 +- 0.0250 (5 lines)
- ok   H centre (3D (0, 0, 0)), left, t 0.75 to 2.00: rms median 0.3536, expected 0.3536 +- 0.0206
- ok   H centre (3D (0, 0, 0)), right, t 0.75 to 2.00: peak median 0.5000, expected 0.5000 +- 0.0250 (5 lines)
- ok   H centre (3D (0, 0, 0)), right, t 0.75 to 2.00: rms median 0.3536, expected 0.3536 +- 0.0206
- ok   end of the chain ('H centre', 2.5 s): the last line before the next start is silent at t 3.00 s (expected silent at 2.25 to 4.00)
- ok   centre left 0.5000 is -3.01 dB against 0.7071 at the left output (expected -3.01 dB, ratio 0.707 +- 0.05)
- ok   centre right 0.5000 is -3.01 dB against 0.7071 at the left output (expected -3.01 dB, ratio 0.707 +- 0.05)
- ok   front right 0.6583 is -0.62 dB against 0.7071 at the left output (expected -0.62 dB, ratio 0.931 +- 0.05)
- info: offset tH1 to the first level: 0.24 s

## S20 Output: pause and resume of a main with a parallel (I)

- ok   log: Started main action 'I main' 2.66 s after the press (at most 10)
- ok   tIp - tI = 1.09 s (expected 1.0 +- 0.5)
- ok   log: 'Playback paused: 2 action(s).' (found 'Playback paused: 2 action(s).')
- ok   "Resume playback" enabled while paused
- ok   I parallel before the pause, left, t 0.75 to 5.29: peak median 0.5000, expected 0.5000 +- 0.0250 (17 lines)
- ok   I main before the pause, right, t 0.75 to 5.29: peak median 0.5000, expected 0.5000 +- 0.0250 (17 lines)
- ok   a silent line within 1 s after the pause log line (tPause + 0.46 s)
- ok   no line with sound after it until the resume log line, 4.97 s later (0 found)
- ok   log: 'Playback resumed: 2 action(s).' (found 'Playback resumed: 2 action(s).')
- ok   I after the resume: sound without a break from + 0.25 to + 6.78 s after the resume line (26 lines)
- ok   I parallel after the resume, left, t 0.75 to 3.03: peak median 0.5000, expected 0.5000 +- 0.0250 (9 lines)
- ok   I main after the resume, before its step, right, t 0.75 to 3.03: peak median 0.5000, expected 0.5000 +- 0.0250 (9 lines)
- ok   I main after its step, right, t 4.28 to 7.03: peak median 0.2500, expected 0.2500 +- 0.0175 (11 lines)
- ok   I main's step (right peak below 0.375) at tResume + 3.86 s: expected 3.53 -0.75/+1.5 (it went on where it stopped; a restart would give 10.00)
- ok   I parallel's end (left peak at most 0.01) at tResume + 4.91 s: expected 4.61 -0.75/+1.5 (it went on where it stopped; a restart would give 10.00)
- ok   end of I main: the last line is silent at tResume + 8.04 s (expected silent at 7.53 -0.75/+1.5; a restart would end at 14.00)
- info: played before the pause (log times): I main 6.47 s, I parallel 5.39 s; paused 5.43 s; pause press took 2.96 s, resume press 2.91 s
- info: offset tResume to the first level: 0.26 s

## S21 Output: fixed to channels, a stereo file in 3D (K)

- ok   log: Started main action 'K fixed mono' 2.75 s after the press (at most 10)
- ok   K fixed mono (fixed to channels, stored balance -1, a panning effect), left, t 0.75 to 2.00: peak median 0.7071, expected 0.7071 +- 0.0312 (5 lines)
- ok   K fixed mono (fixed to channels, stored balance -1, a panning effect), left, t 0.75 to 2.00: rms median 0.5001, expected 0.5000 +- 0.0250
- ok   K fixed mono (fixed to channels, stored balance -1, a panning effect), right, t 0.75 to 2.00: peak median 0.7071, expected 0.7071 +- 0.0312 (5 lines)
- ok   K fixed mono (fixed to channels, stored balance -1, a panning effect), right, t 0.75 to 2.00: rms median 0.5001, expected 0.5000 +- 0.0250
- ok   log: Started parallel action 'K fixed stereo' 3.12 s after 'K fixed mono' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   K fixed stereo (stereo, fixed to channels, stored balance 1), left, t 0.75 to 2.00: peak median 0.7071, expected 0.7071 +- 0.0312 (5 lines)
- ok   K fixed stereo (stereo, fixed to channels, stored balance 1), left, t 0.75 to 2.00: rms median 0.5001, expected 0.5000 +- 0.0250
- ok   K fixed stereo (stereo, fixed to channels, stored balance 1), right, t 0.75 to 2.00: peak median 0.3535, expected 0.3536 +- 0.0206 (5 lines)
- ok   K fixed stereo (stereo, fixed to channels, stored balance 1), right, t 0.75 to 2.00: rms median 0.2500, expected 0.2500 +- 0.0175
- ok   log: Started parallel action 'K stereo 3D left front' 3.07 s after 'K fixed stereo' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   K stereo 3D left front (stereo, 3D (-0.5, 0.5, 0)), left, t 0.75 to 2.00: peak median 0.7243, expected 0.7244 +- 0.0317 (5 lines)
- ok   K stereo 3D left front (stereo, 3D (-0.5, 0.5, 0)), left, t 0.75 to 2.00: rms median 0.3866, expected 0.3866 +- 0.0216
- ok   K stereo 3D left front (stereo, 3D (-0.5, 0.5, 0)), right, t 0.75 to 2.00: peak median 0.1568, expected 0.1568 +- 0.0147 (5 lines)
- ok   K stereo 3D left front (stereo, 3D (-0.5, 0.5, 0)), right, t 0.75 to 2.00: rms median 0.0826, expected 0.0826 +- 0.0125
- ok   log: Started parallel action 'K stereo 3D front' 3.06 s after 'K stereo 3D left front' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   K stereo 3D front (stereo, 3D (0, 1, 0)), left, t 0.75 to 2.00: peak median 0.5568, expected 0.5569 +- 0.0267 (5 lines)
- ok   K stereo 3D front (stereo, 3D (0, 1, 0)), left, t 0.75 to 2.00: rms median 0.3150, expected 0.3150 +- 0.0195
- ok   K stereo 3D front (stereo, 3D (0, 1, 0)), right, t 0.75 to 2.00: peak median 0.4750, expected 0.4751 +- 0.0243 (5 lines)
- ok   K stereo 3D front (stereo, 3D (0, 1, 0)), right, t 0.75 to 2.00: rms median 0.2388, expected 0.2388 +- 0.0172
- ok   end of the chain ('K stereo 3D front', 2.5 s): the last line before the next start is silent at t 2.83 s (expected silent at 2.25 to 4.00)
- ok   K fixed mono under the panning effect, left, t 0.75 to 2.25: every peak in 0.6759 to 0.7383 (6 lines, min 0.7071, max 0.7071)
- ok   K fixed mono under the panning effect, right, t 0.75 to 2.25: every peak in 0.6759 to 0.7383 (6 lines, min 0.7071, max 0.7071)
- info: offset tK1 to the first level: 0.10 s

## S22 Output: cross-fade started before the end (L)

- ok   log: Started main action 'L fading out' 2.67 s after the press (at most 10)
- ok   log: Started main action 'L fading in' 5.09 s after 'L fading out' (15 - 10 s plus the sound's delay: 4.75 to 6.0)
- ok   L fading out alone, left, t 0.75 to 4.59: peak median 0.5000, expected 0.5000 +- 0.0250 (15 lines)
- ok   L fading out alone, left, t 0.75 to 4.59: rms median 0.3536, expected 0.3536 +- 0.0206
- ok   L fading out alone, right, t 0.75 to 4.59: peak median 0.0000, expected 0.0000 +- 0.0100 (15 lines)
- ok   cross-fade: left + right 0.5 +- 0.05 on every line (33 lines, 0.5101 to 0.5170)
- ok   cross-fade, L fading out, left: falling 0.5000 to 0.0000, 31 line(s) between, in order (0.4710 0.4579 0.4438 0.4307 0.4183 0.4058 0.3928 0.3808 0.3673 0.3521 0.3418 0.3293 0.3163 0.3027 0.2908 0.2501 0.2376 0.2245 0.2110 0.1985 0.1837 0.1718 0.1587 0.1463 0.1309 0.1191 0.1090 0.0919 0.0784 0.0664 0.0545)
- ok   cross-fade, L fading in, right: rising 0.0000 to 0.5000, 33 line(s) between, in order (0.0137 0.0290 0.0421 0.0562 0.0692 0.0816 0.0941 0.1071 0.1190 0.1326 0.1479 0.1581 0.1706 0.1837 0.1955 0.2091 0.2221 0.2623 0.2755 0.2890 0.3014 0.3162 0.3281 0.3412 0.3536 0.3689 0.3808 0.3910 0.4080 0.4199 0.4335 0.4454 0.4606)
- ok   end of the cross-fade (left at most 0.01) at tResume1 + 5.25 s: expected 5.08 -0.75/+1.5 (a restart would give 10.00)
- ok   L fading in alone after the cross-fade, right, t 0.75 to 2.00: peak median 0.5000, expected 0.5000 +- 0.0250 (4 lines)
- ok   L fading in alone after the cross-fade, right, t 0.75 to 2.00: rms median 0.3536, expected 0.3536 +- 0.0206
- ok   L fading in alone after the cross-fade, left, t 0.75 to 2.00: peak median 0.0000, expected 0.0000 +- 0.0100 (4 lines)
- info: cross-fade paused at 4.92 s of 10; offset tL1 to the first level: 0.16 s

## S23 Output: pause during the cross-fade (L)

- ok   "Resume playback" enabled while paused
- ok   pause in the cross-fade: a silent line within 1 s after the pause log line (+ 0.51 s)
- ok   pause in the cross-fade: no line with sound after it for 4.91 s, until the next log line (0 found)
- ok   left went on where it stood: 0.2653 before the pause, 0.2596 after the resume, + 0.02 s (+- 0.04; a restart: 0.5000)
- ok   right went on where it stood: 0.2363 before the pause, 0.2418 after the resume, + 0.02 s (+- 0.04; a restart: 0.0000)
- ok   cross-fade after the resume: sound without a break from + 0.25 to + 4.58 s after the resume line (17 lines)
- info: paused 4.92 s into the cross-fade, for 5.42 s; pause press took 2.91 s; Playback paused: 4 action(s). / Playback resumed: 4 action(s).

## S24 Output: a main start ends a pause (L, M)

- ok   log: Started main action 'M main' 2.88 s after the press, during the pause (at most 10)
- ok   log: 'Paused action 'L fading in' stopped: a main start ended the pause.'
- ok   pause after the cross-fade: a silent line within 1 s after the pause log line (+ 0.48 s)
- ok   pause after the cross-fade: no line with sound after it for 3.40 s, until the next log line (0 found)
- ok   "Resume playback" not enabled after the main start
- ok   M main plays, left, t 0.75 to 1.75: peak median 0.5000, expected 0.5000 +- 0.0250 (4 lines)
- ok   M main plays, left, t 0.75 to 1.75: rms median 0.3536, expected 0.3536 +- 0.0206
- ok   L fading in stays stopped, right, t 0.75 to 6.27: every peak in 0.0000 to 0.0100 (22 lines, min 0.0000, max 0.0000)

## S25 Output: pause during a volume effect (M)

- ok   M fade before the pause, left: falling 0.5000 to 0.1250, 13 line(s) between, in order (0.4741 0.4614 0.4529 0.4401 0.4302 0.4175 0.4075 0.3961 0.3863 0.3749 0.3640 0.3523 0.3414)
- ok   pause in the volume effect: a silent line within 1 s after the pause log line (+ 0.41 s)
- ok   pause in the volume effect: no line with sound after it for 4.87 s, until the next log line (0 found)
- ok   left went on where it stood: 0.3311 before the pause, 0.3251 after the resume, + 0.08 s (+- 0.03; a restart: 0.5000)
- ok   M main after the resume: sound without a break from + 0.25 to + 6.38 s after the resume line (24 lines)
- ok   M fade after the resume, left: falling 0.5000 to 0.1250, 16 line(s) between, in order (0.3169 0.3069 0.2956 0.2847 0.2730 0.2603 0.2517 0.2413 0.2291 0.2191 0.2092 0.1965 0.1851 0.1738 0.1654 0.1540)
- ok   M fade at 0.125 at tResume3 + 5.05 s: expected 4.63 -0.75/+1.5 (a restart would give 11.00)
- ok   M main at 0.25 after the fall, left, t 5.38 to 6.38: peak median 0.1250, expected 0.1250 +- 0.0138 (4 lines)
- ok   M main at 0.25 after the fall, left, t 5.38 to 6.38: rms median 0.0884, expected 0.0884 +- 0.0127
- ok   M main hard left, right, t 0.75 to 18.03: every peak in 0.0000 to 0.0100 (48 lines, min 0.0000, max 0.0000)
- info: paused 6.37 s after the start of 'M main' (the fall: 2 to 11 s), for 5.28 s; Playback paused: 2 action(s). / Playback resumed: 2 action(s).

## S26 Output: four outputs, output volume and delay (P)

- ok   log: Loaded playlist '...Output levels 3.tpl', 12 items. at 17:15:03.924
- ok   first level line after the load (after the first press) lists 1 'Front left'; 2 'Front right'; 3 'Back left'; 4 'Back right'
- ok   log: Started main action 'P balance 0' 2.74 s after the press (at most 10)
- ok   P balance 0 (balance 0), front left, t 0.75 to 2.00: peak median 0.5000, expected 0.5000 +- 0.0250 (2 lines)
- ok   P balance 0 (balance 0), front left, t 0.75 to 2.00: rms median 0.3459, expected 0.3536 +- 0.0206
- ok   P balance 0 (balance 0), front right, t 0.75 to 2.00: peak median 0.5000, expected 0.5000 +- 0.0250 (2 lines)
- ok   P balance 0 (balance 0), front right, t 0.75 to 2.00: rms median 0.3459, expected 0.3536 +- 0.0206
- ok   P balance 0 (balance 0), back left, t 0.75 to 2.00: peak median 0.2500, expected 0.2500 +- 0.0175 (2 lines)
- ok   P balance 0 (balance 0), back left, t 0.75 to 2.00: rms median 0.1730, expected 0.1768 +- 0.0153
- ok   P balance 0 (balance 0), back right, t 1.25 to 2.50: peak median 0.4947, expected 0.5000 +- 0.0250 (4 lines)
- FAIL P balance 0 (balance 0), back right, t 1.25 to 2.50: rms median 0.1970, expected 0.3536 +- 0.0206
- ok   log: Started parallel action 'P balance -1' 4.75 s after 'P balance 0' (3.0 plus the sound's delay: 2.75 to 5.00, the first start after the load)
- ok   P balance -1 (balance -1), front left, t 0.75 to 2.00: peak median 0.5000, expected 0.5000 +- 0.0250 (5 lines)
- ok   P balance -1 (balance -1), front left, t 0.75 to 2.00: rms median 0.3536, expected 0.3536 +- 0.0206
- ok   P balance -1 (balance -1), front right, t 0.75 to 2.00: peak median 0.0000, expected 0.0000 +- 0.0100 (5 lines)
- ok   P balance -1 (balance -1), back left, t 0.75 to 2.00: peak median 0.2500, expected 0.2500 +- 0.0175 (5 lines)
- ok   P balance -1 (balance -1), back left, t 0.75 to 2.00: rms median 0.1768, expected 0.1768 +- 0.0153
- ok   P balance -1 (balance -1), back right, t 1.25 to 2.50: peak median 0.0000, expected 0.0000 +- 0.0100 (5 lines)
- ok   P1 back left 0.2500 is 0.50 of the front left 0.5000 (output volume 0.5: 0.5 +- 0.03)
- ok   P2 back left 0.2500 is 0.50 of the front left 0.5000 (output volume 0.5: 0.5 +- 0.03)
- ok   back right starts 0.26 s after the front right (delay 0.5 s, lines 0.25 s apart: 0.25 to 0.8)
- ok   back right ends 0.52 s after the front right (0.25 to 0.8)
- info: offset tP1 to the first level: 1.53 s
- info: phase (ReversedPhase) is not judged: the meter takes |sample| and squares, the same for either phase

## S27 Output: a stereo file on four outputs, a link taking both channels (P)

- ok   log: Started parallel action 'P stereo balance 0' 3.02 s after 'P balance -1' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   P stereo balance 0 (stereo, balance 0), front left, t 0.75 to 2.00: peak median 0.5000, expected 0.5000 +- 0.0250 (5 lines)
- ok   P stereo balance 0 (stereo, balance 0), front left, t 0.75 to 2.00: rms median 0.3536, expected 0.3536 +- 0.0206
- ok   P stereo balance 0 (stereo, balance 0), front right, t 0.75 to 2.00: peak median 0.2500, expected 0.2500 +- 0.0175 (5 lines)
- ok   P stereo balance 0 (stereo, balance 0), front right, t 0.75 to 2.00: rms median 0.1768, expected 0.1768 +- 0.0153
- ok   P stereo balance 0 (stereo, balance 0), back left, t 0.75 to 2.00: peak median 0.2500, expected 0.2500 +- 0.0175 (5 lines)
- ok   P stereo balance 0 (stereo, balance 0), back left, t 0.75 to 2.00: rms median 0.1768, expected 0.1768 +- 0.0153
- ok   P stereo balance 0 (stereo, balance 0), back right, t 1.25 to 2.50: peak median 0.5303, expected 0.5303 +- 0.0259 (5 lines)
- ok   P stereo balance 0 (stereo, balance 0), back right, t 1.25 to 2.50: rms median 0.2795, expected 0.2795 +- 0.0184
- ok   log: Started parallel action 'P stereo 3D back' 3.01 s after 'P stereo balance 0' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   P stereo 3D back (stereo, 3D (0, -1, 0)), front left, t 0.75 to 2.00: peak median 0.0897, expected 0.0897 +- 0.0127 (5 lines)
- ok   P stereo 3D back (stereo, 3D (0, -1, 0)), front left, t 0.75 to 2.00: rms median 0.0486, expected 0.0486 +- 0.0115
- ok   P stereo 3D back (stereo, 3D (0, -1, 0)), front right, t 0.75 to 2.00: peak median 0.0841, expected 0.0841 +- 0.0125 (5 lines)
- ok   P stereo 3D back (stereo, 3D (0, -1, 0)), front right, t 0.75 to 2.00: rms median 0.0433, expected 0.0433 +- 0.0113
- ok   P stereo 3D back (stereo, 3D (0, -1, 0)), back left, t 0.75 to 2.00: peak median 0.2746, expected 0.2746 +- 0.0182 (5 lines)
- ok   P stereo 3D back (stereo, 3D (0, -1, 0)), back left, t 0.75 to 2.00: rms median 0.1655, expected 0.1655 +- 0.0150
- ok   P stereo 3D back (stereo, 3D (0, -1, 0)), back right, t 1.25 to 2.50: peak median 0.4093, expected 0.4093 +- 0.0223 (5 lines)
- ok   P stereo 3D back (stereo, 3D (0, -1, 0)), back right, t 1.25 to 2.50: rms median 0.2062, expected 0.2062 +- 0.0162

## S28 Output: 3D with four outputs, in Y and Z (P)

- ok   log: Started parallel action 'P 3D centre' 3.04 s after 'P stereo 3D back' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   P 3D centre (3D (0, 0, 0)), front left, t 0.75 to 2.00: peak median 0.3535, expected 0.3536 +- 0.0206 (4 lines)
- ok   P 3D centre (3D (0, 0, 0)), front left, t 0.75 to 2.00: rms median 0.2500, expected 0.2500 +- 0.0175
- ok   P 3D centre (3D (0, 0, 0)), front right, t 0.75 to 2.00: peak median 0.3535, expected 0.3536 +- 0.0206 (4 lines)
- ok   P 3D centre (3D (0, 0, 0)), front right, t 0.75 to 2.00: rms median 0.2500, expected 0.2500 +- 0.0175
- ok   P 3D centre (3D (0, 0, 0)), back left, t 0.75 to 2.00: peak median 0.1768, expected 0.1768 +- 0.0153 (4 lines)
- ok   P 3D centre (3D (0, 0, 0)), back left, t 0.75 to 2.00: rms median 0.1250, expected 0.1250 +- 0.0138
- ok   P 3D centre (3D (0, 0, 0)), back right, t 1.25 to 2.50: peak median 0.3535, expected 0.3536 +- 0.0206 (5 lines)
- ok   P 3D centre (3D (0, 0, 0)), back right, t 1.25 to 2.50: rms median 0.2500, expected 0.2500 +- 0.0175
- ok   log: Started parallel action 'P 3D front' 3.04 s after 'P 3D centre' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   P 3D front (3D (0, 1, 0)), front left, t 0.75 to 2.00: peak median 0.4891, expected 0.4891 +- 0.0247 (5 lines)
- ok   P 3D front (3D (0, 1, 0)), front left, t 0.75 to 2.00: rms median 0.3459, expected 0.3458 +- 0.0204
- ok   P 3D front (3D (0, 1, 0)), front right, t 0.75 to 2.00: peak median 0.4891, expected 0.4891 +- 0.0247 (5 lines)
- ok   P 3D front (3D (0, 1, 0)), front right, t 0.75 to 2.00: rms median 0.3459, expected 0.3458 +- 0.0204
- ok   P 3D front (3D (0, 1, 0)), back left, t 0.75 to 2.00: peak median 0.0520, expected 0.0520 +- 0.0116 (5 lines)
- ok   P 3D front (3D (0, 1, 0)), back left, t 0.75 to 2.00: rms median 0.0368, expected 0.0368 +- 0.0111
- ok   P 3D front (3D (0, 1, 0)), back right, t 1.25 to 2.50: peak median 0.1040, expected 0.1040 +- 0.0131 (5 lines)
- ok   P 3D front (3D (0, 1, 0)), back right, t 1.25 to 2.50: rms median 0.0735, expected 0.0735 +- 0.0122
- ok   log: Started parallel action 'P 3D left wall' 3.03 s after 'P 3D front' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   P 3D left wall (3D (-1, 0, 0)), front left, t 0.75 to 2.00: peak median 0.4891, expected 0.4891 +- 0.0247 (5 lines)
- ok   P 3D left wall (3D (-1, 0, 0)), front left, t 0.75 to 2.00: rms median 0.3459, expected 0.3458 +- 0.0204
- ok   P 3D left wall (3D (-1, 0, 0)), front right, t 0.75 to 2.00: peak median 0.1040, expected 0.1040 +- 0.0131 (5 lines)
- ok   P 3D left wall (3D (-1, 0, 0)), front right, t 0.75 to 2.00: rms median 0.0735, expected 0.0735 +- 0.0122
- ok   P 3D left wall (3D (-1, 0, 0)), back left, t 0.75 to 2.00: peak median 0.2445, expected 0.2445 +- 0.0173 (5 lines)
- ok   P 3D left wall (3D (-1, 0, 0)), back left, t 0.75 to 2.00: rms median 0.1729, expected 0.1729 +- 0.0152
- ok   P 3D left wall (3D (-1, 0, 0)), back right, t 1.25 to 2.50: peak median 0.1040, expected 0.1040 +- 0.0131 (5 lines)
- ok   P 3D left wall (3D (-1, 0, 0)), back right, t 1.25 to 2.50: rms median 0.0735, expected 0.0735 +- 0.0122
- ok   log: Started parallel action 'P 3D above front left' 3.02 s after 'P 3D left wall' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   P 3D above front left (3D (-1, 1, 1)), front left, t 0.75 to 2.00: peak median 0.6728, expected 0.6728 +- 0.0302 (5 lines)
- ok   P 3D above front left (3D (-1, 1, 1)), front left, t 0.75 to 2.00: rms median 0.4757, expected 0.4757 +- 0.0243
- ok   P 3D above front left (3D (-1, 1, 1)), front right, t 0.75 to 2.00: peak median 0.1430, expected 0.1430 +- 0.0143 (5 lines)
- ok   P 3D above front left (3D (-1, 1, 1)), front right, t 0.75 to 2.00: rms median 0.1012, expected 0.1011 +- 0.0130
- ok   P 3D above front left (3D (-1, 1, 1)), back left, t 0.75 to 2.00: peak median 0.0715, expected 0.0715 +- 0.0121 (5 lines)
- ok   P 3D above front left (3D (-1, 1, 1)), back left, t 0.75 to 2.00: rms median 0.0506, expected 0.0506 +- 0.0115
- ok   P 3D above front left (3D (-1, 1, 1)), back right, t 1.25 to 2.50: peak median 0.0800, expected 0.0800 +- 0.0124 (5 lines)
- ok   P 3D above front left (3D (-1, 1, 1)), back right, t 1.25 to 2.50: rms median 0.0566, expected 0.0566 +- 0.0117
- info: distance-based panning: the centre (0, 0, 0) plays on all four outputs at 0.5 each (the back left at its output volume 0.5)

## S29 Output: sources outside the room (P)

- ok   log: Started parallel action 'P 3D outside front' 3.03 s after 'P 3D above front left' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   P 3D outside front (3D (0, 2, 0)), front left, t 0.75 to 2.00: peak median 0.2516, expected 0.2516 +- 0.0175 (5 lines)
- ok   P 3D outside front (3D (0, 2, 0)), front left, t 0.75 to 2.00: rms median 0.1779, expected 0.1779 +- 0.0153
- ok   P 3D outside front (3D (0, 2, 0)), front right, t 0.75 to 2.00: peak median 0.2516, expected 0.2516 +- 0.0175 (5 lines)
- ok   P 3D outside front (3D (0, 2, 0)), front right, t 0.75 to 2.00: rms median 0.1779, expected 0.1779 +- 0.0153
- ok   P 3D outside front (3D (0, 2, 0)), back left, t 0.75 to 2.00: peak median 0.0267, expected 0.0267 +- 0.0108 (5 lines)
- ok   P 3D outside front (3D (0, 2, 0)), back left, t 0.75 to 2.00: rms median 0.0189, expected 0.0189 +- 0.0106
- ok   P 3D outside front (3D (0, 2, 0)), back right, t 1.25 to 2.50: peak median 0.0535, expected 0.0535 +- 0.0116 (5 lines)
- ok   P 3D outside front (3D (0, 2, 0)), back right, t 1.25 to 2.50: rms median 0.0378, expected 0.0378 +- 0.0111
- ok   log: Started parallel action 'P 3D outside left' 3.02 s after 'P 3D outside front' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   P 3D outside left (3D (-2, 0, 0)), front left, t 0.75 to 2.00: peak median 0.2516, expected 0.2516 +- 0.0175 (4 lines)
- ok   P 3D outside left (3D (-2, 0, 0)), front left, t 0.75 to 2.00: rms median 0.1779, expected 0.1779 +- 0.0153
- ok   P 3D outside left (3D (-2, 0, 0)), front right, t 0.75 to 2.00: peak median 0.0535, expected 0.0535 +- 0.0116 (4 lines)
- ok   P 3D outside left (3D (-2, 0, 0)), front right, t 0.75 to 2.00: rms median 0.0378, expected 0.0378 +- 0.0111
- ok   P 3D outside left (3D (-2, 0, 0)), back left, t 0.75 to 2.00: peak median 0.1258, expected 0.1258 +- 0.0138 (4 lines)
- ok   P 3D outside left (3D (-2, 0, 0)), back left, t 0.75 to 2.00: rms median 0.0889, expected 0.0890 +- 0.0127
- ok   P 3D outside left (3D (-2, 0, 0)), back right, t 1.25 to 2.50: peak median 0.0535, expected 0.0535 +- 0.0116 (4 lines)
- ok   P 3D outside left (3D (-2, 0, 0)), back right, t 1.25 to 2.50: rms median 0.0378, expected 0.0378 +- 0.0111
- ok   end of the chain ('P 3D outside left', 2.5 s): the last line before the next start is silent at t 3.34 s (expected silent at 2.25 to 4.00)
- ok   front left (0, 2, 0) against (0, 1, 0): 0.2516 / 0.4891 = 0.51 (0.514 +- 0.05)
- ok   front left (-2, 0, 0) against (-1, 0, 0): 0.2516 / 0.4891 = 0.51 (0.514 +- 0.05)

