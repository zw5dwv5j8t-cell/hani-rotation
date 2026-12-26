# Milestone 1: Windows in-game acceptance

Record Windows, FFXIV and Dalamud versions and any error messages or screenshots. This is a technical prototype; do not assess rotation quality.

- [ ] Add the development DLL location, load Hani Rotation and confirm no loading error; unload and reload it without errors.
- [ ] Open settings from the plugin configuration button and `/hanirotation`; toggle enabled and confirm the window stays compact and usable.
- [ ] Put original Jolt on a standard keyboard/mouse hotbar. Confirm the green outline appears around the correct button, without obscuring icon, keybind or cooldown. Test duplicate Jolt slots if used.
- [ ] Move the hotbar and change its arrangement, size and UI scale; check alignment, visibility and behavior while hidden or switched. Report which layout and scale fail.
- [ ] Change primary color and confirm the visible outline changes immediately. Change all colors, unload/reload or restart, and confirm the saved values persist; reset and confirm defaults. Secondary and melee colors have no prototype glow yet.
- [ ] Disable the plugin in settings and confirm the outline disappears immediately; re-enable it. Unload the plugin and confirm the outline and command are removed and no artifacts remain.

Do not approve the highlighting approach until the above checks pass on the actual client. Capture mismatches and steps to reproduce.
