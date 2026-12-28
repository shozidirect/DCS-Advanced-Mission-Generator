# DCS Mission Generator — Library and Export Build

This Windows desktop application indexes the `.miz` archives supplied in the Mission Gen workspace, filters them by DCS theatre and campaign, displays basic mission/archive details, scans local Lua mod configuration for candidate identifiers, performs a limited archive check, and exports a new copy of a selected mission.

## Build status

The current build is a portable Windows Forms executable compiled against the .NET Framework. It is not an installer. The application expects a compatible .NET Framework 4.5+ runtime on Windows (Windows 10/11 include a later .NET Framework runtime).

## Run

Launch `release\DcsMissionGenerator.exe`. By default, it looks for the mission folders one directory above `release`. If the project folders are elsewhere, use **Set Library Folder** and select the project root containing `Campaign and Single Player Missions` and `Mods`.

`release\DcsMissionGenerator-Portable.zip` contains the executable and this README. Extract it and launch the executable. If the workspace library is not an ancestor of the extracted folder, use **Set Library Folder** on first launch.

## Export and validation

Export copies the selected `.miz` archive to a folder chosen by the user. Existing files are never overwritten. The copy is unchanged; export does not alter weather, coalitions, assets, triggers, or mission scripts.

Archive validation confirms that the ZIP archive opens and that its root `mission` entry has a readable theatre field. It does not establish Lua validity, dependency availability, DCS compatibility, or successful gameplay. Those checks require opening and testing the mission in DCS.

## Explicit limitations

- The original `MissionGenerator.exe` has not been reverse-engineered or tested. It remains untouched.
- The existing mission archives are indexed as provided. The app does not rewrite their internal DCS data.
- Weather, density, country/coalition changes, and static-object insertion are not implemented because the original generation behavior has not been verified.
- Mod IDs shown in the catalogue are static candidates parsed from local Lua scripts. DCS registration, country availability, dependencies, and runtime recognition are unverified.
- Mariana Huey Pilot currently contains audio resources but no mission archive or campaign descriptor in the inspected workspace.
- No mission is marked DCS-opened or DCS-play-tested.
- Mission archives and third-party mod assets are kept outside the repository to avoid redistributing content. The repository contains the application source, build instructions, smoke checks, and compact app binaries only.

## Source

The application source is in `src\Program.cs`. Rebuild with PowerShell:

```powershell
.
build.ps1
```

