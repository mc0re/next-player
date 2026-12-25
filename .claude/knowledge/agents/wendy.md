# Wendy - notes about the views of NexT Player

## Waveforms, sliders, overlays

- `PositionedRangeBase` (`WpfResources/Controls`) is the base of `PlayPositionControl`, `VolumeControl`,
  `BalanceControl`, `PlayFromMarkLane`. Template parts: `PART_Track` (mouse position is measured against its
  `ActualWidth`) and `PART_Indicator` (its `Width` is set to the value's share of the track; the base updates it on
  value, size, minimum and maximum changes). The shared template is `PathSliderControlTemplate`
  (`Skins/PositionedRangeBase.xaml`); a control with a different look gets its own template, the parts are found
  by name.
- Hooks for subclasses: `ProgressValueChanged` (click and drag), `AcceptsPress` (ignore a press), `RightButtonPressed`
  (default: `Value = DefaultValue`), `CapturesMouseOnDrag` (capture with `CaptureMode.SubTree`, released on mouse up
  and on `LostMouseCapture`). Only the lane captures.
- A control that writes back to its own bound property uses `SetCurrentValue`, never `SetValue`: `SetValue` would
  replace the binding. A `TwoWay` binding to a property the model does not have yet fails silently (binding
  error in the output only) and the control keeps the value locally.
- `StartStopOverlayControl` lies over the waveform as `TrackOverlay` (a `DataTemplate` creating it). Positions
  become pixel `GridLength`s of a grid (`StartGridLength`, `StopGridLength`); the mark is a left-aligned grid
  `Width="{Binding PlayFromOffset}"`, the same structure as the lane's `PART_Indicator`. Draw order in its template: mark,
  then dimmers and splitters, so a mark in the skipped part is dimmed with it. Two item templates:
  `StartStopOverlayItemTemplate` (rows, "Now", "Next": mark with pennant) and `StartStopOverlayEditorItemTemplate`
  (editor: line only; the pennant is in the lane).
- "Play from here" mark: line and pennant styles `PlayFromMarkLineStyle` / `PlayFromMarkPennantStyle`
  (`Skins/PlayPositionControl.xaml`), one filled look for every mark, colour `PlayFromMarkBrush` (skin colour
  `PlayFromMarkColor`; the "Remove all marks" button takes `PlayFromMarkButtonBackgroundBrush`). In both templates (lane, overlay) they sit
  in a grid `PlayFromMark` with the shared `PlayFromMarkStyle` (28 wide, right-aligned at the mark, margin -14);
  near the right end (`IsPlayFromNearEnd`, less than `PennantRoom` = 14 px left) a `ScaleX=-1` render transform
  turns the pennant to point left. The lane's staff and the waveform's line join only if both pieces are laid out
  identically: same grid width and margin, both `UseLayoutRounding` (the waveform style sets it, so does the lane
  style), the same container kind (an element `Width`, not a grid column: a column's rounding is redistributed).
  At 125 % half-DIP values are half pixels that banker's rounding sends either way (26/-13 vs 20/-10 put the lane
  1 px right). Width 28 = 7 x the 4 DIP line keeps the line centred, so the flip does not move it. The lane's
  `PART_Indicator` reaches 1 DIP below the lane (`Margin="0,0,0,-1"`): the editor's ancestors are not rounded, so a
  half-covered pixel row could sit between lane and waveform. Not on the line itself: near the left end (mark < 14
  DIP) the mark grid is larger than its slot and layout-clipped to it, which cut a margin on the line.
- Measuring the join in the player: `C:\Temp\next-player\play-from-here-mark\round9\measure-mark.ps1` (`-Quick`: a
  few positions, about 10 minutes; probing the played part by failing `SetValue` calls is slow) sets the lane by
  UI Automation, shoots, and lists per pixel row the mark's columns (`k` dark edge, `Y` mark colour) in the lane
  and on the waveform, plus the seam colours; `analyse.ps1` beside it condenses the file. The round10 copy
  (`round10\scripts\`) classifies the DarkSkin pink; `Get-Class` must follow the mark colour. Image x = screen x -
  window x. At the start and stop positions the waveform's 1 DIP start/stop line is drawn over the mark (by
  design): do not read it as an offset. On a locked desktop (`LockApp` running) the shots go stale or blank after
  the window is widened to 1400 px (a 1 px height nudge makes it worse): trust only the 875 px cases then, or
  measure on an unlocked desktop.
- Screens of all skins in one run: `C:\Temp\next-player\play-from-here-mark\round10\scripts\run-skins.ps1` (loads
  a skin through "Load skin from file" with the common dialog filled by `WM_SETTEXT`, sets marks, shoots rows,
  editor, transport bar, skin editor, a mark made unused by moving "Start at"). The copy keeps the last skin in
  its own settings: end a run on the default skin. "Set default skin" is disabled while the default is loaded.
- An edit of a saved field in a run (start, delay) is saved into the opened `.tpl` at once (automatic save, no log
  line), with new file time stamps and LF line ends: the repository's example changes. Run such steps on a copy of
  the playlist outside the repository, or restore the file after the run (`git checkout -- <file>` if it was
  clean before).
- Skin editor rows (`FontEditorControl`) have no automation peer: neither the row nor its tool tip is in the UI
  Automation tree; judge them from a screenshot. Editor time fields: the start and stop fields have no tool tip,
  the delay field ("Cross fade duration") has the same `mm:ss.fff` text, so pick a field by an empty `HelpText`.
- To leave a template part out of the "Now" or "Next" panel: the panels are `ContentControl`s with the row
  templates and no `PlaylistItem` ancestor (`DataTrigger` on the ancestor being `{x:Null}` hits both panels); the
  "Next" one is named `NextActionPresenter`, so a `DataTrigger` on `Name` of the nearest `ContentControl` ancestor
  hits it alone (in a row that ancestor is the `PlaylistItem`, with no name).
- A new skin colour: give the `SkinConfiguration` field an initializer (old `.tps` files keep it, the others stay
  transparent), and test with `XamlReader.Parse` rather than `SkinConfiguration.Load`, whose failure path shows a
  message box (would hang a test run). The tests find the shipped `.tps` by walking up to `NextPlayer.sln`
  (`PlayerTests/Common tests/SkinConfigurationTest.vb`); DarkSkin is a resource, not copied to the output.
- Start and stop lines of the waveform: `GridSplitter`s 1 DIP wide in `Auto` columns of the overlay grid
  (`WaveSplitterStyle` / `WaveSplitterTemplate`, `Skins/GridSplitter.xaml`). The grab area is a transparent border
  inside the splitter template with `Margin="{TemplateBinding Padding}"`; the overlay sets a negative `Padding`
  (`StartLineGrabMargin` / `StopLineGrabMargin`, 3 DIP, limited by the waveform's edges and to half the gap between
  the lines). The splitters carry `Panel.ZIndex="1"`, else the right dimmer (later child) covers the stop line's
  outer side.
- Hit areas can be checked without the player and without the mouse: Windows PowerShell 5.1 (STA), load
  `WpfResources.dll`, `XamlReader.Parse` the skin file and a reduced template, `Measure` / `Arrange` / `UpdateLayout`
  the control, then `VisualTreeHelper.HitTest` along a line. UI Automation `FromPoint` cannot: it answers by the
  peers' bounding rectangles (a splitter reports its 1 DIP), and rows expose no children. The simple
  `HitTest(visual, point)` ignores `IsHitTestVisible`: use the overload with a `HitTestFilterCallback` that skips
  such elements (`ContinueSkipSelfAndChildren`); `InputHitTest` answers nothing off-screen (no presentation source).
  Unresolved `DynamicResource` brushes are null (a trigger setting a fill from them shows nothing): stub every
  brush the template uses; a `Cursor="/Resources/....cur"` fails off-screen, replace it before parsing. A press can
  be simulated by raising `UIElement.MouseDownEvent` on a template element (`GetPosition` returns 0,0 then).
  Example with point editor, selection and removal: `C:\Temp\next-player\panning-effect\round3\scripts\hit-check.ps1`,
  `select-check.ps1`. In PowerShell `$p` and `$P` are the same variable.
- Layout clip: an element arranged larger than its slot (slot = cell plus the negative margins) is clipped to it,
  and a render transform applies after the clip. A mark element placed right of the mark in a narrow end column
  lost its pennant that way; place overflow on the wide side of the mark.
- Template precedence: values set on elements inside a template lose to that template's triggers, so a template
  may set `Margin` / `HorizontalAlignment` of a styled part and still switch it by a trigger.
- The lane (`PlayFromMarkLane`, `Skins/PlayFromMarkLane.xaml`): disabled while `Maximum` (duration) is 0 via
  `IsEnabledCore` and while the file cannot take a mark (`IsEnabled` bound to `CanSetPlayFromPosition`); the flag
  is collapsed while disabled; automation name and help text come from style setters; hover fill on a separate element at `ScrollThumbOpacity` so the pennant keeps its colour;
  UI Automation exposes the mark as a RangeValue in ms (`PlayFromMarkLaneAutomationPeer`, automation id
  `PlayFromMarkLane`); `SetValue` outside the played part throws.

## Bindings and converters

- Precedence trap: a value set as an attribute beats template and style triggers. To switch a property by a
  trigger, set its default in a style (see `PlayFromMarkInfoStyle` and friends in `Skins/PlaylistControl.xaml`).
- Do not hang a `MultiBinding` on a property that may be missing: a child's `FallbackValue` is converted to the
  target property's type (a `Visibility`), and `BooleanToVisibilityConverter` takes any non-Boolean as True; a
  `{x:Null}` fallback crashes the player (`ConvertFallbackValue` calls `GetType()`). Use a single binding with
  `FallbackValue=Collapsed` and a style `DataTrigger` for the second condition.
- A crash in a binding or template ends the player without a dialog; the stack is in `C:\Temp\NextPlayer.log`
  (`UnhandledAppDomainException`). After every XAML change, start the player and read the log.
- Selecting a row, collapsing an expander and setting the lane are possible through UI Automation without
  sound (`SelectionItemPattern.Select`, `ExpandCollapsePattern.Collapse`, `RangeValuePattern.SetValue` on
  automation id `PlayFromMarkLane`); `player.ps1` has no action for them yet, a scratch script does it. The window
  of the process is found with `FindAll` on the root's children filtered by name, not `FindFirst`.
- `TimeSpanFormatConverter` returns an empty text for `Nothing` (a `TimeSpan?`); its `ConvertBack` returns
  `Binding.DoNothing` for text it cannot parse. Formats in a markup extension need `\\:`
  (`ConverterParameter='{}{0:mm\\:ss}'`).
- `MillisecondsToTimeSpanConverter` with a `ConverterParameter` format returns the formatted text: simplest way to
  build a tool tip such as `Play from {0:mm\\:ss}` in a single binding.
- Converters shared by name across skin files (`EnumToFalseTrueConverter`, `BooleanNotConverter`) are declared
  per file; declare them locally rather than rely on another dictionary.

## Effect graphs

- `PointListEditor` (`WpfResources/Controls`, template in `Skins/PointListEditor.xaml`): the graph is `PART_Graph`
  with `Style="{TemplateBinding GraphStyle}"`; mouse positions are measured against it (not the editor, whose
  2 DIP margin shifted them). Value range: `MinimumY` (0 volume, -1 panning) on the editor, `MinInputY` inherited by
  the point containers, `PointsToPathConverter.MinimumY` for the area; the geometry is normalised to 0..1, so the
  clip and the "Ymax is 1" rectangle are the same for both. `AutomationPointCollection.MinimumY` clamps added values.
- Selection: `SelectedPoint` (read-only DP) set on a left press, cleared when the list is replaced or the point
  removed; containers get `RelativePositionContainer.IsSelected`; the ring fills by a `DataTrigger` on it.
- Point tool tips are filled in code (`ToolTipOpening`, never handled: a handled event cancels the tool tip), since
  the format is an editor property (`PointToolTipFormat`). `{0}` is the time already formatted as the time fields
  show it (`TimeSpanFormatConverter.TimeSpanToString`, hours from one hour on), `{1}` the value: "Time {0}, volume
  {1:p0}" (set in `PointListEditorStyle`), "Time {0}, panning {1:p0}", "Time {0}, X {1:f2}".
- Operation buttons (`Skins/EffectTypeControl.xaml`): four in both editors with the same images (`EffectAssignImage`,
  `EffectApplyImage`, `EffectChainApplyImage`, `EffectBypassImage`) and `AutomationProperties.Name` Set / Apply to
  original / Apply on top / Bypass; scripts pick them with `Find-Ui -Name 'Apply on top' -Type 'RadioButton'` (only
  one editor is on screen). The reports print the same names (`Reports/Reports/ReportPlayerAction.GetOperationName`,
  mode "2D" / "3D"); `PlayerTests` references `Reports`, and `New ReportPlayerAction(action)` runs in a test.
- The warning mark of the panning editor: `PopupNoteButton` (`WpfResources/Controls`, `Skins/PopupNoteButton.xaml`),
  a Button whose `Note` is tool tip, help text and the text of its pop-up; the pop-up has `StaysOpen="True"` (no mouse
  capture, so the first click elsewhere is not swallowed) and the control closes it (window `PreviewMouseDown` outside
  it, Esc, lost focus, window deactivated / moved / resized, hidden, new data context), placed by a custom callback
  (with `Placement="Bottom"` it aligned right: menu drop alignment of a right-handed pen setting). It sits in the
  expander header (`Expander.Header` as an element with `HeaderTemplate="{x:Null}"`, so the template's triggers can
  target it; negative vertical margins keep the header 25.6 DIP high). A header element loses the header toggle's
  automation name: `ExpanderControlTemplate` passes the expander's `AutomationProperties.Name` to it. A Button inside
  the header `ToggleButton` handles its own click (the expander does not fold) but fades with the header on hover.
  UI Automation: `Find-Ui -Id 'UnaffectedTargetsMark'`, `InvokePattern.Invoke` toggles the pop-up.
- `EffectTargetControl` toggles switched off by UI Automation `TogglePattern.Toggle` looked unpressed but the mark
  (`HasUnaffectedTargets`) stayed: not followed up; to get a state without the mark use a playlist whose targets
  play in the effect's mode.
- Other curves on the same time axis: `PointListReferenceCurves` (not hit-testable, drawn between graph and
  points); include them in `MaxPositionConverter` (values after index 3) so the time axis covers them.
- `PointListVisualizerStyle` must bind `HasDuration` / `Duration` to the control itself: the rows set them (row
  duration already computed, `HasDuration="True"`), the editor passes its `DrawingDuration`.

## Window, commands

- Default window of a fresh settings file: 875 x 1000 px = 700 x 800 DIP at 125 % (the machine's scaling); 700 DIP
  is also `MinWidth`; there is no `MinHeight`. Measure UI Automation rectangles in px and divide by 1.25.
- Pane widths (`PlayerWindow.xaml:113-115`): the left column is a pixel width from the environment (`MainWindowSplit`,
  default 310, `AppConfig/EnvironmentConfigurationElement.vb:145`) and does not shrink with the window, so at the
  window minimum the right pane gets 700 - 10 - 310 - 5 = 375 DIP; a right `MinWidth` above 375 clips the right pane
  under the frame there (seen with 388). Right pane minus the expander content of an editor = 22.4 DIP. Panning row A
  (4 operations, 4 DIP, 2D / 3D, targets) needs 352.5 DIP at 100 % (208 + 144.5; with the old 8 DIP gap 356.5 did not
  fit the about 353 there); `MinWidth` is 375. Check in the player (125 % only):
  `C:\Temp\next-player\effect-operations\round2\scripts\run-minimum.ps1` (window resized by `TransformPattern`,
  rectangles logged; `run-editors.ps1 -LibOnly` is its library). 100 % layout: the player is system-DPI aware (no
  per-monitor manifest), so the 100 % monitor only scales the bitmap; measure off-screen without layout rounding
  (`C:\Temp\next-player\effect-operations\round4\scripts\measure-row.ps1`; a PowerShell process rounds at the
  system DPI, 120, with `UseLayoutRounding`). A group gap bound to `ActualHeight` needs the real row height (34).
- Editor height: `ActionControl` sits in `ActionScroller` (`PlayerActionScrollViewerStyle`, own template without
  the shared corner row, which would take 1 px of viewport) with `MinHeight` bound to the viewport, so star rows
  still fill. Only a file action and a panning effect scroll (`KeepsContentHeight` switches the style to `Auto`;
  others keep `Disabled` and size as before; a squeezed panning graph was 30 DIP for both halves). `PlayerActionControl.RequiredHeight` is the content height measured under the
  infinite constraint of the scroll viewer (`MinHeight` is applied in `MeasureCore`, outside `MeasureOverride`, so it
  does not pollute it); the message list row's `MaxHeight` = panel - splitter - "Follow" row - required height,
  at least 80 (`RemainingLengthConverter`), so the list gives way first and the editor scrolls only below that.
  The editor waveform has `MinHeight` 32 (the row waveform is 24).
- Playlist rows: the time column is a `SharedSizeGroup` (`TimeGroup`): anything wider than "mm:ss" in it widens
  every row and wraps long names. The mark time is text only, as wide as the duration.
- Paused actions (`PlayerAction.IsPaused`, base class, effects too): the rows' `textPosition` (file, effect, panning)
  is shown by a `DataTemplate` trigger on `IsPaused` over the `IsPlaying` binding; the mark text
  (`PlayFromMarkTextStyle`) collapses while paused, since it shares the cell; `PlayPositionWaveformStyle` makes a
  paused file seekable by a style trigger; effect graphs stay `IsIndicatorMoveable="{Binding IsPlaying}"`. A paused
  row's status indicator shows no play triangle (only the execution type), like an idle row.
- The row waveform is enabled only with "Allow click on progress bar in playlist" (`IsPositionChangeEnabled`, per
  environment, off in a fresh settings file: the `-Copy` runs); the editor waveform is not gated.

- Routed commands: key in `Skins/Commands.xaml`, binding in `PlayerWindow.xaml`, handlers in
  `PlayerWindow.xaml.vb`; voice phrases find the command by its resource key (`CommandList.vb`), nothing else to
  wire. A changed default phrase reaches only commands not yet in the user's settings
  (`AppConfiguration.CheckVoiceCommands` adds those disabled with the default); a saved command keeps its
  `RecognitionText`, the description always comes from `CommandList`. Editor buttons pass `CommandParameter="{Binding}"`; keys and voice pass nothing, so a handler takes
  `If(args.Parameter, Playlist.SelectedItem)` through `GetSelectedItem`.
- `CanExecute` is re-queried on input only: call `CommandManager.InvalidateRequerySuggested()` after a change made
  by a command (voice has no input event). A change through a binding (the mark lane, a field) reaches the window as
  a list change with `ChangedProperty` (`ActionListChangedHandler`), which re-queries for `HasPlayFromPosition`; the
  property must exist on `PlayerAction`, since `BindingList` looks the name up on the item type. Checked in a run:
  lane `SetValue` by UI Automation, buttons enabled within 0.3 s, no input.
- Playlist row look: title colour from `PlaylistTextStyle` (`Skins/Texts.xaml`): `MainTextBrush`, `ManualStartBrush`
  for manual main items, `ActiveTextBrush` for `IsActiveParallel` (manual parallels with a key), `IsActive`,
  `IsPlaying`; a disabled item dims the whole row (`Opacity` 0.6, `PlaylistItemContainerStyle`). Reference icons of
  triggered parallels are always at `ReferenceIconOpacity` 0.6; the play triangle of the status indicator is shown
  for main items only.
- Add bar (`PlayerWindow.xaml`, left pane row 2; `.claude/tasks/add-bar.md`): `AddFlyoutButton` / `AddFlyoutRow` /
  `AddPlaceButton` (`WpfResources/Controls`). A flyout's rows are logical children of the window (property element
  `FlyoutContent`), so the window's bindings (`AddPlacement.DefaultPlace`) and routed commands reach them; they live
  as long as the window, through skin changes (an `InvertedContent` converter there needs a re-evaluation trigger:
  `IsVisible` as an extra binding value). `MoveCursor` / `GetFlyoutLeft` are shared and tested off-screen; the
  templates' automation names are tested by parsing the skin files (`AddFlyoutTest`).
- `[AddHandler](ClickEvent, ...)` in a class with a custom event: plain `AddHandler(` is parsed as the statement.
  A WPF `Button` subclass is invokable by UI Automation (`ButtonAutomationPeer`), and the invoke goes through
  `OnClick` with no key or mouse state: treat it as a pointer click.
- Keyboard focus by UI Automation `SetFocus` on a button opens its tool tip (.NET 4.8 keyboard tool tips); on a
  locked desktop one stayed open after the focus had moved on, and a later `SetFocus` on a list item timed out once.
  Count open flyouts by their rows in the tree, not by the process's visible windows (tool tips are windows too).
- Keys without real input to a focused button: `PostMessage` `WM_KEYDOWN` / `WM_KEYUP` (0x0100 / 0x0101, the virtual
  key in `wParam`) to the main window; Enter, arrows and Esc arrived on the button (no modifier state, so no
  Ctrl+Shift chords this way). Script: `C:\Temp\next-player\add-bar\round3\scripts\run-add.ps1` (`Post-Key`,
  `Find-Any` over every top-level window of the process, `Get-PlaceState` with `ItemStatus`), `run-bw-mark.ps1`.
- "Create a new playlist" opens "Save As" at once; filled by `WM_SETTEXT` it saved into the folder of the last file
  dialog (`NextPlayer/Resources/Skins` after a skin load) under the default name: check `git status` after such a
  run and move strays out.
- Keys of the playlist are `KeyBinding`s on the `ItemsPresenter` in `PlaylistControlTemplate`
  (`Skins/PlaylistControl.xaml`); window-wide ones (Ctrl+O, Ctrl+S, media keys) in `PlayerWindow.xaml`. Tool tips do
  not name keys; `LocalHelp.rtf` lists only Ctrl+O, Ctrl+S, Ctrl+Up, Ctrl+Down.
- A transport button whose colour shows a state: style based on `RoundImageButtonStyle` with an `IsEnabled`
  trigger (`RemoveAllMarksButtonStyle` in `Skins/Buttons.xaml`).

## Window frame and start-up

- Every application window sets `Style="{DynamicResource SkinWindowStyle}"` (`Skins/Window.xaml`); a new window must
  too. The behaviour is `WindowFrame` (`WpfResources/WPF Utility`): it creates the `WindowChrome` in code (one per
  window, adjusted on state changes), binds the `SystemCommands`, pads a maximized window by its overhang
  (`MaximizedPadding`) and cloaks the window until `ContentRendered`. Template sizes match its constants
  (`CaptionHeight` 30 = bar 29 + outline 1, `ResizeBorderWidth` 5 = inset 4 + outline 1).
- WindowChrome hit testing: an element with `WindowChrome.IsHitTestVisibleInChrome` (inherited) is client and wins
  over the resize border, so caption buttons need resize grips laid over them (`WindowChrome.ResizeGripDirection`
  on sibling elements, not children). The chrome's caption area counts from the window top below the resize
  border: `CaptionHeight` = bar height - resize border, + overhang when maximized.
- Heavy work in `Loaded` delays the first frame (Loaded is raised before rendering); queue it from `Loaded` with
  `Dispatcher.BeginInvoke(DispatcherPriority.Background)`: it runs after the render and `ContentRendered` (the
  uncloak), and also when a minimized window renders nothing (`ContentRendered` alone would never come).
- The smoke's S1 waits only 10 s for the tool bar after the "Loaded playlist" log line; on this busy machine it
  timed out twice (CPU 40-60 % from other programs) and passed on rerun; S1 takes 20 to 120 s depending on load.
- The free Extended.Wpf.Toolkit has no styleable window (only `ChildWindow`).
- Secondary windows have an `Owner` (the window they are opened from: main window for settings, print, export,
  About; the settings window for the position, channel, link and environment editors, found with
  `Window.GetWindow(Me)` in the editor controls) and `ShowInTaskbar="False"`: WPF sets `WS_EX_APPWINDOW` whenever
  `ShowInTaskbar` is True, which gives even an owned window a taskbar button. The text output windows
  (`TextWindowLibrary`) stay unowned on purpose (they would minimize with the player). Closing the settings window
  closes the editors it owns; closing the main window with them open ends the process cleanly.
- UI Automation lists an owned window under its owner, not at the top level: `smoke-lib.ps1`
  (`Get-PlayerWindowElements`) and `player.ps1` (`status`, `shot -Window`, `Get-PlayerWindows -Owned`) walk the
  Window children. Win32 checks: `GetWindow(h, 4)` (owner), `GetWindowLong(h, -20)` (`0x40000` app window),
  `EnumWindows` for the process's windows; script `C:\Temp\next-player\owner-windows\round1\scripts\owner-lib.ps1`,
  `run.ps1`, `run-all.ps1`.
- A UI Automation call that opens a modal dialog synchronously (`SelectionItemPattern.Select` on the environment
  list's "Manage...") does not return until it times out, and that client process's later calls time out too: run
  it in a job and continue in a new process. Even then a second `TransformPattern.Move` of that dialog hung; `Invoke`
  of a button is asynchronous and safe (About, print, export).
- A style dictionary with a `pack://application:` image cannot be parsed in a test without
  `Application.ResourceAssembly` set (`WindowFrameTest` sets it to the NextPlayer assembly); WPF tests run on an
  STA thread started by the test (`RunOnSta` there).

## Skins and toggles

- Toggle looks: setting toggles (`ToggleSettingButtonTemplate`) fill with `FrameBrush`; text and image toggles with a
  frame (`ToggleRectButtonTemplate`) switch between `RectButtonBackgroundBrush` and `RectButtonPressedBackgroundBrush`.
  Where those colours cannot be told apart (Black and white), `ColorsAlikeConverter` (`WpfResources`) switches on an
  inverted look: `InvertedContent`, a rectangle masked by a `VisualBrush` of the content box (transparent background,
  so the brush bounds are the layout box), laid over the content. Skins with distinct colours stay byte-identical.
- `ElementName` does not resolve in the conditions of `ControlTemplate` triggers (they bind on the templated parent):
  bind the value on a template element (`Tag`) and trigger with `SourceName`; a typed value needs a resource
  (`TrueValue`, `system:Boolean`), the string "True" does not equal a Boolean `Tag`.
- `DynamicResource` brushes inside a `DrawingImage` resource are null until the image is shown in the tree (at least
  off-screen): a converter reading them must be evaluated again after layout (bind `ActualWidth` as an extra value).
- Off-screen renders of controls in every skin and state, pixel-exact before/after, without the player:
  `C:\Temp\next-player\bw-toggles\scripts\render-toggles.ps1` (Windows PowerShell 5.1 `-STA`; `SkinColorBinding`
  replaced by literal colours computed with `ColorChangerConverter`, `SkinBinding` by the skin's values; the opacity
  doubles of `Colors.xaml` injected into each dictionary because style setters resolve `StaticResource` at parse
  time). Keep a copy of the old build and of the old `Skins` folder for the "before" side.
- Locked desktop (`LogonUI` running): `Save-FreshShot` (1 px resize nudge) still got correct frames of the main
  window and the settings dialog in this session, so check the picture before calling it stale.
- The theme style still applies under an explicit `Style`: a `RadioButton` gets `HorizontalContentAlignment` Left from
  it (a `ToggleButton` gets Center), so a toggle style meant for both sets both content alignments itself. Text in a
  `Viewbox` in a left-aligned presenter shrinks to its own width and sits at the left (the X / Y / Z axis buttons).
- Capitals sit low in a text line: Segoe UI leaves 0.064 em more room above them than below the baseline.
  `ToggleButtonTextStyle` (`Skins/Texts.xaml`) shifts the text by `CapsCentringConverter` (font family metrics:
  line spacing, baseline, caps height); `ToggleTextButtonStyle` uses it through `ToggleTextContentTemplate`, the skin
  editor's B / I directly. WPF snaps glyphs to whole pixels vertically: a shift under a pixel may not change the render.
- Ink position of button content in every skin and state, without the player:
  `C:\Temp\next-player\xyz-centre\scripts\measure-toggles.ps1` (axis selector, framed image toggles, and `Mimic\*.xaml`
  copies of elements of windows that cannot be loaded; each button is rendered again without content and the ink is
  the difference, so gradients and the inverted look do not disturb it; margins in px against the layout box), and
  `compare-cells.ps1` (differing pixels per cell between two runs).

## Desktop, captures, scripts

- Locked desktop: a `LogonUI` process runs. WPF then renders nothing (a fresh window stays white in `PrintWindow`
  shots, a screen grab shows the wallpaper); UI Automation, rectangles and state changes still work. The user locks
  and unlocks during a session: check before any picture is trusted.
- Start-up capture: `C:\Temp\next-player\window-frame\round1\flash-capture.ps1` (run with `powershell.exe`: its
  C# with `List<>` does not compile under PowerShell 7's Add-Type). A screen grab shows what lies on top (the user's
  windows); `PrintWindow` shows the window itself but blocks while the player's UI thread is busy.
- Frame checks: `C:\Temp\next-player\window-frame\round1\frame-check.ps1` (caption buttons, WindowPattern,
  TransformPattern, maximize on both monitors, system menu opened by the icon and closed with `WM_CANCELMODE`,
  dialogs closed by their own close button, the three skins). Rectangles need a DPI-aware process
  (`SetProcessDpiAwarenessContext(-4)` first). Monitors here: primary 1920 x 1080 at 125 %, second at 100 %.
- In PowerShell `@($null).Count` is 1: count hash table entries with `ContainsKey`.
- A playlist key without real input: post `WM_CHAR` (0x0102) with the character to the player's main window
  (`PostMessage`, after selecting a row by UI Automation): WPF turns it into text input for the focused playlist
  (`,` added a panning effect). Radio-like toggle buttons (operation, mode, axis) take
  `SelectionItemPattern.Select` and report `IsSelected`. Scripts:
  `C:\Temp\next-player\panning-effect\round3\scripts\pan-lib.ps1`, `phase-a.ps1`, `phase-b.ps1`.
- Runs that edit: copy the example to `C:\Temp\next-player\<task>\round<N>\work\Playlists\` with a junction
  `work\Source files` to `Examples\Source files` (the relative paths hold, the repository's file stays untouched).
  A row's UI Automation name starts with the action type: `PanningAutomation 'Pan left to right'`, `Effect 'Bounce'`.
- Pop-ups and tool tips are windows of their own: `player.ps1 shot` (and `Save-FreshShot`) print the main window
  only, and the resize nudge closes a `PopupNoteButton` pop-up. Shoot them with
  `C:\Temp\next-player\effect-operations\round4\scripts\run-mark.ps1` (`Shoot-WithPopups`: `PrintWindow` with flag 2
  of the main window and of every other visible window of the process, laid over it; it worked on a locked desktop).
  While a pop-up is open `Process.MainWindowHandle` may name the pop-up: take the main handle from UI Automation.
- Clicks cannot be faked: `WM_MOUSEMOVE` / `WM_LBUTTONDOWN` / `WM_LBUTTONUP` posted or sent to the main window did
  not move a waveform even while playing (WPF's mouse handling ignores them). `PlayPositionControl` has no automation
  peer, so a seek in a run needs the real mouse; check the gate off-screen instead
  (`C:\Temp\next-player\paused-seek\round1\scripts\moveable-check.ps1`: a `StaticResource` `BasedOn` resolves at parse
  time only from `New System.Windows.Application`'s resources; a C# `INotifyPropertyChanged` fake as data context;
  the `local:` converter replaced in the text). The copy's main window sits at 0,0, client = screen coordinates.
- The log rotates: the current file is the highest-numbered `C:\Temp\NextPlayer_00N.log`; `NextPlayer.log` may be old.
- Other sessions may edit the tree while I work (audio, manual and wording files changed during this task): check
  `git status` before reporting and name only my own files.

## Files and checks

- The Write tool creates files without BOM and with LF: convert new files to UTF-8 with BOM and CRLF with a
  scratch script, then check every touched file for BOM and bare LF.
- New skin dictionary: `Page` in `NextPlayer.vbproj` and a `ResourceDictionary` line in `Application.xaml` (order
  matters only for `StaticResource`, e.g. `BasedOn`). New control: `Compile` in `WpfResources.vbproj`;
  automation providers need the `UIAutomationProvider` and `UIAutomationTypes` references (present now).
- `player.ps1` keeps one player for all agents; when `status` shows one I did not start, work from the build and
  the XAML. XAML errors of resources and triggers show only at run time, not in the build.
