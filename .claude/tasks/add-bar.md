Status: 2026-12-25 engine DONE (place model, setting, commands, keys, voice phrases, tests); the bar is not built
yet. Next: Wendy builds the three group buttons, the flyouts with the place buttons and the mark in the list on the
API below (Anna's designs); then Vibeke's checks (round 2, section 8); the manual (3.3) with its rework.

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
- The bar: three group buttons of 54 px, tool tips "Add media (audio, text, slide)", "Add effect (volume,
  panning)", "Add comment" (the group word is "media"; "producer" stays out); the comment button opens a one-row
  flyout. Every flyout row carries three place buttons (before, after, at end) with the default drawn pressed; a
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

## For Wendy (the views)

- The pressed place button: `{Binding AddPlacement.DefaultPlace}` (the window's `DataContext`, inherited by the
  playlist template). `AppConfiguration.AddPlace` is a plain saved property and does not notify: do not use
  `{res:ConfigBinding AddPlace}`.
- The mark: `AddPlacement.BeforeIndex`, `AfterIndex`, `EndIndex`, `DefaultIndex` (and `HasSelection`), all
  notifying.
- Place buttons: the row's add command with `CommandParameter="{x:Static local:AddPlaces.Before}"` (`After`,
  `End`); the disabled look comes from `CanExecute`. Rows pass no parameter.
- The mark for two seconds after a change by key or voice: `SetDefaultAddPlace` in `PlayerWindow.xaml.vb` is the
  one place both come through.
- Still to do in the views: the bar, the flyouts, the mark, focus and bring-into-view of the new action, the
  keyboard inside a flyout, automation ids and `ItemStatus` (round 2, section 8).

## Known

- Today (read, not run) Ctrl+Shift+Up / Down / End in the playlist only moved the keyboard focus (the list's own
  navigation with Ctrl held does not select); no binding used them. The new bindings sit on the `ItemsPresenter`,
  below the list box, like Ctrl+Up / Ctrl+Down, so they are seen before the list's own key handling.
- New voice commands are added to existing voice settings disabled (`AppConfiguration.CheckVoiceCommands`): the
  three place phrases have to be switched on in the voice settings.
- With the default "after" the existing add buttons, the keys `.` `,` `;` and the voice phrases add after the
  selection where they added before it (a decided change of the documented behaviour; manual 3.3 still says
  "before").

## Open questions

- None for the engine.
