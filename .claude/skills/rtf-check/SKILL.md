---
name: rtf-check
description: Check an edit of the NexT Player manual (NextPlayer/Resources/LocalHelp.rtf) without Word and without the player, by loading it the way the About window does and comparing the plain text before and after. Use after any change to the RTF made with the Edit tool.
---

# Check an edit of the manual

The manual is hand-made RTF: pure ASCII, CRLF line ends. `AboutWindow.xaml.vb` shows it with
`TextRange.Load(stream, DataFormats.Rtf)` into a WPF `FlowDocument`, so that reader decides what works, not Word.

The text of the About tab, `NextPlayer/Resources/About.rtf` (its "Abbreviated change history" gets a line per
release), was saved by Word but is edited and checked the same way: no Word and no conversion needed. A history
line is a copy of its neighbour: `\par \hich\af37\dbch\af31505\loch\f37 <version>\tab <text>`, with an empty `\par`
line between two entries.

## Editing

- Copy the formatting of a neighbour: a heading from a heading of the same level, a body paragraph from a body
  paragraph, a bullet from an existing list (the `\ls<N>` of that list). Do not invent control words.
- Non-ASCII characters are escapes: `\'93` and `\'94` for the double quotes, `\'96` for a dash.
- The Edit tool drops a trailing space before a line end on the lines it writes. In RTF the line end then closes
  the control word, so the meaning is the same; expect it in the diff.

## Checking

1. Before the edit, save the text of the committed file:
   `git show HEAD:NextPlayer/Resources/LocalHelp.rtf > <scratchpad>\before.rtf`, then
   `powershell.exe -STA -File .claude\skills\rtf-check\rtf-text.ps1 -Path <scratchpad>\before.rtf -Out <scratchpad>\before.txt`
2. After the edit, the same for the working file into `after.txt`. Add `-Show '<regex>'` to print how the new
   paragraphs were read: a bullet must have `parent=ListItem`, body text `parent=FlowDocument` or `Section`.
3. Compare: `Compare-Object (Get-Content before.txt) (Get-Content after.txt)`. Only the added or changed
   sentences may differ. A load that throws, or text missing after the insertion point, means broken braces.
4. Count CR and LF bytes of the file: they must be equal (no bare LF).

It must be Windows PowerShell 5.1 (`powershell.exe`), not PowerShell 7: the WPF assemblies load there without
a project. Output files go to the scratchpad, not the repository.

Not covered: fonts and sizes as shown on screen. Look at the About window in a running player for those.
