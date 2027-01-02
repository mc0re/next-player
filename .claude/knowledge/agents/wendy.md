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
  its own settings: end a run on the default skin. "Set default skin" is disabled while the default is loaded
  without edits (enabled by a skin path or `HasUnsavedChanges`).
- An edit of a saved field in a run (start, delay) is saved into the opened `.tpl` at once (automatic save, no log
  line), with new file time stamps and LF line ends: the repository's example changes. Run such steps on a copy of
  the playlist outside the repository, or restore the file after the run (`git checkout -- <file>` if it was
  clean before).
- Skin editor rows (`FontEditorControl`) have no automation peer: neither the row nor its tool tip is in the UI
  Automation tree; judge them from a screenshot. Editor time fields: the start and stop fields have no tool tip,
  the delay field ("Cross-fade duration") has the same `mm:ss.fff` text, so pick a field by an empty `HelpText`.
- To leave a template part out of the "Now" or "Next" panel: the panels are `ContentControl`s with the row
  templates and no `PlaylistItem` ancestor (`DataTrigger` on the ancestor being `{x:Null}` hits both panels); the
  "Next" one is named `NextActionPresenter`, so a `DataTrigger` on `Name` of the nearest `ContentControl` ancestor
  hits it alone (in a row that ancestor is the `PlaylistItem`, with no name).
- A new skin colour: give the `SkinConfiguration` field an initializer (old `.tps` files keep it, the others stay
  transparent), and test with `XamlReader.Parse` rather than `SkinConfiguration.Load`, whose failure path shows a
  message box (would hang a test run). The tests find the shipped `.tps` by walking up to `NextPlayer.sln`
  (`PlayerTests/Common tests/SkinConfigurationTest.vb`); `DarkSkin.tps` is a `Resource` of `NextPlayer` (the default
  skin, read by `DefaultSkin.Open()`).
- Start and stop lines of the waveform: `GridSplitter`s 1 DIP wide in `Auto` columns of the overlay grid
  (`WaveSplitterStyle` / `WaveSplitterTemplate`, `Skins/GridSplitter.xaml`). The grab area is a transparent border
  inside the splitter template with `Margin="{TemplateBinding Padding}"`; the overlay sets a negative `Padding`
  (`StartLineGrabMargin` / `StopLineGrabMargin`, 3 DIP, limited by the waveform's edges and to half the gap between
  the lines). The splitters carry `Panel.ZIndex="1"`, else the right dimmer (later child) covers the stop line's
  outer side.
- Hit areas without the player: skill `hit-area-check`; trigger values and looks in every skin: skill
  `offscreen-style-check`. In PowerShell `$p` and `$P` are the same variable.
- Layout clip: an element arranged larger than its slot (slot = cell plus the negative margins) is clipped to it,
  and a render transform applies after the clip. A mark element placed right of the mark in a narrow end column
  lost its pennant that way; place overflow on the wide side of the mark.
- Template precedence: values set on elements inside a template lose to that template's triggers, so a template
  may set `Margin` / `HorizontalAlignment` of a styled part and still switch it by a trigger.
- Balance dots (link editor rows): `BalanceControl.ChannelPositions` (opt-in, value units; Nothing = no overlay: the
  style sets `TrackOverlay` = `BalanceChannelMarksTemplate` and a trigger on `ChannelPositions` = `{x:Null}` clears
  it, so the file editor and row bars stay pixel-identical) -> read-only `ChannelMarkOffsets` (DIP from the track's
  left end, `GetMarkOffsets`, recomputed on size / min / max). Dots: 4 DIP ellipses in the control's `Background`
  (the track colour), 2 DIP below the track, in the 9 DIP bottom padding, not hit-testable. Positions from
  `SoundPositionUtility.GetTickedChannelPannings` through `MappingChannelPositionsConverter` (mapping + `MappingList`
  as refresh value; Nothing below two ticks). Tests `LinkPanningMarksTest`; render and before/after:
  `C:\Temp\next-player\balance-dots\scripts\render-balance.ps1 -Bin -Out` (registers `IVolumeConfiguration` in
  `$PreLoad`: any call into `SoundPositionUtility` runs its module constructor, which needs it).
- Link panning law (`SoundPositionUtility`): ticked channels sit evenly on -0.5..0.5 by tick order, not by source
  index (ticks 1, 2, 5 of 6 = -0.5, 0, 0.5); source point = `Panning / 2`; coefficient = model(|x - s|), mapping model
  always `ConstantPower` (sqrt(1 - d)), divided by 0.642 n for n > 2. So with three or more ticked, -1 does NOT mute
  the inner channels (3 ticked at -1: 0.52, 0.37, 0); only with two is an end exclusive.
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
- A converter's `ConvertBack` that changes the value (`RangeLimitConverter`, the balance field of the file editor)
  reaches the control too: after updating the source a two-way binding with a converter reads the source again
  (tested off-screen: `RangeLimitConverterTest`, `SetCurrentValue` on the bound property, not `SetValue`, which
  would replace the binding). Balance limits for the UI: keys and voice ("Panning left / right", one handler
  `StepBalance`), the bar (`BalanceControl` limits to its `Minimum` / `Maximum`), the number field (converter);
  the model itself is not limited (old playlists load as saved, effects shift beyond).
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
- `PopupNoteButton.NoteTemplate`: a pop-up with more than a text (a table): the template's `NoteText` (wraps at
  236 = the old 250 DIP pop-up) is collapsed while `Note` is Nothing, the `NoteContent` content control (not a
  `ContentPresenter`: in a Button's template it would alias the button's own Content, the image) shows the template;
  the template sets its own width. Placement: left-aligned under the button, moved left by `GetNoteOffset` so it ends
  at the right edge of the window's root visual (live at 480 DIP: frame ended at the window edge, the transparent
  shadow margin 5 DIP past it); WPF itself keeps it on the screen.
- Audio output help ("?" after the switches, `OutputTimingHelp`, tool tip "About output types and timing"): the
  button comes from `ChannelEditorControlBase.PhysicalHeaderButtonsTemplate` (a `ContentPresenter` in the switch panel,
  bound through `TemplatedParent`), set only by `AudioOutputEditorStyle`; the table is `AudioOutputHelpTemplate` in
  `AudioOutputEditorControl.xaml`. Switch panel: 2 x 27 + 27 = 81 DIP over the three button columns (3 x 31 = 93).
  Off-screen render with the pop-up laid where it opens: `C:\Temp\next-player\output-mixer\round26\scripts\render-help.ps1`;
  live: `live-help.ps1` there (copy player of a scratch exe, `Invoke` on the button, Settings + pop-up printed into
  one picture with their rectangles). A second Invoke closes it.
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
  fit the about 353 there); `MinWidth` is 375. Check in the player: skill `window-check` (`min-width-check.ps1`).
  Gaps of the effect bars (DIP, button margins included): 2 inside a group, 4.4 between the main and parallel target
  groups (`MarginBetweenGroupsConverter` 0.07 x 34 + 2), 6 from the operations to 2D / 3D, at least 8.2 before the
  targets (`EffectTargetControlStyle` margin 6 in an `Auto` column of its own; before, a right-aligned control in
  the same cell left 2 DIP there at the minimum). Measured off-screen by
  `C:\Temp\next-player\voice-tab\round1\scripts\render-effect-bar.ps1` (`-Columns` = the current layout).
  100 % layout: measure off-screen (`offscreen-style-check`; example for the panning row:
  `C:\Temp\next-player\effect-operations\round4\scripts\measure-row.ps1`). A group gap bound to `ActualHeight` needs
  the real row height (34).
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
  row's status indicator shows `PausedImage` (two bars, `Graphics.xaml`, same brush and ink pen as `PlayingImage`)
  bound to `IsPaused`, tool tip "Paused at mm:ss"; the "Now" panel uses the row templates, so it follows. Only the
  operator's pause (`AudioPlaybackLibrary.PauseAll`) sets `IsPaused`; no item is paused on its own.
- The playing / paused marks are drawn on every row, parallels too (until this change the whole mark grid was
  collapsed for `ExecutionType` Parallel, since the initial commit, so triggered parallels showed no playing sign but
  the title colour); the next mark stays main-line only (its own grid keeps that condition). A numbered parallel
  also shows playing as the band of its button. Template test: `ActionStatusIndicatorTest` (parses
  `Graphics.xaml` + `ActionStatusIndicator.xaml`, finds images by `Source` identity with the dictionary entry: a
  `DynamicResource` yields the same `DrawingImage` instance). Row sheet of playing / paused / idle, main / parallel,
  plain / next / selected in three skins: `C:\Temp\next-player\paused-icon\round1\scripts\render-paused.ps1`; real
  file rows (`PlaylistItemFileTemplate` with a fake action, waveform empty) and a `$PreLoad` fake `IConfiguration`
  with a notifying setting toggled between renders: `C:\Temp\next-player\paused-icon\round2\scripts\render-rows.ps1`.
- The user's "trigger icon" is the big green delay reference icon (clock / action / producer, `DelayReferenceBrush`)
  in column 1 of the row, shown only for parallel non-manual items, in the cell of the numbered parallel button. One
  shared `DataTemplate` `DelayReferenceIconTemplate` (`Skins/ActionStatusIndicator.xaml`, beside `RowIconInkStyle`,
  its converters declared there) used by the file, volume effect and panning effect rows through a
  `ContentPresenter Content="{Binding}"` (not a `ContentControl`: focusable, and the "Next" panel trigger looks for
  the nearest `ContentControl`). A triggered effect row grows to the 42 DIP of the icon, as a numbered one does.
  Tested in `ActionStatusIndicatorTest` (`CreateDelayReferenceIcon`).
- Numbered parallel button (`ParallelPlayButton`, DPs `IsPlaying`, `IsPaused`; styles `ParallelPlayFileButtonStyle`
  / `ParallelPlayEffectButtonStyle` in `Skins/Buttons.xaml`, also the 12 DIP buttons of `EffectListControl`): armed
  = disc, playing = band (effect: cut in four), paused = two side arcs "( )" (effect: each arc cut in two),
  `ParallelPaused*Template`, arcs edged in `BackgroundBrush` so they show on a Black-and-white next row (white on
  white otherwise); trigger order IsPlaying, IsPaused, IsEnabled False (inactive wins). A press while paused starts
  the parallel again from its start and keeps the pause (`PlayStopParallelCommandExecuted`: `IsPlaying` is False);
  "Resume" then leaves it alone. Tested in `ParallelPlayButtonTest` (parses `Buttons.xaml` with the three opacity
  doubles injected; no command resource, so `IsEnabled` follows `IsActiveParallel`) and `PlaybackControlsTest`.
  An effect's `Start()` does nothing without a playing target: start a target first in such tests.
- Off-screen renders of real buttons and rows: the routed `Command` (`PlayStopParallelCommand`) leaves them disabled
  (inactive look); add a `CommandBinding` with `CanExecute = True` on an ancestor, then
  `CommandManager.InvalidateRequerySuggested()` and pump `ApplicationIdle` after the first layout. Rows of all three
  templates and the buttons in every state and skin, before/after:
  `C:\Temp\next-player\paused-button\round1\scripts\render-rows.ps1`; prototype a template without a build by merging
  a parsed XAML dictionary into `$app.Resources` and setting `Template` locally (`proto-render.ps1` beside it).
- The lower cell of the status indicator is the "start type" (manual / Start + / End - / End +; the manual's name).
- Setting "Show the delay reference icons in the playlist" (`AppConfiguration.ShowDelayReferenceIcons`,
  `<SaveOnChange>`, `My.Settings` default True, check box on the Appearance tab): a third value of the reference
  cell's `MultiBinding` (`<res:ConfigBinding Path="..." Mode="OneWay"/>` as a child works); hidden, the Auto column
  gives its space back, so the row aligns with mains (which never have that column). The skill's `app-load.ps1`
  `FakeConfig` must implement every `IConfiguration` member: when one is added (e.g. `VolumeBlendMilliseconds`,
  `StopFadeMilliseconds` of `IVolumeConfiguration`) Add-Type fails; a patched copy is in
  `C:\Temp\next-player\paused-icon\round3\scripts\app-load.ps1`. Unresolved (no
  `IConfiguration`, unit tests) the value is `UnsetValue`, which `BooleanToVisibilityConverter` counts as true.
- File editor stop row (`PlayerActionControl.xaml`, `.claude/tasks/stop-kind.md`): label button `StopKindLabel`
  (`LabelButtonStyle`, `Skins/Buttons.xaml`: a flat clickable label), three 22-frame kind switches, box `StopBox` on
  `StopValue`. Width budget: 300.6 DIP with a stop, 335.1 with hours in both boxes against 336 at the window minimum
  with the editor scroll bar - nothing more fits in that row. Reserving a label's width for several words: all words in
  one `Grid` cell, the unused ones `Hidden` (`EnumToVisibilityConverter NonMatchValue="Hidden"`). A setting toggle's
  frame sits 2 DIP inside its slot (outer `Margin` 1 plus the template grid's `TemplateBinding Margin` 1).
  Off-screen proof with the real `PlayerActionFileTemplate` around a real `PlayerActionFile` (fakes
  `IVolumeConfiguration` / `IEffectDurationConfiguration` = app-load's `$cfg`), label Invoke through a host
  `CommandBinding`, switches by `SelectionItem.Select`, box by `UpdateSource`, every skin:
  `C:\Temp\next-player\stop-kind\round2\scripts\verify-row.ps1`; live, silent: `live-stop.ps1` + `fresh-shot.ps1`
  beside it. In the example playlist "Undiscovered creature" (row 15) has a start and an old stop.
- Live runs: on a locked desktop `player.ps1 shot` gave the previous frame (a selection seemed one row off); use the
  `player-screenshots` skill's `Save-FreshShot` (read the selection back by `SelectionPattern` before trusting a shot).
- The row waveform is enabled only with "Allow click on the waveform in the playlist" (`IsPositionChangeEnabled`, per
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
  `IsPlaying`; on the next and the selected row the row's text colour wins (font kept); a disabled item dims the
  whole row (`Opacity` 0.6, `PlaylistItemContainerStyle`). Reference icons of triggered parallels are at full
  strength; the play triangle of the status indicator is shown for main items only.
- Row frame and fill (`PlaylistItemContainerStyle`): next = `NextBackgroundBrush` + `NextFrameBrush`, selected =
  `SelectedBackgroundBrush` + `SelectedFrameBrush`, next and selected = the selection's fill and text with the next
  frame (a `MultiTrigger` on `IsSelected` + `IsNextItem` after the selection trigger). One `Outline` border with
  `NextBorder` thickness for every state (`BorderBrush` null on plain rows) lies over the content (ZIndex 1), so a
  state change never resizes a row. Black and white has next frame = selected frame (white): there the combined row
  looks selected only. Rows in every state, all selected, before/after with row rectangles and a per-row pixel diff:
  `C:\Temp\next-player\next-selected-frame\scripts\render-rows.ps1` (Anna's, plus next+disabled, next+missing, drag
  marks, CSV of rows), `compare-rows.ps1 -A -B`, `make-sheet.ps1 -Round`.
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
  (`Skins/PlaylistControl.xaml`); window-wide ones (Ctrl+O, Ctrl+S, media keys, the three M keys of the marks) in
  `PlayerWindow.xaml`. Tool tips do not name keys; `LocalHelp.rtf` lists only Ctrl+O, Ctrl+S, Ctrl+Up, Ctrl+Down.
- A window-level binding of a letter with Shift or no modifier eats the letter in text boxes (a handled KeyDown
  yields no WM_CHAR). `KeyGesture`'s public constructors refuse such keys and `KeyBinding.Gesture` takes only a
  `KeyGesture`; `InputBinding`'s constructor is protected. Hence `res:OutsideTextKeyBinding` /
  `OutsideTextKeyGesture` (`WpfResources/WPF Utility`): does not match while `OriginalSource` is an editable
  `TextBoxBase` or a `PasswordBox` (read-only boxes such as the message list do not count). Tested with
  `TestPresentationSource` (`PlayerTests/Utility`) for `KeyEventArgs`, no window.
- A `KeyBinding` whose command cannot execute leaves the key unhandled and says nothing; voice
  (`SpeechRecognitionControl.OnSpeechRecognized`) then reports "No item is selected". To tell a refusal, let
  `CanExecute` be True for the parameterless call (keys, voice) and refuse in `Executed` with a message:
  `PlayFromMarkRules` (`NextPlayer/Configuration`, tested in `PlayFromMarkRulesTest`) does it for "Set mark"; the
  editor button (parameter = the action) stays disabled. `MessageLogControl` drops a text line equal to the last one.
- Verified off-screen: a property set as an attribute on an element inside a `DataTemplate` loses to a
  `DataTemplate.Triggers` setter (`Trigger SourceName=... Property="IsEnabled"`), so a disabled button can get its own
  tool tip that way (scratch `tip-precedence.ps1`, a parsed template in a `ContentControl`, no window).
- `player.ps1 start -Copy` took the foreground at start (2026-12-26, user typing at the machine): starting the player
  at all can send the user's keys into it. With the user at the keyboard, prefer off-screen checks.
- A transport button whose colour shows a state: style based on `RoundImageButtonStyle` with an `IsEnabled`
  trigger (`RemoveAllMarksButtonStyle` in `Skins/Buttons.xaml`).
- The "clear" family: `SquareImageButtonStyle` + `ClearImage` (message list 17 DIP, recent playlists, the clipped
  mark's `ClearClippingButton`); the tool bar buttons are focusable, the flyout and mark buttons set `Focusable` /
  `IsTabStop` False. A Button with a routed `Command` and no `CommandTarget` targets itself, so a non-focusable button
  still reaches the window's `CommandBinding`.
- Clipping live without the user's files: a copy of the example under `C:\Temp\next-player\output-mixer\round23\live`
  with every file a 30 s 48 kHz full-scale square (`scripts\make-live.ps1`, `make-long.ps1`): "Flute music" plus the
  "Big Ben" trigger at 5 s clip on the 44.1 kHz default device. `scripts\live-pause.ps1` (pause, clear, resume,
  reset, by automation id / tool tip with `FindFirst`) and `live-narrow.ps1` (resize below `MinWidth` via
  `TransformPattern`, rectangles). During that playback `player.ps1 tree` / `invoke` (`FindAll`) timed out (95 s);
  `FindFirst` by one property answered in about a second. In PowerShell `R` is the alias of `Invoke-History`.
- The clock row off-screen in every skin, with a before side from `git show HEAD:...PlayerWindow.xaml` passed as
  `-Xaml` (same build): `C:\Temp\next-player\output-mixer\round23\scripts\render-clock.ps1` (the skill's
  `render-window-parts.ps1` cut to the clock, widths 375 / 450 / 600, button rectangle in the report). The skill's
  `app-load.ps1` `FakeConfig` breaks whenever `IConfiguration` changes (last: `SetEnvironments(list, name)`).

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
- Unexpected errors: `Application.DispatcherUnhandledException` marks them handled once the main window has loaded
  (a class handler of `PlayerWindow.Loaded` sets `mIsStarted`); before that it logs, shows "The player could not
  start" and calls `Environment.Exit(1)` (a `Shutdown` would close the half-built window and save its settings);
  fatal ones (`UnexpectedErrorLog.IsFatal`, innermost exception too) stay unhandled. `UnexpectedErrorLog`
  (`NextPlayer/Diagnostics`, owned by `Application.UnexpectedErrors`) counts them per key (type + stack trace of
  each exception in the inner chain); an error from the same site as the last one (`GetSiteKey`: type +
  `TargetSite`, about 5 against 45 us for a 60-frame stack) is counted without building the key. The first one is
  logged and shown in the message list (`MessageLogControl.LogUnexpectedError`, one dispatcher hop, text only).
  `PlayerWindow.OnWindowClosing` runs each clean-up step through `RunClosingStep`, the closing note last.
  Unobserved task errors feed the same count; AppDomain errors still end the process.
- A start-up error without a hook: cut the `-Copy` run's `user.config`
  (`%LOCALAPPDATA%\MC\NextPlayer.exe_Url_jktqk5m0...\2.1.2.0\user.config`, the copy's; back it up first) and start
  the copy exe directly; `AppConfiguration`'s type initializer throws in the `PlayerWindow` constructor. After that
  every `ConfigurationManager` read throws, so values needed in the error path are read in `OnStartup`. Script:
  `C:\Temp\next-player\ui-thread-faults\round2\startup\startup-check.ps1` (cuts the file, starts, finds the `#32770`
  window of the process, reads its Text elements, invokes "OK", waits for the exit, restores); `move-check.ps1` and
  `keycost.ps1` (key cost, 32-bit Windows PowerShell since the exe is x86) beside it. The current log is the
  highest-numbered `NextPlayer_00N.log`, not `NextPlayer.log`.
- `BindingList.RemoveAt` removes before it raises `ListChanged`: a throwing listener leaves the item out. Moves of
  playlist items go through `MoveListItem` / `InsertItemHandler`, which put the item back in a `Finally`.
- `SaveSilentlyOrAsk` only queues the save (`Dispatcher.BeginInvoke`): in `Closing` it runs after the handler, so the
  closing note's message loop runs it (the Save As dialog of an unnamed playlist opens over the note); it cannot
  cancel the close.
- The smoke's S1 "no error in the message list" matches the word "error" anywhere, also in the copy's path: never give
  `run-smoke.ps1 -Out` a folder whose name contains "error".
- The only `MessageBox` with a Yes/No choice is the delete confirmation; other removals (environment, channel, link,
  marks) ask nothing, except changed mapping rows (below). A WPF `MessageBox` default button: the five-argument
  overload (`defaultResult`).
- The skinned question is `ContentModifiedWindow`: three buttons, or two with `IsDiscardShown = False`;
  `IsSaveDefault = False` makes Cancel the Enter button. Used for the playlist and skin saves and for "Remove the
  mapping rows for N channels?" (`ChannelLinkEditorWindow.AskToRemoveRows`). Frame `ResizeMode="NoResize"` (no
  minimize / maximize, no grips), `SizeToContent="Height"`, width 300; buttons right-aligned in a `UniformGrid`
  (equal widths; collapsed Discard not counted), `x:Name` Save/Discard/CancelButton for tests.
- Dialog text buttons: `DialogButtonStyle` (`Skins/Buttons.xaml`, based on `RectButtonStyle`, height 30 as the link
  editor's, `MinWidth` 80, no focus visual). The Enter button (`IsDefaulted`, or `IsKeyboardFocused`) gets a 2 DIP
  frame in `RectButtonTextBrush`, padding 4,2 instead of 5,3 so the text stays put; in Black and white only the
  thickness tells (frame and text both white). `IsDefaulted` needs the keyboard focus in the active window: off-screen
  and in tests call the private `Button.UpdateIsDefaulted(focus)` by reflection (focus = any non-button element of
  the tree -> the default is defaulted; focus = another button -> not). Tests `ContentModifiedWindowTest`; a compiled
  window can be created in a test (`New ContentModifiedWindow(Nothing)`, `ResourceAssembly` set, `FindName`).
- Render of the question in every skin and form, states enter / tab / inactive, button rectangles, tool tips, default
  / cancel flags: `C:\Temp\next-player\mapping-confirm\round2\scripts\render-question.ps1 -Bin <copy> -Out <dir>
  [-FixedHeight 50 for the old fixed window] [-Proto content.xaml -Override dict.xaml]` (a new layout tried on the old
  build), sheets `make-sheets.ps1`; live, silent: `question-live.ps1` beside it (link editor, question shot, Esc and
  Enter posted to the question's HWND as WM_KEYDOWN/UP: both arrive and close it with Cancel; the script-started copy
  player's dialog was the foreground window, so `IsDefaulted` showed).
- Asking before a bound model change: bind with `UpdateSourceTrigger=Explicit`, catch the control's change in the
  window (a routed event bubbling out of a `DataTemplate` of a dictionary without code: `[AddHandler](IntegerUpDown.
  ValueChangedEvent, ...)` in the window constructor, the field picked by `x:Name`), defer the question with
  `Dispatcher.BeginInvoke`, apply through a rule class with an `ask` delegate (`MappingRowsRules`, tested with
  `TestQuestion`), then `UpdateTarget()` (puts the number back on "Cancel"). Source-side changes raise the event too:
  ignore a value equal to the model's.
- Xceed up-downs have no automation peer: `AutomationProperties.Name` on them is lost and their parts (`PART_TextBox`,
  `PART_IncreaseButton`, `PART_DecreaseButton`) sit flat in the window's tree, in layout order. `Invoke` on a spinner
  part spins the value (no focus, no key). Live run of the link editor (link cell invoked, spins, tick box toggled, the
  question shot and answered, two skins): `C:\Temp\next-player\mapping-confirm\round1\scripts\mapping-confirm-live.ps1`.
- No way found to raise an exception on the player's UI thread from outside without a hook (UI Automation calls that
  throw are returned to the client; `Invoke` of a button is asynchronous, so a throwing click handler would do it).
- Secondary windows have an `Owner` (the window they are opened from: main window for settings, print, export,
  About; the settings window for the position, channel, link and environment editors, found with
  `Window.GetWindow(Me)` in the editor controls) and `ShowInTaskbar="False"`: WPF sets `WS_EX_APPWINDOW` whenever
  `ShowInTaskbar` is True, which gives even an owned window a taskbar button. The text output windows
  (`TextWindowLibrary`) stay unowned on purpose (they would minimize with the player). Closing the settings window
  closes the editors it owns; closing the main window with them open ends the process cleanly.
- UI Automation lists an owned window under its owner, not at the top level: `smoke-lib.ps1`
  (`Get-PlayerWindowElements`) and `player.ps1` (`status`, `shot -Window`, `Get-PlayerWindows -Owned`) walk the
  Window children. Owner, taskbar, modality and minimum width checks: skill `window-check`.
- A UI Automation call that opens a modal dialog synchronously does not return until the dialog closes, and while it
  hangs every WPF automation request of the player stalls (the dialog's tree reads empty, `tree` takes 15 s; only
  HWND-level things such as title, `TransformPattern.Resize`, `WM_CLOSE` work). Open such dialogs deferred
  (`Dispatcher.BeginInvoke`): `SettingsWindow.ManageEnvironmentCommandExecuted` does, so selecting "Manage..." returns
  after about 2 s and the dialog is fully scriptable. `Invoke` of a button is asynchronous and safe (About, print,
  export).
- "Manage environments" live, silent: `C:\Temp\next-player\manage-environments\scripts\manage-run.ps1 -Part
  open|move|check|verify|skins -Out <dir>` with `manage-lib.ps1` (copy of HEAD's example, rows as `DataItem`s named
  "<env>, N machines in playlist + local", selection by `SelectionItemPattern`, buttons "Move selected environment
  up / down", drop-down items of `Dropdown`, shots nudged in a job). The example gives four environments and two
  "NITRO-MC" columns (two fingerprints).
- DataGrid traps (Manage environments): a `CellStyle` without `BasedOn` that sets `Background` hides the theme's
  selection fill (style setters beat theme triggers), so give the selection a look of its own; a `DataGridRow` border
  with side widths makes the rows wider than the star columns and shows a horizontal scroll bar (use `0,2`); a click
  into a `TextBox` or `CheckBox` of a template cell does not select the row (`GotKeyboardFocus` +
  `ItemsControl.ContainerFromElement` does). A Button does not ask `CanExecute` again when only its
  `CommandParameter` changes (.NET 4.8), and a parameter bound to `SelectedItem` still holds the old row during
  `SelectionChanged`: let the command read the selection and raise `CanExecuteChanged` in `SelectionChanged`.
- Rows off-screen with the real container style and a real `PlayerActionText` (plain / disabled / by reference x
  none / next / selected, every skin, pixel compare): `C:\Temp\next-player\disabled-by-reference\round1\scripts\
  render-rows.ps1 -Bin <copy> -Out <dir>` (app-load; `$skin` is app-load's skin object and `$host` is reserved: do not
  use either as a loop variable). An out-of-play-by-reference row is pixel-identical to a disabled one.
- Dot-sourced helper scripts share the caller's script scope: a library that sets `$script:Owner` overwrites a
  parameter `$Owner` of the script that dot-sourced it (the skills' `shot-lib.ps1` copies its parameters first).
- A style dictionary with a `pack://application:` image cannot be parsed in a test without
  `Application.ResourceAssembly` set (`WindowFrameTest` sets it to the NextPlayer assembly); WPF tests run on an
  STA thread started by the test (`RunOnSta` there).

## Skins and toggles

- Toggle looks (see "Skin colours after the streamlining"): the inverted content is always used when on:
  `InvertedContent`, a rectangle masked by a `VisualBrush` of the content box (transparent background, so the brush
  bounds are the layout box), laid over the content. `ColorsAlikeConverter` is left only in `AddPlaceButton.xaml`.
- `ElementName` does not resolve in the conditions of `ControlTemplate` triggers (they bind on the templated parent):
  bind the value on a template element (`Tag`) and trigger with `SourceName`; a typed value needs a resource
  (`TrueValue`, `system:Boolean`), the string "True" does not equal a Boolean `Tag`.
- `DynamicResource` brushes inside a `DrawingImage` resource are null until the image is shown in the tree (at least
  off-screen): a converter reading them must be evaluated again after layout (bind `ActualWidth` as an extra value).
- Off-screen renders of controls in every skin and state, pixel-exact before/after, and the ink position of button
  content: skill `offscreen-style-check` (`render-toggles.ps1`, `measure-toggles.ps1`, `compare-cells.ps1`). Keep a
  copy of the old build and of the old skin sources for the "before" side.
- The same with the player's own compiled dictionaries and the real `SkinColorBinding` (brushes changing in place
  when a skin loads, the order skin / controls): `C:\Temp\next-player\toggle-bw\round1\scripts\app-load.ps1`
  (a C# `FakeConfig : IConfiguration` registered with `InterfaceMapper` before any brush is resolved, a plain
  `System.Windows.Application`, every `Source` of `Application.xaml` merged as `pack://application:,,,/...` with
  `Application.ResourceAssembly` = NextPlayer.exe), `render-real.ps1 -Order before|after`. Load from a copy of
  `bin\Debug` (a loaded DLL would lock another agent's build). Traps: `$rd.Source = ...` on a `ResourceDictionary`
  adds a dictionary entry in PowerShell (use `set_Source`); creating `NextPlayer.Application` runs its unexpected-error
  handler, which shows the start-up box and exits; radio buttons of one panel form one group (give each its own
  `GroupName`, or only the last checked stays checked).
- The skin of the user's own run is read from the file named by `CurrentSkin` in their `user.config` at every start
  (`AppConfiguration.LoadSkinFromAppConfig`); no copy of the colours is stored, so a corrected `.tps` reaches them.
- Black and white: a pressed framed toggle that is also disabled (Start while playing, "Set as next" on the next
  action, Stop while active) faded its inverted content with the presenter (the mask is a `VisualBrush` of it):
  light grey on white. The inverted disabled look dims the whole box (`DisabledElementOpacity`) and keeps the content
  opaque, like a pressed disabled setting toggle.
- The theme style still applies under an explicit `Style`: a `RadioButton` gets `HorizontalContentAlignment` Left from
  it (a `ToggleButton` gets Center), so a toggle style meant for both sets both content alignments itself. Text in a
  `Viewbox` in a left-aligned presenter shrinks to its own width and sits at the left (the X / Y / Z axis buttons).
- Skin brushes change colour in place when a skin loads: a converter over brushes is not evaluated again (a
  `MultiBinding` over `Ellipse.Stroke` and a brush in `Tag` stayed False); bind their `Color` (`Stroke.Color`,
  `Tag.Color`) and check with `-Order after`. For gradient brushes add the skin property itself as an extra value:
  `<res:SkinBinding Path="Skin.<Property>" Mode="OneWay"/>` (element syntax: the default constructor's path is
  `Skin`, so the path needs the prefix; `SkinColorBinding` as a child throws, its converter refuses target type
  Object). It fires after the brushes have taken the colour (their bindings subscribed first). This is how
  `ToggleRectButtonTemplate` re-evaluates; before it, a pressed B / I toggle kept the previous skin's look.
- This staleness shows only with application-level dictionaries (the player, app-load): with the same dictionaries
  parsed by `XamlReader.Parse` into an element's `Resources` (a unit test) sub-property changes of the brushes do
  re-evaluate the converter, so a unit test cannot reproduce it. A unit test can still parse a skin file whose
  `StaticResource`s live in another one: insert `<ResourceDictionary.MergedDictionaries><ResourceDictionary
  Source="file:///.../Colors.xaml"/>` after the root tag before parsing.
- Probe of every B / I toggle of the skin editor over a sequence of skin loads (IsChecked, inverted look, PNG per
  step, plus the Appearance tab's button row and check box): `C:\Temp\next-player\skin-editor-c\scripts\probe-toggles.ps1`
  (registers a writable `IConfiguration.Skin` fake in `$PreLoad`: the editor's style binds `DataContext` two-way).
- Skin file dialogs (`SkinEditorControl`): the save dialog suggests the file loaded or saved last in the session,
  else `CurrentSkinPath`; a file under the application folder (`AppDomain.CurrentDomain.BaseDirectory`: the shipped
  `Black and white.tps`, `Rainbow.tps`; the default skin has no file) is suggested under its name in the
  user's Documents (`GetSuggestedSkinFile`, `SuggestFile`, tested in `SkinEditorControlTest`). `SaveToFile` (shared,
  also used by the settings window) writes the file and sets `CurrentSkinPath`, which saves the settings and reloads
  the skin from the file. Unsaved edits: `SkinConfiguration.HasUnsavedChanges` (any `PropertyChanged` outside
  `Load`; `Load` and `Save` clear it; read-only and `Hidden`, so not in the `.tps`).
- Settings window close with unsaved skin edits: `SettingsWindow.ResolveSkinChanges` asks with `ContentModifiedWindow`
  (message, captions and tool tips are dependency properties; the defaults are the playlist's question). Checked
  off-screen: an owned window gets NO `Closing` when its owner closes, only `Closed` (owner `Closing` first), so
  `PlayerWindow.OnWindowClosing` calls `ResolveSkinChanges` for open settings windows itself and cancels the close on
  "Cancel" (scratch `owned-close.ps1`: two off-screen windows, `ShowActivated=False`, Loaded + Background close;
  `ContentRendered` never came on this machine's desktop and the script hung).
- Load / restore with unsaved skin edits: `SkinEditorControl.SkinReplacing` (`CancelEventArgs`, raised first by
  "Load skin from file" and "Set default skin"), handled in `SettingsWindow.SkinReplacingHandler` through the shared
  `AskToSaveSkin` (same question as on close, own tool tips). "Discard" there does not reload: the replacement does it,
  so a cancelled open dialog keeps the edits (Notepad's way). The close path reloads on "Discard" (`HasUnsavedChanges`
  still True after the question = discarded). Tests without an `IConfiguration`: a replacement that goes on throws
  `ArgumentException` from `InterfaceMapper`, which proves it went on (`SkinEditorControlTest`).
- The default skin is the embedded `DarkSkin.tps` (`Resource`): "Set default skin" clears `CurrentSkinPath`, and
  `LoadSkinFromAppConfig` loads `NextPlayer.DefaultSkin.Open()` through `Skin.Load` when the path is empty, the file is
  missing or cannot be opened (IO / access error: default plus a message); `SkinConfiguration.LoadDefault()` (the
  initializers) only when the resource is missing. `DefaultSkin.Open` reads the `.g` resources with
  `New ResourceManager(asmName & ".g", asm).GetStream("resources/skins/darkskin.tps")` (lower case, no pack URI: works
  in a test). Keep such helpers out of `AppConfiguration`: its shared `Instance = New AppConfiguration()` throws
  `TypeInitializationException` in the test host. A file that is not a skin still shows `Load`'s message box and
  keeps the current skin. `Colors.xaml` has no literal colours, only `SkinColorBinding`s. `Load` reads into a new
  `SkinConfiguration`, so a missing key falls back to the initializer. Tests keep initializers = DarkSkin and the
  embedded resource = the file (`SkinConfigurationTest`).
- `SkinConfiguration.HasUnsavedChanges` raises `PropertyChanged` (set by a private method, not a setter: `Load` and
  `CopyFrom` copy every property with a setter, private ones too, since `PropertyInfo.CanWrite` ignores visibility).
  `SkinEditorControl` follows it with `PropertyChangedEventManager` (weak; subscribed in the constructor for the DP's
  default value, which raises no change callback) to re-query "Set default skin".
- Drag and drop of a colour between skin editor boxes: `ColorEditorControl` (drag source and drop target, `AllowDrop`
  set in its constructor, read-only DP `IsDropTarget` for the template's `DropRing`, a 3 DIP ring in `SwitchBrush`,
  the colour of the playlist's drop marks) with the rules in `ColorDragRules` (private data format
  `NexTPlayer.SkinColor`, "#AARRGGBB" text; no text format on purpose: a text box would take it). The toolkit's swatch
  toggle has `ClickMode` Release and captures the mouse on the press; `Mouse.Capture(Nothing)` before
  `DoDragDrop` keeps it from opening the picker. Presses inside the picker's pop-up bubble to the box too: a drag starts
  only from presses whose `OriginalSource` the box `IsAncestorOf`. `DropColor` uses `SetCurrentValue(EditedColor)`,
  which keeps both bindings (picker, skin). Render of a row with the ring in three skins:
  `C:\Users\mniki\AppData\Local\Temp\claude\s\490695772643\scratchpad\render-drop.ps1` (scratch; copy kept as
  `C:\Temp\next-player\skin-drag-drop\render-drop.ps1`; sets the private `IsDropTarget` by `PropertyInfo.SetValue`).
- Showing the skin editor writes nothing back to the skin (no `PropertyChanged` after a load in any of the three
  skins), so opening the Appearance tab does not count as an edit: checked off-screen with
  `C:\Temp\next-player\skin-save-question\round1\scripts\probe-dirty.ps1 -Bin <copy of bin\Debug>` (app-load, real
  `SkinEditorStyle`).
- Effect graph points in Black and white: `Outline` disc of `BackgroundBrush` behind the ring when point and graph
  colours are alike (`PointControlTemplate`).
- Settings, tab "Voice control": template in `VoiceControlLibrary/Skins/VoiceConfiguration.xaml`. "Allow voice control"
  is per environment (off in every user's settings here, inside the `EnvironmentSelector`); "Feedback channel" and
  "Feedback voice" are general settings in the rows above that frame; the command list is global and stays enabled. Off-screen
  render of the tab with a `FakeVoice : IVoiceConfiguration` registered in `$PreLoad` (VoiceConfigBinding captures its
  source while the dictionary is parsed): `C:\Temp\next-player\voice-tab\round1\scripts\render-voice.ps1` (lists every
  text's foreground). Grey text in a settings tab = `DisabledTextBrush` from `MainTextStyle`'s `IsEnabled` trigger.
- Transport "Pause" button: `PauseButtonImage` (two bars), tool tip "Pause playback"; transport bar render:
  `C:\Temp\next-player\voice-tab\round1\scripts\render-transport.ps1`.
- Capitals sit low in a text line: Segoe UI leaves 0.064 em more room above them than below the baseline.
  `ToggleButtonTextStyle` (`Skins/Texts.xaml`) shifts the text by `CapsCentringConverter` (font family metrics:
  line spacing, baseline, caps height); `ToggleTextButtonStyle` uses it through `ToggleTextContentTemplate`, the skin
  editor's B / I directly. WPF snaps glyphs to whole pixels vertically: a shift under a pixel may not change the render.

- Skin editor preview column: `FontEditorControl.Preview` (content, 7th column `SharedSizeGroup="Preview"` of
  `FontEditorTemplate`, margin 4), per row a `res:CustomizableGrid` with `SkinPreviewGridStyle` (8 columns of 17:
  W N S G P C B D) holding `ContentControl` tiles 16 x 20 (`SkinPreview<Text|Bar|PlayedBar|Image|Round|Square>TileStyle`;
  Background = surface, Foreground = colour drawn, D tiles `IsEnabled="False"`); legend grid above the first group
  box with the same shared columns and margin 8,0,11,0 (group box margin 2/5 + its 6 DIP columns).
  `CustomizableGrid` binds every child's `Margin` to its `Padding` on Loaded: never rely on a tile's own margin.
  Fits on one line at 480 DIP (600 px at 125 %); at 450 four labels wrap. 64 tiles.
- Colour pop-up: `ColorEditorControl.OnApplyTemplate` finds the toolkit's `PART_ColorPickerPalettePopup` in the picker
  (`PART_ColorPicker` in `ColorEditorTemplate`), moves its tab control into a `DockPanel` with an "OK" / "Cancel" row
  (`ColorPopupButtonRowTemplate`, `NextPlayer/Skins/ColorPickerControl.xaml`, data context the editor); Cancel and Esc
  (`PreviewKeyDown` on the panel) put back the colour of `Popup.Opened`; closing by `SetCurrentValue(IsOpen)` keeps
  the popup's binding to the toggle. Taking over the toolkit template instead: `XamlWriter` dump is 856 lines and
  loses bindings.
- Colour pop-up in the skin (`ColorPickerStyle`, `Skins/ColorPickerControl.xaml`), no toolkit template taken over:
  picker properties `DropDownBackground`, `DropDownBorderBrush`, `TabBackground`/`TabForeground`,
  `HeaderBackground`/`HeaderForeground`, `Foreground` (the ColorCanvas labels, hex text and number fields
  TemplateBind to it); implicit styles in `Style.Resources` reach every control whose style the toolkit leaves open
  (`DependencyPropertyHelper.GetValueSource(..., StyleProperty)` = `Default`): `TabControl`, `ColorPickerTabItem`
  (only `BorderBrush`: its template is set in the picker's), the R G B A `Slider`s (own `ColorSliderTemplate`: the
  Aero2 slider brushes are private keys), `ByteUpDown` (`ColorUpDownTemplate`: a framed `TextBox` only, the 44 DIP
  column has no room for spin buttons; no `PART_Spinner` is fine). Toolkit theme keys are public
  (`Xceed.Wpf.Toolkit.Themes.ResourceKeys.ControlNormalBorderKey` etc.) and `SystemColors.GrayTextBrushKey` (canvas
  without a colour) can be redefined there. `<StaticResource x:Key="{x:Static ...}">` aliases fail at run time
  ("Missing key value on StaticResourceHolder"): use `SolidColorBrush` with `{res:SkinColorBinding ...}`. Out of
  reach: the hex field and its inline style, the hue slider, the grey frames of the colour area and the selected
  colour, the selected tab's `#ACACAC` inner frame.
- Off-screen render of the pop-up with the real dictionaries: `C:\Temp\next-player\picker-skin\scripts\render-picker.ps1`
  (`ColorEditorControl` with `ColorEditorStyle`, the popup's `Child` rendered without opening it, both tabs, every
  skin, element tree with brushes; `MaxDropDownWidth` 250). Toolkit theme templates resolve there (app-load's
  `AssemblyResolve`); a bare PowerShell without it gets no template. Never `Window.Show()` for a dump: it takes the
  foreground.
- UI Automation of the pop-up: it is a `Popup` HWND of the process, not under any window element; find it among the
  visible windows (`FromHandle`, class `Popup`, holding `PART_HexadecimalTextBox`; tool tips are `Popup`s too). R G B
  A fields are `PART_TextBox` (ValuePattern works, colour applies at once). Open by `TogglePattern.Toggle` on the
  swatch `PART_ColorPickerToggleButton`; with `StaysOpen=False` it closed again after about 1 s once the settings
  window was no longer the foreground window (user at the machine): act within that second. Esc: `SetFocus` on a
  field, then `PostMessage` WM_KEYDOWN 0x1B to the settings window. Scripts:
  `C:\Users\mniki\AppData\Local\Temp\claude\s\490695772643\scratchpad\run-cancel.ps1` and `picker-lib.ps1` (scratch,
  may be gone).
- Output level bar of the physical channel window: `LevelBarControl` (parts `PART_Track`, `PART_Level`, `PART_Hold`;
  the hold mark is right-aligned in `PART_Hold`) + `LevelBarBallistics` (dB, 20 dB/s fall, 1.5 s hold, read-out;
  tested in `LevelBarBallisticsTest`), driven by the window's 30 Hz `DispatcherTimer` over `OutputLevelReader`.
  Two figures since the user's choice (group "Output level" first, device as a thin bar in a lane, player bar
  `PlayIndicatorBrush`, device `MainTextBrush`): a second ballistics `DeviceOutputLevel`, control DPs `DeviceLevel`,
  `HasDeviceLevel` (lane collapsed, control keeps 21 DIP), `IsDeviceFullScale`, part `PART_Device`; legend is a
  `WrapPanel` (both parts need about 205 DIP: one line at 250, two at the minimum 200); tool tip switched on
  `LevelReader.DeviceSource`; `AutomationProperties.ItemStatus` = `OutputLevelStatus` ("Player -9 dB; device -15 dB",
  `LevelBarBallistics.FormatStatus`). Number ids `OutputLevelText`, `DeviceLevelText`.
- Clip warning of that bar: DP `IsClipped` (bound to `LevelReader.IsClipped`, live with a 1.5 s hold) shows only
  `ClipMark` (the user found the frame too heavy): an 8 DIP post in `AttentionBrush` in the outer 21 DIP grid, margin
  0,-2,0,0 (2 DIP above the box down to the control's bottom), left border 2 DIP of `BackgroundBrush`. `AttentionBrush`
  is the error colour of every skin (red; white in Black and white, where it equals `PlayIndicatorBrush`): there the
  height and the gap tell the post from the 4 DIP full-scale hold marks (a 6 DIP post with a 1 DIP gap did not). It
  covers the top ~2 dB of the scale while clipped. Prototypes of four variants: `C:\Temp\next-player\ui-batch\
  round1\clip-proto\` (`sheet-bw.png`). Tool tip: clipped `DataTrigger` + one `MultiDataTrigger` per device source,
  after the source triggers. Tests `LevelBarControlTest` (parses the skin file with a `MainTextStyle` stub). Renders,
  every skin, clipped and not, pixel compare: `C:\Temp\next-player\output-mixer\round5\scripts\render-clip.ps1 -Bin
  -Out [-Override loose.xaml] [-NoClipped]`, `make-sheet.ps1` (zoom crops), `realsize-sheet.ps1`.
- Off-screen render of a whole window that has `x:Class`: parse the window's XAML from source with `x:Class`, `Icon`
  and the `RelativeSource AncestorType=Window` data contexts removed, take its `Content` out of the (never shown)
  window into a copy of the frame and give it a fake data context (C# class with the window's and the model's
  properties, real helper objects): `C:\Temp\next-player\level-bar\round2\scripts\render-window.ps1`. In `Add-Type`
  reference WindowsBase by `[Windows.DependencyObject].Assembly.Location`, not by name.
- "Test channel" is a `ToggleButton` with a command: `TogglePattern.Toggle` flips the look only and plays nothing; a
  posted Space (SetFocus first) runs the command. The default endpoint here is muted at volume 0 (read with
  `IAudioEndpointVolume`, never set; scratch `endpoint-volume.ps1`), and the device meter reads the test tone at
  0 dB anyway.
- `-Copy` runs keep their own `user.config`: a changed setting default (settings window width) shows only in a fresh
  copy settings file.
- Settings tabs off-screen: `C:\Temp\next-player\position-editor-fields\round5\scripts\render-settings.ps1 -Bin <copy>
  -Out <dir> [-Xaml <SettingsWindow.xaml>]` cuts the playlist tab's rows and the audio tab's number rows out of the
  window XAML, binds `ConfigBinding`s to a fake `CurrentEnvironment` (a path the fake `IConfiguration` lacks goes to
  `CurrentEnvironment.<path>`; a get-only fake property under a TwoWay binding throws, so literal values replace
  those), renders three skins with the box unchecked and checked and lists texts, tool tips, limits, enabled states.
- PowerPoint refresh (`UseUpdateTimer`, `PowerPointUpdateInterval`, `AppConfiguration` DPs): one row, check box
  "Refresh the shown slide" left (`*` column, title wraps when narrow), "Interval", field (1 to 60), unit "min"; text,
  field and unit disabled while unchecked. An interval of 0 would make the `System.Timers.Timer` throw in
  `PlayerActionPowerPoint.Start`. A one-word text in a squeezed `*` column with `TextWrapping="Wrap"` breaks inside the
  word ("Interva / l"): give the `*` column to the long text.
- Settings rows (user's choice, 6 DIP between rows): `SettingRowMargin` (`Thickness` 0,3, `Skins/Texts.xaml`) is the one
  value; `SettingRowStyle` (TargetType `FrameworkElement`, for Grid / DockPanel rows) and `CheckBoxWithTextStyle` use it
  (StaticResource works: Texts.xaml is merged before CheckBox.xaml); the voice combos take it as a DynamicResource. All
  settings check boxes are `CheckBoxWithTextStyle`; one inside a row Grid gets `Margin="0"`.
- Number row of a settings tab or editor: Grid `*` / Auto / Auto, label `LabelForTextBoxStyle` + `TextWrapping="Wrap"`,
  field `VerticalAlignment="Center"` with `AutomationProperties.Name` "... in milliseconds", unit
  `<ContentControl Style="{DynamicResource NumberUnitStyle}" Content="ms"/>` (`Skins/NumericUpDown.xaml`: a hidden "min"
  sizes the cell, so every field ends at content width - 25.3 DIP on every tab). Within a tab the rows share their
  value and unit columns (`Grid.IsSharedSizeScope` on the tab's `StackPanel`, groups `PlaylistValue` / `PlaylistUnit`,
  `AudioValue` / `AudioUnit`), so fields of different widths and combos line up on both edges; a unit-less row keeps
  an empty `NumberUnitStyle` cell. A shared size group cannot span tabs: the TabControl keeps only the selected tab's
  content in the tree. Off-screen `IsVisible` is always False: filter by
  `Visibility`. Render of every tab (TabControl cut from the window XAML, channel tables as placeholders, fake voice
  configuration, skin editor by template), plus the channel / link editor's Delay rows, with rows, gaps, fields, units
  and scroll extents: `C:\Temp\next-player\position-editor-fields\round8\scripts\render-tabs.ps1` (`-Override` a loose
  dictionary for styles not built yet, `-RowMargin` replaces `ROWMARGIN` in it).
- Former trick (not used any more), title left, box right without a new template: the whole-row `CheckBox` (`CheckBoxStyle`) with
  `FlowDirection="RightToLeft"` and `HorizontalContentAlignment="Right"` (= physical left); the title stays the content
  (click toggles, UIA name from it) and the X glyph is symmetric, so the mirror does not show. `Margin` stays in the
  parent's (LTR) terms: right margin 20 = the spin buttons of a number field (16.8 + borders - 1 overlap = 19.8 DIP at
  125 %), so the box stands over the number, right edges flush, for one and two digits (field 37 / 41.2 DIP, number
  box 17.2 / 21.4, check box 17.7 at the default font). Cost of the trick: a wrapped title is right-aligned (ragged
  left) and trailing punctuation would jump to the left; for more than one row use a real style in `Skins/CheckBox.xaml`.
  Inside an `EnvironmentSelector` (`Padding="2,4"`) the same column needs margin 18. Renders: scripts
  `C:\Temp\next-player\position-editor-fields\round6\scripts\render-alternatives.ps1` (alignments, hit test of the
  title, UIA name) and `render-consistency.ps1` (all settings check boxes in the value column). Rect-Of with a
  transformed (0,0) point gives the wrong side for mirrored elements: use `TransformBounds`.
- Settings tab content width: window 480 x 600 DIP (default, no `MinWidth`) - frame 10 - tab border and padding 6 = 464 DIP;
  client 470 x 565. Playlist, audio (without channels), voice tabs fit with room; the appearance tab scrolls.
  Check box and number field on one row (`Grid` Auto / * / Auto: title, interval text wrapping right-aligned, field
  `VerticalAlignment="Center"`, else it stretches with a wrapped neighbour): one line from 292 DIP of content; the
  audio tab's "Blend of a start or a manual change [ms]" already touches its field at 280. Sheet of variants in three
  skins: `C:\Temp\next-player\position-editor-fields\round7\scripts\render-oneline.ps1` (fragments per panel with
  unique `x:Name`s, so `ElementName` works in one parse; literal `IsChecked`, no fake environment needed).

## Position editor (AudioPositionEditorWindow)

- Right column: an `Auto` grid column holding one `ScrollViewer` (`ScrollViewerAutoStyle`, horizontal `Auto`) around a
  `StackPanel` with `Grid.IsSharedSizeScope`; the outputs list has no scroll of its own (an outer scroll gives it
  infinite height, so a nested one never scrolls). Shared groups: `Name` (labels and output names only), `Field`
  (every field: the single field of a `CoordinateEditorControl` row and X, Y, Z of `OutputCoordinateTemplate` and of
  the header grid, 3 DIP apart), `Unit` ("m" in every output row, not bound to the row's `IsEnabled`, so it does not
  dim with a disabled name; empty in the header, whose X / Y / Z carry the direction and "in metres" as tool tips).
  Single fields sit under Z; all right
  edges line up with or without the scrollbar (it is outside all rows). Natural width of the column 296.5 + 18 bar
  = 315 DIP in all three skins; window `MinWidth` 480 (views 150), default 600 x 650 (`My.Settings`, three files).
- Star columns in an `Auto`-sized or horizontally scrolling parent behave as `Auto` in measure and share the extra
  room in arrange: the info mark column (`*`, between label and field) is as wide as the mark in measure and takes
  the rest in arrange.
- A row's info mark (`NoteMark`, `PopupNoteButton`) is as high as the field (`Height` bound to `Field.ActualHeight`,
  margin 4,1,0,1 = the field's 0,1 from `BaseUpDownStyle`; padding 3,5 keeps the image 16 DIP; with `Height` Auto
  the image grew to its natural size): the pop-up opens at the mark's bottom = the field's bottom.
  `PopupNoteButtonStyle` makes the note the tool tip: a long note becomes a one-line tool tip as wide as the screen
  (WPF tool tips do not wrap), so the mark takes the row's `ToolTip` (template trigger: the note when the row has
  none).
- Mouse wheel: the editor's fields use `MouseWheelActiveTrigger` `FocusedMouseOver`; a wheel event raised on an
  unfocused field's `PART_TextBox` scrolls the column and leaves the value (checked off-screen with `RaiseEvent`).
  Off-screen `IsMouseOver` is false, so the `MouseOver` trigger cannot be judged that way.
- Number fields (`UpDownTemplate`, `NumericUpDown.xaml`): the text box keeps `TextBoxStyle`'s frame, the spinner
  (docked right, drawn first) has a -1 left margin so the frames share one edge and the text box's focus frame is
  whole; `BaseUpDownStyle` margin 0,1 keeps stacked fields apart. The text of a disabled field was already
  `DisabledTextBrush` (the text box's own trigger); the template's `Foreground` reaches only the spin buttons.
- `ScrollViewerControlTemplate`'s `Corner` rectangle (stroked, 0 x 0 without bars) drew a dot at the lower right of
  every text box: hidden unless both bars are shown.
- Spinner: `ClipValueToMinMax` (typed 25 becomes the maximum; without it the text reverted), `DefaultValue` bound one
  way to `Value` with `DisplayDefaultValueOnEmptyText` (empty text shows the value again; without it the field stayed
  empty while the model kept its value). Checked off-screen only: `PlayerTests` has no reference to
  `Xceed.Wpf.Toolkit`, so the DLL is not in the test bin and any XAML with `xctk:` fails to parse in a test. A test
  of the template, ready but out of the tree (reaches the field by `DependencyPropertyDescriptor.FromName`):
  `C:\Temp\next-player\position-editor-fields\round1\CoordinateEditorControlTest.vb`; it needs the package reference
  in `PlayerTests` (Steve).
- Off-screen render of the whole window: `C:\Temp\next-player\position-editor-fields\round2\scripts\render-editor.ps1
  -Bin <copy> -Out <dir> [-Xaml <window xaml>] [-Override 'a.xaml,b.xaml'] [-Sizes '590x615,470x615'] [-Outputs 8]
  [-Spinner]` (round4 copy `C:\Temp\next-player\position-editor-fields\round4\scripts\render-editor.ps1` adds
  `-DisabledIndex <n>`, the output texts with `IsEnabled` and foreground, every "m" span; at 590 x 615 the outputs are
  below the fold, a 590 x 800 render shows all 8) (client sizes = window - 10 x 35; rects of labels, marks, fields,
  units, headers; header-to-field
  centre offsets; field right edges and widths; scroll extents; typing and wheel tests). `-Override` lays loose copies
  of skin dictionaries over the compiled ones (later merged dictionaries win; `clr-namespace:NextPlayer` gets
  `;assembly=NextPlayer`): a layout can be tried without a build, then the prototypes become the hand-over (diff
  against the tracked file). Lists for `powershell.exe -File` go as one comma-separated string. Number fields of the
  other windows: `render-spinners.ps1` beside it (enabled, focused by `FocusManager.SetFocusedElement` in a focus
  scope, disabled, read-only). Move the window's `Resources` to the host with its content: the application's
  `CoordinateUpDownStyle` is a `DoubleUpDown` style, the window's own a `SingleUpDown` one ("TargetType does not
  match"). `AudioPhysicalChannel`'s constructor needs an `IAudioOutputInterface` type in `InterfaceMapper`: use a
  fake output class.
- Output names never widen the shared `Name` column: an empty `Border x:Name="NameCell"` in the name cell gives the
  column's width, the name's `MaxWidth` is bound to its `ActualWidth` (starts at 0, settles at the labels' 92.8 DIP
  after one layout), `CharacterEllipsis`, tool tip "Channel {0}: {1}" with `ShowOnDisabled`. A capped `MaxWidth`
  constant would widen the column past the labels. Collapsing the expanders above keeps the labels' last measured width
  in the group (checked off-screen: `render-editor.ps1 -Collapse`, round5 copy, also prints each name's tool tip).
- The division view (combo "Channel to show the room division", `AudioPositionEditorControl.ShowDivision`) draws the
  triangulating layouters, which 3D playback no longer uses (Backlog).


## Desktop, captures, scripts

- Locked desktop (`LogonUI` running): WPF presents no new frame; UI Automation, rectangles and state changes still
  work. Screenshots that are right anyway, pop-ups and flyouts laid in, crops, skin loading, a playlist copy beside a
  junction to the sound files: skill `player-screenshots` (`shot-lib.ps1`).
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
- A row's UI Automation name starts with the action type (`PanningAutomation 'Pan left to right'`,
  `Effect 'Bounce'`), except a file row: name and file name run together (`Flute music350495__...mp3`).
- Clicks cannot be faked: `WM_MOUSEMOVE` / `WM_LBUTTONDOWN` / `WM_LBUTTONUP` posted or sent to the main window did
  not move a waveform even while playing (WPF's mouse handling ignores them). `PlayPositionControl` has no automation
  peer, so a seek in a run needs the real mouse; check the gate off-screen instead (`offscreen-style-check`,
  `trigger-check.ps1`). The copy's main window sits at 0,0, client = screen coordinates.
- The log rotates: the current file is the highest-numbered `C:\Temp\NextPlayer_00N.log`; `NextPlayer.log` may be old.
- Other sessions may edit the tree while I work (audio, manual and wording files changed during this task): check
  `git status` before reporting and name only my own files.

## Skin colours after the streamlining

- 37 colours. `SkinConfiguration.Load` is forgiving (returns the ignored attribute names); every colour field has
  DarkSkin's value as initializer; the seven later colours (`TimelineColor`, `DelayReferenceColor`,
  `EffectTargetColor`, `SwitchColor`, `MarkButtonColor`, `SecondaryButtonFrameColor` <- `ActionButtonFrameColor`,
  `PlayingTextColor` <- `ActiveTextColor`) take the colour drawn in their place before when a file lacks them
  (`SetLaterColors`). No editor row shows a read-only square or B / I pair any more (user's decision: a linked
  colour becomes its own; read-only B / I are hidden, the texts keep their fixed font). Button text font:
  `ButtonTextStyle` is fixed Bold with `MainFontStyle` (base of `ToggleButtonTextStyle` too); round buttons carry
  text only as the parallel digits, square secondary buttons only images, text buttons (`RectButtonStyle`: OK,
  Cancel, settings and export windows) text.
- Secondary (square / text) button frame: `RectButtonFrameBrush` (`RectButtonStyle` and all styles based on it: square
  image buttons, mark buttons, "Test channel"); round buttons, the add flyout and its rows keep `ButtonFrameBrush`.
  Playing row title: `PlayingTextBrush` (`PlaylistTextStyle` `IsPlaying` trigger); `ActiveTextBrush` stays for active
  rows, the caret and `AudioPositionEditorControl` (code reads `ActiveTextColor`).
- Before/after renders and a pixel compare of two folders of PNGs:
  `C:\Temp\next-player\skin-streamline\round4\scripts\render-round4.ps1` (`-Split` sets the round-4 colours to red /
  green) and `compare-png.ps1 -A <dir> -B <dir>` (LockBits, count and bounding box of differing pixels). `GraphicsFrameColor` is kept but `DesignerSerializationVisibility.Hidden` (not
  saved, not drawn, no brush). A new colour: property + initializer + `SetLaterColors` if old files need a look, the
  three `.tps`, a brush in `Colors.xaml`, a row in the skin editor.
- Inks (rule 4): `ContrastingInkConverter` (values fill, text, back; "Round" judges the round gradient's mean) in
  `Colors.xaml` brushes `*InkBrush` (MultiBinding of `<res:SkinBinding Path="Skin.X" Mode="OneWay"/>`).
- Flat switch (`ToggleSettingButtonTemplate`): frame = `BorderBrush` (the group brush), image draws in its own pen
  (the images use the group brushes), on = filled with `BorderBrush`, content masked in `Foreground` (the ink).
  Group styles `TimelineSwitchStyle`, `DelayReferenceSwitchStyle`, `EffectTargetSwitchStyle`; text switches
  (`ToggleTextButtonStyle`) draw their text in `BorderBrush`, so a local content template must bind that, not
  `Foreground`. Raised toggle (`ToggleRectButtonTemplate`): on = `ToggleLook.LitBackground`, content in the
  toggle's `Background`.
- Rule 3 (next / selected row): `PlaylistItem.IsNextItem` / `IsSelectedItem` are inherited attached properties set
  by the container style; `MainTextStyle`, `PlaylistTextStyle`, the inactive parallel button and `RowIconInkStyle`
  (a rectangle masked by a `VisualBrush` of a transparent-back icon box) react to them. Trigger on them with
  `<Trigger Property="res:PlaylistItem.IsNextItem">`: a `DataTrigger` with the binding path
  `(res:PlaylistItem.IsNextItem)` stayed unresolved off-screen (the path keeps the prefix as text; it worked only
  after some other XAML with the `res` prefix had been parsed), the plain trigger compiles and works.
- Off-screen sheet of rows (fake data context with the real enums), switches, mark buttons, parallel buttons and the
  skin editor in the three skins: `C:\Temp\next-player\skin-streamline\round3\scripts\render-round3.ps1`. The
  editor's `SkinEditorStyle` binds `DataContext` TwoWay to `IConfiguration.Skin`, which the skill's `FakeConfig`
  cannot set: render with `SkinEditorTemplate` and `Skin` set directly. Real controls in a render need
  `Command = $null` and local `Visibility`/`IsEnabled`/`Content` where their style binds them to an action.
- The skin editor's preview is a horizontal row of samples per colour row, real controls where a control shows the
  combination (switches, lit toggles, mark buttons, parallel buttons), wrapped in a `Border` with the tool tip
  (`SkinPreviewControlTileStyle`) and `IsHitTestVisible="False"` on the control.


## Files and checks

- A long block of a tracked XAML file (the skin editor template, 500 lines) is replaced best by a scratch script:
  probe write access, `.bak`, check anchor lines, splice, write with the original BOM and CRLF, count bare LF.

- The Write tool creates files without BOM and with LF: convert new files to UTF-8 with BOM and CRLF with a
  scratch script, then check every touched file for BOM and bare LF.
- New skin dictionary: `Page` in `NextPlayer.vbproj` and a `ResourceDictionary` line in `Application.xaml` (order
  matters only for `StaticResource`, e.g. `BasedOn`). New control: `Compile` in `WpfResources.vbproj`;
  automation providers need the `UIAutomationProvider` and `UIAutomationTypes` references (present now).
- A player running from `bin\Debug` (the user's) locks `NextPlayer.exe`: the build compiles but fails on the copy
  (MSB3027); the fresh exe is in `NextPlayer\obj\Debug`. Leave the player alone and report it.
- `rm -rf` of a relative path is refused by a safety check: write renders into new folders instead of deleting.
- `player.ps1` keeps one player for all agents; when `status` shows one I did not start, work from the build and
  the XAML. XAML errors of resources and triggers show only at run time, not in the build.

## Flyout buttons

- `WpfResources/Controls/FlyoutButton.vb` (MustInherit) holds what every flyout button shares: `PART_Popup` with
  custom placement (`GetFlyoutPlace`), `IsFlyoutOpen` / `FlyoutBoundary`, pointer versus keyboard mode (`OpenFlyout
  (byKeyboard)`), the window's `PreviewKeyDown` / `PreviewMouseDown` (handledEventsToo), closing after a click inside
  (`ClosesAfterClick(part)`), focus given back after a pointer open. `AddFlyoutButton` and `RecentPlaylistsButton`
  override `OnFlyoutOpenChanged`, `OnFlyoutOpened`, `OnFlyoutKeyDown`. `UIElement.RaiseEvent` without `Me.` is the VB
  keyword: write `[RaiseEvent](New RoutedEventArgs(...))`.
- Recent playlists: `RecentPlaylistsButton` ("Load a playlist", `Skins/RecentPlaylistsButton.xaml`) with
  `RecentPlaylistRow`s (`Skins/RecentPlaylistRow.xaml`; parts `PART_Row` spanning the texts, `PART_Pin`,
  `PART_Remove`; `CursorColumn` 0 / 1 / 2, `HasCursor`). Cursor rules are shared functions over an `isEnabled(row,
  column)` delegate (`MoveCursor`, `GetInitialCursor`, `GetNearestCursor`), tested with layout strings
  (`RecentPlaylistsFlyoutTest`). A keyboard press runs the part's command directly (`RoutedCommand.Execute(param,
  part)`): `ToggleButtonAutomationPeer` and `Toggle()` do not execute `Command`.
- `SquareImageButtonStyle` applies `Padding` twice (button template and `ImageButtonContentTemplate`): a 32 high button
  with Padding 8 shows no image; Padding 4 gives a 16 DIP cross. An `Image` with `Width="{Binding ActualHeight,
  RelativeSource={RelativeSource Self}}"` stays 0 wide: bind to a container's height instead.
- Off-screen render of a popup's content: take `PART_Popup.Child` out of the popup (`$popup.Child = $null`) and host it
  in a grid with `CommandBinding`s for the commands (else every row renders disabled). PowerShell 5.1 has no generic
  method call syntax (`F[T](x)`): walk the visual tree by hand. Script:
  `C:\Temp\next-player\recent-playlists\round3\scripts\render-flyout.ps1` (`-Override` loose dictionaries to try a
  template without a build, `-Tag` file suffix; prints pin / remove state per row; a path with "Locked" gets a pin
  that cannot execute). Off-screen `IsMouseOver` is false: hover looks are judged through the cursor (same setters).
- Pin switch = plain flat switch (`ToggleImageSettingButtonStyle`): off framed in `SwitchBrush` at full strength, on
  filled; never fade an off switch (the user read the faint pin as disabled). Remove beside it stays the raised
  secondary button (balanced in Dark, Light, Black and white; Rainbow's purple secondary buttons are louder everywhere).
- Pin order (Claus's model, `RecentPlaylist.PinnedAt` UTC, XML attribute `PinnedAt` via `StoredPinnedAt` +
  `ShouldSerializeStoredPinnedAt`; `IsPinned` kept as an attribute, setting it = `UnknownPinTime` for old files;
  `RecentPlaylists.TimeUnknownPins` gives those synthetic ticks on the next write).
- Build while the user's player runs from `NextPlayer\bin\Debug`: build the test projects with
  `-p:OutDir=<temp folder>\` (only copy errors otherwise; compile is fine), then copy the folder under an ignored
  folder inside the repo (`PlayerTests\bin\<name>`) before running vstest: the skin-parsing tests look for
  `NextPlayer.sln` above the test folder (70 fail from `C:\Temp`). Delete the copy afterwards.
- An empty `packages` folder (seen 2026-12-29) fails the build with "missing NuGet packages": restore with
  `MSBuild NextPlayer.sln -t:restore -p:RestorePackagesConfig=true`.
- Building beside the user's player: a scratch worktree (`git worktree add --detach`, a junction `packages` -> the
  repo's, restore once), the changed and new files mirrored into it after `checkout -f` of HEAD, then its own
  `player.ps1 build` / `test` (scratchpad `wt-ui.ps1`, from Claus's `wt-run.ps1`). Removing it: `rmdir` the junction
  FIRST (`git worktree remove --force` through a junction empties the real `packages`), then the worktree; check 99
  folders in `C:\Dev\next-player\packages`.
- Splitting one file's changes over several commits: build the staged version (blobs are LF, `core.autocrlf` true;
  keep the BOM, no final newline in the `.vbproj`s), `git hash-object -w --no-filters`, `git update-index --cacheinfo
  100644,<hash>,<path>`. Pass array parameters to such a script in process (`& $script -Without @(...)`): `pwsh -File`
  hands `'a','b'` over as one string.

## Add bar, load button, main window parts

- The add bar is one `AddFlyoutButton` `AddItemButton` ("Add playlist item", `AddItemButtonImage` plus drawn with
  `RoundButtonImageRoundPen`; template an `Ellipse` with stroke 2 and a centred 16 DIP image, 36 x 36 like the
  `RoundImageButtonStyle` neighbours). Its flyout: six `AddFlyoutRow`s in one `StackPanel`, groups separated by
  `Border`s in `AddFlyoutSeparatorStyle` (1 DIP `FrameBrush`); `GetRows` returns only rows, so the cursor skips them.
- "Load a playlist" (`RecentPlaylistsButton`) is square again (no arrow, no `Width` setter: `SquareImageButtonStyle`
  binds the width to the height); its first row is "Browse..." (`LoadFromFileItem`).
- Playlist clock row: a star / Auto / star grid keeps the clock centred whatever the side columns hold;
  `ClippedOutputsMark` sits right in column 2 (hidden by a style trigger on `Tag` Nothing / `Tag.Count` 0; `Tag` is
  the `ConfigBinding` of `OutputHosts.ClippedOutputs`). At the right pane's minimum (375) the side column has ~95 DIP:
  the text wraps (`TextWrapping` + `CharacterEllipsis`, `MaxHeight` bound to the clock's `ActualHeight`, so the row
  never grows) and the short text joins number and description by a no-break space.
- Renders (Windows PowerShell -STA, `-Bin` a copy of the build output): `C:\Temp\next-player\ui-batch\scripts\`
  `render-main-parts.ps1` (cuts named parts out of `PlayerWindow.xaml`: tool bar, add bar and its flyout, the
  recent flyout, the clock row with 0/1/3/5 clipped outputs at 375 and 600; prints positions: the clock must not
  move), `render-link-window.ps1` (compiled `ChannelLinkEditorWindow`, its `Content` moved into a border whose
  `DataContext` is the window), `render-file-format.ps1`, `render-balance-ends.ps1` (thumb halves and dots per
  value; render wide enough for Width + margins, else the render itself clips the ends).
- Balance thumb: `PositionedRangeBase.IndicatorInset` (BalanceControl: `ThumbHalfWidth` 3) keeps the thumb's centre
  3 DIP inside both ends; `GetIndicatorWidth` / `GetRelativePosition` map value and pointer, `GetMarkOffsets(..., inset)`
  puts the channel dots under the thumb centres.
- Link window: `LogicalChannel` / `PhysicalChannel` DPs come from `ShowLinkEditorCommandArgs` (the cell finds the
  logical channel through its `ChannelEditorControlBase.LogicalChannels`); text by `ChannelTextConverter.Format`.
  Link cell tool tip: `ChannelLinkToolTipConverter` over the cell's `DataContext` (logical channel), the cells list's
  `DataContext` (physical channel: the cells stand in the physical rows), its `Link` and its `IsMouseOver` (refresh on
  every hover).


## Channel tables (Settings, Audio output / Text output)

- Layout: logical rows on top, the physical table in the `EnvironmentSelector` frame; every row grid has column 0
  `SharedSizeGroup="LinkLanes" Tag="Links"`: in a physical row it holds the cells (`LinkCellListStyle`, one per logical
  channel, square to the row), in the logical rows and the logical header it is empty, in the physical header a bare
  `Border` (the lane area). `ChannelLinkLanes` (laid over the template, not hit-testable) draws one lane per logical
  row over that `Border`: lane k at left + (k + 0.5) * width / n, which matches the cells because both get the grid's
  2 DIP padding margin. "+" of each table stands in the header's number column.
- Hiding columns: `CustomizableGrid.HiddenColumnTags` (inherited attached, set on the editor from `ShowLinks` /
  `ShowDevices`): a tagged column gets Min/MaxWidth 0 and no shared size group, its cells `Visibility.Hidden`
  (`SetCurrentValue`). Hidden, not Collapsed: Grid still measures cells of Auto columns with infinite width, so their
  `DesiredSize` gives the width the column would need (tested in `ChannelViewRulesTest`).
- Fit rule (`ChannelViewRules`, `ChannelTableWidths`; the editor's `LayoutUpdated` while loaded): required = Auto
  columns' widest `DesiredSize` + star columns' `MinWidth` (grid measured equal to the sum in renders). Available:
  NOT the grid's or the editor's `ActualWidth` (an element too wide for its slot is arranged at its unclipped desired
  width) but the ancestor `ScrollViewer.ViewportWidth` minus the header's left offset in `PART_ScrollContentPresenter`
  and the right margins / border paddings up the tree; without a scroll viewer `LayoutInformation.GetLayoutSlot`.
  `SetCurrentValue` keeps the `SettingBinding`s (`AudioOutputShowLinks` / `AudioOutputShowDevices`) and writes them.
- A `ToggleButton` driven by UI Automation (`TogglePattern.Toggle`, the smoke scripts) only runs `OnToggle`: no
  click, no `Command`. A OneWay `IsChecked` plus a command breaks there (the switch shows pressed, the property stays).
  Bind `IsChecked` TwoWay to the state and put the rule in the property's change callback; a TwoWay source update
  keeps the source's own setting binding. Off-screen the same path: invoke the non-public `OnToggle` by reflection
  (tests `ChannelEditor_AutomationToggle_*`, `TestChannelEditor`).
- A `ContentPresenter`'s own `DataContext` is its `Content`: bindings on the presenter itself (`ContentTemplate`,
  `Content`) need `RelativeSource TemplatedParent` (the header rendered "(Collection)" without it).
- Off-screen with Loaded / LayoutUpdated: host the element in a never-shown `HwndSource` (`WindowStyle` WS_POPUP,
  `SizeToContent = WidthAndHeight` - the parameters' Width is in device pixels, a root wider than the window is clipped
  in the render) and pump `Dispatcher.Invoke(..., ApplicationIdle)`; `IsLoaded` and `IsVisible` are then true.
  Script: `C:\Temp\next-player\channel-link-matrix\round5\scripts\render-editor.ps1 -Bin <copy> -Out <dir> [-Probe]`
  (real data: `InterfaceMapper.SetType` for `IAudioOutputInterface` / `ITextOutputInterface` first, links via
  `Links.CreateNewLink` + `PrepareLinks`; `-Probe` hosts it in a ScrollViewer and dumps column widths). PowerShell:
  shared members only through the type (`[AudioPhysicalChannel]::AudioInterfaceTypeList`), and `$logical` /
  `$Logical` are one variable.
- A TabControl takes the tab's content out of the tree on every tab change and puts it back laid out BEFORE `Loaded`:
  a control that starts following `LayoutUpdated` in `Loaded` gets no pass after that (nor on the first load when the
  tree settles in one pass) and must run its handler once in `Loaded` (`ChannelLinkLanes`, `ChannelEditorControlBase`;
  the lines vanished after any tab change, a resize made on another tab left the table cut). Off-screen repro with a
  real TabControl, steps `A`/`T`/`V`/`P` (tabs), `W<n>` (width), `D`/`L` (switch toggles), `E` (new storage), lanes'
  `mPositions` and `VisualTreeHelper.GetDrawing` per step: `C:\Temp\next-player\channel-link-matrix\round9\scripts\
  tab-switch.ps1 -Bin -Out -Orders 'A-T-V-A,...'`. Test `ChannelLinkLanes_TakenOutOfTreeAndBack_Drawn` (HwndSource
  WS_POPUP in a unit test, `GetDrawing` as the evidence). Live: `round9\scripts\live-order.ps1` (switches links on
  first: smoke S2 leaves the copy with links off).
- Stand-in of an empty physical description: a not hit-testable grid behind the `TextBox` (transparent background),
  `PlaceholderTextStyle` (skin entry "Placeholder text"), shown by a `MultiDataTrigger` on the box's `Text` = "" and
  not `IsKeyboardFocused`, hidden while `AudioInterface.DeviceDisplayName` is Nothing.


## Playlist load time, waveforms

- Timing of a load: the `Playlist load: <moment> after N ms; ...` lines (`NextPlayer/Diagnostics/PlaylistLoadTiming.vb`,
  moments `rows shown`, `commands enabled`, `UI idle`, `waveforms done`, `background work done`). The log of a copy
  player is the highest-numbered `C:\Temp\NextPlayer_0NN.log`, shared with the user's player: match the playlist path.
- Test playlists: `.claude/tests/ui/load/make-load-playlist.ps1` (`-Folder -Files -NetworkFiles -Seconds`; 72 rows,
  606 MB by default; `-Files 1 -NetworkFiles 0` gives the fixed start-up cost, 0.65 s). "Load saved.tpl" / "Load
  fresh.tpl" (with or without saved times, durations, true peaks). A heavy load peaks at about 1 GB now (2.9 GB with
  the old sample lists): check free memory first.
- `WaveformStorage.GetGeometry` runs once per row and per width change, about 3 per row in a load; anything slow in it
  multiplies (it asked the file time there: 7 s of 13.7 s). It must stay a cache lookup; the worker asks the time
  once per load (`FileTimes`). A computed waveform refreshes its rows through `WaveformTargets` (the converter
  registers each element), not by a global toggle.
- Dispatcher order for "after the rows are drawn": Loaded (6) runs after layout and render and before Input and the
  Background results; `EndPlaylistLoading` uses it. A Background post comes after every Background result queued before.
- Old vs new waveform drawing, pixel for pixel: `C:\Temp\next-player\load-time\round1\scripts\compare-pixels.ps1`
  (Windows PowerShell STA, a copy of `bin\Debug` as `-Bin`; reads 16-bit WAV itself: NAudio targets netstandard,
  which Add-Type of PowerShell 5.1 cannot reference). Renders `PathFigure`s as the rows do (Path, Stretch Fill).
- `player.ps1 shot` is black on a locked desktop: use `Save-FreshShot` of the `player-screenshots` skill.
- After the waveform change a row costs about 45 ms of UI time at a load (template creation and layout; the list is
  not virtualized). Not profiled; the VS collector (`Team Tools\DiagnosticsHub\Collector`) is the only profiler here.
