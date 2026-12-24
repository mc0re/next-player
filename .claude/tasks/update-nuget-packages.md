# Update the NuGet packages

Status: DONE 2026-12-24 on `feature/update-nuget-packages` (not pushed, not merged). All packages are at the newest
version usable on .NET Framework 4.8 except the three held back below. Debug build 0 warnings, 623 of 623 unit
tests, UI smoke 8 of 8 with the same values as the baseline. Next: a CI run on GitHub with
`/Settings:Tests.runsettings` (see "CI"), a `devenv.com` build of the installer, and the user's decision on
HelixToolkit 3.


## Goal

Bring the NuGet packages of the solution up to date without changing behaviour. Before the upgrade a few UI tests
exist and pass on the current packages; after it the unit tests and the same UI tests pass again.


## Order of work

1. Vibeke writes a few UI smoke scenarios that touch what the packages carry (audio output through NAudio,
   logging through Serilog, the windows and controls); Vik runs them for the baseline. Done.
2. Steve lists the packages, the installed and the newest version that still supports .NET Framework 4.8, and the
   risks. Done; the user decided: all packages.
3. Steve upgrades on a branch of its own, one group of packages at a time; build, unit tests, UI scenarios. Done.


## Packages

New transitive dependencies get the lowest version their dependants require (NuGet's default); one version per
package in the whole solution.

| Group | Package | Before | After |
|---|---|---|---|
| System | System.Buffers | 4.5.1 | 4.6.1 |
| | System.Memory | 4.5.5 | 4.6.3 |
| | System.Numerics.Vectors | 4.5.0 | 4.6.1 |
| | System.Runtime.CompilerServices.Unsafe | 6.0.0 | 6.1.2 |
| | System.Diagnostics.DiagnosticSource | 8.0.1 | 11.0.1 |
| | System.Threading.Tasks.Extensions | 4.5.4 | 4.6.3 |
| | System.Collections.Immutable | 8.0.0 | 11.0.1 |
| | System.Reflection.Metadata | 8.0.0 | 11.0.1 |
| Logging | Serilog | 3.1.1 | 4.4.2 |
| | Serilog.Enrichers.Thread | 3.1.0 | 4.0.0 |
| | Serilog.Settings.AppSettings | 2.2.2 | 3.1.0 |
| | Serilog.Sinks.File | 5.0.0 | 8.0.0 |
| | Serilog.Sinks.InMemory (tests) | 0.11.0 | 0.11.0, held |
| | System.Threading.Channels | - | 8.0.0 (new, for Serilog 4) |
| Audio | NAudio, .Asio, .Core, .Midi, .Wasapi, .WinForms, .WinMM | 2.2.1 | 2.4.0 |
| | System.Resources.Extensions | - | 8.0.0 (new, for NAudio.WinForms) |
| Tests | MSTest.TestAdapter, MSTest.TestFramework | 3.3.1 | 4.5.3 |
| | MSTest.Analyzers | - | 4.5.3 (new) |
| | Microsoft.Testing.Platform, .Platform.MSBuild, .Extensions.Telemetry, .Extensions.TrxReport.Abstractions | 1.1.0 | 2.5.3 |
| | Microsoft.Testing.Extensions.VSTestBridge | 1.1.0 | removed (part of MSTest.TestAdapter 4) |
| | Microsoft.TestPlatform.ObjectModel | 17.9.0 | 18.13.0 |
| | Microsoft.ApplicationInsights | 2.22.0 | 2.23.0, held |
| | NuGet.Frameworks | 5.11.3 | 8.0.1 |
| | Moq | 4.20.70 | 4.21.0 |
| | Castle.Core | 5.1.1 | 5.2.1 |
| | System.ValueTuple | - | 4.5.0 (new, for ObjectModel 18) |
| Rest | Extended.Wpf.Toolkit | 4.6.0 | 5.1.2 |
| | NetOfficeFw.Core, .Office, .PowerPoint, .VBIDE | 1.9.5 | 1.9.12 |
| | stdole | 17.8.37221 | 18.13.1091 |
| | Microsoft.VisualStudio.Interop | 17.9.37000 | 18.13.1091 |
| | Microsoft.VisualStudio.Imaging.Interop.14.0.DesignTime | - | 18.13.1091 (new, for the interop) |
| | MIConvexHull | 1.1.19.1019 | 1.2.0 |
| | HelixToolkit.Wpf (also DrawingLibrary's PackageReference) | 2015.1.715 | 2.27.3, held |
| | HelixToolkit | 2015.1.715 | removed (HelixToolkit.Wpf 2.x does not use it) |

Already the newest, unchanged: Expression.Blend.Sdk.WPF 1.0.1, Microsoft.ReportViewer.Common and .WinForms
10.0.40219.1, VSSDK.DebuggerVisualizers and VSSDK.IDE.12 12.0.4, WindowsBase 4.6.1055.0, Microsoft.Win32.Registry
5.0.0, System.Security.AccessControl 6.0.1, System.Security.Principal.Windows 5.0.0, NETStandard.Library 2.0.3,
Microsoft.NETCore.Platforms 7.0.4, Microsoft.Win32.Primitives and the System.* 4.3.x facades, System.Drawing.Primitives
4.3.0.


## Held back

- NAudio 3.x targets .NET 9 only; 2.4.0 is the last with .NET Framework (net472 / netstandard2.0). NAudio.Wasapi
  22.0.0 is an unlisted mistake, not a newer version.
- Serilog.Sinks.InMemory 0.13 and later target netstandard2.1 only (1.0.0 is unlisted): stays at 0.11.0.
- Microsoft.ApplicationInsights 3.x is rebuilt on OpenTelemetry and drags about 40 packages (Azure.Core, MSAL,
  OpenTelemetry, System.Text.Json, Microsoft.Extensions.*) into both test projects; it is only a dependency of the
  test platform's telemetry, which needs 2.23.0 or later. Held at 2.23.0.
- HelixToolkit.Wpf 3.1.2 (net48) compiles against DrawingLibrary unchanged, but brings HelixToolkit, .Geometry,
  .Maths, CommunityToolkit.*, Microsoft.Extensions.Logging/DI.Abstractions and the System.Net.Http 4.3.4 /
  System.Private.Uri facades into NextPlayer.exe and the installer, and no test covers the 3D views (the speaker
  position editor in the settings, the debugger visualizers). Held at 2.27.3, the last 2.x: same API, no
  dependencies. Upgrading to 3.x is the user's decision; it needs a UI check of the position editor (Vibeke).


## What changed besides the versions

- MSTest 4 runs .NET Framework tests without an AppDomain of their own: the binding redirects of
  `PlayerTests.dll.config` are not applied (Serilog 2.0.0.0, DiagnosticSource 8.0.0.1 not found) and the base
  directory is vstest's, not the test folder; 222 tests failed. `Tests.runsettings` (`DisableAppDomain` false) fixes
  it. `player.ps1 test` passes it, `CodeCoverage.runsettings` carries the same `RunConfiguration`, and both test
  projects name it in `RunSettingsFilePath` for the Test Explorer.
- MSTest 4 removed `ExpectedException`, `Assert.ThrowsException` and `Assert.Fail(format, args)`: the tests use
  `Assert.ThrowsExactly` (same exact-type rule), the `ExpectedException` tests wrap the statements that threw.
- MIConvexHull 1.2.0 is no longer strong-named, and `MiConvexHull_Triang_Four2dPoints_AroundZero_Ok` (a test that
  records its bug #30) now gets `ConvexHullGenerationException` instead of a `NullReferenceException`. The
  production code catches neither; the bug itself is not fixed.
- Binding redirects: updated in every `app.config`; added for System.Threading.Tasks.Extensions and Serilog in the
  test configs. `NextPlayer.exe.config` gets its redirects generated at build. `.claude/scripts/check-redirects.ps1`
  checks the three outputs that run.
- `NextPlayer/app.config` redirected System.Memory to 4.0.1.1 while 4.0.1.2 was shipped; the upgrade replaced it.


## Installer

`SetupNextPlayer.vdproj` lists the shipped DLLs as detected dependencies, which devenv recomputes from the project
outputs; the stored list was already years old (NAudio 1.9, Xceed 3.7). Not edited. Expected changes in the .msi:
new System.Threading.Channels, System.Threading.Tasks.Extensions, System.Resources.Extensions; HelixToolkit.dll gone.
Only `devenv.com NextPlayer.sln /Build Release` proves it; not run.


## CI

`.github/workflows/dotnet-desktop.yml` runs `vstest.console.exe /Platform:x64 NextPlayer.sln`: with MSTest 4 it
needs `/Settings:Tests.runsettings` (else 222 failures), and it should name the two test DLLs instead of the
solution. The restore must cover DrawingLibrary's PackageReference. Not changed here (another branch repairs the
workflow); only a run on GitHub can prove it.


## Verification (2026-12-24)

- Baseline (before): Debug build 0 warnings, 623 of 623 tests, smoke 8 of 8
  (`C:\Temp\next-player\update-nuget-packages\round1\baseline\results.md`).
- After: Debug build 0 warnings, Release build 1 warning (MSB4078, the installer project, as before), 623 of 623
  tests, smoke 8 of 8 (`...\round1\after\results.md`): cache size 17770166 bytes, 3 Wave Out devices, file
  durations, items and triggers identical to the baseline; no crash events.


## Decisions (user, 2026-12-23)

- Scope: all packages, the test packages included, to the newest version that supports .NET Framework 4.8.
