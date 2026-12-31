# Hani Rotation

Testing build 0.6.2.0 automatically detects Red Mage, Black Mage, Summoner, Pictomancer, Dancer, Bard, Machinist, Monk, Dragoon, Ninja, Samurai, Reaper, Viper, Paladin, Warrior, Dark Knight, Gunbreaker, White Mage, Scholar, Astrologian and Sage. Other jobs show no guidance. Target a training dummy and follow the green button. Blue suggests an ability between main actions or a standalone transition such as Transpose. Orange means the selected target is out of reach, including for area attacks centered on you. You press every button yourself.

Open /hanirotation and select Single Target for a boss or AoE (groups) for packs. Your choice saves automatically. On Red Mage, keep Verthunder II, Veraero II, Scatter or Impact, and Moulinet on visible bars when unlocked.

## What to try

Open /hanirotation to see the detected job. All twenty-one jobs share mode and appearance settings. Use visible standard keyboard hotbars with direct actions. The tank, melee and physical ranged rotations follow current combat state and effective level. They do not predict cast completion, plan raid burst windows or check every quest unlock.

Healer guidance covers damage against enemies. Healing, shields, resurrection and party targeting remain manual. Try each healer against a dummy, then target a party member and check that highlights disappear.

- White Mage — check Aero or Dia, Stone or Glare, Holy in groups and Misery with a full Blood Lily.
- Scholar — check Bio or Biolysis, Ruin or Broil and Art of War. Aetherflow stacks are reserved for manual use.
- Astrologian — check Combust, Malefic and Gravity. Play party cards yourself.
- Sage — check Eukrasia followed by Dosis for a missing damage effect. Check Dyskrasia in groups and Phlegma at close range.

Tank guidance covers damage only. Choose your own stance, pulls, defensive cooldowns, movement and enemy control.

- Paladin — check Atonement and Confiteor chains, Divine Might and group spells. Guidance pauses during Passage of Arms.
- Warrior — check Surging Tempest, Beast Gauge and Inner Release. Choose when to jump with Primal Rend yourself, then check Primal Ruination.
- Dark Knight — check Blood, Delirium and Dark Arts. Edge and Flood suggestions reserve 3,000 MP for The Blackest Night from level 70.
- Gunbreaker — check cartridges, Gnashing Fang, Continuation, Double Down and Reign of Beasts.

- Monk follows forms, Fury, Chakra and available Blitz finishers. Start Perfect Balance manually.
- Dragoon follows combo branches and tracks your damage effect on the target. Check both finishers.
- Ninja follows combos, Kazematoi and Ninki. Choose your own mudras. Guidance pauses during mudra input and Ten Chi Jin.
- Samurai builds Sen and highlights Iaijutsu and repeat attacks. Try switching targets after Higanbana.
- Reaper tracks Death's Design, Soul and Shroud. Check the changing buttons during Enshroud.
- Viper follows the changing Fangs and Maw buttons, Vice combos and Reawaken. Keep Coil and Den actions visible.
- Dancer follows steps, finishes, combos, Feathers and Esprit. Keep an enemy targeted throughout the dance. Choose a dance partner yourself.
- Bard tracks your damage effects on the selected enemy in single-target mode, songs, follow-up attacks and Soul Voice. Group mode prioritizes area attacks.
- Machinist follows combos, tools, Heat and Battery. Guidance pauses during Flamethrower.
- Black Mage follows fire and ice, MP, Thunder, Polyglot, Paradox and Flare Star. Keep Fire and Blizzard available for their transformed spells.
- Summoner follows Carbuncle, trance, elemental summons, attunements and Aetherflow. Keep Gemshine, Precious Brilliance and Astral Flow visible when unlocked. Crimson Cyclone moves you toward the enemy. Check your landing spot before pressing it.
- Pictomancer suggests motifs, muses, hammer attacks, palette swaps and paint spenders. Target an enemy to see motif suggestions even before combat.

## Install the testing build from Dalamud

1. Open Dalamud Settings → Experimental → Custom Plugin Repositories. Add `https://raw.githubusercontent.com/zw5dwv5j8t-cell/hani-rotation/testing/repo.json`, enable the entry, and save.
2. In Experimental, enable **Get plugin testing builds**. Open `/xlplugins`, find Hani Rotation and install it. This is a testing-only entry, not a production release.
3. Follow [the test checklist](ACCEPTANCE.md). The repository URL stays the same for future test updates; each update must have a higher version and a matching new package.

## Alternative: local Windows test build

Use the local Release build’s `HaniRotation/bin/Release/HaniRotation/latest.zip` (also copied locally as `HaniRotation-development.zip`), built against Dalamud API 15, with a matching current XIVLauncher/Dalamud installation. Game or Dalamud updates may require a rebuild. This is a local development install, not a custom repository release.

1. Extract the entire archive into a permanent folder on the Windows computer, keeping the files together.
2. In game, open Dalamud Settings → Experimental → Dev Plugin Locations; add the full path to `HaniRotation.dll` in that folder. Load or enable the plugin in Dalamud if necessary. See [Dalamud developer loading instructions](https://dalamud.dev/faq/getting-started/).
3. Follow [the training dummy walkthrough](ACCEPTANCE.md). Open settings with /hanirotation. Remove the dev location before switching to the repository copy.

## Build

Use .NET 10, Dalamud.NET.Sdk 15.0.0, and a compatible API 15 Dalamud installation. Run `dotnet build HaniRotation/HaniRotation.csproj -c Release`; SDK packaging produces `HaniRotation/bin/Release/HaniRotation/latest.zip`. On Linux, set `DALAMUD_HOME` to the directory containing the matching Dalamud assemblies. No game files are included. See [development notes](DEVELOPMENT.md) and [handoff](HANDOFF.md).

The repository currently has no selected license; public availability does not grant reuse rights. The custom plugin repository contains a testing-only prototype; no production release has been published.
For future updates, open /hanirotation and select **Open Dalamud updates**. Choose Update if Hani Rotation appears.

Open /hanirotation and uncheck **Pulse and glimmer** to return to a steady glow.

Under Highlights, drag Size, Border thickness and Glow to preview changes. Above 100% the outline extends beyond the icon. Zero glow leaves a steady border. Reset sliders restores 100%, 2 px and 75% without changing colors or animation.

## PvP guidance

In /hanirotation, enable Red Mage PvP or PvP for the other 20 jobs. Both options start off. Switch to a PvP area and put your PvP actions and combo buttons on visible standard keyboard hotbars. Target a hostile player or training dummy. Green marks the priority action, blue an optional ability and orange an out-of-range basic attack.

The additional jobs have starter priorities for core attacks, available combo steps and shared defenses. Tanks also have a personal defensive cue. Choose movement, party healing, limit breaks and coordinated burst timing yourself. The overlay never presses a button. Optional gap reporting uses a separate PvP table.
