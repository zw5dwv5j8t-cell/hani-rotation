# Hani Rotation 0.6.2.0 · testing only

Based on 222347d. Guard command removal after failed registration, defer slider saves until release or close/unload, skip pet overlays and distinguish Paladin and Red Mage follow-up buttons. All actions remain manual.

Locked restore and Release rebuild passed with zero warnings and errors. 67 audit checks and 250 scenarios passed, plus settings and geometry checks. All three testing feed links target repository/0.6.2.0/HaniRotation.zip. API 15 ZIP integrity, DLL and dependency comparison passed. SHA-256 e18d0814f4a955d6e3097bf07665d66f447713aef384d82516cc2cf7d0161310. Previous packages retained. No main merge or public release. Next run the first in-game test in ACCEPTANCE.md with only the testing copy enabled. Windows and live client behavior remain unverified.

# Hani Rotation 0.6.1.0 · testing only

Approved P0 and P1 update from 668e02e for testing only. No main merge, tag or public release. repo.json points all three downloads to repository/0.6.1.0/HaniRotation.zip. SHA-256 296ef2ef42f3a5eec45f884127c214ec01ee3741fd0b3595312435471e49b39f. The local development ZIP matches. Load only one copy. Previous testing packages retained.

CombatState and Guidance now filter adjusted actions by native status, cooldown group, range and selected-target coverage. Standalone blue and orange highlights are supported. Updated synced Samurai, Reaper Harvest and Ideal Host, Red Mage range and timing, Machinist DoT, Dancer channel, melee follow-ups and Black Mage transitions. Manual guidance only.

Locked restore and Release rebuild passed with zero warnings or errors. 57 audit checks and 250 rotation scenarios passed along with settings, geometry and mapping checks. API 15 ZIP integrity, DLL and dependency file verified. Native status behavior, range, replacement buttons, channel and gauge timing still need Windows dummy checks in ACCEPTANCE.md. Disable via /xlplugins on exceptions or incorrect highlights.

# Hani Rotation 0.6.0.0

Same testing feed, 21 jobs. Healers.cs adds White Mage, Scholar, Astrologian and Sage damage guidance in both modes with player-owned damage effects. Healing and party targeting remain manual. No remote main observed.

Release build clean. All 250 rotation scenarios, detection, aliases, settings and highlight checks passed. Verified API 15 package and DLL. Next check both modes on Windows in game, including synced levels, transformed keys, friendly targets and shared enemies. See ACCEPTANCE.md.

## Hani Rotation 0.5.0.0

Same testing feed. No remote main observed. Tanks.cs adds Paladin, Warrior, Dark Knight and Gunbreaker damage priorities, automatic detection and both modes. All seventeen jobs share settings. Stance, mitigation, enemy control and movement remain manual. Primal Rend is manual. Dark Knight reserves MP for The Blackest Night.

Release build clean. 40 tank and 186 previous scenarios passed, plus MP thresholds, detection, aliases, appearance, configuration and API 15 ZIP checks. No Windows or live game test. Next follow ACCEPTANCE.md on a dummy, especially transformed actions, cartridge timing, level sync and both modes. Disable via /xlplugins if needed. Previous 0.4.0.0 archive retained.

## Hani Rotation 0.4.0.0

Same testing feed, no remote main observed. Melee.cs adds manual guidance for Monk, Dragoon, Ninja, Samurai, Reaper and Viper in both modes. All thirteen jobs share appearance and mode. Basic priorities only. Positioning, Ninja signs, Perfect Balance and burst planning stay manual.

Release build clean. 50 melee and 136 previous scenarios passed, plus detection, aliases, appearance, configuration and API 15 ZIP checks. Windows and live game untested. Next use ACCEPTANCE.md to check level sync, changed buttons, job switches, gauge timing and Ninja pauses. Disable via /xlplugins if needed. Previous 0.3.0.0 archive retained.

## Hani Rotation 0.3.0.0

Same testing feed. No main branch observed. Jobs.cs holds detection and button aliases for seven jobs. Ranged.cs adds basic manual Dancer, Bard and Machinist guidance in both modes. Keep an enemy targeted for dance steps. Partner selection stays manual. The four caster rotations and appearance settings are unchanged.

Release build clean. 43 ranged and 93 prior scenarios passed along with detection, button aliases, configuration, geometry and API 15 ZIP checks. No Windows or live game test. Next run ACCEPTANCE.md with attention to changing dance buttons, song and effect timers, charged tools and level sync. Disable through /xlplugins if needed. Previous 0.2.0.0 archive retained.

## Hani Rotation 0.2.0.0

Testing branch only, same /testing/repo.json. No main branch observed. Automatic job detection uses the current job and a hostile spell specific to that job. Settings show the detected name. Unsupported jobs return no guidance. Red Mage retains its previous rotation. Black Mage, Summoner and Pictomancer use basic current-state priorities, shared manual AoE and shared appearance. No automated input.

Release build clean. 39 new caster decisions, job probes, transformed buttons, 54 existing rotation scenarios, configuration, geometry and API 15 ZIP checks passed. Windows and live gauge timing remain untested. Next run ACCEPTANCE.md, especially pet detection, action replacements, synced levels and switching jobs. Disable in /xlplugins if needed. Previous 0.1.6.0 archive retained.

## Earlier testing history

Testing only on testing through the existing repo.json. Manual AoE mode added before first Windows trial at owner request. Single Target is the default. Settings save mode immediately and collapse color controls. Includes level-aware ranged AoE, Moulinet, finishers, area damage priority and combo continuation across switches. Below 15 guidance falls back to single target. No automatic targeting or casting.

Linux Release build clean, 54 simulated decisions, button aliases, legacy defaults and JSON round trip passed. API 15 ZIP integrity and version checked. No main branch observed. Next run ACCEPTANCE.md on Windows, especially mode persistence, transformed buttons, Moulinet range, highlight placement and timing. Disable via /xlplugins if needed. Previous 0.1.2.0 archive retained.

Publish future test builds on testing using the same /testing/repo.json URL. The feed and all three download links now use testing. The old dev/milestone-1 feed remains at its previous version. Replace that entry once in Dalamud to receive updates. No main branch or production publication.

Windows tester installed via menu. Oversized glow reported on 0.1.3.0. Version 0.1.4.0 uses icon screen transforms, four inset 2 px strokes and a brighter core. Settings show installed version and open Dalamud updates filtered to Hani Rotation. No independent downloader. Release build clean, six synthetic geometry scales, 54 rotation scenarios, configuration and ZIP checks passed. Verify alignment, brightness and updater UI in game. No production release.

Testing feed 0.1.5.0 adds a synchronized 1.4 second brightness pulse (70–100% opacity), enabled by default with a saved checkbox. No geometry changes. Build, timing, setting persistence, six scales and rotation checks passed. Owner confirmed alignment on 0.1.4.0. Check pulse comfort and toggle in game.

0.1.6.0 adds three saved sliders with a live preview and reset, plus two traveling glints controlled by the existing pulse preference. Default fit remains unchanged. Release build clean, slider persistence, legacy settings, geometry, glimmer continuity, rotation and API 15 ZIP checks passed. Next check preview, visibility and persistence in game. Previous testing archive retained.
