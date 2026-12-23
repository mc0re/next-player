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
  become pixel `GridLength`s of a grid (`StartGridLength`, `PlayFromGridLength`). Draw order in its template: mark,
  then dimmers and splitters, so a mark in the skipped part is dimmed with it. Two item templates:
  `StartStopOverlayItemTemplate` (rows, "Now", "Next": mark with pennant) and `StartStopOverlayEditorItemTemplate`
  (editor: line only; the pennant is in the lane).
- "Play from here" mark: line, pennant and outline styles `PlayFromMarkLineStyle` / `PlayFromMarkPennantStyle` /
  `PlayFromMarkPennantOutlineStyle` (`Skins/PlayPositionControl.xaml`). In both templates (lane, overlay) they sit
  in a grid `PlayFromMark` symmetric around the mark (right-aligned in a part as wide as the mark's distance, with a
  negative right margin of half its width); near the right end (`IsPlayFromNearEnd`, less than `PennantRoom` = 14
  px left) a `ScaleX=-1` render transform turns the pennant to point left. Hollow (`IsAutoStarted`, from
  `DelayType` not `Manual`) is a template trigger on `Fill` / `Stroke` plus the dark outline path (3 px stroke
  under the 1 px one, the path 2 px larger and 1 px further out so the triangles coincide).
- Start and stop lines of the waveform: `GridSplitter`s 1 DIP wide in `Auto` columns of the overlay grid
  (`WaveSplitterStyle` / `WaveSplitterTemplate`, `Skins/GridSplitter.xaml`). The grab area is a transparent border
  inside the splitter template with `Margin="{TemplateBinding Padding}"`; the overlay sets a negative `Padding`
  (`StartLineGrabMargin` / `StopLineGrabMargin`, 3 DIP, limited by the waveform's edges and to half the gap between
  the lines). The splitters carry `Panel.ZIndex="1"`, else the right dimmer (later child) covers the stop line's
  outer side.
- Hit areas can be checked without the player and without the mouse: Windows PowerShell 5.1 (STA), load
  `WpfResources.dll`, `XamlReader.Parse` the skin file and a reduced template, `Measure` / `Arrange` / `UpdateLayout`
  the control, then `VisualTreeHelper.HitTest` along a line. UI Automation `FromPoint` cannot: it answers by the
  peers' bounding rectangles (a splitter reports its 1 DIP), and rows expose no children.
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

## Window, commands

- Default window of a fresh settings file: 875 x 1000 px = 700 x 800 DIP at 125 % (the machine's scaling); 700 DIP
  is also `MinWidth`; there is no `MinHeight`. Measure UI Automation rectangles in px and divide by 1.25.
- Editor height: `ActionControl` sits in `ActionScroller` (`PlayerActionScrollViewerStyle`, own template without
  the shared corner row, which would take 1 px of viewport) with `MinHeight` bound to the viewport, so star rows
  still fill. Only a file action scrolls (`KeepsContentHeight` switches the style to `Auto`; others keep
  `Disabled` and size as before). `PlayerActionControl.RequiredHeight` is the content height measured under the
  infinite constraint of the scroll viewer (`MinHeight` is applied in `MeasureCore`, outside `MeasureOverride`, so it
  does not pollute it); the message list row's `MaxHeight` = panel - splitter - "Follow" row - required height,
  at least 80 (`RemainingLengthConverter`), so the list gives way first and the editor scrolls only below that.
  The editor waveform has `MinHeight` 32 (the row waveform is 24).
- Playlist rows: the time column is a `SharedSizeGroup` (`TimeGroup`): anything wider than "mm:ss" in it widens
  every row and wraps long names. The mark time is text only, as wide as the duration.

- Routed commands: key in `Skins/Commands.xaml`, binding in `PlayerWindow.xaml`, handlers in
  `PlayerWindow.xaml.vb`; voice phrases find the command by its resource key (`CommandList.vb`), nothing else to
  wire. Editor buttons pass `CommandParameter="{Binding}"`; keys and voice pass nothing, so a handler takes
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
- Keys of the playlist are `KeyBinding`s on the `ItemsPresenter` in `PlaylistControlTemplate`
  (`Skins/PlaylistControl.xaml`); window-wide ones (Ctrl+O, Ctrl+S, media keys) in `PlayerWindow.xaml`. Tool tips do
  not name keys; `LocalHelp.rtf` lists only Ctrl+O, Ctrl+S, Ctrl+Up, Ctrl+Down.
- A transport button whose colour shows a state: style based on `RoundImageButtonStyle` with an `IsEnabled`
  trigger (`RemoveAllMarksButtonStyle` in `Skins/Buttons.xaml`).

## Files and checks

- The Write tool creates files without BOM and with LF: convert new files to UTF-8 with BOM and CRLF with a
  scratch script, then check every touched file for BOM and bare LF.
- New skin dictionary: `Page` in `NextPlayer.vbproj` and a `ResourceDictionary` line in `Application.xaml` (order
  matters only for `StaticResource`, e.g. `BasedOn`). New control: `Compile` in `WpfResources.vbproj`;
  automation providers need the `UIAutomationProvider` and `UIAutomationTypes` references (present now).
- `player.ps1` keeps one player for all agents; when `status` shows one I did not start, work from the build and
  the XAML. XAML errors of resources and triggers show only at run time, not in the build.
