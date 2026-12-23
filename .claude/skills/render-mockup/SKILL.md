---
name: render-mockup
description: Draw a mock-up of a NexT Player window or control as HTML and render it to a PNG without starting the player. Use when a design needs a picture of a screen that does not exist yet, or when starting the player is not wanted (it opens the user's playlist and may play sound).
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
