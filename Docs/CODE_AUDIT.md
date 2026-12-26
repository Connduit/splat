# Survival prototype reuse audit

**Recommendation pending approval.** Keep the courtyard as the default scene. For milestone 2, share the line attack calculations with one manually aimed shot and one stationary target. Leave the survival scene playable as a reference and regression fixture.

## Evidence and scope

The initial checkout was clean on `hybrid` at `b0f454655fd72c5be78bfcf07a61b180c41b9340`. With no local main branch, the inspected source was `origin/main` at `7eaa13fb0d7a34e7106356e28cd5710b40388302`. Git reported zero main-only commits and one hybrid-only commit. Both use Godot.NET.Sdk 4.5.1 and desktop net8.0. **No merge, file import or language port is needed.** All original paths below refer to that main snapshot unless marked hybrid.

Reproduce with `git diff --stat 7eaa13f b0f4546` and `git show 7eaa13f:Scripts/World/Crypt.cs`. The hybrid commit switched startup to `Scenes/Environment/Courtyard.tscn`, introduced Walker, extracted shared geometry from Crypt and adjusted the menu test's navigation wait. Launch the retained game via `godot-mono --path . res://Scenes/UI/Main.tscn`. Its rules are documented in [SURVIVAL.md](SURVIVAL.md). The [design](GAME_DESIGN.md) and [roadmap](ROADMAP.md) govern the new game.

| History anchor | Representative original paths and behavior |
| --- | --- |
| `1c20172`, `b84b138` | `Scripts/World/Masonry.cs`, isometric foundation and obstacle routing |
| `fb2761b` | `Scripts/Combat/BasicAttack.cs`, `Scripts/Player/Player.cs`, first-target bolt |
| `c9d3f9d`, `f84bf92` | `Scripts/Enemies/Hollow.cs`, `Scripts/Player/Atlas.cs`, specialist threats and encounter modifiers |
| `e1e99b2`, `b3bc262` | `Scripts/Player/CharacterBuild.cs`, `Scripts/Player/Passive.cs`, level cap and passive routes |
| `ffa3dc6`, `4b0b166` | `Scripts/Player/GearRoll.cs`, socket retention, tier ordering and bank transfers |
| `93f5c35`, `b18357d`, `7eaa13f` | Gear sets, auras, class mechanics and gem placement in the build and inventory systems |

## Reuse decisions

Paths in this table are relative to `Scripts/`. Low means existing code or a local calculation. Medium requires separating scene dependencies or changing rules. High crosses ownership boundaries or requires new behavior. Stage numbers identify prerequisites and integration order.

| Area and source | Preserve | Adaptation and dependency |
| --- | --- | --- |
| Movement, input and camera · `Player/MovementInput.cs`, `Player/Keybinds.cs`, `Player/Player.cs`, `UI/Main.cs` | Keyboard override, click navigation, remapping, held actions and camera zoom are working references. | **Keep hybrid, low, 1–2.** Use `Player/WalkerInput.cs`, `Walker.cs`, `WalkerView.cs` and the child Camera2D in `Scenes/Player/Walker.tscn`. Preserve normalized screen movement and independent mouse aim when idle or moving backward. Defer click paths and touch controls. |
| Projection, collision and rendering · `World/Crypt.cs`, `World/Masonry.cs` | Tile centers are ((x−y)×64, (x+y)×32). Floor Z = −1 keeps it beneath feet-sorted actors. Diamond footprints supply physics and navigation obstacles. | **Direct, low, 1.** Hybrid already shares `World/Courtyard.cs`. Keep the circular feet collider and optional one-time navigation bake. The bake reads Player/Feet clearance, so validate larger actors before using it for them. |
| Attack geometry · `Combat/BasicAttack.cs`, `Player/Player.cs`, `Combat/AttackEffect.cs` | Range clamp, first-wall trace, forward dot test, nearest segment point, squared radius, arc and visibility tests. Strike selects a single nearest bolt target. | **Adapt, medium, 2.** Let geometry accept positions and aim independently of Player and Hollow. Keep physics traces in the scene. Use the existing bolt as a timing fixture. Effects illustrate immediate hits. Moving projectiles will need travel, swept collision and hit tracking in 7. |
| Entities and arena spawning · `World/Crypt.cs`, `Enemies/Hollow.cs`, `Enemies/EnemyAbility.cs` | Packed scenes, opening formations, alternating timed arrivals, player clearance, occupied-lane rejection, specialist selection and clear checks counting pending arrivals. | **Adapt, medium, 3.** Feed a seed and explicit spawn points to a small replayable encounter. Separate spawn policy from wave UI, Atlas and Player.Build. Preserve aggro on damage, pursuit and windups. Test separation at choke points. Keep a navigation-agent baseline for comparison. |
| Health and damage · `Player/ResourcePool.cs`, `Player/Hero.cs`, `Player/Player.cs`, `Player/Equipment.cs` | Clamped resources, integer attribute bonuses, evasion credit, physical mitigation, elemental and chaos resistance, shield absorption in tenths with carried remainder. | **Direct pools, adapt damage, medium, 4.** Preserve rounding and mitigation order in small test cases. Separate hit resolution from passive triggers, kill rewards and drops. Emit one death even for simultaneous hits. |
| XP and upgrades · `Player/CharacterBuild.cs`, `Player/Loot.cs`, `World/LootDrop.cs` | XP thresholds, overflow loop, level cap and world pickup interactions. | **Adapt, medium, 5–6.** RewardKill immediately advances character and gems. Route pickup XP to a run counter instead. Add seeded upgrade choices and expiry on restart. Keep permanent XP policy separate. |
| Abilities · `Combat/SkillBook.cs`, `Player/Player.cs` | Cooldowns, mana reservation, linked supports, gem XP, fork, chain and spread targeting. | **Adapt, high, 7.** Share cast checks between manual aim and timed target selection. Keep cooldowns on instances. Replace class-only defaults with loadout choices. Add evolution eligibility from run choices. Defer summons, conversion and additional weapon families. |
| Equipment and inventory · `Player/GearRoll.cs`, `Player/Equipment.cs`, `Player/Crafting.cs`, `Player/LootFilter.cs`, `UI/InventoryView.cs`, `UI/ItemSocket.cs` | Implicits, three prefixes and three suffixes, T4 through T1 unlocked at levels 1/5/9/13, requirements, linked gems, sets, filtering and pack capacity. | **Direct rolls, adapt ownership, medium–high, 9.** Supply seeded randomness where calls use Random.Shared. Keep base definitions separate from rolled items and inserted gems. Test reversible equip effects and full bags. Add a build-defining unique fixture. |
| Progression and saves · `Player/Passive.cs`, `Player/CharacterBuild.cs`, `Player/RunSave.cs`, `Player/SharedChest.cs`, `UI/Main.cs` | Passive graph traversal, typed bonuses, versioned snapshots and shared storage provide examples. | **High, 10–11.** Split durable progression from encounter state before enabling rewards. Add mastery and extraction. See ownership checks below. |
| Dungeons and bosses · `World/Crypt.cs`, `Enemies/HollowView.cs`, `Enemies/Hollow.cs`, `Player/Atlas.cs` | Seed 42 varies floor shading only. The fixed arena supports guardians every fifth wave, elemental telegraphs, healing, enrage and endless scaling after wave 15. | **New layouts, high, 12. Adapt encounters, medium, 13/15.** Generate connected rooms and validate objectives and exits before decorating. Feed room geometry to shared rendering and collision. Select bosses and risk/reward modifiers independently of wave number. Atlas supplies modifiers, not map generation. |
| Town, presentation and assets · `Player/Trade.cs`, `World/ResidentInteraction.cs`, `UI/ServicePanel.cs`, `UI/GameHud.cs`, `Player/Adventurer.cs` | Vendor stock, crafting costs, interaction selection, HUD, procedural drawings, scene resources and root `icon.svg`. | **Defer, medium, 14–16.** Bind services to secured ownership after extraction. Keep primitive visuals for tests. Main has no separate sprite library or soundtrack to migrate. |

## Ownership checks before extraction

The record types and testable calculations are strong reuse candidates. The partial CharacterBuild combines equipment, timers, economy, progression and temporary bonuses. Copying it wholesale would make it easy to save a temporary effect or spend unsecured currency. Main's ContinueRun deletes the checkpoint after restoration. Boss-gated bank deposits also permit transfers during a run.

1. Give hybrid saves a distinct location and schema. Keep survival saves untouched. Round-trip permanent attributes, levels, passives and equipped item identities independently of any active run.
2. Start each run from the secured loadout. Track temporary modifiers and pending drops separately. Verify death removes those changes and preserves previously secured items, including socketed gems.
3. Commit rewards and a unique extraction receipt together. Simulate an interrupted save and repeat the same extraction after reload. Assert no duplicated items, missing currency or partial awards. Decide extraction eligibility separately.

## Performance evidence to collect

The retained code favors simple scene ownership. No dedicated gameplay spatial index or reusable object pool was found. ResourcePool tracks numeric values. Godot physics queries already provide collision filtering. The following are hypotheses to measure.

| Observed work | Candidate experiment if costly | Expected benefit and parity check |
| --- | --- | --- |
| Player.Strike, projectile selection, shield proximity and Hollow.WoundedAllies scan children. Crypt also counts and snapshots enemies. | Compare a maintained live list with the scene scan. If local queries dominate, compare physics queries or a uniform grid against brute force. | Fewer allocations and candidates per query. Compare nearest hits, ties, ally range and removals at cell borders. |
| Each Hollow has a physics body and navigation agent. Spawn checks scan active mobs. | Measure path updates, crowded collision and lane checks separately. Try staggered replanning before shared routes or simpler movement. | Reduce peak physics cost while preserving pursuit, wall clearance and readable attack timing. |
| Arrivals instantiate scenes and attacks spawn short-lived effects. | Measure spawn bursts and draw calls. Test effect reuse or batching only where costly. Reset timers, targets, signals and visibility on reuse. | Reduce frame spikes without stale hits, hidden threats or broken Y sorting. |

Capture the first baseline in stage 3. At stage 8 replay identical seeds, input, duration and warm-up with movement alone, then targeting, projectiles and effects at 200, 500 and 1,000 enemies. Record hardware, resolution, renderer, build, physics rate, p50/p95/p99 frame time, allocations, physics and targeting time, draw calls and first failed budget. Compare one change at a time with the same replay. No capacity claim follows from headless tests.

## Verification and approval

On hybrid at the audited baseline, the .NET 8.0.428 build, Godot 4.5.1 Mono headless import and startup completed. Import logged the known EditorSettings shutdown error documented in README. All six scenes passed at 60 fixed ticks.

- Hybrid `Tests/CourtyardTest.tscn` covers movement, aim, camera, collision and depth settings.
- Main's `Tests/MovementTest.tscn`, `Tests/AttackTest.tscn` and `Tests/SkillTest.tscn` cover routing, cover, repeated attacks, linked abilities and costs.
- `Tests/HollowTest.tscn` and `Tests/MenuTest.tscn` exercise aggro, windup, death, wave flow, trading, inventory, bank and saves. These exercise survival rules. Add dedicated hybrid tests as each behavior moves over.

Manual cursor feel, occlusion and rendered horde performance remain unverified. The first proposed change is limited to stage 2. Verify hit, miss, range boundary, pillar cover, recovery and independent aim while moving. Run both suites before proceeding. No gameplay migration is authorized by this audit.
