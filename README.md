# SL2Bonfire

SL2Bonfire is a .NET 11 and Avalonia desktop editor for FromSoftware SL2 save archives. It unpacks and repacks files, edits character names and updates SteamID64 where the selected game supports it.

**Back up your original saves separately.** Close the game before editing. Modified saves can corrupt progress or lead to online restrictions. Work with trusted profiles and copies of your own saves.

## Run

Extract the entire self-contained release. On Windows x64, run `SL2Bonfire.exe`. On Linux x64, run `./SL2Bonfire` from the extracted folder in a graphical desktop session. Keep the included `profiles` directory alongside the executable.

| Bundled profile | Version | Rename | SteamID64 |
| --- | --- | --- | --- |
| Dark Souls Remastered | 1.03 | Yes | No |
| Dark Souls II Scholar of the First Sin | 1.02 | Yes | Yes |
| Dark Souls III | 1.15 | Yes | Yes |
| Elden Ring | 1.06 | Yes | Yes |
| Sekiro Shadows Die Twice | 1.06 | No | Yes |

Versions identify the bundled profiles. Compatibility with current game patches has not been verified.

1. Select the matching profile and choose **Unpack save**. On Linux, browse to your save in the appropriate Steam Proton prefix. **Game saves** opens the most recently selected save location for the active profile.
2. **Load unpacked** reopens files from the profile's workspace. Unicode is detected on unpack. When reopening a workspace, uncheck Unicode first for Shift JIS saves.
3. Edit occupied slots and choose **Apply names**, or enter your 17-digit SteamID64 and choose **Resign files**. Apply one change at a time. Each action reloads the files and clears pending edits.
4. Choose **Pack save**, then **Packed folder** to find the resulting SL2. The app does not install it in the game directory.

**Raw mode** skips decryption and encryption for supported profiles, uses a separate folder and disables editing.

**Open workspace** shows the game's directory under `%LOCALAPPDATA%\SL2Bonfire` on Windows or `$XDG_DATA_HOME/SL2Bonfire` (normally `~/.local/share/SL2Bonfire`) on Linux. Only keep archive entries in the unpacked folder. When replacing an output directory, the app keeps its previous contents in a timestamped sibling backup. These can be large. Review and remove unneeded backups manually.

## Build and test

Install the .NET 11 SDK. From the repository root run

```sh
dotnet build SL2Bonfire.slnx -c Release
dotnet run --project SmokeTests -c Release
dotnet run --project SL2Bonfire -c Release
```

The smoke tests use a headless Avalonia window and synthetic archives. To build both self-contained archives and SHA-256 checksums in `artifacts/`, run `python3 release.py` with Python 3. Alternatively, publish one platform directly.

```sh
dotnet publish SL2Bonfire -c Release -r win-x64 --self-contained true
dotnet publish SL2Bonfire -c Release -r linux-x64 --self-contained true
```

## Publish a GitHub release

Push a version tag such as `v1.2.3` on a commit containing [the release workflow](.github/workflows/release.yml). A tag such as `v1.2.3-rc.1` creates a prerelease. The workflow runs the same build and smoke tests as `release.py`, verifies the checksums and publishes both x64 archives and `SHA256SUMS` with generated release notes. The publishing job uses the built-in GitHub token with repository contents write permission.

## Safety and scope

The desktop port operates on files. It omits the original live memory patcher, Memory.dll dependency and elevated Windows manifest. Legacy patch metadata in profiles is ignored. The separate Cheat Engine tables in the source repository contain executable scripts that can modify game memory. They are excluded from both packages.

## Credits

Based on the original SL2Bonfire by Mi5hmasH and the archive work in [DS3SaveUnpacker](https://github.com/tremwil/DS3SaveUnpacker). See [LICENSE.txt](LICENSE.txt).
