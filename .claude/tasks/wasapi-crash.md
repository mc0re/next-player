# Crash in MMDevAPI when a playlist holds a WASAPI environment

Status: NEW 2026-12-23 (user: fix it, as a task of its own). Found and narrowed down, not fixed. Next: Claus finds
the cause and fixes it; the proof is the UI smoke suite run without `-DropWasapiEnvironment`.


## Goal

The player does not crash during playback, whatever environments the loaded playlist holds.


## What is known

- The player dies (access violation in `MMDevAPI.dll` at offset 0x50c95, or a call to address 0; no managed stack,
  nothing in the log) about a second after any playback starts, when the loaded playlist holds an environment with
  a `WasapiAudioInterface`, even one of another machine and not the selected one. `Examples\Playlists\All features
  example.tpl` has one (environment "Default" of machine NITRO-MC: Wave Out, Wave Out, WASAPI).
- 10 of 11 starts with the example crash; none in 5 sessions after removing that environment from a copy. NAudio
  and Media Player output alike. Idle (90 s, nothing pressed): no crash.
- An old fault: `master` (56488c8) crashes the same way, 3 of 3. It also died once without playback, 25 s after the
  start with the About dialog open, and once 45 s after a passive start (+0x50c12).
  `WasapiAudioInterface.vb` is unchanged since the initial commit.
- Suspect: `WasapiAudioInterface.New` registers itself on an `MMDeviceEnumerator` of its own
  (`AudioChannelLibrary/Audio interfaces/WasapiAudioInterface.vb:77-81`), never unregisters, and enumerates devices
  inside the callback (`:104-107`), which the `IMMNotificationClient` rules forbid; a stream start sends about 13
  property notifications. Not proven.
- Machine: Windows 10.0.26300 (Insider), MMDevAPI 10.0.26100.10248; NAudio 2.2.1. Whether it happens on a released
  Windows is not known.
- Run output: `C:\Temp\next-player\wasapi-crash\round1\`. `player.ps1 crashes` lists the Windows crash events of the
  started player.


## How to verify

`.claude/tests/ui/run-smoke.ps1` without `-DropWasapiEnvironment`: scenarios S7 and S8 start playback (the user
agreed to sound at volume 0) and must pass several times in a row, with no entry from `player.ps1 crashes`.


## Open

- If the cause is in Windows or NAudio and not in the player's code: work around it (no notification client, or
  one shared enumerator that only posts to another thread), or wait for the NuGet upgrade (NAudio 2.4.0)?
