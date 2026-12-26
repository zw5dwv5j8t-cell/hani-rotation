# Development decisions and roadmap

## Approved target

A standalone, manual-only single-target PvE Red Mage assistant, initially for all effective levels and level sync on Windows/XIVLauncher, with standard keyboard/mouse hotbars and standard actions. The player performs all actions and movement. No automatic casting, input simulation, targeting, action replacement, controller, PvP, encounter strategies, other jobs, telemetry or external rotation plugin dependency.

Use actual combat state to balance mana, procs, Dualcast, cooldowns, combos, resources and burst. Suggest openers but immediately adapt to deviations, including starting with Jolt. Activate on attackable targets before or during combat. Preview during casting and correct predictions. Do not change decisions merely because the player moves.

Provide at most one action per category: primary spell/weaponskill (green), highest-priority oGCD (blue), melee combo ready but out of range (orange). Continue ranged guidance alongside melee readiness, transition to melee when appropriate and in range. Damage oGCDs remain visible outside ideal weaving windows; buffs are strategic, movement actions excluded. Prefer native-looking non-obscuring visuals. Settings contain only enable, three colors, and reset, with immediate persistence and standard configuration button and `/hanirotation` access.

## Boundaries and milestones

Separate game-state acquisition, job decisions, rendering and configuration. Future rotation decisions must be independently testable, with low overhead and safe handling of missing state; avoid premature frameworks. The first engine uses simple priorities. Optimization remains pending. Review native pointer and UI structure compatibility after updates.

1. Loadable foundation, settings, and actual Jolt hotbar highlight. Physical acceptance pending.
2. Acquire Red Mage state and basic rotation. Preview 0.1.1.0 includes this and selected later features ahead of the first physical trial.
3. Complete level-aware single-target, resource and burst logic.
4. Predictions, melee readiness and oGCD priorities.
5. In-game acceptance, performance verification and production release distribution. A testing-only custom repository was added early at the user’s request.
6. Manual single-target/AoE switching moved ahead of physical validation at owner request in 0.1.3.0. No automatic enemy counting.

## Research and provenance (2026-12-26)

- [Dalamud documentation](https://dalamud.dev/plugin-development/getting-started/) and [SamplePlugin](https://github.com/goatcorp/SamplePlugin) currently use the SDK workflow; the checked sample targets Dalamud.NET.Sdk 15.0.0. The official SDK built this prototype against downloaded current Dalamud assemblies. API level 15 compatibility is a build result, not a game-runtime result. SamplePlugin is AGPL-3.0; do not copy it without understanding its terms.
- [FFXIVClientStructs](https://github.com/aers/FFXIVClientStructs) exposes native hotbar structures; game updates can invalidate assumptions. [Rotation Solver Reborn](https://github.com/FFXIV-CombatReborn/RotationSolverReborn) (LGPL-3.0) was inspected for its native UI hotbar identity/placement and overlay strategy. This prototype uses a separate read-only ImGui outline rather than inserting native game nodes; no external rotation plugin is needed. Native layout/visibility/scale assumptions require physical testing. Check licenses carefully before any reuse.
- [Anthropic Rattle](https://github.com/anthropics/rattle) is an experimental verified language/toolchain targeting x86/Linux, not a drop-in verification tool for a Windows C#/Dalamud plugin; its authors describe it as a research preview and advise against production use. It adds integration complexity without a demonstrated benefit here, so it is not adopted. If a different Rattle was intended, identify it before relying on this assessment.

## Verification

Release build passed on CachyOS/Linux with local .NET 10 and matching downloaded Dalamud assemblies. SDK produced a DLL, manifest and ZIP; inspect them with `unzip -t` and manifest checks. `tests/ConfigurationCheck` exercises defaults and JSON round-trip using Newtonsoft.Json (set `DalamudHome` to a directory containing its DLL); it does not exercise Dalamud's real persistence service. Code review checks registration and matching disposal of draw/config callbacks, command and window registration; repeated in-game load/unload is still required. Visual placement, frame cost, game compatibility and actual persistence are not proven by a Linux build. Follow ACCEPTANCE.md before progressing.

## Testing build 0.1.2.0

Steps 3 and 4 now have a first implementation. Effective level gates, short-term mana pooling, proc expiry, instant casts and transformed actions drive the priority rules. The opener adapts [The Balance opener](https://www.thebalanceffxiv.com/jobs/casters/red-mage/openers/) to an untimed pull. Check actions against the [job guide](https://na.finalfantasyxiv.com/jobguide/redmage/). The engine projects common hardcasts and recomputes from live state each frame. It cannot predict random procs, party timing or downtime. Optimal damage and all sync boundaries remain unverified.
