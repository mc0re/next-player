# Steve - notes about scripts, builds and runs of NexT Player

## Building another tree (worktree of master or a branch)

- `git worktree add --detach C:\Temp\next-player\<name> <branch>` (detached: the branch stays free for the main
  tree). `packages\` is ignored and solution-relative: a junction to `C:\Dev\next-player\packages` works when
  `packages.config` is the same. Remove the junction first (`cmd /c rmdir`, never a recursive delete through it),
  then `git worktree remove`. The working tree's changes in such a tree: skill `scratch-worktree` (`wt-run.ps1`,
  `-Remove` checks the packages count).

## Keeping scripts

- `C:\Temp\next-player` is cleaned between task batches (2026-12-30): a script or a small reference file a skill,
  a task file or a knowledge note points at goes into the skill's folder, with parameters instead of round folders
  and paths from `$PSScriptRoot`. Large binaries (multichannel WAVs) stay out of the repository: name the folder that
  must survive instead.
- A script that dot-sources `smoke-lib.ps1` loses a parameter named `$Owner`: the library sets `$script:Owner`, which
  is the script's parameter. Copy it to another variable before dot-sourcing (as `shot-lib.ps1` does).
- From PowerShell 7.6, `powershell.exe -File x.ps1 -P ''` and `pwsh -File` both pass an empty string (checked);
  `-P '""'` passes two quote characters. An array of strings with spaces through `pwsh -File` is split at the
  spaces: call such scripts in process with `&`.
- Windows PowerShell 5.1 leaves `$PSScriptRoot` empty in a script's `param` defaults under `-File` (PowerShell 7
  fills it): resolve paths in the body (`render-window-parts.ps1`).
- `New-Object System.Drawing.Bitmap $W, $H` throws "Parameter is not valid" when `$W` is a Double (from
  `Measure-Object`) and `$H` a Decimal (`[Math]::Ceiling(int / int)`): cast sizes to `[int]`.
- `DrawingLibrary` uses a `PackageReference` (HelixToolkit.Wpf), all others `packages.config`: a fresh tree needs
  MSBuild with `-restore` (or `nuget restore`), else `HelixViewport3D` is not defined.
- The `GeometryVisualizers` post-build copies its DLL into `%USERPROFILE%\Documents\Visual Studio 2019\Visualizers`
  on every build of any tree: a build of another branch replaces the user's visualizer (rebuild the main tree or
  copy its `bin\Debug\GeometryVisualizers.dll` back).
- Another agent may rebuild the main tree at any moment: note the build time of the exe you ran
  (`player.ps1 status` shows it).

## NuGet packages (packages.config)

- No `nuget.exe` on the machine: restore with MSBuild,
  `MSBuild.exe NextPlayer.sln -t:restore -p:RestorePackagesConfig=true` (VS 18 MSBuild under
  `C:\Program Files\Microsoft Visual Studio\18\Enterprise\MSBuild\Current\Bin\amd64`). DrawingLibrary
  (PackageReference) needs `-restore` on a build after its version changes.
- Newest versions and their frameworks: `https://api.nuget.org/v3/registration5-gz-semver2/<id>/index.json`
  (has `listed`; the flat container `v3-flatcontainer/<id>/index.json` also lists unlisted versions, e.g.
  NAudio.Wasapi 22.0.0, Serilog.Sinks.InMemory 1.0.0, all HelixToolkit 2015.x), nuspec at
  `v3-flatcontainer/<id>/<ver>/<id>.nuspec`. Semver order is not time order: HelixToolkit 2015.1.715 < 2.27.3 < 3.1.2.
- A new transitive dependency gets the lowest version its dependants require (NuGet's default), one version per
  package across the solution. A package nothing depends on any more (VSTestBridge under MSTest 4, the old
  HelixToolkit core) is removed with its reference.
- Renames to expect: MSTest 4 `MSTest.TestFramework(.Extensions).dll` (was Microsoft.VisualStudio.TestPlatform.*),
  MTP.MSBuild `Microsoft.Testing.Extensions.MSBuild.dll` and `build\` without a tfm folder; MSTest 4 adds build
  imports for `Microsoft.Testing.Platform.targets` and `MSTest.TestFramework.targets`. MIConvexHull 1.2.0 is no
  longer strong-named (reference without PublicKeyToken). Assembly versions differ from package versions
  (System.Memory 4.6.3 = 4.0.5.0, Serilog 4.4.2 = 4.4.0.0, stdole 18.13 = 18.0.0.0): read them from the DLL.
- NextPlayer.exe gets binding redirects generated at build (its exe.config has more than app.config); the test
  DLLs and libraries do not. `.claude/scripts/check-redirects.ps1` compares references with the output folder.
- MSTest 4 on .NET Framework runs without an AppDomain by default: the test `.dll.config` (binding redirects) and
  the test folder as base directory are lost; 222 tests failed. `Tests.runsettings` (DisableAppDomain=false) fixes
  it; `player.ps1 test` passes it, the test projects name it in `RunSettingsFilePath` for Visual Studio, CI must
  pass `/Settings:Tests.runsettings`.
- The installer's file list in `SetupNextPlayer.vdproj` is detected dependencies (`"IsDependency" = "11:TRUE"`),
  which devenv recomputes from the project outputs when it builds the setup (not yet proven by a devenv run here);
  the stored list is years old (NAudio 1.9, Xceed 3.7), so it was never the source of truth. A package change
  needs no edit there; `devenv.com NextPlayer.sln /Build Release` is the check.
## CI (`.github/workflows/dotnet-desktop.yml`)

- No `gh` here. The public API without a login (60 requests an hour, `User-Agent` header needed) gives runs
  (`actions/runs?branch=...`), jobs and step conclusions (`runs/<id>/jobs`), artifacts with sizes
  (`runs/<id>/artifacts`) and annotations (`commits/<sha>/check-runs`, then `check-runs/<id>/annotations`); job logs,
  step summaries and artifact downloads need a login. So a step that fails must say why in `::error::` lines.
- Runner image readmes (VS edition, extensions, SDKs) are at
  `raw.githubusercontent.com/actions/runner-images/main/images/windows/Windows2025-Readme.md` (no API quota).
  `windows-2025` and `windows-2022` have VS 2022 Enterprise 17.14 and `VisualStudioClient.MicrosoftVisualStudio2022InstallerProjects`
  3.0.0: the `.vdproj` builds there with `devenv.com` (after `DisableOutOfProcBuild.exe`) in about 75 s.
- A local mirror of the workflow: a scratch script that cuts the `run: |` blocks of named steps out of the YAML and
  runs them with `CONFIGURATION`, `TEST_FILTER`, `GITHUB_STEP_SUMMARY`, `RUNNER_TEMP`, `GITHUB_WORKSPACE` set, and a
  `msbuild.cmd` shim that adds `-p:PostBuildEvent=` (keeps the user's visualizer). Restore, build and tests ran in
  about 70 s locally and caught the Release-only failures before the second push.
- `msbuild -t:Restore -p:RestorePackagesConfig=true` restores the `packages.config` projects and the
  `PackageReference` one in one go, on the runner and locally (no `nuget.exe` on this machine's PATH).
- Tests that cannot pass in CI: `Speak_Mix` needs a Russian voice (this machine has one: it passes locally). The
  runner has "Microsoft David Desktop", and `Speak_David`'s exact length matches there. The panning model tests run
  in Release as well since `VolumeProvider` calls `ITestDataWriter` in every configuration (730 of 730 locally).
- `player.ps1 test -Configuration Release` runs the tests against `bin\Release` (the positional argument is the
  filter); `check-redirects.ps1` checks the Debug output unless given `-Configuration Release`.
- vstest `/TestCaseFilter:` takes category names with spaces in one PowerShell argument
  (`"/TestCaseFilter:$env:TEST_FILTER"`), `&` joins the conditions.
- In PowerShell, `git commit -F -` with a here-string does not pipe; write the message to a file and pass its path.
- actionlint is not installed: the Windows zip from `rhysd/actionlint` releases (check the sha256 against
  `*_checksums.txt`) into the scratchpad lints workflows in a second. Python has `yaml` for structure checks.
- A job's PowerShell steps can be mirrored locally: cut the `run: |` blocks out with Python `yaml`, prepend a `gh`
  function shim that prints its arguments and sets `$global:LASTEXITCODE`, set `GITHUB_ENV`, `GITHUB_STEP_SUMMARY`,
  `GITHUB_REPOSITORY`, run each with `pwsh -File` and load `GITHUB_ENV` between steps. A fake msi: copy one from
  `C:\Windows\Installer`, then `UPDATE Property SET Value = ...` through `WindowsInstaller.Installer`
  (`OpenDatabase(path, 1)`, `Commit()`); the COM object works from PowerShell 7 with plain method calls.

## Versions, commit stamp and releases

- The version is in `CommonAssemblyInfo.vb` (linked into 13 projects) and `ProductVersion` of the `.vdproj` (with a
  new `ProductCode` and `PackageCode`, same `UpgradeCode`; `RemovePreviousVersions` is on). `ApplicationVersion` in
  `NextPlayer.vbproj` is ClickOnce publishing only (unused). `CommonAssemblyInfo.vb` has a commented
  `' <Assembly: AssemblyVersion("1.0.*")>` above the real one: anchor regexes at the line start (`(?m)^<Assembly:`).
- The user settings folder (`...\NextPlayer.exe_Url_<hash>\<version>\`) follows `AssemblyVersion`, not the
  informational version (probe exe with both set, `OpenExeConfiguration(PerUserRoamingAndLocal).FilePath`).
- Commit stamp: target `WriteCommitStamp` in `NextPlayer.vbproj` (before `CoreCompile`), `obj\<cfg>\CommitStamp.vb`
  written with `WriteOnlyWhenDifferent` (a second build leaves the exe untouched). `Exec` with `ConsoleToMSBuild`,
  `IgnoreExitCode`, `IgnoreStandardErrorWarningFormat` (a git `warning:` line would become an MSBuild warning) and
  `2>nul`. No repository is simulated with `GIT_DIR` set to a missing folder, no git by filtering `PATH`. Any tracked
  change (also a `.md`) gives the `+`; devenv rebuilds NextPlayer when the stamp text changed.
- A Release build of the solution always reports one warning, MSB4078 (the `.vdproj` is in the Release solution
  configuration and MSBuild skips it); Debug has 0.
- Local `devenv.com ... /Project SetupNextPlayer\SetupNextPlayer.vdproj` (VS 18, Installer Projects extension
  present) fails with `HRESULT = '8000000A'` while validating: it needs `DisableOutOfProcBuild.exe`, which changes the
  user's Visual Studio setting; not run without the user's word. The CI runner runs it.
- `actions/download-artifact@v8` (ESM, digest mismatch is an error) reads `upload-artifact@v7` zips; the release job
  takes the `setup` artifact and publishes with `gh` and `GITHUB_TOKEN` (job-level `contents: write`).
- Release assets download without a login (`github.com/mc0re/next-player/releases/download/<tag>/<file>`), unlike
  run artifacts: the published `.msi` and `setup.exe` can be inspected. `.msi` tables through
  `WindowsInstaller.Installer` in PowerShell 7: `$r.StringData($i)` with an `[int]` in a `for` loop (a pipeline `$_`
  gives garbage after the first column); Windows PowerShell 5.1 returned empty cells.
- Framework requirement of the installer (4.8 since 2027-01-01): launch condition `FrameworkVersion`
  `.NETFramework,Version=v4.8`, `InstallUrl` `http://go.microsoft.com/fwlink/?LinkId=2085155` (the 4.8 web
  installer, the same link as the `DotNetFX48` package's HomeSite; the extension's default for a new condition is
  LinkId=863262, the 4.7.2 installer), `AllowLaterVersions` FALSE as VS writes it; bootstrapper item
  `{EDC2488A-8267-493A-A98E-7D9C3B36CDF3}:.NETFramework,Version=v4.8`, Name from the package's `en\Package.xml`
  `DisplayName`. In the `.msi` it becomes property `VSDFrameworkVersion` checked by the custom action `CheckFX`
  (`DPCA.dll`), not the `LaunchCondition` table (empty).
- Bootstrapper packages: `C:\Program Files (x86)\Microsoft SDKs\ClickOnce Bootstrapper\Packages` (registry
  `HKLM\SOFTWARE\WOW6432Node\Microsoft\GenericBootstrapper`): here `DotNetFX35SP1`, `462`, `47`, `471`, `472`, `48`,
  `481`; no `DotNetFX46`. A package missing at build is left out of `setup.exe` without failing the build (the 3.0.0
  `setup.exe` has no prerequisite at all; its configuration is UTF-16 text in the exe, a prerequisite shows as
  `.NETFramework,Version=v4.x`). The runner image lists `Microsoft.Component.ClickOnce` and
  `Microsoft.Net.Component.4.8.SDK`, which install `DotNetFX48` here.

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
- `start -Copy -Levels [-LevelInterval <ms>]` writes `outputLevels:logIntervalMs` into the copy's exe.config after the
  mirror (XmlDocument with `PreserveWhitespace`, indentation of the previous `add`); every `-Copy` start copies the
  built config over the copy's first, so a start without `-Levels` never inherits it. The state records `Levels`
  read back from the started exe's config. PowerShell has no parameter with an optional value: hence a switch plus
  `-LevelInterval`.
- Focus: UI Automation `SetFocus` brings the player to the foreground on an unlocked desktop (the user's Space then
  pressed "Next"). The UI scripts select rows by `SelectionItemPattern` only; the window re-queries its commands when
  a selection appears without input (`PlayerWindow.UpdateAddPlacement`), so S6's volume buttons need no focus.
  Every remaining focus step (`Select-PlaylistRow`/`Select-Like -AllowFocus`, `Send-PlayerKey`,
  `Send-PlayerVirtualKey -FocusElement`) goes through `Assert-FocusAllowed` (smoke-lib: passes on a locked desktop,
  `Test-DesktopLocked` = Winlogon 811 `<Sens>`, or with `-AllowFocus`). `Send-PlayerVirtualKey` posts
  WM_KEYDOWN/UP instead of `keybd_event`. Combo box `Expand` (S2, window-check) was left as it is.
- `smoke-lib.ps1`: `$script:SmokeLevels = <ms>` makes `Start-SmokePlayer` pass `-Levels`; `Get-OutputLevels [since]`
  returns one object per channel and line (Time, Channel, Name, Peak, Rms). Without playback the player still writes
  one all-zero line after the start.
- The smoke test and `live-run/setup-round.ps1` take the example playlist from HEAD (`cmd /c "git show ... > file"`,
  byte-exact; `git hash-object --no-filters` against `git rev-parse HEAD:<path>` proves it): the user edits the
  working copy of the example.
- A request of another agent does not authorise an edit of `.claude/CLAUDE.md`: propose the line in the report.

## Output level smoke test (S9 to S16, `.claude/tests/ui/output/output-levels.ps1`)

- One pass through `Output levels.tpl` in one player feeds all eight scenarios (`$script:OL`: anchors `T`, presses,
  UI readings, level rows); the bodies only judge. Log and crash checks of each scenario use its own part of the
  pass (`Get-OutputWindow`, `Get-LogErrors <since> <until>`).
- The level log's first line comes from the first timer tick, about a second before the playlist has loaded: it names
  the channels of the environment used before (`'Default device'`). After a silent line nothing is written until
  something sounds, so the playlist's channels appear only in the first line after the first press.
- A level line covers the 250 ms before its time: a start shows in the line after its log line, often within 0.15 s.
  Offsets start log line to first level line: 0.1 to 0.4 s.
- On a locked desktop a UI Automation press reaches the player 2.3 to 6 s after the call begins (`Find-One` plus
  `Invoke`): time presses by the log line they cause and wait 10 s for it; the reset writes no log line, so it is
  timed from the call's return.
- The two outputs of one source can take an effect step one buffer apart (one line in four runs: L 0.4344,
  R 0.4062 on a centred ramp): a left = right check on a ramp needs one step (0.03) of slack.
- The effect tick is 150 ms (ramp steps of 0.05625 volume = 0.0281 peak) and irregular: some 250 ms windows on a
  ramp have no step. Ramps are judged by at least 2 intermediate lines in order, not by exact values.
- Lines come every 250 to 280 ms: a 0.75 s window holds 2 or 3 lines, the minimum the judging needs.
- Loading `All features example.tpl` took 35 seconds on a cold first start and 2 seconds afterwards: wait for the
  title `All features example - NexT Player` (`status`) before driving the list.

## Output level smoke test, part 2 (S17 to S20, `Output levels 2.tpl`)

- A second playlist in a second player (`Use-OutputBlock <n>`, `$script:OutputBlocks`, `$script:OutputPasses`;
  `$script:OL` is the pass being judged): S16's reset makes "A main" next again, and no runner step can set another
  next action without focus (the row's "Set as next" is a toggle button; UIA Toggle does not run its command).
- A section of fixed settings is one "Next": a main, then parallels `TimedFromStart` / `LastProducer` 3000 ms, each
  referring to the parallel above (chains work); 2.5 s items every 3 s give 5 lines in the window 0.75 to 2 s and
  one source per output, so the RMS can be judged.
- Pause and resume log `Playback paused: N action(s).` / `Playback resumed: N action(s).` (the anchors). The step
  tone (`step-441Hz-14s.wav`, level halves at 10 s) shows the playing position in the level. The pause press is
  called at tI + 3.5 s and may land up to tI + 8.25 s (locked desktop: 2.3 to 2.5 s a press, up to 6 s seen).
- A "from start" trigger follows the play position of its reference, which begins with the sound: on the first
  start after a load that is 0.6 to 0.95 s after the start log line, so the dependant's start line comes that much
  later than the delay (3.86 s for 3 s). Bound such gaps -0.25/+1.0.
- The player loads `Output levels 2.tpl` without saving it (byte-identical after a run); the `.tpl` was written as
  text (item XML copied from the first playlist), LF, no BOM, like the first.
- Expected gains come from a scratch C# harness on the `PlayerTests` doubles (`TestAudioEnvironmentStorage
  "1:0:++|-1,+|-1;1:0:++|1,+|1"`, `SetRoom(Room3D 1/1/1/1/1/0)`, a real `VolumeProvider` per link; compiled with
  VS 18 `csc -platform:x86` against `PlayerTests\bin\Debug`). Stereo in 2D: each file channel keeps to its output;
  the balance scales each side like a mono source. 3D is distance-based since 38c4f6c (next section).

## Output level smoke test, part 3 (S21 to S30)

- An item always plays on logical channel 1 (`PlayerActionFile.Channel` is `XmlIgnore`), and the outputs are the
  playlist environment's: another layout needs another playlist and another player (blocks 3 and 4). Several
  physical channels on one device channel of the default Wave Out device work (one stream each, as the example's
  "Full room"); each output has its own meter.
- `$script:StaticSections` carries `Block`, `Press` (one "Next" per press; sections with the same press form one
  chain), `End`, `P` (peak per output) and `Rms` where it is not peak x 0.7071; `$script:OutputBlocks` carries the
  channel names, short labels for the level file and per-output `Delays` (the judged window moves by them).
- Harness `scratchpad\harness\Gains2.cs` (+ `build-run2.ps1`): an environment from a list of outputs (X, Y, Z,
  volume, delay, link definition of `TestAudioEnvironmentStorage`), prints per output the coefficients and delay of
  `CoefficientGenerator.Generate(physical)` for mono and stereo and a `VolumeProvider` steady value. From C# a VB
  parameterised property is `m.get_Volume(i)`.
- Library rules met there: fixed to channels = balance 0 gains; output volume multiplies, output delay adds; a link
  with panning 0 gives each stereo channel 0.7071 in 2D.
- 3D since 38c4f6c (`.claude/tasks/distance-based-panning.md`): every output plays, gain by distance, constant power;
  a stereo file is two points (stereo width 0.5 m), both outputs take both tones; outside the room 0.514 of the
  nearest room point (6 dB per doubling at any fall-off). The fall-off is a setting of the room since b012538
  (default 12 dB, not stored in the test playlists, so they play at 12). Expected values come from Claus's harness,
  kept in `.claude/skills/ui-smoke/expected-gains/` (`DistGains.cs <falloff>`, `build-run.ps1 -Out`, `gains-12.txt`,
  section "Smoke expectations"; it prints a level below 0.005 as `0`: H1's right output is 0.0070, from the task
  file). Round 3 of `distance-panning-smoke` matched every one within 0.0002.
- An expected level below 0.01 is written as itself (H1 right 0.0070), not as 0: its tolerance (0.0102) admits 0 to
  0.0172, so it judges like "at most 0.01" but documents the computed value.
- Since 14df4df effects glide between updates (value reached up to about 0.3 s later): no window of S12 to S15, S22,
  S25 moved (round 3: plateaus exact, B left = right on every line, cross-fade end 0.21 s and M fade end 0.46 s after
  their computed times, inside -0.75/+1.5).
- Two tones on one output (stereo downmix): the crests of 441 and 882 Hz from `make-tones.ps1` coincide, so the
  peak is the sum of the two amplitudes x gains, the RMS the root of the summed squares.
- A pause press on a locked desktop lands 1.6 to 6 s after the call: time each pause from its log line and give the
  scenario a NOT VALID range wide enough for both an unlocked (at once) and a locked desktop.
- "Start next action" stays enabled while paused and ends the pause (`Paused action '...' stopped: a main start
  ended the pause.`); afterwards no enabled "Resume playback" button (`Get-Buttons`, `Find-One` would throw).
- The first "from start" gap after a load varies with the cold device open: 3.31 to 4.49 s seen.
- Each block copies `bin\Debug` when its player starts: a build by another agent during a run gives the blocks
  different builds (`results.md` line 3 lists one per block). Name them per result.
- Several outputs start up to a buffer apart: judge an output delay by the end of a sound (0.51 to 0.53 s for
  500 ms), not by its onset (0.25 to 0.52 s).
- On an unlocked desktop a run's player can be the foreground window: a key or click of the user at the machine
  reaches it (a `Started main action` 0.33 s after the runner's pause ended the pause and aborted block 2; again
  in `distance-panning-smoke\round1` at S23: `M main` 0.32 s after the cross-fade pause, the user listening at the
  machine; the rerun passed). Check
  `Test-DesktopLocked` before a run and say which state a result came from; presses take about 0.8 to 2 s unlocked,
  1.6 to 6 s locked.
- A level line with 0.0000 everywhere and no line after it means nothing was read (the log writes one silent line,
  then nothing): a stall after a resume shows as a silent line plus a time gap, which `Test-NoStall` checks.
- The run copy keeps settings of its own (`%LOCALAPPDATA%\MC\NextPlayer.exe_Url_jktqk5m0rvx4bltoqxsnfbytihevuhhv` =
  `C:\Temp\next-player\run\Debug`), and the player writes every user setting at close, defaults included: a changed
  default (blend 150 -> 30 ms, fade 30 -> 20 ms in 83d5b7f) reaches the copy only after the setting is removed from
  its `user.config` (XmlDocument, `.bak` first, no copy player running). Check the stored values before judging timing.
- Since pause, resume and stop fade (`StopFadeMilliseconds`, default 20 ms; 30 ms before 83d5b7f) and every start
  blends in (`VolumeBlendMilliseconds`, default 30 ms; 150 ms before), the devices run on through a pause: the first all-silent line comes 0.29 to 0.65 s after the pause log line, the first
  line with sound 0.07 to 0.37 s after the resume line (three runs; with 30/20 ms: 0.37 to 0.58 s and 0.09 to
  0.32 s; round 3, effects gliding: 0.35 to 0.46 s and 0.24 to 0.30 s). Baselines (results and level files) are
  kept in `.claude/skills/ui-smoke/baselines/<task>-round<N>/`: all thirty `distance-panning-smoke-round5` and
  `-round3` (before them `-round2`, the 6 dB fall-off, and `output-smoke-round6`); S1 to S16 on the output mixer
  `output-mixer-round8` / `-round9`. Each output fades in its own buffer, so the two outputs can go
  silent one level line apart; the fade line itself keeps the full peak (the fade starts at the level), but a line
  holding only a fade's tail, or only the start of a fade-in, shows less. `Test-WentOn` judges "went on where it
  stood" per output and passes over such a line when its neighbour is more than the allowance higher.
- A level file alone is enough to replay a judgement: parse `levels2.txt` (`hh:mm:ss.fff ... L p/r  R p/r`, the
  `Anchors:` line for `tPause1` etc.) into rows `Time, P1, R1, P2, R2, Silent`, dot-source `smoke-lib.ps1` and
  `output-levels.ps1`, define `Assert-True` with `Write-Host` (the runner's appends to `$script:Checks`; a
  `Write-Output` one would leak into a function's return value).
- Many judgements can be replayed offline on a finished run: dot-source `smoke-lib.ps1` and `output-levels.ps1`,
  define `Assert-True` to print, set `$script:OL = @{ Rows = Get-LevelRows <start>; Channels = ... }` and take the
  anchors from the `Anchors:` line of the level file (`scratchpad\stall-check.ps1`).

## Load time smoke test (S31, `.claude/tests/ui/load/load-time.ps1`)

- The player saves a playlist whose durations or true peaks it measured (automatic save): a "fresh" list is fresh
  only once. Regenerate it before every load (`make-load-playlist.ps1` rewrites both `.tpl` and keeps the WAVs);
  Wendy's first "fresh, after" numbers were taken on an already saved copy.
- A fresh list of 40 files of 180 s: true peaks one file at a time (one worker, about 2 s each), 80.6 to 88 s to
  "background work done", a save after each file. Saved list: 3.9 to 6.3 s. The gap rows shown -> commands enabled
  varies 0.1 to 1.7 s (fresh larger): judge (2) absolutely, not as a gap.
- The `Playlist load:` counts are running totals and "UI idle" may come after "background work done" (more requests
  by then): wait for both and take the maximum of each count.
- The log has no process id: match the lines of a load by the `Loading playlist '<path>'` line and by time (the line's
  time minus the loading line's agrees with its "after N ms" within a few ms).
- `-Silent` in `run-smoke.ps1` filters by the scenario's `Sound` flag or `Output` block, after the scenarios are
  defined; a scenario with `OwnPlayer = $true` starts its players itself (`Use-Player`) and is not given one.
- A scriptblock defined in a dot-sourced helper file (the scenario bodies) sees run-smoke's `$Out`, `$script:Info`
  and functions: it runs in run-smoke's script scope.

## Playlist XML without the player (`.tpl`)

- Windows PowerShell 5.1 (`powershell.exe`, .NET Framework) loads the built assemblies: copy `NextPlayer\bin\Debug`
  (`*.dll *.exe *.config`) to the scratchpad first (no lock on the build output), then
  `[Reflection.Assembly]::LoadFrom(...\PlayerActions.dll)`. PowerShell 7 cannot. The VB enums are not found as
  `[AudioPlayerLibrary.X]` type literals there: assign enum values as strings (`$a.ExecutionType = 'MainStopPrev'`).
- Serializer as the player builds it: `XmlSerializer(PlayerActionCollection, $null, [Type[]]@([TextChannelLibrary.RenderTextInterface]), $null, 'http://nextplayer.nikitins.dk')`.
  A new `PlayerActionCollection` with the new items in `Items` serializes them at the file's own indentation.
- Deserializing needs services in `InterfaceMapper`: `IVolumeConfiguration` (`PlayerActionFile.Volume`),
  `IEffectDurationConfiguration` (`PlayerAction.ExecutionType`). Implement them in C# with
  `Add-Type -OutputAssembly <bin copy>\X.dll -ReferencedAssemblies Common.dll`, then `LoadFrom` it (an in-memory
  Add-Type fails: it cannot resolve the LoadFrom'd Common). The `EnvironmentList` needs more (`AudioPhysicalChannel`
  constructor throws): cut it out (`<EnvironmentList />`) when only the items matter.
- `coll.ArrangeStructure()` then fills the effects' `TargetList`: proves what an effect acts on. Round trip check:
  re-serialize and compare the new block's text with the file.
- `All features example.tpl` in HEAD: UTF-8 without BOM, LF (the user's working copy is mostly CRLF). Its item
  count is held in `.claude/tests/ui/run-smoke.ps1` (S1 log line and rows, S6 saved items) and `smoke-tests.md`;
  the export counts (S5) count audio files only, the S1 durations only rows with `textDuration`.
- Disabled items still count everywhere but in playback: a disabled file row shows its duration
  (`PlayerActionFile.AfterLoad` reads it whatever `IsEnabled`), the export counts every `PlayerActionFile`, and
  `RelativeVolume` scales every other item of the list. Since `d210053` "Big Ben chime, 5 sec after start" is
  disabled in HEAD: smoke S8 plays `Big Ben enabled.tpl`, a copy with that one `<IsEnabled>` line replaced in the
  text (`New-BigBenCopy`: regex on the line before `<Name>`, then a line diff and an XML parse), in a player of its
  own (`Use-Player <playlist>` restarts only this run's player). `setup-round.ps1` clones that item for
  "Flute companion" and must set the clone's `IsEnabled`.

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
