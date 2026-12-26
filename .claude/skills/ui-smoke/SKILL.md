---
name: ui-smoke
description: Run the UI smoke tests of NexT Player against the built player and compare with the last baseline. Use before and after a change that unit tests cannot judge - a NuGet package upgrade, a change of the audio output, of the windows or the skins - or when asked whether the player still starts, plays and shows its dialogs.
---

# UI smoke tests

Eight scenarios (start and load, settings, about, print preview, export, edit and automatic save, playback,
triggered start) are described step by step in `.claude/tests/ui/smoke-tests.md` and scripted in
`.claude/tests/ui/run-smoke.ps1` (helpers in `smoke-lib.ps1`, which can be dot-sourced to drive the player by hand).

1. Build first: `.claude/scripts/player.ps1 build`. The runner tests the last build.
2. Check that no player runs (`player.ps1 status`); the runner refuses to start beside one. Never stop a player
   you did not start. The runner's player has the owner `run-smoke` (`player.ps1 stop -Owner run-smoke` after an
   aborted run).
3. Run: `pwsh -NoProfile -File .claude/tests/ui/run-smoke.ps1 -Round <N>` (about 80 seconds for all eight).
   - `-Scenario S1,S7` runs a selection.
   - `-Silent` skips S7 and S8, which press transport buttons and play sound. Run them only when the user has
     agreed to sound or the volume is known to be 0.
   - `-DropWasapiEnvironment` removes the example's environment that holds a WASAPI interface. Not needed since
     the MMDevAPI crash was fixed (`.claude/tasks/wasapi-crash.md`); use it only to compare with an older build.
   - `-PlayerExe <NextPlayer.exe>` runs against another build (a worktree of another branch, see
     `.claude/knowledge/agents/steve.md`); `-Out <folder>` writes the results elsewhere. From `pwsh -File`, pass
     the scenarios as one string: `-Scenario 'S7,S8'`.
4. The runner copies `Examples\` to `C:\Temp\next-player\<task>\round<N>\` (the playlist as committed in HEAD; a
   warning names local changes of `Examples`), starts the player with `-Copy` (own
   default settings, the user's are not touched), prints PASS or FAIL per scenario and writes `results.md` and a
   screenshot per scenario there. A scenario also fails on a Windows crash event and on an ERR, WRN or exception
   line in `C:\Temp\NextPlayer.log`.
5. Compare with the baseline: `C:\Temp\next-player\update-nuget-packages\round1\baseline.md` (all eight pass
   with `-DropWasapiEnvironment`; the cache size and the number of listed Wave Out devices are the values to
   compare) and `C:\Temp\next-player\wasapi-crash\round2\full\results.md` (all eight pass with the full example). Report the build the run was made on: other work may rebuild the output between runs.

What the scenarios do not cover is listed at the end of `smoke-tests.md`: the sound itself, the text windows, the
PowerPoint slide, voice control.
