# Splat architecture

## Running systems

Godot owns the scene, player physics and presentation. MovementInput samples
commands. MovementState resolves movement and aim. Player moves a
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
   All share the Procession sprite sheet. No sprite
   owns gameplay state, navigation or a physics callback.

## Future decisions already agreed

Use Resources and structured definitions with reusable C# behaviors. Prefer
direct calls, typed events and queues where appropriate. Combine seeded layout
generation with handcrafted content. Use versioned JSON persistence. Consider
threads only after profiling. No full ECS or multiplayer infrastructure today.

## Combat

MovementInput reads the attack action. Player supplies aim and checks whether the hero is alive. EnemyArena passes an AttackCommand into CombatSystem after crowd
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

## Skill processing

SkillCatalog contains immutable C# records for definitions, targeting, effect
parameters and compatibility tags. SkillLoadout sets capacities at construction
and retains one runtime instance per known ID, including cooldowns and boosts.
Four physical actions are bound by default. Additional manual slots need
input mappings. SkillView draws the HUD, lightning and orbit blades.

EnemyArena runs SkillSystem after crowd movement and before CombatSystem.
Each tick updates cooldowns, statuses, the active resource and moving fields. It then
processes the manual request mask followed by ready automatic slots at
150 ms scan intervals. Automatic casts use the same validation and execution
as manual casts. The nearest visible target comes from the enemy grid.
Chain selection excludes visited IDs. Healing requires missing HP.

A valid projectile launch, started field, executed pulse, chain with a
target or effective heal commits a cast. Manual casts may miss. Failed
validation spends nothing. The system commits the resource cost and cooldown after
execution and queues activation reactions. Changing slots does not reset
timers. Toggling automatic skills off leaves existing effects running.
Death blocks new casts and stops attached fields on the next skill tick.
Existing projectiles and enemy statuses can finish.

ShotSpec separates projectile physics from equipment. Skills and weapons
share CombatSystem.Launch, Area, Strike, cover checks, critical rolls,
mitigation and batch death cleanup. Skill power replaces the weapon roll.
Damage boosts add to the existing additive term. Orbit uses one contact
timer per ID across blades. Chill scales movement without editing base stats.
StatusSystem stores only affected targets and drops missing or dead IDs.
ResourcePool provides validation, spending, recovery and fractional regen.

SkillTriggers adapts HitResolved into positive hit, critical, kill and
damage-taken notifications in that order, then status application on
survivors. Immediate effects precede activation events. Projectile impacts
may occur later. Rules run FIFO after combat with a per-rule time gate
(default 100 ms, minimum 10 ms) reserved at enqueue. Flush cannot reenter.
Events deeper than four reaction levels are suppressed. Venom uses 250 ms.

## Survival ownership

Scenes/Survival.tscn is the standalone development entry point. SurvivalMode stays active while the
tree is paused and instantiates a pausable Crypt. Preparing, upgrade selection
and results pause the tree. Only Active advances the run. Restart marks the
previous run Completed, retains its outcome on that instance and replaces
the entire Crypt, including player, timers, projectiles, skills and arena.
The sandbox instantiates Crypt without a run.

SurvivalRun owns the GUID, seed, XP, pending offers, outcome and run upgrades.
EnemyArena listens to CombatSystem.HitResolved before batch removal to convert
each lethal hit to a kill and one drop. ExperienceDrops uses value records,
swap removal and one drawing node. At 1,024 drops new XP merges with the
nearest orb. Attraction is optional. After combat, death takes priority over
victory, then regeneration and collection. The XP loop carries overflow like
the earlier CharacterBuild on main, without persistent character levels.

RunUpgrades filters prerequisites, exclusions, slot availability, tags and
stack limits before each weighted draw. Exhausted pools return fewer cards or
resume if empty. A choice must match the current offer object. A short input
guard and non-echo key presses protect successive offers. CharacterStats
and SkillModifiers carry bonuses. Weapon copies are cached until equipment
or upgrade count changes. Status duration and orbit count have separate tags.

DungeonDefinition.ShortSurvival selects a five-minute phase schedule and
lighter King in SurvivalRun. EnemyArena applies rarity weights per run.
The King carries his reward in BossPlan because boss kills override rank tables.

EncounterDirector uses the same bounded EnemySpawner as training. The last
phase reserves space for the King and tracks his stable ID. Direct debug
spawns can exceed a phase budget but never the simulation capacity. The
Survival root exposes XP curve, choice count, pickup distances and FixedSeed.
Nonzero seeds reproduce rolls with identical eligible pools and call order.
Combat crits and weapon rolls still use Random.Shared, so this is not a
deterministic replay system.

## Run items

Scripts/Items/ItemCatalog.cs holds immutable definitions, rarity rules and
affix data. Item instances reference definitions and carry a GUID, level,
quality, rolled base, read-only explicit rolls and mutable ownership. Fixed
instances bypass rolling. ItemGenerator adapts the old GearRoll tier idea.
A seeded stream chooses eligible bases, then rarity by weight. Common through
Mythic allow zero through five explicit rolls. Weighted prefixes and suffixes
must match category, allowed kind and level. Each pick removes its family.
T4 is available immediately. T3, T2 and T1 unlock at levels 5, 9 and 13,
subject to the rarity cap. Inclusive ranges scale by five minus tier.

EnemyArena routes lethal HitResolved events before batch removal. WorldLoot
rolls equipment, gold and iron independently using rank tables. Base equipment
chances in Survival are 2.5%, 4.5%, 55% and 100% for common, runner, elite and guardian. The Vault uses 14% for common enemies.
Elite and guardian tables increase item level and bias quality upward.
Loot rolls use separate seeded streams from upgrade choices and spawning.
One list stores drops. LootView draws markers and up to eight nearby labels.
Only a successful transfer removes an item. Loadout owns both bag and worn
slots, preflights hand changes and retires salvaged instances. A fresh crypt
owns a fresh loadout and world list.

Run upgrades change Combatant.BaseStats. GearBonuses rebuilds from worn
items after each successful change. Weapon rolls enter the existing Weapon
record, typed damage enters Combatant.Attack and skill bonuses use tagged
SkillModifiers. Existing snapshots keep their original damage. This adapts
the earlier Equipment and Loot rules without importing CharacterBuild.

## Exploration and extraction

DungeonDefinition describes each format. SurvivalMode provides selection,
run lifecycle and existing XP choice UI. SurvivalRun supplies temporary
progression and kills in both modes. EnemyArena steps the original phase
director in Survival and Exploration in the vault. Both use the same
simulation, spatial grid, combat events and item generation.

DungeonLayout samples weighted RoomTemplates on a coarse grid with a
bounded self-avoiding walk, one optional branch and ten attempts before a
straight fallback. Templates specify half-extents, valid doorway directions,
obstacles, spawn anchors, cache positions and tags. The footprint doubles
as the encounter boundary. Centers are 16 by 12 tiles apart. Each 48-unit
tile belongs to a room or a three-tile-wide connection, minus obstacles.
A reverse flood verifies all walkable tiles and anchors before use. Invalid
template sets fail explicitly. DungeonFloor builds physical walls from the
same occupancy used by CryptBounds for projectile tracing and enemy motion.
A shared reverse flood updates when the player changes tile. Scheduled AI
reads a next step without computing individual paths.

Exploration pre-places dormant groups, activates each once, tracks enemy IDs
through the existing lethal-hit event and spawns pressure-dependent reserves.
A room stays cleared even if its enemies were defeated in another room.
Reaching an exit starts no automatic transfer. Enter requests a channel
and Step checks run state, death, position and objectives before settlement.

The old SharedChest separated retained assets from transient equipment.
SessionVault follows that boundary without importing CharacterBuild or save
files. Loadout tracks borrowed instances by reference across slot changes.
Standalone storage lends up to eight items with the default pack, keeping overflow
available for rotation. Only fresh pack gear can enter secure storage.
SessionVault.Finish accepts only the active loadout and closes it once.
RewardResult identifies the run and separates extracted, protected and
lost items and stacks. Profile runs use an isolated vault per run.

## Profiles and Haven

Scenes/Game.tscn starts GameShell. It switches between the menu, Haven and
a profile-bound SurvivalMode. Haven inherits crypt geometry and uses the
existing player, camera and inventory view without an enemy arena. Service
menus call the same Loadout operations as gameplay. Hero holds permanent
progression, starting archetype, point allocation, unlocked skill IDs and
slot assignments. GearBonuses combines hero, passive, item and temporary
contributions and derives secondary effects once. Combatant and SkillSystem
still resolve attacks, resources and tagged skill damage.

Profile indexes packs by hero GUID. Each pack carries its own balances and
hero. Stash, overflow, unlocks and committed run IDs are account-wide. Dungeon copies start with
zero run balances. Begin clones items with the same IDs into a disposable
loadout, marks previously owned instances through SessionVault and builds
fresh skill instances. The saved hub loadout stays intact across run swaps.
Commit requires the active run ID, validates new identities, transfers only
extracted and protected rewards, applies XP and records the ID together.
ProfileStore saves this single snapshot. Death and explicit abandonment
retain secured equipment. An interrupted run never commits or resumes.

ProfileData v8 stores plain JSON records with GUIDs, stable item, stat,
skill and passive identifiers, rolled ranges, values and temper ranks.
ItemData adapts the previous main branch's SavedGear capture and restore
pattern. The old game's files have a different schema. Migration from v1
of this schema initializes the committed-run list. Invalid versions, missing
definitions and duplicate IDs block loading. Settings use a separate
preferences.cfg. Writes validate data, flush a sibling temporary file,
then atomically replace the primary while retaining a backup. Restore keeps
the previous primary under a unique archive name. Concurrent writers to
one slot are unsupported. Errors remain visible for retry.

## Encounter presentation and ownership

EnemyDefinition carries role, range and an optional BossPlan. Dense Enemy
entries retain phase, pattern index, windup and flash timers across swaps.
EnemyTactics adapts the specialist pacing and warning geometry ideas from
main's EnemyAbility. CombatSystem snapshots positions at windup, cancels on
owner death and advances hostile shots in its existing projectile list.
The fan shares a hit set. Exploration registers summoned IDs with the
leader's encounter. Arena prizes enter Loadout directly, with one reserved
overflow prize if full. SessionVault settles it once through Profile.Commit.

ThreatView draws above the actor and cosmetic effects. The brief critical
swing hold affects visuals only. GameShell loads options separately from
profile data and applies InputMap changes before gameplay. Sound synthesizes
short original tones and two looping PCM streams once per shell. Cue events
use a pool of twelve players and a 100 ms per-cue limit. Main menu and hub
audio continue while gameplay is paused. Headless runs skip playback.

## Milestone 10 presentation

Art caches the actor sheet, tile sheet, icon regions and shared flicker
material. EnemyArena advances the pooled HollowView frames from one clock.
Views refresh on slot changes using current role, rank, heading and windup.
Adventurer reads gear at draw time and binds to resolved combat events.
CombatSystem.Executed publishes the existing warning snapshot on release.
The visual layer cannot change attack timing. Results animate separately
while the world is paused. No save schema, collision or AI changes.

## Milestone 9.1 — Gameplay Refinement and UI Improvements

BattleHud reads combat state on a throttled redraw. Diagnostics have their
own hidden canvas. InventoryView owns pause for the pack and character pages.
The shell saves physical window shortcuts alongside combat bindings.
UpgradeCards uses the item quality palette and submits the original offer
through SurvivalMode so stale inputs cannot select a later offer.

Synergy definitions describe skill, tag, rank and support requirements and
restrict effects to named targets. RunUpgrades evaluates the same predicate
for previews and casts. SkillSystem adds bonuses to the local cast snapshot
once, without modifying saved skills or scheduling extra triggers. Existing
fields and shots retain their snapshot. Combatant consumes temporary shield
after mitigation. No changes to save data or the enemy update loop are needed.

## Milestones 9.2–9.3 • Classes, paths and roster

Calling, ResourceRule and PathRule in Scripts/Profile/Classes.cs hold content.
Hero stores class and path IDs, a dictionary of purchased ranks and one optional
favorite skill. An available point balance is derived from permanent level,
explicit development grants and purchased costs. Hero.Bonuses emits each
learned modifier once into GearBonuses. Hero.CreateSlots applies the favorite
to its skill instance. All classes use the existing player controller.

SkillSystem owns a native ResourcePool and optional additional pools. Mana and ManaRegen remain stable gear IDs for capacity
and recovery. A WeaponContact follows each player weapon attack through
the existing Damage payload so hits pay once across multiple victims.
Reactive damage has no contact. HitResolved drives damage and kill income.
ClassCombat handles bounded companion scans, a single trap and conditional
cast modifiers. Holy and Shadow use the existing mitigation path.
BuildCondition can match class, paths, passive ID, weapon, paid skill
resource and skill status. RunUpgrades builds the class pair once from its
loadout. No class data is copied back from a run.

Version 3 retains the active Pack, Gold and Iron fields. Others maps each
inactive hero GUID to the same pack format and its balances. Restore validates
each hero, all path requirements, every bag and the shared stash and overflow
against a common item ID set. Roster changes are blocked during an active run.
Versions 1 and 2 map the Wayfarer to Mage with a legacy flag, preserving the
original one-point attributes, Mana, weapon, skills and progression. Loading
alone does not rewrite the file. The next distinct save uses the existing
backup and atomic replacement process. Earlier builds cannot read version 3.

## Interface ownership

[UI design](docs/UI_DESIGN.md) describes the shared Godot theme and layout rules.
GameShell owns profile navigation, pause, settings, skill inspection and the expanded map.
InventoryView keeps its own selection and renders ItemSlot comparisons. BattleHud reads combat state.
SurvivalMode owns offers and settlement views. It compares synergy progress around a successful choice for feedback.
SkillSystem applies the actual effects on cast. Both map sizes use DungeonMap and the same discovery state.
No extra per-enemy UI nodes or save schema changes are required.

## Milestone 9.4 · Talent ownership

TalentGraph builds a shared catalog once from Branches and TalentContent.
Each definition carries its route alternatives, exclusion group, branch,
position, rank limits, costs, stats and powers. Positions also order investment
checks, so preserve tier ordering when adjusting layouts. Hero owns ranks and
validates eligibility for allocation, restore and proposed refunds. Refunds
check the remaining graph before replacing ranks or charging the pack.

GameShell handles Haven actions. TalentCanvas draws the graph in one control
and owns view transforms. GearBonuses aggregates permanent stats. SkillSystem
caches ranked powers during configuration. Combat events read those values
without traversing the graph per enemy. Inferno uses bounded impact fields.
BuildCondition reads ranks alongside existing skill and equipment conditions.

ProfileData v4 migrates the entire roster before validation. See the
[talent authoring and migration guide](docs/TALENT_SYSTEM.md) for ID stability,
legacy allowances and the point formulas. Keep a backup before downgrading.

## Combat resource revision

ResourcePlan compiles a hero's available pools and eligible conversions on gear
changes. Resolve always starts from SkillDefinition.Fuel and chooses a single
matching rule by priority. Payment provides the final amount, reserve, source
and failure reason to SkillSystem and UI. A skill may additionally require a named
stack count. Target checks precede payment. Automatic targeting retains its scan
interval. SkillSystem commits costs once on success and uses the existing bounded
trigger queue. Run support expires with RunUpgrades.

ChargeRule.For derives optional access from class, primary path and Prayer.
Only eligible heroes allocate Charges. Both HUD layouts use that same instance.
ClassCombat routes hits, kills and companion actions. SkillSystem applies finisher
modifiers through existing payloads. No enemy owns resource logic. Starting
balances apply on run initialization. A new pool acquired mid-run starts empty.
Losing the last source removes the pool. Clear resets runtime counters.

ProfileData v5 derives resource rules from ClassId. Version 4 contains no current
balances and needs no rank or equipment rewrite. Old versions pass through the
existing roster and talent migrations. ProfileStore preserves the original bytes
in a versioned archive beside the rotating backup on first replacement. Recovery
from a backup retains that backup. Run charges and pool contents never serialize.

HollowView draws a damaged enemy's health strip on its existing sprite.
A cached pixel width avoids additional redraw requests until the fill changes.
The shared WeaponContact pays once per successful attack. Every third contact
triggers Footwork, Slip, Shelter, Trickster and Trapper as applicable.

Ui.Window and Ui.Pair lay out in-game controls on the shared design canvas.
Pair offsets the right column once after a render, keeping child controls and
their input areas together. GameShell clears transforms between pages.
Training and skill previews read the active hero during a paused run.

ItemSlot uses Godot drag callbacks. Only bound cells accept drops within
the same open panel. Loadout validates equipment and hand constraints
before committing a swap. Commerce uses the same bulk traversal for preview
and execution and delegates each transfer, sale or salvage to Loadout.

## Skill library

[SkillCatalog](Scripts/Skills/SkillCatalog.cs) stores immutable school, unlock, payment and effect data.
SkillSystem.Resolve combines instance, equipment, specialization, mastery and run modifiers for
both previews and casts. SkillEffects extends the existing simulation with a bounded corpse list,
allies, defensive windows and special casts. Only the arena moves the player in response to a
validated blink. Fields handle fixed telegraphs, traps and repeated attacks. StatusSystem indexes
active effects by target and status ID, restoring the strongest remaining slow on expiration.
Summons share enemy queries and CombatSystem.Strike, with negative local IDs and owner damage.
No independent physics agents or pathfinding threads are involved.

Profiles save learned IDs and mastery through existing fields. Successful settlement converts
collected tomes into permanent discoveries before saving. Run ranks, offers and allies stay in
memory. See [library rules](docs/SKILL_LIBRARY.md) for limits and eligibility.

BattleHud shares one canvas layout across Haven and combat. Haven resolves a
stationary skill loadout when character state changes and reuses it for skill
previews. Its resource values show the starting pools for the next run.
The overlay keeps drawing while paused, independently of enemy simulation.


Version 6 grants each character both school starters on migration. It updates
only the previous two-slot default pair without a favorite. Other layouts stay
intact. Restore class starters uses the ordinary assignment and swap rules.
The merchant keeps single sales in a visit-local stack. Buying back transfers
the same item instance at the sale price. Bulk sales remain final.

Version 7 supports an empty roster. The active ID is empty, the active pack
has no cells or equipment, and hero balances are zero. Shared stash, overflow,
unlock and settlement data remain. Character creation selects the new hero.
Older versions still require a valid active hero.

## v0.3 presentation

Art owns shared atlas textures and icon regions. Class IDs and direction select
registered rows. Player rendering samples the current loadout and action state.
EnemyArena updates reusable HollowView sprites and forwards death positions to
bounded feedback. SkillView draws visible health bars together before status
stamps. Convert viewport bounds through the inverse canvas transform for zoom.
Boss symbols read live attack warnings. Animation never controls a damage tick.

Sound owns generated buffers and a limited voice pool. Scene changes choose a
score and gameplay events select cues. Only preferences persist. Presentation
randomness is isolated from seeded gameplay. See [performance notes](docs/V03.md).

## v0.4 items and skills

ItemCatalog and Inscription describe equipment. The instance stores a
reference to its inscription, rune stat IDs, sockets, one enchantment and
protection flags. ItemData captures those alongside explicit rolls. A
smithing transaction validates a candidate through the same restore path
before replacing the object in its pack slot. Dust lives in PackData.
The instance GUID survives the replacement. Existing projectiles keep their
payload snapshots. GearBonuses resolves sets and runes on equipment changes.

Hero stores filter profiles and supports. EnemyArena supplies reveal input
to WorldLoot. Profile.Commit marks eligible extracted rewards only after
settlement. RecycleRewards checks current protections at the blacksmith.
SkillSystem.Resolve applies attached effects through existing modifiers.
ResourcePlan selects a single cost conversion. See [v0.4](docs/V04.md).

## v0.5 instance boundary

GameShell owns the selected Province and RouteCard. SurvivalMode creates a disposable Crypt, binds a DungeonDefinition via Factions, seeds layout and simulation and takes an isolated loadout. Timed runs use EncounterDirector. Room traversal uses Exploration, with per-battle ID tracking and a shared damage and loot pipeline. EnemySimulation routes siege attackers on its existing schedule. One arena field draws the objective and warning geometry. No per-enemy scripting or new workers are needed.

Within a delve the director is replaced per floor while SurvivalRun owns progression. Across activities Profile.Commit validates and settles the run ID before WorldRecord records its outcome and ProfileStore writes a v9 snapshot. Floor transitions never commit items. See [authoring and diagnostics](docs/WORLD_DESIGN.md).

## v0.6 contracts and settlement

The previous implementation supplied two difficulty choices, timed and room directors, region-specific goals, a spatial enemy store, v0.4 loot generation and idempotent reward settlement. It lacked durable per-format challenges, post-cap budgets and a safe way to restore equipment layouts.

A Contract travels with DungeonDefinition. The gate keeps an unpaid preview. Journey optionally persists one edited plan. SurvivalRun owns the effective plan per floor. A new floor can extend the plan without mutating the original offer. Spawn-time changes go through EnemySimulation.TrySpawn. Existing room battles, phase definitions, damage events and warning geometry implement the rest. Pinnacle.Bind replaces a hunt's final template and guardian plan. All play stays on the existing simulation thread.

Version 10 augments Hero and WorldRecord. Profile.Commit checks the active run, rejects replay, transfers eligible items and balances, and updates world, journey and mastery in the same snapshot. The store still archives older versions and replaces files atomically. Build preview uses a temporary detached snapshot in Haven only. The persistent preset contains references, never a copy of the equipment.

## v0.7.1 • Skill resolution

Arts builds immutable definitions with explicit persistence IDs. SkillCatalog exposes them to the existing progression, tome, support, talent, UI and run-card paths. Each cast event supplies the definition and resolved effect directly to Adventurer and EnemyArena. No name scan or extra scene node is required per attack.

SkillSystem.Resolve supplies preview and activation. Talent patterns and release effects run before the attached support. Temporary ranks, active links and final count limits follow. ResourcePlan resolves payment separately against native fuel. Summons snapshot an optional status payload. Secondary spreads call StatusSystem directly with a shared cooldown and a separate query buffer. Traps keep the owning skill ID. RunUpgrades caches shared link progress by loadout revision, invalidating on equipment assignment and card application. Context-dependent class checks stay live. ResetProgress clears ranks for all known instances, including the ones off the bar.

## v0.7.2 • Equipment

ItemCatalog expands existing attack profiles and indexes each skill suffix by its stable skill ID. ItemGenerator caches eligible definitions by category and level band and excludes boss inscriptions from ordinary selection and LootFocus. EnemyArena passes the guardian identity through WorldLoot. GearBonuses compiles equipped skill modifiers and support grants. SkillSystem resolves one support per skill. Conditional stats enter the existing talent combat handlers. ResourcePlan still selects a single cost conversion.

Smithing.Prepare validates previews and prepares immutable ItemData replacements. A word is derived from ordered socket stats and the base, level and quality. Profile schema 12 adds an optional SkillId on rolls and a profile dictionary of discovery keys with six rarity bits per key. Capture, restore and settlement scan permanent equipment only. No collection entry owns an item or participates in run settlement. Existing archive, ownership and recovery paths remain in place.

## v0.7.3 • Region binding and combat

Factions.Bind specializes the immutable route pool and attaches weighted templates before seeded placement. The generator favors unused tags and checks flood connectivity, loot and spawn anchors. Trial binding replaces only the final arena and guardian. WorldRecord keeps aggregate ruler counts keyed by the existing province ID. Journey tracks individual trial clears.

EnemyDefinition carries a tactic. The dense store updates headings every six ticks nearby and twelve beyond 650 units. Movement and collisions run every tick. CombatSystem resolves support via a separate grid query buffer on attack readiness. Spread reduces compound attacks to snapshot warnings. Nested summons join their owner’s active battle before death bookkeeping. Player slows have a three-second immunity interval after expiration.

Profile v13 extends material stock from six to thirteen entries. Restore copies legacy values into a zero-filled array. Boss salvage uses existing permanent inventory and forge deductions. No active run or physical portal state is serialized.

## v0.8.1 • Combat reactions and settlement

CombatSystem.Strike checks direct-hit reactions after damage and before new status application. StatusSystem maintains dense indices for constant-time consumption. SkillTriggers queues a position snapshot and resolves after active target enumeration with depth four and per-rule cooldowns. SkillSystem.Clear purges pending work. PathImprint pairs a primary path with a cast tag and weapon transformation. Resolve remains previewable. Successful activation commits summon, relay, charge and ward changes. CombatMeter exists only during debug samples.

Ordeal uses the existing Exploration battle queue and checked spawn anchors. Stage changes add no dungeon goals. Profile v14 stores bounded ruler seal counts on Journey. Legacy profiles initialize empty balances. Regional mastery derives from existing WorldRecord keys. The live exclusive is omitted from JSON. Entry saves the debit and rolls back failed writes. Profile.Commit validates the active run ID before awarding seals or matching an extracted challenge prize to the regional reagent.

## v0.8.2 • Haven and profile v15

The shared Loadout remains the sole owner of stashed gear. VaultTab describes a 20-slot slice. Routing chooses a destination slot, then Transfer performs the same checked move as drag and drop. Existing 20-slot saves grow by appending 60 empty positions. Nonstandard capacities retain their layout. Vault stock uses index zero for deposited iron. Characters keep their separate iron balance. ProfileStore validates the whole snapshot and replaces the file atomically, preserving the migration archive and recovery backup.

Hero holds appearance, outfit IDs, the prepared tonic and a Ledger. Appearance resolves a visual definition against the actual equipped slot and hand restrictions. Only Adventurer.Paint consumes those visuals. Build activation applies an optional outfit reference on the detached candidate. Chronicle stores unlocked titles, skill and support discoveries, foe counters and totals from retired heroes. Gear ownership is queried from the profile, while the existing rarity masks survive disposal.

Combatant and SurvivalRun accumulate actual healing, mitigation, damage and enemy contacts. Profile.Commit merges the sample after validation. Bestiary derives native units and courts from Factions and Pinnacle with region and role IDs. Practice creates a separate local simulation, skill system and CombatMeter without an EnemyArena, SurvivalRun, loot or settlement. Clearing the sample rebuilds the normal Haven pools.

## v0.8.3a • Asset and presentation boundaries

Sheets contains source contracts. Art caches the textures once and resolves icon cells by stable IDs. During local editor launches it decodes source PNGs even when the import cache is cold. Exports use ResourceLoader. Missing sheets retain their declared extent so callers can safely address the original grid. MovementTest audits references, and tools/art/check.py checks source and import metadata separately.

Depth assigns world Z bands. Terrain and baked detail sit at −5. Reserve −4 for separate detail. The mist pass at −3 uses the inverse camera transform. Foot shadows are embedded or drawn before the owning body. At 0, native Y sorting orders masonry, stalls and normal enemies by their feet. Pickups and loot occupy 1–2, portal and bell 3, abilities 4, player projectiles and impacts 5, champions 6 and player 7. This keeps the player readable through tall objects. Gear shares actor transforms, with hand order selected per facing. One SkillView child collects health and status indicators at 8. Ground warnings at 9 and hostile attacks at 10 take priority. HUD uses a separate canvas layer at 22. Reserve foreground art above actors only outside playable silhouettes.

Poses consumes existing presentation events. EffectLook describes friendly damage families, impacts and status stamps. One pooled enemy pass selects frames and mirrors sprites. The optional veil performs edge shading and fog without a framebuffer copy. Use Mist and vignette in video settings. The debug showcase uses the normal standalone Exploration scene and a temporary loadout. No save schema or simulation timing changed.

## v0.8.3b • Actor presentation

Adventurer samples CombatSystem.Period, the activated slot cooldown and read-only evasion time. Portrait calls the same Paint method with a draft appearance. Appearance.Resolve validates compatible overrides before Relic selects a cell and grip. The renderer never writes to a Loadout. HollowView caches the atlas row per pooled occupant and samples existing timers. CombatView carries rank and visual row separately for defeat effects. Enemy collision, AI, warning geometry and attack scheduling stay in simulation.

## Presentation boundaries • v0.8.3c–f

SurvivalMode passes the run seed to Crypt for cosmetic hashing. DungeonFloor never consumes a gameplay random stream. Atmosphere samples camera position. CombatView consumes WardHit after mitigation, while ThreatView uses the original warning geometry independently of cosmetic settings. Ui owns shared component styles. Sound owns mixer buses, crossfade decks and bounded cue pools. The persisted preference keys live in GameShell, separate from profile saves. See [implementation review](docs/V083CF.md).
