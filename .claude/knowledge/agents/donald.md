# Donald - notes about the wording and the manual of NexT Player

## Terms in use

- Items of the playlist are "actions"; the one picked in the list is "the selected action". Starting it (Enter,
  double click, the editor's button with tool tip `Start "<name>"`, voice "Play this", "Execute <n>") is "a start
  from the list"; `Z` / `Restart "<name>"` / voice "Replay" is "a restart" (the code says `PlayAgain`, the command
  text is "Again"). "Next" is "Next" (tool tip `Start next action "<name>"`). Do not write "direct start" or "manual
  start" for the first two: "Next" and the parallel keys are manual starts too.
- The trimmed part of a file: user-facing "start point", "stop point" (the manual no longer says "cut-off"); the editor
  labels are "Start at" and the stop kind ("Stop at" / "Play for" / "Cut end"), the code `StartPosition` /
  `StopPosition` / `StopKind`.
- The "play from here" mark: `"play from here" mark` in tool tips and the manual (lower case in a sentence, quoted),
  "the mark" where clear; it looks like "a line with a small flag" (the code says pennant). Keys `Ctrl+M`,
  `Shift+M`, `Ctrl+Shift+M`; voice "Mark here", "Remove mark", "Remove all marks".
- Time tool tips name the format in brackets: `Duration (minutes:seconds)`, `"Play from here" mark
  (minutes:seconds.milliseconds)`. A "not used" state reads `<reason>: not used`.
- The clock at the top of the main window (area 5) is the "playlist clock" everywhere (user's decision): manual
  (area 5 paragraph, 4.3 delay references, keep-awake in 5.1), tool tips `Playlist clock: time since the playlist
  started, without pauses` and `Delay refers to the playlist clock`, code, task files and log (the log line
  `... because 'playlist clock' position is ...` is matched by the smoke test S8). The enum member stays
  `MainClock`; "player clock" survives only in the `About.rtf` release history (2.1.2), which is left as written.
- The other clock is "time of day" wherever the user sees it (user's decision 2026-12-25): tool tip `Delay refers to
  the time of day`, enum description "Time of day", manual 4.3 bullet "Time of day; delay specifies ...", 5.1 "an
  action started at a time of day", passive mode "by the playlist clock or at a time of day". Code comments,
  identifiers (`WallClock`, `DelayReferenceWallClockImage`), tests and log lines ("wall time") keep "wall clock".
- What plays on one speaker is a "physical channel" in every message, log line and manual sentence (user's decision
  2026-12-25), the settings' term; never "output". Messages: `Physical channel '<description>' cannot be opened:
  <error>` (a missing device: `<error>` = `The device of '<description>' is not available.`, from the device host),
  `... cannot play / stop the test tone: <error>`, `... plays nothing: its device
  channel N does not exist, the device has M channel(s).`, `The delay of X ms on physical channel '<d>' is outside
  0 to 1000 ms; Y ms is used.`, `<Operation> failed on physical channel '<d>': <error>`, and the open failure
  `Logical channel N has no physical channel that can be opened.` (shown after the file name). Serilog placeholder
  `{PhysicalChannel}`. The settings column "Out ch" (manual "Output channel") is the device channel number, which
  the message calls "device channel"; "Audio output" (settings tab) and the code's `Output` names stay.
  Since 2027-01-01 also: `Physical channel 'X': device 'Y' is not connected; it stays silent.` (Wave Out, the
  prefix from `AudioEnvironmentStorage.CheckDevices`, the rest from `WaveOutAudioInterface.CheckDevice`),
  `Physical channel 'X' uses device 'Y'.` (old playlist), `Physical channel 'X' is clipping ...`, `Environment 'y' has
  no physical channels: ...`, the clip tool tip `Clipped physical channels in this show:`, the voice feedback texts
  (`... has no physical channel in environment ...`). Left:
  `... is linked to no output in environment ...`, matched by the smoke runner (Backlog). New code keeps bringing
  "output" back: grep `"Output '` and `outputs` in message strings on every pass.
- Message levels: the list shows `Warning: ` / `Error: ` before a line (`MessageFeedback.AddPrefix`), no time stamp;
  warnings and errors also go to the Serilog log. Voice feedback: "Feedback channel" with "(none)" (channel 0, the
  default: nothing spoken; no line under the box since 2027-01-01, the message-list notices of
  `VoiceFeedbackRoute.GetNotice` say when it is not heard), the "Speak" row "Errors" /
  "Warnings" / "Confirmations" (only while voice control is allowed); answers that did nothing ("No item is selected
  ...", "... mark not set.") are confirmations; the lists of "What can I say" / "List triggers" are always spoken
  when a channel is chosen and also written to the list.
- The enum descriptions of `DelayReferences` ("Playlist clock", "Time of day", ...) are user-visible: via
  `PlayerAction.DelayReferenceName` they appear in the start-delay tool tips of the action editor
  (`StartDelayControl.xaml`: `"Playlist clock" start + 00:05`) and in the printed reports ("Start ... into
  'Playlist clock'"). They are not serialized (the `.tpl` holds the member name `MainClock`), so their wording may
  change.
- Seeks and the mark share one catch-up rule: the manual states it in full in 5.3 ("A start from the mark brings the
  show to where it would be ..."); 5.2 (waveform bar) gives the short form and refers to 5.3. "Moving the playback
  position" is the manual's term for a seek.
- Effects: "volume effect" and "panning effect" everywhere the user looks (manual, editor headers, reports, add bar
  tool tip "Add volume effect", voice "Add volume effect" / "Add panning effect"; a saved voice configuration keeps
  its old phrase). Only identifiers say "automation" (`AddAutoPanningCommand`, `PlayerActionPanningAutomation`). The
  panning effect has "2D" / "3D" modes (mode tool tips "Effect moves the sound by panning (left - right)" / "... by
  coordinates (X, Y, Z)"). Operations: four buttons per editor, names in `AutomationProperties.Name` and tool tips in
  `NextPlayer/Skins/EffectTypeControl.xaml` (2026-12-25: Set / Multiply / Chain multiply / Bypass, Set / Shift /
  Chain shift / Bypass). The user wants one "apply"-based term and the same icons for buttons 2 and 3 of both
  effects, and the 2D / 3D hint line behind a "?" icon with "affected": read the XAML before quoting them.
- The manual describes the player as it is: no "yet", "now", "new feature"; an unbuilt button is simply not
  mentioned (3.3 says the key and the voice command).
- Messages of the message list: `<name>: <what happened>.`; voice texts are short sentences ("Playing <name>.").
  `MessageLogControl.LogCommandExecuted` holds the texts of `CommandMessages`; `AddVoiceMessage` only speaks,
  `AddTextMessage` only writes.
- Effect operations (2026-12-31, `EffectTypeControl.xaml`): Set / Apply to original / Apply on top / Bypass for both
  effects; a new volume effect is "Apply on top", a new panning effect "Set" (left-to-right sweep). "Pause
  playback" replaced Stop and pauses parallels, effects, texts and slides too; MediaStop is Reset, MediaPlayPause
  toggles pause and resume.

- Mix switches (editor `SetParallelControl.xaml`, row icons `ActionStatusIndicator.xaml`, same texts in both):
  "Main line, previous actions play on" / "... stop previous main line actions" / "... stop all previous actions" /
  "... cross-fade with previous main line actions", "Parallel line"; never "timeline" in user text (only the skin's
  `Timeline*` brushes and the skin editor row "Timeline"). "Cross-fade" with a hyphen, as the manual.
- The environment window and its tips say "environment" (never "configuration") and "computer" (never "machine").
- Save (Ctrl+S) always opens the file dialog: tool tip "Save the playlist under a new name"; voice description
  "Save playlist under a new name"; manual 3.1 the same. Automatic saving is a setting (`SavePlaylistOnChange`),
  so a text must not promise it.
- The `Text` of the routed commands in `Skins/Commands.xaml` is shown nowhere (no binding reads it); the voice tab
  shows the second column of `CommandList.vb`. `StopActionCommand` "Stop" is the selected action's stop ("Stop
  this"), not the operator's pause (`StopCommand` "Pause").
- Axes: +X right, +Y "In front", +Z "Above" (position editor). The voice commands follow that: "Position forward"
  moves towards "In front" (+Y) although its key is `CoordinateYDownCommand` (names and phrases kept, `PositionMoves`).
- A report is not kept anywhere but the session transcript (`%USERPROFILE%\.claude\projects\C--Dev-next-player\
  *.jsonl`, searchable with `Select-String`): put lists of slips left for later into `Backlog.md`, not only the report.

## What carries meaning to code

- Button tool tips: `player.ps1 invoke` and the UI scripts find buttons by the exact text; run scripts under
  `C:\Temp\next-player\<task>\round<N>\scripts\` also look up `HelpText` (tool tip) of other elements, e.g. the skin
  editor row. Grep `.claude` and `C:\Temp\next-player\<task>` before changing one.
- Check box captions are UI Automation names: smoke S2 finds "Allow drag-and-drop in the playlist"
  (`.claude/tests/ui/run-smoke.ps1`). The picture scripts of the manual (`manual-3\round1\scripts\s1a.ps1`, `s1n.ps1`)
  crop by tool tip: update them with a tool tip change.
- Voice phrases (third column of `Common/Voice commands/CommandList.vb`) are recognised; the second column is only a
  description. Command keys, `AutomationId`s and `CommandMessages` member names are code.
- `TestMessageLog` records `CommandMessages` names and arguments, not texts, so message texts can change freely.

## The manual

- `NextPlayer/Resources/LocalHelp.rtf` is Word RTF, pure ASCII, CRLF (about 75 700 lines, 10 MB, mostly hex
  pictures), git attribute `diff=astextplain`. It is a WPF `Resource` of the exe: the About window shows a change
  only after a build, so check it with a FlowDocument render instead. The application shows it in `AboutWindow` with `TextRange.Load(..., DataFormats.Rtf)`
  (WPF reader): paragraphs, bold/italic, fonts, `\ls` bullet lists and pictures are safe.
- Section numbers are typed text, not Word numbering; a cross reference is a `REF _Ref...` field whose `\fldrslt`
  holds the number and title as text (some references are plain text, e.g. "(section 4.9 Comment action)"). A new
  section means renumbering the following headings and every `\fldrslt` / plain reference by hand: grep the number.
  Since 2026-12-25: 3.2.4 Panning effect, 3.2.5 Slide output, 3.2.6 Text output, 3.2.7 Status icons; 4.6 Panning
  effect, 4.7 Slide, 4.8 Text outputs, 4.9 Comment action, 4.10 Auto follow.
- The sentence to change when the add bar gets a panning button: 3.3, after `[,]`: "The voice command “Add panning
  effect” does the same." (add the button picture as for `[.]`).
- Pictures and text of the effect operations: 4.5 pic070 (the four volume buttons, `*` pressed) and pic071-pic074
  (one icon per bullet), 4.6 pic082 (2D editor) and pic083 (3D, Y selected); crops of a 1000 x 940 shot at
  (409, 390, 984, 698) still fit after the right pane's `MinWidth` change.
- No key list; keys are written inline as `[Ctrl+M]` at the start of an item. Cross references read
  `(section 4.4 Audio file)`. Quotes are `\'93` / `\'94`, apostrophes `\rquote`, dashes `\endash`.
- Section 5.1 is a run of picture-plus-key paragraphs; a plain body paragraph after `[Z]` (before the 5.2 heading)
  reads fine. Sentences can be appended inside an existing run before its `\par }` (as done for the waveform bar).
- Paragraph patterns to copy: heading 2 = the `\pard\plain \ltrpar\s2 ...` line before "5.2 Controls during the
  playback"; body = `\pard\plain \ltrpar\ql \li0\ri0\sa200\sl276\slmult1 ...`; bullets = list override `\ls7`
  (`\fi-360\li720`, `{\listtext ... \f3 ... \'b7\tab}`); inside an existing bullet list Word repeats
  `\par {\listtext...}}` without a new `\pard`.
- The Edit tool works on the file (read only the lines needed: grep `-n -a` for the text first), but it strips the
  trailing space before CRLF on the lines it writes; harmless in RTF (CR ends a control word), visible in the diff.
- Check after an edit: load with WPF in Windows PowerShell 5.1 (`powershell.exe -STA`, a `FlowDocument` and
  `TextRange.Load`), write `TextRange.Text` to a file and diff it with the text before; walk `List` / `ListItem`
  to see that bullets became list items; also load into `System.Windows.Forms.RichTextBox`.
- Whole-manual rework for 3.0.0 (2026-12-31): the order of the sections stayed (moving a section with pictures
  is impossible with the Edit tool); 6.3.2 is now "Audio output settings" (the Media Player section is gone), 6.3
  lists the five Settings tabs. Open markers in the text read `[TO CHECK ...]`: grep them before a release (none
  left after the picture pass of 2026-12-31).
- The stop of a file has three kinds, words in `PlayerActions/Data models/StopKindNames.vb`: "Stop at" (from the
  start), "Play for" (length from the start point; the default without a stop), "Cut end" (from the end; an old
  `.tpl` loads so). Manual 4.4 says "start point" / "stop point" and "time" for the boxes; the report "Transcript"
  prints the same words. `<StopPosition>` in the `.tpl` stays the cut from the end; `<StopLength>` /
  `<StopFromStart>` after it give the kind (handy to put a stop of a kind into a playlist copy for a picture).
  "Love letters" ("Cut end 02:44.837") plays 0:00-0:43. The mark lane accepts only StartPosition to
  (duration - StopPosition).
- The output level read-out (6.3.3.1, `LevelBarBallistics.FormatReadOut`): numbers beside "Player" and "Device" under
  the bar, the peak held 1.5 s; quoted as shown, with a hyphen ("-12 dB"), while the prose writes `\endash 60 dB`.
- Working method that held: `scratchpad\skeleton.ps1` writes the RTF without hex lines (a trailing space marked
  `~SP`); read the exact lines with Read (offset) and pass several whole lines as `old_string` - the trailing
  spaces match. Pitfalls: a literal space at a line end is lost (gave "Out ch– the"; put the space before the
  control word on the next line); when the old text ended just before `\par }`, the new text must not add a `}`;
  a temporary marker word (`DELETEFROMHERE`) helped to cut a long block in a second edit. Reading hex lines by
  accident costs much context: grep `-n` the text first, then Read only those lines.
- A new body paragraph right after an existing one: append `\par <text>` on the same line inside its group (as in
  6.3.6, the "Speak" paragraph); WPF reads it as a second `Paragraph`, CR/LF stay equal. Section 2 area 9 names the
  log file `C:\\Temp\\NextPlayer.log` (backslashes doubled in RTF). The "Position ..." voice commands are not
  described in the manual.
- Sub-bullets (the "o" level) are `\ls6\ilvl1` with `\fi-360\li1440` (mapping types in 4.4): a new run of them needs
  its own `\pard` after the first `{\listtext ...o\tab}}`, and the level-0 bullet after them a `\pard ... \ls6
  ...\lin720` again; the following items of the same level repeat only `\par {\listtext...}}`. WPF shows both levels
  as "•" in the plain text, nested.
- A picture at a placeholder word: write the word (`STOPKINDFROMSTART`) into the text with the Edit tool, then let the
  embed script replace it (`where = 'replace'` in `manual-stop\round1\scripts\embed_stop.py`).
- 6.3.3.3 Audio link (about line 50053) holds the link editor: the "Input channel mapping" paragraph, then the row
  rule (ticked channels evenly along the balance control in file order, its dots; 5.1 WAV order; tick per physical
  channel) and the 3D row of points ("Stereo width" from first to last). The UI calls the row's slider "balance
  control" (`BalanceControl`, tool tip "Balance between the ticked channels (two or more); not used for 3D sounds").
- `git show HEAD:...LocalHelp.rtf` gives LF line ends (the blob); for the rtf-check "before" copy the unchanged working
  file instead. Never pipe it through PowerShell `Set-Content -NoNewline` (drops every line end).
- Text appended into a group that holds only punctuation (`{\rtlch ... \insrsidN .}`) has no `\loch\f31506` and
  renders in the serif default font: close that group and open one with `\hich\af31506\dbch\af31505\loch\f31506`.
  Only a page render shows this; the plain-text diff does not.

## Runs for screenshots

- The started player comes to the foreground: keys typed on the desktop meanwhile reach the playlist ("." added an
  effect, Space started "Next" in the run of 2026-12-25; the message list showed "not ready for key '`'"). Keep the
  run short, look at the log and the message list after it, restore the example with `git checkout` if it changed.
- `player.ps1 invoke` works from the PowerShell tool, not from `powershell.exe -Command` or `pwsh -File`.
- Locked session ("Windows Default Lock Screen" in the foreground, `LogonUI` running): a plain shot is black, but a
  shot after a 1 px resize nudge is right. `C:\Temp\next-player\manual-panning\round2\scripts\lib.ps1`
  (`Save-NudgedShot`: TransformPattern resize to height + 1, 700 ms, back, 900 ms, then `player.ps1 shot`) worked for
  every shot of 2026-12-25, including after a row change and an expander collapse. Look at each picture anyway. Do not
  leave a player running into the unlock (it takes the user's keys).
- Taller effect graphs for pictures: collapse the editor's "Common" expander (`ExpandCollapsePattern` of the Group
  named "Common"); the 3D axis buttons are radio buttons found by tool tip (`SelectionItemPattern.Select`). Crops at
  the 1000 x 940 px window: effect settings box (409, 390, 984, 698), volume graph (408, 432, 982, 668), tool row
  (409, 670, 984, 697); scale 7.06 twips per px like pic066.
- `C:\Temp\next-player\manual-panning\round3\scripts\shots.ps1` takes the 2D, 3D (axis Y) and volume editor shots in
  one run (about a minute with the player started on round1's `Panning example.tpl`); round3's `embed_pictures.py`
  replaces pictures by name (`REPLACE`), checking each against a fresh extraction in `round3\old`.
- Effects cannot be added without keys: write them into the playlist copy as XML
  (`C:\Temp\next-player\manual-panning\round1\scripts\make_playlists.py`: a 2D and a 3D panning effect after "Love
  letters" and "Flute music"; the `Source files` folder is copied beside `Playlists` so the relative paths work).

- 3.0.0 picture pass (2026-12-31), scripts kept in `C:\Temp\next-player\manual-3\round1\scripts\` (the older
  rounds' folders are gone: copy what is needed): `lib.ps1` (dot-sources the skill's `shot-lib.ps1`; `Sel`,
  `Dump-Elements` = every element with type, name, tool tip, id and rect relative to the window, `Crop-Tip`,
  `Save-FreshWindowShot` / `Save-WindowWithPopups` for dialogs, `Set-WindowBounds`), `crops.txt` + `crops.py` (crop
  table: name shot x y w h; coordinates from the dumps), `overview.py` (numbered areas of section 2),
  `extract_pictures.py`, `embed_pictures.py`, `contact.py` (contact sheets), `render.ps1` (FlowDocument pages to PNG),
  `check.ps1` (rtf-check text diff, CR/LF, WPF image count), `make_pictures_tpl.py` (a long global parallel "Rain"
  and a 3D panning effect "Fly over the audience" added to a copy), `recent.ps1` (a staged recent list).
- Start the player once (`start.ps1`) and run short scripts against it: smoke-lib finds the running player by
  `player.json`, so a script need not start or stop it.
- Mixed DPI: the primary screen is 120 DPI (1536 x 864 logical), the second 96 DPI. The main window opens on the
  primary, but Settings, About, the position editor open on the second; move them with `Set-WindowBounds` (it
  corrects the TransformPattern units, which differ from the physical rects) before a shot, so the pictures share
  the main window's scale. A Settings window resized without that grew to 3500 px.
- `Save-WindowWithPopups` lays in only windows that UI Automation does not list as player windows (pop-ups);
  otherwise an overlapping dialog is painted over the shot. The help pop-up "About output types and timing" needs
  the dialog 1078 px high to fit.
- Not shootable: a WPF ComboBox pop-up (the environment drop-down) - ExpandCollapse expands it and its items are
  listed, but no visible window appears. Choosing a combo entry that opens a modal window ("Manage...") through
  SelectionItemPattern times out, but the window does open and can be shot.
- Parallel looks without the main line: a global parallel plays at once (and starts the playlist clock); "Pause
  playback" then shows the paused arcs. A 1 s file is too short for a shot: use a long file in a playlist copy.
- The copy player's recent list is `%LOCALAPPDATA%\MC\NextPlayer.exe_Url_jktqk5m0rvx4bltoqxsnfbytihevuhhv\
  RecentPlaylists.xml`, shared by every `-Copy` run and read each time the list opens: back it up, write the list
  for the picture (paths that exist, one that does not for "Not found", `IsPinned` + `PinnedAt`), restore after.

- Stop-kind pass (2027-01-01), scripts in `C:\Temp\next-player\manual-stop\round1\scripts\` (copies of manual-3's,
  paths changed): `start2.ps1` starts on `work\Playlists\All features example.tpl` written from `git show HEAD:` (NOT
  `New-PlaylistCopy`, which copies the user's working copy), `s1.ps1` / `s6.ps1` editor and overview shots,
  `s4.ps1` the Voice control tab at 1250 x 700 with a feedback voice chosen by ExpandCollapse + SelectionItem (the
  copy's settings now keep "Microsoft David Desktop"), `crops-stop.txt`, `embed_stop.py`.
- The overview needs no playback: idle, the file editor of "Undiscovered creature" shows the stop row, and the
  message list scrolled one line (`ScrollPattern.Scroll(NoAmount, SmallIncrement)` on id `PART_Scroller`) shows
  plain and "Warning: " lines instead of the load line with the temp path. Areas 8 (400, 277, 994, 818) and 9 (400,
  820, 994, 936) in `overview.py` for the current layout.
- `Get-CrashEvents` throws when the script did not start the player itself (no start time): call `Stop-SmokePlayer`
  before it, or in a `finally`.
- Counting CR / LF bytes of the 8.7 MB RTF with a PowerShell pipeline takes minutes: use Python
  (`b.count(b'\r')`).
- Shots during playback (user allowed it for the pass of 2027-01-02): scripts in
  `C:\Temp\next-player\manual-playback\round1\scripts\` - `play2.ps1` presses "Next" ("Flute music"), scrolls the
  message list (`SetScrollPercent(-1, 0)` then one `SmallIncrement` shows "Voice recognition stopped." and a
  "Warning: " line), shoots, and pauses and resets in a `finally`; `play1.ps1` also opens Settings, "Setup channel"
  of physical channel 1 and shoots the "Audio 1" window with a live level (`Set-WindowBounds` to the primary screen
  first). Each locked-desktop step costs about 2 s (a shot 5 s): a run of four shots plays about a minute. The
  committed example's "Undiscovered creature" has a "Cut end" stop: add `<StopLength>126040</StopLength>` after its
  `<StopPosition>19311</StopPosition>` in the copy for "Play for". During playback the row shows the position under
  the duration (in place of the mark time), the editor the time left right of the waveform.

## Pictures of the manual

- After the stop-kind pass (2027-01-01): 151 numbered pictures, 140 shown by WPF, 8.74 MB. pic073 4.4 waveform group
  with "Play for", pic074-pic076 the three stop kind switches (30 px, 360 twips), pic141 Voice control tab (1250 x
  700, 9000 twips, end of the first 6.3.6 paragraph after `\line`).
- Playback pass (2027-01-02, same numbering): pic006 overview during playback ("Flute music" playing, clock 00:00:15),
  pic130 the "Audio 1" channel window with a live level (313 x 448 px, 3200 twips). Checked against live shots and
  left: pic112 (5.2 waveform bar: it is the editor with "Common" collapsed, the look is unchanged), pic013, pic016,
  pic020-pic022 (playing, paused, next icons). The "Clipped:" mark of 5.1 still has no picture.

- After the 3.0.0 pass: 147 numbered pictures (136 shown by WPF), file 8.55 MB. Nine pictures were inserted (Load list in 3.1,
  parallel looks in 3.2.2, paused mark in 3.2.7, add list and panning icon in 3.3, Audio output tab with the help in
  6.3.3, position editor in 6.3.4, Appearance tab in 6.3.7, About in 6.4): extract again before the next pass, the
  numbers after each shifted. `embed_pictures.py` quantizes PNGs over 8 KB to 256 colours (no visible loss on these
  screenshots, a third of the size) and writes 8 bit WMF fallbacks of at most 300 px.
- The repository folder is `Docs/` (capital D, tracked as such): README links must say `Docs/images/...`.

- 138 pictures in 256 `{\pict` groups (2026-12-25, after the panning pictures): an inline picture is `{\*\shppict{\pict ...\pngblip ...}}`
  followed by `{\nonshppict{\pict ...\wmetafile8 ...}}` (the WMF fallback, same goal size); a floating picture is a
  `{\shp ...}` with the PNG in `{\sp{\sn pib}{\sv {\pict ...}}}` and the WMF in `{\shprslt ...}`, and its own box
  `\shpinst\shpleft\shptop\shpright\shpbottom` (twips) that must follow a size change. A `{\*\listpicture` in the
  list table is pic001. The WPF reader shows 127 of them.
- Displayed size = `\picwgoal` x `\picscalex` / 100 (twips; 567 per cm); `\picw` / `\pich` are the goal in 0.01 mm
  (goal x 2540 / 1440), independent of the pixels. `\bliptag` is the first 32 bits of `\blipuid` (signed); a new
  picture gets the MD5 of its PNG as uid. Hex lines are 128 characters, CRLF.
- Old pictures: the default skin at about 100 %, small crops (icons 27 to 45 px, rows about 280 px wide), the window
  overview (pic006, areas tinted and numbered) on a transparent canvas of aspect 1.373.
- Tools of the first rounds (their folders under `C:\Temp` are gone; the 3.0.0 pass rewrote them, see above): `extract_pictures.py` (every group
  to `picNNN.png` / `-fallback.wmf` plus `index.txt` with line, size and the text around), `embed_pictures.py`
  (replace by name, insert at a placeholder word copied from a template picture, WMF fallback generated as an 8 bit
  DIBSTRETCHBLT, shape boxes fitted, dry run without `--write`), `render-rtf.ps1` (FlowDocument pages to PNG, by
  page or by text), `wmf-render.ps1` (a fallback WMF to PNG), `shot.ps1` (DPI-aware PrintWindow), `ui.ps1` (select,
  tab, resize, close, invoke by position through UI Automation), `setmark.ps1` (the "play from here" lane takes a
  `RangeValuePattern.SetValue` in ms: a mark without the mouse). Python with Pillow is installed (run without `-I`).
- Numbering before the panning pictures (`C:\Temp\next-player\manual-panning\round2\old\index.txt`): pic006 window
  overview, pic014 volume effect row, pic022 volume status bar, pic073 effect targets, pic078 volume graph, pic079
  "Stop after" row, pic110 print window, pic112 export window. Four pictures were inserted after it (panning row in
  3.2.4, status bar in 3.2.7, 2D and 3D editors in 4.6): extract again before the next pass. The embed script's `R`,
  `REPLACE`, `INSERT` are edited per pass (round2's copy gives each insert its own `\shplid`); replacing an old picture
  shrinks the file a lot (the old WMF fallbacks were uncompressed). A placeholder inside a bullet after `\line` puts
  the picture under the bullet's text.
- Numbering: the extraction names every group except a `\nonshppict` one, so a shape's WMF result has a number of
  its own (pic026 after pic025); an inserted picture shifts the numbers after it in a new extraction.
