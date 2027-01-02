---
name: scratch-worktree
description: Build and test the working tree's uncommitted changes of NexT Player in a scratch git worktree outside the repository, with a junction to the shared packages folder and its safe removal. Use when `NextPlayer\bin\Debug` is locked by a player the user started (the build fails copying the exe), or when another build must not disturb the main tree.
---

# Build and test in a scratch worktree

The user's own player runs from `NextPlayer\bin\Debug` and locks it; never stop it. Build the same changes in a
second tree instead. `wt-run.ps1` in this folder does it:

```powershell
pwsh -NoProfile -File .claude\skills\scratch-worktree\wt-run.ps1 -Worktree C:\Temp\next-player\<task>\wt -Build
pwsh -NoProfile -File .claude\skills\scratch-worktree\wt-run.ps1 -Worktree C:\Temp\next-player\<task>\wt -Test "FullyQualifiedName~X"
pwsh -NoProfile -File .claude\skills\scratch-worktree\wt-run.ps1 -Worktree C:\Temp\next-player\<task>\wt -Remove
```

1. The first call creates the worktree (`git worktree add --detach <wt> HEAD`: detached, so the branch stays free for
   the main tree), a junction `<wt>\packages` to the repository's `packages` (ignored and solution-relative) and runs
   `MSBuild NextPlayer.sln -t:restore -p:RestorePackagesConfig=true` once: DrawingLibrary's `PackageReference`
   (HelixToolkit) needs it, the junction alone is not enough.
2. Every call resets the worktree to the repository's CURRENT HEAD (`checkout -f`; after a commit the old one is
   stale) and copies every changed and untracked file of the repository in, deleting what was deleted. `-Exclude`
   leaves paths out (default: the example playlist the user edits).
3. `-Build` / `-Test "<filter>"` run the worktree's own `player.ps1 build` / `test`; the exit code is theirs.
4. The exe of the worktree runs with `player.ps1 start <tpl> -Exe <wt>\NextPlayer\bin\Debug\NextPlayer.exe` (not with
   `-Copy`, which would overwrite `C:\Temp\next-player\run\Debug`), or `run-smoke.ps1 -PlayerExe <exe>`.
5. Remove it when done: `-Remove` deletes the junction FIRST (`cmd /c rmdir`), checks that the repository's
   `packages` kept its entries (99 on 2026-12-30), then `git worktree remove --force`.

## A task branch of its own (`wt-branch.ps1`)

When the work is a branch of its own while another agent builds and commits in the main tree, check the branch out
in a worktree and build, test and commit there (the mirror above is detached and reset at every call, so it is no
place for commits):

```powershell
pwsh -NoProfile -File .claude\skills\scratch-worktree\wt-branch.ps1 create -Worktree C:\Temp\next-player\wt-<task> -Branch feature/<task>
pwsh -NoProfile -File C:\Temp\next-player\wt-<task>\.claude\skills\scratch-worktree\wt-branch.ps1 build -Worktree C:\Temp\next-player\wt-<task>
pwsh -NoProfile -File C:\Temp\next-player\wt-<task>\.claude\skills\scratch-worktree\wt-branch.ps1 test -Worktree C:\Temp\next-player\wt-<task> -Filter "FullyQualifiedName~X"
pwsh -NoProfile -File .claude\skills\scratch-worktree\wt-branch.ps1 remove -Worktree C:\Temp\next-player\wt-<task>
```

- The branch must not be checked out anywhere else (create it with `git branch feature/<task> <commit>` first).
- `build` passes `-p:PostBuildEvent=`: the GeometryVisualizers post-build of any tree copies into the user's
  Visualizers folder. `test` writes its results to `<worktree>-results`, not to the main tree's `TestResults`.
- Commit in the worktree with explicit paths (`git -C <wt> commit -- <paths>`); the commits are on the branch at once,
  the main tree sees them without a checkout.
- `remove` deletes the `packages` junction FIRST, checks the repository's `packages` kept its entries, and then runs
  `git worktree remove` without `--force`: it refuses while the worktree has uncommitted changes.

Traps:

- `git worktree remove --force` (or any recursive delete) through the junction empties the REAL `packages` folder.
  Never delete the worktree by hand; if `-Remove` fails, stop and look. An empty `packages` fails every build with
  "missing NuGet packages": restore with the MSBuild line above.
- Every build of any tree runs the `GeometryVisualizers` post-build, which copies its DLL into the user's
  `Documents\Visual Studio 2019\Visualizers`: after a build of another branch, rebuild the main tree (or copy its
  `bin\Debug\GeometryVisualizers.dll` back).
- Tests run from `C:\Temp` fail where they look for `NextPlayer.sln` above the test folder (70 skin-parsing tests):
  run them in the worktree, which has the solution, not from a copied output folder.
- A worktree made earlier may sit on an older commit than the branch: the script resets to the repository's HEAD at
  every call; a hand-made one needs `git merge --ff-only` or a checkout.
- Paths with spaces are fine; `-Exclude` takes repository paths with `/`. From `pwsh -File`, `-Exclude 'a','b'`
  arrives as one string: the script splits it at commas.
- Splitting one file's changes over several commits needs the staged blob built (see Wendy's knowledge,
  `git hash-object -w --no-filters` / `git update-index --cacheinfo`); this skill only builds what the files hold.
