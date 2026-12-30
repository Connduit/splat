# Development progress

| Milestone | Status | Scope |
| --- | --- | --- |
| 0 | Complete | Review DarkARPG and selectively migrate to fresh |
| 1 | Complete, player verified | Playable crypt, camera, movement, aim and dodge |
| 2 | Implemented and stress tested | Centralized enemies, grid, crowd movement, spawning and diagnostics |
| 3 | Implemented and playtested | Shared damage, weapons, projectiles, enemy attacks and defeat |
| 4 | Implemented and playtested | Manual and automatic skills, Mana, statuses, modifiers and triggers |
| 5 | Implemented | Five-minute Easy and ten-minute Classic Survival, encounter phases, XP pickups, run upgrades and results |
| 6 | Implemented and playtested | Run equipment, weighted affixes, drops, inventory and salvage |
| 7 | Implemented and playtested | Sunken Vault, connected rooms, pressure, extraction, secure gear and session rewards |
| 8 | Implemented and playtested | Persistent profiles, Haven, permanent progression, stash, trade and tempering |
| 9.2 | Implemented and playtested | Six classes, primary resource rules, multi-character profiles and migration |
| 9.3 | Implemented and playtested | Eighteen paths, secondary foundations, class synergies and respecialization |
| 9.4 | Implemented, balance and hands-on review pending | Ranked talents, mastery, specialization progression and v4 saves |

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

## Milestone 9 readiness

The core profile loop is playable for internal MVP testing. At entry, enemies
shared contact damage, bosses lacked phase mechanics, diagnostics dominated
the HUD and settings offered hints alone. Existing movement, spatial queries,
skill triggers, inventory, procedural layouts, settlement and save version 2
remain in use. The new roles, boss patterns, feedback and settings address
the biggest gaps. Balance is provisional. Preserve the bow's single-target
advantage and the staff's splash until more builds have been compared.

### Playtest evidence

On the Linux cloud desktop with isolated saves, created Aster in slot 2,
bought Treads, tempered them from +7% to +9% movement, transferred them
through the stash and equipped them with a staff. Rebound Fireball to Y.
Fought an elite with manual attacks, Fireball and automatic Chain Lightning,
chose Surge and Healing Aura and died with 30 kills for 25 permanent XP.
Used wave skips. The player could be obscured by crowded slams, so the
actor now draws above ordinary effects and warning fills are lighter.

In Vault seed 1573485273, used debug room travel, fought the Gallery with
staff and bow, took Honed Edge, collected Uncommon Grips and extracted
through the Waygate with four gold and 108 XP. Equipped Whirlwind at level
two. Skipped waves, cleared surrounding mobs and used healing to isolate
the King. Saw all three phases and defeated him with normal attacks and
skills for 211 XP. Reloaded at level three with bindings and skills intact.

Immediate victory initially stranded the boss item on the ground. After
the fix a debug lethal hit granted a Sun Stone, 20 gold and 20 iron.
Verified the Grips and Sun Stone together in the pack. Full-pack settlement,
duplicate prevention, fan damage, warning cancellation and phase changes
also have regression coverage. Menu Exit stopped the audio leak warning.
Godot used dummy audio, so audible mix and latency remain unverified.

### Performance

Debug build on Mesa llvmpipe with a requested 960×540 window. Means cover
300 ticks per population. Frame time includes rendering and engine overhead.
Allocation is managed main-thread bytes per tick, including presentation.
Heap samples are snapshots before any forced collection.

| Foes | Loot | Sim ms | Frame ms | Heap MiB | B/tick |
| ---: | ---: | ---: | ---: | ---: | ---: |
| 200 | 100 | 0.55 | 51.06 | 5.3 | 4457 |
| 500 | 250 | 1.08 | 67.37 | 7.0 | 2759 |
| 1000 | 500 | 2.01 | 76.77 | 10.8 | 7687 |

The mixed benchmark peaked at 108 shots, two persistent fields and 1,097
statuses. Fixed-step headless simulation averaged 0.79, 1.45 and 2.67 ms.
A simulated ten-minute Keeper encounter tracked two guards and 18 living
enemies before abandonment. The synthetic test restores HP and forces phases.

### Next priorities

Measure on a hardware GPU and Windows with working audio. Play uninterrupted
ten-minute runs and full Vault clears on fresh and progressed profiles.
Compare melee survivability, healing builds and rewards per minute before
adjusting skills or prices. Improve readability where dense warnings
overlap. Remaining art and sound are provisional. No release certification.

## Milestone 10 • Visual identity

The previous shared Hollow sprite, polygon hero, uniform floors and letter
stations were functional placeholders. Original atlases now provide four
hero directions, seven enemy rows, glyphs and varied slate floors. Pooled
views and the existing warning geometry remain in use. Haven, room thresholds,
sealed gates and boss encounters have dedicated visual cues. Combat values,
room connectivity and collision shapes are unchanged.

Manual Linux checks used isolated saves at 960 × 540 and 1280 × 720. Loaded
Aster, inspected gear and skills, switched weapons and used manual and auto
skills. Debug room travel in seed 132699443 led to a Cloister clear and
Waygate exit with Sword Knot, Fang, four gold, two iron and 108 XP. Reloaded
at level five. Skipped waves to inspect the King, health bar and warnings.
Raised the objective panel after seeing the bottom line touch the edge.
Verified the revised panel, cooldown masks and aiming line with lighting
off at 1280 × 720. Used debug defeat and returned to Haven. Restored lighting.

Rendered mixed benchmark, Mesa llvmpipe, debug build, requested 960 × 540.
Recorded during the art pass before final HUD and material marker tweaks.

| Foes | Loot | Sim ms | Frame ms | Managed heap MiB |
| ---: | ---: | ---: | ---: | ---: |
| 200 | 100 | 0.57 | 41.27 | 5.2 |
| 500 | 250 | 1.02 | 37.60 | 7.0 |
| 1000 | 500 | 2.00 | 49.35 | 10.8 |

Peaks reached 108 projectiles, two fields and 1,097 statuses. These samples
include the boss and atmospheric effects. Frame time is still high for action
combat on software rendering. Measure on target GPUs before changing the
renderer. No isolated GPU or transition timing was collected.

Next, commission or draw fitted armor and weapon poses and separate the
Keeper silhouette. Verify all frame transitions, zoom extremes, full-length
balance and crowded fights on hardware with working audio. This pass adds
no environmental damage rules or independent barrier mechanics.

## Milestone 9.1 — Gameplay Refinement and UI Improvements

Added a player HUD, separate diagnostics, configurable window shortcuts,
gear and character pages, rarity cards, Ember ward and three cast synergies.
[Progression notes](docs/PROGRESSION.md) include the level 1–30 table.

In a 960×540 Linux playtest with an isolated profile, equipped gloves,
selected a bow for comparison, switched between inventory and stats, cast
Fireball and Whirlwind, toggled diagnostics and inspected synergy progress.
Used debug XP to choose Surge by mouse and Frost Nova by number. Elemental
Convergence appeared and reset on the next run. Infernal Orbit qualified
again from saved skills. Later changes to comparison tooltips, debug clear
and legacy binding conflicts received build and scene checks only.

Godot 4.5.1 .NET build and all eight headless scenes passed. The fixed-step
mixed scene measured 0.65, 1.28 and 2.49 ms simulation time at 200, 500
and 1,000 foes respectively. These measurements exclude rendered frame
performance. Next, measure natural level intervals through a complete
Survival run and a Vault run before tuning the quadratic term.

## Milestones 9.2–9.3 • Evidence and remaining work

See [class tuning and path effects](docs/CLASSES.md). In a Linux 960×540
playtest, loaded an older level-five Wayfarer and created all six classes
alongside it. Checked the starter kit and stats on several heroes, the
level-one lock, developer tier unlocks, primary selection across the three
columns for each class, Warrior secondary and passive restrictions, resets,
class synergy and the saved roster after relaunch. Fixed overlapping path
descriptions and checked the new wrapping. Observed Rage, Focus, Essence and
Faith in combat, Juggernaut's initial shield and the Ranger companion.
With debug room travel and the gate override the Paladin extracted from
the Vault, gained 100 permanent XP and reloaded at level two.

The existing ProfileTest now exercises all 18 path mechanics and point rules,
class kits, spending, weapon payouts, migration, switching, deletion and save
round trips. The favorite toggle and final status changes received headless
coverage only. All eight scenes passed on Godot 4.5.1 .NET. Mixed headless
simulation means were 0.59 / 1.23 / 1.94 ms with 200 / 500 / 1,000 enemies.
This benchmark uses the standalone loadout. Individual path frame rates,
Windows, all equipment combinations and full unassisted runs remain unchecked.
Next compare class survivability, resource starvation and boss times using
the same seeds before adding new abilities.

## Milestone 9.1 interface follow-up after classes

Implemented the [shared interface](docs/UI_DESIGN.md), run HUD, item comparisons, progression and service views, map, pause and settings. Added Winter Gale and revised [run XP](docs/PROGRESSION.md).

- Godot 4.5.1 .NET on Linux, debug build and import, eight headless regression scenes and startup smoke check passed. Mixed fixed-step headless simulation measured 0.75, 1.18 and 2.37 ms at 200, 500 and 1,000 enemies with half as many items. These timings exclude GPU rendering.
- Isolated 960 × 540 playtest covered Warrior creation, equipment comparison, skill library, gate, Whirlwind, movement, dodge, debug XP, Fireball selection, Infernal Orbit, pause, settings, cancellation, death, merchant preview and save. At 1280 × 720 checked Continue, equipment icons, passive links, map discovery and extraction with debug travel and gate override.
- Final notification, map subtitle and debug skill shortcut edits received build and headless checks only. Still need a rendered sweep of the remaining classes, specialization purchases, stash, forge, remapping, full-length runs and high-resolution layouts. Measure natural pacing before further balance changes.

## dev3 Haven and combat interface

Moved trade, forging and storage to nearby interactions. Stats, skills and training default to C, K and N. Inventory now relies on comparison tooltips and has larger pack slots. Health and class resources flank the skill bar.

All eight regression scenes passed. An isolated Godot input check exercised proximity, menu shortcuts and in-run skill inspection. Inspected Warrior screenshots of Haven, inventory and Survival at 1280 × 720. Other classes and shield visuals still need a rendered check.

## Milestone 9.4 evidence

Godot 4.5.1 .NET, Linux debug build. Profile, Dungeon, Survival, Item,
Movement, Crowd, Combat and Skill scenes passed. Profile tests cover routes
through 618 nodes, exclusion, secondary limits, credits, refunds, synergies
and Inferno impacts. Route coverage does not establish every modifier's
combat outcome. Scripted rendered navigation exercised training at 1280×720
and 960×540. The small-window script reported an ObjectDB leak on shutdown.
No hands-on campaign or full build comparison was performed.

Mixed headless simulation averaged 0.71, 1.28 and 2.27 ms at 200, 500 and
1,000 enemies respectively. Fixed-step results exclude rendered frame cost.
Next compare matched-seed builds at the two path unlocks and cap, including
the migrated point floor. See [talent system](docs/TALENT_SYSTEM.md).

## Combat resource refinement after 9.4

Implemented three native primary pools, six secondary mechanics, additional
pool unlocks, cost conversions, automatic reserves, HUD indicators and v5 saves.
The graph now contains 622 nodes. The earlier six-resource playtest notes are
historical. Current values and path interactions live in docs/CLASSES.md.

Godot 4.5.1 .NET on Linux, debug build. All eight regression scenes passed.
ProfileTest exercised native mapping, charge gain and spending, expiration,
secondary gating, Mana access and removal, reserves, conversion priority,
all 18 existing path checks and a synthetic v4 file with byte-for-byte archive
verification. Scripted 960×540 creation, K, C and Survival were rendered and
the Warrior screens inspected. No hands-on campaign playthrough.

Final fixed-step mixed headless samples averaged 0.68, 3.00 and 5.10 ms for
200, 500 and 1,000 foes. The preceding run averaged 1.58, 2.42 and 4.29 ms.
The mixed fixture uses training pools. These timings vary with host load and
do not measure GPU time or isolate class overhead. Next compare matched
class runs against a boss, especially Necromancer generation, Warrior idle
recovery and automatic Mana starvation. Check the 1,000-foe timing against
the earlier 2.27 ms sample on an idle machine.

## Interaction and starter gear

Removed dodge and reassigned its talent and specialization effects to every
third connecting weapon attack. Space is the default for stations and loot.
The small clock sits above objectives. Pack and stash cells omit empty indices.
Damaged enemies show health on their pooled sprites. Each new class hero has
one protected weapon. Existing three-weapon saves remain readable.

Godot 4.5.1 .NET build and all eight regression scenes passed, including
starter ownership, Space pickup, collision and third-hit effects. Scripted
960×540 Warrior checks covered inventory, stash interaction and Survival.
The virtual display run reported an ObjectDB shutdown warning.

## Haven and in-game menus

Removed skill and training stations and shortened NPC and stash labels.
Added paired service windows, a left-side dungeon gate and framed previews.
K and N inspect skills and progression during runs. Permanent edits remain
in Haven. Build and all eight regression scenes passed. Scripted Godot checks
at 960×540 opened equipment, stash, merchant, forge, skills, training, talents
and gate, purchased a sword, inspected it at the forge and opened both run
previews. Other resolutions were not visually checked in this pass.

## Inventory dragging and bulk services

Added item dragging, exact-cell unequipping, compatible swaps and bulk
merchant, stash and forge actions. All eight regression scenes passed,
including partial transfers and protection checks. Scripted Godot input at
960×540 exercised gear dragging, stash transfers in both directions, sale
cancellation and all three bulk actions in an isolated profile.

The stash now offers one-click withdrawal across all pages. A full pack leaves remaining items in storage.

## Skill library expansion

36 skills across six class pairs and 18 primary paths. Nine mastery nodes per skill,
892 talent definitions overall. See [skill library](docs/SKILL_LIBRARY.md).
The .NET build and eight Godot regression scenes passed. SkillTest exercised all 36 native
casts, cooldowns, costs and effects plus five combinations. Inspected rendered library,
mastery and in-run panels and used the gameplay action for Cleave during Easy Survival
with Blade Orbit. Other class pairs were checked in simulation.

Godot 4.5.1 Mono headless debug, fixed 60 Hz, CrowdTest with --mixed, 300 sampled
ticks per population after 60 warmup ticks. Mean simulation times were 2.92 ms (200),
2.30 ms (500) and 4.54 ms (1,000). Shared cloud CPU, concurrent workloads and
different projectile loads make these observations unsuitable as frame-rate guarantees.
Peak 1,097 statuses at 1,000 enemies. No GPU timing. Next compare resource uptime,
tome extraction and summon positioning across full runs with each starter pair.

Haven now shows the player HUD and permanent XP. Paused menus use a compact HUD.

Haven now supports double-click item actions, merchant buyback for the current visit and class starter restoration. Version 6 updates old default pairs.

The title menu uses the last save location and omits profile selection and backup inspection. Character deletion uses a modal dialog and supports an empty roster. The player HUD is 10% smaller.

## v0.3 presentation candidate

| Milestone | Current state | Remaining check or work |
| --- | --- | --- |
| 10.1 Standards | In place | Verify Windows export |
| 10.2 Player | Six classes rendered | Extend directional action frames |
| 10.3 Appearance | Registered gear layers and carried weapons | Check mixed kits and portrait parity |
| 10.4 Enemies | Roles, elite and royal cues integrated | Review both bosses through every phase |
| 10.5 Environment | Haven and vault props integrated | Review varied dungeon seeds visually |
| 10.6 Combat | Shared effect families integrated | Review simultaneous summons and traps |
| 10.7 Icons | 36 skill glyphs and shared talent and gear families | Review legibility at minimum scale |
| 10.8 Audio | Synthetic cues and scene loops integrated | Listen on hardware and refine loops |
| 10.9 Performance | Measured, target open | Profile the 1,000 enemy scene on a physical GPU |

See the [validation report and screenshots](docs/V03.md) before release.

## v0.4 itemization candidate

| Milestone | Implemented | Further work |
| --- | --- | --- |
| 11.1 Bases | 34 definitions, new attack profiles and quivers | Distinct held art for shared families |
| 11.2 Affixes | 37 stat rolls, category and family rules | Expand skill-specific rolls after balance review |
| 11.3 Rarity | Six budgets and weighted T4–T1 rolls | Sample endgame distribution |
| 11.4 Uniques | 12 including Spellbreaker's Oath | More conditional effects |
| 11.5 Sets | Four sets of three, two thresholds | Compare mixed outfits with full sets |
| 11.6 Relics | Three accessory relics and three curses | More varied drawbacks |
| 11.7 Sockets | Six crafted runes and three enchantments | Evaluate material costs |
| 11.8 Crafting | 13 recipes plus tempering and salvage | Long-session economy review |
| 11.9 Loot | Targeted tables, saved filters and smith recycling | Further filter usability testing |
| 11.10 Supports | 20 rules, one per skill | Full combination playtesting |
| 11.11 Economy | Gold, iron and dust | Long-run pacing across all paths |

[Report, screenshots and validation limits](docs/V04.md)

## v0.5 world candidate

All eleven areas have playable implementations. Release approval and tuning remain open. [World guide](docs/WORLD_DESIGN.md) links to the rules and authoring references.

| Milestone | Implementation | Remaining review |
| --- | --- | --- |
| 12.1 | Regional survival, both durations, scaled waves and rulers | Class clear times |
| 12.2 | 30 templates, discovery, branch clues and extraction | More distinct silhouettes and room sizes |
| 12.3 | Multi-floor timed delve, retained upgrades, capped scaling and periodic banking | Long-session economy and fatigue |
| 12.4 | Six-room hunt, ward, captain and targeted prize | Additional hunt structures |
| 12.5 | Four siege lanes, bell attackers, defense waves and failure | Natural defense difficulty |
| 12.6 | Eleven-room expedition, seal escape and optional high-pressure raids | Risk and yield curves |
| 12.7 | Three selectable provinces with hazards, props, tint and ambient variation | Dedicated environments and audio |
| 12.8 | Three factions, 15 variants across five shared roles, six elite rolls | Dedicated sprites and further behavioral differentiation |
| 12.9 | Six seeded branch encounters, one per eligible run | Additional secrets, varied placement and weighting |
| 12.10 | Three two-phase captains and three three-phase rulers | Additional attack animations and fight tuning |
| 12.11 | Regional stories and six inscriptions with persistent discovery | Broader lore and environmental storytelling |

### Validation

Godot 4.5.1 .NET debug build on Linux. All eight existing test scenes passed. DungeonTest covers 100 deterministic generation cases, real combat kills with injected damage, wards, six one-time events, pressure, extractions, siege success and failure, hazard avoidance and hits, targeted rewards and two delve floors. ProfileTest covers prior saves and world JSON. Scripted standalone keyboard runs in the Woods reached victory in Survival, Siege and Delve, completion in Hunt and extraction in Exploration and Expedition. These used debug skips, teleports and objective overrides. A disposable main-game profile exercised creation, lock inspection, gate selection, siege entry and abandonment. Reviewed 1280×720 rendered captures of the gate, Crypt siege, Depths expedition and Woods hunt. Fixed a boss bar overlap and checked the revised layout. Full unassisted real-time runs across all 18 combinations remain unverified.

Headless fixed-step sample on this cloud worker, with no rendered FPS inference

- 979 enemies in the vault averaged 3.651 ms per navigation and simulation step over 240 steps.
- 1,000 enemies averaged 4.503 ms per simulation tick over 480 ticks including 0.055 ms of scheduled AI.
- Mixed 1,000 foes and 500 items peaked at 108 shots, two fields and 1,097 statuses. Simulation averaged 5.08 ms and wall time 13.28 ms per frame. The sample reported 13.6 MiB managed heap and 8,326 bytes per tick with zero draw calls.
- A 1,000-item sweep averaged 0.0407 ms. Forced kills and guaranteed drops took 76.6 ms for 1,000.

Next measure natural siege survival, boss duration and extracted rewards on matched builds. Profile rendered frame pacing, generation latency and long delve transitions on reference hardware. Frozen Citadel, Fallen Kingdom, Abyss, multiplayer and interrupted-run resumption remain outside this candidate.

## v0.6 endgame candidate

| Milestone | Implemented | Remaining review |
| --- | --- | --- |
| 13.1 | Level 50, regional return and ruler requirements | Time to reach entry |
| 13.2 | T1–20 in all formats, independent character records | Natural tier pacing |
| 13.3 | 19 seeded rules with exclusivity, format and risk budgets | Outlier combinations |
| 13.4 | Paid add, remove, replace, reroll and attunement | Costs versus natural income |
| 13.5 | Two gated pinnacle hunts, anchored objectives, three combat phases | Full combat tuning and Worldroot |
| 13.6 | Target existing named items, categories and inlaid runes | Acquisition time by build |
| 13.7 | Capped mastery, six choices and paid reset | Compare allocation value |
| 13.8 | Shared renown and two to five preset slots | Additional noncombat convenience |
| 13.9 | Escalating delves and optional Abyssal Survival checkpoints | Long-session resource use |
| 13.10 | Named equipment and talent presets with detached activation preview | Cross-path switching uses manual atlas reset |
| 13.11 | Existing gold, iron and smithing sinks, bounded drops and rarity | Longitudinal economy testing |

See [endgame guide](docs/ENDGAME.md) for rules and debug entry. All tuning is provisional. Account-wide progress grants convenience. No online, seasonal, trading, new class or campaign systems were added.

### v0.6 verification notes

Godot 4.5.1 .NET, Linux debug build. Tests use the existing scenes. Seed coverage includes 2,880 combinations across the six routes, three regions and 20 tiers. The pinnacle tests trigger both pairs of beacons, check warnings and health transitions, then inject damage and complete the exit. Tier 20 probes across all 18 specializations dealt damage with their starter pairs in short fixed-step encounters. These checks exercise startup and combat, with no conclusions about comparative clear speed or full build balance.

Standalone keyboard runs at T20 in the Woods used rush and ward with seed 125. All six reached the expected result screen using debug shortcuts. The Haven script used a disposable profile and debug grants. It inspected the locked gate, allocated mastery, created and activated a build, edited a contract, entered the Crypt hunt and abandoned it. Reviewed 1280×720 captures. Manual unassisted clears, sustained class comparisons, real-time rendering benchmarks and multi-hour endless runs remain open.

| Headless sample | Simulation | Total wall per frame |
| --- | ---: | ---: |
| 1,000 basic enemies over 480 ticks | 4.512 ms | — |
| 979 enemies on the room navigation test | 4.093 ms | — |
| 1,000 mixed enemies and 500 items | 8.28 ms | 22.45 ms |
| T20 mixed with 96 elites, 1,000 total enemies and 500 items | 8.77 ms | 24.27 ms |

The T20 mixed scene uses five modifiers on the enemy simulation, with peaks of 223 shots, two fields and 1,096 statuses. It measured 14.1 MiB managed heap and 8,383 allocated bytes per tick. The 1,000-item sweep averaged 0.0453 ms. These cloud samples exclude rendering and miss the 16.67 ms total frame target in both largest mixed cases. Next profile projectile and status processing, visual synchronization and per-tick allocations on reference hardware, then compare natural tier income and clear times using matched gear.

Final build succeeded with zero warnings and errors. All eight suites passed across the integration run and corrected ProfileTest rerun. The profile checks include a stripped v9 fixture and byte-for-byte archive, all focus options, three accelerated Abyssal rounds, one-time settlement, missing gear and failed payment rollback. The initial Abyssal fixture lacked the preceding tier unlock. The corrected test starts at T19 and checks the T20 banked duration of 840 seconds.

## v0.6.1 • Post-playtest refinement

[Implementation report, verification and remaining playtest work](docs/V061.md). Continue tuning portal clarity, audio and material income with real runs before moving into v0.7.

## v0.7.1 • Character and skill expansion

Milestones 15.1–15.9 have implementations on dev5. See the [release report](docs/V071.md) for the coverage matrix, headless and manual checks, and remaining balance work. The project is single-player. Multiplayer is off the roadmap. The next playtest should compare progression speed, elite time to kill, companion uptime and sustain across equivalent dungeon seeds.

## v0.7.2 • Equipment and crafting

Milestones 16.1–16.9 are implemented on dev5. See the [coverage and validation report](docs/V072.md). Remaining release work includes extended manual economy runs, comparison of drop rates across formats and playtesting hybrid support combinations.

## v0.7.3 • World and enemy expansion

[Release candidate on dev5](docs/V073.md). Regional content, encounter behaviors and progression integration are available for testing. Keep balance, high-density visual checks and full manual runs open before sign-off.

## v0.8.1 • Advanced gameplay depth

[Release candidate and validation checklist](docs/V081.md). Combat reactions, path choices, branch trials, regional mastery, ruler seals and debug samples are implemented. Manual progression, balance and rendered crowd checks remain open before v0.8.2.

## v0.8.2 • Hub and character customization

[Release candidate and test plan](docs/V082.md). Shared vault tabs, alchemy, appearance and outfit links, the archive, lifetime records and practice are available on dev5. Full manual progression and economy checks remain open. Schedule modular portraits, additional equipment silhouettes, distinct stalls and animation polish for v0.8.3.

## v0.8.3a • Asset pipeline and standards

[Foundation and playable study](docs/V083A.md). Shared pose, layer, effect and sheet contracts are integrated alongside the first icon and environment samples. Keep hardware performance checks and multi-resolution inspection open. For v0.8.3b, prototype a registered modular head and garment set across four directions and test all grips and dye masks before expanding the roster.

## v0.8.3b • Characters, equipment and animations

[Implementation, changelog and open checks](docs/V083B.md). Registered heads, shared weapon grips, role silhouettes, boss crests and animated Haven staff are in game. Keep individual set designs, two-hand follow-through, unique rival silhouettes, boss animation passes and target hardware review open. Preserve the threat overlay when developing later effects.

## v0.8.3c • Environments, lighting and atmosphere

Integrated seeded ground, walls, threshold lighting, regional landmarks and mist. Review foreground density and special chamber dressing. [Review](docs/V083CF.md).

## v0.8.3d • Combat effects and feedback

Integrated elemental masks, ward signals, quality limits and warning refinements. Check overlapping boss patterns and the reduced-effects profile on hardware.

## v0.8.3e • Interface polish

Integrated shared controls, equipment and support glyphs, objective journal and upgrade previews. Continue full menu, transaction and aspect-ratio checks.

## v0.8.3f • Audio and music

Integrated independent buses, synthesized cues, original regional music and ambience, crossfades and priority limits. Physical device listening and extended performance validation remain open.
