# Splat design

## Confirmed direction

A three-quarter top-down pixel-art action RPG with modern effects, large
survival arenas and exploration dungeons. Combine manual and automatic combat
with free movement. Support hundreds of enemies and benchmark 1,000 or more.
Start single-player and leave room for future cooperation.

Long-term character building includes permanent progression, temporary run
upgrades, flexible classes and specializations, main-hand and offhand gear,
randomized items, skill customization and crafting. Extraction protects loot.
Profile runs apply these rules in both dungeon formats.

## Current prototype

The crypt supports keyboard movement, independent mouse aim, zoom
and stress testing. Hollows pursue and strike the player on individual cooldowns. Players can pass through crowds.
The placeholder art, distances, speed and debug spawn schedule are tuning
defaults. No final balance, combat controls or encounter rules are implied.

## Combat prototype

Mouse-directed basic attacks repeat while held. The sword cleaves, the bow
fires single-target physical shots and the staff bursts on enemy contact.
Two-handed weapons reserve the offhand.
Health reaching zero ends a profile run.

Before character and gear bonuses, the player has 300 HP, 25 armor, +4 flat damage, 15% crit chance and double crits.
Default Hollows have 30 HP and deal 5 physical damage once per second within
38 units. These values and the mitigation curve are prototype tuning.

## Skill prototype

Four manual and four automatic slots coexist with weapons and movement. Training populates the first two manual slots and all automatic slots.
Current tuning lives in Scripts/Skills/SkillCatalog.cs. Standalone training Mana starts at 100
and recovers 10 per second while alive. Training also supplies a separate 50 Rage practice pool.
In character runs, Warrior starts with Rage, Rogue and Ranger with Energy,
and Mage, Necromancer and Paladin with Mana. Spells keep their own costs.
An unlocked skill stays learned even if a pool or conversion is lost.
Automatic skills reserve 12 primary resource or 16 for fixed-pool skills. Weapon attacks and movement
remain available when resources are empty. See [class rules](docs/CLASSES.md)
for starter conversions, secondary effects and additional pools.

| Skill | Activation | Cooldown | Resource | Effect |
| --- | --- | ---: | ---: | --- |
| Fireball | Manual | 0.32 s | 16 Mana | Fire blast on enemy impact, Burn on survivors |
| Whirlwind | Manual | 1.65 s | 25 Rage | Moving physical pulse every 0.25 s for 1.5 s |
| Chain Lightning | Automatic | 1.1 s | 12 Mana | Up to five distinct visible targets, 145-unit jumps |
| Blade Orbit | Automatic | 4 s | 12 primary | Three blades for 4 s, 0.4 s shared hit interval per target |
| Frost Nova | Automatic | 2 s | 14 primary | Cold pulse and Chill within 155 units |
| Healing Aura | Automatic | 1.8 s | 10 Mana | Restore up to 22 missing HP |

Chill reduces movement speed by 40% for two seconds. Burn deals fire damage
each second for three seconds. Both refresh without stacking. Poison ticks
each second for four seconds and stacks up to five times. Reapplication
refreshes all stacks, preserves the next tick time and uses the latest
source snapshot. Ticks at the end of the duration count. The optional
Venom trigger ignores poison crits to avoid self-refresh.

The development boost adds 50% damage, 25% cooldown reduction, 25% radius,
two projectiles, two chain targets and 50% duration where tags permit.
These are examples for tuning. See the [36-skill library](docs/SKILL_LIBRARY.md) for mastery and class loadouts.

## Survival prototype

Standalone Survival starts with the sword, Fireball and Chain Lightning. The other
skills can be acquired within the run. Training keeps the full starting kit.
Victory requires surviving the timer and killing the Ash King. Waves stop
at the time limit. Both lengths keep the same XP rules and Veteran option.

| Survival | King arrival | King HP | Rare or better among equipment drops (common / runner, elite, King) |
| --- | --- | --- | --- |
| 5 min Easy | 4:00 | 900 | 8%, 27%, 60% |
| 10 min Classic | 9:00 | 1,800 | 18%, 55%, 100% |

Easy caps waves at 45, 90, 130 and 150 enemies at 0:00, 1:30, 3:00 and 4:00.
Classic uses the following schedule.

| Start | Phase | Active cap | Batch / interval | Runners | Elite interval |
| --- | --- | ---: | --- | ---: | --- |
| 0:00 | Awakening | 65 | 6 / 2 s | 0% | None |
| 1:30 | Pursuit | 140 | 8 / 1.5 s | 20% | 35 s |
| 3:30 | Flood | 260 | 11 / 1.2 s | 30% | 24 s |
| 6:00 | Siege | 480 | 15 / 1 s | 35% | 16 s |
| 8:00 | Last stand | 700 | 18 / 0.85 s | 40% | 12 s |
| 9:00 | Ash King | 760 | 10 / 1.4 s | 25% | 24 s |

Common enemies drop 5 XP, blue runners 8, gold knights 30 and the King
150. Default pickup and attraction radii are 40 and 130 units. Each level
costs 80 + 32n + 3n² XP where n is the current level minus one. Three choices are rolled without replacement.
See [temporary progression](docs/PROGRESSION.md) for the curve, cast bonuses
and energy shield rules. Cards show the next stack and any synergy progress.
Common, rare and epic entries have per-entry weights 10, 6 and 4. Run-only
upgrades affect stats, pickup range, skills and all equipped weapon types.
Glass cannon requires Might and excludes Bastion, which requires Stone skin.
The curve, encounter schedule, cap and values are provisional.

## Equipment

A new character starts with one protected class weapon. Older profiles can retain
their original three weapons. Looted swords
and daggers fit either hand. A second blade contributes 40% of its rolled
weapon damage, rounded down at each end, to the main attack and contributes
its full modifiers. The main weapon determines speed and behavior. A shield
needs a one-handed weapon and a Sword Knot needs a sword. A bow or staff
uses both hands, with a quiver exception for bow profiles. Incompatible offhands move to a free slot when switching.
With no space, the entire switch fails. Remove the offhand before going unarmed.

All ten slots contribute to a single character. Increasing maximum HP or resource capacity
leaves the current amount unchanged. Reducing either maximum clamps the current
amount. The separate life upgrade still grants its own heal. Salvaging a pack item awards iron.

## Sunken Vault

The eight-room prototype offers an early Waygate after one combat clear.
The optional branch offers another fight. Continuing through the Reliquary,
Warden and Keeper earns stronger drops. The final room awards a legendary
item after its last reinforcement dies. The seal is a run objective token,
collected by entering the central circle. It occupies no equipment slot.
Full completion requires reaching the Waygate, clearing a combat encounter,
taking the seal, defeating the Warden and clearing the final encounter.

Every 45 seconds and every three discovered rooms add one pressure level,
up to five. Pressure shortens reinforcement delays, adds enemies, brings
faster scouts and raises room reward levels. There is no exploration deadline.
Both exits require two seconds inside the ring. Movement outside cancels
the attempt and lethal damage takes priority. Combat continues during exit.

Previously owned gear survives every outcome. Fresh equipment remains at
risk even when worn. The secure slot accepts one fresh equipment item from
the pack. Secured items grant no bonuses. Gold and iron are at risk until extraction. Salvage is available only at the Haven blacksmith.
Death or abandonment loses unprotected finds and stacks. Extraction and
completion keep all carried finds. Run levels, upgrades and skills reset.
Development sandbox runs are isolated from profiles.

## Milestones 9.2–9.3 • Character classes and advanced specializations

[Class balance and progression](docs/CLASSES.md) defines starting attributes,
resource economies, all 18 primary powers and their branches. A class changes
starting advantages while keeping weapons, skills and shared passives open.
Choose primary and secondary paths in Haven at permanent levels 20 and 40.
Each saved profile can hold eight heroes. Shared storage supports transfers.

## Permanent progression

Legacy Wayfarers start at level 1 with one base point in each attribute, Fireball,
Chain Lightning, three starter weapons, 80 gold and six iron. Gear and
allocation contribute to the same totals. Temporary Vigor gives six Vitality.

| Per point | Effect |
| --- | --- |
| Strength | +1% physical damage |
| Dexterity | +1% attack speed |
| Intelligence | +1% elemental damage |
| Vitality | +5 HP |
| Wisdom | +3 primary resource capacity |
| Willpower | +1 primary resource per second |

Permanent XP is separate from orb XP. Early extraction gives 100 plus one
per kill up to 100 kills. Completing either format gives 200 plus the same
kill bonus. Veteran doubles enemy contact damage and successful XP. Death
gives one XP per kill up to 25. Abandonment gives zero. Each level requires
100 + 40 × (level − 1) XP. Carry excess through multiple levels until the
provisional cap of 100, then discard it. Each permanent level gained grants
three attribute points and one point shared between general and class talents.
Specialization points start at 20 and recur every four levels. Each unlocked
skill has its own mastery allowance of one point per ten permanent levels.
See [talent rules, refunds and build choices](docs/TALENT_SYSTEM.md).

Whirlwind, Blade Orbit, Frost Nova and Healing Aura unlock at levels 2–5
respectively unless already granted by class. Assign skills to compatible manual or automatic slots in
Haven. Run cards only improve the current build. Permanent talent ranks persist across both run modes.

The merchant sells unlimited fixed common gear for 20 gold plus its base
value. Sale value is one third of list price rounded down plus three per
rarity above Common and two per temper rank. The forge increases an item's
rolled base by two per rank for 15 gold, three iron and any tier materials, up to three times.
Affixes and item identity survive tempering. The [Blacksmith recipes](docs/CRAFTING.md)
unlock through character level 10. Rolls spend the displayed materials even when
a value drops or a tier stays the same. The Blacksmith spends each resource from the
character pack first, then covers the shortfall from the shared stash. The pack has 20 slots and the shared stash
defaults to four equipment tabs plus currency storage. Starting weapons are ordinary equipment. Empty hands use the unarmed attack.

## Threats and counterplay

Pursuit introduces slow Breakers alongside fast runners. Flood adds Slingers,
then Siege adds Hexers. One specialist takes a normal batch slot. The final
minute reduces wave density so the King's patterns remain visible. Vault
rooms mix a specialist into the first group. Pressure adds reinforcements.

Breakers and elite Knights or Wardens brace for a 0.9 second slam. Slingers
and Hexers seek clear shots at about 245 and 210 units respectively. Strafe
across the bolt line or leave a marked mortar circle. A moving ring shows
time to impact. Positive damage to the hero has a one-point floor after
armor and capped 80% resistance.

The Ash King and 780 HP Keeper alternate slams and targeted mortars. Below
66% health a five-bolt fan joins the rotation. Below 30% the sequence speeds
up again. Attack intervals are 2.4, 2 and 1.55 seconds. Each later phase
attempts up to two reinforcements. A single fan can hit a character once.
The King's guaranteed item and currency remain at risk until victory.

## Visual identity

The broken brass halo links the Wayfarer, royal enemies and Waygate.
Warm Haven and the cold Vault share stone and metal motifs. Silhouettes,
timed outlines and shape differences carry combat information in addition
to color. See [art direction](docs/ART_DIRECTION.md) for production rules.

See [interface design](docs/UI_DESIGN.md) and [run progression](docs/PROGRESSION.md) for HUD priorities, synergy conditions and level costs.

New heroes receive only their class weapon. Warriors and Paladins start with
a sword, Mages and Necromancers a staff, Rogues a dagger and Rangers a bow.
Paladins also have a shield. Older characters retain all owned items.
Space interacts with stations and picks up nearby loot. Interact at an open portal and confirm extraction.

## v0.3 visual language

The broken halo connects royal enemies, gate seals and circular ability effects.
Warm brass marks Haven services. Cool stone and candlelight identify the crypt.
Friendly powers use damage-family colors while enemy windups keep geometric
boundaries. Worn gear changes the field silhouette. Hover reveals costs, effects
and restrictions. No new combat action, progression rule or save revision is
required. See [art direction](docs/ART_DIRECTION.md).

## v0.4 itemization

Keep build choice independent of rarity. Set thresholds, special gear and
one support per skill can change a build across class lines. The current
secondary mechanics remain Rogue Combo Points, Archmage Arcane Charges
and talent-enabled Faith. No removed action or resource returns with gear.
See [equipment](docs/ITEMIZATION.md), [smithing](docs/CRAFTING.md) and
[ownership](docs/LOOT_SYSTEM.md) for the working rules and provisional costs.

## v0.5 world routes

Haven connects to the Ancient Crypt, Withering Woods and Ashen Depths. Pick a province and activity at the gate. A successful return opens the Woods and recovering lore adds stories to the gate. The larger design remains hub-based. See [world design](docs/WORLD_DESIGN.md) and [activity rules](docs/DUNGEON_SYSTEM.md) for the playable candidate. The old two-dungeon descriptions above record earlier milestones.

## v0.6 endgame

Level 50 heroes with a successful regional return and a ruler kill can use the Endgame button at Haven's gate. The six formats keep their identities and add a shared preparation and tier progression loop. The permanent cap remains 100. Post-cap mastery refines builds within a ten-point ceiling. Account renown grants convenience only. See [endgame](docs/ENDGAME.md), [mastery](docs/MASTERY_SYSTEM.md) and [loadouts](docs/BUILD_LOADOUTS.md). Unlocks, weights, fees and durations are provisional.

## v0.6.1 permanent builds and temporary development

Permanent unlocks define the skill library. Players prepare manual skills, automatic skills, supports and talents in Haven. Existing HUD reassignment of learned skills remains available. Ordinary level-ups develop equipped abilities, compatible combinations, stats and weapons. They never teach a new base skill. A rank or support can complete a synergy without another reward transaction. Tomes teach permanent skills after successful settlement. Temporary cards and transformations expire with the run.

World pickup and slot assignment are separate choices. A find remains at risk even when worn. A portal requests the existing room channel or landing action. Only settlement can deliver finds. Salvaging retained gear in Haven supplies the higher crafting tiers. See [v0.6.1](docs/V061.md).

Manual skills favor shorter repeat times so available resources constrain sustained damage. Strong burst and defensive effects such as Meteor and Divine Shield retain long cooldowns. Previously free automatic skills spend the hero’s primary pool to keep existing cross-class setups playable. Execution spends Combo Points. HUD assignment leaves combat running. The merchant charges 15 gold for a new selection of six level-appropriate common bases, saved per character.

## v0.7.1 • Character and skill expansion

Build in Haven and adapt inside the dungeon. Each school has twenty skills. Schools guide discovery while payments, secondary gates and equipment determine feasibility. A character begins with two abilities. Expansion unlocks run from levels 4 to 44 and can arrive earlier through recovered tomes. An automatic expansion skill keeps eight units of its payment pool in reserve.

For short fights, combine an early burst and a concentrated support. In attrition routes, a summon opening or a controlled field can protect a sustained drain build. Weapon contact, positioning and successful casts interact with the [six charge meters](docs/CLASSES.md). Repeated patterns trade hit power for coverage. Partner requirements compete for slots and may require a second pool. Harmonic Echo rewards a live combination once per target skill. It expires with the run.

All tuning is provisional. See [coverage and playtest notes](docs/V071.md).

## v0.7.2 • Equipment and crafting

Gear can specialize one learned skill, lend an extra resource pool or exchange damage for defense. A manual support overrides an equipment support. Native class resources and spending rules remain in force. Players can seek ruler-specific pieces, use Rare gear and ordered rune pairs, or invest in a full set. Visit the stash to track permanent discoveries across characters. See [equipment](docs/ITEMIZATION.md), [crafting](docs/CRAFTING.md) and the [release report](docs/V072.md).

## v0.7.3 • The broken bell

Select a region and format independently. Expeditions have a second court with its own drops, while tier 5 Hunts awaken that region’s pinnacle. Paired lights near extraction point to voluntary challenges. Return safely with a fragment to read it at Haven. See [world guide](docs/V073.md).

## v0.8.1 • Advanced gameplay depth

[Combat and progression guide](docs/V081.md). Primer skills set up weapon conversions or defensive recovery. Shared elemental reactions reward attack order. After a branch event choose a material-oriented trial, accept extra reinforcements for a rarer prize or leave. Repeated ruler clears unlock a choice of exclusive on a future run. Successful extraction remains part of the reward loop.

## v0.8.2 • Life in Haven

A character can keep a personal style across equipment upgrades, link a named outfit to a saved build and practice against effigies before risking a trip. Appearance discoveries come from permanent gear. The shared stash can prioritize equipment categories and hold crafting stock. Gold stays with its owner. The Archivist shows lifetime progress and title awards with no combat benefits. See the [Haven guide and validation checklist](docs/V082.md).

## v0.8.3a • Visual foundation

The Ancient Crypt landing carries a broken brass halo and spectral votives. Combat warnings stay above player abilities, inventory quality has countable marks and the video menu offers optional mist and vignette. See [the playable study](docs/V083A.md) for controls and current limitations.

## v0.8.3b • Recognizing the procession

Starting mantles identify the six callings. Any compatible equipment can cover them. A visible helmet covers hair and scars. Hide it in the Stylist to reveal the saved head. Spot support enemies by the mint cross or violet crescent, guards by a high shield and pinnacle rulers by suspended gems. Read attack boundaries from floor warnings. [Actor coverage and review](docs/V083B.md).

## v0.8.3c–f • Region and combat cues

Follow threshold lamps and the objective journal between rooms. A dashed rush line shows travel direction. The red landing circle identifies the area at risk. A brief cold or gold burst marks shield or barrier absorption. Rare drops gain extra ticks where filters allow them. The critical pause affects the visible trail only. Change effects, screen motion and the seven mixer levels independently in Settings. See [gallery and review](docs/V083CF.md).
