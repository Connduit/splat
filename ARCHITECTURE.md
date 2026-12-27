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

## Combat

MovementInput reads the attack action. Player supplies aim, dodge and life
gates. EnemyArena passes an AttackCommand into CombatSystem after crowd
movement. The command can also come from a non-input caller. A shared
cooldown prevents swapping to bypass recovery. Weapon records hold immutable
data. Loadout enforces slot and hand occupancy. Live projectiles snapshot
weapon and source damage at launch. CombatView consumes typed hit, swing
and impact notifications. Feedback is capped at 128 simultaneous effects.

CharacterStats contains immutable Stat inputs. Value evaluates base times
(1 + summed additive fractions) times the product of independent factors.
Use UpdateStats to replace a snapshot and clamp current HP to the new maximum.
Combatant owns a ResourcePool adapted from main. ID zero denotes the player.
Positive IDs belong to the arena. Died fires once until explicit restoration.

1. Add the inclusive weapon roll to attacker base damage. Enemy contact uses
   the same path with no weapon roll. Apply additive and multiplicative bonuses.
2. Roll separately per target against crit chance clamped to [0,1]. On success
   multiply by the crit multiplier with a minimum of one.
3. Physical damage alone retains 100 / (100 + max(armor, 0)). All types then
   retain 1 minus their own resistance clamped to [0,1].
4. Round once to nearest integer (ties to even), clamp to available HP and
   report actual loss. Zero damage is possible. Batch-remove dead IDs and
   rebuild the spatial index once before resolving surviving enemy attacks.

Arc and blast queries filter nearby centers by angle and cover. Projectiles
query a circle enclosing each swept segment, then intersect 13-unit hit circles
in travel order. CryptBounds clips paths at the first wall or pillar. Direct
shots support MaxHits with a per-shot ID set only when piercing. Blasts replace
direct hits and end the shot. Shots are value records in a reusable list.
Enemy attacks query the grid around the player and check individual reach,
cover and cooldown. Avoid ranges below the 26-unit crowd clearance.
