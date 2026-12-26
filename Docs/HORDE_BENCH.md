# Horde performance review

Run from the project root after building and importing. These are development measurements, not minimum hardware requirements.

```sh
godot-mono --headless res://Tests/HordeBench.tscn
godot-mono --audio-driver Dummy --resolution 1280x720 res://Tests/HordeBench.tscn
```

Godot 4.5.1 Mono, Debug build, .NET SDK 8.0.428 on Debian Linux, AMD EPYC 9V74 virtual machine with a four-core quota. The graphical run used an isolated X11 display, Compatibility renderer and **Mesa 25.0.7 llvmpipe software rendering**. V-sync was unavailable. Results on a desktop GPU will differ.

The benchmark uses seed 73, diamond arena bounds in isometric screen space, four pillars and high-health melee enemies. One manual shot stream and automatic targeting run against the approaching pack. The player follows a circle and receives restored life. Each step simulates 1/60 s. After 24 warm-up steps, record 180 samples per load, finishing before the scheduled reinforcement. Report p50 / p95 / p99 milliseconds, rounded. The provisional comparison threshold is 16.67 ms p95 for 60 FPS. No hardware budget has been agreed.

## Simulation only

Headless wall time per Battle.Tick includes shared route guidance, collision checks, separation, targeting, attacks and projectiles. The baseline checks every pair. The optimized path uses 32-pixel cells and checks adjacent buckets within the same 28-pixel separation radius. Both paths remain available in the harness.

| Enemies | All pairs | Grid |
| --- | --- | --- |
| 200 | 2.92 / 4.61 / 6.66 | 0.29 / 0.60 / 1.91 |
| 500 | 17.35 / 25.19 / 32.66 | 0.85 / 1.18 / 1.43 |
| 1,000 | 72.15 / 98.21 / 119.32 | 2.33 / 3.64 / 12.06 |

The first baseline miss was 500. No grid miss was observed through 1,000 in this short replay. Both used about 10 managed bytes per tick on the calling thread. These times exclude the scene tree, rendering and Godot body physics.

## Rendered replay

Time between process frames includes movement, camera, terrain, Y-sorted actors, projectile trails, warning circles and hit effects. It omits the town, HUD and sound playback. The first run drew each Shade with individual polygons. The second shares the local Shade SVG across ordinary enemies and retains primitive drawing for specials and hit flashes.

| Enemies | Primitive art | Shared sprite | Final frame draws before → after | Managed bytes/frame before → after |
| --- | --- | --- | --- | --- |
| 200 | 39.97 / 71.13 / 96.02 | 27.73 / 55.96 / 104.65 | 2,738 → 1,375 | 28,260 → 2,440 |
| 500 | 71.49 / 107.29 / 149.86 | 31.14 / 42.66 / 112.86 | 4,852 → 1,424 | 68,949 → 870 |
| 1,000 | 110.03 / 170.04 / 311.71 | 41.02 / 56.30 / 105.55 | 8,352 → 1,472 | 130,647 → 4,221 |

Both graphical runs missed the provisional target at 200. The 200-enemy p99 regressed despite the median improvement. Single short runs are sensitive to scheduling and JIT work. Allocations use the current managed thread and include the frame waiter, excluding native and GPU memory. Repeat on the target Arch Linux GPU before setting encounter limits. Inspect persistent floor draw cost, overlapping warnings and late-pack clustering with longer mixed encounters. Gameplay uses small packs independently of these stress loads.
