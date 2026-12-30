---
name: review-harness
description: Prove or refute a suspected defect of NexT Player playback during a review, without the player and without changing the tree - a scratch C# console harness or a scratch test class in a detached worktree drives the real library, the real AudioManager and its queue. Use when a reviewer (Rene) or a programmer must show that a race, an order of tick/apply/report or a rule of the playback really fails, and the unit tests' synchronous doubles cannot show it.
---

# Review harness

A reading finds a suspect; the harness shows whether it happens. Nothing is written into the repository: the
harness lives under `C:\Temp\next-player\<task>\round<N>\`.

## Console harness (fast, no build of the solution)

1. Build the solution once (`.claude/scripts/player.ps1 build`) so `PlayerTests\bin\Debug` is current.
2. Copy the DLLs of `PlayerTests\bin\Debug` into the harness folder and copy `PlayerTests.dll.config` as
   `<harness>.exe.config` (it needs `legacyUnhandledExceptionPolicy` as the application has it).
3. Write `<harness>.cs` and compile it with the Roslyn `csc` of Visual Studio, `-platform:x86`, referencing the
   copied DLLs plus `WindowsBase.dll` and `Facades/netstandard.dll` of the .NET Framework 4.8 reference assemblies.
4. Run the exe; print PASS / FAIL lines and counts ("races 0 of 300").

The first examples (`Verify2.cs`, `Verify2Mgr.cs` of the triggers task, `Rene3.cs`, `Rene3Mgr.cs`, `Tpl.cs` of the
playback controls review) were in `C:\Temp` and are gone; what they did: the library, `PlayerActionCollection` and
`PlayerActionFile` on one thread; the real `AudioManager` with a pumped `SynchronizationContext` as the UI thread,
producers that follow a stopwatch, `AppDomain.FirstChanceException` to see what pool threads swallow; a C# copy of
`TestPlaybackDriver` with the real `PlayerActionEffect`; random transport stress against the production queue and
timer. Harnesses kept in the repository to copy the set-up from (`InterfaceMapper` registrations, a recorder, the
build script that compiles any of them): skill `real-device-check` (`build-harness.ps1`, `SharedHost.cs`,
`Round7.cs`) and `ui-smoke\expected-gains\DistGains.cs`. Keep a new harness that proves something worth repeating in
a skill folder, not only in `C:\Temp`.

## Test class in a detached worktree (when the helpers of `PlayerTests` are needed)

The helpers in `PlayerTests.dll` are `Friend`: C# cannot use them. Then:

1. `git worktree add C:\Temp\next-player\<task>\wt <commit>`; copy the `packages` folder into it;
   `MSBuild NextPlayer.sln -t:restore -p:RestorePackagesConfig=true`.
2. Add the scratch test class to `PlayerTests` of that worktree (and to its `.vbproj`).
3. Build the whole solution there (building `PlayerTests.vbproj` alone makes `NextPlayer` x86, which vstest x64
   cannot load) and run vstest with a `/ResultsDirectory` of its own and `Tests.runsettings`.
4. `git worktree remove --force <path>` afterwards.

## Pitfalls

- A harness needs `[assembly: AssemblyProduct]`, else `PlaylistMetadata` throws.
- The items of a `.tpl` deserialize with a plain `XmlSerializer(GetType(PlayerActionCollection), namespace)` once
  `IVolumeConfiguration` and `IEffectDurationConfiguration` are registered; `<EnvironmentList>` needs the
  application's set-up.
- Never construct and start a `PlayerActionPowerPoint`: `Start` opens PowerPoint.
- The real orders after `AudioManager.ProcessActions` are tick, apply, report and apply, tick, report: a rule shown
  in one order only is not shown. To fix an interleave, run `TestOperationQueue` before
  `TestSynchronizationContext`, or act from a `PropertyChanged` handler. To measure a race, use the real
  `OperationQueue` with a context on a `ConcurrentQueue` pumped by the test thread, a few hundred rounds.
- Other tasks may edit the tree meanwhile: compare `git status` with the one at the start and name a place by its
  member, not its line.
- A finding the harness confirms becomes an MSTest test in the fix (skill `playback-test`); the harness itself is
  thrown away.
