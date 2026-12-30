# UI smoke tests, 2026-12-27 13:40

Build: NextPlayer.exe of 2026-12-27 13:23:33 (one entry per build the player started from), tree C:\Dev\next-player, branch feature/window-frame, HEAD 3d19e9a Playback without clicks: fades on pause, resume and stop, a blend at every start, device warm-up (plus its working tree; the example playlist as in HEAD of C:\Dev\next-player).
Run from the copy C:\Temp\next-player\run\Debug; playlist C:\Temp\next-player\output-smoke\round6\Examples\Playlists\All features example.tpl; S8: C:\Temp\next-player\output-smoke\round6\Examples\Playlists\Big Ben enabled.tpl; S9 to S16: C:\Temp\next-player\output-smoke\round6\output\Output levels.tpl with -Levels, level lines in C:\Temp\next-player\output-smoke\round6\levels.txt; S17 to S25: C:\Temp\next-player\output-smoke\round6\output\Output levels 2.tpl with -Levels, level lines in C:\Temp\next-player\output-smoke\round6\levels2.txt; S26 to S29: C:\Temp\next-player\output-smoke\round6\output\Output levels 3.tpl with -Levels, level lines in C:\Temp\next-player\output-smoke\round6\levels3.txt; S30: C:\Temp\next-player\output-smoke\round6\output\Output levels 4.tpl with -Levels, level lines in C:\Temp\next-player\output-smoke\round6\levels4.txt.
Windows 10.0.26300.0, PowerShell 7.6.11.

| Scenario | Result | Time |
|---|---|---|
| S1 Start and load the example playlist | PASS | 17.8 s |
| S2 Settings dialog: audio channels and output devices | PASS | 35.3 s |
| S3 About dialog | PASS | 4.5 s |
| S4 Print preview (ReportViewer) | PASS | 16.4 s |
| S5 Export dialog (counts only, nothing written) | PASS | 4 s |
| S6 Edit and automatic save (XML round trip) | PASS | 10.5 s |
| S7 Playback: next, pause, resume, next, reset (plays sound) | PASS | 27.6 s |
| S8 Triggered start: "Big Ben chime" at playlist clock 5 s (plays sound) | PASS | 24.8 s |
| S9 Output: silence before the start | PASS | 6.7 s |
| S10 Output: main playback (A main) | PASS | 4.4 s |
| S11 Output: parallel playback (A parallel, button 1) | PASS | 13.9 s |
| S12 Output: volume effect on the main (B) | PASS | 13 s |
| S13 Output: panning effect on the main (C) | PASS | 13.1 s |
| S14 Output: volume effect on the parallel (D) | PASS | 17.9 s |
| S15 Output: panning effect on the parallel (E) | PASS | 12.7 s |
| S16 Output: silence after "Reset the list" | PASS | 8.3 s |
| S17 Output: a stereo file at four balances (F) | PASS | 21.2 s |
| S18 Output: item volume and balance of a mono file (G) | PASS | 21.2 s |
| S19 Output: 3D positions (H) | PASS | 11.9 s |
| S20 Output: pause and resume of a main with a parallel (I) | PASS | 22.2 s |
| S21 Output: fixed to channels, a stereo file in 3D (K) | PASS | 14.7 s |
| S22 Output: cross-fade started before the end (L) | PASS | 24.7 s |
| S23 Output: pause during the cross-fade (L) | PASS | 15.2 s |
| S24 Output: a main start ends a pause (L, M) | PASS | 9.5 s |
| S25 Output: pause during a volume effect (M) | PASS | 20.4 s |
| S26 Output: four outputs, output volume and delay (P) | PASS | 15 s |
| S27 Output: a stereo file on four outputs, a link taking both channels (P) | PASS | 6.2 s |
| S28 Output: 3D with four outputs, in Y and Z (P) | PASS | 12.2 s |
| S29 Output: sources outside the room, current rule (P) | PASS | 6.3 s |
| S30 Output: one output, mono and stereo (Q) | PASS | 20.3 s |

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
- ok   message list starts with '--- Loading ...' (found '--- Loading C:\Temp\next-player\output-smoke\round6\Examples\Playlists\All features example.tpl')
- ok   no error in the message list ()
- info: cache size: 17716934 bytes
- info: messages: --- Loading C:\Temp\next-player\output-smoke\round6\Examples\Playlists\All features example.tpl / Voice recognition stopped. / Presentation is not opened.

## S2 Settings dialog: audio channels and output devices

- ok   no 'Use NAudio' check box: the output always goes through NAudio (check boxes: Update slides, Allow click on progress bar in playlist, Allow drag-and-drop on playlist)
- ok   environment selector shows 'Default' (found 'Default')
- ok   environment list holds the playlist environments (Headset, ...)
- ok   two physical channels with an interface selector (found 2)
- ok   both physical channels use Wave Out
- ok   interface kinds: ASIO: AsioAudioInterface, Direct Sound: DirectSoundAudioInterface, WASAPI: WasapiAudioInterface, Wave Out: WaveOutAudioInterface
- ok   device selector lists the Wave Out devices (found 3)
- ok   3 logical + 2 physical channels have a 'Test channel' button (found 5)
- ok   settings dialog closed
- info: Wave Out devices listed: 3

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
- ok   playing position advances (00:01,00:01 -> 00:03,00:03)
- ok   clock runs (4 s)
- ok   after pause: "Resume" enabled
- ok   after pause: clock stands (6 -> 6)
- ok   after pause: the paused position is shown and stands (00:06,00:06 -> 00:06,00:06)
- ok   after pause: Now panel still 'Flute music'
- ok   after resume: clock runs again (6 -> 9)
- ok   after next: Now panel 'Love letters'
- ok   log: "Started main action 'Love letters'"
- ok   disabled 'Big Ben chime' not started (clock at 13 s, its trigger at 5 s)
- ok   after reset: Now panel 'No action'
- ok   after reset: next action 'Flute music' (found 'Flute music')
- ok   after reset: clock 00:00:00 (0)
- ok   after reset: nothing plays

## S8 Triggered start: "Big Ben chime" at playlist clock 5 s (plays sound)

- ok   log: "Playlist started in waiting mode."
- ok   log: trigger of "Big Ben chime" activated at 5000 ms
- ok   log: "Started parallel action 'Big Ben chime...'"
- ok   Big Ben plays (position 00:01)
- ok   after reset: nothing plays
- info: S8 plays C:\Temp\next-player\output-smoke\round6\Examples\Playlists\Big Ben enabled.tpl, the copy with line 29 changed ('Big Ben chime, 5 sec after start' enabled), 22 items.

## S9 Output: silence before the start

- ok   log: 'Output levels are logged every 250 ms' at 13:42:25.966
- ok   first level line after the load (after the first press) lists 1 'Left'; 2 'Right'
- ok   every level line before the first press is silent (1 line(s))
- ok   no new line for 2 s after the first (0)
- ok   next action 'A main' (found 'A main')
- info: the first level line (13:42:29.838, 1 'Default device'; 2 'Default device') came before the playlist was loaded (13:42:30.611)

## S10 Output: main playback (A main)

- ok   log: Started main action 'A main' 2.35 s after the press (at most 10)
- ok   A main alone, left, t 0.75 to 3.87: peak median 0.2500, expected 0.2500 +- 0.0175 (12 lines)
- ok   A main alone, left, t 0.75 to 3.87: rms median 0.1768, expected 0.1768 +- 0.0153
- ok   A main alone, right, t 0.75 to 3.87: peak median 0.2500, expected 0.2500 +- 0.0175 (12 lines)
- ok   A main alone, right, t 0.75 to 3.87: rms median 0.1768, expected 0.1768 +- 0.0153
- info: offset tA to the first level: 0.35 s

## S11 Output: parallel playback (A parallel, button 1)

- ok   log: Started parallel action 'A parallel' 2.37 s after the press (at most 10), tA + 4.37 s
- ok   A parallel plays, left, t 0.75 to 1.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   A parallel plays, right, t 0.75 to 1.50: peak median 0.2500, expected 0.2500 +- 0.0175 (3 lines)
- ok   A parallel ended, left, t 2.75 to 10.13: peak median 0.2500, expected 0.2500 +- 0.0175 (29 lines)
- ok   A parallel ended, left, t 2.75 to 10.13: rms median 0.1768, expected 0.1768 +- 0.0153
- ok   A parallel ended, right, t 2.75 to 10.13: peak median 0.2500, expected 0.2500 +- 0.0175 (29 lines)
- ok   A parallel ended, right, t 2.75 to 10.13: rms median 0.1768, expected 0.1768 +- 0.0153
- ok   end of A: the last line before the next start is silent at t 15.19 s (expected silent at 14.75 to 16.50)
- ok   after A: next action 'B main' (found 'B main')
- info: offset tAp to the first line with the parallel (left above 0.3): 0.19 s

## S12 Output: volume effect on the main (B)

- ok   B volume 1, left, t 0.75 to 1.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   B volume 1, left, t 0.75 to 1.50: rms median 0.3536, expected 0.3536 +- 0.0206
- ok   B falling, left, t 2.00 to 4.50: falling ramp 0.5000 to 0.1250, 7 line(s) between, in order (0.4527 0.3967 0.3125 0.2562 0.2561 0.1719 0.1437)
- ok   B volume 0.25, left, t 4.75 to 5.50: peak median 0.1250, expected 0.1250 +- 0.0138 (3 lines)
- ok   B volume 0.25, left, t 4.75 to 5.50: rms median 0.0883, expected 0.0884 +- 0.0127
- ok   B rising, left, t 6.00 to 8.50: rising ramp 0.1250 to 0.5000, 7 line(s) between, in order (0.1809 0.2373 0.2656 0.3219 0.3498 0.4062 0.4625)
- ok   B volume 1 again, left, t 8.75 to 9.50: peak median 0.5000, expected 0.5000 +- 0.0250 (2 lines)
- ok   B volume 1 again, left, t 8.75 to 9.50: rms median 0.3535, expected 0.3536 +- 0.0206
- ok   B volume 1, right, t 0.75 to 1.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   B volume 1, right, t 0.75 to 1.50: rms median 0.3536, expected 0.3536 +- 0.0206
- ok   B falling, right, t 2.00 to 4.50: falling ramp 0.5000 to 0.1250, 7 line(s) between, in order (0.4527 0.3967 0.3125 0.2562 0.2561 0.1719 0.1437)
- ok   B volume 0.25, right, t 4.75 to 5.50: peak median 0.1250, expected 0.1250 +- 0.0138 (3 lines)
- ok   B volume 0.25, right, t 4.75 to 5.50: rms median 0.0883, expected 0.0884 +- 0.0127
- ok   B rising, right, t 6.00 to 8.50: rising ramp 0.1250 to 0.5000, 7 line(s) between, in order (0.1809 0.2373 0.2656 0.3219 0.3498 0.4062 0.4625)
- ok   B volume 1 again, right, t 8.75 to 9.50: peak median 0.5000, expected 0.5000 +- 0.0250 (2 lines)
- ok   B volume 1 again, right, t 8.75 to 9.50: rms median 0.3535, expected 0.3536 +- 0.0206
- ok   B: left and right equal on every line t 0.75 to 9.5, on the ramps within one effect step more (33 lines, 0 unequal, largest difference 0.0000)
- ok   end of B: the last line before the next start is silent at t 10.29 s (expected silent at 9.75 to 11.50)
- info: B line nearest t 3 s (volume 0.625: 0.3125): t 3.03 L 0.3967 R 0.3967
- info: B line nearest t 7 s (volume 0.625: 0.3125): t 6.94 L 0.2656 R 0.2656
- info: offset tB to the first level: 0.15 s

## S13 Output: panning effect on the main (C)

- ok   C hard left, left, t 0.75 to 1.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   C hard left, left, t 0.75 to 1.50: rms median 0.3535, expected 0.3536 +- 0.0206
- ok   C hard left, right, t 0.75 to 1.50: peak median 0.0000, expected 0.0000 +- 0.0100 (3 lines)
- ok   C to the centre, left, t 2.00 to 4.50: every peak in 0.4750 to 0.5560 (10 lines, min 0.5000, max 0.5297)
- ok   C to the centre, right, t 2.00 to 4.50: rising ramp 0.0000 to 0.5000, 7 line(s) between, in order (0.1731 0.1732 0.2746 0.3362 0.3661 0.4240 0.4528)
- ok   C centre, left, t 4.75 to 5.50: peak median 0.5000, expected 0.5000 +- 0.0250 (2 lines)
- ok   C centre, left, t 4.75 to 5.50: rms median 0.3535, expected 0.3536 +- 0.0206
- ok   C centre, right, t 4.75 to 5.50: peak median 0.5000, expected 0.5000 +- 0.0250 (2 lines)
- ok   C centre, right, t 4.75 to 5.50: rms median 0.3535, expected 0.3536 +- 0.0206
- ok   C to hard right, left, t 6.00 to 8.50: falling ramp 0.5000 to 0.0000, 7 line(s) between, in order (0.4717 0.4146 0.3856 0.3262 0.2646 0.2316 0.1603)
- ok   C to hard right, right, t 6.00 to 8.50: every peak in 0.4750 to 0.5560 (10 lines, min 0.5000, max 0.5300)
- ok   C hard right, left, t 8.75 to 9.50: peak median 0.0000, expected 0.0000 +- 0.0100 (3 lines)
- ok   C hard right, right, t 8.75 to 9.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   C hard right, right, t 8.75 to 9.50: rms median 0.3535, expected 0.3536 +- 0.0206
- ok   C start: right 0.0000 at most 2 % of left 0.5000
- ok   C middle: left 0.5000 and right 0.5000 equal within 5 %
- ok   C end: left 0.0000 at most 2 % of right 0.5000
- ok   end of C: the last line before the next start is silent at t 10.24 s (expected silent at 9.75 to 11.50)
- info: offset tC to the first level: 0.32 s

## S14 Output: volume effect on the parallel (D)

- ok   log: Trigger 'D parallel' activated at 13:43:20.928
- ok   tDp - tD = 2.01 s (expected 2.0 +- 0.5)
- ok   D main alone, left, t 0.75 to 1.51: peak median 0.0000, expected 0.0000 +- 0.0100 (3 lines)
- ok   D main alone, right, t 0.75 to 1.51: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   D main alone, right, t 0.75 to 1.51: rms median 0.3536, expected 0.3536 +- 0.0206
- ok   D parallel volume 1, left, t 0.75 to 1.50: peak median 0.5000, expected 0.5000 +- 0.0250 (2 lines)
- ok   D parallel falling, left, t 2.00 to 4.50: falling ramp 0.5000 to 0.1250, 6 line(s) between, in order (0.3969 0.3406 0.3123 0.2562 0.2281 0.1717)
- ok   D parallel volume 0.25, left, t 4.75 to 5.50: peak median 0.1250, expected 0.1250 +- 0.0138 (3 lines)
- ok   D parallel rising, left, t 6.00 to 8.50: rising ramp 0.1250 to 0.5000, 7 line(s) between, in order (0.1531 0.2374 0.2375 0.2937 0.3779 0.4062 0.4623)
- ok   D parallel volume 1 again, left, t 8.75 to 9.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   D parallel ended, left, t 10.75 to 12.49: peak median 0.0000, expected 0.0000 +- 0.0100 (6 lines)
- ok   D parallel ended, right, t 10.75 to 12.49: peak median 0.5000, expected 0.5000 +- 0.0250 (6 lines)
- ok   D parallel ended, right, t 10.75 to 12.49: rms median 0.3535, expected 0.3536 +- 0.0206
- ok   D main untouched by the effect, right, t 0.75 to 14.50: every peak in 0.4750 to 0.5250 (52 lines, min 0.5000, max 0.5000)
- ok   end of D: the last line before the next start is silent at t 15.10 s (expected silent at 14.75 to 16.50)
- info: offset tD to the first level: 0.12 s; tDp to the parallel (left above 0.01): 0.20 s

## S15 Output: panning effect on the parallel (E)

- ok   tEp - tE = 0.95 s (expected 1.0 +- 0.5)
- ok   no line above 0.01 from tE to tEp (the carrier is silence; 0 found)
- ok   E hard left, left, t 0.75 to 1.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   E hard left, right, t 0.75 to 1.50: peak median 0.0000, expected 0.0000 +- 0.0100 (3 lines)
- ok   E to the centre, left, t 2.00 to 4.50: every peak in 0.4750 to 0.5560 (9 lines, min 0.5000, max 0.5303)
- ok   E to the centre, right, t 2.00 to 4.50: rising ramp 0.0000 to 0.5000, 7 line(s) between, in order (0.0810 0.2091 0.2093 0.2751 0.3660 0.3953 0.4527)
- ok   E centre, left, t 4.75 to 5.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   E centre, right, t 4.75 to 5.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- ok   E to hard right, left, t 6.00 to 8.50: falling ramp 0.5000 to 0.0000, 8 line(s) between, in order (0.4718 0.4146 0.3857 0.3264 0.2958 0.2320 0.1974 0.1170)
- ok   E to hard right, right, t 6.00 to 8.50: every peak in 0.4750 to 0.5560 (10 lines, min 0.5000, max 0.5302)
- ok   E hard right, left, t 8.75 to 9.50: peak median 0.0000, expected 0.0000 +- 0.0100 (3 lines)
- ok   E hard right, right, t 8.75 to 9.50: peak median 0.5000, expected 0.5000 +- 0.0250 (3 lines)
- info: offset tEp to the first level: 0.12 s

## S16 Output: silence after "Reset the list"

- ok   reset pressed at tEp + 9.50 s (9.5 to 12)
- ok   a silent line within 1.5 s after the reset press returned (0.47 s; tR + 2.82 s)
- ok   no line after it until tEp + 16.5 s (0 found: the reset stopped the parallel)
- ok   Now panel 'No action' (found 'No action')
- ok   next action 'A main' (found 'A main')
- ok   no playing position on screen ()
- info: the reset press took 2.35 s (UI Automation)

## S17 Output: a stereo file at four balances (F)

- ok   log: Loaded playlist '...Output levels 2.tpl', 20 items. at 13:44:01.587
- ok   next action at the load 'F stereo centre' (found 'F stereo centre')
- ok   first level line after the load (after the first press) lists 1 'Left'; 2 'Right'
- ok   log: Started main action 'F stereo centre' 2.39 s after the press (at most 10)
- ok   F stereo centre (balance 0), left, t 0.75 to 2.00: peak median 0.5000, expected 0.5000 +- 0.0250 (5 lines)
- ok   F stereo centre (balance 0), left, t 0.75 to 2.00: rms median 0.3534, expected 0.3536 +- 0.0206
- ok   F stereo centre (balance 0), right, t 0.75 to 2.00: peak median 0.2500, expected 0.2500 +- 0.0175 (5 lines)
- ok   F stereo centre (balance 0), right, t 0.75 to 2.00: rms median 0.1768, expected 0.1768 +- 0.0153
- ok   log: Started parallel action 'F stereo half left' 3.21 s after 'F stereo centre' (3.0 plus the sound's delay: 2.75 to 5.00, the first start after the load)
- ok   F stereo half left (balance -0.5), left, t 0.75 to 2.00: peak median 0.5303, expected 0.5303 +- 0.0259 (4 lines)
- ok   F stereo half left (balance -0.5), left, t 0.75 to 2.00: rms median 0.3749, expected 0.3750 +- 0.0213
- ok   F stereo half left (balance -0.5), right, t 0.75 to 2.00: peak median 0.1531, expected 0.1531 +- 0.0146 (4 lines)
- ok   F stereo half left (balance -0.5), right, t 0.75 to 2.00: rms median 0.1083, expected 0.1083 +- 0.0132
- ok   log: Started parallel action 'F stereo left' 3.06 s after 'F stereo half left' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   F stereo left (balance -1), left, t 0.75 to 2.00: peak median 0.5000, expected 0.5000 +- 0.0250 (5 lines)
- ok   F stereo left (balance -1), left, t 0.75 to 2.00: rms median 0.3534, expected 0.3536 +- 0.0206
- ok   F stereo left (balance -1), right, t 0.75 to 2.00: peak median 0.0000, expected 0.0000 +- 0.0100 (5 lines)
- ok   log: Started parallel action 'F stereo right' 3.05 s after 'F stereo left' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   F stereo right (balance 1), left, t 0.75 to 2.00: peak median 0.0000, expected 0.0000 +- 0.0100 (5 lines)
- ok   F stereo right (balance 1), right, t 0.75 to 2.00: peak median 0.2500, expected 0.2500 +- 0.0175 (5 lines)
- ok   F stereo right (balance 1), right, t 0.75 to 2.00: rms median 0.1768, expected 0.1768 +- 0.0153
- ok   end of the chain ('F stereo right', 2.5 s): the last line before the next start is silent at t 2.68 s (expected silent at 2.25 to 4.00)
- info: offset tF1 to the first level: 0.23 s
- info: left output at balance -1 0.5000, at balance 0 0.5000: the file's right channel is dropped, not moved to the left

## S18 Output: item volume and balance of a mono file (G)

- ok   log: Started main action 'G volume 0.8' 2.42 s after the press (at most 10)
- ok   G volume 0.8 (volume 0.8, balance 0), left, t 0.75 to 2.00: peak median 0.4000, expected 0.4000 +- 0.0220 (5 lines)
- ok   G volume 0.8 (volume 0.8, balance 0), left, t 0.75 to 2.00: rms median 0.2828, expected 0.2828 +- 0.0185
- ok   G volume 0.8 (volume 0.8, balance 0), right, t 0.75 to 2.00: peak median 0.4000, expected 0.4000 +- 0.0220 (5 lines)
- ok   G volume 0.8 (volume 0.8, balance 0), right, t 0.75 to 2.00: rms median 0.2828, expected 0.2828 +- 0.0185
- ok   log: Started parallel action 'G volume 0.2' 3.21 s after 'G volume 0.8' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   G volume 0.2 (volume 0.2, balance 0), left, t 0.75 to 2.00: peak median 0.1000, expected 0.1000 +- 0.0130 (5 lines)
- ok   G volume 0.2 (volume 0.2, balance 0), left, t 0.75 to 2.00: rms median 0.0707, expected 0.0707 +- 0.0121
- ok   G volume 0.2 (volume 0.2, balance 0), right, t 0.75 to 2.00: peak median 0.1000, expected 0.1000 +- 0.0130 (5 lines)
- ok   G volume 0.2 (volume 0.2, balance 0), right, t 0.75 to 2.00: rms median 0.0707, expected 0.0707 +- 0.0121
- ok   log: Started parallel action 'G half left' 3.07 s after 'G volume 0.2' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   G half left (balance -0.5), left, t 0.75 to 2.00: peak median 0.5303, expected 0.5303 +- 0.0259 (5 lines)
- ok   G half left (balance -0.5), left, t 0.75 to 2.00: rms median 0.3749, expected 0.3750 +- 0.0213
- ok   G half left (balance -0.5), right, t 0.75 to 2.00: peak median 0.3062, expected 0.3062 +- 0.0192 (5 lines)
- ok   G half left (balance -0.5), right, t 0.75 to 2.00: rms median 0.2165, expected 0.2165 +- 0.0165
- ok   log: Started parallel action 'G half right' 3.05 s after 'G half left' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   G half right (balance 0.5), left, t 0.75 to 2.00: peak median 0.3062, expected 0.3062 +- 0.0192 (5 lines)
- ok   G half right (balance 0.5), left, t 0.75 to 2.00: rms median 0.2165, expected 0.2165 +- 0.0165
- ok   G half right (balance 0.5), right, t 0.75 to 2.00: peak median 0.5303, expected 0.5303 +- 0.0259 (5 lines)
- ok   G half right (balance 0.5), right, t 0.75 to 2.00: rms median 0.3750, expected 0.3750 +- 0.0213
- ok   log: Started parallel action 'G left' 3.07 s after 'G half right' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   G left (balance -1), left, t 0.75 to 2.00: peak median 0.5000, expected 0.5000 +- 0.0250 (5 lines)
- ok   G left (balance -1), left, t 0.75 to 2.00: rms median 0.3534, expected 0.3536 +- 0.0206
- ok   G left (balance -1), right, t 0.75 to 2.00: peak median 0.0000, expected 0.0000 +- 0.0100 (5 lines)
- ok   log: Started parallel action 'G right' 3.06 s after 'G left' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   G right (balance 1), left, t 0.75 to 2.00: peak median 0.0000, expected 0.0000 +- 0.0100 (5 lines)
- ok   G right (balance 1), right, t 0.75 to 2.00: peak median 0.5000, expected 0.5000 +- 0.0250 (5 lines)
- ok   G right (balance 1), right, t 0.75 to 2.00: rms median 0.3535, expected 0.3536 +- 0.0206
- ok   end of the chain ('G right', 2.5 s): the last line before the next start is silent at t 2.71 s (expected silent at 2.25 to 4.00)
- info: offset tG1 to the first level: 0.36 s

## S19 Output: 3D positions (H)

- ok   log: Started main action 'H at left output' 2.43 s after the press (at most 10)
- ok   H at left output (3D (-1, 0, 0)), left, t 0.75 to 2.00: peak median 0.7071, expected 0.7071 +- 0.0312 (5 lines)
- ok   H at left output (3D (-1, 0, 0)), left, t 0.75 to 2.00: rms median 0.4999, expected 0.5000 +- 0.0250
- ok   H at left output (3D (-1, 0, 0)), right, t 0.75 to 2.00: peak median 0.0000, expected 0.0000 +- 0.0100 (5 lines)
- ok   log: Started parallel action 'H front right' 3.26 s after 'H at left output' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   H front right (3D (0.5, 1, 0)), left, t 0.75 to 2.00: peak median 0.0000, expected 0.0000 +- 0.0100 (5 lines)
- ok   H front right (3D (0.5, 1, 0)), right, t 0.75 to 2.00: peak median 0.5657, expected 0.5657 +- 0.0270 (5 lines)
- ok   H front right (3D (0.5, 1, 0)), right, t 0.75 to 2.00: rms median 0.3999, expected 0.4000 +- 0.0220
- ok   log: Started parallel action 'H centre' 3.06 s after 'H front right' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   H centre (3D (0, 0, 0)), left, t 0.75 to 2.00: peak median 0.3535, expected 0.3536 +- 0.0206 (5 lines)
- ok   H centre (3D (0, 0, 0)), left, t 0.75 to 2.00: rms median 0.2500, expected 0.2500 +- 0.0175
- ok   H centre (3D (0, 0, 0)), right, t 0.75 to 2.00: peak median 0.3535, expected 0.3536 +- 0.0206 (5 lines)
- ok   H centre (3D (0, 0, 0)), right, t 0.75 to 2.00: rms median 0.2500, expected 0.2500 +- 0.0175
- ok   end of the chain ('H centre', 2.5 s): the last line before the next start is silent at t 2.65 s (expected silent at 2.25 to 4.00)
- ok   centre left 0.3535 is -6.02 dB against 0.7071 at the left output (expected -6.02 dB, ratio 0.5 +- 0.05)
- ok   centre right 0.3535 is -6.02 dB against 0.7071 at the left output (expected -6.02 dB, ratio 0.5 +- 0.05)
- ok   front right 0.5657 is -1.94 dB against 0.7071 at the left output (expected -1.94 dB, ratio 0.8 +- 0.05: 1.118 m instead of 1 m)
- info: offset tH1 to the first level: 0.35 s

## S20 Output: pause and resume of a main with a parallel (I)

- ok   log: Started main action 'I main' 2.37 s after the press (at most 10)
- ok   tIp - tI = 0.88 s (expected 1.0 +- 0.5)
- ok   log: 'Playback paused: 2 action(s).' (found 'Playback paused: 2 action(s).')
- ok   "Resume playback" enabled while paused
- ok   I parallel before the pause, left, t 0.75 to 5.04: peak median 0.5000, expected 0.5000 +- 0.0250 (16 lines)
- ok   I main before the pause, right, t 0.75 to 5.04: peak median 0.5000, expected 0.5000 +- 0.0250 (16 lines)
- ok   a silent line within 1 s after the pause log line (tPause + 0.50 s)
- ok   no line with sound after it until the resume log line, 4.46 s later (0 found)
- ok   log: 'Playback resumed: 2 action(s).' (found 'Playback resumed: 2 action(s).')
- ok   I after the resume: sound without a break from + 0.25 to + 7.22 s after the resume line (26 lines)
- ok   I parallel after the resume, left, t 0.75 to 3.47: peak median 0.5000, expected 0.5000 +- 0.0250 (10 lines)
- ok   I main after the resume, before its step, right, t 0.75 to 3.47: peak median 0.5000, expected 0.5000 +- 0.0250 (10 lines)
- ok   I main after its step, right, t 4.72 to 7.47: peak median 0.2500, expected 0.2500 +- 0.0175 (10 lines)
- ok   I main's step (right peak below 0.375) at tResume + 4.13 s: expected 3.97 -0.75/+1.5 (it went on where it stopped; a restart would give 10.00)
- ok   I parallel's end (left peak at most 0.01) at tResume + 5.17 s: expected 4.86 -0.75/+1.5 (it went on where it stopped; a restart would give 10.00)
- ok   end of I main: the last line is silent at tResume + 8.29 s (expected silent at 7.97 -0.75/+1.5; a restart would end at 14.00)
- info: played before the pause (log times): I main 6.03 s, I parallel 5.14 s; paused 4.96 s; pause press took 2.52 s, resume press 2.45 s
- info: offset tResume to the first level: 0.23 s

## S21 Output: fixed to channels, a stereo file in 3D (K)

- ok   log: Started main action 'K fixed mono' 2.38 s after the press (at most 10)
- ok   K fixed mono (fixed to channels, stored balance -1, a panning effect), left, t 0.75 to 2.00: peak median 0.5000, expected 0.5000 +- 0.0250 (4 lines)
- ok   K fixed mono (fixed to channels, stored balance -1, a panning effect), left, t 0.75 to 2.00: rms median 0.3535, expected 0.3536 +- 0.0206
- ok   K fixed mono (fixed to channels, stored balance -1, a panning effect), right, t 0.75 to 2.00: peak median 0.5000, expected 0.5000 +- 0.0250 (4 lines)
- ok   K fixed mono (fixed to channels, stored balance -1, a panning effect), right, t 0.75 to 2.00: rms median 0.3535, expected 0.3536 +- 0.0206
- ok   log: Started parallel action 'K fixed stereo' 3.17 s after 'K fixed mono' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   K fixed stereo (stereo, fixed to channels, stored balance 1), left, t 0.75 to 2.00: peak median 0.5000, expected 0.5000 +- 0.0250 (4 lines)
- ok   K fixed stereo (stereo, fixed to channels, stored balance 1), left, t 0.75 to 2.00: rms median 0.3536, expected 0.3536 +- 0.0206
- ok   K fixed stereo (stereo, fixed to channels, stored balance 1), right, t 0.75 to 2.00: peak median 0.2500, expected 0.2500 +- 0.0175 (4 lines)
- ok   K fixed stereo (stereo, fixed to channels, stored balance 1), right, t 0.75 to 2.00: rms median 0.1768, expected 0.1768 +- 0.0153
- ok   log: Started parallel action 'K stereo 3D left front' 3.05 s after 'K fixed stereo' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   K stereo 3D left front (stereo, 3D (-0.5, 0.5, 0)), left, t 0.75 to 2.00: peak median 0.7071, expected 0.7071 +- 0.0312 (5 lines)
- ok   K stereo 3D left front (stereo, 3D (-0.5, 0.5, 0)), left, t 0.75 to 2.00: rms median 0.4999, expected 0.5000 +- 0.0250
- ok   K stereo 3D left front (stereo, 3D (-0.5, 0.5, 0)), right, t 0.75 to 2.00: peak median 0.0000, expected 0.0000 +- 0.0100 (5 lines)
- ok   log: Started parallel action 'K stereo 3D front' 3.07 s after 'K stereo 3D left front' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   K stereo 3D front (stereo, 3D (0, 1, 0)), left, t 0.75 to 2.00: peak median 0.3535, expected 0.3536 +- 0.0206 (5 lines)
- ok   K stereo 3D front (stereo, 3D (0, 1, 0)), left, t 0.75 to 2.00: rms median 0.2500, expected 0.2500 +- 0.0175
- ok   K stereo 3D front (stereo, 3D (0, 1, 0)), right, t 0.75 to 2.00: peak median 0.1768, expected 0.1768 +- 0.0153 (5 lines)
- ok   K stereo 3D front (stereo, 3D (0, 1, 0)), right, t 0.75 to 2.00: rms median 0.1250, expected 0.1250 +- 0.0138
- ok   end of the chain ('K stereo 3D front', 2.5 s): the last line before the next start is silent at t 2.72 s (expected silent at 2.25 to 4.00)
- ok   K fixed mono under the panning effect, left, t 0.75 to 2.25: every peak in 0.4750 to 0.5250 (5 lines, min 0.5000, max 0.5000)
- ok   K fixed mono under the panning effect, right, t 0.75 to 2.25: every peak in 0.4750 to 0.5250 (5 lines, min 0.5000, max 0.5000)
- info: offset tK1 to the first level: 0.20 s

## S22 Output: cross-fade started before the end (L)

- ok   log: Started main action 'L fading out' 2.43 s after the press (at most 10)
- ok   log: Started main action 'L fading in' 5.05 s after 'L fading out' (15 - 10 s plus the sound's delay: 4.75 to 6.0)
- ok   L fading out alone, left, t 0.75 to 4.55: peak median 0.5000, expected 0.5000 +- 0.0250 (15 lines)
- ok   L fading out alone, left, t 0.75 to 4.55: rms median 0.3536, expected 0.3536 +- 0.0206
- ok   L fading out alone, right, t 0.75 to 4.55: peak median 0.0000, expected 0.0000 +- 0.0100 (15 lines)
- ok   cross-fade: left + right 0.5 +- 0.05 on every line (33 lines, 0.5075 to 0.5300)
- ok   cross-fade, L fading out, left: falling 0.5000 to 0.0000, 31 line(s) between, in order (0.4624 0.4475 0.4399 0.4250 0.4025 0.4025 0.3875 0.3650 0.3574 0.3425 0.3275 0.3200 0.3050 0.2675 0.2600 0.2450 0.2225 0.2075 0.2075 0.1850 0.1774 0.1625 0.1475 0.1400 0.1250 0.1174 0.1024 0.0875 0.0650 0.0650 0.0425)
- ok   cross-fade, L fading in, right: rising 0.0000 to 0.5000, 33 line(s) between, in order (0.0300 0.0450 0.0674 0.0675 0.0825 0.1049 0.1050 0.1275 0.1424 0.1500 0.1650 0.1725 0.1875 0.2025 0.2100 0.2475 0.2625 0.2850 0.2925 0.3075 0.3225 0.3300 0.3450 0.3525 0.3675 0.3825 0.3900 0.4050 0.4275 0.4424 0.4425 0.4649 0.4725)
- ok   end of the cross-fade (left at most 0.01) at tResume1 + 5.79 s: expected 5.52 -0.75/+1.5 (a restart would give 10.00)
- ok   L fading in alone after the cross-fade, right, t 0.75 to 2.00: peak median 0.5000, expected 0.5000 +- 0.0250 (5 lines)
- ok   L fading in alone after the cross-fade, right, t 0.75 to 2.00: rms median 0.3536, expected 0.3536 +- 0.0206
- ok   L fading in alone after the cross-fade, left, t 0.75 to 2.00: peak median 0.0000, expected 0.0000 +- 0.0100 (5 lines)
- info: cross-fade paused at 4.48 s of 10; offset tL1 to the first level: 0.37 s

## S23 Output: pause during the cross-fade (L)

- ok   "Resume playback" enabled while paused
- ok   pause in the cross-fade: a silent line within 1 s after the pause log line (+ 0.38 s)
- ok   pause in the cross-fade: no line with sound after it for 4.62 s, until the next log line (0 found)
- ok   left went on where it stood: 0.2975 before the pause, 0.2795 after the resume, + 0.07 s (+- 0.04; a restart: 0.5000)
- ok   right went on where it stood: 0.2250 before the pause, 0.2325 after the resume, + 0.07 s (+- 0.04; a restart: 0.0000)
- ok   cross-fade after the resume: sound without a break from + 0.25 to + 5.02 s after the resume line (19 lines)
- info: paused 4.48 s into the cross-fade, for 5.00 s; pause press took 2.46 s; Playback paused: 4 action(s). / Playback resumed: 4 action(s).

## S24 Output: a main start ends a pause (L, M)

- ok   log: Started main action 'M main' 2.50 s after the press, during the pause (at most 10)
- ok   log: 'Paused action 'L fading in' stopped: a main start ended the pause.'
- ok   pause after the cross-fade: a silent line within 1 s after the pause log line (+ 0.29 s)
- ok   pause after the cross-fade: no line with sound after it for 3.23 s, until the next log line (0 found)
- ok   "Resume playback" not enabled after the main start
- ok   M main plays, left, t 0.75 to 1.75: peak median 0.5000, expected 0.5000 +- 0.0250 (4 lines)
- ok   M main plays, left, t 0.75 to 1.75: rms median 0.3536, expected 0.3536 +- 0.0206
- ok   L fading in stays stopped, right, t 0.75 to 6.49: every peak in 0.0000 to 0.0100 (22 lines, min 0.0000, max 0.0000)

## S25 Output: pause during a volume effect (M)

- ok   M fade before the pause, left: falling 0.5000 to 0.1250, 13 line(s) between, in order (0.4646 0.4583 0.4457 0.4333 0.4270 0.4146 0.3958 0.3833 0.3833 0.3646 0.3583 0.3458 0.3333)
- ok   pause in the volume effect: a silent line within 1 s after the pause log line (+ 0.36 s)
- ok   pause in the volume effect: no line with sound after it for 4.59 s, until the next log line (0 found)
- ok   left went on where it stood: 0.3271 before the pause, 0.3121 after the resume, + 0.11 s (+- 0.03; a restart: 0.5000)
- ok   M main after the resume: sound without a break from + 0.25 to + 6.16 s after the resume line (23 lines)
- ok   M fade after the resume, left: falling 0.5000 to 0.1250, 15 line(s) between, in order (0.3021 0.2833 0.2833 0.2646 0.2521 0.2521 0.2333 0.2270 0.2146 0.2021 0.1958 0.1833 0.1646 0.1645 0.1521)
- ok   M fade at 0.125 at tResume3 + 4.57 s: expected 4.41 -0.75/+1.5 (a restart would give 11.00)
- ok   M main at 0.25 after the fall, left, t 5.16 to 6.16: peak median 0.1250, expected 0.1250 +- 0.0138 (4 lines)
- ok   M main at 0.25 after the fall, left, t 5.16 to 6.16: rms median 0.0884, expected 0.0884 +- 0.0127
- ok   M main hard left, right, t 0.75 to 17.69: every peak in 0.0000 to 0.0100 (47 lines, min 0.0000, max 0.0000)
- info: paused 6.59 s after the start of 'M main' (the fall: 2 to 11 s), for 4.94 s; Playback paused: 2 action(s). / Playback resumed: 2 action(s).

## S26 Output: four outputs, output volume and delay (P)

- ok   log: Loaded playlist '...Output levels 3.tpl', 12 items. at 13:46:22.749
- ok   first level line after the load (after the first press) lists 1 'Front left'; 2 'Front right'; 3 'Back left'; 4 'Back right'
- ok   log: Started main action 'P balance 0' 2.30 s after the press (at most 10)
- ok   P balance 0 (balance 0), front left, t 0.75 to 2.00: peak median 0.5000, expected 0.5000 +- 0.0250 (5 lines)
- ok   P balance 0 (balance 0), front left, t 0.75 to 2.00: rms median 0.3534, expected 0.3536 +- 0.0206
- ok   P balance 0 (balance 0), front right, t 0.75 to 2.00: peak median 0.5000, expected 0.5000 +- 0.0250 (5 lines)
- ok   P balance 0 (balance 0), front right, t 0.75 to 2.00: rms median 0.3534, expected 0.3536 +- 0.0206
- ok   P balance 0 (balance 0), back left, t 0.75 to 2.00: peak median 0.2500, expected 0.2500 +- 0.0175 (5 lines)
- ok   P balance 0 (balance 0), back left, t 0.75 to 2.00: rms median 0.1767, expected 0.1768 +- 0.0153
- ok   P balance 0 (balance 0), back right, t 1.25 to 2.50: peak median 0.5000, expected 0.5000 +- 0.0250 (5 lines)
- ok   P balance 0 (balance 0), back right, t 1.25 to 2.50: rms median 0.3534, expected 0.3536 +- 0.0206
- ok   log: Started parallel action 'P balance -1' 3.74 s after 'P balance 0' (3.0 plus the sound's delay: 2.75 to 5.00, the first start after the load)
- ok   P balance -1 (balance -1), front left, t 0.75 to 2.00: peak median 0.5000, expected 0.5000 +- 0.0250 (4 lines)
- ok   P balance -1 (balance -1), front left, t 0.75 to 2.00: rms median 0.3536, expected 0.3536 +- 0.0206
- ok   P balance -1 (balance -1), front right, t 0.75 to 2.00: peak median 0.0000, expected 0.0000 +- 0.0100 (4 lines)
- ok   P balance -1 (balance -1), back left, t 0.75 to 2.00: peak median 0.2500, expected 0.2500 +- 0.0175 (4 lines)
- ok   P balance -1 (balance -1), back left, t 0.75 to 2.00: rms median 0.1768, expected 0.1768 +- 0.0153
- ok   P balance -1 (balance -1), back right, t 1.25 to 2.50: peak median 0.0000, expected 0.0000 +- 0.0100 (4 lines)
- ok   P1 back left 0.2500 is 0.50 of the front left 0.5000 (output volume 0.5: 0.5 +- 0.03)
- ok   P2 back left 0.2500 is 0.50 of the front left 0.5000 (output volume 0.5: 0.5 +- 0.03)
- ok   back right starts 0.26 s after the front right (delay 0.5 s, lines 0.25 s apart: 0.25 to 0.8)
- ok   back right ends 0.53 s after the front right (0.25 to 0.8)
- info: offset tP1 to the first level: 0.24 s
- info: phase (ReversedPhase) is not judged: the meter takes |sample| and squares, the same for either phase

## S27 Output: a stereo file on four outputs, a link taking both channels (P)

- ok   log: Started parallel action 'P stereo balance 0' 3.10 s after 'P balance -1' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   P stereo balance 0 (stereo, balance 0), front left, t 0.75 to 2.00: peak median 0.5000, expected 0.5000 +- 0.0250 (5 lines)
- ok   P stereo balance 0 (stereo, balance 0), front left, t 0.75 to 2.00: rms median 0.3535, expected 0.3536 +- 0.0206
- ok   P stereo balance 0 (stereo, balance 0), front right, t 0.75 to 2.00: peak median 0.2500, expected 0.2500 +- 0.0175 (5 lines)
- ok   P stereo balance 0 (stereo, balance 0), front right, t 0.75 to 2.00: rms median 0.1768, expected 0.1768 +- 0.0153
- ok   P stereo balance 0 (stereo, balance 0), back left, t 0.75 to 2.00: peak median 0.2500, expected 0.2500 +- 0.0175 (5 lines)
- ok   P stereo balance 0 (stereo, balance 0), back left, t 0.75 to 2.00: rms median 0.1767, expected 0.1768 +- 0.0153
- ok   P stereo balance 0 (stereo, balance 0), back right, t 1.25 to 2.50: peak median 0.5303, expected 0.5303 +- 0.0259 (5 lines)
- ok   P stereo balance 0 (stereo, balance 0), back right, t 1.25 to 2.50: rms median 0.2796, expected 0.2795 +- 0.0184
- ok   log: Started parallel action 'P stereo 3D back' 3.09 s after 'P stereo balance 0' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   P stereo 3D back (stereo, 3D (0, -1, 0)), front left, t 0.75 to 2.00: peak median 0.0000, expected 0.0000 +- 0.0100 (5 lines)
- ok   P stereo 3D back (stereo, 3D (0, -1, 0)), front right, t 0.75 to 2.00: peak median 0.0000, expected 0.0000 +- 0.0100 (5 lines)
- ok   P stereo 3D back (stereo, 3D (0, -1, 0)), back left, t 0.75 to 2.00: peak median 0.1768, expected 0.1768 +- 0.0153 (5 lines)
- ok   P stereo 3D back (stereo, 3D (0, -1, 0)), back left, t 0.75 to 2.00: rms median 0.1249, expected 0.1250 +- 0.0138
- ok   P stereo 3D back (stereo, 3D (0, -1, 0)), back right, t 1.25 to 2.50: peak median 0.3750, expected 0.3750 +- 0.0213 (5 lines)
- ok   P stereo 3D back (stereo, 3D (0, -1, 0)), back right, t 1.25 to 2.50: rms median 0.1975, expected 0.1976 +- 0.0159

## S28 Output: 3D with four outputs, in Y and Z (P)

- ok   log: Started parallel action 'P 3D centre' 3.07 s after 'P stereo 3D back' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   P 3D centre (3D (0, 0, 0)), front left, t 0.75 to 2.00: peak median 0.3535, expected 0.3536 +- 0.0206 (5 lines)
- ok   P 3D centre (3D (0, 0, 0)), front left, t 0.75 to 2.00: rms median 0.2500, expected 0.2500 +- 0.0175
- ok   P 3D centre (3D (0, 0, 0)), front right, t 0.75 to 2.00: peak median 0.0000, expected 0.0000 +- 0.0100 (5 lines)
- ok   P 3D centre (3D (0, 0, 0)), back left, t 0.75 to 2.00: peak median 0.0000, expected 0.0000 +- 0.0100 (5 lines)
- ok   P 3D centre (3D (0, 0, 0)), back right, t 1.25 to 2.50: peak median 0.3535, expected 0.3536 +- 0.0206 (4 lines)
- ok   P 3D centre (3D (0, 0, 0)), back right, t 1.25 to 2.50: rms median 0.2500, expected 0.2500 +- 0.0175
- ok   log: Started parallel action 'P 3D front' 3.05 s after 'P 3D centre' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   P 3D front (3D (0, 1, 0)), front left, t 0.75 to 2.00: peak median 0.3535, expected 0.3536 +- 0.0206 (5 lines)
- ok   P 3D front (3D (0, 1, 0)), front left, t 0.75 to 2.00: rms median 0.2499, expected 0.2500 +- 0.0175
- ok   P 3D front (3D (0, 1, 0)), front right, t 0.75 to 2.00: peak median 0.3535, expected 0.3536 +- 0.0206 (5 lines)
- ok   P 3D front (3D (0, 1, 0)), front right, t 0.75 to 2.00: rms median 0.2499, expected 0.2500 +- 0.0175
- ok   P 3D front (3D (0, 1, 0)), back left, t 0.75 to 2.00: peak median 0.0000, expected 0.0000 +- 0.0100 (5 lines)
- ok   P 3D front (3D (0, 1, 0)), back right, t 1.25 to 2.50: peak median 0.0000, expected 0.0000 +- 0.0100 (5 lines)
- ok   log: Started parallel action 'P 3D left wall' 3.05 s after 'P 3D front' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   P 3D left wall (3D (-1, 0, 0)), front left, t 0.75 to 2.00: peak median 0.3535, expected 0.3536 +- 0.0206 (5 lines)
- ok   P 3D left wall (3D (-1, 0, 0)), front left, t 0.75 to 2.00: rms median 0.2500, expected 0.2500 +- 0.0175
- ok   P 3D left wall (3D (-1, 0, 0)), front right, t 0.75 to 2.00: peak median 0.0000, expected 0.0000 +- 0.0100 (5 lines)
- ok   P 3D left wall (3D (-1, 0, 0)), back left, t 0.75 to 2.00: peak median 0.1768, expected 0.1768 +- 0.0153 (5 lines)
- ok   P 3D left wall (3D (-1, 0, 0)), back left, t 0.75 to 2.00: rms median 0.1250, expected 0.1250 +- 0.0138
- ok   P 3D left wall (3D (-1, 0, 0)), back right, t 1.25 to 2.50: peak median 0.0000, expected 0.0000 +- 0.0100 (5 lines)
- ok   log: Started parallel action 'P 3D above front left' 3.08 s after 'P 3D left wall' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   P 3D above front left (3D (-1, 1, 1)), front left, t 0.75 to 2.00: peak median 0.4714, expected 0.4714 +- 0.0241 (5 lines)
- ok   P 3D above front left (3D (-1, 1, 1)), front left, t 0.75 to 2.00: rms median 0.3335, expected 0.3333 +- 0.0200
- ok   P 3D above front left (3D (-1, 1, 1)), front right, t 0.75 to 2.00: peak median 0.0000, expected 0.0000 +- 0.0100 (5 lines)
- ok   P 3D above front left (3D (-1, 1, 1)), back left, t 0.75 to 2.00: peak median 0.0000, expected 0.0000 +- 0.0100 (5 lines)
- ok   P 3D above front left (3D (-1, 1, 1)), back right, t 1.25 to 2.50: peak median 0.0000, expected 0.0000 +- 0.0100 (5 lines)
- info: current rule: the centre (0, 0, 0) plays on the diagonal front left - back right only (room divided into triangles; see the backlog)

## S29 Output: sources outside the room, current rule (P)

- ok   log: Started parallel action 'P 3D outside front' 3.06 s after 'P 3D above front left' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   P 3D outside front (3D (0, 2, 0), current rule), front left, t 0.75 to 2.00: peak median 0.1768, expected 0.1768 +- 0.0153 (4 lines)
- ok   P 3D outside front (3D (0, 2, 0), current rule), front left, t 0.75 to 2.00: rms median 0.1251, expected 0.1250 +- 0.0138
- ok   P 3D outside front (3D (0, 2, 0), current rule), front right, t 0.75 to 2.00: peak median 0.1768, expected 0.1768 +- 0.0153 (4 lines)
- ok   P 3D outside front (3D (0, 2, 0), current rule), front right, t 0.75 to 2.00: rms median 0.1251, expected 0.1250 +- 0.0138
- ok   P 3D outside front (3D (0, 2, 0), current rule), back left, t 0.75 to 2.00: peak median 0.0000, expected 0.0000 +- 0.0100 (4 lines)
- ok   P 3D outside front (3D (0, 2, 0), current rule), back right, t 1.25 to 2.50: peak median 0.0000, expected 0.0000 +- 0.0100 (5 lines)
- ok   log: Started parallel action 'P 3D outside left' 3.09 s after 'P 3D outside front' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   P 3D outside left (3D (-2, 0, 0), current rule), front left, t 0.75 to 2.00: peak median 0.1768, expected 0.1768 +- 0.0153 (5 lines)
- ok   P 3D outside left (3D (-2, 0, 0), current rule), front left, t 0.75 to 2.00: rms median 0.1251, expected 0.1250 +- 0.0138
- ok   P 3D outside left (3D (-2, 0, 0), current rule), front right, t 0.75 to 2.00: peak median 0.0000, expected 0.0000 +- 0.0100 (5 lines)
- ok   P 3D outside left (3D (-2, 0, 0), current rule), back left, t 0.75 to 2.00: peak median 0.0884, expected 0.0884 +- 0.0127 (5 lines)
- ok   P 3D outside left (3D (-2, 0, 0), current rule), back left, t 0.75 to 2.00: rms median 0.0625, expected 0.0625 +- 0.0119
- ok   P 3D outside left (3D (-2, 0, 0), current rule), back right, t 1.25 to 2.50: peak median 0.0000, expected 0.0000 +- 0.0100 (5 lines)
- ok   end of the chain ('P 3D outside left', 2.5 s): the last line before the next start is silent at t 2.85 s (expected silent at 2.25 to 4.00)
- ok   front left (0, 2, 0) against (0, 1, 0): 0.1768 / 0.3535 = 0.50 (current rule 0.5 +- 0.05)
- ok   front left (-2, 0, 0) against (-1, 0, 0): 0.1768 / 0.3535 = 0.50 (current rule 0.5 +- 0.05)

## S30 Output: one output, mono and stereo (Q)

- ok   log: Loaded playlist '...Output levels 4.tpl', 6 items. at 13:47:03.107
- ok   first level line after the load (after the first press) lists 1 'Mono'
- ok   log: Started main action 'Q mono' 2.27 s after the press (at most 10)
- ok   Q mono (mono, balance 0), mono, t 0.75 to 2.00: peak median 0.7071, expected 0.7071 +- 0.0312 (4 lines)
- ok   Q mono (mono, balance 0), mono, t 0.75 to 2.00: rms median 0.5000, expected 0.5000 +- 0.0250
- ok   log: Started parallel action 'Q stereo' 3.18 s after 'Q mono' (3.0 plus the sound's delay: 2.75 to 5.00, the first start after the load)
- ok   Q stereo (stereo, balance 0), mono, t 0.75 to 2.00: peak median 0.7500, expected 0.7500 +- 0.0325 (5 lines)
- ok   Q stereo (stereo, balance 0), mono, t 0.75 to 2.00: rms median 0.3952, expected 0.3953 +- 0.0219
- ok   log: Started parallel action 'Q stereo balance -1' 3.06 s after 'Q stereo' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   Q stereo balance -1 (stereo, balance -1), mono, t 0.75 to 2.00: peak median 0.3750, expected 0.3750 +- 0.0213 (5 lines)
- ok   Q stereo balance -1 (stereo, balance -1), mono, t 0.75 to 2.00: rms median 0.1975, expected 0.1976 +- 0.0159
- ok   log: Started parallel action 'Q stereo 3D outside front' 3.06 s after 'Q stereo balance -1' (3.0 plus the sound's delay: 2.75 to 4.00)
- ok   Q stereo 3D outside front (stereo, 3D (0, 2, 0)), mono, t 0.75 to 2.00: peak median 0.1875, expected 0.1875 +- 0.0156 (5 lines)
- ok   Q stereo 3D outside front (stereo, 3D (0, 2, 0)), mono, t 0.75 to 2.00: rms median 0.0988, expected 0.0988 +- 0.0130
- ok   end of the chain ('Q stereo 3D outside front', 2.5 s): the last line before the next start is silent at t 2.67 s (expected silent at 2.25 to 4.00)
- ok   balance -1 on one output: 0.3750 / 0.7500 at balance 0 = 0.50 (by design 0.5 +- 0.05, -6 dB)
- info: offset tQ1 to the first level: 0.23 s

