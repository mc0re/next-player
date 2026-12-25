---
name: go-through-backlog
description: Go through the backlog (.claude/tasks/Backlog.md) with the user, entry by entry - group the entries, order the groups by importance, then for each entry describe it, ask whether to do it and what else needs deciding, start or queue the work and move on to the next entry. Use when the user asks to go through, triage or work off the backlog.
---

# Go through the backlog

The user decides entry by entry; the work runs in the background meanwhile. The talk with the user never waits for
an implementation, and an implementation never starts without the user's word on that entry.

## 1. Prepare

1. Commit what is uncommitted and belongs to finished work, so every entry gets a commit of its own.
2. Read `.claude/tasks/Backlog.md` whole. Drop stale entries first (fixed since, or merged): check against the code
   or `git log`, remove them and say so.
3. Group the entries by what they touch (playback and triggers, audio, threading, UI, manual, tests and hygiene) and
   merge entries that describe one fault from two sides.
4. Order the groups by importance for a live show: what can break or silence a running performance first, then what
   misleads the operator, then what is only untidy. Inside a group: reproduced faults before faults only read from
   the code, likely before unlikely.
5. Tell the user the order in a few lines (group, number of entries) before the first entry.

## 2. One entry at a time

For each entry, one message with:

- a heading with the running number and a plain title;
- **what happens**, told as the operator would meet it, with a small example (track A, track B, numbers); no
  identifiers unless needed;
- **how sure it is**: reproduced in a test, seen in a run, or only read from the code; whether anybody heard or saw
  it; when it cannot happen today, say so;
- **the fix** proposed, and its side effects;
- **the options** where the behaviour is a choice, lettered, with the recommended one named;
- the closing question: are we doing it, and with which option.

Before describing an entry that names a `file:line`, read that code: the entry may be imprecise, and the user will
ask for details. Correct an earlier description openly when the code says otherwise.

Ask with `ask_user` as well as in the chat (the user may be on the phone); cancel the question when the answer comes
in the chat. One question at a time.

Reading the answers:

- a letter or "as recommended" settles it; "more details" means read the code and explain the mechanism, then ask
  again;
- an answer that corrects the premise (a feature that already exists, a case the rule breaks) changes the rule:
  restate the rule in one or two sentences and go on, without asking again unless the new rule has a choice in it;
- when a short answer can be read two ways, say which reading is used and go on; the user corrects it if wrong;
- "leave it" settles it too: remove the entry from the backlog (the user declined it) and commit that removal, so
  it is not asked again.

What made descriptions good enough to decide on:

- a table of states or of "should be / is today" with numbers, when the fault is about a rule (which states hold
  the keep-awake request; 15 % expected, 40 % today);
- the reason the code is built the way it is, when the obvious fix would be worse (taking a delay per keystroke
  fires at "00:04" on the way to "00:45");
- for each option what the operator would then experience, and its cost (one line, or a new undo);
- the cases the proposed rule has to settle, asked up front (dependants, the pause, a just-passed time), instead
  of leaving them to the agent to choose silently.

## 3. Start or queue, then move on

- A decided entry goes to the agent who owns the area (Claus: libraries; Wendy: views; Steve: scripts and
  projects; Donald: wording). Entries that touch the same files go to the same agent in one batch, as separate
  steps: each step builds with 0 warnings and passes all tests at its own state, and the agent saves one patch per
  step (`git diff` restricted to its files, applying in order on HEAD) in the scratchpad.
- Resume the same agent with `SendMessage` for the next batch: it keeps what it learned.
- Do not start a second agent in the files of a running one. Work in other files (XAML beside the libraries, an
  example file, a script) may run at the same time; tell both agents about each other.
- The brief names the user's ruling word for word, the cases to cover, "tests that show the fault first", and the
  standing limits (no player run unless needed, no transport buttons, no commit, no manual, no `.tpl` change,
  Backlog entry removed, knowledge file updated).
- Right after starting or queueing, describe the next entry. Do not wait for the agent.

## 4. When a batch comes back

1. Verify on the whole tree yourself: `player.ps1 build` (0 warnings), `player.ps1 test`, `run-smoke.ps1`. A smoke
   failure is looked into (read `results.md`, rerun the scenario alone) before anything is committed.
2. Commit one entry per commit: `git stash`, then per patch `git apply`, `git add -u`, commit; at the end
   `git diff stash@{0}` must be empty, then drop the stash. Files of another agent that are still in the tree
   stay out of the commit.
   A single-step result needs no patch: check `git status` shows only that agent's files, `git add -u`, commit.
   A smoke scenario that fails once while every scenario runs at twice its usual time (the machine is busy with
   the test run before it) is rerun alone, twice; if both pass, commit, note the failure in the backlog, and ask
   the agent whether its change could cause it.
3. Do not push per entry: every push starts a CI run. Push once per batch of commits or at the end of the session.
4. Tell the user per entry what was built, what came out differently from the description (the agent's choices),
   and what is not verified (sound, real mouse, PowerPoint).
5. New flaws the agents found go to the end of their group and get their turn.
6. An agent's report often holds a second cause or a wider fault than the entry said (the operator's "set next"
   never reached the playback; the panning chain was only partly immune). Tell the user: it changes what they
   believe about the player.

What the agents need in the brief to come back with a usable result:

- the questions to answer besides the fix ("say what happens to ...", "name what Wendy has to bind"), each with
  the expectation, so a deviation shows in the report;
- the neighbouring entries that must not be fixed in this step, and a request to say how the step interacts with
  them;
- when two agents share the tree: which files are whose, "retry later if the build fails in the other's files",
  and a patch of the first step before a second step touches the same file.

## 5. Keep track

Entries decided but not yet started are easy to lose in a long session: keep the queue in every status message
("queued behind entries 12 and 13"), and at the end list what was done, what is queued, what the user declined and
what is still undecided.
