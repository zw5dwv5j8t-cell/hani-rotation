# Hani Rotation

Red Mage single-target and AoE preview 0.1.6.0. Target a training dummy and follow the green button. Use blue abilities between spells. Orange means move closer when ready for melee. You press every button yourself.

Open /hanirotation and select Single Target for a boss or AoE (groups) for packs. Your choice saves automatically. Keep Verthunder II, Veraero II, Scatter or Impact, and Moulinet on visible bars when unlocked.

## Install the testing build from Dalamud

1. Open Dalamud Settings → Experimental → Custom Plugin Repositories. Add `https://raw.githubusercontent.com/zw5dwv5j8t-cell/hani-rotation/testing/repo.json`, enable the entry, and save.
2. In Experimental, enable **Get plugin testing builds**. Open `/xlplugins`, find Hani Rotation and install it. This is a testing-only entry, not a production release.
3. Follow [the test checklist](ACCEPTANCE.md). The repository URL stays the same for future test updates; each update must have a higher version and a matching new package.

## Alternative: local Windows test build

Use the accompanying `HaniRotation-development.zip`, built against Dalamud API 15, with a matching current XIVLauncher/Dalamud installation. Game or Dalamud updates may require a rebuild. This is a local development install, not a custom repository release.

1. Extract the entire archive into a permanent folder on the Windows computer, keeping the files together.
2. In game, open Dalamud Settings → Experimental → Dev Plugin Locations; add the full path to `HaniRotation.dll` in that folder. Load or enable the plugin in Dalamud if necessary. See [Dalamud developer loading instructions](https://dalamud.dev/faq/getting-started/).
3. Follow [the training dummy walkthrough](ACCEPTANCE.md). Open settings with /hanirotation. Remove the dev location before switching to the repository copy.

## Build

Use .NET 10, Dalamud.NET.Sdk 15.0.0, and a compatible API 15 Dalamud installation. Run `dotnet build HaniRotation/HaniRotation.csproj -c Release`; SDK packaging produces `HaniRotation/bin/Release/HaniRotation/latest.zip`. On Linux, set `DALAMUD_HOME` to the directory containing the matching Dalamud assemblies. No game files are included. See [development notes](DEVELOPMENT.md) and [handoff](HANDOFF.md).

The repository currently has no selected license; public availability does not grant reuse rights. The custom plugin repository contains a testing-only prototype; no production release has been published.
For future updates, open /hanirotation and select **Open Dalamud updates**. Choose Update if Hani Rotation appears.

Open /hanirotation and uncheck **Pulse and glimmer** to return to a steady glow.

Under Highlights, drag Size, Border thickness and Glow to preview changes. Above 100% the outline extends beyond the icon. Zero glow leaves a steady border. Reset sliders restores 100%, 2 px and 75% without changing colors or animation.
