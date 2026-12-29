# Telma - notes about testing NexT Player

## Runs

- `player.ps1 build` after a change in `PlayerTests` only: about 5-10 s; a full rebuild about a minute. Builds work
  beside an open Visual Studio; no locked file seen so far.
- `player.ps1 test "<filter>"`: the first test of a run takes about 5 s (start-up), the trigger tests a few ms each.
  The filter accepts `|` between conditions: `"FullyQualifiedName~A|FullyQualifiedName~B"`.
- Pipe the test output into a file in the scratchpad and `Select-String` for `^\s*(Passed|Failed) |Total tests|Assert|Exception`.

## Trigger and playback tests (deterministic)

- Fixture: a real `PlayerActionCollection` (`TestPlaylistUtility.CreateCollection(def)`) played by the real
  `AudioPlaybackLibrary` through `TestPlaybackDriver` (`PlayerTests/AudioLib helpers`). Example:
  `PlayerTests/Audio tests/PlaylistEditTriggerTest.vb`.
- `InterfaceMapper` instances to set in `<TestInitialize>`: `IEffectDurationConfiguration`
  (`TestEffectDurationConfiguration`), `IEffectGenerator` (`EffectGenerator`), Serilog `ILogger`
  (`New LoggerConfiguration().CreateLogger()`, else the library throws NRE), `IMessageLog` (`TestMessageLog`),
  `ITimeService` (`TestTimeService`; set the shared `TestTimeService.CurrentTime`, e.g. `GetTime(2019, 10, 5, 12, 0, 0)`).
- `TestPlaybackDriver` does what `AudioManager` does, on the test thread: `SetPlaylist`, the body of
  `ActionListChangedHandler` on every `CollectionChanged`, `ProcessActions` (pause, stop, prepare, start) followed by
  a tick, `PositionChanged` -> `RecalculateNotifications`, `EndReached` -> `NotifyEndReached`.
  `AdvanceTo(ms)` moves the playing `TestPlayerProducer`s and the wall clock by the delta, then ticks;
  `Seek(prod, ms)` sets the play position (a main producer moves the playlist clock); `ReachEnd(prod)` is a natural end.
  `Started` / `Stopped` record names. `EditsDone()` is the place for the library's future per-burst reconcile call.
- `CreateCollection` syntax: `P`/`p` producer (main/parallel), `E`/`e` effect; `Name:secs` duration (default 10 s,
  doubling); after `-`: `S`/`E`/`B` from start / after end / before end of the producer above, `s`/`e`/`b` of the
  action above, `p<secs>` playlist clock, `w<secs>` time of day (seconds since midnight), `m` manual; number = delay.
- Pending triggers: `TestMessageLog.PendingTriggers` = "name@playlist-ms" sorted by time, "name@HH:mm:ss" for the
  time of day; it is the last `LogTriggerInfo` report, so it is only current after a library call that reports.
  `TestMessageLog.TriggerMessages` holds the `LogTriggerMessage` texts.
- `AudioManager` itself is not deterministically testable: it queues every operation to the thread pool, ticks with a
  `Timers.Timer` and posts back through the `SynchronizationContext` of its creator. Do not test through it.
- `TestAction` / `TestActionProducer` lists (`TestPlaylistUtility.CreatePlaylist`) suit `NotificationCollection` and
  library tests without a collection; they have no `PositionChanged`/`EndReached` behaviour.

## Output mixer tests (device hosts)

- Fixture: register `New OutputDeviceHosts()` as `IOutputDeviceHosts`, outputs = `TestFailingOutputInterface`
  (`DeviceKey` shared = one device, `IsExclusive` = like ASIO, `HostSampleRate`, `OpenDelayMilliseconds` = slow open on
  the host's thread, `ThrowOnInit`); `CloseAll` in cleanup. Patterns: `OutputDeviceHostsTest.vb` (registry rules,
  show-start wait timed with `Stopwatch`, resampling messages, level line), `OutputDeviceHostTest.vb` (one host).
- Opens are asynchronous: `SpinWait.SpinUntil(..., 5000)` on `Players` (copy under `SyncLock output.Players`);
  `IsDeviceInUse` is set before `Acquire` of a waiting sound returns. A device player never reads by itself: an
  input stays attached until the test reads `Players(..).Provider`. `CloseAll` waits up to 3 s per host still in a
  slow open: keep `OpenDelayMilliseconds` short.
- `TestInputStream` / `TestInputStreamProvider` give 44.1 kHz PCM32: a 48 kHz `HostSampleRate` resamples it.
- `Acquire` returns a claim: `Release` it (cleanup's `CloseAll` covers a failed assertion).
- NAudio 2.4 IL: `WaveFormatExtensible(rate, bits, channels, Optional mask = 0)`; mask 0 = first n speakers, bits 32
  = IEEE float sub-format, else PCM. `XmlSerializer` writes base-class members first, then declaration order.
- `Shared` is a keyword: no local of that name (`sharedOutput`).

## Traps

- `PlayerTests/Audio tests/AudioLibraryTest.vb` and `AudioManagerTest.vb` are `<None Include>` in the project: not
  compiled, stale against today's API.
- `PlayerActionCollection` raises every list change twice (two handlers on `mItems.ListChanged`); its own
  structure handler runs first, and `ArrangeStructure` raises nested `Replace` events (ReferenceAction changes).
  Filter on the event kind when recording.
- A `Remove` event carries `[Nothing]` in `OldItems`; a move in the UI is `RemoveAt` + `Insert`.
- A property declared in a derived class (`StartPosition`, `StopPosition` of `PlayerActionFile` or
  `TestPlayerProducer`) arrives with `ChangedProperty = Nothing`; base-class properties come with their descriptor.
- `Resume` is a VB keyword: do not name a helper so.
- `Assert.AreNotSame` with two different static types needs `(Of Object)`; `List(Of String).Count(lambda)` does not
  compile (use `Where(...).Count()`).
- New files written with the Write tool are LF without BOM: convert to UTF-8 BOM + CRLF before finishing.
