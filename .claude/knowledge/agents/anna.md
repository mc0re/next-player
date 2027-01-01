# Anna - notes about the UI of NexT Player

## Where things are

- Main window: `NextPlayer/Windows/PlayerWindow.xaml`. Left pane (min 288 px): tool bar, playlist, add / move /
  delete buttons - 8 round buttons of 36 px, the bar is full. Right pane (`MinWidth="375"`; window min 700 px):
  clock, "Now" / "Next" panels, transport bar, action editor, "Follow" check boxes, message list.
- Width at the window minimum with the own frame (`Skins/Window.xaml`: 1 px outline + 4 px inset per side):
  700 = 10 frame + 288 + 5 splitter + 375 + 22 spare; the default split of 310 for the left pane fits it exactly,
  which is why the right pane cannot grow. Design a bar under the playlist for 288 px.
- The add bar is a `DockPanel` (`AddBar`) in `PlayerWindow.xaml`, under the playlist: three `res:AddFlyoutButton`
  pills (54 x 36) with `res:AddFlyoutRow`s, then move up / down / remove. Controls in `WpfResources/Controls`
  (`AddFlyoutButton.vb` documents the flyout's pointer and keyboard rules), looks in `Skins/AddFlyoutButton.xaml`,
  `AddFlyoutRow.xaml`, `AddPlaceButton.xaml`. The playlist's title (`ItemHeaderStyle`) is in
  `PlaylistControlTemplate`.
- Transport bar: 6 round buttons at the left (36 px, "Next" 56 px) and 2 volume buttons at the right = 308 px;
  one more 36 px button still fits the right pane's minimum (375), two do not.
- Playlist row: `PlaylistItemFileTemplate` in `NextPlayer/Skins/PlaylistControl.xaml`. The "Now" and "Next" panels
  show the same template (`PlaylistTemplateSelector`): what a row shows, they show too. Row grid: status indicator
  (36 px: line type, delay type, volume bar - no free cell), parallel button, name over a 24 px waveform, duration
  over the playing position (mm:ss, visible only while `IsPlaying`; the cell is empty otherwise). The time column
  is a shared size group: wider content in one row widens all rows.
- Action editor: `PlayerActionFileTemplate` in `NextPlayer/Skins/PlayerActionControl.xaml`, expander "Playback
  control": file name, channel, volume, panning, "Start at" / "Stop by", the large waveform (takes the rest of the
  height), then position and remaining time as text.
- Buttons: `RoundImageButtonStyle` (transport, playlist), `SquareImageButtonStyle` (27 px, 22 px in the editor),
  `ToggleImageButtonStyle`, `ToggleImageSettingButtonStyle` in `Skins/Buttons.xaml`. Images are `DrawingImage`s in
  `Skins/Graphics.xaml` on a 100 x 100 grid; the pen decides the colour (`RoundButtonImage...Pen` for round
  buttons, `ActionButtonImagePen` for square ones, `PlaylistIconPen`, `IconOutlinePen`).
- A disabled button stays in place with a faded image and still shows its tool tip; buttons do not appear and
  disappear.

## Waveform and slider controls

- `PlayPositionControl`, `VolumeControl`, `BalanceControl` derive from `PositionedRangeBase`
  (`WpfResources/Controls`); one template, `PathSliderControlTemplate` (`Skins/PositionedRangeBase.xaml`), with a
  `TrackOverlay` and an `IndicatorOverlay` data template laid over the track.
- A left click or drag calls `ProgressValueChanged`, only when `IsIndicatorMoveable`. For a waveform that is
  `IsPlaying`: a click on a stopped or paused file does nothing but select the row. Paused counts as not playing.
- The row waveform is disabled altogether unless the environment setting "Allow click on the waveform in the playlist"
  (`IsPositionChangeEnabled`) is on; the editor waveform is always enabled.
- Right click (when moveable) sets `Value = DefaultValue`: 100 % volume, centre panning - the manual documents it.
  On a waveform it sets the control's value to 0 without seeking.
- The mouse is not captured: a drag ends when the pointer leaves the control. `MouseMove` is always marked handled.
- The mouse over the track shows `MouseOverToolTip` in a tool tip that follows the pointer (waveform: mm:ss).
- The transport and load / save command handlers of the window end with `SetPlaylistInFocus()`, so that the
  playlist keys keep working after a button press; a new command that the operator uses between cues should too.
- Colours of a waveform: track `GraphicsBrush`, played part `ProducerPlainBrush` (clipped from 0 to the position, so
  after a seek everything left of the position looks played), progress line 1 px in the same brush. A disabled
  waveform (playlist rows while clicks on rows are off, the default) plays in `GraphicsMarkBrush` instead: a mark on
  a waveform has to show on three colours (track, producer, graphics mark).

## Start and stop position

- Shown by `StartStopOverlayControl` (`Skins/PlayPositionControl.xaml`): two 1 px `GridSplitter`s
  (`WaveSplitterStyle`, `GraphicsMarkBrush`) dragged in from the ends of the waveform, and two dimmers over the
  skipped audio (row background at `SkippedAudioBgOpacity`, 0.5). The splitters are hidden when the control is
  disabled (row waveform without the click setting).
- The editor has "Start at" / "Stop by" text fields (mm:ss.fff), visible only when the value is not zero. There is
  no button and no "set from current position".
- `StopPosition` counts from the end of the file. A stopped file rests at `StartPosition`; a paused one keeps its
  position.
- The row ("Start and stop positions as text" in `PlayerActionFileTemplate`), measured at 100 % on the real styles:
  "Start at" 42.1 + 4, "Stop by" 44.8 + 4, "Stop" 26.8 + 4, a `mm:ss.fff` box 63.1 x 19.7 (about 17 more with hours);
  the row needs 221 and is 19.7 high. Its `SharedSizeGroup`s have no scope in the editor and act as `Auto`. With
  neither value set the row is not there; it appears (and the waveform shrinks by its height) at the first drag.
- Room inside "Playback control": 454 at a window of 800 (the test runs), 353 at the minimum of 700 - which is what a
  new installation opens with (the stored default width, 680, is below `MinWidth`) - and 336 when the editor shows
  its scroll bar (system width, 17). The expander adds 20 to its content's width.
- The fields' format `{0:mm\:ss\.fff}` drops the hours: 01:10:00 shows as "10:00.000" and an edit of the field then
  stores ten minutes (`TimeSpanFormatConverter`; without a parameter it adds the hours by itself). Harmless for a
  start position, not for a stop counted from the start of a long file.
- Stop kinds (from start / length / from end), sketch `C:\Temp\next-player\stop-kind\round1\` (`overview.png`,
  `overview-125.png`, `rows.png`, `skins.png`, `icons.png`, `icons-zoom-small.png`, `icons-zoom-large.png`): label
  "Stop", three flat image switches, the time box. Sizes with a precedent each: `Height` 32 / `Padding` 5 = frame
  30, image 20 (every image switch); 28 / 4 = frame 26 (the X / Y / Z text switch); 24 / 3 = frame 22, image 16 (the
  editor's small square buttons, which also stand beside a time box in the bottom line). A setting toggle of height
  H takes H + 2, its frame is H - 2. Groups 102 / 90 / 78, the row needs 308 / 296 / 284 and is 34 / 30 / 26 high;
  a label that opens a three-row list instead needs 231 to 236 and no height. All fit 336. Recommended: frame 22.
- Images for the kinds, judged at 16 to 20 px: `DelayAfterStartImage` and `DelayBeforeEndImage` (bar and arrow:
  counted from the start, counted back from the end - the same meaning as in the delay type group) with a plain
  two-headed arrow between them (`M 0,0 H 100 M 30,-30 L 0,0 L 30,30 M 70,-30 L 100,0 L 70,30`) are three distinct
  shapes. Failed: a two-headed arrow between two bars (a blob), an arrow from bar to bar (too close to the first
  image), a line between two bars (the letter H), a frame with a solid part (a toggle or a battery).

## Commands, keys, voice

- Routed commands: declared in `Skins/Commands.xaml`, bound in `PlayerWindow.xaml`, handled in
  `PlayerWindow.xaml.vb`. Editor buttons pass the shown action (`CommandParameter="{Binding}"`), but only
  `ReplaceFileCommandExecuted` reads `args.Parameter`; the volume, panning and start / stop handlers take
  `Playlist.SelectedItem`. `GetSelectedItem(Of T)(obj)` falls back to the action in the editor when `obj` is not
  a `T`. With "Follow" checked the editor may show another action than the selected one.
- Manual starts: Next (Space, X, media key), Again (Z), Enter / double click / "Play this", a parallel's digit key
  or round button; all through `IAudioManager.Play(item, type)` or `Restart`. Triggers and cross-fades use the
  other path.
- Keys live in `ItemsPresenter.InputBindings` of `PlaylistControl.xaml` and work while the playlist has the focus.
  Taken: Space, X, Z, S, D, R, Enter, Delete, Ctrl+Up, Ctrl+Down, `.`, `;`, 0-9, Shift+0-9. Window level: Ctrl+O,
  Ctrl+S, MediaNextTrack, MediaPlayPause, MediaStop. Taken by the "play from here" mark: Ctrl+M (set; a bare
  M was judged too easy to hit during a show), Shift+M (remove), Ctrl+Shift+M (remove all).
- Free and reserved: `,` (`OemComma`) for "add panning effect". `PlaylistControl.TextInputHandler`
  (`WpfResources/Controls`) turns typed characters into key events for those bindings: space, Enter, `.`, `,`, `+`,
  `-`, letters and digits; `+` and `-` are mapped but bound to nothing; any other character logs a key error.
  `;` is bound as `OemSemicolon` (the US position) and has no case there: on a Danish layout (`;` = Shift+comma)
  it probably does nothing but log (read, not tried).
- Adding: `Add...CommandExecuted` in `PlayerWindow.xaml.vb` can always execute (also during playback), insert
  before the selected row (at the end without a selection), select the new row and leave the focus on the pressed
  button (no `SetPlaylistInFocus`; Space then presses the button again). Other ways in: files dropped from Explorer
  (`PlaylistControl.DropHandler`; a dropped text becomes a comment; Ctrl+drag copies a row), allowed by the
  environment setting "Allow drag-and-drop in the playlist" (`IsEditEnabled`, default on), which does not lock the
  buttons.
- All six add commands go through one helper, `AddItemToList(idx, act)` (insert at `idx`, append when negative,
  select): one rule for every type, also for buttons, keys and voice. "Before the selection, then select the new
  row" makes a series come out in reverse. `AddFilesToPlaylist` raises its index after every file even from -1:
  several files with nothing selected land as "first at the end, the rest from the top" (read, not run).
- A drop is placed by the half of the row under the pointer (`IsDraggingOverTop` / `IsDraggingOverBottom`, a 2 px
  mark in `DragPositionBrush` = `ActionButtonPlainBrush` that takes layout height; `IsDraggingToEnd` draws the same
  line under the last row). The playlist is a `ListBox` with single selection.
- The voice control starts a routed command by its name with no parameter or an index (`CommandParameterTypes`:
  none, parallel index, item index): a choice among fixed values needs one command per value.
- A modifier on a punctuation key is not layout-safe: `;` is Shift+comma on Danish and German keyboards.
- `player.ps1 invoke <text>` matches tool tip, name or automation id exactly, in every window of the process,
  and needs the invoke pattern: a `ToggleButton` is not found, a `Button` and a leaf `MenuItem` are. `Invoke-Ui` of
  `tests/ui/smoke-lib.ps1` looks for `Button`s inside one window. An image button needs a tool tip, an element with
  image and text an `AutomationProperties.Name`.
- Voice phrases: `Common/Voice commands/CommandList.vb` (groups, description, default phrase, `Confirm` flag).
  Reserved by the same design: "Mark here", "Remove mark", "Remove all marks".
- `IMessageLog.LogCommandExecuted` ("Playing <name>.", "Volume 0.80.") is spoken only. Text in the message list
  comes from the `Log...Error` / `LogTriggerMessage` members (written and spoken); `ClearLog` writes
  "--- <reason>" and does not clear. Identical consecutive lines are written once.
- A change of a property marked `<XmlIgnore>` does not make the playlist "modified"; `Clone` (copy of an action)
  copies only the saved properties.

## Effects (volume, panning)

- Classes (`PlayerActions/Data models`): `PlayerActionAutomation` (base), `PlayerActionEffect` = the volume effect
  (its file is `PlayerActionVolumeAutomation.vb`), `PlayerActionPanningAutomation`. A new volume effect is
  `New PlayerActionEffect(GeneratedVolumeAutomationTypes.FadeOut)`. `EffectOperationTypes`: `Bypass`, `Assign`,
  `Multiply` (on the target's own value, ignores previous effects), `ChainMultiply` (after previous effects; the
  default of the base class, so of a volume effect - the panning class sets `Assign` in its constructor). For the
  panning effect "multiply" means "add" (an offset). The members are written into the `.tpl`: never rename them.
- Operation buttons: `Skins/EffectTypeControl.xaml`, one template per effect, four `RadioButton`s each with an
  `AutomationProperties.Name` (scripts: `Find-Ui -Name ... -Type 'RadioButton'`; `player.ps1 invoke` does not find
  them). Built: `=`, `*`, `**`, bypass and `=`, `+`, `++`, bypass (Set / Multiply / Chain multiply, Set / Shift /
  Chain shift). The user wants one pair for both editors on the word "apply": round 3 proposes "Apply" (one solid
  layer) and "Chain apply" (a layer over the edge of a second one), the arithmetic only in the tool tip. The names
  are also printed by `Reports/Reports/ReportPlayerAction.GetOperationName` (tested in `ReportPlayerActionTest`).
- Row A of the panning editor at the pane's minimum: operations, 8, the 2D / 3D switch, the targets leave 0.8 DIP at
  125 % scaling, where a margin of 1 is rounded to one pixel (a setting toggle then takes 33.6, not 34). By the XAML
  the row needs 356.5 against about 353: at 100 % the switch and the targets probably touch (computed, not run).
  Nothing more fits into that row.
- The hint "Targets using ... are not moved by this effect." (`PlayerActionControl.xaml`, shown while
  `HasUnaffectedTargets`) takes 22 to 40 px from the graph. Round 3: a warning mark in the expander's header line.
- Expander (`Skins/Expander.xaml`): the header is one `ToggleButton` over the whole line (circle icon in a 19 px
  column, then the header content, left-aligned) that fades as a whole under the pointer; `HeaderTemplate` can be
  set per expander. The line right of the title is free: the place for a mark that must cost no height.
- There is no warning or information image in `Graphics.xaml`: `FileErrorImage` is a cross in `ErrorPen`,
  `AboutImage` the question mark of the tool bar. `AttentionBrush` on the DarkSkin background is 3.7 : 1.
- The reports print enum values by `ToString` (`ReportDataMirror.CopyFields`): "Operation: ChainMultiply". A display
  text needs `AddPropertyMap` in `Reports/Reports/ReportPlayerAction.vb`; the `.rdlc` templates can stay.
- A saved voice configuration keeps its phrases: `AppConfiguration.CheckVoiceCommands` takes the default phrase of
  `CommandList.vb` only for a command that is not in the settings yet.
- `res:TypedTemplateSelector` matches the exact type, never a base class: a new action class needs its own entry in
  `PlaylistTemplateSelector` (rows, "Now", "Next"), `ActionTemplateSelector` (editor,
  `Skins/PlayerActionControl.xaml`), `VolumeBarSelector` (the bar of the status indicator,
  `Skins/ActionStatusIndicator.xaml`) and `EffectListTemplateSelector` (the small round buttons on file rows).
- Graph: `res:PointListEditor` (`WpfResources/Controls`, `Skins/PointListEditor.xaml`). Click on empty area adds a
  point that follows the pointer, drag moves, the drag ends when the pointer leaves (no capture), right click on a
  point removes it, and so does "Remove selected point" for the point pressed last. The tool tip follows while
  dragging; its format is the property `PointToolTipFormat` ({0} the time in ms as a number, {1} the value), set per
  style or template; `EffectGraphTest` asserts the texts. The value range is 0..1, or -1..1 with `MinimumY="-1"`.
  The row shows the curve with `res:PointListProgressVisualizer`, 14 px high; the editor graph is half as long again
  as the last point unless "Stop after" is checked (`NoDurationFactor="1.5"`).
- Editor widths: the room inside an expander is the right pane minus about 21.5 DIP (measured on a screenshot: pane
  476, content 454.4), so about 353 at the pane's `MinWidth="375"`. A `ToggleImageSettingButtonStyle` button takes 34
  (frame 30 x 30, image area 20 x 20: a wide image such as two signs side by side gets 2.1 px strokes, a square one
  3.3), a `ToggleTextButtonStyle` one 26, a `SquareImageButtonStyle` at `Height="22"` 24. The target group is 144.5
  wide. Row A of the panning editor is a left `StackPanel` and the right-aligned targets in one cell: when the pane
  is too narrow they overlap instead of wrapping.
- DarkSkin: the image of a pressed setting toggle (orange on the grey `FrameBrush` fill) has a contrast of 1.4; the
  pressed state is carried by the fill, a thin image is hard to read there.
- Precedents in the position editor (`Windows/AudioPositionEditorWindow.xaml`): the view switch "X-Y / Z-Y / X-Z" is
  three `RadioButton`s in `ToggleTextButtonStyle`; the directions are worded "In front (+Y)", "Behind (-Y)",
  "Above (+Z)", "Below (-Z)". The file's panning switch (`SoundPositionModeControl`) has the images
  `PositionPanningImage` and `PositionCoordinatesImage`.
- "Producer" in the UI and the manual is an audio file and nothing else (`ISoundProducer` is implemented by
  `PlayerActionFile` only): the effect targets, the delay reference "last started producer", "Follow ... Producer".
  The manual writes "sound producer" / "sound-producing action (currently file only)". Text and slide actions only
  share the producer colour of their parallel button; the skin editor's "Action types" are Producer / Effect /
  Comment.
- Designs: `C:\Temp\next-player\panning-effect\round1\panning-effect-design.md` (editor, row) and
  `round2\add-bar-design.md` (add bar with flyouts, option C accepted by the user);
  `C:\Temp\next-player\add-bar\round1\add-placement-design.md` (a sticky place for every add - before / after the
  selected action, at the end - as a fourth group button, a caption in the add flyouts, a mark in the list). The
  user's decisions are in `.claude/tasks/panning-effect.md`.
  `C:\Temp\next-player\effect-operations\round1\effect-operations-design.md`: the four operations of both effects
  (sign = own value, sign twice = chained; names Set / Multiply or Shift / Chain ... / Bypass); built, then
  superseded for buttons 2 and 3 by `round3\effect-operations-design-round3.md` (the "apply" pair, the hint mark).
  `C:\Temp\next-player\add-bar\round2\add-placement-design-round2.md`: the user's add model - three place buttons
  (cells of 36 x 40) on every flyout row, the default place drawn pressed, a place button adds and becomes the
  default, the comment gets a one-row flyout, flyouts 280 px wide, no place button on the bar.
- Decided by the user for the add bar: a place button adds and sets the default; a new installation starts with
  "after the selected action"; the first group needs a name and "producer" is out ("media" proposed).
- Words that are taken: "output" = channels and devices (settings tabs, position editor); "source" = where a sound
  comes from; "content(s)" = what the playlist holds; "Media Player" = the fallback audio library (a proper name);
  "cue" is not used anywhere - the player says "action".


## Pop-ups and lists

- The pop-ups of the player are the add flyouts (which copy this look) and the drop-down of the combo boxes
  (`Skins/ComboBox.xaml`): 1 px `FrameBrush` on
  `BackgroundBrush`, `SystemDropShadowChrome`; the highlighted item (`ComboBoxItemContainerStyle`) takes
  `SelectedBackgroundBrush`, a border of `SelectedFrameBrush` in the skin's `NextBorder` thickness (2 in all three
  skins) and `SelectedForegroundBrush` - the look of the selected playlist row. There is no `ContextMenu` or
  `MenuItem` style. Playlist rows have no hover look.
- Commands inside a list: `EnvironmentSelector` (`Settings/EnvironmentSelector.xaml`) puts `res:NamedCommand` items
  ("Make a copy", "Manage...") after a separator into a combo box. "..." (three dots) marks an item that opens a
  dialog.
- "Black and white": the selected colours are the background colours, so a selection or highlight shows only by
  its white border; a pressed round button is light grey (lightness -0.2 of white) instead of white.


## Skins and brushes

- Three skins in `NextPlayer/Resources/Skins/*.tps`; brushes in `WpfTemplates/Skins/Colors.xaml`. A new colour
  costs all three skins, `SkinConfiguration` and the skin editor; opacity constants (`MouseOverOpacity` 0.6,
  `DisabledElementOpacity` 0.6, `DisabledTextOpacity` 0.4, `SkippedAudioBgOpacity` 0.5, `ScrollThumbOpacity` 0.25)
  are plain resources in `Colors.xaml` and cost nothing.
- Meaning: `AttentionBrush` (red) = failure in the rows (failed file name, error cross), also the line type icons;
  `ButtonPlayingBackgroundBrush` (from the same colour) = a parallel button that is playing.
  `PlayIndicatorBrush` = the playing / next triangles, outlined with `ButtonTextBrush`. `GraphicsMarkBrush` = start
  and stop lines, and the played part of a disabled waveform. `NextBackground/Frame/ForegroundBrush` = the next row,
  `SelectedBackground/Frame/ForegroundBrush` = the selected row, `ManualStartBrush` = names of manual main actions,
  `ProducerPlainBrush` / `EffectPlainBrush` = file / automation, `FrameBrush` = separators and field borders.
- "Black and white" sets every colour to white on black: a design must work by shape, thickness and outline alone
  (an outline in `ButtonTextBrush`, black there, cuts a mark out of the white waveform). In "Rainbow" the played
  part of a waveform is black and `ButtonTextBrush` is light.
- DarkSkin values for mock-ups: background #282828, frame and graphics #8B8681, text #D3D3D3, selected #4D4B48
  with text #7CB0B8 and frame #D4D4D4, next #665437 with frame #EAFC56, producer and buttons #EF8316, play
  indicator #EAFC56, marks #FAF9F9, attention #FF0000, disabled text #808080 (Rainbow: #A3A3A3, lighter than a text
  at 0.6 opacity). Read the `.tps` files instead of trusting this line: the skins change.
- A `.tps` file is the XAML of `SkinConfiguration` (`WpfResources/Skins`), one attribute per colour.
  `SkinConfiguration.Load` reads it into a new object and copies every property: an attribute missing in an old
  file keeps the field initializer of its property (the colours have none, so transparent - a new colour needs
  one), and an attribute the player does not know fails the whole load ("Loading skin" box). Only the path is
  stored (`My.Settings.CurrentSkin`); DarkSkin is an embedded resource, the two other skins are content files and,
  says the manual, "more for demonstration purpose": weigh a finding in them accordingly.
- Skin editor: `SkinEditorTemplate` in `WpfTemplates/Skins/SkinEditorControl.xaml`, groups "General",
  "Headers", "Action types", "Playlist", "Action pane". A row is a `FontEditorControl`
  (`Description` = the label; `BackColor` / `FrameColor` / `ForeColor` with an edit mode each; optional bold and
  italic). The tool tip of a picker is built by the template ("Back: #AARRGGBB", "Frame: ...", "Text: ..."); a
  one-colour row uses `ForeColor` with `BackColorEditMode="Hide"`. The manual (6.3.7 "Appearance") lists no
  colours.
- Round button backgrounds are radial gradients made from one skin colour with
  `{res:SkinColorBinding <Colour>, ConverterParameter=<lightness change>}` (HSL lightness, stops 0 / 0.24 / 0.7 /
  0): a button in a new colour needs a brush in `Colors.xaml`, not a second skin colour.
- Lightness in DarkSkin: the waveform grey and the producer orange are both mid-light (contrast 1.3 with each
  other); only yellow, teal and white are brighter. A saturated colour on a waveform is told apart by hue and by
  its `ButtonTextBrush` edge, not by lightness; text in it needs relative luminance of 0.39 or more to reach 3:1 on
  the "next" row. In "Black and white" greys appear only through opacity (dimmers, disabled images); in "Rainbow"
  `ButtonTextBrush` is light peach and the skin's own button images have a contrast below 2.
- Mouse-over convention: the content of a button fades to `MouseOverOpacity`; there is no hover background brush.
- Pairs: only six skin entries are pairs (window, main buttons, secondary buttons, graphical elements, selected,
  next). Every other colour is a single swatch whose implied background is the window colour: a mark that must show
  on another surface (graph, played part, a button fill, a next / selected row) gets a disc or a fill of
  `BackgroundBrush`, or an edge in `ButtonTextBrush` (mark line, pennant, reference curves use a 3 px casing under
  a 1 px line). The points of the effect graphs carry a 12 px disc of `BackgroundBrush` in every skin.
- Gradients: every gradient brush of `Colors.xaml` is one skin colour plus fixed HSL lightness shifts (square
  button 0 / +0.4 / +0.1 / -0.2 at 0 / 0.1 / 0.22 / 1; pressed -0.2 / +0.2 / -0.1 / -0.4; round 0 / +0.24 / +0.7 /
  0). Black clips to a #666 band, white to flat; text on a square button has no single contrast (DarkSkin 1.0 to
  2.9, mean 1.3). A button in another base colour is a derived brush (no skin colour, no file change).
- Contrast by luminance in DarkSkin: orange on the grey square button 1.3, on a pressed toggle 1.4, on the slider
  track 1.4; teal on the graph 1.8; red on the graph 1.1 - all carried by hue. On the window colour everything is
  above 3.6. Black and white: graph, producer, effect, marks and attention are all white, so no progress shows
  anywhere (waveform, effect graph, volume level). Rainbow: button text (peach) on five fills, 1.3 on orange; no
  single violet works on window, graph and effect button at once.
- Nothing can be removed or renamed in `SkinConfiguration` without breaking saved skins; font sizes and `NextBorder`
  are in the file but not in the skin editor. `MouseOverOpacity` and `DisabledElementOpacity` are both 0.6.
- Skin editor geometry: 21 rows for the 31 colours; a row is 26 high, the fixed columns are three swatches and
  "B" / "I" of 26 each (130; hidden ones keep their place, the columns are shared size groups). The settings window
  opened 450 wide when this was measured (the default of `SettingsWindowWidth`, stored per computer, is 480 since
  the preview column; read `My Project/Settings.settings` before quoting it): content 397, so 267 for the label; the
  longest labels are 150 ("Secondary action buttons"), 138, 133, 130 and wrap when the room is less. The settings
  window and the channel windows are not modal (`Show`).
- The brushes of `Colors.xaml` follow the skin while it is edited (`SkinColorBinding`): anything drawn with them in
  the editor is a live preview for free. A selected row's name always takes the selected text colour (the last
  trigger of `PlaylistTextStyle`): manual, active and playing names appear on the window and the next row only.
- Colour pop-up: `xctk:ColorPicker` of toolkit 5.1.2 in `ColorEditorTemplate`, 250 x 307 under the swatch, right
  edges aligned; tabs "Standard" (only recent colours are on) and "Advanced". The colour applies while dragged;
  click outside keeps; Esc puts back the colour of the opening (`_initialColor` in `ColorPicker.OnKeyDown`, read
  with `ildasm /text /item=Xceed.Wpf.Toolkit.ColorPicker`, in the Windows SDK's "NETFX 4.8 Tools"). Buttons inside
  it need the pop-up's template. Its text inherits the window's light colour on a light background.
- A picker in a run: the swatches are the 31 elements with automation id `PART_ColorPickerToggleButton` in the
  "Settings" window (`TogglePattern`); the pop-up is a window of class `Popup` (`PART_RSlider` takes
  `RangeValuePattern.SetValue`). Put the value back and press "Set default skin" before closing.
- Physical channel window: `NextPlayer/Windows/AudioChannelEditorWindow.xaml`, title "Audio <n>", 250 x 278
  (`SizeToContent="Height"`, minimum width 200), opened by "Setup channel" in the list
  (`Settings/AudioOutputEditorControl.xaml`); expanders "General" and "Audio properties" (wedge of 14, the level
  panel of 40: caption line and `LevelBarControl`, "Delay (ms)", "Reverse phase"); content 240 wide, 216 inside a
  group, group frames 5 from the content edge; with both groups collapsed the window is 93 high. The list's
  rows have no spare width at 450. `OutputLevelReader` gives `PlayerPeak`, `DevicePeak`, `DeviceSource` (none,
  channel, whole device) and `HasDeviceLevel`; `LevelBarBallistics` turns a peak into positions, hold and read-out.
- Two figures on one level bar (`C:\Temp\next-player\level-bar\round1\design.md`: strip under the title bar, group
  of its own, above or under the wedge; recommended the strip with the device as a thin bar in a lane of the same
  box). Learned: a thin bar needs 1 px of window colour around it or it reads as a thick frame line; in DarkSkin the
  frame and "disabled text" are the same grey (1.10), so a grey mark in the box is lost; in "Black and white" two
  white bars are told apart by thickness and that gap; a mark that can be absent needs a shape for "absent" other
  than "zero" (no lane against an empty lane). A read-only display inside a group hides with the group and moves when
  a group above it is collapsed; outside the groups, at the top, it does neither.
- A level or progress that must read in every skin: `ActionButtonPlainBrush` in a box of `FrameBrush` on the window
  colour (5.57 / 5.57 / 21), not on the graph colour (1.36 / 1.19 / 1.00); a state that colour cannot carry in
  "Black and white" gets a shape (a wider mark).
- Design: `C:\Temp\next-player\skin-preview\round1\design.md` (preview column of the skin editor as a grid of eight
  fixed places W N S G P C B D, 64 tiles; "OK" / "Cancel" in the colour pop-up; output level bar under the wedge:
  dB scale -60..0, hold mark, captions "Output level (device)" / "(player)" / "not available"). Its
  `src\build.js` draws the skin editor, a channel window and a meter in HTML for the three skins straight from the
  `.tps` files (`render.sh <name> <w> <h> [scale]`).
- Review with all numbers and pictures: `C:\Temp\next-player\skin-colours\round1\skin-colours.md`; `src\contrast.js`
  there computes every drawn pair per skin from the `.tps` files (gradient means as `ColorsAlikeConverter`).
- Candidates of a control are best judged on the real styles: `offscreen-style-check\app-load.ps1`, then a real
  `Button` with the style and local values for what the candidate changes (`Background`, `BorderBrush`, a
  `DrawingImage` built from the live brushes), a skin value set on `$skin` after `Load-Skin`; render at 288 DPI and
  at 120 DPI (real size). Examples: `C:\Temp\next-player\skin-colours\round1\src\render-*.ps1`. Needs a copy of
  `bin\Debug`, no build.
- Per-environment safety switches exist ("Allow click on the waveform in the playlist", "Allow drag-and-drop in the
  playlist", `SettingsWindow.xaml`); the kinds of configuration are in `NextPlayer/Configuration/Readme.txt`.

## Working without the player

- The XAML is enough to draw a screen: sizes, margins and brushes are explicit in `NextPlayer/Skins/*.xaml`.
- Mock-up: one self-contained HTML file with inline SVG (a small script may generate the waveforms; no network),
  in `C:\Temp\next-player\<task>\round<N>\`, rendered to PNG with headless Chrome, then read the PNG to check it:
  `"/c/Program Files/Google/Chrome/Application/chrome.exe" --headless=new --disable-gpu --hide-scrollbars
  --window-size=1000,1500 --screenshot="C:\Temp\...\mockup.png" "file:///C:/Temp/.../mockup.html"` (one line, Git
  Bash). The window height cuts the page: raise it until the last caption is inside. The two "Missing value path"
  lines Chrome prints are harmless. Say in the mock-up that it is drawn from the XAML and is not a screenshot.
  Chrome sometimes does not exit after writing the PNG (it shares the user's profile): prefix `timeout 60` and add
  `--user-data-dir=<scratchpad>\chrome-profile`. For a close look render with `--force-device-scale-factor=2` into
  the scratchpad and crop with a few lines of `System.Drawing` (the Read tool scales a large picture down).
- The geometry of every button image is in `Skins/Graphics.xaml` (`PathGeometry Figures`, 100 x 100 grid, pen 20):
  paste it into an SVG `path` and scale by content size / 120 (the pen counts into the bounds).
- A generator exists, reuse it before drawing by hand: `C:\Temp\next-player\panning-effect\round2\src\` (`lib.js`:
  the three skins' colours, the images of `Graphics.xaml`, round / square / toggle buttons, check box, text box,
  expander, playlist rows, status indicator, effect graphs; `bar.js`: group button, flyout, the bottom of the left
  pane; `build.js <folder>` writes the pages, `render.sh <name> <width> <height>` renders one). `C:\Temp` is not
  kept for ever: if the folder is gone, the description here is what to rebuild.
  `C:\Temp\next-player\add-bar\round1\src\` is the newer copy: `place.js` adds group buttons of 48 px, a flyout
  with a caption line, a flyout of setting-toggle rows, the insertion mark and a pane with a selectable row;
  `render.sh` takes the scale as a fourth argument (1 = real size).
- A new button image is judged at real size first: draw the candidates in the button at 100 %, 125 % and enlarged
  (`glyphtest.js` there), render at scale 1, then crop and enlarge with nearest-neighbour `System.Drawing`. A plus
  over a plain line reads as the plus-minus sign; a framed row and a plus stay legible at 16 px with pen 20.
- A solid image: one `GeometryDrawing` with `Brush` and `Pen` of the same colour (round corners come from the pen).
  An open line in the same image needs a `GeometryDrawing` of its own with the pen only - a brush fills an open
  figure. A cut-out (an exclamation mark in a triangle) works with one filled drawing and no pen: `PathGeometry`
  fills even-odd. `ColorsAlikeConverter` (the inverted pressed image of "Black and white") reads every brush and
  pen of the group.
- What failed at real size: an arrow on a bar is "download" (and near "Next" and eject), a single chain link is a
  zero, two arrows are "fast forward", stairs and bars are "volume"; a flat diamond (a layer) is free. A faded
  image (the mouse-over convention) makes the hovered one of several small framed buttons the least visible: use a
  ring around it instead.
- Newer generators: `C:\Temp\next-player\effect-operations\round3\src\` (`glyphs.js`: images made of solid and
  stroked parts, `toggle()`, `measure()`; `render.sh <name> <w> <h> <scale> <folder under next-player>`) and
  `C:\Temp\next-player\add-bar\round2\src\rows.js` (flyout rows with place buttons, the bar of three group
  buttons, `pane()` returning the flyout's geometry for pointers and tool tips). `sed -i` on these scratch files is
  fine; never on the repository.
- A whole window with the real styles, without the player: `C:\Temp\next-player\level-bar\round1\src\`
  (`render-windows.ps1` dot-sources `app-load.ps1` of `offscreen-style-check`, loads `Xceed.Wpf.Toolkit.dll` for
  `xctk:`, builds the window as a XAML string - a copy of `SkinWindowTemplate` around real expanders, text box,
  check boxes, `VolumeControl` - and renders it per skin at 192 DPI; `suggestions.ps1` / `parts.ps1` hold the
  variants, `sheets.js` lays the PNGs out with captions, `render.sh` renders a sheet at scale 1). The render of the
  built window came out at the real size (250 x 278). Positions inside a bar are two star columns, so no width is
  computed. Pitfalls in Windows PowerShell: a function named `R` is the alias of `Invoke-History`;
  `[Math]::Min(1, x)` takes the integer overload (write `1.0`); `-File ... -Arg a,b,c` passes one string (split it);
  the first measure pass applies the templates, so measure again before taking the size; one Chrome render per Bash
  call (Chrome may wait out its `timeout`).
- Variants of one row or control at real size, with the real styles: `C:\Temp\next-player\stop-kind\round1\src\`
  (`render.ps1 -Bin <copy> -Out <cells>`: every variant is a XAML string parsed with `XamlReader.Parse` after
  `app-load.ps1` - real `RadioButton`s, text boxes, an `Expander` around a cut of the group, candidate
  `DrawingImage`s in the root's resources with `Pen="{DynamicResource PlaylistIconPen}"` -, one PNG per cell, skin
  and DPI (96 = 100 %, 120 = 125 %), `index.tsv` with the sizes and `metrics.tsv` with the rectangles of the named
  parts and the width the row's `Auto` columns need; `build.js` lays the cells out as sheets with captions, a
  pointer and a tool tip, real size or enlarged with `image-rendering: pixelated`; `render.sh <page> <width>`
  renders a sheet and cuts its empty bottom). Four skins and two DPIs of 143 cells take two minutes. Pitfalls:
  measure, lay out once, `InvalidateMeasure`, measure again before taking the size (the first desired height was 5
  short and cut the last line); give a toggle an explicit `Width` (its width is bound to its height); a pop-up is
  drawn as a `Canvas` child with a `themes:SystemDropShadowChrome` (`Canvas.Right` aligns it to a right edge). The
  copy of the build output for `-Bin`: `C:\Temp\next-player\run\Debug` (what `start -Copy` runs), copied again to
  the scratchpad - no build needed and nothing in the tree is locked.
- Real screenshots of every action editor and settings tab in the three skins:
  `C:\Temp\next-player\bw-toggles\round1\after\<skin>-NN-<screen>.png` (at 125 %). Look there before starting the
  player; a few lines of `System.Drawing` (`GetPixel` along one row, printing the colour runs) measure a frame or a
  gap to the pixel.
- To judge an image at its real size, render with `--force-device-scale-factor=1` and draw the control at 1, 1.25
  (`transform='scale(1.25)'`) and 4 times; `C:\Temp\next-player\effect-operations\round1\src\build.js` does it
  (`toggle()` there draws a setting toggle with its true measures; `settingToggle()` of `lib.js` is 2 px too big).
- Scale: the mock-ups are rendered at 2x (1 DIP = 2 image pixels); screenshots of the player on this machine are at
  125 % (875 px = 700 DIP). The Read tool shrinks a picture wider or higher than about 2000 px: keep a page at or
  below 1010 x 1100 CSS pixels, or crop the part to look at.
- The manual as plain text: `powershell.exe -STA -File .claude\skills\rtf-check\rtf-text.ps1 -Path
  NextPlayer\Resources\LocalHelp.rtf -Out <scratchpad>\manual.txt` (the `rtf-check` skill); section 3.3 lists the
  add bar and its keys.
- `node` is installed: contrast ratios (WCAG relative luminance) and hue distances for a colour proposal take a
  ten-line script; give the figures per skin in the spec.
- Manual text without Word: strip the RTF of `NextPlayer/Resources/LocalHelp.rtf` with a few regular expressions
  in a scratch script (it is 10 MB because of the pictures) and search the lines.


## Colour roles of the main window (streamlining)

- Design: `C:\Temp\next-player\skin-streamline\round1\design.md` (inventory by element, five rules, schemes A and
  B, values of the three skins, decisions); `contrast.md` beside it holds every element today / B / A.
- Who draws what, beyond the notes above: every square button's fill is the secondary pair, but its image may come
  from elsewhere - "Start" / "Stop" / "Set next" (`PlaySequenceControl.xaml`) use `PlayIndicatorBrush`, the mark's
  two buttons `PlayFromMarkBrush`, "Clear message log" (`ClearImage`) the pen of the playlist icons. An inactive
  parallel button is `RoundButtonInactiveTemplate`: ring and digit in the type colour on the row. Line type icons
  are `ExecutionTypePen` = `AttentionBrush`. The playing / next mark is drawn over the line type icon (same grid
  cell). `IconOutlinePen` has no thickness: on the 100 grid its outline is 0.16 px, i.e. not there.
- `DisabledTextBrush` has four uses (a `MainTextStyle` text in a disabled control, a disabled text box, the check
  mark of a disabled check box, the time of an unused mark); buttons, setting toggles, rows and number fields look
  disabled by other means. `FileErrorImage` and `ErrorPen` are unused: a failed file has no mark.
- Counted: 65 combinations of a colour as foreground on a kind of surface in the main window; 17 / 21 / 8 of 40
  kinds of element below 3 : 1 (DarkSkin / Rainbow / Black and white).
- For any colour X, the better of "window text on X" and "window colour on X" is at least the square root of the
  window pair's ratio (3.1 for 9.85): a fill without a pair can take its ink that way. Judge it against the mean
  of the gradient, not the flat colour (the round gradient goes up to +0.7 lightness: light text on a violet button
  is 2.2, dark is 4.5).
- A skin attribute can be retired without breaking files: keep the property, stop drawing and showing it. Removing
  the property makes old files fail; a missing attribute loads as transparent. A scheme that adds no attribute needs
  no migration at all - only the place where a colour is drawn changes.
- The user wants "Black and white" in two colours by intent (he set the mark white himself): state by inversion
  (the next item white with black text), by a ring (playing parallel button), by a triangle (failed file); a grey
  only for an area on an area (played part, level), and then the grey the skin has for disabled text.
- Generator for whole-window mock-ups with switchable colour rules: `...\skin-streamline\round1\src\` - `extract.js`
  reads every `DrawingImage` of `Graphics.xaml` into `images.json` (brush, pen, figures; WPF path data is valid SVG
  path data), `draw.js` `img(key, x, y, w, h, ink)` fits it at run time in the page (`getBBox` plus half the pen),
  `theme.js` answers "which colour here" per scheme (`T` today, `A`, `B`) from the `.tps` files, `build.js` draws the
  main window (13 rows in all states, panels, transport, file editor) and the skin editor; `contrast.js` writes the
  table. A render takes about 15 s: more than six in one Bash call run past the two-minute limit, start them in the
  background. `...\round2\src\` is the newer copy: scheme `C`, portrait pages per pane for a phone (the window drawn
  once and cut with a nested `<svg viewBox>`, 400 CSS px wide at 2x), a close-up sheet of the button kinds.
- Round 2 (`...\skin-streamline\round2\design.md`), after the user's answer to round 1: he found B "too much orange"
  (69 orange elements in the sketched DarkSkin window today, 81 in B, 55 in round 2) and wants groups of switches in
  colours of their own. The groups in the XAML: timeline = `SetParallelControl` (the UI says "timeline", the user
  "playback line"; same images in `ActionStatusIndicator`), delay reference = `DelayReferenceControl` (the user's
  "anchor"; same images as the reference icon of a row and the clock icon of `PlayerWindow`), effect targets =
  `EffectTargetControl`, the rest (start type, position mode, mute, effect operation, slide, scroll, axis) "other".
- The user's rules so far: a button that starts something is raised (gradient, gloss), a switch is flat; the buttons
  of a mark carry the mark's colour (he accepts a new back colour for that); a playing parallel file must be told
  from a playing parallel effect; more colours are fine when the editor groups them logically; less orange.
- A dark colour does not work as the fill of a round button: the round gradient (+0.24, +0.7 lightness) turns
  #403E3B into a mid grey, pink on it is 2.05. Square gradients keep a dark fill dark (4.41).
- Count before proposing "one colour for all symbols": a unifying rule can add colour where the user sees it most
  (B put the accent on line icons, mark buttons and filled switches).


## Position editor (right column)

- `Windows/AudioPositionEditorWindow.xaml`; the single-field rows are `Settings/CoordinateEditorControl.xaml`. One
  shared size scope with the groups `Name`, `Field`, `Unit`: label | star (info mark) | field | unit; the outputs
  table is name | star (min 8) | X 3 Y 3 Z | unit, so its Z column sits under the single fields.
- Measures (DIP, four short output names): column content 293.5; `Name` 92.8, set by the widest label ("Distance
  fall-off") or the widest output name; a field 49.4 (Auto: it grows with the widest value in any field, minimum
  37); `Unit` 18.5, set by "dB"; row pitch 28. The outputs table is always the widest row, so it sets the column's
  width; the views get what is left (153 at the minimum window width, client 470).
- An output name is not trimmed: a 160 DIP name makes the column 361 and the views 104 at the minimum width, and
  the info marks (placed after the shared `Name` column) move away from their labels.
- Units: the position editor writes the unit after the field ("m", "dB"); elsewhere the player has it in the label
  ("Delay (ms)" in the channel window and the outputs list). No settings table has a unit in a column header.
  Proposed in round 3 (`C:\Temp\next-player\position-editor-fields\round3\outputs-units.png`): headers "X", "Y",
  "Z" and "m" in the unit column of every output row; the table without the unit column would be 18.5 narrower but
  leaves the single fields 18.5 short of Z.
- Variants of this window with the real styles and no player: `...\position-editor-fields\round3\src\
  render-editor.ps1 -Bin <copy of bin\Debug> -Out <dir> -Xaml <scratch copy of the window XAML> -Sizes 470x680
  [-Outputs 8] [-LongNames]` (Windows PowerShell, `-STA`); it prints the rectangles of every label, field, unit and
  header to `metrics.txt`. A comparison sheet is an HTML page that crops those PNGs (`overflow: hidden` boxes),
  rendered with Chrome at scale 1.


## Tool bar, loading and saving a playlist

- Tool bar (`PlayerWindow.xaml`, the first row of the left pane): seven `SquareImageButtonStyle` buttons of 27
  (pitch 29) in three groups with star columns between - New, Load, Save / Print, Export / Settings, About: 203 of
  the pane's minimum of 288. The UI's word is "Load" ("Load a playlist", voice "Load list", Ctrl+O), not "Open".
- A playlist's name is its file name without the extension (`PlayerActionCollection.AfterLoad`); the folder is
  shown nowhere in the window. The manual: the playlist "is saved automatically upon any modification".
- Load asks first (`CanProceedWithReplacement`: `ContentModifiedWindow` "Playlist was modified." - "Save...",
  "Don't save", "Cancel"), then opens the file dialog. New never asks. Load, New and the recent playlists are
  disabled while `IsPlaylistLocked` (the show runs or a playlist is loading, `IsPlaylistLoading`); the loading also
  disables the other tool bar commands, the add bar and list edits, and shows the wait cursor from the press until
  the rows are shown. A failed load leaves an empty playlist (`LoadFromFile` returns `Nothing`, the property makes a
  new collection of it).
- `IAudioManager.IsActive` = playing or paused; `IsPlaying`, `IsManuallyPaused`, `IsSounding` beside it.
- A checked check box is drawn as a cross; there is no check mark image. The cross is also `ClearImage` ("Clear
  message log", a square button); "remove a row" in the add bar is a minus on a round button. A clock image exists
  and means "wall clock" (`DelayReferenceWallClockImage`). The warning triangle is `EffectTargetsWarningImage`
  (`AttentionBrush`, a cut-out, fills even-odd).
- The player does not style tool tips: they are the system's (light box, dark text).
- A voice command's `Confirm` flag is an echo of the phrase, not a question: nothing destructive can lean on it.
- Design: `C:\Temp\next-player\recent-playlists\round1\design.md` (recent playlists: a drop-down part of 14 beside
  "Load a playlist" with a flyout under the tool bar, rows of name and folder, the open playlist with a check mark,
  a missing file marked and kept, "remove" per row, locked during playback; alternatives: Load opens the flyout, a
  list on the empty playlist).
- Learned there: text at 0.6 opacity is fine on the window (4.6 in Dark) but not on the selected row (2.3): a
  highlighted row draws everything at full opacity, and a disabled row must not take the selected background
  (2.2). A tool tip in a mock-up covers the row below it: put the pointer on the last row.
- Generator of that design (the older ones under `add-bar` and `panning-effect` are gone): `...\round1\src\` -
  `extract.js` (images of `Graphics.xaml` to `images.json`), `lib.js` (`skin(key)` reads a `.tps`; square button,
  drop-down part, pill, round button, simplified playlist rows, system tool tip, pointer, numbered callouts; the
  page script fits the images and trims texts with the real width - `max` and `mode: 'path'` drop folders from
  the middle), `build.js` (tool bar variants, the left pane in a window, flyouts), `render.sh <name> <w> <h>`.
  Three renders in one Bash call take about a minute.


## A skin on a white window ("Light")

- Design: `C:\Temp\next-player\light-skin\round1\design.md`, `Light.tps` beside it (63 settings, the keys and
  format of `DarkSkin.tps`; a shipped file keeps `GraphicsFrameColor` although `Save` no longer writes it).
- Every ink the templates pick themselves (digit of an armed parallel button, image of a switch that is on, edge of
  the marks) is the window's text or back colour, whichever contrasts more (`ContrastingInkConverter`): the darkness
  of `MainTextColor` decides the contrast of the digits, not `ActionButtonTextColor`.
- Luminance budget on white: white, waveform grey, file colour and mark cannot all be 3 : 1 apart (the fourth
  level would be below black). What works: waveform grey at luminance 0.2 (3.9 on white, 3.2 on a row tint of
  0.82), the mark near black (4.5 on the grey; it is also the played part of a row while clicks are off, the
  default), the file and effect colours at the grey's luminance, told by hue as in DarkSkin.
- The fill of an armed parallel button has a window of luminance 0.22 to 0.24: below it the near-black digit drops
  under 4.5 on the dark end of the round gradient, above it the played part drops under 3 on the selected row. The
  row tints (next, selected) must stay above 0.8 for the waveform.
- Yellow cannot be a foreground on white (3 : 1 needs a mustard brown): the playing colour became green, so the
  delay reference moved from DarkSkin's green to violet. Rainbow already has green for playing: hues differ per
  skin, the grouping does not.
- Light raised buttons: the square gradient ends 0.2 darker (HSL) at the bottom; a coloured image needs 3 : 1
  there, so the mark colours must be dark (luminance 0.14 or less on a back of #F7F7F8). The light end of a button
  frame is the frame colour plus 0.2: a mid grey frame fails on white, a dark one passes.
- Fading to disabled (opacity 0.6 or 0.4) costs more on white than on dark: a disabled bold amber name is 2.9, a
  disabled number field (disabled text colour and 0.6 on top) 2.3.
- A lit square toggle draws its image in the button's own back gradient: on the light band of the lit fill (plus
  0.4 at 10 % from the top) the image is weakest; a darker lit colour fixes it.
- Round 2 (`...\light-skin\round2\design.md`, `Light.tps` there; four settings differ from the shipped file): the
  user ranks the row states next and playing above active ("active is just armed, available"). On white: the active
  name in normal weight and black (the filled parallel button says "armed", the pause mark "paused"), the playing
  name a mid green (#087F23, 5.2 on white and 3.4 away from the black names - a green at 7 : 1 reads as black), the
  next row a marker yellow at the luminance of the selected fill (#FFEB80, 0.82: the limit set by the waveform, file
  and effect colours at 3 : 1) in a dark amber frame.
- How a row name gets its look (`PlaylistTextStyle`, `NextPlayer/Skins/Texts.xaml`): manual colour, then active
  (`IsActiveParallel` = armed parallel, `IsActive` = started: playing or paused), then playing; on the next and the
  selected row the row's text colour replaces all of them; last, a manual item (not a parallel, with
  `UseSettingsForManual`) takes the manual weight and style in every state. So `ActiveFontWeight` and
  `PlayingFontWeight` reach parallels and timed items only, and the playing colour is drawn on the window only (list,
  "Now" panel, skin editor).
- `NextBorder` is also the frame thickness of the selected row and of the highlighted row of flyouts and drop-downs.
  The font switches of the skin editor know Normal / Bold and Normal / Italic only (another weight in a file is lost
  at the first edit). `ActiveTextColor` is also the caret of the text fields and the active channel in the position
  editor.
- A row that is next and selected shows the selected look only (the selection trigger comes last,
  `PlaylistControl.xaml`, `PlaylistItemContainerStyle`); "Select the next action in the playlist" produces it. Raised
  as a question in round 2, not decided.


## The real windows off-screen (no player)

- `C:\Temp\next-player\light-skin\src\` (Windows PowerShell 5.1, `-STA`, a copy of `bin\Debug` as `-Bin`):
  `render-main.ps1` parses `PlayerWindow.xaml` as loose XAML (the `Window` element becomes a `Grid`, command
  bindings, input bindings, event handler attributes and `local:CommandItemCollector` removed, the two
  `ConfigBinding` splits replaced by numbers, `xmlns:local` given `assembly=NextPlayer`) around real
  `PlayerActionFile` / `PlayerActionEffect` / `PlayerActionPanningAutomation` / comment / text objects in every
  state, and renders the whole window per skin: rows, "Now" / "Next", transport, the three editors, message list,
  an empty playlist. `render-settings.ps1` does the same for `SettingsWindow.xaml` (tabs "Playlist settings",
  "Audio output" without the channel list, "Appearance" with the skin editor); `render-controls.ps1` is a sheet of
  every button, switch, parallel button, field, level bar and text style in its states.
- What made it work: `IsPlaying` and `IsPaused` of an action and `Text`, `TriggerCount`, `NextTriggerName` of
  `MessageLogControl` have private setters (reflection); an effect needs `IEffectDurationConfiguration` registered;
  `PlaylistTextStyle` shows the manual colour only when the configuration's `CurrentActionCollection` is a real
  `PlayerActionCollection` (`UseSettingsForManual`); the waveform converter is bypassed by setting `TrackGeometry` on
  every `PlayPositionControl` after the first layout; without a `CommandBinding` per routed command of
  `Commands.xaml` every button is disabled (a `CanExecute` handler reading a shared list turns single ones off);
  the configuration fake needs every property a `ConfigBinding` names, with a setter (bindings are two-way).
- `measure-rendered.ps1`: contrast of a button's content on its fill as drawn - the control is rendered with and
  without content at 480 DPI, the pixels that differ (eroded by 2) are compared one by one; for an image with an
  edge in another colour only the pixels in the nominal colour count. `contrast.js <tps> [md]` lists every
  foreground on every background it is drawn on from the file; `histogram.ps1` names the dominant colours of a
  render by skin attribute; `sheet.ps1` lays pictures out with captions; `final.sh` regenerates everything.
- `render-rows.ps1` (same folder): the main window around a playlist with one row per state (idle timed / manual /
  parallel, armed, paused, playing of each kind, next, disabled, missing), rendered once with nothing selected and
  once with every row selected (`SelectionMode = 'Multiple'`, `SelectAll()` - the playlist is a `ListBox`); `-Click`
  for the played part in the file colour. `round2.sh` shows the calls and the sheets (two skins side by side take
  about two minutes). A skin variant is one line in `palette.js` and `node make-tps.js <variant> <out.tps>`.
- The scripts read `PlayerWindow.xaml` from the repository and the compiled styles from the `-Bin` copy: copy
  `NextPlayer\bin\Debug\*.dll, *.exe, *.config` afresh (`...\light-skin\bin2`) when the windows have changed since.
- Pitfalls: `Add-Type -ReferencedAssemblies` with the path of an `.exe` throws in the resolve handler of
  `app-load.ps1` (take the type by reflection from `$np`); `$script:x` inside `GetNewClosure()` is a copy (share a
  list object); a control whose width is bound to its height needs an explicit `Width` before the first measure;
  `python` here is the store stub - use `node`.


## Channel tables of the settings ("Audio output", "Text output")

- One template for both tabs: `Settings/ChannelEditorControlBase.xaml` (`ChannelEditorControlTemplate`: add button,
  logical header and rows, then the `EnvironmentSelector` around the logical "footer" - add-physical button and the
  row of physical numbers -, the physical header, rows and footer). The physical rows and their headers are per tab
  (`AudioOutputEditorControl.xaml`, `TextOutputEditorControl.xaml`). A change of the base shows in both tabs.
- The logical channels belong to the playlist (`PlaylistBinding AudioLogicalChannels`); the physical channels and
  the links belong to the environment (`ChannelStorage`). As built, the link cells stand in the physical rows (one
  per logical channel, left of the number), the lines run from the logical rows down to them; switches "Show links"
  (automation id `ShowLinksSwitch`) and "Show devices" (`ShowDevicesSwitch`) hide the lanes or the device columns, and "Setup
  channel" stays in every view (the user adjusts the volume there).
- A link cell is `res:ChannelLinkCell` (a `Button`, no tool tip while empty, no focus look): `LogicalChannel` is an
  inherited attached property, `PhysicalChannel` a plain one; cells are squares of the row height
  (`HorizontalSquareList`). The audio cell image comes from `AudioChannelLinkCellConverter` (one band per file
  channel count, most channels on top). The link window (`Windows/ChannelLinkEditorWindow.xaml`, 250 wide, title
  "Link l-p", not modal) gets the link and both channels: it shows the numbers with their descriptions.
- Measures (DIP, from a 125 % screenshot): row pitch 27, cell 26.4, "Ch #" 29, "Use" 27, a button slot 30 (26 x 25
  with margins), interface combo 84, "Out ch" 44; text box 19 high, combo 25. Fixed part of a physical row 274, the
  two star columns have minimums of 80 and 60: the physical table needs 414 and has no spare width at the default
  window; the logical table needs 196 plus 27 per output. The tabs have no horizontal scrolling: a table wider than
  the window is cut at the right (the delete buttons go first).
- Width rule of a link matrix: columns in the logical table cost nothing up to about 8 outputs; columns in the
  physical table cost 27 per logical channel from the first one, in every environment (the logical channels are the
  same in all of them, the outputs are not).
- Names turned 45 degrees over 27 px columns do not collide (19 between the base lines, 17.7 line height); 108 DIP
  of text need 88 of height and overhang 76 to the right - the two or three button columns take it.
- Lines from rows into columns cross unless the lane order follows the side: a zone at the left of the tables gives
  lanes 1..n from left to right without a crossing, a zone at the right would need them reversed.
- Marks in "Black and white": a fill under cells is invisible and a 2 px frame under 1 px cell frames too - draw the
  frame of a marked column over the cells, 1 px outside; add a bold name.
- Design: `C:\Temp\next-player\channel-link-matrix\round1\` (`today.png`, `option-a/b/c[-12|-skins].png`,
  `link-window.png`); generator in `src\` (`parts.js`: window chrome with tabs, check box, text box, combo, up-down,
  link cell, mark, slanted name; `editor.js`: the channel editor in the layouts T / A / B / C for any data;
  `build.js` prints the `render.sh` calls with the page sizes).
- Round 2 (`...\round2\`, `d-4/d-12.png`, `e-4/e-12/e-12-folded.png`, `link-window.png`; `src\editor2.js` layouts D
  and E, `build2.js`): the user chose C's drawn lines (4 to 6 logical channels, a wider default window is fine) but
  not its width. Where the link cells sit decides the width, not where the lines run: lines at the right or over
  the free space of the logical table leave the physical row at 418 + 27 per logical channel. What frees it is a
  second line or a second list: D = a read-only links section (cells, number, description, device, out ch as text)
  above today's table (+27 per output, +34 of height; 450 wide up to 8 logical channels), E = two lines per output
  with cells of 27 x 54 (line 2: interface, device, out ch under the description and the buttons; +27 per output,
  +18; 450 wide up to 6). Same height, so the choice is "listed twice" against "matrix twice as high".
- A read-only device summary that is trimmed loses its end first: keep the device channel in a column of its own.
  Lines drawn between separated cells of a column read as more grid in "Black and white" - make the cells as high
  as the block instead.
- Link window, decided by the user: labels "Logical" / "Physical" (label column about 60, about 27 characters of
  value at 250), standard text, 6 DIP more before "Enabled".
- Round 3 (`...\round3\`, `links-4/links-12.png`, `devices.png`, `both.png`, `switch.png`; `src\editor3.js` views
  `links` / `devices` / `both`, `viewSwitch()`): the user wants one line per physical channel in every state and
  proposed views instead of a second line: "Links" (cells and lines; interface, device, out ch and "Setup channel"
  hidden, the device as text "Headset 2"; 378 + text at six logical channels), "Devices" (today's table, 434, no
  lanes, both tables back at the left edge), "Both" (round 1's C, 434 + 27 per logical channel, 596 at six).
  He also wants the add buttons aligned with the header row: drawn directly above "Ch #" of their table in every
  view (they move with the table when the lanes indent it).
- A choice among views: three `RadioButton`s in `ToggleTextButtonStyle` (flat switch: 1 px frame and word in
  `SwitchBrush`, on = filled, word in `SwitchInkBrush`; 26 high). The style and `ToggleSettingButtonTemplate` make
  the button square (`Width` bound to the height, also on the template's `ContentBox`) and scale the text in a
  `Viewbox`: a word needs a variant with automatic width. `SwitchColor` is orange in Dark and Rainbow, white in
  "Black and white", grey in Light; the ink is the window's back colour except in Light.
- A switch that changes the layout sits where nothing moves it: right-aligned, not in the part the lanes shift.
  A view that needs more width than the window has is shown faded with a tool tip that says what to do; the window
  is never resized by the program (the switch would leave the pointer, the window could leave the screen).
- Real measures of the tab (screenshot `C:\Temp\next-player\output-mixer\round8\S2-settings-audio.png`, 480 DIP at
  125 %; they replace the round 1 figures above): tables = window - 18.4, and 18 less when the tab's vertical scroll
  bar shows (system width; with 6 logical and 8 outputs it is there at the default height 600); number column 31.2
  with "Ch #" (29 with a button instead), "Use" 26.8, interface 84, "Out ch" 45, a button column 31.2, a link cell
  26.4. Devices table 422 (window 441, 459 with the scroll bar); cells beside it + 26.4 per logical channel
  (window 547 / 600 for 4 / 6); a row of number, "Use", description, two buttons 202.
- Round 4 (`...\round4\design.md`, `tab-*.png`, `header.png`, `row.png`, `switches.png`, `icons.png`,
  `icons-zoom.png`, `pairs.png`; `src\editor4.js` takes a state `{ links, devices }`, `icons.js` holds image
  candidates as parts and `toggle()`, `zoom.ps1` enlarges the real-size strip pixel by pixel): the user's answer to
  round 3 - no device text while the device columns are hidden (the description is enough), "+" in the header row
  in place of "Ch #", two switches "Show links" / "Show devices" with images instead of three words. Proposed: both
  off allowed; no room for both = the switch that is off replaces the other, and devices go off when the room runs
  out later; switches laid over the right end of the physical header row (25 x 25, over the test and delete
  columns); chain and loudspeaker; an empty description shows the device name and channel faded and italic;
  default width 640; number tool tips "Physical channel 3: ASIO, <device>, output 3".
- Two toggles for three wanted states leave a fourth (both off) and a case the old "faded when it does not fit"
  cannot serve (the user must still get from one view to the other): let the off one replace the other instead.
- Images at 17 x 17 DIP (a 25 DIP switch with padding 4): two chain links at pen 14 hold at 100 % (a single one is a
  zero); a cabinet with two filled circles reads as a loudspeaker, a mains plug as a plug, a ring with three dots
  as a face; a bent line with a dot and an arrow reads as "return"; a flat box with dots as a cassette or "...".
  Taken in these rows: eye = "Test channel", wrench = "Setup channel", dots joined by lines = "Define channel
  locations", speaker cone = mute.
- A new output is created with the description "Audio device" ("Text output" for a text window): an empty
  description exists only when the user clears it. `ChannelTextConverter.Format` writes "number description",
  the number alone when empty. The output interfaces share `DeviceDisplayName` (the device name for display, not
  saved; Nothing when unknown).
- `ShowDelayReferenceIcons` is the precedent of a per-computer view setting (`My.Settings`, `local:SettingBinding`).
- In a mock-up page a crop of a window is a nested `<svg x y width height viewBox>` around the window's markup: it
  enlarges, cuts and makes thumbnails, and the fit and trim scripts still work inside it.


## Volume bar and "Set max volume"

- Editor line (`PlayerActionFileTemplate`): mute switch (30 x 30 in a 34 slot), `res:VolumeControl` (the rest of the
  width: 241 DIP at the pane's minimum, 325 in a 476 pane), `NumberEditor` (38 wide, "100%"), the round button (36).
  The bar is a wedge (`VolumeBackgroundGeometry`, 20 % high at 0, full at 100 %), drawn about 13 DIP high in a line
  of 30: 8 DIP of window colour above and below it are free. Its range is 0 to 100 % (`Maximum` 1); the volume
  itself has no upper limit (the number field, "Set max volume", volume up), and above 100 % the bar is just full.
- Row: the same control upright in the right column of the status indicator, 12 x 32 DIP, flat side at the left,
  full width at the top; it shows `EffectiveVolume` (effects included) and is hidden while muted. No room beside it.
- The panning line right below has the precedent of a mark on a bar: the orange handle of `BalanceControl`
  (`IndicatorOverlay`, taller than the bar). `TrackOverlay` is the place for a mark that does not move with the value.
- `MaxVolumeCommandExecuted` sets 1 / `WaveformStorage.GetMaxSample` on `Playlist.SelectedItem`, not on the action
  the button passes. Voice: "Volume maximum".
- "Clipped" by the clock: `ClippedOutputsMarkStyle` - `EffectTargetsWarningImage` (16), the outputs in
  `FailedTextStyle` (`AttentionBrush`, bold), a square clear button. The level bar's clip post is `AttentionBrush`
  set off by 2 DIP of window colour.
- A mark for "this file clips above x %" (`C:\Temp\next-player\max-volume-marker\round1\overview.png`, per skin
  `overview-<skin>.png`): four variants - notch through the bar, zone in the attention colour, number only, pointer
  under the bar plus number (recommended). Learned: a zone or a fill in `AttentionBrush` vanishes in "Black and
  white" (faded white on black is the track's grey); a mark on the window colour beside the bar reads in all four
  skins without a casing; a mark on the bar needs 1 px of window colour on each side. Most mastered music is over
  its limit at the default 100 %, so a warning in every row would mark most of a show: keep it to the editor.
- Generator: `...\max-volume-marker\round1\src\build.js` (reads the four `.tps`; pass 1 draws every control in
  pixels at 125 % into `strips-<skin>.html`, pass 2 `overview-<skin>.html` shows crops of the rendered strips PNG at
  real size and three times enlarged with `image-rendering: pixelated` - real-size and zoom in one picture without
  `zoom.ps1`), `render.sh <page> <w> <h> [out]`; the strips must be rendered at exactly the size `build.js` prints.
  The older generators under `C:\Temp\next-player` (panning-effect, add-bar, effect-operations, skin-streamline,
  light-skin, recent-playlists, level-bar, skin-colours, bw-toggles) are gone; `channel-link-matrix` and the
  `output-mixer` screenshots (`round13\S12-volume.png`: the file editor at 125 %) are still there.
