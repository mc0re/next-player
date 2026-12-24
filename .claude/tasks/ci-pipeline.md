# CI pipeline (GitHub Actions)

Status: 2026-12-24, done on `feature/ci-pipeline` (Steve). Both matrix legs are green on GitHub
(https://github.com/mc0re/next-player/actions/runs/51585096409), the installer included. Next: merge to `master`; see
Open for what no run has shown yet.


## Goal

A push to `master` or `feature/*`, a pull request to `master` and a manual start (`workflow_dispatch`) restore, build
Debug and Release, run the unit tests, and keep the test results, the Release build output and the installer as
artifacts. The pipeline is green only for the right reasons: what cannot run on a hosted runner is left out by
name, never ignored by a "continue on error".


## What the workflow does

`.github/workflows/dotnet-desktop.yml`, one job `build` with the matrix Debug / Release on `windows-2025` (Visual
Studio 2022 Enterprise 17.14 with the Installer Projects extension 3.0), `fail-fast: false`, one run per ref at a
time (`concurrency`, an older run is cancelled), `contents: read`.

1. `actions/checkout@v7`, `microsoft/setup-msbuild@v3` (MSBuild on the PATH, its errors as annotations).
2. Restore: `msbuild NextPlayer.sln -t:Restore -p:RestorePackagesConfig=true`: the `packages.config` projects and
   `DrawingLibrary` (`PackageReference`) in one call, no `nuget.exe` needed.
3. Build: `msbuild NextPlayer.sln -p:Configuration=<cfg> "-p:Platform=Any CPU" -m`.
4. Tests: `vstest.console.exe` (found through `vswhere`) on `PlayerTests.dll` and `VoiceControlLibraryTests.dll`
   with `/Platform:x64`, as `player.ps1 test` does, plus `/Logger:trx` and the matrix's `test-filter`. Each failed
   test becomes an `::error::` annotation (name and message); the step summary shows the filter and the counts.
5. Artifacts: `test-results-Debug`, `test-results-Release` (the `.trx`, also after a failure), `NextPlayer-Release`
   (`NextPlayer\bin\Release` without `app.publish`).
6. Release only: the installer. `DisableOutOfProcBuild.exe` of the extension first (else HRESULT 8000000A), then
   `devenv.com NextPlayer.sln /Build "Release|Any CPU" /Project SetupNextPlayer\SetupNextPlayer.vdproj`. The
   project writes to `..\..\Setup` (a sibling of the checkout); the step checks that `SetupNextPlayer.msi` exists,
   copies the folder and uploads it as `setup`. devenv's error lines become annotations.

Times of the green run: restore about 50 s, build 18 s, tests 47 s (Debug) and 21 s (Release), installer 74 s;
about 3 minutes per leg.


## Tests left out (the matrix's `test-filter`)

- Both legs: `VoiceControlLibraryTests.SpeechSynthesizerTests.Speak_Mix`. It speaks Cyrillic words and compares the
  exact length of the audio; the runner has no Russian voice (199718 bytes instead of 415274). `Speak_David` and
  `Speak_Disabled` run and pass: the runner has "Microsoft David Desktop".
- Release only: the categories `ConstantPower panning model`, `ConstantVolume panning model` and `Fixed panning
  model` (49 tests). They read the samples through `ITestDataWriter`, which `VolumeProvider` calls only in a Debug
  build (`#If DEBUG`): in Release they fail on any machine, also locally. They run in the Debug leg.
- Debug runs 622 of the 623 tests, Release 573 (573 counted in a local run with the Release filter; the runner's
  counts are in the step summary and the `.trx` artifacts, both need a login).
- Both are in `Backlog.md` ("Tests and code hygiene"): a test that knows its precondition (a voice, a Debug build)
  could report inconclusive instead and the filter could go.


## Decisions

- One workflow file, one job: the installer reuses the Release build of the same job instead of a second job that
  would build again. It works on the hosted image, so it is an ordinary step: a broken installer fails the run.
- `windows-2025` pinned instead of `windows-latest`: the Installer Projects extension is part of that image; an image
  with Visual Studio 2026 (`windows-2025-vs2026`) was not tried.
- The old steps that are gone: `setup-dotnet` (no .NET SDK project), `setup-nuget` and `Setup-VSTest` (MSBuild
  restores, vstest comes from `vswhere`), `gha-setup-vsdevenv`, the rewrite of `OutputFilename` in the `.vdproj`
  (the output is picked up where the project writes it), `mkdir -p`.
- `/Platform:x64` as in `player.ps1`: the test assemblies and `NextPlayer` are AnyCPU in `Any CPU` (the x86 target
  is only the `x86` solution platform).
- `auto-approve.yml` is unchanged (`hmarr/auto-approve-action@v4` is the latest release).


## What was wrong before

- `actions/upload-artifact@v3` is refused by GitHub: every run failed in "Set up job" (the only two runs ever, both
  on 2026-12-24), so nothing after it had run.
- `vstest.console.exe` was given the `.sln`, which it cannot run; `mkdir -p` is not PowerShell; the
  `DisableOutOfProcBuild` step looked only for an Enterprise installation.
- Tests that cannot pass (the two groups above) were not known.


## Open

- Not shown by a run: a `pull_request` run (a PR from a `feature/*` branch starts two runs, push and pull request),
  `workflow_dispatch` (needs the workflow on the default branch), a run on `master`.
- The `.msi` was not downloaded or installed (artifacts need a login); its content is what the `.vdproj` says.
- The installer project's bootstrapper asks for the .NET Framework 4.6 prerequisite, which neither the runner nor
  this machine has in `ClickOnce Bootstrapper\Packages`; the build passed, whatever devenv said about it is only in
  the log (needs a login to read).
