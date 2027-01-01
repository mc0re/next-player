Status: DONE 2027-01-01. Build and test since 2026-12-25, both matrix legs green on GitHub, the installer included
(https://github.com/mc0re/next-player/actions/runs/51585096409). The release job (a tag `vX.Y.Z` publishes a GitHub
release) ran for the tag `v3.0.0`: the release carries `NextPlayer-3.0.0.msi` and `NextPlayer-3.0.0-setup.zip`. The
installer requires the .NET Framework 4.8 (was 4.5 / 4.6) and builds with it
(https://github.com/mc0re/next-player/actions/runs/53210688298; the `.msi` was not installed). What no run has shown yet
(Open) is in `Backlog.md`.

# CI pipeline (GitHub Actions)


## Goal

A push to `master` or `feature/*`, a pull request to `master` and a manual start (`workflow_dispatch`) restore, build
Debug and Release, run the unit tests, and keep the test results, the Release build output and the installer as
artifacts. A pushed tag `vX.Y.Z` does the same and then publishes the GitHub release `vX.Y.Z` with the installer.
The pipeline is green only for the right reasons: what cannot run on a hosted runner is left out by name, never
ignored by a "continue on error".


## What the workflow does

`.github/workflows/dotnet-desktop.yml`, job `build` with the matrix Debug / Release on `windows-2025` (Visual
Studio 2022 Enterprise 17.14 with the Installer Projects extension 3.0), `fail-fast: false`, one run per ref at a
time (`concurrency`: an older run of the same branch is cancelled, a tag run never), `contents: read`.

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

The commit stamp: `NextPlayer.vbproj` (target `WriteCommitStamp`, before `CoreCompile`) writes
`obj\<cfg>\CommitStamp.vb` with `AssemblyInformationalVersion("3.0.0 (<short hash>)")` from `CommonAssemblyInfo.vb`
and `git rev-parse --short HEAD`; `actions/checkout` gives a real repository (shallow is enough), so the release
build carries the tag's commit. A `+` after the hash would mean tracked files changed before the compile.

### Job `release` (tags `v*` only)

`needs: build` (both legs green), `if: github.event_name == 'push' && startsWith(github.ref, 'refs/tags/v')`,
`windows-2025`, `permissions: contents: write` for this job only (the workflow default stays `contents: read`).

1. Checkout (for the version files), `actions/download-artifact@v8` of `setup` (the Release leg's installer).
2. Check version: the tag must be `vX.Y.Z`; `ProductVersion` of the `.vdproj` must be `X.Y.Z`, `AssemblyVersion`
   and `AssemblyFileVersion` of `CommonAssemblyInfo.vb` `X.Y.Z.0`, and the `ProductVersion` in the built
   `SetupNextPlayer.msi` (Windows Installer COM, Property table) `X.Y.Z`; every mismatch is an `::error::`, then exit 1.
3. Publish: `NextPlayer-X.Y.Z.msi` (a renamed copy: the msi installs on its own); when the project wrote a
   `setup.exe`, also `NextPlayer-X.Y.Z-setup.zip` with the whole setup folder (`setup.exe` looks for
   `SetupNextPlayer.msi` beside itself, so that name stays inside the zip). `gh release create <tag> --verify-tag
   --title "NexT Player X.Y.Z" --generate-notes` with `GITHUB_TOKEN`; on a re-run, when the release exists already,
   `gh release upload --clobber` replaces the files and keeps the notes.

Times of the green run: restore about 50 s, build 18 s, tests 47 s (Debug) and 21 s (Release), installer 74 s;
about 3 minutes per leg.


## Tests left out (the matrix's `test-filter`)

- Both legs: `VoiceControlLibraryTests.SpeechSynthesizerTests.Speak_Mix`. It speaks Cyrillic words and compares the
  exact length of the audio; the runner has no Russian voice (199718 bytes instead of 415274). `Speak_David` and
  `Speak_Disabled` run and pass: the runner has "Microsoft David Desktop".
- Both legs run the same tests: 729 of the 730 (counted locally against a Release build with the filter; the runner's
  counts are in the step summary and the `.trx` artifacts, both need a login). The panning model tests (49) run in
  Release too: `VolumeProvider` calls `ITestDataWriter` in every configuration.
- `Speak_Mix` is in `Backlog.md` ("Tests and code hygiene"): a test that knows its precondition (a voice) could
  report inconclusive instead and the filter could go.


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
- The release is a job of its own after `build`: only it gets `contents: write`, it publishes only when both legs
  passed, and it takes the installer the Release leg built and tested instead of building again. `gh` (on the image)
  with `GITHUB_TOKEN` instead of a release action: no third-party action with write access, no personal token.
- The version is checked in the release job, after the build: a wrong tag costs one build (about 4 minutes) and
  publishes nothing; the tag can be deleted and pushed again.
- `cancel-in-progress` is false for tags: a branch push never shares a group with a tag (the group is the ref), and a
  tag pushed again must not leave a half-published release.


## What was wrong before

- `actions/upload-artifact@v3` is refused by GitHub: every run failed in "Set up job" (the only two runs ever, both
  on 2026-12-24), so nothing after it had run.
- `vstest.console.exe` was given the `.sln`, which it cannot run; `mkdir -p` is not PowerShell; the
  `DisableOutOfProcBuild` step looked only for an Enterprise installation.
- Tests that cannot pass (the two groups above) were not known.


## Open

- Not shown by a run: a `pull_request` run (a PR from a `feature/*` branch starts two runs, push and pull request),
  `workflow_dispatch` (needs the workflow on the default branch), a run on `master`. The tag run of `v3.0.0` passed
  and published the release (its job logs need a login).
- The released `.msi` and `setup.exe` are public (release assets need no login) and were read, not installed: the
  `.msi` has `VSDFrameworkVersion` `v4.5` (3.0.0), the `setup.exe` no prerequisite.
- The installer requires the .NET Framework 4.8: the launch condition of the `.msi` and the bootstrapper prerequisite
  of `setup.exe`. A bootstrapper package missing from `ClickOnce Bootstrapper\Packages` does not fail the build: the
  3.0.0 `setup.exe` was built while the runner had no package for the 4.6 then named, and it carries no prerequisite
  at all. This machine has `DotNetFX48`, and the runner has the components that install it here
  (`Microsoft.Component.ClickOnce`, `Microsoft.Net.Component.4.8.SDK`); not yet shown by a run. To check a run's
  `setup.exe`: its embedded configuration (UTF-16) names `.NETFramework,Version=v4.8` when the prerequisite is in.
  The launch condition is checked at install time only by the `.msi` (custom action `CheckFX`, property
  `VSDFrameworkVersion`); no installation on a computer without 4.8 was tried.
