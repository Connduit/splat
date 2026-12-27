# DarkARPG · hybrid

DarkARPG is a single-player, 2D isometric dark fantasy action RPG. Choose **Continue** or **New Character** on the title screen to enter the Refuge. Build a loadout, fight through chambers, choose temporary upgrades and return with secured loot.

See the [item catalog](Docs/ITEMS.md) for equipment, gems and currencies.

## Launch on Arch Linux

Use Git, Godot 4 .NET (the executable must report a Mono build) and the .NET 8 SDK. VS Code OSS is optional. The project uses Godot.NET.Sdk 4.5.1 and targets net8.0 on desktop. The verified cloud toolchain is Godot 4.5.1 .NET and SDK 8.0.428 on Debian Linux. Other versions, including the Arch 4.8 and .NET 11 combination, need local verification. Substitute your editor binary name as needed.

Run from the checkout containing project.godot. In the prepared cloud shell first run `source /workspace/tools/activate`.

```sh
git switch hybrid
godot-mono --version
dotnet --list-sdks
dotnet build DarkARPG.sln
godot-mono --headless --import
godot-mono --path .
```

Alternatively run `godot-mono --editor --path .` and press F5. The Compatibility renderer uses a 1280 × 720 canvas, a 1600 × 900 initial window and canvas_items scaling.

## Android controls

Play in landscape. Drag the lower-left joystick to steer and lift your thumb to stop. Small movements walk slowly. Hold the stick while aiming with a second finger. You can also tap open ground to walk straight toward it. Tap **Interact** near a portal, NPC, chest or exit. Hold **Attack** or an assigned skill to repeat against the nearest visible enemy. Drag from that button to aim manually. Tap an empty slot to assign a socketed skill, tap an aura to toggle it and use **Swap bar** for the other four slots. Tap flasks and trinkets to use them. Android Back works like Escape during a session.

Use `godot-mono --path . -- --touch` to show the layout on desktop. The Android export preset requires .NET 9 and matching Godot .NET export templates.

## Play the hybrid build

1. Create a named Warrior, Ranger or Mage and choose a difficulty. Walk around the safe Refuge with WASD or the arrow keys. Enter the amber **The Vigil** portal on the left by pressing **Space** nearby. In combat, aim with the mouse and hold right-click for your class attack. Warriors thrust at one nearby enemy in front of them. Rangers shoot a physical arrow and Mages fire a wand bolt. Both stop at the first enemy. Buy **Auto Cast** from Mara for 10 gold and link it to an assigned skill to target nearby visible enemies automatically. Dodge the marked attack zones. Hexers cast fire mortars, lightning bolts, ice rings, pulsing chaos pools or healing spells. The Warden cycles through a triple blast, a lightning line and a close-range cold shockwave.
2. Collect green shards for character XP and healing. The XP bar previews your level after extraction. At base speed, Swing repeats every 0.64 s, Bow Shot every 0.72 s and Arcane Bolt every 1.04 s. Gear and Dexterity affect those intervals. Esc pauses the encounter and offers a way to abandon it.
3. Clear the packs and defeat the Warden. Follow the gate indicator and press **Space** nearby. The last gate secures gold, gear, permanent XP and mastery. Walk near dropped gear to collect it. Open **I** to inspect pending gear, orbs and gold under **Portal loot**. Extract to use them and keep your shard XP. Death, abandoning or closing mid-run loses pending progress. Death also costs 10% of a character level, capped at the start of the current level.
4. Back in the Refuge, approach a resident and press **Space**. Mara trades gear and gems. Bram identifies, crafts, recycles and sells gear. Vey sells permanent upgrades from 24 to 30 slots for 100 gold and then to 36 for 350 gold. Vey handles progression and offers world buffs once Eclipse is unlocked. The storage chest includes gear, currencies, gems and a bank. Press **Esc** to close a service.
5. Try **Ash Vault** for two to four connected chambers. Extract from The Vigil to unlock **Eclipse** with extra enemies, increased incoming damage and double gold.
6. Press **Space** at the red **Gauntlet** portal and confirm entry. Clear three chambers with extra packs, 50% more incoming damage and a Warden in each. The final exit offers one bank session for carried items. Leaving closes deposits. Withdraw anytime in the Refuge. Death destroys your entire current backpack, including socketed gems in carried gear, loose gems, gold, materials and currency. Equipped gear, reserve weapons, chest and bank contents stay safe. Store valuables in the chest before entering if you want to keep them safe.

Energy shield begins recharging after two uninterrupted seconds out of combat. The red orb shows life. The blue orb shows current and total mana. Toggle socketed auras in **K** or assign them to a HUD key. Each active aura locks the top 25% of the mana orb with a hatched band beneath the energy shield overlay. The upper-left panel shows mob level, starting at your character level and increasing by one per chamber. Each mob level above 1 adds 8% health and 5% damage to the encounter values, rounded up. The XP bar displays your permanent player level. The gold XP bar tracks character progress in the Refuge and run progress during expeditions. The center bar shows your manual attack and four assignable gem slots. Hold **Ctrl** to switch to four additional slots with the same keybinds. Click a slot on either bar to assign a socketed skill. Multiple active gems in one item share compatible supports and have independent cooldowns. The five flask buttons above the skills show bindings and charges. Kills restore one charge per flask. Extraction awards collected XP plus 5 character XP and 1 per four kills, with 30 XP per character level.

### Menus and saves

- **Esc** pauses the game and opens controls, keybinds, HUD visibility, camera zoom, loot filtering and exit options. Press **Esc** to close a panel first.
- **I** opens inventory, **C** character stats, **P** skill talents and the Atlas Tree, and **K** linked gems. Use **Q/E/R/F** for assigned skills, **1–5** for flasks and **6–7** for trinkets. **Space** is the default interaction key. **E** is reserved for the second skill by default.
- In **P**, each of the seven attack skills has four talents. Any class can start any branch. One rank in Power opens Haste and Focus. One rank in either opens the final talent. You can take both. Click to train, right-click to refund for one gold. Each talent has five ranks. Old talent allocations are refunded automatically and class paths are retired. Gear that loses its required attributes moves to your bag or chest.
- **L** opens loot filtering. **Z** toggles pending loot counters. The pickup filter applies to gear drops. Each successful extraction counts as one milestone toward the original trees.
- The title lists new profiles in `user://expeditions/` and the existing `user://expedition-v1.json` profile. Older profiles retain their original base attributes and use the Mage tree. Closing a gear or NPC panel saves the inventory, chest and bank together for that character. Extraction saves secured rewards. Unfinished runs are never saved. Earlier survival characters remain separate. See [design](Docs/GAME_DESIGN.md), [roadmap](Docs/ROADMAP.md) and [performance measurements](Docs/HORDE_BENCH.md).

## Standalone courtyard checks

Launch `godot-mono --path . res://Scenes/Environment/Courtyard.tscn` for the original movement and aiming fixture.


- Walk with WASD or the arrow keys. Up moves toward the top of the screen. Combine two adjacent directions to move diagonally at the same speed.
- Point the mouse anywhere in the playfield. The gold chevron and hood follow aim independently of walking. Walk right while aiming left, then stop and circle the cursor around the character. Centering the cursor on the feet retains the last aim.
- Right-click to fire an Arcane Bolt. Hold to repeat every 0.65 seconds. Aim at the round target to the right of spawn while strafing. A cyan flash confirms a hit. Try shooting through a pillar or from beyond 420 pixels.
- Walk around a lit pillar, try to push through the perimeter, and check that the camera follows smoothly. Pass in front of and behind pillars to inspect occlusion. Resize the window and check cursor alignment.
- Adjust **Speed** on the Player instance in the inspector. The default is 240 pixels per second. Close the window to exit.

## Architecture and status

The default scene, `Scenes/Environment/Courtyard.tscn`, places a reusable `Scenes/Player/Walker.tscn` at (0, 96). WalkerInput reads the four Input Map actions and transforms mouse coordinates into local space. Walker tracks movement, last facing and aim separately and drives a floating CharacterBody2D with a circular foot collider. WalkerView draws a placeholder with Godot primitives. Camera2D follows as a child. Courtyard shares the fixed stone floor, perimeter and Masonry pillars with the previous prototype. The floor sits below Y-sorted actors and obstacles. Only the previous scene requests navigation baking.

The practice target resolves hits immediately. Expedition bolts travel through the room and check each segment against cover and enemies.

The earlier [survival prototype](Docs/SURVIVAL.md) remains available separately with `godot-mono --path . res://Scenes/UI/Main.tscn`. Its features and saved runs are independent of the courtyard.

In the cloud environment Godot 4.5.1 exits import with code 0 but logs an EditorSettings lookup error while disposing editor instances. The headless game launch is separate. Use the runtime checks below to verify the scenes.

## Automated checks

After building, run the expedition and courtyard tests and the retained regression scenes from the project root.

```sh
for test in ExpeditionMenu MobView Refuge Expedition Courtyard ManualShot Movement Attack Skill Hollow Menu; do
  godot-mono --headless --fixed-fps 60 "res://Tests/${test}Test.tscn" || break
done
```

Run `godot-mono --resolution 1280x720 res://Tests/MobViewTest.tscn` with a display to check rendered pixels for all three enemy types and reinforcements. The headless version checks view creation and placement.

The courtyard test drives input through physics ticks and checks normalized travel, independent aim, idle facing, camera tracking, speed, draw order settings and collisions. Headless tests cannot judge animation, contrast, cursor feel or actual occlusion. ExpeditionTest replays seeded room layouts and combat, checks separation and projectile cover, then tests extraction, death and ownership against a temporary profile. HordeBench is a separate performance harness.
