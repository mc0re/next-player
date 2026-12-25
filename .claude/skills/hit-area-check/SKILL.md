---
name: hit-area-check
description: Measure where a NexT Player WPF control takes mouse hits (the grab area of a splitter, a marker, a lane) without the player and without the real mouse. Use when a change makes a click or drag target bigger or smaller, or when two targets may overlap, and UI Automation cannot tell (it reports bounding rectangles, not hit areas).
---

# Check a control's hit area off-screen

UI Automation hit tests go by the bounding rectangles of the elements, so a 1 DIP splitter with a wider transparent
grab area still reports 1 DIP. The real answer comes from WPF's own hit test on the built control.

1. Build first (`.claude/scripts/player.ps1 build`): the check loads the built `WpfResources.dll`.
2. Write a script in the session scratchpad and run it with **Windows PowerShell 5.1** (`powershell.exe -STA`), not
   PowerShell 7: the assemblies are .NET Framework 4.8.
3. In the script:
   - `Add-Type -AssemblyName PresentationFramework, PresentationCore, WindowsBase`, then
     `[Reflection.Assembly]::LoadFrom(<NextPlayer\bin\Debug\WpfResources.dll>)`.
   - Parse the skin XAML the control needs with `[Windows.Markup.XamlReader]::Parse` (the real dictionary, for
     example `NextPlayer/Skins/GridSplitter.xaml`, and the relevant part of the control's template). Replace
     `{DynamicResource ...}` brushes that are not loaded by plain colours: they do not matter for hits.
   - Create the control, set the properties of the case (duration, start and stop position, width), then
     `Measure`, `Arrange` and `UpdateLayout` at a fixed size (300 x 40 DIP is enough).
   - Walk along a horizontal line in steps of 0.5 DIP and hit test each point with
     `[Windows.Media.VisualTreeHelper]::HitTest($control, $filter, $result, (New-Object Windows.Media.PointHitTestParameters $pt))`,
     where the `HitTestFilterCallback` returns `ContinueSkipSelfAndChildren` for elements with
     `IsHitTestVisible = False` (the simple `HitTest(visual, point)` ignores that flag; `InputHitTest` answers nothing
     off-screen). Climb from the hit to the first named ancestor and print the ranges per element.
   - Stub every brush the template uses: an unresolved `DynamicResource` is null, and a trigger setting a fill from
     it makes the element transparent to hits. Replace a `Cursor="/Resources/....cur"` before parsing.
   - A press can be simulated by raising `UIElement.MouseDownEvent` on a template element (`GetPosition` then
     returns 0,0). Examples in this folder, both for the panning point editor: `hit-check.ps1` (hit ranges along
     vertical lines) and `select-check.ps1` (selection by a press and removal; it reuses the set-up of `hit-check.ps1`).
4. Run the cases that matter: the normal one, both ends (0 and full width: the area must not leave the control),
   and two targets close together (the nearer one must win).
   The loading rules (base styles, `local:` converters, cursors, skin bindings) are in `offscreen-style-check`,
   which also checks trigger values and renders looks.
5. Report the ranges in DIP per case. Say that the mouse cursor and a real drag were not seen: this check proves
   where a hit lands, not how the drag feels.
