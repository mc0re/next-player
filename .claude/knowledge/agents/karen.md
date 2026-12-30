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
- Grep globs with spaces in folder names (`Audio channels`) break `{a,b}` globs: scope by the `path` parameter.
- Files without a BOM in the repository: `AudioChannelLinkMapping.vb`, `NamedEnvironmentInfo.vb`,
  `PlaylistEnvironmentDescription.vb`, `ModelReference.vb`; not a finding of a diff that only touches them.
- The audio configuration path: `Common/Channel-based config`, `AudioChannelLibrary/Audio channels` and
  `Audio interfaces`, `PlayerActions/Configuration/PlaylistEnvironmentConfiguration.vb` (the serialised environment),
  `NextPlayer/Configuration`, `AppConfig`, `Environment editor`, `Settings`, `Audio/OutputWarmUp`, the device hosts in
  `AudioChannelLibrary/Output hosts`, the matrix in `WpfResources/Controls/ChannelLinkCell.vb`, `ChannelLinkLanes.vb`,
  `ChannelEditorControlBase.vb`, `ChannelViewRules.vb` and `NextPlayer/Settings/ChannelEditorControlBase.xaml`.
