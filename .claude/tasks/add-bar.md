Status: 2026-12-25 engine and views DONE (bar, flyouts, place buttons, mark, keyboard, automation, tests; checked
through UI Automation in DarkSkin and "Black and white", run `C:\Temp\next-player\add-bar\round3\`). Next: Vibeke's
checks with a real mouse and keyboard (round 2, section 8); the manual (3.3) with its rework.

# Add bar: add every item before, after or at the end

## Goal

Every addable item (audio files, text, PowerPoint slide, volume effect, panning effect, comment) can be added
before the selected action, after it or at the end of the playlist, by mouse, key and voice, with one stored
default place.

Designs: `C:\Temp\next-player\add-bar\round2\add-placement-design-round2.md` (the accepted model),
`C:\Temp\next-player\add-bar\round1\add-placement-design.md` (sections 5.2, 5.5, 5.6, 10, 11 where round 2 does not
replace them), `C:\Temp\next-player\panning-effect\round2\add-bar-design.md` (the bar and the flyout look).

## Decisions (user)

- Three places: before the selected action, after it, at the end of the playlist. One default place for all
  types, stored per computer (`AppConfiguration.AddPlace`, user setting `AddPlace`), "after" on a fresh
  installation and on the first start of an existing one. Not in the playlist: the `.tpl` format is unchanged.
- An add without a place (a flyout row, the keys `.` `,` `;`, the voice add phrases) uses the default. An add with
  a place (a place button on a flyout row) adds there and then makes that place the default; the default changes
  only when something was added (a cancelled file dialog leaves it).
- Voice "Place before" / "Place after" / "Place at end" and the keys Ctrl+Shift+Up / Down / End set the default
  without adding; the answer is spoken ("New actions go after the selected action."), nothing goes into the
  message list.
- With nothing selected or an empty playlist, "before" and "after" cannot execute as named places (their buttons
  are disabled); an add at a default of before / after then goes to the end and the default stays; "at end" works
  and becomes the default as anywhere else.
- Several files go in as one block at the place, in the dialog's order; the last one is selected.
- Dropping files or a text and Ctrl+drag keep their own drop position and do not touch the default.
- The bar: one round button with a plus, tool tip "Add playlist item"; its flyout holds all six rows in three
  groups separated by lines: audio files, text, slide / volume effect, panning effect / comment. Every flyout row carries three place buttons (before, after, at end) with the default drawn pressed; a
  click on the row left of them adds at the default.

## Built (engine)

- `NextPlayer/Configuration/AddPlaces.vb` (`Before`, `After`, `End`), `NextPlayer/Configuration/AddPlacement.vb`:
  `GetInsertIndex(place, selectedIndex, count)` (nothing selected: the end), `CanAdd(parameter, selectedIndex,
  count)`, `GetPlace(parameter)`, `Insert(list, items, parameter, selectedIndex)` (block in order, a named place
  becomes the default only when something was inserted); notifying `DefaultPlace`, `SelectedIndex`, `Count`,
  `HasSelection`, `BeforeIndex`, `AfterIndex`, `EndIndex`, `DefaultIndex` (an index is the position the new action
  gets, 0 to `Count`: the gap above that row, `Count` under the last row).
- `PlayerWindow.AddPlacement` (read-only, the window's instance): the window updates it on selection and list
  changes and writes `DefaultPlace` into `AppConfiguration.AddPlace` (saved with the settings on closing).
- The six add commands take an optional `AddPlaces` parameter; `CanExecute` is false for a named `Before` /
  `After` without a selection. `AddPlaceBeforeCommand`, `AddPlaceAfterCommand`, `AddPlaceEndCommand`
  (`Skins/Commands.xaml`), bound in `PlayerWindow.xaml`, keys in `ItemsPresenter.InputBindings` of
  `Skins/PlaylistControl.xaml`, voice phrases in `CommandList.vb` ("Playlist editing").
- Tests: `AddPlacementTest`, `VoiceCommandListTest.CommandList_AddPlace_Wording`.

## Built (views)

- The bar is the third row of the left pane in `PlayerWindow.xaml` (`DockPanel AddBar`), no longer in the
  `PlaylistControl` template: one `res:AddFlyoutButton` (`AddItemButton`, image `AddItemButtonImage`; the
  automation name is the tool tip) and the up / down / remove buttons, all round and 36 wide. The groups of the
  flyout are separated by `Border`s in `AddFlyoutSeparatorStyle`; `GetRows` skips them.
- `WpfResources/Controls/AddFlyoutButton.vb` (style `Skins/AddFlyoutButton.xaml`): a `Button` whose click opens
  or closes a pop-up above it (`FlyoutContent`: one `AddFlyoutRow` or a panel of them; 280 wide, left edge at the
  button's unless it would pass the right edge of `FlyoutBoundary`, `GetFlyoutLeft`). Opened by the pointer or UI
  Automation the focus stays where it was (the playlist); a key closes the flyout and goes on, Esc only closes.
  Opened by Enter / Space the focus stays on the button and the keys work a cursor (`MoveCursor`): Up / Down /
  Home / End rows, Left / Right place buttons (from the row they start beside the default and stop at the ends),
  Enter / Space add, Esc closes, Tab closes and moves on. It closes after an add, on a press elsewhere in the window
  (the press goes through), on deactivation, move, resize. `PreviewParameter` (place under the pointer or the
  cursor) and `IsHinting` (tool tip open or keyboard focus) raise the bubbling `FlyoutStateChanged`.
- `WpfResources/Controls/AddFlyoutRow.vb` (`Skins/AddFlyoutRow.xaml`): `PART_Row` (name = `Text`, id = `ItemId`)
  and `PART_Place1..3` = `AddPlaceButton`s (tool tip and name "Add <ItemName> before selected action" / "after
  selected action" / "at end of playlist", ids `<ItemId>Before` / `After` / `End`). Nothing in a flyout is
  focusable. `AddPlaceButton.vb` (`Skins/AddPlaceButton.xaml`): `IsDefaultPlace` when `CommandParameter` equals
  `DefaultParameter` (bound to `AddPlacement.DefaultPlace`), then filled like a pressed setting toggle (the image
  inverted where alike: "Black and white") and `ItemStatus` "default". Images `AddPlaceBeforeImage`,
  `AddPlaceAfterImage`, `AddPlaceEndImage` in `Graphics.xaml`.
- The mark: `PlaylistControl.AddMarkIndex` (-1 none), drawn over the rows in `PART_AddMarkHost` (2 px line in
  `ActionButtonPlainBrush`, two heads), hidden while dragging. `PlayerWindow.UpdateAddMark`: an open flyout shows
  `AddPlacement.GetIndex(PreviewParameter)`, a hinting group button and the two seconds after
  `SetDefaultAddPlace` show `DefaultIndex`.
- After an add the flyouts close and the new last action is brought into view and gets the keyboard focus
  (`Dispatcher.BeginInvoke` at `Loaded`); a cancelled file dialog returns the focus to the playlist.
- Tests: `AddFlyoutTest` (cursor, flyout placement, place button state, rows, automation names and ids from the
  real templates), `PlaylistAddMarkTest`, `AddPlacementTest.GetIndex_*`.

## Known

- Today (read, not run) Ctrl+Shift+Up / Down / End in the playlist only moved the keyboard focus (the list's own
  navigation with Ctrl held does not select); no binding used them. The new bindings sit on the `ItemsPresenter`,
  below the list box, like Ctrl+Up / Ctrl+Down, so they are seen before the list's own key handling.
- New voice commands are added to existing voice settings disabled (`AppConfiguration.CheckVoiceCommands`): the
  three place phrases have to be switched on in the voice settings.
- With the default "after" the existing add buttons, the keys `.` `,` `;` and the voice phrases add after the
  selection where they added before it (a decided change of the documented behaviour; manual 3.3 still says
  "before").

- Not seen with real input (the desktop was locked; UI Automation and posted keys only): the hover look of rows
  and place buttons, the mark following the pointer over the place buttons, the tool tip hint, touch, the file
  dialog of "Audio files...", voice. A mark whose gap is out of view is not scrolled to; its heads are half clipped
  at the very top and bottom of the list.
- With the default "at end", Right from a row's cursor goes nowhere (nothing right of the default); Left reaches
  "after" and "before".

## Open questions

- None.
