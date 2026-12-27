# Development progress

| Milestone | Status | Scope |
| --- | --- | --- |
| 0 | Complete | Review DarkARPG and selectively migrate to fresh |
| 1 | Complete, player verified | Playable crypt, camera, movement, aim and dodge |
| 2 | Implemented and stress tested | Centralized enemies, grid, crowd movement, spawning and diagnostics |
| 3 | Implemented and playtested | Shared damage, weapons, projectiles, enemy attacks and defeat |

## Milestone 2 evidence

Linux cloud desktop, Godot 4.5.1 .NET debug build. Short overlay samples
at 1,000 enemies showed 8 FPS and 129.3 ms/frame with repeated shape drawing.
After sharing a sprite texture and slowing compressed groups, a sample showed
11 FPS and 88.3 ms/frame with a 1.70 ms simulation tick. Clearing returned
27 FPS and 37.7 ms/frame. These are separate observations with different
crowd layouts, not controlled averages. The frame cost extends well beyond
AI. Sprite synchronization, sorting and rendering need separate profiling.

The fixed-step headless crowd scene measured 1.998 ms per simulation tick
including 0.013 ms AI over 480 ticks after 120 warmup ticks. Average distance
to the player fell from 509.8 to 265.9 units. At the final sample no pair
was closer than 14 units. These timings exclude rendering and manual spawning.
A second run averaged 1.711 ms including 0.011 ms AI.
No Windows or target gaming hardware measurements yet.

## Milestone 3 evidence

Live Linux cloud debug build, approximately 4.1 seconds of held attack per
fresh wave. These are HUD samples at release. Kills reduce active counts.

| Weapon | Spawned | Remaining | HP dealt | FPS | Frame ms | Simulation ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Sword | 200 | 166 | 1140 | 18 | 56.5 | 0.29 |
| Bow | 500 | 488 | 360 | 19 | 52.0 | 0.68 |
| Staff | 1000 | 883 | 3510 | 19 | 53.2 | 1.22 |

Also observed contact damage, critical numbers, defeat and full revival.
After these samples, added configurable piercing for direct shots and
checked it in CombatTest. Default weapons remain single-impact.
The samples are neither sustained benchmarks nor target hardware measurements.

## Proposed next step

Add one telegraphed enemy attack with a visible windup and recovery so the
player can dodge deliberately. Keep the existing pipeline and measure dense
encounters before changing rendering or adding more attack types.
