---
name: playback-test
description: Write a deterministic MSTest test of NexT Player playback or triggers (automatic starts, delays, pause and resume, seeks, playlist edits during playback) without threads, timers, sleeps or sound. Use when a test needs "play this list, let time pass, edit or seek, check what is pending and what started".
---

# Deterministic playback and trigger tests

The real `AudioPlaybackLibrary` plays a real `PlayerActionCollection`; `TestPlaybackDriver` stands in for
`AudioManager` and runs everything on the test thread. Never test through `AudioManager` itself: it queues to the
thread pool, ticks with a `Timers.Timer` and posts back through a `SynchronizationContext`.

Example to copy from: `PlayerTests/Audio tests/PlaylistEditTriggerTest.vb`.

## Set-up (`<TestInitialize>`)

Set these `InterfaceMapper` instances, or the library throws a `NullReferenceException`:

- `IEffectDurationConfiguration`: `TestEffectDurationConfiguration`
- `IEffectGenerator`: `EffectGenerator`
- Serilog `ILogger`: `New LoggerConfiguration().CreateLogger()`
- `IMessageLog`: `TestMessageLog`
- `ITimeService`: `TestTimeService`, with the shared `TestTimeService.CurrentTime` set to a fixed time

## The list

`TestPlaylistUtility.CreateCollection(def)` builds the collection from a short definition:

- `P` / `p`: producer on the main / parallel line; `E` / `e`: effect.
- `Name:secs`: duration (default 10 s).
- After `-`, the trigger: `S` / `E` / `B` from start / after end / before end of the producer above; `s` / `e` /
  `b` of the action above; `p<secs>` playlist clock; `w<secs>` time of day (seconds since midnight); `m` manual.
  A number is the delay.

## The driver (`PlayerTests/AudioLib helpers/TestPlaybackDriver.vb`)

- `Play`, `StopSingle`, `PauseAll`, `ResumeAll`: the operator's commands.
- `AdvanceTo(ms)`: moves the playing producers and the wall clock, then ticks.
- `Seek(prod, ms)`: a seek by the operator; `ReachEnd(prod)`: a natural end.
- `EditsDone()`: call once after each edit command (a move is `RemoveAt` + `Insert`; a multi-delete is one
  command). It hands the snapshot of the list to `AudioPlaybackLibrary.PlaylistChanged`, as `AudioManager` does
  once per burst of changes.
- `Started` / `Stopped`: the names of what was started and stopped.

The driver mirrors `AudioManager`: when `AudioManager` changes how it calls the library, change the driver with it.

## Assertions

- `TestMessageLog.PendingTriggers`: the pending triggers as `name@playlist-ms`, sorted by time (`name@HH:mm:ss`
  for the time of day). It is the last report of the library, so read it after a library call.
- `TestMessageLog.TriggerMessages`: what the operator was told about triggers.
- `driver.Started` / `driver.Stopped` after `AdvanceTo`.

## Traps

- The collection raises every list change twice; a `Remove` carries `Nothing` as the old item; a property of a
  derived class arrives with `ChangedProperty = Nothing`.
- `IsPlaying`, `IsActive` and the play position of an action change only when the driver processes the returned
  actions, as in the application.
- A new file written with the Write tool is LF without BOM: convert it to UTF-8 with BOM and CRLF, and add it to
  `PlayerTests.vbproj`.
- Proving that a test catches a fault: disable the one production call, build, run the named tests, restore.

## Effects and cues

- A plain effect has no duration: set `HasDuration = False` on its test action, and fill `TestPlayerEffect.TargetList` by hand (the driver does not resolve targets).
- A rule about what follows a track (cross-fade, "Next", the parallels on offer) needs the example's shape: the track,
  its main-line effect rows (`EffectTargetMain = EffectTargets.Last`, then `mList.ArrangeStructure()`), then its
  parallels or the next track. Without effect rows between, the live-run defects of 2026-12-26 passed every test.
- `TestPlayerCue` stands for an item without a position (text, PowerPoint).
- An effect or file started part-way (a catch-up after a start from the mark) reports its offset through `PrepareStartAt`; assert on the driver's recorded start positions.

## Real files on a real player

The test items (`TestPlayerProducer`, `TestPlayerEffect`, `TestPlayerCue`) are synchronous: they cannot show a race
between the UI thread, the tick and the player thread, nor what reaches the outputs. When the question is "does the
sound start where it should, do the gains move", use `PlayerTests/Audio tests/FilePlaybackTest.vb` as the model:

- Real `PlayerActionFile`s (`AbsFileToPlay` = a temp file; `TestInputStreamProvider` supplies the stream, e.g. 3 s
  of stereo `"0.5,0.25 x 132300"`) on one real `NAudioPlayer` mapped with `SetInstance(Of IAudioPlayer)`: one file
  started per test (they share it). Dispose the player in the clean-up.
- Outputs: a `TestAudioEnvironmentStorage` with `TestFailingOutputInterface`s (`SetupTestIo` in `ClassInitialize`);
  set `ITestDataWriter` to `Nothing` (the test writer zeroes what it records). The outputs read nothing by
  themselves: a file stays where it was put, and the test reads a provider itself
  (`output.Players.Last().Provider.Read`); the first read after a change ramps to the new gains, read twice.
- Create the `PlayerActionCollection` first, then map `TestAudioChannelStorage` (the collection maps itself as
  `IAudioChannelStorage`), `ArrangeStructure`, then the driver.
- Wait for the player thread with `SpinWait.SpinUntil` on an observable state (`Players.Any(IsPlaying)`), never on
  `NAudioPlayer.Execute` (it runs before queued operations).
- A tick while a start holds the UI thread: a `TestPlayerCue` in the batch with `StartHook = Sub() mDriver.Tick(100)`.
- Levels: `AudioPhysicalChannel.LevelMeter.ReadAndReset()` per physical channel (peak and RMS of what the providers
  wrote since the last read); read once past the ramp, reset, read again, then take the level.
- Move a file with `PlayPosition = ...` and a `Tick(100)`; a volume change of a bare `AudioPlaybackInfo` needs a new
  `CoefficientGenerator`, as the player sets one.

## Seeks

`TestPlaybackDriver.Seek(prod, ms, tickStep)` moves the play position and runs the tick that follows. The default
`tickStep` 0 catches up every trigger the seek passed; pass the tick interval (100) to test "passed by less than
a tick starts at the start position".
