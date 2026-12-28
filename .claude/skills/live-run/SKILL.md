---
name: live-run
description: Check in the running NexT Player, by UI Automation only, that playback and editing rules behave as decided - cross-fades, effects, pause and resume, parallels on offer, missing files, adds and deletes, saves, closing - on variant copies of the example playlist, with timed samples of the rows and the log as evidence. Use after a series of playback or editing changes that only unit tests have checked, when the user may be at the machine (no real mouse or keyboard) or the desktop is locked.
---

# Live run of the player

Driven by UI Automation and posted window messages only: nothing moves the real mouse or keyboard, so the user
can work beside it. A scenario that plays anything says so in its first line, and the computer's volume is not
touched. Scripts in this folder:

- `setup-round.ps1 -Round <dir>`: the round's playlists, made from the committed example (see below).
- `live-lib.ps1`: dot-source after setting `$LiveRound` and `$LiveOwner`. It brings `smoke-lib.ps1` plus:
  - journal: `Write-J`;
  - log slices: `Get-NewLog`, `Write-NewLog`;
  - actions: `Inv`, `Select-Like` (selection only; `-AllowFocus` also focuses the row), `Post-Key`, `Post-KeyMod`;
  - state: `Get-ParallelButtons`, `Test-DesktopLocked` and `Assert-FocusAllowed` (both from `smoke-lib.ps1`);
  - shots: `Save-FreshShot`;
  - sampling: `New-FastProbe`, `Read-Fast`, `Watch-Playback`.
- `box-lib.ps1`: message boxes (`Get-MessageBox`, `Get-BoxInfo`, `Send-BoxEnter`, `Press-BoxButton`).
- `close-check.ps1 -Tag <t>`: closes the player as a user would, then reports what the close produced (see "Closing").

## Round set-up

1. `.claude/scripts/player.ps1 build` if the build is older than HEAD (`status` shows the build time of each start).
2. Make the playlists: `setup-round.ps1 -Round C:\Temp\next-player\<task>\round<N>`. It writes:
   - the example with PowerPoint and the text actions disabled;
   - `missing\...\Missing files.tpl`: "Love letters" and "Laughter" point at files that do not exist, and
     "Laughter follower" depends on "Laughter";
   - `variants\...\Variants.tpl`: "Love letters" and its effects are disabled, so the cross-fade item follows
     "Flute music" (15 s before its end), and "Flute companion" is a parallel 0.5 s after "Flute music" (a clone of
     "Big Ben chime", enabled: the original is disabled in the committed example).

   Never run the repository's example: the player saves every edit into the playlist it has open (one "Saved
   playlist" line per edit). The script takes the example from HEAD and warns when the working tree's copy differs,
   which is the trace of a run that saved into it.
3. Start the player: `player.ps1 start <copy.tpl> -Copy -Owner <you>`. Use `Start-SmokePlayer <copy.tpl>` after
   dot-sourcing the lib.
   - The copy's user settings (`%LOCALAPPDATA%\MC\NextPlayer.exe_Url_*\...\user.config`) are shared by every
     `-Copy` run. `LastPlaylistFile` and `AddPlace` (the default place of the add bar) carry over from the last run:
     read them before judging a default.
4. Write every step through `Write-J` into `<round>\journal.txt`. At the end save the round's log slice
   (`Get-LogSince <start> | Set-Content <round>\player-log-*.txt`) and a `results.md` with one line per scenario:
   PASS, FAIL or NOT TESTABLE, and the evidence file.

## Sampling during playback

- Whole-window queries (`Get-Texts`, a full-tree cache) take about 10 s while waveforms move.
- Instead, find the clock, the editor (`ActionScroller`) and the rows once before the start (`New-FastProbe 'Love
  letters*', ...`). `Read-Fast` then reads only their names and the "Playing position (minutes:seconds)" text of
  each row, in 20 to 100 ms. A `-` means the row is not playing.
- Effect rows have no position text with that tip. Judge them from a screenshot.
- The effective volume of a playing file is the vertical bar beside the play triangle in the row's status icon;
  the editor shows the stored values. Crop the icon from a shot and scale it 3x.
- `Watch-Playback $probe <seconds>` samples into the journal, then writes the period's log lines.

## Attributing log lines to presses

- The log (`C:\Temp\NextPlayer*.log`, read with `Get-LogSince` / `Get-NewLog`) carries the time of each start.
- A journal line is written after the UI Automation call returns. That is about 2 s after the press on a locked
  desktop, so take the press time from the log line it causes.
- Useful lines:
  - `Started main action 'X'`, `Started parallel action 'X'`;
  - `Main action 'X' fades out for the cross-fade of 'Y'`, then `Effect 'Auto fade out' ended` one fade length later;
  - `Parallel 'X' of the previous pass of 'Y' stopped by the restart`;
  - `Paused action 'X' stopped: a main start ended the pause`;
  - `[WRN] Action 'X' cannot start: passed over with its dependants`;
  - `Playlist started in waiting mode`;
  - `Added item 'X' at index n`, `Deleted item 'X'`, `Saved playlist '<file>', n items.`
- Trigger lines give playlist-clock milliseconds even where they name a track.
- The example's cross-fade item starts by itself 15 s before the end of the track before it. Keep a scenario on "Love letters"
  short, or watch the cross-fade on purpose.
- The message list (`Get-MessageList`) is what the operator sees. Report both it and the log.

## The signal

What reaches the outputs is not visible in the UI. A test copy can log the output level of each physical channel.

- How it works (`.claude/tasks/output-smoke-test.md`, "How a script reads it"): the app setting
  `outputLevels:logIntervalMs` = 250 in the copy's `NextPlayer.exe.config` makes the player write lines such as
  `Output levels: 1 'Left' 0.5000/0.3536; 2 'Right' 0.0250/0.0177` (peak/rms per channel) while anything sounds.
  These lines sit in the same log as the start lines.
- Start with `player.ps1 start <tpl> -Copy -Levels -Owner <you>` (`-LevelInterval <ms>` for another interval than
  250): it writes the setting into the copy's `NextPlayer.exe.config` after the mirror; a start without `-Levels`
  restores the built config. `status` shows `levels: logged every 250 ms`, and the log has
  `Output levels are logged every 250 ms` after the start.
- `Get-OutputLevels [since]` (`.claude/tests/ui/smoke-lib.ps1`) returns the lines as objects, one per channel and
  line: `Time`, `Channel`, `Name`, `Peak`, `Rms`.
- Never put the setting into `NextPlayer/app.config`.

## Message boxes (Win32)

- The player's confirmations are `#32770` boxes titled "NexT Player".
- `Get-BoxInfo` gives their text, their buttons (1 OK, 2 Cancel, 6 Yes, 7 No) and the default button. It reads the
  default twice: from `DM_GETDEFID` and from the button's style flag.
- `Send-BoxEnter` answers with the default button; `Press-BoxButton <id>` sends `BM_CLICK`.
- While a box is open, `player.ps1 shot -Window 'NexT Player'` fails because two windows match.

## Locked desktop

Check it first with `Test-DesktopLocked`, which reads Winlogon event 811 `<Sens>`: 4 = lock, 5 = unlock. The
desktop locks itself about 27 minutes after an unlock, so check again before each part that needs it.

**Timing while locked:**
- Every UI Automation pattern call into the player (Invoke, Select, Expand, Collapse) takes about 2 s.
- `Save-FreshShot` takes about 5 s.
- Property reads and `FindAll` stay fast.
- Judge durations accordingly: smoke S2 takes 33 to 45 s locked and 7 to 13 s unlocked.

**What works while locked:**
- Posted keys to a focused row: `Post-Key 0x20` (Space = Next), `;` `.` `,` (adds), Delete, Enter.
- `Post-KeyMod` for Ctrl+Shift+Up / Down / End.
- Two presses closer than 0.5 s: post two keys. UI Automation invokes are 2 s apart.

**What does not work while locked:**
- The add bar's flyouts do not open.
- Posted mouse messages are ignored, so no click, drag, hover or tool tip.
- `SetForegroundWindow` and focus on the window fail.
- A screen capture shows the lock screen. Delete such a picture: it shows the user's lock screen. `Save-FreshShot`
  (PrintWindow) still works.

**Unlocked only:** the "Audio files..." file dialog, the landing marks, and screen captures with flyouts.

## Not scriptable at all

- **Real mouse paths:** hover, drag, drop marks. They need the user's mouse.
- **The balance of a file:** the bar has no automation peer; the number field is a collapsed text box that opens on
  a mouse-up and takes its value only on losing the focus; "Panning left / right" are voice commands only.
- **Sound by ear:** fades, panning, the level of a cross-fade. The output level log gives numbers, not the judgement.
- **Text windows, PowerPoint, voice commands.**

List these under "needs your own eyes and ears" in the report, each with what to check. Do not guess them.

## Closing

`close-check.ps1` closes through the window's `WindowPattern.Close` and records:
- each box that appears, with its default button;
- how long the process takes to end;
- the log's warnings and errors since the start, and the crash events;
- whether `user.config` was written, and its `LastPlaylistFile` / `AddPlace`.

Close a few seconds after a load as well as after a long session.

## Pitfalls

- **Transport tips:**
  - "Pause playback" pauses the main line and the parallels. The resume tip is "Resume playback"; it resumes the parallels too.
  - The next button's tip is `Start next action "<name>"`, or `No next action`; it stays enabled then.
  - `Restart "<name>"` appears once something has played.
  - Find buttons by their current tip.
- **Disabled buttons:** an invoke on a disabled button throws "Unrecognized error". Read `Enabled` first.
- **Follow: Producer:** a selection by `SelectionItemPattern` does not uncheck it, so the editor keeps showing the
  playing item. Run `Set-Check 'Producer' $false` before selecting a row for the editor.
- **Alias names:** a helper named like a built-in alias (`Group`, `Select`, `Sort`) is never called.
- **Pipes into `Select-Object -First n`:** piping a scenario script into it stops the script at that line, before
  its reset, and the player plays on.
- **Rebuilds by others:** another agent may rebuild during a round. `status` shows which build each start used.
- **The player as foreground window:** UI Automation `SetFocus` makes it the foreground window on an unlocked
  desktop, and the user's typing then goes into it (2026-12-26: Space pressed "Next"). Nothing in the libraries
  focuses by default: `Select-Like` selects only, `Post-Key` posts. The steps that focus (`Select-Like
  -AllowFocus`, `Send-PlayerKey`, `Send-PlayerVirtualKey -FocusElement` of `smoke-lib.ps1`) refuse on an unlocked
  desktop unless `-AllowFocus` is passed; pass it only when nobody works at the machine. A posted key goes to the
  element that has the focus in the player: judge it by the log line it causes.
