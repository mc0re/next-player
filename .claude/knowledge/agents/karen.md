# Karen: what I know about this repository

- `.claude/worktrees/agent-*` hold stale copies of the sources (left-overs of agent runs). A search over the whole
  repository returns their hits first: scope every grep to the real project folders.
- Line numbers in `.claude/tasks/Backlog.md` entries go stale quickly; find the member by name and report the new
  `file:line`.
- Checking the backlog against the code (a chore that repeats): per entry one of STILL THERE, FIXED, CHANGED,
  CANNOT TELL BY READING (run observations: timings, UI Automation names, flaky tests), plus entries in the wrong
  section and duplicates. Entries about smoke scripts and flaky tests belong under "Tests and code hygiene".
- The other agents' unfinished work is usually in the tree during a pass: treat the working tree as the current
  state and say so.
