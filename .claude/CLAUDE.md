# Project instructions

NexT Player is a theatrical audio player: a performance is prepared as a playlist of actions, and during the show
the operator mostly presses "Next". Visual Basic .NET, WPF, .NET Framework 4.8. The user manual is
`NextPlayer/Resources/LocalHelp.rtf`.

## Solution

`NextPlayer.sln`: classic (non-SDK) projects with `packages.config`; `Option Strict On`, `Option Explicit On`,
`Option Infer On`. Dependencies point downwards in this list:

- `NextPlayer` - the application (`WinExe`; the solution builds it as AnyCPU, so it runs
  as a 64-bit process on a 64-bit Windows): `Windows/` (`PlayerWindow` is the main window, the dialogs),
  `Settings/` (editors of the settings dialog), `Skins/` (resource dictionaries: styles and templates of the
  controls), `Configuration/` (`AppConfiguration`, see its `Readme.txt` for the four kinds of configuration),
  `Audio/` (`NAudioPlayer`), `Waveform/`.
- `WpfResources` - custom controls (`Controls/`), value converters, markup extensions (`ConfigBinding`,
  `SkinBinding`, `PlaylistBinding`, `DelayBinding`), `SkinConfiguration`. `WpfTemplates` - skin colours and the
  skin editor.
- `PlayerActions` - the playlist: the actions (`Data models/PlayerAction*.vb`), `PlayerActionCollection`,
  `AudioManager` (playback control on its own thread; events come back on the creator's thread), PowerPoint
  integration.
- `AudioPlayerLibrary` (`AudioPlaybackLibrary`: what plays when; triggers, delays, parallels),
  `AudioChannelLibrary` (logical and physical channels, output interfaces over NAudio, panning and 3D positioning),
  `TextChannelLibrary`, `TextWindowLibrary` (text windows on screen), `VoiceControlLibrary` (speech recognition
  and synthesis), `RoomDivisionLibrary` with `MIConvexHull` (C#) and `DrawingLibrary` (room geometry),
  `Reports` (printing), `LicenseLibrary`.
- Playlists (`.tpl`) and layouts are XML written by `XmlSerializer` from the model classes: a renamed or removed
  public property changes the file format.
- `Common` - interfaces shared by all (`Interfaces/`), the channel base classes, utilities. `InterfaceMapper` is
  the service locator: `InterfaceMapper.GetImplementation(Of IMessageLog)()`, `InterfaceMapper.SetInstance(...)`.
- Tests: `PlayerTests` (VB, MSTest 3; the one suite for all the libraries), `VoiceControlLibraryTests` (C#, MSTest;
  it needs the speech voices installed on the machine). `GeometryVisualizers` and `GeometryVisualizersTests` are Visual
  Studio debugger visualizers and their console host, not a test suite.
- `SetupNextPlayer` (`.vdproj`) is the installer; only `devenv.com` builds it (see `README.md`, "Release").
  `MigrationBackup`, `SetupInstallShield` and `ShowTextLibrary` are not part of the solution; leave them alone.

## Build, test and run

Everything goes through `.claude/scripts/player.ps1` (run it without arguments for the state; its header lists
all the actions):

- `player.ps1 build [Debug|Release]` - MSBuild of the solution, about a minute. `dotnet build` does not work for
  these projects. Packages are restored already; after a package change run
  `MSBuild NextPlayer.sln -t:restore -p:RestorePackagesConfig=true` (there is no `nuget.exe` here) and
  `.claude/scripts/check-redirects.ps1`. The tests need `Tests.runsettings` (MSTest 4 ignores the binding
  redirects without it); `player.ps1 test` passes it.
- `player.ps1 test [filter] [-Coverage]` - both MSTest assemblies with `vstest.console.exe`, about a minute for
  all the tests (more than 500); `filter` is a vstest test case filter (`"FullyQualifiedName~InputSourceTest"`). `-Coverage` prints the
  line coverage per production assembly and writes `C:\Temp\next-player\TestResults\coverage.cobertura.xml`.
  The tests run from the last build: build first.
- `player.ps1 start [playlist.tpl] [-Owner <name>]`, `status`, `tree [depth] [-All]`, `invoke <text>`,
  `shot <file.png> [-Window <title>]`, `crashes`, `stop` - start the built player and drive it through UI
  Automation. Buttons carry images, so they are found by their exact tool tip (`invoke "Open settings dialog"`;
  only enabled, on-screen buttons); the playlist is the list with the automation id `Playlist`. `tree` reads in one
  cached call and works during playback; `crashes` lists the Windows crash events of the player since its start.
- One player at a time: `start` records the player (owner, time, exe and its build time) in
  `C:\Temp\next-player\player.json` and refuses while that player still runs; it may be another agent's, so wait or
  ask instead of `-Replace`. Pass `-Owner <your name>` to `start`; `invoke`, `stop` and `-Replace` then need the same
  `-Owner`. `start -Exe <path>` starts another build (another worktree's `NextPlayer.exe`).
- Without a playlist argument the player opens the user's last playlist, and whatever is opened becomes the "last
  playlist" of the user's own settings when the player closes. For a test run pass
  `"Examples\Playlists\All features example.tpl"` and say in the report that the last playlist was changed.
- `start -Copy` runs the player from a copy of its build output (`C:\Temp\next-player\run\<Configuration>\`): a build
  works while it runs, and the copy has user settings of its own (defaults at first, the user's are not touched).
  UI test runs use it; `status` shows where the player was started from. `-Copy -Levels` makes the copy log the
  output level of each physical channel (`Get-OutputLevels` in `.claude/tests/ui/smoke-lib.ps1`).
- Never press a transport button (next, resume, start the playlist) in a run unless the scenario says so: it plays
  sound on the user's speakers. `stop` closes only the player the script started; it kills the process when a modal
  dialog or the save question blocks the close, so close dialogs first.
- The log is `C:\Temp\NextPlayer.log` (Serilog, set up in `NextPlayer/app.config`); the message list in the
  lower right corner of the main window shows what the user sees (`IMessageLog`).
- Screenshots and other run output go to `C:\Temp\next-player\<task>\round<N>\`, never into the repository.
- Visual Studio is usually open on this solution. A build from the command line works beside it; never stop
  `devenv` or a player the user started, and report a locked `bin` file instead of working around it.
- CI is `.github/workflows/dotnet-desktop.yml` (GitHub Actions, `windows-2025`, Debug and Release: NuGet restore,
  MSBuild, both test assemblies with vstest, the installer through `devenv.com` on Release; artifacts: test results,
  the Release build output, the `.msi`). The tests it cannot run are left out by the matrix's `test-filter` (see
  `.claude/tasks/ci-pipeline.md`); a run can also be started by hand (`workflow_dispatch`).

## Visual Basic formatting conventions

These describe the code as it is; follow the file you are in where it differs consistently.

### General

- Two empty lines after the `Imports` block, between regions, between classes and between declarations (fields,
  properties, methods). One empty line between a declaration and the surrounding `#Region` / `#End Region`.
  Auto-properties that belong together may follow each other with one empty line.
- One type per file, the file named after the type. No `Namespace` block: the project's root namespace applies.
- Instance and backing fields use an `m` prefix plus PascalCase (`mAudioLib`, `mCallbackSc`). Never write `Me.`
  before a member, except where a parameter hides it (`Me.X = x`).
- Locals use type inference (`Dim curConf = ...`); a new object is `Dim wnd As New SettingsWindow()`, with an
  object initializer (`With { .Name = ... }`) where properties are set at once. An explicit type only where it is
  needed (`Dim result? As Boolean = dlg.ShowDialog()`).
- `AndAlso` / `OrElse`, never `And` / `Or` on Booleans. `Is Nothing` / `IsNot Nothing`; `?.` and `If(a, b)` where
  they shorten the code. `NameOf(...)` instead of a member name in a string.
- Guard clauses (checks that only `Return` or `Throw`) go on a single line:
  `If result <> True Then Return`. Any other `If` is a block with `End If`.
- An empty line precedes and follows a control construct (`If`, `For`, `While`, `Select Case`, `Try`, `Using`),
  except at the start or end of its enclosing block. A declaration the construct uses directly stays attached.
- A long call is split after the opening parenthesis or after a comma, the continuation indented; a fluent chain
  ends each line with its dot (`New LoggerConfiguration().` / `ReadFrom.AppSettings().` / `CreateLogger()`).
- Indentation: keep what the file uses (the code base has both tabs and four spaces, sometimes in one file); never
  re-indent lines you do not change. A new file uses four spaces.
- Files are UTF-8 with BOM and CRLF line ends. Change tracked files with the Edit tool only.

### Region grouping

Region names sit between spaces inside the quotes: `#Region " Fields "`. Unless the members are already grouped in
a different but consistent way, use this order: events (`<EventName> event`, `<EventName> routed event`),
commands (`<CommandName> command`), `INotifyPropertyChanged implementation` (the event and `RaisePropertyChanged`),
`Constants`, `Fields`, property regions, `Properties`, `Init and clean-up` (constructors, `Loaded` / `Closing` /
`Closed` handlers, `IDisposable`), `Command handlers`, `Event listeners`, `<Interface> implementation`, `API`
(public methods), `Utility` (private helpers), `ToString`.

- A property with a backing field or callbacks gets its own region: `<Name> property`, `<Name> read-only property`,
  `<Name> notifying property` (raises `PropertyChanged`), `<Name> dependency property`. The backing field comes
  first and stays in that region, not in `Fields`. Auto-properties go to `Properties` without a region of their own.
- A notifying property raises with the lambda form: `RaisePropertyChanged(Function() X)`, also for computed
  properties that depend on it.
- A dependency property region holds the `Public Shared ReadOnly <Name>Property As DependencyProperty` field
  (`DependencyProperty.Register(` on the first line, the arguments indented on the next), its callbacks, then the
  wrapper, which may carry `<Category(...), Description(...)>`.
- A command region holds the `<Name>Command` property (`As New DelegateCommand(AddressOf ...)`) and, when short,
  its handler; handlers of routed commands bound in XAML are `<Name>CommandExecuted` / `<Name>CommandCanExecute`.
- Event handlers use `Handles` (`Private Sub LoadedHandler() Handles Me.Loaded`), fields raising events are
  `WithEvents`.

### Documentation

- `'''` comments are short: a summary of one or two sentences; `<remarks>` only for a rule the caller must know
  (the thread a member runs on, a precondition, a side effect). No history, no task references, no repetition of
  the signature.
- Tool tips and other user-facing texts are short and say what the control does ("Open settings dialog").
  The UI and its texts are in English.

### Tests

- MSTest only: `<TestClass>`, `<TestMethod>`, `<DataRow>` for tables; add the `TestCategory` the file already
  uses. No mocking library: test doubles are hand-written classes named `Test<Thing>` under
  `PlayerTests/AudioLib helpers` and `PlayerTests/Utility` (`TestTimeService`, `TestWavePlayer`,
  `TestMessageLog`, `TestPlaylistUtility`); reuse them before adding one.
- Names: `<Subject>_<Case>[_<Result>]` (`InputSource_DelayBeforeStart_Zero`, `Polygon2D_OnePoints_Throws`); results
  `Ok`, `Throws`. A flat list of methods, two empty lines between them, no documentation comments.
- New test files go into the matching folder of `PlayerTests` (`Audio tests`, `Common tests`, `Geometry tests`,
  `Layout tests`) and must be added to `PlayerTests.vbproj` (`<Compile Include="..." />`): classic projects do not
  pick files up by themselves. The same holds for every new `.vb` or `.xaml` file in any project.
- Tests are fast and silent: time comes from `TestTimeService`, audio goes to the test output interfaces, no
  real device, no dialogs.

## XAML formatting conventions

- `x:Key` values are PascalCase with a suffix naming the kind: `Style`, `Template`, `Converter`, `Brush`, `Image`,
  `Command`, `Geometry`, `Selector`. `x:Name` values are PascalCase; template part names keep their required form.
- Everything a skin can change (brushes, the styles in `NextPlayer/Skins/*.xaml`, images) is referenced with
  `{DynamicResource ...}`; converters and commands declared in the same file with `{StaticResource ...}`.
  A new colour must exist in every skin (`NextPlayer/Resources/Skins/*.tps`, `WpfTemplates/Skins/Colors.xaml`,
  `SkinConfiguration`) and in the skin editor; prefer an existing brush.
- Styles and templates of the controls live in the resource dictionaries under `NextPlayer/Skins/`, one file per
  control, not inline in a window. Converters are declared first in a resources block.
- A window binds to itself (`DataContext="{Binding RelativeSource={RelativeSource Self}}"`) and takes
  `Background="{DynamicResource BackgroundBrush}"` and `Foreground="{DynamicResource MainTextBrush}"`.
  Settings are bound with the markup extensions (`{res:ConfigBinding ...}`, `{res:SkinBinding ...}`).
- One empty line between the root tag and its first property element; two between property elements of the root
  and before the root visual element. One empty line separates an element that has children from its siblings.
- Every button has a tool tip (`ToolTipService.ShowOnDisabled="True"`): the UI scripts find controls by it.

## Running shell commands

- The PowerShell tool is PowerShell 7. Anything longer than a few statements goes into a `.ps1` in the session
  scratchpad and is run as a script; never put one-off scripts into the repository.
- Git Bash here has no UTF-8 locale: `grep -P` fails. Use the Grep tool, or PowerShell for anything with regular
  expressions over the sources (many file and folder names contain spaces: quote paths).
- Never run `sed -i` or another in-place rewrite on a tracked file: it strips the BOM and the CRLF line ends.

### Rewriting files held by Visual Studio

A file open in Visual Studio may be locked, and a read-modify-write script that ignores this can leave it empty.
Prefer the Edit and Write tools. For a sweeping scripted change: probe the file for write access first and abort
on failure, copy it to `<file>.bak` (ignored by git) before writing, check that what was read is not empty, never
re-run a write that failed with "being used by another process" before re-reading the file, and compare size and
line count afterwards.

## Git

- `master` is the main branch; work happens on `feature/<name>` branches and reaches `master` through a pull
  request on GitHub.
- Stage the task's paths explicitly, never `git add -A` or `git add .`. Commit or push only when the user asks.

## Tasks

- A task has a file `.claude/tasks/<task>.md`: a `Status:` line first (date, what is done, what is next), the goal,
  what is known, the decisions and the open questions. It describes the end state, not the history, and is
  committed with the task's work.
- `.claude/tasks/Backlog.md` collects the errors and flaws found while working on something else. Whoever finds one
  and does not fix it adds an entry (what happens, `file:line`, how it was found, who); agents name theirs in the
  report as well. An entry leaves the list when it is fixed or gets a task file.

## Agents

- Programming: Claus (the libraries and everything outside the views) and Wendy (windows, controls, XAML, skins)
  work out a change and hand the typing to Lars (junior programmer, cheaper model). Anna designs a screen before
  Wendy builds it; Donald looks after the wording and the documentation.
- Tests: Telma writes the tests of new or changed behaviour and hands decided cases to Lars; Ulrik measures and
  raises coverage; Vibeke tests the UI and judges its usability, and writes the scenarios Vik runs with
  `player.ps1`.
- Reviews: Karen (conventions) may be run freely. Rene (core review) and Munk (mutation checks) run only when the
  user asks for them by name; never spawn them on your own judgement. When Rene is requested, run Karen first and
  attach her report.
- Runs: builds, full test runs and git commands go to Asger; small scripts to Peter; build scripts, the CI
  workflow and the installer to Steve.
- Searches: use the Explore agent for broad code searches instead of reading many files into the main context.
- Definitions are in `.claude/agents/`. An agent keeps what it learned about this repository in
  `.claude/knowledge/agents/<agent>.md` and reads that file first when it exists. It writes or updates the file
  before it reports, whenever it found out something it would not want to rediscover: short bullets, the end
  state, no task history. For Karen and Rene, who cannot write, the top-level agent does it from their report.
- A procedure that proved repeatable (a way to verify something without the player, to render a mock-up, to set
  up a kind of test) becomes a skill under `.claude/skills/<name>/SKILL.md`. An agent names the candidate in its
  report; the top-level agent writes the skill once the procedure has worked.
