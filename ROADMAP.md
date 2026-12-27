# Development progress

| Milestone | Status | Scope |
| --- | --- | --- |
| 0 | Complete | Review DarkARPG and selectively migrate to fresh |
| 1 | Complete, player verified | Playable crypt, camera, movement, aim and dodge |
| 2 | Implemented and stress tested | Centralized enemies, grid, crowd movement, spawning and diagnostics |
| 3 | Implemented and playtested | Shared damage, weapons, projectiles, enemy attacks and defeat |
| 4 | Implemented and playtested | Manual and automatic skills, Mana, statuses, modifiers and triggers |
| 5 | Implemented and playtested | Survival, encounter phases, XP pickups, run upgrades and results |
| 6 | Implemented and playtested | Run equipment, weighted affixes, drops, inventory and salvage |
| 7 | Implemented and playtested | Sunken Vault, connected rooms, pressure, extraction, secure gear and session rewards |
| 8 | Implemented and playtested | Persistent profiles, Haven, permanent progression, stash, trade and tempering |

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

## Milestone 4 evidence

Godot 4.5.1 .NET Linux cloud debug window. Each wave started after clear,
heal and Mana refill. Fired Z, held sword attack, used X and Z, then held
attack again with all four automatic slots enabled. These are individual
HUD samples after kills, not sustained averages or full-population timings.

| Spawned | Remaining | Damage dealt | FPS | Frame ms | Simulation ms |
| ---: | ---: | ---: | ---: | ---: | ---: |
| 200 | 132 | 2238 | 9 | 114.7 | 0.30 |
| 500 | 401 | 3428 | 18 | 55.6 | 3.42 |
| 1000 | 895 | 3627 | 12 | 83.3 | 1.16 |

Also checked defeat, revival, boosted projectiles, loadout editing and
automatic casting controls. SkillTest checks exact intervals, modifiers,
stacking and trigger guards. CrowdTest disables automatic spells to keep
the original movement benchmark population fixed.

## Milestone 5 evidence

Linux cloud debug HUD samples. Used phase skips and injected enemies in
the middle and final phases. The last sample included acquired Frost Nova
and Healing Aura with the staff and 103 active statuses.

| Phase | Active | FPS | Frame ms | Simulation ms |
| --- | ---: | ---: | ---: | ---: |
| Awakening | 11 | 16 | 61.4 | 0.02 |
| Siege | 239 | 7 | 135.3 | 0.50 |
| Ash King | 968 | 11 | 88.9 | 1.95 |

Reached 1,000 active enemies. These samples are not sustained benchmarks.
Observed XP drops and leveling, two queued choices from 100 XP, both mouse
and keyboard selection, two Second wind stacks, defeat and restart.
Verified the timer alone did not win, then used a debug lethal hit to
check victory. A normal uninterrupted ten-minute run remains unverified.
SurvivalTest exercises the timer in both objective orders, seeded choices,
pickup consolidation, pause, overflow, stale offers and restart isolation.

## Milestone 6 evidence

Linux cloud debug build, Godot 4.5.1 .NET. Manually generated a rare
buckler, checked its tooltip, equipped and removed it, collected another
drop, stowed the shield by switching to a bow, checked invalid offhand
rejection and salvaged one for four iron. Filled the 20-slot pack from
enemy drops, saw the full warning, equipped two daggers and an epic helmet,
then entered Survival and chose a level-up. Training controls were absent
and the pack and materials reset.

During a 1,000-enemy training fight, the HUD showed 14 FPS and 2.70 ms
simulation at 923 enemies, then 22 FPS and 1.50 ms at 613. Labels can overlap
in a pile. Headless ItemTest measured 16.62 ms for 1,000 lethal strikes
with duplicate attempts and guaranteed gear and stack drops, including
XP and combat callbacks. Scanning 1,000 remaining items for automatic
collection averaged 0.0184 ms over 600 sweeps. These are individual samples.
The burst excludes rendering and dead enemy cleanup. Long-run accumulation
and Windows remain unmeasured.

All six regression scenes passed. ItemTest checks 3,000 seeded pairs,
eligibility, capacity, ownership, salvage, repeated swaps, skill area and
cooldown stacking. SurvivalTest also checks pickup, pause and restart isolation.

## Milestone 7 evidence

Linux cloud desktop, Godot 4.5.1 .NET debug. Walked into a solid wall,
then along the corridor on seed 548210083. Cleared the first group and
reinforcements, selected Iron heart and extracted an Ash Bow and four
gold at the Waygate. Replayed the same layout with starting HP restored.
Used room teleports and simulated death to verify a secured rare Signet
survived. Replacing that owned ring with another fresh Signet and dying
lost one ring and preserved the vault balance. The final exit retained a
Signet using the objective shortcut. Returned to Survival and observed
waves and Fireball. An uninterrupted full clear remains unverified.

Observed 24 FPS and 1.46 ms simulation with 921 injected and encounter
enemies, then 27 FPS and 1.72 ms with 923 crowding two corridors. A
headless 985-enemy sample averaged 2.169 ms per step over 240 ticks.
These are short samples and exclude sustained hardware profiling.

DungeonTest checks 100 seed and configuration pairs, connectivity, enemy
pursuit, ownership, overflow, channel cancellation, repeated settlement,
restart and temporary cleanup. It teleports between rooms and deals lethal
combat hits to verify all five goals without the objective shortcut.
All seven regression scenes passed. Windows and disk persistence are untested.

## Milestone 8 evidence

Linux cloud desktop, Godot 4.5.1 .NET debug, isolated playtest slot. Created
Aster, walked to the merchant, bought and sold gear, tempered a Signet from
2% to 4% crit, salvaged a dagger, deposited and withdrew the Signet and
equipped it. Entered seed 548210083 through Haven, cleared eight enemies,
chose temporary Vigor, extracted an Ash Bow and three gold, then returned
with 108 permanent XP. Health reset from 335 to 305. Spent Strength and
Vitality points, learned Heart, assigned Whirlwind and stashed the bow.

Exited and reopened Splat. Continue restored the bow, level, currency,
ring and 350 maximum health. Cast Whirlwind in a new dungeon. Teleport
and simulated death checks retained secured rare Treads and lost an
unprotected rare Silk Coat in separate runs. Entered Survival and checked
its defeat result. Restored a valid backup through the menu.

All eight regression scenes passed. ProfileTest separately checks corrupt
JSON, missing content, backup recovery, migration, identity and roll
preservation, transaction failures, interruption, duplicate settlement,
overflow, cap and refunds. Windows, power loss during file replacement and
a full persistent Survival victory remain unverified.

## Proposed next step

Add a telegraphed elite attack with a visible windup, dodge window and
recovery. Use the existing Warden encounter to test readability and
balance with both fresh and progressed characters.
