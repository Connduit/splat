# Development progress

| Milestone | Status | Scope |
| --- | --- | --- |
| 0 | Complete | Review DarkARPG and selectively migrate to fresh |
| 1 | Complete, player verified | Playable crypt, camera, movement, aim and dodge |
| 2 | Implemented and stress tested | Centralized enemies, grid, crowd movement, spawning and diagnostics |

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

## Proposed next step

Measure the same seeded crowd with sprite updates and rendering isolated,
then decide whether batching is worthwhile. Later candidates include one
manual attack using the grid and a shared approach field for blocked groups.
The order beyond milestone 2 remains open.
