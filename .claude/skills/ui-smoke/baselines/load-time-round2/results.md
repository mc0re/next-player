# UI smoke tests, 2027-01-02 03:20

Build: NextPlayer.exe of 2027-01-02 03:09:41 (one entry per build the player started from), tree C:\Dev\next-player, branch feature/multichannel-leftovers, HEAD e3df6f8 Merge branch 'feature/playback-threading-step3' into feature/multichannel-leftovers (plus its working tree; the example playlist as in HEAD of C:\Dev\next-player).
Run from the copy C:\Temp\next-player\run\Debug; playlist C:\Temp\next-player\load-time\round2\Examples\Playlists\All features example.tpl; S31: Load fresh.tpl and Load saved.tpl in C:\Temp\next-player\load-playlist.
Windows 10.0.26300.0, PowerShell 7.6.11.

| Scenario | Result | Time |
|---|---|---|
| S1 Start and load the example playlist | PASS | 23 s |
| S31 Load time of a large playlist (72 rows, 606 MB) | PASS | 117.3 s |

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
- ok   message list starts with '--- Loading ...' (found '--- Loading C:\Temp\next-player\load-time\round2\Examples\Playlists\All features example.tpl')
- ok   no error in the message list ()
- info: cache size: 21858966 bytes
- info: channels without an output: 2
- info: messages: --- Loading C:\Temp\next-player\load-time\round2\Examples\Playlists\All features example.tpl / Voice recognition stopped. / Warning: Logical channel 2 'Spot 1' is linked to no output in environment 'Default': it cannot be heard. / Warning: Logical channel 3 'Test' is linked to no output in environment 'Default': it cannot be heard. / Warning: Presentation is not opened.

## S31 Load time of a large playlist (72 rows, 606 MB)

- ok   fresh: log 'Loaded playlist ''...Load fresh.tpl'', 72 items.' (found 72)
- ok   fresh: the playlist shows 72 rows (found 72)
- ok   fresh: (1) rows shown after 4126 ms (at most 10000)
- ok   fresh: (2) commands enabled after 4977 ms, 851 ms after the rows (at most 12000)
- ok   fresh: (3) background work done after 87973 ms (at most 240000)
- ok   fresh: 222 waveform requests took 22 ms on the UI thread (at most 250 ms)
- ok   fresh: 222 waveform requests (at most 600)
- ok   fresh: 41 waveforms computed (at least one per file, 40)
- ok   fresh: every duration on screen reads 03:00 (72 rows on screen)
- ok   saved: log 'Loaded playlist ''...Load saved.tpl'', 72 items.' (found 72)
- ok   saved: the playlist shows 72 rows (found 72)
- ok   saved: (1) rows shown after 4797 ms (at most 10000)
- ok   saved: (2) commands enabled after 4863 ms, 66 ms after the rows (at most 12000)
- ok   saved: (3) background work done after 5416 ms (at most 20000)
- ok   saved: 222 waveform requests took 18 ms on the UI thread (at most 250 ms)
- ok   saved: 222 waveform requests (at most 600)
- ok   saved: 41 waveforms computed (at least one per file, 40)
- ok   saved: every duration on screen reads 03:00 (72 rows on screen)
- info: free memory at the start: 7.7 GB of 31.7 GB; logical processors: 16
- info: load playlists: 72 rows, 40 files (8 through \\localhost), 606 MB in all, in C:\Temp\next-player\load-playlist (WAV files kept from an earlier run)
- info: fresh: rows shown 4126 ms, commands enabled 4977 ms, UI idle 6033 ms, waveforms done 5444 ms, background work done 87973 ms; 222 waveform requests / 22 ms on the UI thread, 41 computed; peak working set 1514 MB; the script found the tool bar 13.4 s after its start call (copy and start included)
- info: saved: rows shown 4797 ms, commands enabled 4863 ms, UI idle 5964 ms, waveforms done 5416 ms, background work done 5416 ms; 222 waveform requests / 18 ms on the UI thread, 41 computed; peak working set 945 MB; the script found the tool bar 13.2 s after its start call (copy and start included)

