---
name: review-harness
description: Prove or refute a suspected defect of NexT Player playback during a review, without the player and without changing the tree - a scratch C# console harness or a scratch test class in a detached worktree drives the real library, the real AudioManager and its queue. Use when a reviewer (Rene) or a programmer must show that a race, an order of tick/apply/report or a rule of the playback really fails, and the unit tests' synchronous doubles cannot show it.
---

# Review harness

A reading finds a suspect; the harness shows whether it happens. The harnesses worth repeating live in this folder;
their builds and one-off variants go under `C:\Temp\next-player\<task>\round<N>\`.

## The stress harness of the real manager (`StressMgr.cs`)

The real `AudioManager` with its production queue and timer (20 ms ticks), a pumped `SynchronizationContext` on an
STA thread as the UI thread (the manager is made and driven there, as by the window), silent producers whose position
follows a stopwatch and which a "player" thread ends at their duration (as a file's `MediaEnded`), text / slide
doubles that end by themselves on the UI thread after a set time (0 = inside their start, negative = never). No
sound, no device, no player.

```powershell
.claude\scripts\player.ps1 build          # or the worktree's build; the harness compiles against its PlayerTests\bin\Debug
pwsh -NoProfile -File .claude\skills\review-harness\build-harness.ps1 -Out C:\Temp\next-player\<task>\round<N>\harness
C:\Temp\next-player\<task>\round<N>\harness\bin\StressMgr.exe [all|stress|cues|missing|fades] [rounds] [seed]
```

Scenarios: `stress` (random "Next", play selected, restart, pause, resume, stop, reset, set next, seeks, moves,
delete-and-insert, delay edits and missing files on a list with every kind of item; the old M5 loop), `cues` (cues
ending by themselves around pause, restart, stop, reset and a main start during a pause; a cue started without a
prepare or a pause is a failure: it would show its text again), `missing` (a producer whose file is missing, started by
hand and by a trigger), `fades` (cross-fades with "Next", pauses and seeks near the end). Defaults take about five
minutes for `all`. It prints `PASS` / `FAIL` per scenario and every count; exit code = scenarios failed.

What counts as a failure (`FAIL` lines): a message-list error ("Playback operation failed"), an unexpected-error
report, an exception on the UI thread, a first-chance exception (assembly probing excepted), a read of `IsPlaying`,
`IsActive`, `PlayPosition` or `GeneratedEffects` by the library off the UI thread (found by the stack: the first frame
in PlayerActions / AudioPlayerLibrary belongs to `AudioPlaybackLibrary`, `NotificationCollection`, `PlaybackStatus`,
`TriggerReference`; effects reading their targets are item code, counted as `info`), a start, stop,
`GeneratedEffects` set or `ReportCannotStart` off the UI thread, and the invariants after each round: a pause pauses
exactly what plays and a resume resumes exactly that (`cues`), nothing plays or is paused after a reset, the manager
is not active, no generated effects are left on a producer. Pass a seed to repeat a run.

To add a case: a `Run<Name>` method (set-up with `Producer` / `Cue` / `CreateManager`, commands through the UI
context, `Drain` before a check, `CheckNoOrphans` at the end of a round) and a line in `Run`.

## Console harness of your own (fast, no build of the solution)

1. Build the solution once (`.claude/scripts/player.ps1 build`) so `PlayerTests\bin\Debug` is current.
2. Copy `StressMgr.cs` (or write `<harness>.cs`) and compile it with `build-harness.ps1 -Source <file> -Out <dir>`: it
   copies the DLLs of `PlayerTests\bin\Debug`, takes `PlayerTests.dll.config` as `<harness>.exe.config` (binding
   redirects, `legacyUnhandledExceptionPolicy`) and runs the Roslyn `csc` of Visual Studio, `-platform:x86`. Add
   references there when the harness needs more assemblies.
3. Run the exe; print PASS / FAIL lines and counts ("races 0 of 300").

`PlayerTests` helpers are `Friend` except a few (`TestConfig`, `TestInputStream...`, `TestAudioEnvironmentStorage`):
write the doubles in C# (`StopwatchProducer` derives from `PlayerAction` and re-implements `IPlayerAction.IsPlaying`
explicitly to see who reads it). Other harnesses to copy a set-up from: skill `real-device-check` (`SharedHost.cs`,
`Round7.cs`) and `ui-smoke\expected-gains\DistGains.cs`.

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
