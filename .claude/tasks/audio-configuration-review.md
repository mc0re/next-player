Status: 2026-12-28 OPEN. Rene reviewed the audio configuration path (code as of `e41c112`); nothing is fixed. Next:
the user's decisions below, then Claus (model) and Wendy (editors), with Telma's tests from the harness scenarios.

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

## Open questions

1. May a logical channel have no links and an environment no outputs (defaults only at creation or an empty load)?
   Rene: yes.
2. Who owns the list of local environments: keep existing entries and settings, add the playlist's missing names,
   remove none automatically? Rene: yes.
3. "Make a copy" copies outputs, links and room? Rene: yes.
4. Cloned environments fully independent (deep copy)? Rene: yes.
5. Wave Out: save the device name beside the number and resolve by name (one optional element in the file; old
   files load unchanged)? Rene: yes.
6. Clean duplicate environments and orphan links at load (the file changes at the next save), and the example
   playlist? Rene: yes.
7. Layout import: implement or remove the button? Rene: remove until implemented; fix the export either way.
8. ASIO with more than one output of one driver: probably only the first link opens. Unverified.
