---
name: manual-pictures
description: Take, replace and insert the pictures of the NexT Player user manual (NextPlayer/Resources/LocalHelp.rtf) without Word - extract the numbered pictures, shoot the player from a copy of the committed example playlist (idle, or during playback with the user's agreement to sound), crop, draw the numbered areas of the window overview, embed each picture at the same displayed size with a new WMF fallback, and check that only the intended pictures and sentences changed. Use when a change of the UI makes pictures of the manual outdated, or when the manual gets a new picture.
---

# Pictures of the manual

The manual is hand-made Word RTF, pure ASCII, CRLF, about 8.7 MB, most of it hex pictures. The About window reads it
with the WPF reader (`TextRange.Load`), which decides what shows. Never rewrite it with another tool than the
scripts here and the Edit tool. Text edits are checked with the `rtf-check` skill; the shots themselves (locked
desktop, pop-ups, skins) are the `player-screenshots` skill's. This one adds what the pictures need.

Python: `python` is Python 3.11 from the Microsoft Store (`%LOCALAPPDATA%\Microsoft\WindowsApps\python.exe`) with
Pillow 10.4; there is no `py` launcher. Run it without `-I` (Pillow is in the user site). The `.ps1` files that load
WPF run in Windows PowerShell 5.1: `powershell.exe -NoProfile -STA -File ...`; `check-pictures.ps1` runs in either.

All output goes to `C:\Temp\next-player\<task>\round<N>\` (`<R>` below), never into the repository.

## Files

| File | What it does |
|---|---|
| `extract_pictures.py <rtf> <dir>` | every picture to `picNNN.png` (or `.wmf`), plus `index.txt`: line, kind, pixels, goal size, heading and the text around |
| `contact.py <dir> <prefix> [names]` | contact sheets of the extracted pictures, to find the ones to renew |
| `manual-lib.ps1` | helpers over `shot-lib.ps1`: `New-HeadPlaylistCopy`, `Sel`, `Dump-Elements`, `Crop-Tip`, `Save-FreshWindowShot`, `Set-WindowBounds`, `Set-Expanded`, `Set-MessageListScroll`, `Close-IfOpen`, `Invoke-WithPlayback` (header lists them) |
| `picture_playlist.py <copy.tpl> <out.tpl>` | the copy plus a long global parallel "Rain" and a 3D panning effect "Fly over the audience" |
| `recent-list.ps1 -Out <R> [-Restore]` | stages the copy player's recent list for the "Load a playlist" picture, and puts it back |
| `crops.py <table> <shots> <crops>` | crops by a table of `name shot x y w h` |
| `overview.py <shot> <out>` | the window overview of section 2 (pic006): areas 1-9 outlined and numbered in the margins |
| `embed_pictures.py <table.json> [--rtf f] [--write]` | replaces pictures by number and inserts new ones at an anchor text; dry run without `--write` |
| `check-pictures.ps1 -Before b.rtf -Work dir` | text diff, pictures shown by WPF, numbered pictures gone and new, CR = LF |
| `compare_pictures.py <before> <after>` | the picture part of the check alone |
| `render-pages.ps1 -Out dir [-First n -Last m]` | the manual as WPF shows it, page PNGs (816 x 1056) to look at |
| `wpf-images.ps1 [-Path f]` | the number of pictures WPF shows |

## Procedure

1. **Before.** Copy the working `LocalHelp.rtf` to `<R>\before.rtf` (a copy, not `git show HEAD:`, which gives LF
   line ends). `python extract_pictures.py <R>\before.rtf <R>\old`, then contact sheets of `<R>\old`, and find the
   pictures to renew in `index.txt` by the text around them. Numbers shift after every inserted picture: extract
   again before each pass, never reuse the numbers of an earlier one.
2. **Playlist.** A run script dot-sources
   `. 'C:\Dev\next-player\.claude\skills\manual-pictures\manual-lib.ps1' -Out <R> -Owner donald` (Windows PowerShell
   5.1, `-STA`). `New-HeadPlaylistCopy` writes the example as committed in HEAD under `<R>\work\Playlists`, with a
   junction to the sound files (not `New-PlaylistCopy`: it copies the working copy, which may hold the user's
   edits). What the picture needs and no key can add is written into the copy as XML before the start:
   - effects and parallels: `picture_playlist.py` (an element as the example's own, inserted after a neighbour);
   - a stop kind: `<StopPosition>` is the cut from the end, `<StopLength>` / `<StopFromStart>` after it give the
     kind ("Undiscovered creature" has a "Cut end" stop; `<StopLength>126040</StopLength>` after its
     `<StopPosition>19311</StopPosition>` makes it "Play for").
   Start with `Start-SmokePlayer $tpl` (a `-Copy` player with its own settings, one player at a time) and keep it
   running: short scripts against it find it through `player.json`; stop it at the end with `Stop-SmokePlayer`.
3. **Shots.** The main window at 1000 x 940 px gives crops of the size of the old pictures (their scale varies from
   about 7 to 11 twips per pixel: a replaced picture keeps its displayed width unless the table says another); `Sel` a row,
   `Save-FreshShot` (right on a locked desktop), `Dump-Elements` beside each shot for the crop coordinates, then
   `Crop-Tip` or a crop table with `crops.py`. Dialogs (Settings, About, the position editor, a channel window) open
   on the second screen, which has another DPI: `Set-WindowBounds` them onto the primary screen before the shot, then
   `Save-FreshWindowShot`. `Set-Expanded 'Common' $false` gives taller effect graphs; `Set-MessageListScroll 1` shows
   plain and "Warning: " lines instead of the load line with the temporary path. For pic006 run `overview.py` on the
   main window shot (check its area rectangles against the dump when the layout changed).
   - Mixed DPI: the primary screen is 120 DPI, the second 96 DPI; TransformPattern units differ from the physical
     rectangles there (a Settings window resized without `Set-WindowBounds` grew to 3500 px).
   - `Save-WindowWithPopups` lays in only windows UI Automation does not list as player windows, so an overlapping
     dialog is not painted over the shot. The help pop-up "About output types and timing" needs the Settings dialog
     1078 px high.
   - The 3D axis buttons of the panning editor are radio buttons: `SelectionItemPattern.Select` by tool tip. The
     "play from here" lane takes `RangeValuePattern.SetValue` in ms: a mark without the mouse.
4. **During playback** - only when the user agreed to sound on the speakers for this pass:

   ```powershell
   Sel 'Undiscovered creature*'
   Invoke-WithPlayback 'Start next action "Flute music"' {
       Set-MessageListScroll 1
       Save-FreshShot "$S\overview-playing.png"; Dump-Elements '' "$S\el-overview-playing.txt"
   }
   ```

   It pauses and resets in a `finally` and logs the sound time. On a locked desktop each step costs about 2 s and a
   shot about 5 s: four shots play about a minute. During playback a file row shows its position under the duration,
   and the file editor the time left right of the waveform.
5. **Embed.** Write a table (JSON; see the script's header): `replace` maps a picture number to a crop and a
   displayed width in twips (`null` keeps the old width; 567 twips per cm), `insert` puts a crop before, after or in
   place of an anchor text that occurs once. For a new picture in the text, write a placeholder word
   (`STOPKINDFROMSTART`) with the Edit tool first and insert with `replace`; after `\line` inside a bullet the picture
   sits under the bullet's text. Run it dry, then with `--write` (the old file stays as `LocalHelp.rtf.bak`, ignored
   by git; delete it after the check).
6. **Check.** `pwsh -NoProfile -File check-pictures.ps1 -Before <R>\before.rtf -Work <R>\check`: only the intended
   sentences may differ, CR and LF counts are equal, the WPF count rises by the inserted pictures only, and "gone" /
   "new" name only the renewed ones (a replaced picture appears in both, by its number before and after). Then look
   at the pages with `render-pages.ps1` and at the new pictures themselves. Text edited in the same pass: `rtf-check`.
7. **After the run.** `Get-LogErrors` and the message list; `Get-CrashEvents` only after `Stop-SmokePlayer` when the
   script did not start the player (it throws without a start time). A staged recent list is restored
   (`recent-list.ps1 -Restore`).

## The RTF of a picture

- Inline: `{\*\shppict{\pict ...\pngblip ...}}{\nonshppict{\pict ...\wmetafile8 ...}}` - the PNG and a WMF fallback
  of the same goal size. Floating: a `{\shp ...}` with the PNG in `{\sp{\sn pib}{\sv {\pict ...}}}`, the WMF in
  `{\shprslt ...}` and a box `\shpleft\shptop\shpright\shpbottom` (twips) that must follow a size change. The
  script handles both; it refuses to replace a `shprslt` picture (replace its shape picture).
- Displayed size = `\picwgoal` x `\picscalex` / 100 (twips); `\picw` / `\pich` are the goal in 0.01 mm. `\blipuid`
  is the MD5 of the PNG, `\bliptag` its first 32 bits, signed. Hex lines are 128 characters.
- The numbering counts every `{\pict` except the one in `\nonshppict`, so a floating picture's WMF result has a
  number of its own. WPF shows fewer pictures than are numbered.
- Old pictures: the default skin at about 100 %, icons 27 to 45 px, rows about 280 px wide, icon switches 30 px at
  360 twips, whole windows at 9000 twips.

## What it cannot do

- A WPF ComboBox pop-up (the environment drop-down) gives no window to shoot; hover and pressed looks need a real
  mouse (see `player-screenshots`).
- Choosing a combo entry that opens a modal window ("Manage...") through `SelectionItemPattern` times out, but the
  window opens and can be shot.
- A global parallel plays at once (and starts the playlist clock); a 1 s file is too short for a shot during
  playback: use a long file in the copy.
- The copy player's recent list (`%LOCALAPPDATA%\MC\NextPlayer.exe_Url_jktqk5m0rvx4bltoqxsnfbytihevuhhv\
  RecentPlaylists.xml`) is shared by every `-Copy` run, also another agent's: stage it with `recent-list.ps1` only
  for the shot and restore it right after (`-Restore`).
- The started player comes to the foreground: keys typed on the desktop meanwhile reach it. Keep runs short, read the
  message list after them, and do not leave a player running into the user's unlock.
