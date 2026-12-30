---
name: render-mockup
description: Draw a mock-up of a NexT Player window or control as HTML and render it to a PNG without starting the player, and judge small images (button icons) at their real size, enlarged pixel by pixel. Use when a design needs a picture of a screen that does not exist yet, when starting the player is not wanted (it opens the user's playlist and may play sound), or when icon candidates must be compared as the screen shows them.
---

# Render a UI mock-up without the player

A mock-up is drawn from the XAML and the skins, not captured from the application.

1. Write one self-contained HTML file with inline SVG into `C:\Temp\next-player\<task>\round<N>\` (never into the
   repository). No network resources; a small inline script may generate waveforms. Take sizes, margins and
   brush names from `NextPlayer/Skins/*.xaml` and the colours from the skins (`NextPlayer/Resources/Skins/*.tps`,
   `WpfTemplates/Skins/Colors.xaml`).
2. Render it with headless Chrome, from Git Bash, in one line:

   ```bash
   "/c/Program Files/Google/Chrome/Application/chrome.exe" --headless=new --disable-gpu --hide-scrollbars \
     --window-size=1000,1500 --screenshot="C:\Temp\next-player\<task>\round<N>\mockup.png" \
     "file:///C:/Temp/next-player/<task>/round<N>/mockup.html"
   ```

   The "Missing value path" lines Chrome prints are harmless.
3. Read the PNG to check it. The window height cuts the page: raise `--window-size` until the last caption is
   inside.
4. Say in the mock-up that it is drawn from the XAML and is not a screenshot. Show every skin for anything that
   depends on colour ("Black and white" has no colours to tell things apart).

## Judging a small image at real size

A button image (16 DIP) judged from an enlarged drawing looks better than it is: the enlargement adds detail the
screen never shows. Judge it from the pixels the screen gets:

1. Draw the candidates at their real size in the sheet (a strip per candidate and skin, at 100 % and at the machine's
   125 %), and render the sheet with Chrome at scale 1 (no `--force-device-scale-factor`).
2. Enlarge the real-size strips pixel by pixel: `zoom.ps1` in this folder (nearest neighbour, no smoothing):

   ```powershell
   & C:\Dev\next-player\.claude\skills\render-mockup\zoom.ps1 -In <sheet.png> -Out <zoom.png> -PerRow 3 `
     -Strips 'L1 Lane=194,143,150,42','=560,143,150,42','=926,143,150,42'
   ```

   Each strip is `label=x,y,w,h` in pixels of the sheet; `-PerRow` strips form a row (one per skin), the first
   strip's label names the row; `-Factor` (default 4). Call it in process (`&`, from a scratch script that builds
   the strip list): through `pwsh -File` labels with spaces are split and the call fails. Find the rectangles from
   the sheet's layout code, then check on the zoom that no strip is cut. Checked: the channel link matrix icon sheet
   (27 strips) gave a zoom identical pixel for pixel to the one of the original script.
3. Show the user the zoom beside the real-size sheet; decide on the zoom, never on a vector enlargement.
