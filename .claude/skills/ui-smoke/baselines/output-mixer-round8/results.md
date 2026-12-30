# UI smoke tests, 2026-12-30 02:23

Build: NextPlayer.exe of 2026-12-30 00:49:26 (one entry per build the player started from), tree C:\Dev\next-player, branch feature/output-mixer, HEAD 601897c Output mixer: audible ASIO4ALL check (round 7), findings in the Backlog (plus its working tree; the example playlist as in HEAD of C:\Dev\next-player).
Run from the copy C:\Temp\next-player\run\Debug; playlist C:\Temp\next-player\output-mixer\round8\Examples\Playlists\All features example.tpl.
Windows 10.0.26300.0, PowerShell 7.6.11.

| Scenario | Result | Time |
|---|---|---|
| S1 Start and load the example playlist | PASS | 25 s |
| S2 Settings dialog: audio channels and output devices | PASS | 11.2 s |
| S3 About dialog | PASS | 3.4 s |
| S4 Print preview (ReportViewer) | PASS | 7.2 s |
| S5 Export dialog (counts only, nothing written) | PASS | 2.7 s |
| S6 Edit and automatic save (XML round trip) | PASS | 5.2 s |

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
- ok   message list starts with '--- Loading ...' (found '--- Loading C:\Temp\next-player\output-mixer\round8\Examples\Playlists\All features example.tpl')
- ok   no error in the message list ()
- info: cache size: 155376326 bytes
- info: channels without an output: 2
- info: messages: --- Loading C:\Temp\next-player\output-mixer\round8\Examples\Playlists\All features example.tpl / Voice recognition stopped. / Logical channel 2 'Spot 1' is linked to no output in environment 'Default': it cannot be heard. / Logical channel 3 'Test' is linked to no output in environment 'Default': it cannot be heard. / Presentation is not opened.

## S2 Settings dialog: audio channels and output devices

- ok   no 'Use NAudio' check box: the output always goes through NAudio (check boxes: Refresh the shown slide, Allow click on progress bar in playlist, Allow drag-and-drop on playlist)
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

