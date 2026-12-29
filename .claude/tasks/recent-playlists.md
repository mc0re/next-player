Status: 2026-12-29 IN PROGRESS. Designed (Anna, `C:\Temp\next-player\recent-playlists\round1\design.md`) and decided
by the user. Next: Claus builds the list, its storage, the playlist fixes, the voice commands and the jump list;
then Wendy the flyout and the setting; then a smoke scenario for "New" and the list.

# Recent playlists

## Goal

The operator loads one of the playlists used lately without going through the file dialog.

## Decisions

- **Where:** "Load a playlist" itself opens a flyout, like the add button (touch friendly); the button is a square
  one like its neighbours, without an arrow. First row "Browse..." (the file dialog, `Ctrl+O`), then the recent
  playlists.
- **Row:** two lines: the name, and the folder dimmed (long folders shortened in the middle, the whole path in the
  tool tip). A "Remove from recent playlists" button and a pin switch on every row; the file is never touched.
- **Open playlist:** listed first with a check mark, not pressable.
- **Missing file:** marked ("Not found:"), not pressable, kept until the operator removes it. Files are checked when
  the list opens, off the UI thread, with a time limit.
- **Pinned** entries stay at the top, in the order of pinning (a new pin goes below the earlier ones; loading a pinned
  playlist again does not move it; unpinning forgets the pin time), and do not count against the limit; the limit is
  a setting ("Recent playlists kept", default 10). The open playlist is listed first even when pinned and returns to
  its pinned place when another one is opened. The pin switch is a flat switch: off framed, on filled.
- **Width:** as wide as the left pane.
- **Playback:** while something plays or is paused the list, "Load a playlist" and "Create a new playlist" are
  disabled, the reason in the tool tip; an open list closes.
- **Keys:** `Ctrl+Shift+O` opens the list; arrows choose, Enter loads, Delete removes, Esc closes; Space never loads.
- **Voice:** "Recent playlists" opens the list; while it is open a number loads that entry.
- **Press on a row:** the file is looked for, then the save question, then the load.
- **Storage:** user data, not the playlist (`.tpl` unchanged). More than one player may run: the list is kept so
  that two players do not lose each other's entries (a file of its own, read, merged and written under a lock; the
  user asked whether SQLite would do: open, see below). `LastPlaylistFile` stays as the start-up playlist and the
  save target; the list is seeded from it once.
- **Windows jump list:** loaded and saved playlists are added to the task bar's recent list. A click there starts
  another player.
- **Playlist fixes in this task:** a load that fails keeps the open playlist; "New" asks about unsaved changes;
  "Save As" sets the save target only after a successful save. (An empty playlist counting as loaded is done.)

## Open questions

- SQLite or a locked file of its own for the list (the top-level agent recommends the locked file: no native
  library in the installer, the same protection).
- A smoke scenario: load a playlist, then "New"; the list after two loads and a restart.
