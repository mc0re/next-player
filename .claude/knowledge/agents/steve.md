# Steve - notes about scripts, builds and runs of NexT Player

## Building another tree (worktree of master or a branch)

- `git worktree add --detach C:\Temp\next-player\<name> <branch>` (detached: the branch stays free for the main
  tree). `packages\` is ignored and solution-relative: a junction to `C:\Dev\next-player\packages` works when
  `packages.config` is the same. Remove the junction first (`cmd /c rmdir`, never a recursive delete through it),
  then `git worktree remove`.
- `DrawingLibrary` uses a `PackageReference` (HelixToolkit.Wpf), all others `packages.config`: a fresh tree needs
  MSBuild with `-restore` (or `nuget restore`), else `HelixViewport3D` is not defined.
- The `GeometryVisualizers` post-build copies its DLL into `%USERPROFILE%\Documents\Visual Studio 2019\Visualizers`
  on every build of any tree: a build of another branch replaces the user's visualizer (rebuild the main tree or
  copy its `bin\Debug\GeometryVisualizers.dll` back).
- Another agent may rebuild the main tree at any moment: note the build time of the exe you ran
  (`player.ps1 status` shows it).

## Running the player (`.claude/scripts/player.ps1`)

- One recorded player per machine in `C:\Temp\next-player\player.json` (pid, process start ticks against pid reuse,
  owner, start time, exe, source exe and its build time, playlist). Kept after the player exits, so `crashes` knows
  the start time; `stop` deletes it. ConvertFrom-Json turns ISO dates into DateTime: times are stored as
  `yyyy-MM-dd HH:mm:ss` strings and ticks.
- A script run with `&` in the same session ends with `exit` only itself, but a `throw` reaches the caller; with
  `pwsh -File` both give exit code 1. `pwsh -File x.ps1 -List A,B` passes one string `A,B`: split it.
- "Application Error" event 1000: `Properties[8]` is the pid in decimal (the message shows it in hex), `[3]` module,
  `[6]` exception code, `[7]` offset, `[10]` exe path. The ".NET Runtime" event comes about a second earlier.
- The log rolls over at about 100 KB: `C:\Temp\NextPlayer.log`, then `NextPlayer_001.log`, `_002`, ... Read all
  `C:\Temp\NextPlayer*.log` by time (`smoke-lib.ps1` `Get-LogSince` does).
- UI Automation: `GetUpdatedCache` with `TreeScope.Subtree`, `AutomationElementMode.None` and a `TreeFilter`
  (control view and `IsOffscreen = false`) reads the whole window in one call (under a second, also playing);
  `CachedChildren` then walks it. `IsInvokePatternAvailableProperty` works as a server-side condition.

- User settings are `My.Settings` plus the `EnvironmentSection`, both in
  `%LOCALAPPDATA%\MC\NextPlayer.exe_Url_<hash>\<version>\user.config` (`OpenExeConfiguration(PerUserRoamingAndLocal)`).
  `NextPlayer` is not strong-named, so the hash is of the exe path: a player run from another folder has settings of
  its own (defaults at first; `My.Settings.Upgrade` only looks in the same folder). The user's folder belongs to
  `NextPlayer\bin\Debug`.
- Audio channels (physical channels, devices) are stored in the playlist, not in the user settings: a copied player
  plays to the same devices.
- The player needs nothing outside its output folder: skins and help are pack resources, the report templates
  (`*.rdlc`) are copied to `bin\...\Resources\Templates`; the log goes to the absolute `C:\Temp\NextPlayer.log`.
  `bin\<Configuration>\app.publish` (ClickOnce output, 11 MB) is not needed to run.
- `start -Copy` mirrors `bin\<Configuration>` (about 44 MB, a few seconds; robocopy `/MIR` is incremental) to the fixed
  `C:\Temp\next-player\run\<Configuration>`. A fixed path keeps one settings folder and one set of per-app mixer
  entries; a timestamped copy would leave a new `NextPlayer.exe_Url_*` folder per run. While the copy runs, the
  exe and DLLs in `bin\Debug` open for write (checked with `[IO.File]::Open(..., ReadWrite, ReadWrite)`).
- robocopy exits 1 to 7 on success; reset `$global:LASTEXITCODE` after it, or the caller sees a failure.
- Loading `All features example.tpl` took 35 seconds on a cold first start and 2 seconds afterwards: wait for the
  title `All features example - NexT Player` (`status`) before driving the list.

## Audio sessions (Windows volume mixer)

- The player opens its output device when an action is loaded (`NAudioPlayer.Open` -> `CollectLinks` -> `Init`), so
  its mixer session exists right after the playlist loads, before anything plays.
- Output APIs: WaveOut (`WaveOutEvent`), DirectSound and WASAPI shared mode go through the Windows audio engine and
  have mixer sessions; ASIO bypasses the mixer.
- Core Audio from PowerShell 7 works with `Add-Type` C# (`ComImport` interfaces, `[PreserveSig]`), also in an STA:
  `IMMDeviceEnumerator.EnumAudioEndpoints(render, active)` -> `IMMDevice.Activate(IAudioSessionManager2)` ->
  `GetSessionEnumerator` -> `IAudioSessionControl2.GetProcessId`; the session object casts to `ISimpleAudioVolume`
  and `IAudioMeterInformation`. A working helper was written and dropped (not needed: the user's volume is 0).
- A per-app mute or volume persists across runs, per exe path and endpoint, in
  `HKCU\Software\Microsoft\Internet Explorer\LowRegistry\Audio\PolicyConfig\PropertyStore\<key>\{219ED5A0-...}`
  (value `5`, VT_BOOL). Muting the player of `bin\Debug` mutes the user's own later runs: unmute through the API
  while the session still exists.
