# Crash in MMDevAPI when a playlist holds a WASAPI environment

Status: FIXED 2026-12-23 (branch `feature/wasapi-crash`). Crash cause found and proven, fixed; loaded channels keep
their output settings. 589 unit tests pass, S7 + S8 pass 6 of 6, the whole smoke suite passes with the full example
(`round4\full2`, no crash event). Not verified: see Verification.


## Goal

The player does not crash during playback, whatever environments the loaded playlist holds.


## Cause

- MMDevAPI keeps no reference to a registered `IMMNotificationClient`. `WasapiAudioInterface.New` registered itself
  on an enumerator of its own and never unregistered. Loading a playlist creates the interface twice: the
  `XmlSerializer` creates one, and `AudioPhysicalChannel.AudioInterface`'s setter replaced it with a fresh instance
  (through the `AudioInterfaceType` setter; fixed, see below). The first one, still
  registered, becomes garbage; the next GC frees it and its COM wrapper, and the next endpoint notification (a
  playback start sends about 13) calls into freed memory: access violation in `MMDevAPI.dll` (+0x50c95).
- Proof: a throw-away build logged the constructor's stack and a finalizer. The instance made by the
  `XmlSerializer` was finalized two seconds after the load, the crash followed at the first playback start
  (`C:\Temp\next-player\wasapi-crash\round2\diag.log`). Idle there were no notifications, hence no crash; any GC
  plus any notification (the About dialog) could do it, also on `master`.


## The fix

- `AudioChangedListener` (`AudioChannelLibrary/Audio interfaces/AudioChangedListener.vb`) is the one registration of
  the process: a Shared singleton that holds the enumerator and itself for the process's life. Its callbacks do no
  work on the MMDevAPI thread: they queue one raise of `DevicesUpdated` to the thread pool (a burst raises it once;
  an exception there goes to the message log). It now also reacts on device state changes; property changes stay
  ignored. `Dispose` unregisters (it recursed into itself before).
- `WasapiAudioInterface` no longer implements `IMMNotificationClient`: it subscribes to the listener with
  `WeakEventManager` like Wave Out, DirectSound and ASIO, and uses a short-lived enumerator in `UpdateDeviceInfo`
  and `CreatePlayer`. Device list behaviour is unchanged (it was refreshed only when the number of active devices
  changed). No change of the `.tpl` format.
- A loaded channel keeps the interface read from the file: the `AudioInterfaceType` setter
  (`AudioChannelLibrary/Audio channels/AudioPhysicalChannel.vb`) creates a fresh interface only when the new type
  differs from the current interface's type (a type change in the settings dialog). Before, every WASAPI,
  DirectSound and ASIO output was replaced at load by a fresh instance with default settings, so its saved device,
  latency and channel count were lost (Wave Out, the default type, was kept). No change of the `.tpl` format.


## Loaded output settings

- What a user notices: a DirectSound channel plays on its saved device again (before: always the primary device),
  an ASIO channel opens its saved driver (before: the first driver installed), a WASAPI channel plays on its saved
  device (before: never, the device id was always empty after a load) and keeps its latency; the channel count of
  all three is kept. Saving no longer writes the defaults over the saved values.
- A saved device that is not on this machine: loading never touches the device. WASAPI: `CreatePlayer` returns
  `Nothing`, the channel is left out of the playback, no message (Backlog). ASIO: "Cannot open ASIO driver '...'"
  in the message list, channel left out. DirectSound: by NAudio's code the player stops at once with an error,
  the item ends with that error when it was its only channel (not run). No fallback to the default device.
- Round trip (load and save with the player's `XmlSerializer`, 32-bit harness outside the player,
  `C:\Temp\next-player\wasapi-crash\round4\`): "All features example.tpl" comes back the same before and after the
  fix (its WASAPI output holds the defaults and no device id; only the harness's metadata differs from the file).
  A copy with WASAPI `Channels` 6, `Latency` 40 and an unknown `DeviceId` lost all three before and keeps them now;
  `CreatePlayer` then returns `Nothing` without an exception.
- Tests: `PlayerTests/Audio tests/AudioPhysicalChannelTests.vb` (6): a loaded non-default interface keeps its
  settings, setting an interface keeps the instance, a type change creates a fresh one (also after a load), the
  same type keeps it. Without the new guard the first two fail.


## Verification

- Before: S7 and S8 crashed 2 of 2 (`round2\before`), plus 1 of 1 in the diagnostic run.
- After: S7 + S8 passed 6 runs of 6 with no crash event (`round2\after1` .. `after6`, `after-summary.txt`); the whole
  suite passed once (`round2\full\results.md`). All without `-DropWasapiEnvironment`.
- Not verified: a real device added, removed or switched while the player runs (the WASAPI and Wave Out lists
  should follow); a WASAPI channel actually playing (the example's WASAPI environment belongs to another machine);
  a released Windows build (this one is 10.0.26300 Insider); a WASAPI, DirectSound or ASIO channel playing on a
  saved device (no such channel is enabled in the example on this machine).
