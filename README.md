# DarkARPG

A single-player, isometric dark fantasy action RPG prototype. Left-click the floor to walk to the gold marker, or hold the left mouse button to steer. Release to finish the current route. Override the route with **WASD** or the **arrow keys**. Combine adjacent directions to move diagonally. Release the keys to stop while retaining the last facing direction.

## Build and launch on Arch Linux

Use Git, the .NET 8 SDK and the Godot **4.5.1 .NET** Linux editor. VS Code OSS is optional. Verify that the editor version includes `mono` and that `dotnet --list-sdks` includes 8.x. If your executable has a different name, substitute its path for `godot-mono` below. Run from the directory containing project.godot.

```sh
godot-mono --version
dotnet --list-sdks
godot-mono --headless --editor --import
dotnet build DarkARPG.sln
godot-mono --path .
```

Alternatively open the project with `godot-mono --editor --path .` and press F5. In the prepared cloud shell, first run `source /workspace/tools/activate` to select the installed tools and bundled Godot package feed.

## Inventory and passive skills

Press **I** to equip one weapon, armor piece and charm from six starter items. Click an equipped item to remove it. Drink a potion to recover up to 35 health. You start with two potions.

Press **P** to open the shared passive tree. Start with three points. Each node costs one point and requires a connection to the central starting diamond or a learned parent. Any branch can unlock Eclipse. Use **Refund All** to try another build for free.

Each Hollow grants one point and one potion. Damage bonuses increase each sweep, armor reduces each hit to a minimum of one damage, and speed bonuses add together. Both panels pause gameplay. Esc closes them. Gear, potions and skills survive respawns and reset when you leave the run. I and P are reserved for these panels.

## Crypt encounters

Five skeletal Hollows patrol the crypt and chase nearby players. A red circle warns of a strike. Leave the circle within 0.45 seconds to avoid taking 8 base damage. Right-click to sweep around your character for 10 base damage per hit, with 0.4 seconds between swings. Each Hollow has 30 health. Pillars block melee hits.

At zero health you return to the entrance with full health. Surviving Hollows return to their patrols. Defeated ones stay gone until you start another run.

## Design and status

The main scene is Scenes/UI/Main.tscn. Choose **New Character**, enter a name (1–18 characters), select Warden, Ranger or Mystic, and pick a mantle color. The preview and player share the Adventurer renderer. Classes are cosmetic and leave movement unchanged.

**Enter Crypt** starts at the spawn point. The bottom HUD shows current and maximum health (100) and mana (50). Hover over the four empty ability slots (Q, E, R, F) to check their assignment. The basic melee sweep uses the right mouse button and costs no mana. Clicking a slot does not move your character.

**Esc** pauses the game. Press it again or choose Resume to continue in place. In submenus, Esc goes back.

- Controls lets you select a direction and press a letter or number to replace its primary binding. Arrow keys stay available. Esc cancels key capture.
- Settings toggles the HUD and cycles camera zoom through 100%, 125% and 150%. Settings and bindings last for the session.
- Exit to Main Menu and Quit Game both ask for confirmation before discarding the run.

The character form retains your choices until you quit. There are no disk saves yet.

Scenes/Environment/Crypt.tscn remains playable on its own. Crypt projects grid coordinates onto 128 × 64 diamonds. Masonry creates static collision polygons matching each block's footprint. The scene sorts by foot position for depth. All graphics are drawn locally with Godot primitives.

MovementInput reads the Input Map and routes clicks through a navigation mesh baked from masonry footprints. Player drives a floating CharacterBody2D and exposes Speed in the inspector (240 pixels per second by default). Motion follows screen directions at constant speed, including diagonals. Adventurer draws the hooded placeholder from facing state. The child Camera2D follows the player. The Compatibility renderer scales a 1280 × 720 canvas to a 1600 × 900 initial window.

## Validation

After building, run the main scene briefly and exercise the real player and level at 60 physics ticks per second.

```sh
godot-mono --headless --quit-after 10
godot-mono --headless res://Tests/MenuTest.tscn
godot-mono --headless --fixed-fps 60 res://Tests/MovementTest.tscn
godot-mono --headless --fixed-fps 60 res://Tests/HollowTest.tscn
```

Expect a PASS line and exit code zero from each test. Manually check key responsiveness, camera tracking, visibility behind pillars and sliding along the perimeter. Check the warning circle and attack timing in a live encounter. Next, add directional idle and walk animations and tune movement through playtesting.
