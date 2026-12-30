# UI smoke tests, 2026-12-28 01:16

Build: NextPlayer.exe of 2026-12-28 01:13:01 (one entry per build the player started from), tree C:\Dev\next-player, branch feature/window-frame, HEAD 16e09a0 3D: one set of delays per file, from its centre, each channel point with its own levels; settings: the slide refresh check box on the right (plus its working tree; the example playlist as in HEAD of C:\Dev\next-player).
Run from the copy C:\Temp\next-player\run\Debug; playlist C:\Temp\next-player\distance-panning-smoke\round5\Examples\Playlists\All features example.tpl; S8: C:\Temp\next-player\distance-panning-smoke\round5\Examples\Playlists\Big Ben enabled.tpl; S9 to S16: C:\Temp\next-player\distance-panning-smoke\round5\output\Output levels.tpl with -Levels, level lines in C:\Temp\next-player\distance-panning-smoke\round5\levels.txt; S17 to S25: C:\Temp\next-player\distance-panning-smoke\round5\output\Output levels 2.tpl with -Levels, level lines in C:\Temp\next-player\distance-panning-smoke\round5\levels2.txt; S26 to S29: C:\Temp\next-player\distance-panning-smoke\round5\output\Output levels 3.tpl with -Levels, level lines in C:\Temp\next-player\distance-panning-smoke\round5\levels3.txt; S30: C:\Temp\next-player\distance-panning-smoke\round5\output\Output levels 4.tpl with -Levels, level lines in C:\Temp\next-player\distance-panning-smoke\round5\levels4.txt.
Windows 10.0.26300.0, PowerShell 7.6.11.

| Scenario | Result | Time |
|---|---|---|
| S1 Start and load the example playlist | PASS | 42 s |
| S2 Settings dialog: audio channels and output devices | PASS | 11.9 s |
| S3 About dialog | PASS | 3.8 s |
| S4 Print preview (ReportViewer) | PASS | 8.5 s |
| S5 Export dialog (counts only, nothing written) | PASS | 2.7 s |
| S6 Edit and automatic save (XML round trip) | PASS | 6.3 s |
| S7 Playback: next, pause, resume, next, reset (plays sound) | PASS | 27.9 s |
| S8 Triggered start: "Big Ben chime" at playlist clock 5 s (plays sound) | PASS | 29.1 s |
| S9 Output: silence before the start | PASS | 9.2 s |
| S10 Output: main playback (A main) | PASS | 2.5 s |
| S11 Output: parallel playback (A parallel, button 1) | PASS | 14.3 s |
| S12 Output: volume effect on the main (B) | PASS | 11.2 s |
| S13 Output: panning effect on the main (C) | PASS | 11.5 s |
| S14 Output: volume effect on the parallel (D) | PASS | 16.6 s |
| S15 Output: panning effect on the parallel (E) | PASS | 11.2 s |
| S16 Output: silence after "Reset the list" | PASS | 9.5 s |
| S17 Output: a stereo file at four balances (F) | PASS | 25.7 s |
| S18 Output: item volume and balance of a mono file (G) | PASS | 19.6 s |
| S19 Output: 3D positions (H) | PASS | 10.6 s |
| S20 Output: pause and resume of a main with a parallel (I) | PASS | 18.7 s |
| S21 Output: fixed to channels, a stereo file in 3D (K) | PASS | 13.1 s |
| S22 Output: cross-fade started before the end (L) | PASS | 21 s |
| S23 Output: pause during the cross-fade (L) | PASS | 13.5 s |
| S24 Output: a main start ends a pause (L, M) | PASS | 6 s |
| S25 Output: pause during a volume effect (M) | PASS | 17 s |
| S26 Output: four outputs, output volume and delay (P) | PASS | 16.4 s |
| S27 Output: a stereo file on four outputs, a link taking both channels (P) | PASS | 6.1 s |
| S28 Output: 3D with four outputs, in Y and Z (P) | PASS | 12.3 s |
| S29 Output: sources outside the room (P) | PASS | 6.8 s |
| S30 Output: one output, mono and stereo (Q) | PASS | 20.9 s |

## S1 Start and load the example playlist

- ok   log: "Starting NextPlayer" (Serilog file sink works)
- ok   log: "Loaded playlist ..., 22 items."
- ok   playlist shows 22 rows (found 22)
- ok   durations of the 7 files: 01:16 00:01 02:06 03:28 00:03 00:03 03:02
- ok   status bar: audio cache filled (decoded by NAudio)
- ok   next action is 'Flute music' (found 'Flute music')
- ok   Now panel shows 'No action' (found 'No action')
- ok   clock 00:00:00
- ok   status bar: Triggers: 0 (found 0)
- ok   message list starts with '--- Loading ...' (found '--- Loading C:\Temp\next-player\distance-panning-smoke\round5\Examples\Playlists\All features example.tpl')
- ok   no error in the message list ()
- info: cache size: 17716934 bytes
- info: messages: --- Loading C:\Temp\next-player\distance-panning-smoke\round5\Examples\Playlists\All features example.tpl / Voice recognition stopped. / Presentation is not opened.

## S2 Settings dialog: audio channels and output devices

- ok   no 'Use NAudio' check box: the output always goes through NAudio (check boxes: Refresh the shown slide, Allow click on progress bar in playlist, Allow drag-and-drop on playlist)
- ok   environment selector shows 'Default' (found 'Default')
- ok   environment list holds the playlist environments (Headset, ...)
- ok   two physical channels with an interface selector (found 2)
- ok   both physical channels use Wave Out
- ok   interface kinds: ASIO: AsioAudioInterface, Direct Sound: DirectSoundAudioInterface, WASAPI: WasapiAudioInterface, Wave Out: WaveOutAudioInterface
- ok   device selector lists the Wave Out devices (found 4)
- ok   3 logical + 2 physical channels have a 'Test channel' button (found 5)
- ok   settings dialog closed
- info: Wave Out devices listed: 4

## S3 About dialog

- ok   application name shown
- ok   version shown (2.1.2.0)
- ok   about text loaded (rich text resource)

## S4 Print preview (ReportViewer)

- ok   report viewer tool bar with "Print" button
- ok   report templates listed (3)
- ok   report rendered, page box shows '1' (found '1')

## S5 Export dialog (counts only, nothing written)

- ok   audio file actions: 7
- ok   audio files to write: 7
- ok   presentations to write: 1

## S6 Edit and automatic save (XML round trip)

- ok   volume buttons enabled for the selected file
- ok   playlist saved to its file within 10 s of the change
- ok   log: "Saved playlist '...', 22 items."
- ok   saved file parses, 22 items
- ok   previous version kept as .tpl.bak
- ok   selected action raised: 'Flute music' 0.24 -> 0.252 (x 1.05)
- ok   the other actions unchanged
- ok   after 'Decrease': saved again, 'Flute music' back to 0.24, the other actions still unchanged
- ok   log: a second "Saved playlist" line for the second change
- info: volumes of the other actions: Big Ben chime, 5 sec after start 0.38; Laughter 0.69; Love letters 0.9; Chime 1; Chime 2 1; Undiscovered creature 1

## S7 Playback: next, pause, resume, next, reset (plays sound)

- ok   log: "Started main action 'Flute music'"
- ok   Now panel: 'Flute music'
- ok   next action: 'Love letters' (found 'Love letters')
- ok   playing position advances (00:03,00:03 -> 00:06,00:06)
- ok   clock runs (7 s)
- ok   after pause: "Resume" enabled
- ok   after pause: clock stands (8 -> 8)
- ok   after pause: the paused position is shown and stands (00:08,00:08 -> 00:08,00:08)
- ok   after pause: Now panel still 'Flute music'
- ok   after resume: clock runs again (8 -> 12)
- ok   after next: Now panel 'Love letters'
- ok   log: "Started main action 'Love letters'"
- ok   disabled 'Big Ben chime' not started (clock at 15 s, its trigger at 5 s)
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
- info: S8 plays C:\Temp\next-player\distance-panning-smoke\round5\Examples\Playlists\Big Ben enabled.tpl, the copy with line 29 changed ('Big Ben chime, 5 sec after start' enabled), 22 items.

## S9 Output: silence before the start

- ok   log: 'Output levels are logged every 250 ms' at 01:18:27.008
- ok   first level line after the load (after the first press) lists 1 'Left'; 2 'Right'
- ok   every level line before the first press is silent (1 line(s))
- ok   no new line for 2 s after the first (0)
- ok   next action 'A main' (found 'A main')
- info: the first level line (01:18:31.518, 1 'Default device'; 2 'Default device') came before the playlist was loaded (01:18:33.416)

## S10 Output: main playback (A main)

- ok   log: Started main action 'A main' 0.52 s after the press (at most 10)
- ok   A main alone, left, t 0.75 to 2.08: peak median 0.2500, expected 0.2500 +- 0.0175 (5 lines)
- ok   A main alone, left, t 0.75 to 2.08: rms median 0.1767, expected 0.1768 +- 0.0153
- ok   A main alone, right, t 0.75 to 2.08: peak median 0.2500, expected 0.2500 +- 0.0175 (5 lines)
- ok   A main alone, right, t 0.75 to 2.08: rms median 0.1767, expected 0.1768 +- 0.0153
- info: offset tA to the first level: 0.43 s

## S11 Output: parallel playback (A parallel, button 1)

- ok   log: Started parallel action 'A parallel' 0.56 s after the press (at most 10), tA + 2.58 s
- ok   A parallel plays, left, t 0.75 to 1.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   A parallel plays, right, t 0.75 to 1.50: peak median 0.2500, expected 0.2500 +- 0.0175 (3 lines)
- ok   A parallel ended, left, t 2.75 to 11.92: peak median 0.2500, expected 0.2500 +- 0.0175 (35 lines)
- ok   A parallel ended, left, t 2.75 to 11.92: rms median 0.1768, expected 0.1768 +- 0.0153
- ok   A parallel ended, right, t 2.75 to 11.92: peak median 0.2500, expected 0.2500 +- 0.0175 (35 lines)
- ok   A parallel ended, right, t 2.75 to 11.92: rms median 0.1768, expected 0.1768 +- 0.0153
- ok   end of A: the last line before the next start is silent at t 15.36 s (expected silent at 14.75 to 16.50)
- ok   after A: next action 'B main' (found 'B main')
- info: offset tAp to the first line with the parallel (left above 0.3): 0.16 s

## S12 Output: volume effect on the main (B)

- ok   B volume 1, left, t 0.75 to 1.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   B volume 1, left, t 0.75 to 1.50: rms median 0.3536, expected 0.3536 +- 0.0206
- ok   B falling, left, t 2.00 to 4.50: falling ramp 0.5000 to 0.1250, 7 line(s) between, in order (0.4669 0.3968 0.3475 0.2843 0.2562 0.2070 0.1577)
- ok   B volume 0.25, left, t 4.75 to 5.50: peak median 0.1250, expected 0.1250 +- 0.0138 (3 lines)
- ok   B volume 0.25, left, t 4.75 to 5.50: rms median 0.0883, expected 0.0884 +- 0.0127
- ok   B rising, left, t 6.00 to 8.50: rising ramp 0.1250 to 0.5000, 8 line(s) between, in order (0.1390 0.1530 0.2022 0.2515 0.3217 0.3358 0.4061 0.4624)
- ok   B volume 1 again, left, t 8.75 to 9.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   B volume 1 again, left, t 8.75 to 9.50: rms median 0.3534, expected 0.3536 +- 0.0206
- ok   B volume 1, right, t 0.75 to 1.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   B volume 1, right, t 0.75 to 1.50: rms median 0.3536, expected 0.3536 +- 0.0206
- ok   B falling, right, t 2.00 to 4.50: falling ramp 0.5000 to 0.1250, 7 line(s) between, in order (0.4669 0.3968 0.3475 0.2843 0.2562 0.2070 0.1577)
- ok   B volume 0.25, right, t 4.75 to 5.50: peak median 0.1250, expected 0.1250 +- 0.0138 (3 lines)
- ok   B volume 0.25, right, t 4.75 to 5.50: rms median 0.0883, expected 0.0884 +- 0.0127
- ok   B rising, right, t 6.00 to 8.50: rising ramp 0.1250 to 0.5000, 8 line(s) between, in order (0.1390 0.1530 0.2022 0.2515 0.3217 0.3358 0.4061 0.4624)
- ok   B volume 1 again, right, t 8.75 to 9.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   B volume 1 again, right, t 8.75 to 9.50: rms median 0.3534, expected 0.3536 +- 0.0206
- ok   B: left and right equal on every line t 0.75 to 9.5, on the ramps within one effect step more (33 lines, 0 unequal, largest difference 0.0000)
- ok   end of B: the last line before the next start is silent at t 10.34 s (expected silent at 9.75 to 11.50)
- info: B line nearest t 3 s (volume 0.625: 0.3125): t 3.02 L 0.3968 R 0.3968
- info: B line nearest t 7 s (volume 0.625: 0.3125): t 6.93 L 0.2515 R 0.2515
- info: offset tB to the first level: 0.13 s

## S13 Output: panning effect on the main (C)

- ok   C hard left, left, t 0.75 to 1.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   C hard left, left, t 0.75 to 1.50: rms median 0.3534, expected 0.3536 +- 0.0206
- ok   C hard left, right, t 0.75 to 1.50: peak median 0.0000, expected 0.0000 +- 0.0100 (3 lines)
- ok   C to the centre, left, t 2.00 to 4.50: every peak in 0.4750 to 0.5560 (10 lines, min 0.5000, max 0.5303)
- ok   C to the centre, right, t 2.00 to 4.50: rising ramp 0.0000 to 0.5000, 7 line(s) between, in order (0.0659 0.1708 0.2261 0.2661 0.3212 0.3952 0.4455)
- ok   C centre, left, t 4.75 to 5.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   C centre, left, t 4.75 to 5.50: rms median 0.3536, expected 0.3536 +- 0.0206
- ok   C centre, right, t 4.75 to 5.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   C centre, right, t 4.75 to 5.50: rms median 0.3536, expected 0.3536 +- 0.0206
- ok   C to hard right, left, t 6.00 to 8.50: falling ramp 0.5000 to 0.0000, 7 line(s) between, in order (0.4501 0.4001 0.3630 0.3111 0.2318 0.1603 0.1384)
- ok   C to hard right, right, t 6.00 to 8.50: every peak in 0.4750 to 0.5560 (10 lines, min 0.5000, max 0.5301)
- ok   C hard right, left, t 8.75 to 9.50: peak median 0.0000, expected 0.0000 +- 0.0100 (3 lines)
- ok   C hard right, right, t 8.75 to 9.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   C hard right, right, t 8.75 to 9.50: rms median 0.3535, expected 0.3536 +- 0.0206
- ok   C start: right 0.0000 at most 2 % of left 0.5000
- ok   C middle: left 0.5000 and right 0.5000 equal within 5 %
- ok   C end: left 0.0000 at most 2 % of right 0.5000
- ok   end of C: the last line before the next start is silent at t 10.42 s (expected silent at 9.75 to 11.50)
- info: offset tC to the first level: 0.26 s

## S14 Output: volume effect on the parallel (D)

- ok   log: Trigger 'D parallel' activated at 01:19:17.770
- ok   tDp - tD = 2.07 s (expected 2.0 +- 0.5)
- ok   D main alone, left, t 0.75 to 1.57: peak median 0.0000, expected 0.0000 +- 0.0100 (3 lines)
- ok   D main alone, right, t 0.75 to 1.57: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   D main alone, right, t 0.75 to 1.57: rms median 0.3536, expected 0.3536 +- 0.0206
- ok   D parallel volume 1, left, t 0.75 to 1.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   D parallel falling, left, t 2.00 to 4.50: falling ramp 0.5000 to 0.1250, 7 line(s) between, in order (0.4390 0.3687 0.3125 0.2984 0.2281 0.1788 0.1437)
- ok   D parallel volume 0.25, left, t 4.75 to 5.50: peak median 0.1250, expected 0.1250 +- 0.0138 (3 lines)
- ok   D parallel rising, left, t 6.00 to 8.50: rising ramp 0.1250 to 0.5000, 6 line(s) between, in order (0.1812 0.2304 0.2796 0.3148 0.3640 0.4343)
- ok   D parallel volume 1 again, left, t 8.75 to 9.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   D parallel ended, left, t 10.75 to 12.43: peak median 0.0000, expected 0.0000 +- 0.0100 (6 lines)
- ok   D parallel ended, right, t 10.75 to 12.43: peak median 0.5000, expected 0.5000 +- 0.0250 (6 lines)
- ok   D parallel ended, right, t 10.75 to 12.43: rms median 0.3536, expected 0.3536 +- 0.0206
- ok   D main untouched by the effect, right, t 0.75 to 14.50: every peak in 0.4750 to 0.5250 (52 lines, min 0.5000, max 0.5000)
- ok   end of D: the last line before the next start is silent at t 15.39 s (expected silent at 14.75 to 16.50)
- info: offset tD to the first level: 0.22 s; tDp to the parallel (left above 0.01): 0.23 s

## S15 Output: panning effect on the parallel (E)

- ok   tEp - tE = 1.05 s (expected 1.0 +- 0.5)
- ok   no line above 0.01 from tE to tEp (the carrier is silence; 0 found)
- ok   E hard left, left, t 0.75 to 1.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   E hard left, right, t 0.75 to 1.50: peak median 0.0000, expected 0.0000 +- 0.0100 (3 lines)
- ok   E to the centre, left, t 2.00 to 4.50: every peak in 0.4750 to 0.5560 (10 lines, min 0.5000, max 0.5303)
- ok   E to the centre, right, t 2.00 to 4.50: rising ramp 0.0000 to 0.5000, 7 line(s) between, in order (0.1325 0.1979 0.2429 0.3062 0.3583 0.3952 0.4455)
- ok   E centre, left, t 4.75 to 5.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   E centre, right, t 4.75 to 5.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   E to hard right, left, t 6.00 to 8.50: falling ramp 0.5000 to 0.0000, 8 line(s) between, in order (0.4716 0.4290 0.3926 0.3261 0.2802 0.1976 0.1789 0.0566)
- ok   E to hard right, right, t 6.00 to 8.50: every peak in 0.4750 to 0.5560 (10 lines, min 0.5000, max 0.5302)
- ok   E hard right, left, t 8.75 to 9.50: peak median 0.0000, expected 0.0000 +- 0.0100 (3 lines)
- ok   E hard right, right, t 8.75 to 9.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- info: offset tEp to the first level: 0.32 s

## S16 Output: silence after "Reset the list"

- ok   reset pressed at tEp + 9.51 s (9.5 to 12)
- ok   a silent line within 1.5 s after the reset press returned (0.47 s; tR + 1.48 s)
- ok   no line after it until tEp + 16.5 s (0 found: the reset stopped the parallel)
- ok   Now panel 'No action' (found 'No action')
- ok   next action 'A main' (found 'A main')
- ok   no playing position on screen ()
- info: the reset press took 1.01 s (UI Automation)

## S17 Output: a stereo file at four balances (F)

- ok   log: Loaded playlist '...Output levels 2.tpl', 20 items. at 01:20:07.896
- ok   next action at the load 'F stereo centre' (found 'F stereo centre')
- ok   first level line after the load (after the first press) lists 1 'Left'; 2 'Right'
- ok   log: Started main action 'F stereo centre' 1.14 s after the press (at most 10)
- ok   F stereo centre (balance 0), left, t 0.75 to 2.00: peak median 0.5000, expected 0.5000 +- 0.0250 (5 lines)
- ok   F stereo centre (balance 0), left, t 0.75 to 2.00: rms median 0.3534, expected 0.3536 +- 0.0206
- ok   F stereo centre (balance 0), right, t 0.75 to 2.00: peak median 0.2500, expected 0.2500 +- 0.0175 (5 lines)
- ok   F stereo centre (balance 0), right, t 0.75 to 2.00: rms median 0.1768, expected 0.1768 +- 0.0153
- ok   log: Started parallel action 'F stereo half left' 3.30 s after 'F stereo centre' (3.0 plus the sound's delay: 2.75 to 5.00, the first start after the load)
- ok   F stereo half left (balance -0.5), left, t 0.75 to 2.00: peak median 0.5303, expected 0.5303 +- 0.0259 (5 lines)
- ok   F stereo half left (balance -0.5), left, t 0.75 to 2.00: rms median 0.3748, expected 0.3750 +- 0.0213
- ok   F stereo half left (balance -0.5), right, t 0.75 to 2.00: peak median 0.1531, expected 0.1531 +- 0.0146 (5 lines)
- ok   F stereo half left (balance -0.5), right, t 0.75 to 2.00: rms median 0.1082, expected 0.1083 +- 0.0132
- ok   log: Started parallel action 'F stereo left' 3.05 s after 'F stereo half left' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   F stereo left (balance -1), left, t 0.75 to 2.00: peak median 0.5000, expected 0.5000 +- 0.0250 (5 lines)
- ok   F stereo left (balance -1), left, t 0.75 to 2.00: rms median 0.3535, expected 0.3536 +- 0.0206
- ok   F stereo left (balance -1), right, t 0.75 to 2.00: peak median 0.0000, expected 0.0000 +- 0.0100 (5 lines)
- ok   log: Started parallel action 'F stereo right' 3.07 s after 'F stereo left' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   F stereo right (balance 1), left, t 0.75 to 2.00: peak median 0.0000, expected 0.0000 +- 0.0100 (4 lines)
- ok   F stereo right (balance 1), right, t 0.75 to 2.00: peak median 0.2500, expected 0.2500 +- 0.0175 (4 lines)
- ok   F stereo right (balance 1), right, t 0.75 to 2.00: rms median 0.1768, expected 0.1768 +- 0.0153
- ok   end of the chain ('F stereo right', 2.5 s): the last line before the next start is silent at t 2.80 s (expected silent at 2.25 to 4.00)
- info: offset tF1 to the first level: 0.41 s
- info: left output at balance -1 0.5000, at balance 0 0.5000: the file's right channel is dropped, not moved to the left

## S18 Output: item volume and balance of a mono file (G)

- ok   log: Started main action 'G volume 0.8' 0.81 s after the press (at most 10)
- ok   G volume 0.8 (volume 0.8, balance 0), left, t 0.75 to 2.00: peak median 0.4000, expected 0.4000 +- 0.0220 (4 lines)
- ok   G volume 0.8 (volume 0.8, balance 0), left, t 0.75 to 2.00: rms median 0.2829, expected 0.2828 +- 0.0185
- ok   G volume 0.8 (volume 0.8, balance 0), right, t 0.75 to 2.00: peak median 0.4000, expected 0.4000 +- 0.0220 (4 lines)
- ok   G volume 0.8 (volume 0.8, balance 0), right, t 0.75 to 2.00: rms median 0.2829, expected 0.2828 +- 0.0185
- ok   log: Started parallel action 'G volume 0.2' 3.24 s after 'G volume 0.8' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   G volume 0.2 (volume 0.2, balance 0), left, t 0.75 to 2.00: peak median 0.1000, expected 0.1000 +- 0.0130 (5 lines)
- ok   G volume 0.2 (volume 0.2, balance 0), left, t 0.75 to 2.00: rms median 0.0707, expected 0.0707 +- 0.0121
- ok   G volume 0.2 (volume 0.2, balance 0), right, t 0.75 to 2.00: peak median 0.1000, expected 0.1000 +- 0.0130 (5 lines)
- ok   G volume 0.2 (volume 0.2, balance 0), right, t 0.75 to 2.00: rms median 0.0707, expected 0.0707 +- 0.0121
- ok   log: Started parallel action 'G half left' 3.07 s after 'G volume 0.2' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   G half left (balance -0.5), left, t 0.75 to 2.00: peak median 0.5303, expected 0.5303 +- 0.0259 (5 lines)
- ok   G half left (balance -0.5), left, t 0.75 to 2.00: rms median 0.3750, expected 0.3750 +- 0.0213
- ok   G half left (balance -0.5), right, t 0.75 to 2.00: peak median 0.3062, expected 0.3062 +- 0.0192 (5 lines)
- ok   G half left (balance -0.5), right, t 0.75 to 2.00: rms median 0.2165, expected 0.2165 +- 0.0165
- ok   log: Started parallel action 'G half right' 3.08 s after 'G half left' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   G half right (balance 0.5), left, t 0.75 to 2.00: peak median 0.3062, expected 0.3062 +- 0.0192 (5 lines)
- ok   G half right (balance 0.5), left, t 0.75 to 2.00: rms median 0.2165, expected 0.2165 +- 0.0165
- ok   G half right (balance 0.5), right, t 0.75 to 2.00: peak median 0.5303, expected 0.5303 +- 0.0259 (5 lines)
- ok   G half right (balance 0.5), right, t 0.75 to 2.00: rms median 0.3750, expected 0.3750 +- 0.0213
- ok   log: Started parallel action 'G left' 3.07 s after 'G half right' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   G left (balance -1), left, t 0.75 to 2.00: peak median 0.5000, expected 0.5000 +- 0.0250 (4 lines)
- ok   G left (balance -1), left, t 0.75 to 2.00: rms median 0.3536, expected 0.3536 +- 0.0206
- ok   G left (balance -1), right, t 0.75 to 2.00: peak median 0.0000, expected 0.0000 +- 0.0100 (4 lines)
- ok   log: Started parallel action 'G right' 3.06 s after 'G left' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   G right (balance 1), left, t 0.75 to 2.00: peak median 0.0000, expected 0.0000 +- 0.0100 (5 lines)
- ok   G right (balance 1), right, t 0.75 to 2.00: peak median 0.5000, expected 0.5000 +- 0.0250 (5 lines)
- ok   G right (balance 1), right, t 0.75 to 2.00: rms median 0.3534, expected 0.3536 +- 0.0206
- ok   end of the chain ('G right', 2.5 s): the last line before the next start is silent at t 2.90 s (expected silent at 2.25 to 4.00)
- info: offset tG1 to the first level: 0.15 s

## S19 Output: 3D positions (H)

- ok   log: Started main action 'H at left output' 0.83 s after the press (at most 10)
- ok   H at left output (3D (-1, 0, 0)), left, t 0.75 to 2.00: peak median 0.7071, expected 0.7071 +- 0.0312 (5 lines)
- ok   H at left output (3D (-1, 0, 0)), left, t 0.75 to 2.00: rms median 0.4997, expected 0.5000 +- 0.0250
- ok   H at left output (3D (-1, 0, 0)), right, t 0.75 to 2.00: peak median 0.0070, expected 0.0070 +- 0.0102 (5 lines)
- ok   H at left output (3D (-1, 0, 0)), right, t 0.75 to 2.00: rms median 0.0050, expected 0.0049 +- 0.0101
- ok   log: Started parallel action 'H front right' 3.29 s after 'H at left output' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   H front right (3D (0.5, 1, 0)), left, t 0.75 to 2.00: peak median 0.2581, expected 0.2581 +- 0.0177 (4 lines)
- ok   H front right (3D (0.5, 1, 0)), left, t 0.75 to 2.00: rms median 0.1825, expected 0.1825 +- 0.0155
- ok   H front right (3D (0.5, 1, 0)), right, t 0.75 to 2.00: peak median 0.6583, expected 0.6583 +- 0.0297 (4 lines)
- ok   H front right (3D (0.5, 1, 0)), right, t 0.75 to 2.00: rms median 0.4655, expected 0.4655 +- 0.0240
- ok   log: Started parallel action 'H centre' 3.06 s after 'H front right' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   H centre (3D (0, 0, 0)), left, t 0.75 to 2.00: peak median 0.5000, expected 0.5000 +- 0.0250 (5 lines)
- ok   H centre (3D (0, 0, 0)), left, t 0.75 to 2.00: rms median 0.3534, expected 0.3536 +- 0.0206
- ok   H centre (3D (0, 0, 0)), right, t 0.75 to 2.00: peak median 0.5000, expected 0.5000 +- 0.0250 (5 lines)
- ok   H centre (3D (0, 0, 0)), right, t 0.75 to 2.00: rms median 0.3534, expected 0.3536 +- 0.0206
- ok   end of the chain ('H centre', 2.5 s): the last line before the next start is silent at t 2.87 s (expected silent at 2.25 to 4.00)
- ok   centre left 0.5000 is -3.01 dB against 0.7071 at the left output (expected -3.01 dB, ratio 0.707 +- 0.05)
- ok   centre right 0.5000 is -3.01 dB against 0.7071 at the left output (expected -3.01 dB, ratio 0.707 +- 0.05)
- ok   front right 0.6583 is -0.62 dB against 0.7071 at the left output (expected -0.62 dB, ratio 0.931 +- 0.05)
- info: offset tH1 to the first level: 0.28 s

## S20 Output: pause and resume of a main with a parallel (I)

- ok   log: Started main action 'I main' 0.60 s after the press (at most 10)
- ok   tIp - tI = 0.96 s (expected 1.0 +- 0.5)
- ok   log: 'Playback paused: 2 action(s).' (found 'Playback paused: 2 action(s).')
- ok   "Resume playback" enabled while paused
- ok   I parallel before the pause, left, t 0.75 to 3.32: peak median 0.5000, expected 0.5000 +- 0.0250 (10 lines)
- ok   I main before the pause, right, t 0.75 to 3.32: peak median 0.5000, expected 0.5000 +- 0.0250 (10 lines)
- ok   a silent line within 1 s after the pause log line (tPause + 0.52 s)
- ok   no line with sound after it until the resume log line, 2.64 s later (0 found)
- ok   log: 'Playback resumed: 2 action(s).' (found 'Playback resumed: 2 action(s).')
- ok   I after the resume: sound without a break from + 0.25 to + 8.87 s after the resume line (32 lines)
- ok   I parallel after the resume, left, t 0.75 to 5.12: peak median 0.5000, expected 0.5000 +- 0.0250 (16 lines)
- ok   I main after the resume, before its step, right, t 0.75 to 5.12: peak median 0.5000, expected 0.5000 +- 0.0250 (16 lines)
- ok   I main after its step, right, t 6.37 to 9.12: peak median 0.2500, expected 0.2500 +- 0.0175 (10 lines)
- ok   I main's step (right peak below 0.375) at tResume + 6.02 s: expected 5.62 -0.75/+1.5 (it went on where it stopped; a restart would give 10.00)
- ok   I parallel's end (left peak at most 0.01) at tResume + 6.82 s: expected 6.58 -0.75/+1.5 (it went on where it stopped; a restart would give 10.00)
- ok   end of I main: the last line is silent at tResume + 9.96 s (expected silent at 9.62 -0.75/+1.5; a restart would end at 14.00)
- info: played before the pause (log times): I main 4.38 s, I parallel 3.42 s; paused 3.16 s; pause press took 0.87 s, resume press 0.65 s
- info: offset tResume to the first level: 0.22 s

## S21 Output: fixed to channels, a stereo file in 3D (K)

- ok   log: Started main action 'K fixed mono' 0.57 s after the press (at most 10)
- ok   K fixed mono (fixed to channels, stored balance -1, a panning effect), left, t 0.75 to 2.00: peak median 0.5000, expected 0.5000 +- 0.0250 (5 lines)
- ok   K fixed mono (fixed to channels, stored balance -1, a panning effect), left, t 0.75 to 2.00: rms median 0.3535, expected 0.3536 +- 0.0206
- ok   K fixed mono (fixed to channels, stored balance -1, a panning effect), right, t 0.75 to 2.00: peak median 0.5000, expected 0.5000 +- 0.0250 (5 lines)
- ok   K fixed mono (fixed to channels, stored balance -1, a panning effect), right, t 0.75 to 2.00: rms median 0.3535, expected 0.3536 +- 0.0206
- ok   log: Started parallel action 'K fixed stereo' 3.15 s after 'K fixed mono' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   K fixed stereo (stereo, fixed to channels, stored balance 1), left, t 0.75 to 2.00: peak median 0.5000, expected 0.5000 +- 0.0250 (5 lines)
- ok   K fixed stereo (stereo, fixed to channels, stored balance 1), left, t 0.75 to 2.00: rms median 0.3536, expected 0.3536 +- 0.0206
- ok   K fixed stereo (stereo, fixed to channels, stored balance 1), right, t 0.75 to 2.00: peak median 0.2500, expected 0.2500 +- 0.0175 (5 lines)
- ok   K fixed stereo (stereo, fixed to channels, stored balance 1), right, t 0.75 to 2.00: rms median 0.1768, expected 0.1768 +- 0.0153
- ok   log: Started parallel action 'K stereo 3D left front' 3.08 s after 'K fixed stereo' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   K stereo 3D left front (stereo, 3D (-0.5, 0.5, 0)), left, t 0.75 to 2.00: peak median 0.7244, expected 0.7244 +- 0.0317 (5 lines)
- ok   K stereo 3D left front (stereo, 3D (-0.5, 0.5, 0)), left, t 0.75 to 2.00: rms median 0.3865, expected 0.3866 +- 0.0216
- ok   K stereo 3D left front (stereo, 3D (-0.5, 0.5, 0)), right, t 0.75 to 2.00: peak median 0.1568, expected 0.1568 +- 0.0147 (5 lines)
- ok   K stereo 3D left front (stereo, 3D (-0.5, 0.5, 0)), right, t 0.75 to 2.00: rms median 0.0827, expected 0.0826 +- 0.0125
- ok   log: Started parallel action 'K stereo 3D front' 3.06 s after 'K stereo 3D left front' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   K stereo 3D front (stereo, 3D (0, 1, 0)), left, t 0.75 to 2.00: peak median 0.5568, expected 0.5569 +- 0.0267 (4 lines)
- ok   K stereo 3D front (stereo, 3D (0, 1, 0)), left, t 0.75 to 2.00: rms median 0.3150, expected 0.3150 +- 0.0195
- ok   K stereo 3D front (stereo, 3D (0, 1, 0)), right, t 0.75 to 2.00: peak median 0.4750, expected 0.4751 +- 0.0243 (4 lines)
- ok   K stereo 3D front (stereo, 3D (0, 1, 0)), right, t 0.75 to 2.00: rms median 0.2388, expected 0.2388 +- 0.0172
- ok   end of the chain ('K stereo 3D front', 2.5 s): the last line before the next start is silent at t 2.79 s (expected silent at 2.25 to 4.00)
- ok   K fixed mono under the panning effect, left, t 0.75 to 2.25: every peak in 0.4750 to 0.5250 (6 lines, min 0.5000, max 0.5000)
- ok   K fixed mono under the panning effect, right, t 0.75 to 2.25: every peak in 0.4750 to 0.5250 (6 lines, min 0.5000, max 0.5000)
- info: offset tK1 to the first level: 0.37 s

## S22 Output: cross-fade started before the end (L)

- ok   log: Started main action 'L fading out' 0.58 s after the press (at most 10)
- ok   log: Started main action 'L fading in' 4.96 s after 'L fading out' (15 - 10 s plus the sound's delay: 4.75 to 6.0)
- ok   L fading out alone, left, t 0.75 to 4.46: peak median 0.5000, expected 0.5000 +- 0.0250 (14 lines)
- ok   L fading out alone, left, t 0.75 to 4.46: rms median 0.3535, expected 0.3536 +- 0.0206
- ok   L fading out alone, right, t 0.75 to 4.46: peak median 0.0000, expected 0.0000 +- 0.0100 (14 lines)
- ok   cross-fade: left + right 0.5 +- 0.05 on every line (33 lines, 0.5112 to 0.5280)
- ok   cross-fade, L fading out, left: falling 0.5000 to 0.0000, 30 line(s) between, in order (0.4625 0.4494 0.4399 0.4250 0.4118 0.3987 0.3575 0.3537 0.3349 0.3200 0.3068 0.2975 0.2843 0.2675 0.2562 0.2506 0.2300 0.2150 0.2018 0.1887 0.1793 0.1625 0.1512 0.1419 0.1287 0.1099 0.0950 0.0912 0.0725 0.0593)
- ok   cross-fade, L fading in, right: rising 0.0000 to 0.5000, 33 line(s) between, in order (0.0225 0.0356 0.0450 0.0600 0.0731 0.0862 0.0956 0.1125 0.1237 0.1575 0.1706 0.1800 0.1950 0.2100 0.2212 0.2400 0.2437 0.2625 0.2756 0.2925 0.3000 0.3150 0.3262 0.3450 0.3487 0.3675 0.3825 0.3862 0.4050 0.4181 0.4350 0.4425 0.4556)
- ok   end of the cross-fade (left at most 0.01) at tResume1 + 7.39 s: expected 7.23 -0.75/+1.5 (a restart would give 10.00)
- ok   L fading in alone after the cross-fade, right, t 0.75 to 2.00: peak median 0.5000, expected 0.5000 +- 0.0250 (5 lines)
- ok   L fading in alone after the cross-fade, right, t 0.75 to 2.00: rms median 0.3536, expected 0.3536 +- 0.0206
- ok   L fading in alone after the cross-fade, left, t 0.75 to 2.00: peak median 0.0000, expected 0.0000 +- 0.0100 (5 lines)
- info: cross-fade paused at 2.77 s of 10; offset tL1 to the first level: 0.26 s

## S23 Output: pause during the cross-fade (L)

- ok   "Resume playback" enabled while paused
- ok   pause in the cross-fade: a silent line within 1 s after the pause log line (+ 0.40 s)
- ok   pause in the cross-fade: no line with sound after it for 2.80 s, until the next log line (0 found)
- ok   left went on where it stood: 0.3893 before the pause, 0.3780 after the resume, + 0.08 s (+- 0.04; a restart: 0.5000)
- ok   right went on where it stood: 0.1331 before the pause, 0.1425 after the resume, + 0.08 s (+- 0.04; a restart: 0.0000)
- ok   cross-fade after the resume: sound without a break from + 0.25 to + 6.73 s after the resume line (25 lines)
- info: paused 2.77 s into the cross-fade, for 3.21 s; pause press took 0.76 s; Playback paused: 4 action(s). / Playback resumed: 4 action(s).

## S24 Output: a main start ends a pause (L, M)

- ok   log: Started main action 'M main' 0.83 s after the press, during the pause (at most 10)
- ok   log: 'Paused action 'L fading in' stopped: a main start ended the pause.'
- ok   pause after the cross-fade: a silent line within 1 s after the pause log line (+ 0.61 s)
- ok   pause after the cross-fade: no line with sound after it for 1.24 s, until the next log line (0 found)
- ok   "Resume playback" not enabled after the main start
- ok   M main plays, left, t 0.75 to 1.75: peak median 0.5000, expected 0.5000 +- 0.0250 (4 lines)
- ok   M main plays, left, t 0.75 to 1.75: rms median 0.3535, expected 0.3536 +- 0.0206
- ok   L fading in stays stopped, right, t 0.75 to 4.07: every peak in 0.0000 to 0.0100 (13 lines, min 0.0000, max 0.0000)

## S25 Output: pause during a volume effect (M)

- ok   M fade before the pause, left: falling 0.5000 to 0.1250, 4 line(s) between, in order (0.4724 0.4646 0.4536 0.4396)
- ok   pause in the volume effect: a silent line within 1 s after the pause log line (+ 0.58 s)
- ok   pause in the volume effect: no line with sound after it for 2.58 s, until the next log line (0 found)
- ok   left went on where it stood: 0.4211 before the pause, 0.4203 after the resume, + 0.28 s (+- 0.03; a restart: 0.5000)
- ok   M main after the resume: sound without a break from + 0.25 to + 8.59 s after the resume line (33 lines)
- ok   M fade after the resume, left: falling 0.5000 to 0.1250, 25 line(s) between, in order (0.4146 0.4036 0.3958 0.3848 0.3708 0.3614 0.3536 0.3427 0.3271 0.3208 0.3114 0.2958 0.2849 0.2770 0.2646 0.2536 0.2426 0.2349 0.2208 0.2114 0.2036 0.1927 0.1771 0.1661 0.1583)
- ok   M fade at 0.125 at tResume3 + 7.28 s: expected 6.84 -0.75/+1.5 (a restart would give 11.00)
- ok   M main at 0.25 after the fall, left, t 7.59 to 8.59: peak median 0.1250, expected 0.1250 +- 0.0138 (4 lines)
- ok   M main at 0.25 after the fall, left, t 7.59 to 8.59: rms median 0.0884, expected 0.0884 +- 0.0127
- ok   M main hard left, right, t 0.75 to 15.91: every peak in 0.0000 to 0.0100 (48 lines, min 0.0000, max 0.0000)
- info: paused 4.17 s after the start of 'M main' (the fall: 2 to 11 s), for 3.16 s; Playback paused: 2 action(s). / Playback resumed: 2 action(s).

## S26 Output: four outputs, output volume and delay (P)

- ok   log: Loaded playlist '...Output levels 3.tpl', 12 items. at 01:22:18.418
- ok   first level line after the load (after the first press) lists 1 'Front left'; 2 'Front right'; 3 'Back left'; 4 'Back right'
- ok   log: Started main action 'P balance 0' 0.50 s after the press (at most 10)
- ok   P balance 0 (balance 0), front left, t 0.75 to 2.00: peak median 0.5000, expected 0.5000 +- 0.0250 (5 lines)
- ok   P balance 0 (balance 0), front left, t 0.75 to 2.00: rms median 0.3534, expected 0.3536 +- 0.0206
- ok   P balance 0 (balance 0), front right, t 0.75 to 2.00: peak median 0.5000, expected 0.5000 +- 0.0250 (5 lines)
- ok   P balance 0 (balance 0), front right, t 0.75 to 2.00: rms median 0.3534, expected 0.3536 +- 0.0206
- ok   P balance 0 (balance 0), back left, t 0.75 to 2.00: peak median 0.2500, expected 0.2500 +- 0.0175 (5 lines)
- ok   P balance 0 (balance 0), back left, t 0.75 to 2.00: rms median 0.1767, expected 0.1768 +- 0.0153
- ok   P balance 0 (balance 0), back right, t 1.25 to 2.50: peak median 0.5000, expected 0.5000 +- 0.0250 (5 lines)
- ok   P balance 0 (balance 0), back right, t 1.25 to 2.50: rms median 0.3534, expected 0.3536 +- 0.0206
- ok   log: Started parallel action 'P balance -1' 3.73 s after 'P balance 0' (3.0 plus the sound's delay: 2.75 to 5.00, the first start after the load)
- ok   P balance -1 (balance -1), front left, t 0.75 to 2.00: peak median 0.5000, expected 0.5000 +- 0.0250 (4 lines)
- ok   P balance -1 (balance -1), front left, t 0.75 to 2.00: rms median 0.3535, expected 0.3536 +- 0.0206
- ok   P balance -1 (balance -1), front right, t 0.75 to 2.00: peak median 0.0000, expected 0.0000 +- 0.0100 (4 lines)
- ok   P balance -1 (balance -1), back left, t 0.75 to 2.00: peak median 0.2500, expected 0.2500 +- 0.0175 (4 lines)
- ok   P balance -1 (balance -1), back left, t 0.75 to 2.00: rms median 0.1768, expected 0.1768 +- 0.0153
- ok   P balance -1 (balance -1), back right, t 1.25 to 2.50: peak median 0.0000, expected 0.0000 +- 0.0100 (4 lines)
- ok   P1 back left 0.2500 is 0.50 of the front left 0.5000 (output volume 0.5: 0.5 +- 0.03)
- ok   P2 back left 0.2500 is 0.50 of the front left 0.5000 (output volume 0.5: 0.5 +- 0.03)
- ok   back right starts 0.27 s after the front right (delay 0.5 s, lines 0.25 s apart: 0.25 to 0.8)
- ok   back right ends 0.51 s after the front right (0.25 to 0.8)
- info: offset tP1 to the first level: 0.34 s
- info: phase (ReversedPhase) is not judged: the meter takes |sample| and squares, the same for either phase

## S27 Output: a stereo file on four outputs, a link taking both channels (P)

- ok   log: Started parallel action 'P stereo balance 0' 3.07 s after 'P balance -1' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   P stereo balance 0 (stereo, balance 0), front left, t 0.75 to 2.00: peak median 0.5000, expected 0.5000 +- 0.0250 (5 lines)
- ok   P stereo balance 0 (stereo, balance 0), front left, t 0.75 to 2.00: rms median 0.3535, expected 0.3536 +- 0.0206
- ok   P stereo balance 0 (stereo, balance 0), front right, t 0.75 to 2.00: peak median 0.2500, expected 0.2500 +- 0.0175 (5 lines)
- ok   P stereo balance 0 (stereo, balance 0), front right, t 0.75 to 2.00: rms median 0.1768, expected 0.1768 +- 0.0153
- ok   P stereo balance 0 (stereo, balance 0), back left, t 0.75 to 2.00: peak median 0.2500, expected 0.2500 +- 0.0175 (5 lines)
- ok   P stereo balance 0 (stereo, balance 0), back left, t 0.75 to 2.00: rms median 0.1767, expected 0.1768 +- 0.0153
- ok   P stereo balance 0 (stereo, balance 0), back right, t 1.25 to 2.50: peak median 0.5303, expected 0.5303 +- 0.0259 (5 lines)
- ok   P stereo balance 0 (stereo, balance 0), back right, t 1.25 to 2.50: rms median 0.2796, expected 0.2795 +- 0.0184
- ok   log: Started parallel action 'P stereo 3D back' 3.06 s after 'P stereo balance 0' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   P stereo 3D back (stereo, 3D (0, -1, 0)), front left, t 0.75 to 2.00: peak median 0.0897, expected 0.0897 +- 0.0127 (5 lines)
- ok   P stereo 3D back (stereo, 3D (0, -1, 0)), front left, t 0.75 to 2.00: rms median 0.0486, expected 0.0486 +- 0.0115
- ok   P stereo 3D back (stereo, 3D (0, -1, 0)), front right, t 0.75 to 2.00: peak median 0.0841, expected 0.0841 +- 0.0125 (5 lines)
- ok   P stereo 3D back (stereo, 3D (0, -1, 0)), front right, t 0.75 to 2.00: rms median 0.0433, expected 0.0433 +- 0.0113
- ok   P stereo 3D back (stereo, 3D (0, -1, 0)), back left, t 0.75 to 2.00: peak median 0.2746, expected 0.2746 +- 0.0182 (5 lines)
- ok   P stereo 3D back (stereo, 3D (0, -1, 0)), back left, t 0.75 to 2.00: rms median 0.1655, expected 0.1655 +- 0.0150
- ok   P stereo 3D back (stereo, 3D (0, -1, 0)), back right, t 1.25 to 2.50: peak median 0.4093, expected 0.4093 +- 0.0223 (4 lines)
- ok   P stereo 3D back (stereo, 3D (0, -1, 0)), back right, t 1.25 to 2.50: rms median 0.2062, expected 0.2062 +- 0.0162

## S28 Output: 3D with four outputs, in Y and Z (P)

- ok   log: Started parallel action 'P 3D centre' 3.08 s after 'P stereo 3D back' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   P 3D centre (3D (0, 0, 0)), front left, t 0.75 to 2.00: peak median 0.3535, expected 0.3536 +- 0.0206 (4 lines)
- ok   P 3D centre (3D (0, 0, 0)), front left, t 0.75 to 2.00: rms median 0.2500, expected 0.2500 +- 0.0175
- ok   P 3D centre (3D (0, 0, 0)), front right, t 0.75 to 2.00: peak median 0.3535, expected 0.3536 +- 0.0206 (4 lines)
- ok   P 3D centre (3D (0, 0, 0)), front right, t 0.75 to 2.00: rms median 0.2500, expected 0.2500 +- 0.0175
- ok   P 3D centre (3D (0, 0, 0)), back left, t 0.75 to 2.00: peak median 0.1768, expected 0.1768 +- 0.0153 (4 lines)
- ok   P 3D centre (3D (0, 0, 0)), back left, t 0.75 to 2.00: rms median 0.1250, expected 0.1250 +- 0.0138
- ok   P 3D centre (3D (0, 0, 0)), back right, t 1.25 to 2.50: peak median 0.3535, expected 0.3536 +- 0.0206 (5 lines)
- ok   P 3D centre (3D (0, 0, 0)), back right, t 1.25 to 2.50: rms median 0.2499, expected 0.2500 +- 0.0175
- ok   log: Started parallel action 'P 3D front' 3.06 s after 'P 3D centre' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   P 3D front (3D (0, 1, 0)), front left, t 0.75 to 2.00: peak median 0.4891, expected 0.4891 +- 0.0247 (5 lines)
- ok   P 3D front (3D (0, 1, 0)), front left, t 0.75 to 2.00: rms median 0.3458, expected 0.3458 +- 0.0204
- ok   P 3D front (3D (0, 1, 0)), front right, t 0.75 to 2.00: peak median 0.4891, expected 0.4891 +- 0.0247 (5 lines)
- ok   P 3D front (3D (0, 1, 0)), front right, t 0.75 to 2.00: rms median 0.3458, expected 0.3458 +- 0.0204
- ok   P 3D front (3D (0, 1, 0)), back left, t 0.75 to 2.00: peak median 0.0520, expected 0.0520 +- 0.0116 (5 lines)
- ok   P 3D front (3D (0, 1, 0)), back left, t 0.75 to 2.00: rms median 0.0367, expected 0.0368 +- 0.0111
- ok   P 3D front (3D (0, 1, 0)), back right, t 1.25 to 2.50: peak median 0.1040, expected 0.1040 +- 0.0131 (5 lines)
- ok   P 3D front (3D (0, 1, 0)), back right, t 1.25 to 2.50: rms median 0.0735, expected 0.0735 +- 0.0122
- ok   log: Started parallel action 'P 3D left wall' 3.08 s after 'P 3D front' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   P 3D left wall (3D (-1, 0, 0)), front left, t 0.75 to 2.00: peak median 0.4891, expected 0.4891 +- 0.0247 (5 lines)
- ok   P 3D left wall (3D (-1, 0, 0)), front left, t 0.75 to 2.00: rms median 0.3458, expected 0.3458 +- 0.0204
- ok   P 3D left wall (3D (-1, 0, 0)), front right, t 0.75 to 2.00: peak median 0.1040, expected 0.1040 +- 0.0131 (5 lines)
- ok   P 3D left wall (3D (-1, 0, 0)), front right, t 0.75 to 2.00: rms median 0.0735, expected 0.0735 +- 0.0122
- ok   P 3D left wall (3D (-1, 0, 0)), back left, t 0.75 to 2.00: peak median 0.2445, expected 0.2445 +- 0.0173 (5 lines)
- ok   P 3D left wall (3D (-1, 0, 0)), back left, t 0.75 to 2.00: rms median 0.1729, expected 0.1729 +- 0.0152
- ok   P 3D left wall (3D (-1, 0, 0)), back right, t 1.25 to 2.50: peak median 0.1040, expected 0.1040 +- 0.0131 (5 lines)
- ok   P 3D left wall (3D (-1, 0, 0)), back right, t 1.25 to 2.50: rms median 0.0735, expected 0.0735 +- 0.0122
- ok   log: Started parallel action 'P 3D above front left' 3.07 s after 'P 3D left wall' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   P 3D above front left (3D (-1, 1, 1)), front left, t 0.75 to 2.00: peak median 0.6728, expected 0.6728 +- 0.0302 (4 lines)
- ok   P 3D above front left (3D (-1, 1, 1)), front left, t 0.75 to 2.00: rms median 0.4757, expected 0.4757 +- 0.0243
- ok   P 3D above front left (3D (-1, 1, 1)), front right, t 0.75 to 2.00: peak median 0.1430, expected 0.1430 +- 0.0143 (4 lines)
- ok   P 3D above front left (3D (-1, 1, 1)), front right, t 0.75 to 2.00: rms median 0.1012, expected 0.1011 +- 0.0130
- ok   P 3D above front left (3D (-1, 1, 1)), back left, t 0.75 to 2.00: peak median 0.0715, expected 0.0715 +- 0.0121 (4 lines)
- ok   P 3D above front left (3D (-1, 1, 1)), back left, t 0.75 to 2.00: rms median 0.0506, expected 0.0506 +- 0.0115
- ok   P 3D above front left (3D (-1, 1, 1)), back right, t 1.25 to 2.50: peak median 0.0800, expected 0.0800 +- 0.0124 (4 lines)
- ok   P 3D above front left (3D (-1, 1, 1)), back right, t 1.25 to 2.50: rms median 0.0566, expected 0.0566 +- 0.0117
- info: distance-based panning: the centre (0, 0, 0) plays on all four outputs at 0.5 each (the back left at its output volume 0.5)

## S29 Output: sources outside the room (P)

- ok   log: Started parallel action 'P 3D outside front' 3.05 s after 'P 3D above front left' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   P 3D outside front (3D (0, 2, 0)), front left, t 0.75 to 2.00: peak median 0.2516, expected 0.2516 +- 0.0175 (5 lines)
- ok   P 3D outside front (3D (0, 2, 0)), front left, t 0.75 to 2.00: rms median 0.1780, expected 0.1779 +- 0.0153
- ok   P 3D outside front (3D (0, 2, 0)), front right, t 0.75 to 2.00: peak median 0.2516, expected 0.2516 +- 0.0175 (5 lines)
- ok   P 3D outside front (3D (0, 2, 0)), front right, t 0.75 to 2.00: rms median 0.1780, expected 0.1779 +- 0.0153
- ok   P 3D outside front (3D (0, 2, 0)), back left, t 0.75 to 2.00: peak median 0.0267, expected 0.0267 +- 0.0108 (5 lines)
- ok   P 3D outside front (3D (0, 2, 0)), back left, t 0.75 to 2.00: rms median 0.0189, expected 0.0189 +- 0.0106
- ok   P 3D outside front (3D (0, 2, 0)), back right, t 1.25 to 2.50: peak median 0.0535, expected 0.0535 +- 0.0116 (5 lines)
- ok   P 3D outside front (3D (0, 2, 0)), back right, t 1.25 to 2.50: rms median 0.0378, expected 0.0378 +- 0.0111
- ok   log: Started parallel action 'P 3D outside left' 3.07 s after 'P 3D outside front' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   P 3D outside left (3D (-2, 0, 0)), front left, t 0.75 to 2.00: peak median 0.2516, expected 0.2516 +- 0.0175 (5 lines)
- ok   P 3D outside left (3D (-2, 0, 0)), front left, t 0.75 to 2.00: rms median 0.1779, expected 0.1779 +- 0.0153
- ok   P 3D outside left (3D (-2, 0, 0)), front right, t 0.75 to 2.00: peak median 0.0535, expected 0.0535 +- 0.0116 (5 lines)
- ok   P 3D outside left (3D (-2, 0, 0)), front right, t 0.75 to 2.00: rms median 0.0378, expected 0.0378 +- 0.0111
- ok   P 3D outside left (3D (-2, 0, 0)), back left, t 0.75 to 2.00: peak median 0.1258, expected 0.1258 +- 0.0138 (5 lines)
- ok   P 3D outside left (3D (-2, 0, 0)), back left, t 0.75 to 2.00: rms median 0.0890, expected 0.0890 +- 0.0127
- ok   P 3D outside left (3D (-2, 0, 0)), back right, t 1.25 to 2.50: peak median 0.0535, expected 0.0535 +- 0.0116 (5 lines)
- ok   P 3D outside left (3D (-2, 0, 0)), back right, t 1.25 to 2.50: rms median 0.0378, expected 0.0378 +- 0.0111
- ok   end of the chain ('P 3D outside left', 2.5 s): the last line before the next start is silent at t 3.21 s (expected silent at 2.25 to 4.00)
- ok   front left (0, 2, 0) against (0, 1, 0): 0.2516 / 0.4891 = 0.51 (0.514 +- 0.05)
- ok   front left (-2, 0, 0) against (-1, 0, 0): 0.2516 / 0.4891 = 0.51 (0.514 +- 0.05)

## S30 Output: one output, mono and stereo (Q)

- ok   log: Loaded playlist '...Output levels 4.tpl', 6 items. at 01:23:00.863
- ok   first level line after the load (after the first press) lists 1 'Mono'
- ok   log: Started main action 'Q mono' 0.37 s after the press (at most 10)
- ok   Q mono (mono, balance 0), mono, t 0.75 to 2.00: peak median 0.7071, expected 0.7071 +- 0.0312 (4 lines)
- ok   Q mono (mono, balance 0), mono, t 0.75 to 2.00: rms median 0.5000, expected 0.5000 +- 0.0250
- ok   log: Started parallel action 'Q stereo' 3.21 s after 'Q mono' (3.0 plus the sound's delay: 2.75 to 5.00, the first start after the load)
- ok   Q stereo (stereo, balance 0), mono, t 0.75 to 2.00: peak median 0.7500, expected 0.7500 +- 0.0325 (5 lines)
- ok   Q stereo (stereo, balance 0), mono, t 0.75 to 2.00: rms median 0.3952, expected 0.3953 +- 0.0219
- ok   log: Started parallel action 'Q stereo balance -1' 3.06 s after 'Q stereo' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   Q stereo balance -1 (stereo, balance -1), mono, t 0.75 to 2.00: peak median 0.3750, expected 0.3750 +- 0.0213 (5 lines)
- ok   Q stereo balance -1 (stereo, balance -1), mono, t 0.75 to 2.00: rms median 0.1975, expected 0.1976 +- 0.0159
- ok   log: Started parallel action 'Q stereo 3D outside front' 3.06 s after 'Q stereo balance -1' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   Q stereo 3D outside front (stereo, 3D (0, 2, 0)), mono, t 0.75 to 2.00: peak median 0.3750, expected 0.3750 +- 0.0213 (5 lines)
- ok   Q stereo 3D outside front (stereo, 3D (0, 2, 0)), mono, t 0.75 to 2.00: rms median 0.1976, expected 0.1976 +- 0.0159
- ok   end of the chain ('Q stereo 3D outside front', 2.5 s): the last line before the next start is silent at t 2.68 s (expected silent at 2.25 to 4.00)
- ok   balance -1 on one output: 0.3750 / 0.7500 at balance 0 = 0.50 (by design 0.5 +- 0.05, -6 dB)
- info: offset tQ1 to the first level: 0.23 s

