# Hani Rotation

A standalone Dalamud plugin for manual FFXIV rotation guidance, in early development. **Milestone 1 is a test prototype, not rotation advice.** While enabled it attempts to outline Jolt (action 7503) wherever it appears on a standard keyboard hotbar, independent of job, target or combat state. It does not press buttons, change targeting or modify hotbar actions. No engine or other recommendations exist yet. Only the primary color is displayed in this prototype; the other two settings are saved for later milestones.

## Install the testing build from Dalamud

1. Open Dalamud Settings → Experimental → Custom Plugin Repositories. Add `https://raw.githubusercontent.com/zw5dwv5j8t-cell/hani-rotation/dev/milestone-1/repo.json`, enable the entry, and save.
2. In Experimental, enable **Get plugin testing builds**. Open `/xlplugins`, find Hani Rotation and install it. This is a testing-only entry, not a production release.
3. Follow [the test checklist](ACCEPTANCE.md). The repository URL stays the same for future test updates; each update must have a higher version and a matching new package.

## Alternative: local Windows test build

Use the accompanying `HaniRotation-development.zip`, built against Dalamud API 15, with a matching current XIVLauncher/Dalamud installation. Game or Dalamud updates may require a rebuild. This is a local development install, not a custom repository release.

1. Extract the entire archive into a permanent folder on the Windows computer, keeping the files together.
2. In game, open Dalamud Settings → Experimental → Dev Plugin Locations; add the full path to `HaniRotation.dll` in that folder. Load or enable the plugin in Dalamud if necessary. See [Dalamud developer loading instructions](https://dalamud.dev/faq/getting-started/).
3. Put **Jolt** on an enabled standard keyboard/mouse hotbar. Open settings using `/hanirotation` or the plugin's configuration button. Change the primary color to check the outline. The prototype needs the original Jolt action on the bar; the result for upgraded or replaced actions is unverified.
4. Follow [the test checklist](ACCEPTANCE.md). To remove it, disable/unload the plugin and remove the dev plugin location.

Do not treat the outline as a combat recommendation. Native structure compatibility, appearance and actual behavior are unverified until tested in game.

## Build

Use .NET 10, Dalamud.NET.Sdk 15.0.0, and a compatible API 15 Dalamud installation. Run `dotnet build HaniRotation/HaniRotation.csproj -c Release`; SDK packaging produces `HaniRotation/bin/Release/HaniRotation/latest.zip`. On Linux, set `DALAMUD_HOME` to the directory containing the matching Dalamud assemblies. No game files are included. See [development notes](DEVELOPMENT.md) and [handoff](HANDOFF.md).

The repository currently has no selected license; public availability does not grant reuse rights. The custom plugin repository contains a testing-only prototype; no production release has been published.
