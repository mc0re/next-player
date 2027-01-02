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
  (minutes:seconds.milliseconds)`. A "not used" state reads `<reason>: not used`. The file editor's read-outs under
  the waveform: `Playback position` (left) and `Time left to the end of the file` (right, `PlayRemaining` =
  duration - position, so the whole file when loaded and duration - start point after a stop; it ignores the stop
  point, Backlog); manual 4.4 says "Current playback position and the time left to the end of the file".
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
  (`.claude/tests/ui/run-smoke.ps1`). Picture run scripts crop by tool tip (`Crop-Tip` of the `manual-pictures`
  skill): a changed tip breaks the next picture pass's copies of them.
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
- Pictures and text of the effect operations: 4.5 the four volume buttons (`*` pressed) and one icon per bullet, 4.6
  the 2D editor and the 3D editor (Y selected), both 587 x 357 px (numbers shift: extract first); crops of a 1000 x 940
  shot: effect settings box (409, 390, 984, 698), volume graph (408, 432, 982, 668), tool row (409, 670, 984, 697).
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
- Pictures: the `manual-pictures` skill (extract, shoot, crop, embed, check); a new picture in the text goes in at a
  placeholder word written with the Edit tool.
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

- The procedure and its scripts are the `manual-pictures` skill (on top of `player-screenshots`); the run folders of
  the earlier passes under `C:\Temp\next-player\manual-*` are not needed any more.
- `player.ps1 invoke` works from the PowerShell tool, not from `powershell.exe -Command` or `pwsh -File`.
- Keys typed on the desktop during a run reach the player ("." added an effect, Space started "Next" on 2026-12-25):
  restore the example with `git checkout` if it changed.
- The idle overview: the file editor of "Undiscovered creature" shows the stop row; `Set-MessageListScroll 1` shows
  plain and "Warning: " lines. During playback ("Next" = "Flute music") one step shows "Voice recognition stopped."
  and a "Warning: " line.
- The Voice control tab for pic141: 1250 x 700, a feedback voice chosen by ExpandCollapse + SelectionItem (the copy's
  settings keep "Microsoft David Desktop"). The "Audio 1" window (pic130): Settings, "Audio output", the first
  "Setup channel" button, `Set-WindowBounds` to (1010, 60, 313, 448).

## Pictures of the manual

- After the stop-kind pass (2027-01-01): 151 numbered pictures, 140 shown by WPF, 8.74 MB. pic073 4.4 waveform group
  with "Play for", pic074-pic076 the three stop kind switches (30 px, 360 twips), pic141 Voice control tab (1250 x
  700, 9000 twips, end of the first 6.3.6 paragraph after `\line`).
- Playback pass (2027-01-02, same numbering): pic006 overview during playback ("Flute music" playing, clock 00:00:15),
  pic130 the "Audio 1" channel window with a live level (313 x 448 px, 3200 twips). Checked against live shots and
  left: pic112 (5.2 waveform bar: it is the editor with "Common" collapsed, the look is unchanged), pic013, pic016,
  pic020-pic022 (playing, paused, next icons). The "Clipped:" mark of 5.1 still has no picture.

- The repository folder is `Docs/` (capital D, tracked as such): README links must say `Docs/images/...`.
- Replacing an old picture shrinks the file a lot (the old WMF fallbacks were uncompressed). A `{\*\listpicture` in
  the list table is pic001.
