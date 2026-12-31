---
name: real-device-check
description: Check NexT Player's audio output hosts (OutputDeviceHost, DeviceMixer, NAudioPlayer) on the machine's real devices without the player - silently (every buffer zeroed before the device) on Wave Out, DirectSound, WASAPI and ASIO, or audibly on ASIO4ALL with every sample held at or below -20 dBFS - with what the mixer handed the driver recorded as the evidence. Use after a change of the output path (device hosts, mixer, resampling, start / pause / stop fades, ASIO resets) that unit tests with test doubles cannot prove on a real driver.
---

# Real-device check of the output hosts

Unit tests run the hosts on test doubles. These console harnesses run the real classes (`NAudioPlayer` ->
`OutputDeviceHosts` -> `DeviceMixer` -> the NAudio device player) against the real drivers. The evidence is an
`ITestDataWriter` registered in `InterfaceMapper`: the mixer calls it after writing a buffer and before the driver
converts it, so it sees exactly what the device gets.

**Sound.** Part 1 is silent by construction and may run any time. Part 2 is audible: run it only when the user has
agreed to sound for that day AND for that output (driver, device, volume), in this session. An agreement of another
day or another output does not count. Never play to an output the user did not name (the Dell monitor endpoint here
is loud already at 0.25).

## Build a harness

```powershell
pwsh -NoProfile -File .claude\skills\real-device-check\build-harness.ps1 -Source .claude\skills\real-device-check\SharedHost.cs `
  -Out C:\Temp\next-player\<task>\round<N>\harness
```

Build the solution first (`player.ps1 build`). The script copies `PlayerTests\bin\Debug\*.dll` and `NextPlayer.exe`
into `<Out>\bin` (a running harness locks what it loaded), writes `<name>.exe.config` from the `<startup>` and
`<runtime>` of `NextPlayer.exe.config` (binding redirects, `legacyUnhandledExceptionPolicy`) and compiles x86 with the
Roslyn `csc` of Visual Studio. Copy a harness to the round folder and change it there; keep the copies here as they
last worked. They follow the code of 2026-12-30 (output mixer stage 2): after a change of the hosts' API, fix the
copy, not the product.

## Part 1: silent, any device

- `SharedHost.cs` (Wave Out, DirectSound, WASAPI shared):
  - `run <out-dir> <waveout|directsound|wasapi> <device: number | guid | endpoint id | default> [<Wave Out buffer
    ms>]` - a mono file at -80 dBFS on the device's two channels, the second link 10 ms later, a second file 300 ms
    after; writes reads per callback, the read sizes and intervals the device asked for while sounds played, the
    mixer's held reads, the first non-zero frame per channel (offset = the link delay in frames) and when the device
    is released. The buffer argument sets `WaveOutAudioInterface.BufferMilliseconds` (100 or 200; measured
    2026-12-31: reads of 34 ms every ~32 ms with 3 held, reads of 100 ms every ~100 ms with 2 held).
  - `showstart <out-dir> <endpoint A> <endpoint B>` - a show sound on A while B opens (WASAPI): the first-sound wait.
  - `keep <out-dir> <endpoint>` - keep-open on, a sound, a device refresh, keep-open off.
- `AsioHost.cs` (ASIO4ALL): `run <out-dir>` two files at once on the driver's two channels; `probe` open, init, play
  silence 300 ms and close (a second process on the driver).
- `FormatProbe.cs <out-file>` - each endpoint's mix format, and whether Wave Out, DirectSound and WASAPI open plain
  and extensible float at the mix rate (zeros only).

How it stays silent: the recorder copies `producedCount` frames and then zeroes `requestedCount` (the whole buffer;
zeroing only the produced part lets the rest through), the sources are at -80 dBFS besides, and between sounds the
mixer writes zeros. Device names: WASAPI endpoint id = `{0.0.0.00000000}.{<DirectSound GUID>}`; list the devices
first (`FormatProbe`), and copy the ids from its output.

## Part 2: audible, ASIO4ALL, at most -20 dBFS

- `Round7.cs` (driver name in the constant `Driver`, "ASIO4ALL v2"):
  - `gen <wav-dir>` writes the test WAVs (tones of 500 and 750 Hz at 0.1 / 0.05, a stereo pair, a 48 kHz sweep, a
    1 kHz cosine, two loud tones at 0.6, a short tone); item 4 also needs `Channels 3.wav` and `Channels 4.wav` of
    the multichannel work in the same folder (`gen` does not write them);
  - `item1` .. `item6 <out-dir> <wav-dir>`: two players on two channels and a stereo file through two links; a
    48 kHz file resampled (High, Fast); start / pause / resume / stop of a cosine from its crest; per-output gains of
    3- and 4-channel files against the link law; two loud tones summed (the clip count); first-sound delay (fresh,
    after a reset, opened by the show start);
  - offline on the saved CSVs: `analyze <wav>`, `tonecsv`, `regcsv`, `blockcsv`; `probe` as in `AsioHost`.
- The ceiling: the recorder records first (the evidence is the mix as the mixer made it), then multiplies by `Scale`
  (item 5 sets 0.1 after the clip count) and clamps every sample to +-0.1 (`Recorder.Ceiling`, -20 dBFS) before the
  driver; `CeilingHits` and `DeviceMax` are printed per item. Never raise `Ceiling`; a test that needs louder
  sources gets them recorded and attenuated, as item 5 does.
- `asio-player-run.ps1 -Out <dir> [-Owner <name>] [-ProbeExe <Round7.exe>]` - the real player on ASIO: copies the
  smoke's `Output levels.tpl` with its two Wave Out interfaces swapped for ASIO4ALL, writes the smoke's tones at 1/8
  (peak 0.0884) and checks them, runs the smoke's block 1 (`Invoke-OutputPass`, S9 to S16 by UI Automation Invoke) in
  a `-Copy -Levels` player and judges the plateaus at the scaled levels; then the channel window's "Device sample
  rate", the log and crashes. Output: `run-b.txt`, `levels.txt`, the shots.
- Measured with it (2026-12-30, task `output-mixer.md`, "Checked audibly on ASIO4ALL"): same start frame on both
  channels, gains exact to 5 digits, fades 29 ms and 15-16 ms, first sound 1.23 s after a fresh open.

## Traps

- ASIO4ALL bypasses the Windows audio engine: WASAPI loopback cannot record it; the `ITestDataWriter` recording is
  the only evidence of timing and level. It sends a `DriverResetRequest` now and then about 0.2 s after a start (the
  host reopens), its first buffer comes 0.5 to 0.8 s after `Play` (1.2 s on the first open of a process), and a
  second process can open it while one holds it.
- A file opened while `IsShowRunning` is False holds every device of the environment until `IsShowRunning` is set:
  a harness must set it (True, then False), or the driver is never released.
- Register `New OutputDeviceHosts()` as `IOutputDeviceHosts` before anything plays and `CloseAll` at the end.
- Set the invariant culture: `TestAudioEnvironmentStorage` and `ParseLinkMapping` parse "0.2" with the current one.
- Measuring a recording: fit a sine at the nominal frequency (least squares), align multi-tone sections near a seek
  only (correlation finds wrong lags on periodic signals), keep the 30 ms start blend and the 20 ms stop fade out of
  the fit windows.
- Lambdas given to `OutputDeviceHosts` get `ex` Nothing for notes.
- "Two loud tones at 0.6" in item 5 are louder than the ceiling on purpose: the mixer must see them to count the
  overs; the recorder brings them down before the driver. Check `CeilingHits` / `DeviceMax` in its output.
