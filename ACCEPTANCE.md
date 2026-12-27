# Hani Rotation first in-game test

Disable any development copy and install or update to 0.6.2.0 through /xlplugins. Load only one copy.

1. Start on your usual job at a training dummy. Try single-target and AoE guidance. Press each action yourself. Clear the target and check that highlights disappear.
2. Open /hanirotation. Drag size and glimmer sliders, close settings and reload the plugin. Check that the command still opens settings and your changes survived.
3. Switch jobs out of combat. Check the job name and highlights. If you play a healer, target a friendly player and check that damage highlights disappear.
4. If available, try Red Mage or Paladin with follow-ups on separate buttons and then combined. Check that the lit icon is the usable action. If a pet bar replaces a normal bar, look for highlights over unrelated pet commands.

Stop and disable the plugin if it causes errors, stuttering or persistent wrong highlights. Record the job, level, mode, action and a screenshot if possible.

# Twenty-one-job testing pass

Update to 0.6.2.0 through /xlplugins. Open /hanirotation and leave it open as you change jobs out of combat. Check the displayed name each time. Target a dummy, try both modes, then clear the target. An unsupported job should show no highlights. Try a level-synced duty when convenient and report any unavailable suggestion with the job, level, mode and a screenshot.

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
- Dancer — keep the dummy targeted. Start Standard Step, follow both steps and check the finish. Repeat with Technical Step if available. Check Fan Dance and the group combo.
- Bard — apply both damage effects, then change dummies. Check the suggestions change with the target. Watch for a song, Iron Jaws and area attacks in group mode.
- Machinist — check the three-shot combo and tools, then try Hypercharge and group mode. Watch for the turret or Queen when Battery reaches 50.
- Black Mage — watch MP fall during fire spells and recover in ice. Check Thunder and the switch to area spells.
- Summoner — start without Carbuncle, then try a trance and elemental summons. Look for Gemshine in single target and Precious Brilliance in groups once unlocked. Skip movement actions if unsafe.
- Pictomancer — begin with empty canvases. Try drawing motifs, using muses and following the changing color and hammer buttons.
- Red Mage — follow the regression check below.

## A few minutes as Red Mage

1. Open /xlplugins and install or update Hani Rotation to 0.6.2.0. Use your normal keyboard hotbars with your single-target spells, melee combo and Fleche visible.
2. Stand a few steps away from a training dummy and target it. Press the green button. Watch for the suggestion to change during a cast. Try a different spell and see whether the next suggestion still makes sense.
3. Blue marks abilities to use between spells. Keep Swiftcast, Fleche, Contre Sixte, Engagement, Acceleration, Embolden and Manafication visible if unlocked. Keep casting green while both mana bars fill.
4. At level 50 or above, build at least 50 of both colors at a distance. Look for orange on Riposte. Walk close and follow green through the melee combo and any finishers you have unlocked.
5. Clear your target. The highlights should disappear. Try /hanirotation to change colors or turn guidance off.

6. Open /hanirotation and choose AoE (groups). At level 22+, look for Verthunder II or Veraero II followed by Scatter or Impact. At level 52+, build 50 of both colors, face the group and try Moulinet three times. Switch back to Single Target for a boss. Check that the selected mode survives a reload.

If anything looks wrong, a screenshot and the name of the last action help. Disable Hani Rotation through /xlplugins if it gets in the way.

Try another pull starting with Jolt. While close to the dummy, watch for Embolden and Manafication between spells. A free melee combo can start before both bars reach 50. In level-synced content, check that suggestions stay within your level.

Later checks include reload and saved colors, HUD layouts, scaling, and hotbar alignment.
Compare the glow against the previous screenshot. At 100% size, check that it stays inside the icon and that Open Dalamud updates shows the filtered update list.

Open /hanirotation and uncheck **Pulse and glimmer** to return to a steady glow.

Under Highlights, drag Size, Border thickness and Glow to preview changes. Above 100% the outline extends beyond the icon. Zero glow leaves a steady border. Reset sliders restores 100%, 2 px and 75% without changing colors or animation.
Reopen the game to check that custom values persist. Check both moving glints and the steady option.

## Testing build regression trial

Verify 0.6.2.0 in the testing feed and disable any duplicate development copy. Keep all actions manual.

- Check a basic melee attack at 3 and 10 yalms, a blocked line of sight, insufficient MP, a locked skill and a rolling global cooldown. Confirm that green previews survive the shared cooldown and disappear for unavailable actions. Check Holy at 8 and 20 yalms.
- At Samurai 35 and 44, keep a healthy Higanbana, swap targets and switch modes. Check Shifu and the Kasha route at 44. At 100 check Ikishoten, Zanshin and both Namikiri strikes.
- On Reaper check the Harvest lockout, free Enshroud below 50 Shroud, Communio and Perfectio. Interrupt a sequence manually and confirm recovery.
- On Red Mage try Manafication at 15 yalms. Check enchanted reach separately from Engagement and Moulinet. On Black Mage watch for blue-only Transpose or Manafont and confirm the next spell updates after use.
- Spend one Bioblaster charge and check the same pack and a fresh target. Channel and cancel Improvisation. Check Monk Replies, Dragoon dive follow-ups and Ninja Bunshin with replacement settings on and off where available.
