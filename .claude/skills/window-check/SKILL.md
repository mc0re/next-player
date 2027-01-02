---
name: window-check
description: Check the windows of the running NexT Player through Win32 and UI Automation - owner, taskbar button, modality, moving beside the main window and to the second screen, closing with owned windows open - and the main window at its minimum width (controls cut off by the frame). Use after a change of a window's opening code, `Owner`, `ShowInTaskbar`, `WindowFrame`, `MinWidth`, or of a pane or editor whose width may no longer fit.
---

# Window checks

Scripts in this folder (Windows PowerShell 5.1: `powershell.exe -NoProfile -STA -File ...`; build first, no other
player running). They start their own `-Copy` player on a copy of the example and use UI Automation and read-only
Win32 calls only: no transport button, no real mouse or keyboard. They work on a locked desktop.

- `window-lib.ps1` - the helpers (dot-source with `-Out <folder> -Owner <name>`; loads
  `..\player-screenshots\shot-lib.ps1`): `Get-ProcessWindows`, `Get-HwndInfo` (owner, `WS_EX_APPWINDOW`, tool window,
  taskbar button, enabled, rectangle), `Find-WindowHwnd`, `Wait-NewHwnd`, `Move-UiWindow`, `Close-Hwnd`,
  `Get-WindowDpiScale`, `Get-ElementRects` (on-screen elements with tool tip or name, DIP relative to the client area),
  `Get-OverflowingElements`.
- `owner-check.ps1 -Part settings|manage|rest -Out <folder>` - run the three parts one after the other, each in a
  new `powershell.exe` (a UI Automation call that opens a modal dialog stays stuck until it times out, and so do the
  later calls of that process). `settings` starts the player, opens Settings and the position, channel, link and
  text channel editors from it and checks each (owner, taskbar, main window enabled and answering, moved beside the
  main window and to the second screen), then opens "Manage environments" in a job. `manage` checks that modal
  dialog (owner, taskbar, Settings disabled; not moved: a second move of it hangs) and closes it. `rest` closes
  Settings (its editors must go with it), opens About, print and export (modal) and closes each, then closes the
  main window with Settings and two editors open (`player.ps1 stop`). Results: `<Out>\run.txt`, `windows.csv`,
  `shots\`.
- `min-width-check.ps1 -Out <folder> [-Rows "*Flute music*;Effect*"] [-Skins "Black and white;default"]` (lists
  separated by `;`: `powershell.exe -File` passes no arrays; row patterns match the rows' UI Automation names, a file
  row is its name and file name run together) - resizes the main window below its
  `MinWidth` (WPF keeps the minimum), selects each row (its editor fills the right pane) and lists the right-most
  elements in DIP, the elements whose right edge passes the client area, and a shot per row.

Expected: every secondary window owned (main window for Settings, About, print, export; Settings
for the editors and "Manage environments"), none with a taskbar button, About / print / export / Manage modal; the
main window at its minimum is 700 DIP (875 px at 125 %), its right-most elements end at 695 DIP, none passes the edge
for a file, a volume effect and a panning effect.

## Reading the results

- Rectangles are physical pixels (the scripts set the process per-monitor DPI aware); `Get-WindowDpiScale` converts
  (1.25 here; the second screen is at 100 %).
- UI Automation reports the rows below a scroll viewport with their full rectangles (beyond the client area), so
  `Get-OverflowingElements` checks only the right edge unless `-Vertical` is given. That an element cut off by the
  right frame is reported the same way is expected but was not seen (no such case today): look at the shots too.
- An owned window is listed by UI Automation under its owner, not at the top level; Win32 `EnumWindows` lists it at
  the top level (that is what the taskbar sees).

## What it cannot show

- Whether a control is readable or looks right when it fits: look at the shots (`player-screenshots`).
- Widths at 100 % scaling: the player is system-DPI aware, the 100 % monitor only scales the bitmap; measure layout
  for 100 % off-screen (`offscreen-style-check`).
- Keyboard focus moves between the windows and the real taskbar (only the window styles that decide it are read).
- The "Manage environments" dialog is not moved to the second screen (it hangs, see above).

## A modal dialog of the settings window ("Manage environments")

`manage-run.ps1 -Part open|move|check|verify|skins -Out <folder>` (helpers in `manage-lib.ps1`) drives the dialog
in a silent copy player on a copy of HEAD's example: rows, selection, the move buttons, the settings drop-down
afterwards, a shot per step. Run the parts in that order, each as its own `pwsh` process: the client whose call
opened a modal dialog stays stuck until it closes. On a locked desktop a shot needs a 1 px resize of the dialog
first (`Save-ManageShot`). The pattern fits any modal dialog opened from the settings window.
