# Talent system · 9.4

In Haven use **N** to preview routes, allocate ranks or refund them. **K** still manages the loadout.
A hero can build across weapons and skills regardless of class. Only class and specialization
trees depend on the starting class. Run upgrades expire independently.

## Current tuning

Shared, class and specialization talents have independent budgets. Each equipped skill earns its own XP from monster kills.

| Permanent level | Shared | Class before guardian bonuses | Both paths combined |
|---|---:|---:|---:|
| 20 | 19 | 6 | 1 |
| 50 | 49 | 16 | 8 |
| 100 | 99 | 33 | 21 |

Gain one shared point per level after 1 and one class point at levels 3, 6, 9 and so on.
Each character also earns one class point for the first unassisted kill of each distinct
guardian. Repeating a guardian at a higher difficulty gives no additional points.
Refunds return points to the original tree’s pool.

Choose a primary at 20 for its immediate
[innate bonus and combat mechanic](CLASSES.md). Gain one path point at 20 and every
four levels thereafter. At 40 choose a different path within the class. Only its
first two tiers are available, capped at four points total, without its innate or keystones.


Minor, major and notable nodes cost one point per rank. Some have two ranks.
Follow any incoming route with at least one allocated rank. Cross-links can bypass
a prerequisite chain. Each keystone costs two points and needs earlier investment
in its own branch equal to the number of preceding tiers. The first two keystones
in each row below conflict. Other endpoints can coexist within budget.

Refund a rank, branch or tree in Haven. To change specializations reset both
choices and their ranks together. A refund that strands other ranks fails before
gold changes hands. Refunds cost two gold per point at every level, plus
ten gold when clearing the choices. Training refunds all allocated attributes separately at two gold per point.

## Branch → keystone index

The shared graph has 172 nodes including nine legacy passives and seven side options.
At level 100 a character earns 99 shared points against 218 points of compatible choices.
Each class tree has 106 points of compatible choices for 33 level points and up to 18 guardian points.

At tier three of each main shared or class branch, two nine-node paths open alongside
the original route. Invest in either or both. The two new keystones at the bottom of
each pair exclude each other. Reaching one requires its predecessor and 11 earlier
points in the same branch. Diagonal links between neighboring paths let you pick up
utility without starting another branch, but those shortcuts still respect the
keystone investment requirement.

For example, Warrior Might offers Giant Slayer for finishing low-health enemies
or Fault Line for wider area attacks. Mage Spellcraft offers Refraction for extra
projectiles or Arcane Duel for weaving weapon attacks into manual casts.

Steel → Heavy Hand · Mystic → Arcane Covenant · Ballistics → Throughshot · Bastion → Stoneheart · Well → Deep Well · Wayfarer → Quickstep

Each class has 84 nodes including training and two side options. Each of its three
specializations has 18 nodes. The table lists all 54 specialization branches alongside
the 18 class branches. Names identify combinations of effects, many of which reuse
the same stat or combat rule.

| Class | Tree | Branches in order |
|---|---|---|
| Warrior | Class | Might → Kingslayer · Fortitude → Iron Resolve · Discipline → Relentless |
| Warrior | Berserker | Blood Rage → Eternal Fury · Rampage → Avatar of War · Fury → Last Stand |
| Warrior | Juggernaut | Iron Fortress → Living Fortress · Retaliation → Vengeful Guard · Endurance → Immovable |
| Warrior | Blademaster | Weapon Mastery → Perfect Form · Precision → Masters Edge · Battle Forms → Flowing Steel |
| Mage | Class | Arcana → Arcane Well · Elements → Flashover · Spellcraft → Afterimage |
| Mage | Elementalist | Elemental Mastery → Primal Flame · Reactions → Primal Conduit · Overload → Unstable Elements |
| Mage | Archmage | Mana Reservoir → Infinite Reservoir · Arcane Power → Arcane Surge · Spell Weaving → Mystic Aegis |
| Mage | Battlemage | Spellblade → Spellforged · Arcane Armor → Arcane Vanguard · Combat Casting → Arcane Reversal |
| Rogue | Class | Lethality → Coup de Grace · Agility → Fleetfoot · Subterfuge → Chaos Blade |
| Rogue | Assassin | Execution → Death Mark · Venom → Toxic Execution · Ambush → Silent Killer |
| Rogue | Trickster | Illusions → Phantom Echo · Chaos Step → Untouchable · Distortion → Distorted Time |
| Rogue | Duelist | Blade Dance → Dancing Blades · Riposte → Perfect Riposte · Momentum → Relentless Tempo |
| Ranger | Class | Precision → Pinpoint · Wilderness → Survivalist · Tactics → Tactical Retreat |
| Ranger | Marksman | Sharpshooting → Bullseye · Ballistics → Unbroken Volley · Sniper → Patient Hunter |
| Ranger | Beastmaster | Pack Leader → Wild Legion · Primal Bond → Guardian Beast · Predator → Alpha Bond |
| Ranger | Trapper | Explosives → Powder Keg · Snares → Killing Ground · Chain Reaction → Patient Artificer |
| Necromancer | Class | Death Magic → Soul Rend · Summoning → Soul Armor · Soulcraft → Soul Engine |
| Necromancer | Lich | Decay → Endless Decay · Forbidden Magic → Soulfire · Sacrifice → Undying Pact |
| Necromancer | Soulbinder | Soul Harvest → Soul Reclamation · Undead Legion → Legion Commander · Spirit Bonds → Bound Spirits |
| Necromancer | Death Knight | Blood → Crimson Armor · Necrosis → Graveblade · Dark Bulwark → Deathless Guardian |
| Paladin | Class | Devotion → Sacred Font · Protection → Citadel · Divine Power → Zealous Blade |
| Paladin | Templar | Sanctuary → Sacred Bastion · Divine Shield → Divine Intervention · Retribution → Shield of Judgment |
| Paladin | Crusader | Holy Wrath → Divine Judgment · Zeal → Eternal Zeal · Consecration → Hallowed Ground |
| Paladin | Inquisitor | Judgment → Heretics Bane · Condemnation → Unyielding Judgment · Divine Insight → Revelation |

## Skill mastery

See [the library](SKILL_LIBRARY.md) for the other 30 trees generated from effect properties in TalentContent.cs.

Each skill has nine nodes. For example, Fire Barrage trades damage for a projectile,
Cataclysm increases area and power with a longer cooldown, and Inferno creates
short-lived burning fields at impact. Inferno can complement either alternative.

| Skill | Branches in order |
|---|---|
| Fireball | Projectile → Fire Barrage · Explosion → Cataclysm · Burning → Inferno |
| Chain Lightning | Conduction → Stormfront · Voltage → Thunderhead · Static → Cold Current |
| Blade Orbit | Blades → Serrated Ring · Orbit → Outer Rim · Embers → Sun Wheel |
| Frost Nova | Rime → Permafrost · Shatter → Ice Lance · Hail → Whiteout |
| Healing Aura | Restoration → Wellspring · Vigil → Dawn Chorus · Sanctuary → Golden Veil |
| Whirlwind | Cyclone → Gale · Sweep → Hurricane · Rhythm → Second Wind |

## Authoring and saves

Edit Scripts/Talents/Branches.cs. A row starts with the branch ID followed by
one token per tier. Use underscores for spaces. A token like
`Cataclysm/Expand+Potency+Delay` gives the display name and three gifts.
The last token defines the keystone. Define gifts in TalentContent.cs with a stat
or a typed power, icon and effect text. Wire new powers to simulation consumers
and exercise their effects in a test. Build generates routes and positions and
validates the graph at startup. Run Tests/ProfileTest.tscn after edits.

Generated IDs use tree, branch and one-based tier. Preserve all three when editing
released content. Inserting a tier or changing the meaning of a saved rank needs
an explicit migration. Version 4 records ranks by ID and unspent general points.
Level, spent ranks, PathCredit and explicit extra grants determine the other balances.
Versions 1 and 2 pass through Wayfarer conversion. Version 3 retains shared ranks
and class training, archives former choices and purchases in PreviousPaths, and
retains eligible selections. Reselect below-threshold paths once eligible.
The old path allowance less retained training is a floor on earned points.
This protects old purchases but can put veterans ahead of new characters.
Unknown ranks fail validation so backup recovery remains available.

## Playtest priorities

Compare equivalent fresh heroes with and without a keystone on the same seed.
Check low-resource builds, simultaneous cooldown bonuses, companion scaling,
secondary combinations and the price of switching at 30. Recheck reload after a
paid refund. Debug builds support Ctrl+P in Haven for grants and inspection.
Use a separate --playtest profile. Current layouts reuse templates and existing art.
Dedicated portraits, independent summon AI, decoys and a full freeze/shatter
interaction remain future work. Branch names alone do not confer extra mechanics.

## Cross-class investment

- Spark → Arcane Initiation grants 48 Mana with 2%/s or +16 native Mana. Sun Stone adds 20 capacity and 2/s to existing Mana. Starwell explicitly grants access.
- Edge → Inner Rage grants 50 Rage, starting at zero, with 8 on weapon contact and 5 on hurt. Warrior gains 2 more Rage on weapon contact. Continue to Fury Infusion to convert Mana projectiles to Rage at 90% cost.
- Heart → Quick Blood grants 36 Energy with 9/s or +8 native Energy. Whirlwind uses Energy at 110%. Rogue retains Flurry at 80%.
- Rogue tier five improves Combo Point capacity, duration and generation. Rogue paths gain finisher damage in the third branch. Shelter also grants a four-second barrier every third successful weapon attack.
- Efficiency applies before conversion. Refunds return at most the paid cost minus one. Chain Lightning's former refund node now reduces cooldown because the skill is free.
- Fury support is a temporary run upgrade converting Mana projectiles at 85% Rage cost. Spellbreaker's Oath is a level 8 main-hand sword with Arcane Fury. Fire spells cost 75% in Rage and gain 1% damage per two Strength. The sword uses normal item qualities and drops. Both effects require Rage and access to Mana or an eligible Fury Infusion projectile.
- Only the highest priority conversion applies. The sword beats support, followed by Fury Infusion, Quick Blood and starter conversions. Round up once. Unavailable destinations block casting.

These values are provisional. The existing point budgets and path restrictions still apply.

## v0.4 equipment interactions

Equipment power contributions are read from current gear totals. They
never buy nodes or meet point requirements. An affix scaling spent stacks
requires a spend from the Rogue’s Combo Points.
The one attached [support](SKILL_SUPPORTS.md) modifies the talent-adjusted
cast. Rank gates, synergy requirements and the single cost conversion remain.

## v0.7.1 patterns

There are 1,188 skill nodes in 132 nine-node trees. Each learned skill has its own budget, with one point per gem level gained through level 9. The eight-point cap counts each mutually exclusive pair once. Previously allocated ranks above the cap stay active until refunded. The first two endpoints are mutually exclusive. The third can be combined with either. Prerequisites, costs and refunds still use the same graph. The original six retain the bespoke endpoints above.

| Rhythm endpoint | Base effect | Trade-off |
|---|---|---|
| Crossfire | Projectile | Two more shots at −20% damage |
| Packguard | Summon | One more ally at −15% damage |
| Web | Chain | Three more targets at −30% jump distance |
| Lifeline | Drain | Double healing cap at −10% damage |
| Ambush Mine | Trap | Instant arming at −20% radius |
| Vortex | Orbit | Two additional blades at −20% radius |
| Aftershock | Instant pulse, ground or sweep | Repeat every 0.35s for 0.4s at −25% damage |
| Fever | Repeating pulse, ground or sweep | Shorten hit interval by 30% at −15% damage |
| Cadence | Remaining effects | Recast and cost benefits |

A support can override a pattern. For example, Rail fixes Crossfire to one shot. See [support order](SKILL_SUPPORTS.md#v071-support-reference).

### Keystones and charge spending

Arcane Covenant adds half Strength as a damage percentage on native Mana abilities and adds ten percentage points of cooldown. Kingslayer staggers on melee release at a melee damage cost. Flashover freezes on release at a skill damage cost. Chaos Blade trades finisher damage for brief evasion. Pinpoint sacrifices radius for non-explosive pierce. Soul Armor exchanges summon damage for a barrier on summoning. Sacred Font reduces direct healing and turns half the excess into a four-second barrier.

The third endpoint of each primary specialization triggers on manual damage casts, or on Combo Point spending for Rogues. Existing node IDs and the secondary tier limit remain intact.

| Paths | Effect per trigger |
|---|---|
| Juggernaut, Templar, Battlemage | 8 barrier, −10% damage |
| Berserker, Duelist, Trickster | 20% cooldown reduction, −12% damage |
| Death Knight, Soulbinder, Beastmaster | 3 health, −12% damage |
| Marksman, Archmage, Elementalist | Two additional shots or jumps, −15% damage on those skills |
| Trapper, Blademaster, Crusader | +45% radius, −12% area damage |
| Assassin, Lich, Inquisitor | Replace the status with Rot, −10% damage |
