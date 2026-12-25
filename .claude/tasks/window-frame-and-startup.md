Status: 2026-12-25 OPEN, not started. Next: Wendy builds it after the manual update of `feature/review-fixes`.

# Window frame in the skin colour, no white flash at start-up

## Goal

1. The player must not show a white window while it starts: from the first frame the window has the skin's
   background colour.
2. The windows get a custom frame (title bar and borders) in the background colour of the skin instead of the
   system frame. The user's hint: the WPF toolkit has one.

## Known

- The application is `NextPlayer` (`WinExe`, x86); the main window is `NextPlayer/Windows/PlayerWindow.xaml`, the
  dialogs are in `NextPlayer/Windows/`. A window takes `Background="{DynamicResource BackgroundBrush}"`; the skin
  (`.tps`) is loaded during start-up, so the first frame is painted before the brush has its skin value.
- `Extended.Wpf.Toolkit` 5.1.2 is referenced. Whether its free edition holds a styleable window must be checked;
  the framework's own `System.Windows.Shell.WindowChrome` does the same without a new dependency.
- The UI scripts (`.claude/scripts/player.ps1`, `.claude/tests/ui/`) find the window by its title and the buttons by
  their tool tips; screenshots are taken of the window rectangle.

## Decisions

- The frame colour follows the skin (`BackgroundBrush`), also after a skin change at run time.
- Everything the system frame gives stays: move by the title bar, resize by the borders, double click to
  maximize, snap, the system menu, minimize / maximize / close, the taskbar icon and title.

## Open questions

- All windows (settings, About, print preview, export, text windows) or the main window first?
- A maximized window must not run under the task bar or off the screen edge (the usual `WindowChrome` flaw).
- The colour of the caption text and buttons: `MainTextBrush`, or a colour of its own in the skins?
