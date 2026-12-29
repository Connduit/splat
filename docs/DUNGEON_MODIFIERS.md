# Dungeon modifiers

The gate rolls a stable offer for a character, format, tier and entry counter. Regional exclusions filter that offer. Entering advances the counter. Reopening the same panel cannot reroll modifiers. Paid changes persist on one prepared contract per hero. Other activities remain available. Replacing a paid route asks for confirmation. Starting the selected contract consumes preparation before play, including on abandonment.

## Compatibility

DungeonMod.Pool contains the generation data. Each effect ID can appear once. A roll must start with risk. A single tempo, guard, field, player and fortune effect can appear. Brutal excludes Frailty in either order. Fortune effects have weight 3, others 10. Tiers have one spare slot on initial generation. The gate shows the exact risks and relative equipment chance contributions.

| ID | Effect | Risk | Drop bonus | Eligibility |
| --- | --- | ---: | ---: | --- |
| frenzy | 25% faster non-boss attack recovery | 2 | 7% | Tempo |
| rush | 18% more movement | 2 | 7% | Tempo |
| armor | 28 armor | 2 | 7% | Guard |
| ward | 16% elemental resistance | 2 | 7% | Guard |
| force | 15% stronger hits | 3 | 10% | Excludes Frailty |
| overrun | 25 percentage points more group density | 2 | 8% | All |
| elites | Shorter elite intervals | 3 | 10% | Wave formats, T3 |
| reserve | Three additional reinforcements | 2 | 8% | Room formats |
| assault | 20% shorter wave interval | 2 | 7% | Wave formats, T2 |
| corrupt | Extra champion in main combat rooms | 3 | 12% | Room formats, T4 |
| fire | 26 fire damage per pulse | 3 | 10% | Field, outside Woods, T3 |
| arcane | Arcane pulses with 25% shorter interval | 2 | 7% | Field |
| wide | Pulse radius +22 | 2 | 7% | Field |
| attrition | Healing reduced by a quarter, minimum one | 3 | 10% | Player, T5 |
| strain | Passive recovery reduced by a quarter | 2 | 8% | Player, T3 |
| frail | 30% less player armor | 2 | 8% | Player |
| hoard | 20% extra relative equipment chance | 0 | — | Fortune |
| iron | Two extra iron on successful iron rolls | 0 | — | Fortune |
| fine | Eight percentage points more rarity upgrade chance | 0 | — | Fortune |

Reroll costs 12 gold and 2 iron. Add costs 18 and 3. Remove costs 20 and 3 and must leave risk. Replace costs 15 and 2. Select a slot and choose a compatible modifier from the replacement list. Attune a named ruler reward for 30 and 5. These are provisional sinks comparable to smithing. Tier choice is free. Paid edits validate the resulting contract and roll back balances on save failure. No action converts loose equipment to materials during play.

Extend the pool with a stable ID, risk, reward, eligibility and weight. Bind its effect at the relevant execution point in Contract.Scale, Contract.Tune, Exploration, RegionalHazards, Combatant, ClassCombat or WorldLoot. Verify generation coverage in ProfileTest and gameplay in the existing scenes.
