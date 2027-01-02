Status: DONE 2026-12-29, all findings fixed (11 completed by `multichannel-panning-review.md`, the ASIO question of 8
answered by `output-mixer.md`). Wendy's review of the view changes and a run with real devices are in `Backlog.md`.
2027-01-02: decisions 9 and 10 built (drop-down, first environment, the order); reordering in the window is next (Wendy).

# Audio configuration: review findings

## Goal

The configuration of logical channels, outputs (physical channels), links with their mappings, and environments
behaves predictably in the settings dialog, survives a playlist load and a restart, and cannot silence a show.

## Known

Proved by console harnesses on the real classes (`C:\Temp\next-player\audio-config-review\round1\`: `Model.cs`,
`Extra.cs`, `AppConf.cs`, `Ds.cs`) unless marked "read". Nothing was run in the player.

1. Deleting the last link brings default links back unseen (every storage change runs
   `AudioEnvironmentStorage.AfterLoad`; the matrix cells cache their link). A click on the "empty" cell adds a
   duplicate link; both coefficient generators then throw on the duplicate key and every file of that logical channel
   fails to open. Duplicates are saved. `PlaylistEnvironmentConfiguration.vb:69-76`,
   `AudioEnvironmentStorage.vb:50-56`, `ChannelLinkCell.vb:76-87, 171-207`, `PanningCoefficientGenerator.vb:59-61`,
   `PositionCoefficientGenerator.vb:79-80`. Deleting the last output likewise restores the default outputs and
   resets all links.
2. Creating or loading a playlist while the (non-modal) settings window has shown an output tab resets the
   environment to a nameless default one: `SetEnvironments` clears the bound list, `EnvironmentSelector` writes
   Nothing into `EnvironmentName`. `AppConfiguration.vb:998-1018`, `EnvironmentSelector.vb:13-25`,
   `PlayerActionCollection.vb:395-409`.
3. `SetEnvironments` replaces every local environment by a shallow clone of the current one at every load;
   `CurrentEnvironment` is then outside the list `SaveSettings` writes. Per-environment local settings ("Edit
   enabled", "Position change enabled", voice control, the splitters) are lost at a load and changes made after a
   load are not saved. All clones share one `WindowPosition`. `AppConfiguration.vb:998-1018`, `:919-962`.
4. A WASAPI or ASIO output loses its saved device when the device leaves the list while the outputs are shown: the
   two-way `SelectedValue` binding writes Nothing. `AudioOutputEditorControl.xaml:86-91, 108-113`,
   `WasapiAudioInterface.vb:156-185`. Wave Out and DirectSound are not affected.
5. "Make a copy" of an environment copies only the local settings; outputs, links and room become defaults.
   `SettingsWindow.xaml.vb:25-31`; `PlayerActionCollection.CloneCurrentEnvironment` (`:778-782`) is never called.
6. "Manage...": ticking an environment for another machine adds a duplicate for the source machine, one per tick
   (the clone keeps `MachineId`). `ConfigurationManager.vb:110-125`. The example playlist holds "Full room" seven
   times for one machine.
7. `Clone` of an environment is shallow: outputs share the `AudioInterface` object, links share
   `MappingCollection`, until a save and reload separates them. `PropertyChangedHelper.vb:140-153`,
   `ChannelEnvironmentStorage.vb:114-121`.
8. Wave Out outputs are saved by device number only (read): numbers shift when a device is unplugged or enumerated
   differently. `WaveOutAudioInterface.vb:31-41, 85-90`.
9. A test tone keeps playing after its output is deleted or the environment is switched; no control is left to
   stop it. `AudioOutputEditorControl.vb:146-149, 176-179`, `SettingsWindow.xaml.vb:89-98`.
10. Links of a deleted output or logical channel stay, are saved, and attach to the next channel that takes the
    number. The example's "Headset" has link 2>3 without output 3.
11. Links loaded from a file or made by a click give new mappings panning 0 (`mLinkIndex` / `mLinkCount` exist
    only for the default links of a fresh environment). `AudioChannelLink.vb:18-25, 210-236`.
12. `AudioChannelLink.MaxInputs` stays locked after a listener throws (`mCollectionIsBeingModified` not reset).
    `AudioChannelLink.vb:105-126`.
13. Export layout over a longer file leaves the old tail (`File.OpenWrite`, `LayoutConfiguration.vb:32`); Import
    layout shows a dialog and does nothing (`AudioOutputEditorControl.vb:97-110`).
14. Device changes fan out per interface instance (read): every interface object queues its own update of the
    shared list; each ASIO instance re-opens drivers on the UI thread. `AsioAudioInterface.vb:147-205`.
15. `Room3D` caches are stale inside `PropertyChanged` handlers; `AudiencePoints` is never invalidated by the
    audience setters. `Room3D.vb:30-36, 170-245, 581-585`.
16. DirectSound opens its device only in `Play`: a missing device shows as a `NullReferenceException` text, and
    `OutputWarmUp.WarmUp` counts it as opened. `OutputWarmUp.vb:208-220`.
17. Small (read, partly proved): `ManageEnvironmentsWindow.xaml.vb:170-173` clean-up loop never runs, `:132` static
    handler never removed, `:29` counts all rows (dead `DeleteEnvironmentCommand`); renaming an environment to an
    existing name merges two; `New AsioAudioInterface()` throws without a WPF application;
    `AudioPhysicalChannel.AudioInterface = Nothing` and `GetHashCode` with no description throw; the "not
    registered" messages of the `AudioPhysicalChannel` / `TextPhysicalChannel` constructors throw themselves;
    machines are matched by fingerprint in the playlist but by name in `ConfigurationManager.GetPlaylistEnv`.
18. Narrow races (read): `GetLinks` on the player thread enumerates while the UI edits links; the Wave Out device
    list is read on a pool thread against UI-thread updates.
19. No test goes through `PlaylistEnvironmentConfiguration`, `Clone`, `SetEnvironments`, `EnvironmentSelector` or
    `ConfigurationManager`; the harness scenarios T1, T2, T3, T7, T10, A1, P1, S1, C1 are ready test cases.

Not covered: real devices (unplugging, ASIO), the running window, `TextChannelLibrary` (same base classes: 1, 7
and 10 probably apply).

## Decisions (user, 2026-12-28)

1. An environment without outputs and a logical channel without links are allowed, with a warning.
2. Local environments: existing entries and settings kept, the playlist's missing names added, none removed.
3. "Make a copy" copies everything: outputs, links and room (user, 2026-12-29; see "End state", 5).
4. Cloned environments fully independent.
5. Wave Out: the device name saved beside the number, resolved by name, a mismatch reported. A named device that
   is not connected stays silent with a warning (user, 2027-01-01; it used to play on the device with its number).
6. Duplicate environments and orphan links cleaned at load; links deleted with their channel. The example playlist
   is cleaned at its next load and save (not edited by hand).
7. Layout import implemented; export fixed.
8. ASIO: no change; the question to the user is below.
9. The environment drop-down offers only the open playlist's environments (of any computer) and the current one; the
   local settings of the others stay in `user.config` (user, 2027-01-02).
10. A playlist opens with its first environment: the first this computer has in the playlist's order, which the
    "Manage environments" window can change (user, 2027-01-02: "open the first one").

## End state

Tests: `AudioEnvironmentTest`, `AudioInterfaceTest`, `EnvironmentSettingsTest`, `LayoutConfigurationTest`,
`Room3DTest` (category "Audio configuration", "Room"), `TextChannelTest` ("Text channels"; its first 11 tests
characterise the text side as it was and stay green).

1. Defaults (outputs, links) only in `AfterLoad` of a storage with no outputs, once per environment
   (`PlaylistEnvironmentConfiguration.AfterLoad` guards with `mIsLoaded`); the change handlers only prepare new
   links (`AudioEnvironmentStorage.PrepareLinks`) and the room. `ChannelLinkCollection.CreateNewLink` returns an
   existing link; `GetLinks` gives one link per output; the matrix cells follow the links. Text the same. A loaded
   environment saved without outputs is indistinguishable from a new one and gets the defaults again (no marker
   in the file). `PlayerActionCollection.ReportSilentChannels` warns once per environment and logical channel
   ("Logical channel N 'x' is linked to no output in environment 'y': it cannot be heard." / "Environment 'y' has no
   physical channels: nothing can be heard."), at load, on environment and channel changes. Audio only.
2. / 3. `AppConfiguration.SetEnvironments` adds missing names as copies of the current environment
   (`AppEnvironmentConfiguration.AddMissing`), removes nothing, keeps the current one in the list;
   `EnvironmentSelector` writes nothing when the drop-down has no selection. The drop-down lists
   `AppConfiguration.EnvironmentChoices` (`AppEnvironmentConfiguration.SelectOffered`: the local settings of the open
   playlist's names in its order, then the current one; kept in place by `RefreshEnvironmentChoices` on a load, a
   switch, a change of the playlist's `EnvironmentList` or of the local list), so choosing a name can no longer add a
   default environment of another playlist's name to this one. A loaded playlist opens with the first environment this
   computer has, in the playlist's order (`PlaylistEnvironmentConfigurationCollection.GetNames`, order of first
   entries); without any for this computer with its first name, for which a default environment is added
   (`PlayerActionCollection.ChooseEnvironmentName`, passed to `IConfiguration.SetEnvironments`). The current name of the
   settings no longer matters at a load, so `My.Settings.EnvironmentName` is not saved (every start begins with
   "Default" until the start playlist is loaded). A new playlist keeps one environment named like the current one.
   The order is the saved order of `<EnvironmentList>`: `MoveName(name, offset)` moves a name with its entries of every
   computer (one list reset, the playlist is marked modified); `ConfigurationManager.MoveEnvironment` does it for the
   open playlist and raises `ConfigurationChanged`. No file format change.
4. One-way device boxes for WASAPI and ASIO, the choice written by `SelectDeviceCommand`.
5. "Make a copy" (`SettingsWindow.CreateCopyOfCurrentExecuted`) copies the local settings
   (`AppConfiguration.CloneCurrentEnvironment`) and the playlist's current environment for this computer
   (`PlayerActionCollection.CloneCurrentEnvironment`: a deep clone of outputs with their devices, delays and levels,
   links with mappings, room, text outputs and links) under one free name (`ConfigurationManager.GetCopyName`: "<name>
   Copy", then "Copy 2", ... while the name exists locally or in the playlist), then makes the copy current (test tones
   stop with the switch). The original is untouched.
6. `ConfigurationManager.CreatePlaylist` -> `PlaylistEnvironmentConfigurationCollection.AddFor` (copy set to the
   target computer, the existing one returned); machines matched by fingerprint (`IsOnMachine`, by name without one).
7. `AudioChannelLink.Clone`, `AudioChannelLinkMapping.Clone`, `AudioPhysicalChannel.Clone`,
   `TextPhysicalChannel.Clone`, `AppEnvironmentConfiguration.Clone` override `PropertyChangedHelper.Clone`
   (now Overridable; `ChannelBase` / `ChannelLink` `Clone(Of T)` are `Overloads`).
8. `WaveOutAudioInterface.DeviceName` (optional element after `DeviceNumber`), `CheckDevice` (UI thread) follows the
   name, else keeps number and name, sets `IsDeviceMissing` and reports once ("Physical channel 'X': device 'Y' is not
   connected; it stays silent."; again after the device was back). Called by `AudioEnvironmentStorage.AfterLoad` /
   `CheckDevices` and by `OutputWarmUp` on `DevicesUpdated` for the current environment. A missing output gets the
   device key "WaveOut missing <name>" and a `SilentWavePlayer` (no device; reads at real-time pace, so its sounds run
   and end, the playlist clock follows them); its mixer is not measured (no level, no clipping), no resampling
   message, no warm-up, no pre-open at the show start or for keep-open. `CreatePlayer` of a named output whose number
   now has another device (before `CheckDevice` ran) returns Nothing: never the wrong device. `FindEndpointId` is
   Nothing then too. A number saved without a name (older files whose device was absent at the load) plays on the
   device with the number, as before; a present number gets its device's name at the load (the setter).
   DirectSound, WASAPI and ASIO have no number to fall back on: a missing device gives no player, the output is left
   out of each sound ("cannot be opened"), and a sound on it alone fails.
   ASIO (unchanged): each `AudioPhysicalChannel` has its own `AsioAudioInterface` (driver name); every file start
   opens one `AsioOut` per link of its logical channel (`NAudioPlayer.CollectLinks` / `CreateOutput`, fresh players
   per open), each playing a whole device-channel set into which the output's `DeviceChannel` is mixed. So two
   outputs on one driver, or two files playing at once on it, open the driver twice; most ASIO drivers take one
   client and one stream, so probably only the first plays and the others are reported "cannot be opened".
   Unverified (no ASIO device here). Question for the user: should all outputs (and files) on one ASIO driver share
   one `AsioOut` per driver, with the outputs as channels of it?
9. Test tones registered in `AudioPhysicalChannel` (Shared); `StopAllTests` stops all, the environment change
   stops them, the editor stops a tone of a deleted output or logical channel.
10. Links removed with their output (storage) and logical channel (playlist, every environment), at load too.
11. Partly: a loaded link's new mappings take the panning of its mono mapping (not editable), so it behaves as
    before the save. A link made by a click still pans 0: no evidence either way (manual: "By default, standard mono
    and stereo mappings are created for a new link"; the index/count constructor exists only for the default
    links since the first commit).
12. `MaxInputs` resets its lock in `Finally`.
13. Export `File.Create`; import confirms (Yes/No), replaces outputs (`CopyFrom`, clones) and the room values
    (`Room3D.CopyFrom`, same object), deletes the links of outputs not in the file, stops test tones.
14. Device lists: Shared lists created at once, one queued update on the UI thread per change (Wave Out,
    DirectSound, WASAPI, ASIO); ASIO picks a first driver per instance after the update.
15. `Room3D` setters clear the caches before raising; audience setters clear the audience points.
16. DirectSound `CreatePlayer` returns Nothing for a device not present.
17. Fixed: Manage window loop, handler, count, rename to an existing name (reverted), `GetHashCode` with no
    description, `AudioInterface = Nothing` (ArgumentNullException), constructor messages, ASIO without application,
    machines by fingerprint.
18. `ChannelCollection.Channel` and `ChannelLinkCollection.GetForLogical` read a snapshot taken after each change
    (any thread); Wave Out list compared on the UI thread.

File format: one optional element `WaveOutAudioInterface/DeviceName` (after `DeviceNumber`). Old files load;
the old player ignores the element (XmlSerializer skips unknown elements). Files change at the next save:
duplicates and invalid links removed.

View changes for Wendy's review: `AudioOutputEditorControl.xaml` (WASAPI/ASIO boxes one way + `i:` trigger),
`AudioOutputEditorControl.vb` (import, test tone stop on delete), `ChannelLinkCell.vb` (follows the links),
`EnvironmentSelector.vb` (no write without selection), `ManageEnvironmentsWindow.xaml.vb`, `NamedEnvironmentInfo.vb`
(rename refused silently: the box shows the old name; a message may be wanted), `SettingsWindow.xaml.vb` ("Make a
copy").

2027-01-02: `EnvironmentSelector.xaml` binds `EnvironmentChoices`. "Manage environments" lists its rows in the
playlist's order, local-only names after them by name (`EnvironmentOrderRules.GetRowNames`), and moves the selected
one with "Move selected environment up / down" (`ConfigurationManager.MoveEnvironment`; local-only names cannot move,
`EnvironmentOrderRules.CanMove`); the settings drop-down follows at once. `SettingsWindow` opens the window after the
drop-down has handled "Manage...", so UI Automation can drive it.
