# UI smoke tests, 2026-12-30 12:58

Build: NextPlayer.exe of 2026-12-30 12:57:42 (one entry per build the player started from), tree C:\Dev\next-player, branch feature/output-mixer, HEAD d4411df Audio output tab: setting fields aligned, space above the footer buttons, 'Setup channel' stays with the devices hidden; smoke S2 switches the devices on (plus its working tree; the example playlist as in HEAD of C:\Dev\next-player).
Run from the copy C:\Temp\next-player\run\Debug; playlist C:\Temp\next-player\channel-link-matrix\round8\Examples\Playlists\All features example.tpl.
Windows 10.0.26300.0, PowerShell 7.6.11.

| Scenario | Result | Time |
|---|---|---|
| S2 Settings dialog: audio channels and output devices | PASS | 33.5 s |

## S2 Settings dialog: audio channels and output devices

- ok   no 'Use NAudio' check box: the output always goes through NAudio (check boxes: Refresh the shown slide, Allow click on progress bar in playlist, Allow drag-and-drop on playlist)
- ok   'Show devices' is on
- ok   environment selector shows 'Default' (found 'Default')
- ok   environment list holds the playlist environments (Headset, ...)
- ok   two physical channels with an interface selector (found 2)
- ok   both physical channels use Wave Out
- ok   interface kinds: ASIO: AsioAudioInterface, Direct Sound: DirectSoundAudioInterface, WASAPI: WasapiAudioInterface, Wave Out: WaveOutAudioInterface
- ok   device selector lists the Wave Out devices (found 3)
- ok   3 logical + 2 physical channels have a 'Test channel' button (found 5)
- ok   settings dialog closed
- info: switches at opening: links On, devices Off
- info: switches after 'Show devices': links Off, devices On
- info: Wave Out devices listed: 3

