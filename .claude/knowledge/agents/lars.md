# Lars - notes

- New test files: Write tool, then convert in PowerShell (BOM + CRLF); list in `PlayerTests/PlayerTests.vbproj`.
- VB is case-insensitive: a local named `file` hides `File` (BC30456 on `File.Exists`); name locals `filePath`, `deepPath`.
- Test files that use `NextPlayer` types need `Imports NextPlayer`; `IAudioChannelStorage` needs `Imports AudioChannelLibrary`.
- `System.Configuration.ConfigurationManager` must be written in full (clash with `NextPlayer.ConfigurationManager`).
- Recent playlists tests: `TestRecentPlaylistStore` (Utility) is the in-memory store; `TestSynchronizationContext` (AudioLib helpers) queues posts until `RunAll()`.
- `AppConfiguration` cannot be touched from PlayerTests, not even a Shared method: its static `Instance` loads the app.config environment section (NullReferenceException in `LoadSettings`, TypeInitializationException). Anything a test needs must live outside that class.
- `player.ps1 build` then `test "<filter>"` with `|` between `FullyQualifiedName~X` terms works; ~10 s each when only tests changed.
- `AudioOutput.Links(idx)` is an `AudioChannelLink` (has `GetOrCreateMapping`); `Links.GetLink(l, p)` returns the interface `IChannelLink` (cast needed). `TestTripleOutputInterface` exists for 3-device environments.
- Edit tool keeps BOM/CRLF; SoundPositionUtility.vb has no BOM originally. Module-level SoundPositionUtility reads IVolumeConfiguration once: set it first in tests.
- Repo `bin\Debug` may be locked by the user's player: build/test only through the lead's worktree script (`wt-run.ps1 -Build` / `-Test "<filter>"`); full run is `player.ps1 test` inside the worktree (empty filter gives no output).
- Edit tool trims trailing spaces of `new_string` (`others = ` lost its space): re-grep such lines. New files: Write, then PowerShell convert to BOM + CRLF.
- `WaveformStorage.AddSampleListToCache` size uses `Let sl = Nothing` + ByRef TryGetTarget: reports 0 always (tests must not wait on SampleCacheSize).
- `AppConfiguration.<Shared member>` from tests throws TypeInitializationException; test the setting through `GetSettingProperty` instead.
- Output mixer tests: `TruePeakCache.Default` is static, reset it in cleanup; `NAudioPlayerOutputTest` reaches a 48 kHz host with `TestFailingOutputInterface With {.HostSampleRate = 48000}` and `GetMixer(output).Inputs.Single()`.
- A test signal that starts and ends with a full-scale step overshoots at the edges in `TruePeakMeter` (quarter-rate sine measures 1.4328, not sqrt 2 = 1.4142).
- VB auto-properties cannot have `Private Set` blocks: use a backing field and a ReadOnly property.
- Playback test files (`MissingFilePlaybackTest`, `DisabledTrackTest`) share one helper set (`CreatePlaylist`, `CreateEffectRowsPlaylist`, `Item`, `Producer`, `Effect`, `Play`, `AdvanceTo`, `Pending`); `TestMessageLog.Informations` is in `AudioLib helpers`.
- Console output of one test: run `vstest.console.exe PlayerTests.dll /Platform:x64 /Settings:Tests.runsettings /TestCaseFilter:... /logger:"console;verbosity=detailed"` directly.
