Status: 2026-12-25 BUILT, not committed. Own frame on all application windows (WindowChrome), no white window at
start-up; build 0 warnings, 739 tests pass (9 new), frame checked by UI Automation on both monitors, smoke S1-S8
pass. Next: commit; the manual's pictures pic006, pic109 and pic111 show the old frame.

# Window frame in the skin colour, no white flash at start-up

## Goal

1. The player must not show a white window while it starts: from the first frame the window has the skin's
   background colour. Dialogs neither.
2. The application windows get their own frame (title bar and borders) in the background colour of the skin instead
   of the system frame.

## End state

- `NextPlayer/Skins/Window.xaml`: `SkinWindowStyle` (sets `res:WindowFrame.IsEnabled`, the template, background
  and foreground), `SkinWindowTemplate`, the caption button styles and geometries. Every application window sets
  `Style="{DynamicResource SkinWindowStyle}"`: `PlayerWindow`, `SettingsWindow`, `AboutWindow`, `ExportListWindow`,
  `PrintListWindow`, `ContentModifiedWindow`, `AudioChannelEditorWindow`, `AudioPositionEditorWindow`,
  `ChannelLinkEditorWindow`, `ManageEnvironmentsWindow`, `TextChannelEditorWindow`. The audience's `TextWindow` keeps
  its own look (no frame).
- Look: title bar and borders in `BackgroundBrush` (follows a skin change at run time), a 1 DIP outline in
  `FrameBrush` (the frame has no DWM shadow), caption text and glyphs in `MainTextBrush`, dimmed
  (`DisabledElementOpacity`) while the window is inactive. Caption buttons 46 x 29 DIP; hover and pressed fill is
  the text colour at 15 % / 30 % for all of them, close included (`AttentionColor` is white in "Black and white",
  so a red close hover does not fit every skin). The icon (the window's, else the application logo) opens the
  system menu. Tool tips and automation names: "Window menu", "Minimize window", "Maximize window", "Restore
  window", "Close window" (unique in the player; "Close" alone is a button of the channel link editor). Caption
  buttons are not focusable: the playlist keeps the focus.
- `WpfResources/WPF Utility/WindowFrame.vb` (attached behaviour):
  - creates the window's `WindowChrome` (no glass, no DWM caption buttons) and keeps it in step with the state:
    resize border 5 DIP inside the window edge while it can be resized and is not maximized, caption area = the
    30 DIP caption bar; the template keeps the content 5 DIP off the edges and lays resize grips (top, left, right,
    top corners) over the caption, so the buttons do not take the resize border.
  - binds the `SystemCommands` (minimize, maximize, restore, close, system menu) on the window.
  - maximized: Windows places the window beyond the work area by its invisible frame; the behaviour measures that
    overhang (window rectangle against `GetMonitorInfo` of the nearest monitor, converted to DIP) and the template
    pads its content by it (`WindowFrame.MaximizedPadding`); WindowChrome clips the maximized window to the work
    area. Exact on any monitor and scaling, also after a move between monitors (re-measured on state, location and
    size changes). No `WM_GETMINMAXINFO`: its sizes are relative to the primary monitor and adjusted by Windows on a
    larger secondary one.
  - start-up: cloaks the window (`DWMWA_CLOAK`) at `SourceInitialized` and uncloaks it at `ContentRendered` (after
    `DwmFlush`), at the latest after 2 s (a window shown minimized renders nothing).
- `PlayerWindow`: `Loaded` only queues the loading of the last playlist at Background priority, so it runs after
  the first frame and the uncloak (and also when the window starts minimized and renders nothing).

## Cause of the white window

WPF raises `Loaded` before it renders the first frame. `PlayerWindow`'s `Loaded` handler loaded the last playlist
(and started the voice control) synchronously; meanwhile the window was on screen with nothing rendered, which DWM
shows white (plus the white system title bar). Measured on the build before the change: the window is visible about
5 to 7 s after the process start and stays white until the playlist is loaded, 5 to 20 s more on this machine.
Before that, the first layout of the window takes about 1 s in which the window is also empty. The skin itself was
already loaded before `InitializeComponent` (`AppConfiguration` constructor), so the brushes had their colours from
the first frame on.

Cure: the playlist loads after the first frame, and the window stays cloaked until that frame is rendered. The window
appears about 1 s later than the empty white one did, but as early as anything was drawn before, and the playlist
fills in afterwards. A dialog is cloaked the same way until its first frame.

## Decisions

- `System.Windows.Shell.WindowChrome` with one shared style, not the toolkit: the free `Extended.Wpf.Toolkit` 5.1.2
  has no styleable window (`StyleableWindow` is in the Plus edition; the free one has only `ChildWindow` /
  `WindowControl`, a pseudo-window inside another window's canvas: no own HWND, no snap, no taskbar entry).
- All application windows, not the audience's text windows. No new skin colour.
- The window style does not set `Icon`: windows without one keep the application's icon in the taskbar, the caption
  shows the logo (`ApplicationIconImage`).

## Known limits

- The Windows 11 snap layout flyout on hovering the maximize button is not offered (it needs the system's own
  maximize button); Win+Z, Aero snap by dragging and Win+arrow keys are the system's and work with WindowChrome.
- A double click on the icon opens the system menu instead of closing the window.
- A `ResizeMode` changed after the window is shown does not update the chrome (no window does that).
- No DWM shadow and no rounded corners on Windows 11 (WindowChrome without glass sets a window region); the outline
  separates the window from what lies behind it.

## Verification

- Unit tests: `PlayerTests/Common tests/WindowFrameTest.vb` (template parts and triggers per state and resize
  mode, the chrome values, the command bindings, a style applied twice).
- Start-up capture: `C:\Temp\next-player\window-frame\round1\flash-capture.ps1` starts a build, grabs the window every
  30 to 50 ms from the moment it is visible (screen or `PrintWindow`), records the DWM cloak state and reports frames
  more than 25 % white below the title bar.
- Frame checks by UI Automation (no real mouse or keyboard): `C:\Temp\next-player\window-frame\round1\frame-check.ps1`.
