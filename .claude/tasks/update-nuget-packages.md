# Update the NuGet packages

Status: READY 2026-12-23. Step 1 is done: the UI smoke suite (`.claude/tests/ui/`, skill `ui-smoke`) passes on the
current packages, 8 of 8. Next: step 2, on a branch of its own after `feature/triggers-survive-edits` is merged.


## Goal

Bring the NuGet packages of the solution up to date without changing behaviour. Before the upgrade a few UI tests
exist and pass on the current packages; after it the unit tests and the same UI tests pass again.


## Order of work

1. Vibeke writes a few UI smoke scenarios that touch what the packages carry (audio output through NAudio,
   logging through Serilog, the windows and controls); Vik runs them for the baseline.
2. Steve lists the packages (`packages.config` of every project), the installed and the newest version that still
   supports .NET Framework 4.8, and the risks (major versions, binding redirects in `app.config`, packages that
   dropped the framework). The user decides what is upgraded.
3. Steve upgrades on a branch of its own, one group of packages at a time; build, unit tests, UI scenarios.


## What is known

- Classic projects with `packages.config`; `nuget restore NextPlayer.sln`, no `dotnet` tooling.
- The installer project (`SetupNextPlayer.vdproj`) lists the shipped DLLs: a new or renamed dependency has to be
  added there, and only `devenv.com` builds it.
- CI (`.github/workflows/dotnet-desktop.yml`) restores and builds on a Windows runner.


## Decisions (user, 2026-12-23)

- Scope: all packages, the test packages included, to the newest version that supports .NET Framework 4.8.
