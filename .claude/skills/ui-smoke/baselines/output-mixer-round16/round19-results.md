# UI smoke tests, 2026-12-30 17:21

Build: NextPlayer.exe of 2026-12-30 15:31:57 (one entry per build the player started from), tree C:\Dev\next-player, branch feature/output-mixer-stage3, HEAD 943d760 Output mixer stages 3-4: results, knowledge, device harnesses (plus its working tree; the example playlist as in HEAD of C:\Dev\next-player).
Run from the copy C:\Temp\next-player\run\Debug; playlist C:\Temp\next-player\output-mixer\round19\Examples\Playlists\All features example.tpl; S17 to S25: C:\Temp\next-player\output-mixer\round19\output\Output levels 2.tpl with -Levels, level lines in C:\Temp\next-player\output-mixer\round19\levels2.txt.
Windows 10.0.26300.0, PowerShell 7.6.11.

| Scenario | Result | Time |
|---|---|---|
| S17 Output: a stereo file at four balances (F) | PASS | 47.3 s |
| S18 Output: item volume and balance of a mono file (G) | PASS | 21.9 s |
| S19 Output: 3D positions (H) | PASS | 12.1 s |
| S20 Output: pause and resume of a main with a parallel (I) | PASS | 23.1 s |
| S21 Output: fixed to channels, a stereo file in 3D (K) | PASS | 15.3 s |
| S22 Output: cross-fade started before the end (L) | FAIL | 27.2 s |
| S23 Output: pause during the cross-fade (L) | PASS | 16.8 s |
| S24 Output: a main start ends a pause (L, M) | PASS | 13.8 s |
| S25 Output: pause during a volume effect (M) | FAIL | 23.4 s |

## S17 Output: a stereo file at four balances (F)

- ok   log: Loaded playlist '...Output levels 2.tpl', 20 items. at 17:21:31.466
- ok   next action at the load 'F stereo centre' (found 'F stereo centre')
- ok   first level line after the load (after the first press) lists 1 'Left'; 2 'Right'
- ok   log: Started main action 'F stereo centre' 5.75 s after the press (at most 10)
- ok   F stereo centre (balance 0), left, t 0.98 to 2.23: peak median 0.5000, expected 0.5000 +- 0.0250 (4 lines)
- ok   F stereo centre (balance 0), left, t 0.98 to 2.23: rms median 0.3536, expected 0.3536 +- 0.0206
- ok   F stereo centre (balance 0), right, t 0.98 to 2.23: peak median 0.2500, expected 0.2500 +- 0.0175 (4 lines)
- ok   F stereo centre (balance 0), right, t 0.98 to 2.23: rms median 0.1768, expected 0.1768 +- 0.0153
- ok   log: Started parallel action 'F stereo half left' 3.79 s after 'F stereo centre' (3.0 plus the sound's delay: 2.75 to 5.00, the first start after the load)
- ok   F stereo half left (balance -0.5), left, t 0.75 to 2.00: peak median 0.5303, expected 0.5303 +- 0.0259 (5 lines)
- ok   F stereo half left (balance -0.5), left, t 0.75 to 2.00: rms median 0.3751, expected 0.3750 +- 0.0213
- ok   F stereo half left (balance -0.5), right, t 0.75 to 2.00: peak median 0.1531, expected 0.1531 +- 0.0146 (5 lines)
- ok   F stereo half left (balance -0.5), right, t 0.75 to 2.00: rms median 0.1082, expected 0.1083 +- 0.0132
- ok   log: Started parallel action 'F stereo left' 3.07 s after 'F stereo half left' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   F stereo left (balance -1), left, t 0.75 to 2.00: peak median 0.5000, expected 0.5000 +- 0.0250 (4 lines)
- ok   F stereo left (balance -1), left, t 0.75 to 2.00: rms median 0.3536, expected 0.3536 +- 0.0206
- ok   F stereo left (balance -1), right, t 0.75 to 2.00: peak median 0.0000, expected 0.0000 +- 0.0100 (4 lines)
- ok   log: Started parallel action 'F stereo right' 3.07 s after 'F stereo left' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   F stereo right (balance 1), left, t 0.75 to 2.00: peak median 0.0000, expected 0.0000 +- 0.0100 (5 lines)
- ok   F stereo right (balance 1), right, t 0.75 to 2.00: peak median 0.2500, expected 0.2500 +- 0.0175 (5 lines)
- ok   F stereo right (balance 1), right, t 0.75 to 2.00: rms median 0.1768, expected 0.1768 +- 0.0153
- ok   end of the chain ('F stereo right', 2.5 s): the last line before the next start is silent at t 2.91 s (expected silent at 2.25 to 4.00)
- info: F stereo centre: first level line 0.53 s after the start line, its windows 0.23 s later
- info: offset tF1 to the first level: 0.53 s
- info: left output at balance -1 0.5000, at balance 0 0.5000: the file's right channel is dropped, not moved to the left

## S18 Output: item volume and balance of a mono file (G)

- ok   log: Started main action 'G volume 0.8' 3.19 s after the press (at most 10)
- ok   G volume 0.8 (volume 0.8, balance 0), left, t 0.75 to 2.00: peak median 0.4000, expected 0.4000 +- 0.0220 (5 lines)
- ok   G volume 0.8 (volume 0.8, balance 0), left, t 0.75 to 2.00: rms median 0.2829, expected 0.2828 +- 0.0185
- ok   G volume 0.8 (volume 0.8, balance 0), right, t 0.75 to 2.00: peak median 0.4000, expected 0.4000 +- 0.0220 (5 lines)
- ok   G volume 0.8 (volume 0.8, balance 0), right, t 0.75 to 2.00: rms median 0.2829, expected 0.2828 +- 0.0185
- ok   log: Started parallel action 'G volume 0.2' 3.05 s after 'G volume 0.8' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   G volume 0.2 (volume 0.2, balance 0), left, t 0.75 to 2.00: peak median 0.1000, expected 0.1000 +- 0.0130 (4 lines)
- ok   G volume 0.2 (volume 0.2, balance 0), left, t 0.75 to 2.00: rms median 0.0707, expected 0.0707 +- 0.0121
- ok   G volume 0.2 (volume 0.2, balance 0), right, t 0.75 to 2.00: peak median 0.1000, expected 0.1000 +- 0.0130 (4 lines)
- ok   G volume 0.2 (volume 0.2, balance 0), right, t 0.75 to 2.00: rms median 0.0707, expected 0.0707 +- 0.0121
- ok   log: Started parallel action 'G half left' 3.06 s after 'G volume 0.2' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   G half left (balance -0.5), left, t 0.75 to 2.00: peak median 0.5303, expected 0.5303 +- 0.0259 (5 lines)
- ok   G half left (balance -0.5), left, t 0.75 to 2.00: rms median 0.3750, expected 0.3750 +- 0.0213
- ok   G half left (balance -0.5), right, t 0.75 to 2.00: peak median 0.3062, expected 0.3062 +- 0.0192 (5 lines)
- ok   G half left (balance -0.5), right, t 0.75 to 2.00: rms median 0.2165, expected 0.2165 +- 0.0165
- ok   log: Started parallel action 'G half right' 3.06 s after 'G half left' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   G half right (balance 0.5), left, t 0.75 to 2.00: peak median 0.3062, expected 0.3062 +- 0.0192 (5 lines)
- ok   G half right (balance 0.5), left, t 0.75 to 2.00: rms median 0.2165, expected 0.2165 +- 0.0165
- ok   G half right (balance 0.5), right, t 0.75 to 2.00: peak median 0.5303, expected 0.5303 +- 0.0259 (5 lines)
- ok   G half right (balance 0.5), right, t 0.75 to 2.00: rms median 0.3750, expected 0.3750 +- 0.0213
- ok   log: Started parallel action 'G left' 3.10 s after 'G half right' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   G left (balance -1), left, t 0.75 to 2.00: peak median 0.5000, expected 0.5000 +- 0.0250 (5 lines)
- ok   G left (balance -1), left, t 0.75 to 2.00: rms median 0.3536, expected 0.3536 +- 0.0206
- ok   G left (balance -1), right, t 0.75 to 2.00: peak median 0.0000, expected 0.0000 +- 0.0100 (5 lines)
- ok   log: Started parallel action 'G right' 3.06 s after 'G left' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   G right (balance 1), left, t 0.75 to 2.00: peak median 0.0000, expected 0.0000 +- 0.0100 (5 lines)
- ok   G right (balance 1), right, t 0.75 to 2.00: peak median 0.5000, expected 0.5000 +- 0.0250 (5 lines)
- ok   G right (balance 1), right, t 0.75 to 2.00: rms median 0.3536, expected 0.3536 +- 0.0206
- ok   end of the chain ('G right', 2.5 s): the last line before the next start is silent at t 2.88 s (expected silent at 2.25 to 4.00)
- info: offset tG1 to the first level: 0.13 s

## S19 Output: 3D positions (H)

- ok   log: Started main action 'H at left output' 2.68 s after the press (at most 10)
- ok   H at left output (3D (-1, 0, 0)), left, t 0.75 to 2.00: peak median 0.7071, expected 0.7071 +- 0.0312 (5 lines)
- ok   H at left output (3D (-1, 0, 0)), left, t 0.75 to 2.00: rms median 0.5000, expected 0.5000 +- 0.0250
- ok   H at left output (3D (-1, 0, 0)), right, t 0.75 to 2.00: peak median 0.0070, expected 0.0070 +- 0.0102 (5 lines)
- ok   H at left output (3D (-1, 0, 0)), right, t 0.75 to 2.00: rms median 0.0050, expected 0.0049 +- 0.0101
- ok   log: Started parallel action 'H front right' 3.14 s after 'H at left output' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   H front right (3D (0.5, 1, 0)), left, t 0.75 to 2.00: peak median 0.2581, expected 0.2581 +- 0.0177 (5 lines)
- ok   H front right (3D (0.5, 1, 0)), left, t 0.75 to 2.00: rms median 0.1825, expected 0.1825 +- 0.0155
- ok   H front right (3D (0.5, 1, 0)), right, t 0.75 to 2.00: peak median 0.6583, expected 0.6583 +- 0.0297 (5 lines)
- ok   H front right (3D (0.5, 1, 0)), right, t 0.75 to 2.00: rms median 0.4655, expected 0.4655 +- 0.0240
- ok   log: Started parallel action 'H centre' 3.06 s after 'H front right' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   H centre (3D (0, 0, 0)), left, t 0.75 to 2.00: peak median 0.5000, expected 0.5000 +- 0.0250 (5 lines)
- ok   H centre (3D (0, 0, 0)), left, t 0.75 to 2.00: rms median 0.3536, expected 0.3536 +- 0.0206
- ok   H centre (3D (0, 0, 0)), right, t 0.75 to 2.00: peak median 0.5000, expected 0.5000 +- 0.0250 (5 lines)
- ok   H centre (3D (0, 0, 0)), right, t 0.75 to 2.00: rms median 0.3536, expected 0.3536 +- 0.0206
- ok   end of the chain ('H centre', 2.5 s): the last line before the next start is silent at t 2.88 s (expected silent at 2.25 to 4.00)
- ok   centre left 0.5000 is -3.01 dB against 0.7071 at the left output (expected -3.01 dB, ratio 0.707 +- 0.05)
- ok   centre right 0.5000 is -3.01 dB against 0.7071 at the left output (expected -3.01 dB, ratio 0.707 +- 0.05)
- ok   front right 0.6583 is -0.62 dB against 0.7071 at the left output (expected -0.62 dB, ratio 0.931 +- 0.05)
- info: offset tH1 to the first level: 0.21 s

## S20 Output: pause and resume of a main with a parallel (I)

- ok   log: Started main action 'I main' 2.78 s after the press (at most 10)
- ok   tIp - tI = 1.08 s (expected 1.0 +- 0.5)
- ok   log: 'Playback paused: 2 action(s).' (found 'Playback paused: 2 action(s).')
- ok   "Resume playback" enabled while paused
- ok   I parallel before the pause, left, t 0.75 to 5.31: peak median 0.5000, expected 0.5000 +- 0.0250 (17 lines)
- ok   I main before the pause, right, t 0.75 to 5.31: peak median 0.5000, expected 0.5000 +- 0.0250 (17 lines)
- ok   a silent line within 1 s after the pause log line (tPause + 0.46 s)
- ok   no line with sound after it until the resume log line, 5.06 s later (0 found)
- ok   log: 'Playback resumed: 2 action(s).' (found 'Playback resumed: 2 action(s).')
- ok   I after the resume: sound without a break from + 0.25 to + 6.76 s after the resume line (25 lines)
- ok   I parallel after the resume, left, t 0.75 to 3.01: peak median 0.5000, expected 0.5000 +- 0.0250 (9 lines)
- ok   I main after the resume, before its step, right, t 0.75 to 3.01: peak median 0.5000, expected 0.5000 +- 0.0250 (9 lines)
- ok   I main after its step, right, t 4.26 to 7.01: peak median 0.2500, expected 0.2500 +- 0.0175 (11 lines)
- ok   I main's step (right peak below 0.375) at tResume + 3.76 s: expected 3.51 -0.75/+1.5 (it went on where it stopped; a restart would give 10.00)
- ok   I parallel's end (left peak at most 0.01) at tResume + 5.03 s: expected 4.59 -0.75/+1.5 (it went on where it stopped; a restart would give 10.00)
- ok   end of I main: the last line is silent at tResume + 7.90 s (expected silent at 7.51 -0.75/+1.5; a restart would end at 14.00)
- info: played before the pause (log times): I main 6.49 s, I parallel 5.41 s; paused 5.52 s; pause press took 2.98 s, resume press 3.00 s
- info: offset tResume to the first level: 0.14 s

## S21 Output: fixed to channels, a stereo file in 3D (K)

- ok   log: Started main action 'K fixed mono' 2.83 s after the press (at most 10)
- ok   K fixed mono (fixed to channels, stored balance -1, a panning effect), left, t 0.75 to 2.00: peak median 0.7071, expected 0.7071 +- 0.0312 (5 lines)
- ok   K fixed mono (fixed to channels, stored balance -1, a panning effect), left, t 0.75 to 2.00: rms median 0.5001, expected 0.5000 +- 0.0250
- ok   K fixed mono (fixed to channels, stored balance -1, a panning effect), right, t 0.75 to 2.00: peak median 0.7071, expected 0.7071 +- 0.0312 (5 lines)
- ok   K fixed mono (fixed to channels, stored balance -1, a panning effect), right, t 0.75 to 2.00: rms median 0.5001, expected 0.5000 +- 0.0250
- ok   log: Started parallel action 'K fixed stereo' 3.04 s after 'K fixed mono' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   K fixed stereo (stereo, fixed to channels, stored balance 1), left, t 0.75 to 2.00: peak median 0.7071, expected 0.7071 +- 0.0312 (4 lines)
- ok   K fixed stereo (stereo, fixed to channels, stored balance 1), left, t 0.75 to 2.00: rms median 0.5001, expected 0.5000 +- 0.0250
- ok   K fixed stereo (stereo, fixed to channels, stored balance 1), right, t 0.75 to 2.00: peak median 0.3535, expected 0.3536 +- 0.0206 (4 lines)
- ok   K fixed stereo (stereo, fixed to channels, stored balance 1), right, t 0.75 to 2.00: rms median 0.2500, expected 0.2500 +- 0.0175
- ok   log: Started parallel action 'K stereo 3D left front' 3.06 s after 'K fixed stereo' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   K stereo 3D left front (stereo, 3D (-0.5, 0.5, 0)), left, t 0.75 to 2.00: peak median 0.7243, expected 0.7244 +- 0.0317 (5 lines)
- ok   K stereo 3D left front (stereo, 3D (-0.5, 0.5, 0)), left, t 0.75 to 2.00: rms median 0.3866, expected 0.3866 +- 0.0216
- ok   K stereo 3D left front (stereo, 3D (-0.5, 0.5, 0)), right, t 0.75 to 2.00: peak median 0.1568, expected 0.1568 +- 0.0147 (5 lines)
- ok   K stereo 3D left front (stereo, 3D (-0.5, 0.5, 0)), right, t 0.75 to 2.00: rms median 0.0826, expected 0.0826 +- 0.0125
- ok   log: Started parallel action 'K stereo 3D front' 3.04 s after 'K stereo 3D left front' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   K stereo 3D front (stereo, 3D (0, 1, 0)), left, t 0.75 to 2.00: peak median 0.5568, expected 0.5569 +- 0.0267 (5 lines)
- ok   K stereo 3D front (stereo, 3D (0, 1, 0)), left, t 0.75 to 2.00: rms median 0.3150, expected 0.3150 +- 0.0195
- ok   K stereo 3D front (stereo, 3D (0, 1, 0)), right, t 0.75 to 2.00: peak median 0.4750, expected 0.4751 +- 0.0243 (5 lines)
- ok   K stereo 3D front (stereo, 3D (0, 1, 0)), right, t 0.75 to 2.00: rms median 0.2388, expected 0.2388 +- 0.0172
- ok   end of the chain ('K stereo 3D front', 2.5 s): the last line before the next start is silent at t 2.94 s (expected silent at 2.25 to 4.00)
- ok   K fixed mono under the panning effect, left, t 0.75 to 2.25: every peak in 0.6759 to 0.7383 (6 lines, min 0.7071, max 0.7071)
- ok   K fixed mono under the panning effect, right, t 0.75 to 2.25: every peak in 0.6759 to 0.7383 (6 lines, min 0.7071, max 0.7071)
- info: offset tK1 to the first level: 0.13 s

## S22 Output: cross-fade started before the end (L)

- ok   log: Started main action 'L fading out' 2.96 s after the press (at most 10)
- ok   log: Started main action 'L fading in' 5.39 s after 'L fading out' (15 - 10 s plus the sound's delay: 4.75 to 6.0)
- ok   L fading out alone, left, t 0.75 to 4.89: peak median 0.5000, expected 0.5000 +- 0.0250 (15 lines)
- ok   L fading out alone, left, t 0.75 to 4.89: rms median 0.3536, expected 0.3536 +- 0.0206
- ok   L fading out alone, right, t 0.75 to 4.89: peak median 0.0000, expected 0.0000 +- 0.0100 (15 lines)
- ok   cross-fade: left + right 0.5 +- 0.05 on every line (32 lines, 0.5015 to 0.5117)
- ok   cross-fade, L fading out, left: falling 0.5000 to 0.0000, 26 line(s) between, in order (0.4677 0.4602 0.4491 0.4397 0.4326 0.4228 0.4115 0.4052 0.3988 0.3900 0.3809 0.3758 0.3687 0.3606 0.3547 0.3451 0.3351 0.3004 0.2874 0.2754 0.2635 0.2483 0.2352 0.2229 0.2074 0.1990)
- ok   cross-fade, L fading in, right: rising 0.0000 to 0.5000, 30 line(s) between, in order (0.0102 0.0159 0.0203 0.0306 0.0398 0.0488 0.0579 0.0664 0.0748 0.0873 0.0952 0.1032 0.1083 0.1174 0.1225 0.1292 0.1366 0.1435 0.1540 0.1632 0.1751 0.2074 0.2210 0.2329 0.2482 0.2613 0.2737 0.2879 0.2976 0.3116)
- FAIL end of the cross-fade (left at most 0.01) at tResume1 + 6.56 s: expected 3.15 -0.75/+1.5 (a restart would give 10.00)
- FAIL L fading in alone after the cross-fade, right, t 0.75 to 2.00: peak median 0.4029, expected 0.5000 +- 0.0250 (5 lines)
- FAIL L fading in alone after the cross-fade, right, t 0.75 to 2.00: rms median 0.2799, expected 0.3536 +- 0.0206
- FAIL L fading in alone after the cross-fade, left, t 0.75 to 2.00: peak median 0.1072, expected 0.0000 +- 0.0100 (5 lines)
- info: cross-fade paused at 6.86 s of 10; offset tL1 to the first level: 0.09 s

## S23 Output: pause during the cross-fade (L)

- ok   "Resume playback" enabled while paused
- ok   pause in the cross-fade: a silent line within 1 s after the pause log line (+ 0.37 s)
- ok   pause in the cross-fade: no line with sound after it for 6.20 s, until the next log line (0 found)
- ok   left went on where it stood: 0.3231 before the pause, 0.3089 after the resume, + 0.28 s (+- 0.04; a restart: 0.5000)
- ok   right went on where it stood: 0.1831 before the pause, 0.1961 after the resume, + 0.28 s (+- 0.04; a restart: 0.0000)
- ok   cross-fade after the resume: sound without a break from + 0.25 to + 2.65 s after the resume line (10 lines)
- info: paused 6.86 s into the cross-fade, for 6.57 s; pause press took 4.83 s; Playback paused: 4 action(s). / Playback resumed: 4 action(s).

## S24 Output: a main start ends a pause (L, M)

- ok   log: Started main action 'M main' 3.70 s after the press, during the pause (at most 10)
- ok   log: 'Paused action 'L fading in' stopped: a main start ended the pause.'
- ok   pause after the cross-fade: a silent line within 1 s after the pause log line (+ 0.33 s)
- ok   pause after the cross-fade: no line with sound after it for 4.39 s, until the next log line (0 found)
- ok   "Resume playback" not enabled after the main start
- ok   M main plays, left, t 0.75 to 1.75: peak median 0.5000, expected 0.5000 +- 0.0250 (4 lines)
- ok   M main plays, left, t 0.75 to 1.75: rms median 0.3536, expected 0.3536 +- 0.0206
- ok   L fading in stays stopped, right, t 0.75 to 9.16: every peak in 0.0000 to 0.0100 (32 lines, min 0.0000, max 0.0000)

## S25 Output: pause during a volume effect (M)

- ok   M fade before the pause, left: falling 0.5000 to 0.1250, 21 line(s) between, in order (0.4699 0.4590 0.4500 0.4425 0.4316 0.4203 0.4118 0.3990 0.3891 0.3778 0.3668 0.3551 0.3437 0.3367 0.3268 0.3192 0.3088 0.2971 0.2871 0.2762 0.2645)
- ok   pause in the volume effect: a silent line within 1 s after the pause log line (+ 0.56 s)
- ok   pause in the volume effect: no line with sound after it for 6.17 s, until the next log line (0 found)
- ok   left went on where it stood: 0.2423 before the pause, 0.2419 after the resume, + 0.22 s (+- 0.03; a restart: 0.5000)
- ok   M main after the resume: sound without a break from + 0.25 to + 3.49 s after the resume line (12 lines)
- FAIL M fade at 0.125 at tResume3 + never s: expected 1.74 -0.75/+1.5 (a restart would give 11.00)
- FAIL M main at 0.25 after the fall, left, t 2.49 to 3.49: peak median 0.1698, expected 0.1250 +- 0.0138 (4 lines)
- FAIL M main at 0.25 after the fall, left, t 2.49 to 3.49: rms median 0.1173, expected 0.0884 +- 0.0127
- ok   M main hard left, right, t 0.75 to 19.48: every peak in 0.0000 to 0.0100 (47 lines, min 0.0000, max 0.0000)
- info: paused 9.26 s after the start of 'M main' (the fall: 2 to 11 s), for 6.73 s; Playback paused: 2 action(s). / Playback resumed: 2 action(s).

