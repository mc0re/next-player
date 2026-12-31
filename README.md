# NexT Player

NexT Player is an audio player for the theatre. A performance is prepared beforehand as a playlist of actions -
sound files, volume and panning effects, slides, texts - so that during the show the operator mostly presses "Next".

![The main window during playback: the playlist on the left, the clock, the sound playing now and the next action,
the playback buttons and the editor of the selected action on the right](Docs/images/main-window.png)

What it does:

- Starts each action by "Next", by its own key, or automatically, after a delay that refers to another action, to the
  playlist clock or to the time of day
- Plays a main line and any number of parallel sounds; cross-fades
- Start and stop points without changing the file, the waveform in the playlist and the editor, and "play from here"
  marks for rehearsals
- Volume and panning effects that change over time
- Many loudspeakers: logical channels linked to physical channels on several devices at once (Wave Out, Direct Sound,
  WASAPI, ASIO), with panning or 3D positioning of a sound in the room
- Voice control, PowerPoint slides, and text windows on screens (surtitles, scrolling text)
- Printing of the playlist, and its export with all its files

![The Audio output tab of the Settings dialog: the audio settings of this computer, the logical channels and the
physical channels with the links between them](Docs/images/audio-output-settings.png)

## Download

The installer `NextPlayer-<version>.msi` of each release is on the
[Releases](https://github.com/mc0re/next-player/releases) page of this repository. A newer version replaces an
installed older one.

Requirements:

- Windows with the .NET Framework 4.8
- Microsoft PowerPoint, only for slide actions
- A microphone and the speech recognition of Windows, only for voice control

The user manual is in the player: the tab "Help" of the About window. Its source is
`NextPlayer\Resources\LocalHelp.rtf`.

## Build and test

The solution `NextPlayer.sln` holds classic .NET Framework projects (Visual Basic, a few in C#) with `packages.config`;
it needs Visual Studio with the .NET desktop workload, or its Build Tools. `dotnet build` does not work for these
projects. From _Developer PowerShell_:

```
msbuild NextPlayer.sln -t:Restore -p:RestorePackagesConfig=true
msbuild NextPlayer.sln -p:Configuration=Debug "-p:Platform=Any CPU" -m
```

The tests are MSTest: `PlayerTests` for all the libraries and `VoiceControlLibraryTests`, which needs the speech
voices of Windows. Run them with the settings file, which makes the test host use the binding redirects:

```
vstest.console.exe PlayerTests\bin\Debug\PlayerTests.dll VoiceControlLibraryTests\bin\Debug\VoiceControlLibraryTests.dll /Platform:x64 /Settings:Tests.runsettings
```

The CI workflow `.github/workflows/dotnet-desktop.yml` builds and tests Debug and Release on every push to `master`
and the `feature/*` branches, and on every pull request.

## History

The project started about 2013.
The binaries for 2.1.2 are here: http://nextplayer.nikitins.dk/
From 3.0.0 on, the installers are in the GitHub releases of this repository.

## Release

Releases are published on GitHub (_Releases_ of the repository) by the CI workflow
(`.github/workflows/dotnet-desktop.yml`).

1. Set the new version X.Y.Z in two files:
   - `CommonAssemblyInfo.vb`: `AssemblyVersion` and `AssemblyFileVersion`, both `X.Y.Z.0`;
   - `SetupNextPlayer\SetupNextPlayer.vdproj`: `ProductVersion` `X.Y.Z`, with a new `ProductCode` and a new
     `PackageCode` (new GUIDs in upper case, in braces); the `UpgradeCode` stays as it is. Visual Studio offers a
     new `ProductCode` itself when `ProductVersion` is changed in the installer project's properties.
2. Merge the change to `master` through a pull request.
3. Tag the merge commit and push the tag:

```
git tag v3.0.0
git push origin v3.0.0
```

4. The workflow run of the tag builds and tests as for any push, builds the installer and then publishes the release
   `v3.0.0` with generated release notes and the files `NextPlayer-3.0.0.msi` (the installer) and, when the installer
   project writes a `setup.exe`, `NextPlayer-3.0.0-setup.zip` (`setup.exe` with `SetupNextPlayer.msi`, which it looks
   for beside itself). The run fails without publishing when the tag, the two files and the built `.msi` do not name
   the same version.

The installer of a newer version replaces an installed older one (same `UpgradeCode`, `RemovePreviousVersions`).
The About window shows the version and the commit the player was built from, e.g. `3.0.0 (85f75cc)`; a `+` after the
hash means the build had local changes.

A local installer build needs Visual Studio with the _Installer Projects_ extension; run from _Developer PowerShell_:

```
devenv.com .\NextPlayer.sln /Build "Release|Any CPU" /Project SetupNextPlayer\SetupNextPlayer.vdproj
```

It writes `..\Setup\SetupNextPlayer.msi`, beside the repository folder. Every CI run keeps the same files as its
artifact `setup`.
