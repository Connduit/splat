# DarkARPG game design

## Confirmed direction

DarkARPG is an original isometric 2D dark fantasy action RPG. It combines permanent equipment-driven builds, temporary roguelite decisions and dense horde encounters. Positioning should matter for both a precision shooter and a character built around automatic abilities. Start with single-player. Keep the option of future cooperative play open. Use original names, art, encounters and worldbuilding.

## The run

1. Prepare in a town or hideout. Equip weapons, armor and abilities and allocate permanent upgrades.
2. Choose a dungeon or encounter, enter, explore and fight. Pick up experience and loot.
3. Gain run levels and choose randomized upgrades. Combine abilities, modifiers and weapon evolutions to adapt the build.
4. Complete the objective or defeat the boss. Extract to secure rewards.
5. Improve the persistent character and attempt harder encounters.

| State | Contents | Lifetime |
| --- | --- | --- |
| Persistent character | Character XP and levels, attributes, passive tree, equipment and affixes, mastery, currencies, crafting, dungeon unlocks and extracted rewards | Retained across runs and deaths |
| Current run | Pickup XP, run levels, upgrade choices, temporary stats, additional abilities, evolutions, synergies, buffs and pending loot | Temporary. Death discards all pending loot and run upgrades |

Successful extraction transfers secured rewards to permanent ownership. A failed run cannot destroy previously secured equipment or progression. A permanent build should influence viable run choices without prescribing a rigid class. Randomized gear, build-defining uniques and currencies provide longer-term goals. Keep content definitions separate from character and run instances.

## Combat and weapons

Movement supports eight directions while mouse aim remains independent. The design supports manual, automatic, passive and triggered abilities, summons, dodging, appropriate blocking, projectiles, area damage, statuses, critical hits, damage conversion and skill modification. Weapon behavior can range from targeted shots to melee combinations and independent summons. Evolutions and interactions between abilities are part of run progression.

Planned families include swords, greatswords, axes, daggers, spears, hammers, scythes, bows, crossbows, thrown weapons, firearms, staves, wands, spellbooks, summoning weapons and exotic magical implements. Specific weapons, timing and balance remain open.

## Encounters and performance

Support survival arenas and explorable dungeons, including boss hunts, endless survival, objective defense, handcrafted campaign encounters and generated endgame maps. Layout, duration, objectives, difficulty modifiers and enemy composition should vary independently. Include distinct enemies, elites and bosses. The fixed courtyard is a test fixture.

Target 200–1,000+ simultaneous enemies depending on hardware and encounter complexity. See the [first measurements](HORDE_BENCH.md) for simulation and software rendering limits. Profile representative movement, targeting, collision, projectile and effect loads before selecting optimizations.

## Open questions and proposals

- How much manual input should automated builds reward? Compare a manually aimed shot with a timed automatic ability in a later test.
- How should mastery affect the upgrade pool? A weighted draft is one candidate. Evolution conditions and reroll rules are undecided.
- Which objectives permit extraction, and when can players leave? Compare immediate extraction with optional higher-risk rooms. Prior secured assets always remain safe.
- What dungeon lengths, map costs, crafting sinks, difficulty curves, frame budgets and reference hardware should define balance and performance?

These proposals are experiments. The review build uses a final-room gate, an Ember and Echo evolution, and a small permanent wand loadout to test these ideas. The larger weapon catalog, branching dungeon layouts and mastery-weighted drafts remain design options.
