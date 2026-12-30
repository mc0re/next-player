---
name: offscreen-style-check
description: Check a NexT Player style, template or trigger without the player - what a property becomes for a given state of the data (a fake data context), or how a control, a part of a window or a whole window looks in every skin and state (rendered to PNG, also with its Loaded and layout events running, compared pixel by pixel before and after a change). Use when a XAML change of `NextPlayer/Skins` or a window must be judged for states a run cannot reach (paused, disabled, a skin not loaded, a narrow window), or when a before/after picture must prove that nothing else changed.
---

# Check a style or template off-screen

XAML errors of resources and triggers show only at run time, and many states are hard to reach in a run (paused,
disabled, three skins). The built assemblies and the skin dictionaries can be loaded into a Windows PowerShell 5.1
process instead. For mouse hit areas see `hit-area-check`; the loading rules below apply there too.

Scripts in this folder (all for `powershell.exe -NoProfile -STA -File ...`, after `player.ps1 build`):

- `trigger-check.ps1` - the example of a trigger check: `PlayPositionWaveformStyle` applied to a
  `PlayPositionControl` whose data context is a C# `INotifyPropertyChanged` fake (`IsPlaying`, `IsPaused`); prints
  `IsIndicatorMoveable` for idle, playing, paused, stopped, resumed. Copy it for another style.
- `prepare-src.ps1 -Src <dir>` - copies the skin sources (`NextPlayer\Skins\*.xaml`, `WpfTemplates\Skins\Colors.xaml`,
  `NextPlayer\Resources\Skins\*.tps`) into one folder. Make one per side of a comparison; the "before" side from a
  copy of the old tree, with a copy of the old build output as its `-Bin`.
- `render-toggles.ps1 -Bin <bin> -Src <dir> -Out <dir>` - renders the toggle-like controls (setting toggles, text and
  image buttons, check boxes, parallel buttons) in every skin of `<Src>\Tps` and four states (off, on, disabled
  off / on): one sheet per skin, one PNG per cell under `cells\`, `metrics.txt`. Copy and change its control list for
  other controls.
- `measure-toggles.ps1 -Bin <bin> -Src <dir> -Out <dir>` - renders the framed toggles (axis X / Y / Z, framed image
  toggles, and the elements in `<Src>\Mimic\*.xaml`: copies of single elements of windows that cannot be loaded, here
  the projection buttons and the skin editor's B / I; copy `Mimic\` from this folder into the source folder) and
  measures the ink of each button's content against its box (each button is rendered again without content, the ink
  is the difference, so gradients do not disturb it): `metrics.csv` with the margins and the off-centre `dH` / `dV`
  in px.
- `compare-cells.ps1 -A <out1> -B <out2> [-Flat]` - per cell PNG the number of differing pixels ("identical" when
  none); works on the `cells\` of either render script, with `-Flat` on the PNGs of any two render folders (the
  before/after check of every script below).

## With the player's own compiled dictionaries

The scripts above parse copies of the skin sources and replace `SkinColorBinding` by literal colours. When the
question is how the shipped dictionaries behave, in particular when a skin is loaded while a control already exists
(brushes change colour in place), load the real ones instead:

- `app-load.ps1` (dot-source it after setting `$Bin`): registers a `FakeConfig : IConfiguration` whose `Skin` is a
  real `SkinConfiguration` before any brush is resolved, creates a plain `System.Windows.Application` with
  `Application.ResourceAssembly` = `NextPlayer.exe`, and merges every `Source` of `Application.xaml` as
  `pack://application:,,,/...`. `Load-Skin <tps>` loads a skin as the player does; `Render`, `Save-Png` as usual.
  A script block `$PreLoad` set before dot-sourcing runs before the dictionaries are parsed; register further fakes
  there with `Register-Fake ([Common.IX]) $obj` (`IEffectDurationConfiguration` for `PointListEditor`,
  `IVoiceConfiguration` for `{res:VoiceConfigBinding}`: such markup extensions capture their source at parse time).
- `render-real-points.ps1 -Bin <copy> -Out <dir> [-Order before|after]` - the example: effect graph points in every
  skin. `-Order after` creates the controls in DarkSkin and loads the skin afterwards, the case a skin change in the
  settings dialog produces; render both orders and compare.

Pitfalls:

- Load from a copy of `bin\Debug` (`-Bin`): the process locks every DLL it loads until it ends. If a running player
  locks `bin\Debug\NextPlayer.exe`, the build still compiles: take the fresh exe from `NextPlayer\obj\Debug`.
- `$rd.Source = ...` on a `ResourceDictionary` adds a dictionary entry in PowerShell: call `$rd.set_Source(...)`.
- Do not create `NextPlayer.Application`: its unexpected-error handler shows the start-up box and exits.
- Radio buttons in one panel form one group: give each its own `GroupName`, or only the last stays checked.
- `IsVisible` is False without a presentation source: filter laid-out elements by `ActualWidth` instead.
- A skin load changes the colours of the brushes in place, the brush objects stay. A `MultiBinding` over an
  `Ellipse.Stroke` and a `Tag` holding a brush was not evaluated again after the load (the point outline stayed
  off); bound to their `Color` (`Path="Stroke.Color"`) it was. Check every converter over skin brushes with
  `-Order after`.
- Template parts: read them after a layout pass (`$ctl.Template.FindName('Part', $ctl)`); item containers exist only
  after a layout pass too (`ItemContainerGenerator.ContainerFromIndex`).

## Controls that need Loaded and layout events

`Render` above only measures and arranges: `Loaded` never comes, `IsLoaded` and `IsVisible` stay False, and a control
that works in its `Loaded` or `LayoutUpdated` handler (the channel tables' lanes and fit rule) renders unfinished.
Host it in a window that is never shown instead:

- `render-channel-tables.ps1 -Bin <copy> -Out <dir> [-Skins DarkSkin] [-Probe]` - the example: the Audio output and
  Text output channel tables with real data in a `HwndSource` (`WindowStyle` 0x80000000 = WS_POPUP, never shown,
  `SizeToContent = WidthAndHeight`), the dispatcher pumped at `ApplicationIdle` a few times, then
  `RenderTargetBitmap` of the root at 120 DPI. Renders the view modes at two widths, empty descriptions, a click on
  each switch, three more logical channels; prints switch states, tool tips and sizes per render (compare them with
  an earlier run's output, then the PNGs with `compare-cells.ps1 -Flat`). `-Probe` hosts the table in a
  `ScrollViewer` as the Settings window does and dumps the column widths. Copy it for another control.
- Real data instead of a fake: register the output interface types first
  (`InterfaceMapper.SetType(Of IAudioOutputInterface, WaveOutAudioInterface)` by reflection; the text interface is
  looked up by name), make links with `Links.CreateNewLink` and call `PrepareLinks`.
- What UI Automation's Toggle does (`TogglePattern.Toggle`, the smoke scripts): only the toggle's non-public
  `OnToggle` runs, no click and no `Command`. Invoke `OnToggle` by reflection (`Toggle-Switch` in the script) to see
  that path off-screen; a rule hung on the command is not run there.

Traps:

- The `HwndSourceParameters` width is in device pixels; a root wider than the window is clipped in the render.
  Render wide enough for the element plus its margins.
- `-File` hands `-Skins A,B` over as one string: the script splits it. `$logical` and `$Logical` are one variable;
  shared members only through the type (`[AudioPhysicalChannel]::AudioInterfaceTypeList`).
- One `HwndSource` per render, disposed afterwards (`RootVisual = $null`, `Dispose()`), as the script does.
- Off-screen `IsMouseOver` is False even when hosted: hover looks cannot be judged this way.

## Parts of a window, or a whole window, in every skin

A window with `x:Class` cannot be parsed whole, and a compiled one runs its own start-up. Cut the parts out instead:

- `render-window-parts.ps1 -Bin <copy> -Out <dir> [-Xaml <file>] [-Skins dark,light,rainbow,bw]` - the example on
  `PlayerWindow.xaml`: reads the window's XAML, removes event attributes (`Click`, `MouseDoubleClick`, ...), replaces
  `{res:ConfigBinding ...}` that has no source off-screen by a plain `{Binding ...}` on a C# fake (`FakeMainWindow`,
  `Add-Type`), takes the elements by `x:Name` with the window's own resources, wraps them in a `Grid` with the
  namespaces and renders each in a `BackgroundBrush` border with `CommandBinding`s that always say CanExecute (else
  every command button renders disabled). Pop-up content is taken out of `PART_Popup` (`$popup.Child = $null`) and
  hosted beside. Prints texts, tool tips and positions (the clock must not move); copy it for another window.
- A compiled window (`ChannelLinkEditorWindow`, a window with real helper objects): create it, move its `Content`
  into a `Border` whose `DataContext` is the window and render the border; never `Show` it.
- Before / after: render with a copy of the old build (`-Bin` of a copy kept before the change, or the build of a
  scratch worktree, skill `scratch-worktree`) and the new one into two folders, then `compare-cells.ps1 -Flat`.
  Every changed pixel outside the changed part is a finding.


## Rules that made the loading work

- Load `Common.dll`, `PlayerActions.dll`, `WpfResources.dll` (and `AudioChannelLibrary`, `AudioPlayerLibrary`,
  `WpfTemplates` for renders) from `NextPlayer\bin\Debug` with `[Reflection.Assembly]::LoadFrom`.
- `BasedOn="{StaticResource ...}"` resolves at parse time, only from `New System.Windows.Application`'s resources: put
  the base dictionary (`PositionedRangeBase.xaml`) into the application's merged dictionaries before parsing.
- Converters of the `NextPlayer` assembly (`local:`) cannot be loaded: remove the `xmlns:local` and replace the
  converter by one of `WpfResources` (`trigger-check.ps1` uses `StringFormatConverter`).
- `{DynamicResource}` brushes that are not loaded are null (a fill set from them shows nothing); `{res:SkinColorBinding}`
  and `{res:SkinBinding}` do not work outside the player: `render-toggles.ps1` replaces them by literal colours
  computed from the `.tps` with `ColorChangerConverter`, and injects the opacity doubles of `Colors.xaml` into each
  dictionary (style setters resolve `StaticResource` at parse time).
- A `Cursor="/Resources/....cur"` and `pack://application:` images fail off-screen: replace them in the text before
  parsing (or set `Application.ResourceAssembly` to the NextPlayer assembly, as `WindowFrameTest` does in a test).
- After setting the data context, let the bindings run: `Dispatcher.Invoke([Action]{}, 'DataBind')` before reading
  a property; for a render `Measure`, `Arrange`, `UpdateLayout`, then `RenderTargetBitmap` at 120 DPI (the machine's
  125 %). `DynamicResource` brushes inside a `DrawingImage` resolve only after layout: a converter reading them needs
  a second pass.
- Windows PowerShell rounds layout at the system DPI with `UseLayoutRounding`; for 100 % measurements turn rounding
  off or measure in DIP.

## What it cannot show

- The control inside its real window (sizes given by the window, the skin loaded at run time, focus, the
  `NextPlayer` converters that were replaced): confirm a change of layout in a run (`player-screenshots`).
- Mouse hover and pressed looks unless the state is forced by setting the property the trigger reads.
- Text rendering may differ by a pixel from the player (other process DPI awareness); compare renders with
  renders, never a render with a screenshot.
