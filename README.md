# NexT Player

This is a theatrical (mainly) audio player. The goal is to allow setting up the performance beforehand, such that the main command performed during the performance is "Next".

Points of interest:

- Waveform visualization
- Non-destructive clipping
- Fully adjustible in-between delays
- Parallel and cross-fade playback
- 3D sound
- Volume and panning effects
- Voice control
- Playlist printing
- PowerPoint integration
- Show text windows on the screen, the text can be moving (simple karaoke)

User manual is in `NextPlayer\Resources\LocalHelp.rtf` file.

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
