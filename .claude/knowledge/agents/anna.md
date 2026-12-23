# Anna - notes about the UI of NexT Player

## Where things are

- Main window: `NextPlayer/Windows/PlayerWindow.xaml`. Left pane (min 288 px): tool bar, playlist, add / move /
  delete buttons - 8 round buttons of 36 px, the bar is full. Right pane (min 358 px; window min 700 px): clock,
  "Now" / "Next" panels, transport bar, action editor, "Follow" check boxes, message list.
- Transport bar: 6 round buttons at the left (36 px, "Next" 56 px) and 2 volume buttons at the right = 308 px;
  one more 36 px button still fits the 358 px minimum, two do not.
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
- The row waveform is disabled altogether unless the environment setting "Allow click on progress bar in playlist"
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
- Voice phrases: `Common/Voice commands/CommandList.vb` (groups, description, default phrase, `Confirm` flag).
  Reserved by the same design: "Mark here", "Remove mark", "Remove all marks".
- `IMessageLog.LogCommandExecuted` ("Playing <name>.", "Volume 0.80.") is spoken only. Text in the message list
  comes from the `Log...Error` / `LogTriggerMessage` members (written and spoken); `ClearLog` writes
  "--- <reason>" and does not clear. Identical consecutive lines are written once.
- A change of a property marked `<XmlIgnore>` does not make the playlist "modified"; `Clone` (copy of an action)
  copies only the saved properties.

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
- DarkSkin values for mock-ups: background #282828, frame and graphics #8B8681, text #D3D3D3, selected #4D4B48,
  next #665437 with frame #EAFC56, producer and buttons #EF8316, play indicator #EAFC56, marks #FAF9F9,
  attention #FF0000, disabled text #808080.
- A `.tps` file is the XAML of `SkinConfiguration` (`WpfResources/Skins`), one attribute per colour.
  `SkinConfiguration.Load` reads it into a new object and copies every property: an attribute missing in an old
  file keeps the field initializer of its property (the colours have none, so transparent - a new colour needs
  one), and an attribute the player does not know fails the whole load ("Loading skin" box). Only the path is
  stored (`My.Settings.CurrentSkin`); DarkSkin is an embedded resource, the two other skins are content files and,
  says the manual, "more for demonstration purpose": weigh a finding in them accordingly.
- Skin editor: `SkinEditorTemplate` in `WpfTemplates/Skins/SkinEditorControl.xaml`, groups "General settings",
  "Headers", "Action types", "Playlist settings", "Action pane settings". A row is a `FontEditorControl`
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
- Per-environment safety switches exist ("Allow click on progress bar in playlist", "Allow drag-and-drop on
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
- `node` is installed: contrast ratios (WCAG relative luminance) and hue distances for a colour proposal take a
  ten-line script; give the figures per skin in the spec.
- Manual text without Word: strip the RTF of `NextPlayer/Resources/LocalHelp.rtf` with a few regular expressions
  in a scratch script (it is 10 MB because of the pictures) and search the lines.
