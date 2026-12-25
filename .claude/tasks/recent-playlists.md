Status: 2026-12-25 OPEN, not started. Next: Anna designs where the list opens and how it looks; then Claus (the
list in the user settings) and Wendy (the control).

# Recent playlists

## Goal

The operator opens one of the playlists used lately without going through the file dialog: a "recent playlists"
choice beside "Open a playlist" in the tool bar above the playlist.

## Known

- The player has no menu bar; the tool bar above the playlist holds image buttons (new, open, save, print, export,
  settings, help). The add bar's group buttons open flyouts (`AddFlyoutButton`, `AddFlyoutRow`): the same kind of
  flyout can carry the list.
- The player remembers one "last playlist" in the user settings and opens it at start-up; a list of recent files is
  a new user setting (user settings, not the playlist file, so no `.tpl` change).
- Opening another playlist goes through the save question of the current one, as "Open a playlist" does.

## Open questions

- How many entries (proposal: 10), and is the current playlist listed (proposal: yes, first, marked)?
- What is shown per entry: the playlist's name, with the folder as a second line or in the tool tip?
- A file that no longer exists: shown disabled, or removed from the list when it is found missing?
- A way to remove one entry or clear the list?
- A voice command or key to open the list?
