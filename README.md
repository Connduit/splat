# DarkARPG · hybrid

DarkARPG is a single-player, 2D isometric dark fantasy action RPG. This branch opens at the Refuge. Build a loadout, fight through chambers, choose temporary upgrades and return with secured loot.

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

## Play the hybrid build

1. Walk around the safe Refuge with WASD or the arrow keys. Enter the amber **The Vigil** portal on the left by walking into it or pressing **E** nearby. In combat, aim with the mouse and hold right-click to fire. A blue seeker also fires at a nearby visible enemy. The red circles shrink toward impact. Move clear before they close.
2. Collect green shards for run XP and healing. Pick one of three upgrades each run level. Combine Ember and Echo to evolve your manual attack into Triad. Esc pauses the encounter and offers a way to abandon it.
3. Clear the packs and defeat the Warden. Follow the gate indicator and press **E** nearby. The last gate secures gold, gear, permanent XP and mastery. Death, abandoning or closing mid-run loses pending progress.
4. Back in the Refuge, approach a resident and press **E** or **Space**. Mara buys and sells wands. Bram recycles gear and forges a wand for 25 gold or three shards. Equipped and socketed gear is protected from sale and recycling. Vey allocates permanent points to Vitality or Focus. Open the chest or press **I** to equip gear, replace supports and access the bank. Press **Esc** to close a service.
5. Try **Ash Vault** for two to four connected chambers. Extract from The Vigil to unlock **Eclipse** with extra enemies, increased incoming damage and double gold.

The red orb shows life and the blue orb tracks XP toward the next run level. The center bar shows manual and automatic abilities. Twin Sun is a possible boss drop that doubles seeker projectiles.

The single expedition profile uses `user://expedition-v1.json`. Town changes and extraction are saved immediately. Unfinished runs are never saved. Earlier survival characters remain separate. See [design](Docs/GAME_DESIGN.md), [roadmap](Docs/ROADMAP.md) and [performance measurements](Docs/HORDE_BENCH.md).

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
for test in MobView Refuge Expedition Courtyard ManualShot Movement Attack Skill Hollow Menu; do
  godot-mono --headless --fixed-fps 60 "res://Tests/${test}Test.tscn" || break
done
```

Run `godot-mono --resolution 1280x720 res://Tests/MobViewTest.tscn` with a display to check rendered pixels for all three enemy types and reinforcements. The headless version checks view creation and placement.

The courtyard test drives input through physics ticks and checks normalized travel, independent aim, idle facing, camera tracking, speed, draw order settings and collisions. Headless tests cannot judge animation, contrast, cursor feel or actual occlusion. ExpeditionTest replays seeded room layouts and combat, checks separation and projectile cover, then tests extraction, death and ownership against a temporary profile. HordeBench is a separate performance harness.
