# SL2Bonfire-Rekindled

A desktop editor for FromSoftware SL2 save archives on **Windows and Linux**. Unpack a save, rename characters, update your SteamID64 where supported, and pack the edited files into a new archive.

Rekindled is an independent continuation of [Mi5hmasH’s SL2Bonfire](https://github.com/mi5hmash/SL2Bonfire), maintained by [Kylon92](https://github.com/Kylon92). It keeps the original Git history and save format support, with a new Avalonia interface on .NET 11.

> [!WARNING]
> Close the game and back up your original saves separately. Editing a save can corrupt progress or lead to online restrictions. Work with trusted profiles and copies of your own saves.

## Download and run

Choose an archive from the [latest release](https://github.com/Kylon92/SL2Bonfire-Rekindled/releases/latest). Both packages include .NET and the five game profiles. Extract the entire archive and keep the files together.

| Platform | Download | Launch |
| --- | --- | --- |
| Windows x64 | [ZIP](https://github.com/Kylon92/SL2Bonfire-Rekindled/releases/latest/download/SL2Bonfire-Rekindled-win-x64.zip) | Open `SL2Bonfire-Rekindled.exe` |
| Linux x64 | [tar.gz](https://github.com/Kylon92/SL2Bonfire-Rekindled/releases/latest/download/SL2Bonfire-Rekindled-linux-x64.tar.gz) | Run `./SL2Bonfire-Rekindled` from the extracted directory in a desktop session |

Each release includes [SHA256SUMS](https://github.com/Kylon92/SL2Bonfire-Rekindled/releases/latest/download/SHA256SUMS) for verifying the downloads.

## Game profiles

| Bundled profile | Version | Rename | SteamID64 |
| --- | --- | --- | --- |
| Dark Souls Remastered | 1.03 | Yes | No |
| Dark Souls II Scholar of the First Sin | 1.02 | Yes | Yes |
| Dark Souls III | 1.15 | Yes | Yes |
| Elden Ring | 1.06 | Yes | Yes |
| Sekiro Shadows Die Twice | 1.06 | No | Yes |

Versions identify the bundled profiles. Compatibility with current game patches has not been verified.

## Edit a save

1. Select the matching profile and choose **Unpack save**. On Linux, browse to your save in the appropriate Steam Proton prefix. **Game saves** opens the most recently selected save location for the active profile.
2. **Load unpacked** reopens files from the profile's workspace. Unicode is detected on unpack. When reopening a workspace, uncheck Unicode first for Shift JIS saves.
3. Edit occupied slots and choose **Apply names**, or enter your 17-digit SteamID64 and choose **Resign files**. Apply one change at a time. Each action reloads the files and clears pending edits.
4. Choose **Pack save**, then **Packed folder** to find the resulting SL2. The app does not install it in the game directory.

**Raw mode** skips decryption and encryption for supported profiles, uses a separate folder and disables editing.

**Open workspace** shows the game's directory under `%LOCALAPPDATA%\SL2Bonfire-Rekindled` on Windows or `$XDG_DATA_HOME/SL2Bonfire-Rekindled` (normally `~/.local/share/SL2Bonfire-Rekindled`) on Linux. Only keep archive entries in the unpacked folder. When replacing an output directory, the app keeps its previous contents in a timestamped sibling backup. These can be large. Review and remove unneeded backups manually.

## Build and test

Install the .NET 11 SDK. From the repository root run

```sh
dotnet build SL2Bonfire-Rekindled.slnx -c Release
dotnet run --project SmokeTests -c Release
dotnet run --project SL2Bonfire-Rekindled -c Release
```

The smoke tests use a headless Avalonia window and synthetic archives. To build both self-contained archives and SHA-256 checksums in `artifacts/`, run `python3 release.py` with Python 3. Alternatively, publish one platform directly.

```sh
dotnet publish SL2Bonfire-Rekindled -c Release -r win-x64 --self-contained true
dotnet publish SL2Bonfire-Rekindled -c Release -r linux-x64 --self-contained true
```

## Publish a GitHub release

Push a version tag such as `v1.2.3` on a commit containing [the release workflow](.github/workflows/release.yml). A tag such as `v1.2.3-rc.1` creates a prerelease. The workflow runs the same build and smoke tests as `release.py`, verifies the checksums and publishes both x64 archives and `SHA256SUMS` with generated release notes. The publishing job uses the built-in GitHub token with repository contents write permission.

## Safety and scope

The desktop port operates on files. It omits the original live memory patcher, Memory.dll dependency and elevated Windows manifest. Legacy patch metadata in profiles is ignored. The separate Cheat Engine tables in the source repository contain executable scripts that can modify game memory. They are excluded from both packages.

## Credits and license

Original SL2Bonfire © 2023 Mi5hmasH. Released under the [MIT license](LICENSE.txt). The archive code draws on [DS3SaveUnpacker](https://github.com/tremwil/DS3SaveUnpacker) by tremwil.

Please report Rekindled problems in [this project’s issue tracker](https://github.com/Kylon92/SL2Bonfire-Rekindled/issues). Include your operating system, game version and the profile you used. Avoid posting personal saves or Steam IDs.
