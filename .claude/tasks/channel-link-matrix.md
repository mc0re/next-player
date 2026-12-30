Status: 2026-12-30 - round 5 built, switches fixed for UI Automation, "Setup channel" kept with the devices hidden (Anna's round 4 design with the user's answers): link cells in the physical rows,
lines from the logical rows, "+" in the headers, switches "Show links" / "Show devices", stand-in for an empty
description, number tool tips. Checked by unit tests and off-screen renders; next: a run in the Settings window
(Vibeke's checks below), the user's look at the renders.

# Channel link matrix: links in the physical rows, two view switches

## Goal

The channel tables of the Settings window (tabs "Audio output" and "Text output") show which logical channel plays on
which output in one line per output, and fit the default window (480) without cutting anything at the right.

## Design

Anna, `C:\Temp\next-player\channel-link-matrix\round4\design.md` (renders beside it).

## Decisions (the user's)

- Both switches off is allowed: number, "Use", description, test and delete remain.
- No room for both: a click on the switch that is off shows its part and hides the other. When the room runs out later
  (narrower window, more logical channels) "Show devices" goes off; nothing comes back by itself. Nothing is cut at
  the right; the program never resizes the window.
- Both stored as on and the window too narrow when it opens: links are shown, devices hidden.
- Default width of the Settings window stays 480.
- Images: two chain links ("Show links"), a loudspeaker ("Show devices"), `Graphics.xaml`.
- Empty physical description: the box shows the device name and the device channel, faded and italic; nothing is
  saved; empty when there is no device. Its look is the skin entry "Placeholder text" (colour, bold, italic) in the
  skin editor. "Disabled text" was not taken: it is used by every disabled text, check mark, unused mark time and
  missing recent playlist, and has no font of its own. Files without the entry take their "Disabled text" colour.
- Text output: no switches; its links are always shown; "+" in its headers as well.
- "Setup channel" stays while the devices are hidden (the output's volume is set there): "Show devices" hides
  "Interface", "Device" and "Out ch" only.
- A switch is pressed exactly when its part is shown. The switches are bound two way to `ShowLinks` / `ShowDevices`
  and the rule runs in their change callback, so a click, the keyboard and UI Automation's Toggle (which only calls
  `OnToggle`: no click, no command) take the same path.
- Not built: the row/column highlight on hover (one picture of round 4 shows it, the hand-off does not list it).

## What is built

- `ChannelEditorControlBase` (WpfResources): `ShowLinks`, `ShowDevices` (settings `AudioOutputShowLinks`,
  `AudioOutputShowDevices`, per user, default on, bound in `SettingsWindow.xaml`), `CanHideDevices` (audio style),
  read-only `ShowLinksToolTip` / `ShowDevicesToolTip`; the rule when a part is switched on (change callback) and the
  fit check after every layout while loaded.
- `ChannelViewRules`, `ChannelTableWidths`, `ChannelViewParts`: the rules without a window.
- `CustomizableGrid.HiddenColumnTags`: columns tagged `Links` / `Devices` lose their width, their cells are hidden
  but still measured.
- `ChannelLinkLanes`: the lines, dots, arrows and the gaps in the environment frame.
- `ChannelLinkCell`: the cell's data is the logical channel, the physical one comes from the row.
- Templates: `NextPlayer/Settings/ChannelEditorControlBase.xaml`, `AudioOutputEditorControl.xaml`,
  `TextOutputEditorControl.xaml` (the logical footer with the row of numbers is gone).
- `DeviceDisplayName` on the audio output interfaces (not saved), `ChannelNumberToolTipConverter`
  ("Physical channel 3: ASIO, Focusrite USB ASIO, output 3").
- Skin entry "Placeholder text" in `SkinConfiguration`, the four skins, `Colors.xaml`, `Texts.xaml`
  (`PlaceholderTextStyle`), the skin editor.
- Tests: `ChannelViewRulesTest`, `ChannelNumberToolTipConverterTest`, new cases in `AudioInterfaceTest` and
  `SkinConfigurationTest`.

## Not verified

- Checked in a run (smoke S2, `C:\Temp\next-player\channel-link-matrix\round8\`): a fresh copy at 480 opens with links
  on and devices off; UI Automation's Toggle of "Show devices" shows the device columns and turns "Show links" off.
- Not checked in a run: mouse clicks, keyboard focus and tab order, the tool tips, the settings surviving a restart.
- Real device names: on this machine no ASIO driver is installed; WASAPI and DirectSound names come from the device
  lists.
- Rainbow skin (rendered: Dark, Light, Black and white).

## Checks for Vibeke

Section 5 of the design ("Checks for Vibeke"): the four states at 450, 480 and 640 with 1, 4, 6, 9 logical channels,
with and without the vertical scroll bar; the narrow-window rule; states surviving a restart; the stand-in; tool
tips; the Text output tab.
