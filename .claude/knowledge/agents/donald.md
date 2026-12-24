# Donald - notes about the wording and the manual of NexT Player

## Terms in use

- Items of the playlist are "actions"; the one picked in the list is "the selected action". Starting it (Enter,
  double click, the editor's button with tool tip `Start "<name>"`, voice "Play this", "Execute <n>") is "a start
  from the list"; `Z` / `Restart "<name>"` / voice "Replay" is "a restart" (the code says `PlayAgain`, the command
  text is "Again"). "Next" is "Next" (tool tip `Start next action "<name>"`). Do not write "direct start" or "manual
  start" for the first two: "Next" and the parallel keys are manual starts too.
- The trimmed part of a file: the manual says "cut-off" and "start and stop points", the editor labels are "Start
  at" / "Stop by", the code `StartPosition` / `StopPosition`. User-facing: "start point", "stop point".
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
  The other clock: "wall clock" (tool tip, manual 4.3) vs "Time of day" (enum description) is still undecided.
  The enum descriptions of `DelayReferences` ("Playlist clock", "Time of day", ...) are user-visible: via
  `PlayerAction.DelayReferenceName` they appear in the start-delay tool tips of the action editor
  (`StartDelayControl.xaml`: `"Playlist clock" start + 00:05`) and in the printed reports ("Start ... into
  'Playlist clock'"). They are not serialized (the `.tpl` holds the member name `MainClock`), so their wording may
  change.
- Seeks and the mark share one catch-up rule: the manual states it in full in 5.3 ("A start from the mark brings the
  show to where it would be ..."); 5.2 (waveform bar) gives the short form and refers to 5.3. "Moving the playback
  position" is the manual's term for a seek.
- Messages of the message list: `<name>: <what happened>.`; voice texts are short sentences ("Playing <name>.").
  `MessageLogControl.LogCommandExecuted` holds the texts of `CommandMessages`; `AddVoiceMessage` only speaks,
  `AddTextMessage` only writes.

## What carries meaning to code

- Button tool tips: `player.ps1 invoke` and the UI scripts find buttons by the exact text; run scripts under
  `C:\Temp\next-player\<task>\round<N>\scripts\` also look up `HelpText` (tool tip) of other elements, e.g. the skin
  editor row. Grep `.claude` and `C:\Temp\next-player\<task>` before changing one.
- Voice phrases (third column of `Common/Voice commands/CommandList.vb`) are recognised; the second column is only a
  description. Command keys, `AutomationId`s and `CommandMessages` member names are code.
- `TestMessageLog` records `CommandMessages` names and arguments, not texts, so message texts can change freely.

## The manual

- `NextPlayer/Resources/LocalHelp.rtf` is Word RTF, pure ASCII, CRLF (83 814 lines, 11 MB of hex pictures), git
  attribute `diff=astextplain`. The application shows it in `AboutWindow` with `TextRange.Load(..., DataFormats.Rtf)`
  (WPF reader): paragraphs, bold/italic, fonts, `\ls` bullet lists and pictures are safe.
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
