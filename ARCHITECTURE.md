# Splat architecture

## Running systems

Godot owns the scene, player physics and presentation. MovementInput samples
commands. MovementState resolves intent and dodge timing. Player moves a
floating body with feet collision. Adventurer and FollowCamera present it.

Crypt registers pillar positions with CryptBounds while building Masonry.
Mapping (x,y) to (x+2y,x-2y) turns this room's diamond footprints into
squares. Enemy feet use conservative padded squares and the inner wall
boundary. Projection lets enemies slide along faces. Direct pursuit can stall
at corners or behind cover. Arbitrary obstacle shapes need a different solver.

EnemyArena runs the following on one physics thread in crypt-local coordinates.

1. EnemySpawner accepts a definition, player position and batch size. It
   samples a seeded annulus, rejecting occupied or blocked points. Attempts
   are bounded, so check the returned count. A director can call Spawn directly.
2. EnemySimulation stores mutable structs in a dense array. Immutable
   EnemyDefinition records supply speed and health. IDs increase for the
   lifetime of the simulation. Despawn swaps in the last slot and reindexes.
   Use IDs across updates and TryGet for snapshots. Clear removes all IDs.
3. One sixth of the array chooses pursuit or holding each tick. Every tick,
   each local contact contributes equal and opposite soft pushes. Compression
   reduces approach speed. Resolve player clearance and crypt bounds, then
   rebuild the grid in linear time using reusable storage.
4. EnemyGrid maps 32-unit cells to index chains. QueryRadius fills a caller's
   List<long> with exact center hits. For future sweeps, query a circle covering
   the segment plus target radius, then filter by segment distance and cover.
5. The render loop synchronizes pooled, Y-sorted sprites with dense slots.
   All share one rasterized Hollow texture adapted from main. No sprite
   owns gameplay state, navigation or a physics callback.

## Future decisions already agreed

Use Resources and structured definitions with reusable C# behaviors. Prefer
direct calls, typed events and queues where appropriate. Combine seeded layout
generation with handcrafted content. Use versioned JSON persistence. Consider
threads only after profiling. No full ECS or multiplayer infrastructure today.
