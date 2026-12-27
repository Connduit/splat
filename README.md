# Splat

Open this folder in VS Code with .NET SDK 8 and Godot 4.5.1 **.NET**.
On Arch Linux, point the editor integration and the command below at the
.NET executable. The standard Godot binary cannot run C#.

```sh
dotnet build
godot --headless --import
godot --headless --fixed-fps 60 Tests/MovementTest.tscn
godot
```

In this cloud workspace, first run `source /workspace/sdk/activate` and
substitute `"$GODOT"` for `godot`. The local SDK uses the engine's bundled
NuGet packages. These tools live outside the checkout.

## Milestone 0 — migration review

The starting fresh commit c542f5b was empty. DarkARPG on main (7eaa13f)
split scenes and scripts by feature and included combat, individual Hollow
nodes, builds, inventory, crafting, run saves, touch UI and engine tests.
Player combined movement with combat and progression. MovementInput also
handled navigation and scanned scene children for targets. Crypt combined
geometry with spawning and loot. Importing these entire scripts would tie
movement to unrelated systems and carry forward per-enemy processing.

Keep the compatibility renderer, canvas scaling, input bindings, player scene,
feet collision, hand-drawn warrior, icon, seeded floor and masonry. Extract
only the room and movement paths. Revisit the old skill, gear and save code
with its tests when those features are scheduled. Click routing, touch,
class selection and combat are outside this slice.

## Milestone 1 — playable crypt

MovementInput samples a world-space aim direction and movement into an
immutable MovementCommand. MovementState owns facing and dodge timers.
Player applies velocity through Godot physics and owns the resolved position.
Adventurer draws the result. Camera2D smooths tracking and FollowCamera
handles wheel zoom independently. The scene runs on one gameplay thread.

Future work should keep definitions (Resources or structured data) separate
from runtime stores and reusable C# behaviors. Use direct calls for local
changes and typed events or queues at system boundaries. Centralize enemy
updates with scheduled decisions and a shared spatial index for targeting,
contacts and separation. Profile before threading. Reserve seeded room
assembly from handcrafted pieces and versioned JSON saves for later milestones.

### Manual play check

1. Walk with WASD and arrows. Compare straight and diagonal speed. Stop
   abruptly and watch the camera ease to rest.
2. Circle the mouse while strafing. The face and gold marker should track
   the cursor independently of travel, including after wheel zoom.
3. Scroll both ways to the 0.75× and 2× limits. Check framing and readability.
4. Walk into the central pillar and outer walls, then slide along their edges.
5. Press Space while moving and reverse direction mid-dodge. The cyan ring
   should accompany a locked burst. Stand still and dodge toward the mouse.
   Check that holding Space does not repeat, a second tap within 0.6 seconds
   is ignored and a later tap works. Try dodging through a pillar.

The universal dodge is movement only (720 units/s for 0.15 seconds).
There is no damage or invulnerability system. Manual feel and Windows
compatibility remain to be checked. Next, try a single stationary target
to validate aim and wall occlusion before adding enemy simulation.
