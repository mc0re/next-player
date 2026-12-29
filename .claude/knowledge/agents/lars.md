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
