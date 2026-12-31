# Milestones 9.2–9.3 • Classes and specializations

## Starting balance

New characters start with 30 empty inventory slots and their class gear equipped. Each class starts with a maximum of 50 primary resource, including innate Wisdom. Additional Wisdom grants 3 Mana or Energy per point. Mana regenerates at 2% of maximum per second before flat bonuses. Rogue and Ranger recover 36% and 24% of maximum Energy per second respectively. Secondary Energy recovers 25% per second. Willpower adds 1 per point to primary resource recovery.

All classes have 240 base movement, 15% base crit chance,
2× critical damage, and access to all weapon types. These are initial tuning
values. The totals below include attributes, innate bonuses and equipped gear.
Attribute order is Strength, Dexterity, Intelligence, Vitality, Wisdom, Willpower.

| Class | Attributes | HP / armor | Innate | Main / off hand | Manual + automatic |
|---|---|---|---|---|---|
| Warrior | 6/2/1/5/1/0 | 355 / 35 | +12% physical | Sword | Cleave + Blade Orbit |
| Mage | 1/1/6/2/5/3 | 270 / 12 | +12% elemental resistance | Staff | Fireball + Frost Nova |
| Rogue | 2/6/1/2/1/2 | 275 / 18 | +12% speed | Fang | Flurry + Venom Blades |
| Ranger | 3/6/2/2/2/1 | 290 / 19 | +8% crit | Bow | Piercing Shot + Rain of Arrows |
| Necromancer | 1/2/5/3/4/1 | 290 / 16 | +10% elemental | Staff | Soul Bolt + Raise Skeleton |
| Paladin | 4/1/2/5/3/1 | 350 / 48 | +8% elemental resistance | Sword / Buckler | Holy Strike + Healing Aura |

## Combat resources

Provisional starting values include class attributes. Each class has a native primary pool.
All six classes use one secondary meter. At three or more charges a successful manual damage cast spends all stacks. Rogues instead spend from one point with Execution or manual drain skills. Automatic spenders are Warrior retaliation, Mage chains, Ranger traps, Necromancer summons and Paladin holy damage. A spend adds 10% damage per point before specialization and talent adjustments. Once the gain timer expires, lose one point per second.

| Class | Primary start / max | Recovery/s | Secondary | Cap | Delay | Gain |
|---|---|---:|---|---:|---|---|
| Warrior | Rage 0 / 50 | 0 | Momentum | 5 | 5s | Weapon contact, sweep, damage taken or moving in combat |
| Mage | Mana 50 / 50 | 4 | Arcane Charges | 4 | 7s | Fire, cold, lightning or arcane casts and critical weapon hits. Archmage gains on all paid casts with cap 6 and delay 9s |
| Rogue | Energy 50 / 50 | 20 | Combo Points | 5 | 6s | Weapon hits, traps or native poison status casts |
| Ranger | Energy 50 / 50 | 13 | Focus | 5 | 6s | Weapon hits, traps, summons or holding position in combat |
| Necromancer | Mana 50 / 50 | 2 | Essence | 6 | 8s | Kills, corpse skills, drains, summons and native rot. Death Knight also gains on contact |
| Paladin | Mana 50 / 50 | 2 | Faith | 3 | 6s | Weapon hits, blocks, healing, shields or holy casts. Prayer raises cap to 5 and delay to 10s |

Movement and stationary gains require 1.25 continuous seconds. Base gain intervals in table order are 0.45, 0.45, 0.1, 0.6, 0.35 and 0.6 seconds. Archmage uses 0.3 and Prayer uses 0.4. Casting checks the base skill for generation and spending, so damage conversions do not change the class gate.

Rage gains 10 per weapon attack that connects and 8 on taking damage. After
four seconds outside combat it loses 4/s. Runs start idle. Wisdom and Willpower
affect native maximum and recovery. Recovery offsets decay. Hits across one
cleave or piercing shot count once. Secondary gains are capped at two per event
and have independent time gates. Charge spenders skip ordinary cast generation.
Temporary barriers absorb damage before Energy Shield and health.

### Primary specialization interactions

- Juggernaut reduces incoming damage by 15% at half Rage or higher.
- Archmage gains two charges for casts costing at least 15 and deals 14% extra damage per charge. Battlemage still unlocks Rage.
- Assassin doubles gain on crit and spends at 18%. Trickster gains extra on every third weapon hit and trims other cooldowns on spend. Duelist doubles melee gains and gains on block.
- Beastmaster companions, Trapper pulses and Soulbinder spirits use fixed base powers of 45, 18 and 23. Lich retains decay on paid manual attacks.
- Faith grants a four-second barrier of six per point spent. Templar doubles this shield, gains on damage and doubles healing gains. Crusader doubles weapon gains and spends at 14%. Inquisitor doubles gains against afflicted targets.

### Costs and access

Fireball costs 16 Mana and Whirlwind costs 25 Rage. Once the native cost pool is unlocked, class conversions offer
Rogue Quick Sweep (20 Energy for Whirlwind), Ranger Fire arrows (20 Energy for
Fireball) and Paladin Holy sweep (30 Mana for Whirlwind). Fireball on a Warrior
requires a Mana pool or the Fury Infusion talent. Without either, gear conversions and supports cannot substitute Rage for Mana.
Blizzard requires Mana even with Fury Infusion. Arcane Initiation or the Starwell unique unlocks Mana. Ordinary Mana gear only improves an existing pool. A Mage also needs Rage access before Spellsteel can convert a Rage skill.
Frost Nova costs 14 Mana and Blade Orbit costs 12 of the casting hero’s primary resource. Both leave 12 in reserve. Chain Lightning and
Healing Aura cost 12 and 10 Mana respectively, each leaving 16 in reserve.
K assigns unlocked skills and allows one favorite with 10% cooldown reduction.

See [talent and equipment options](TALENT_SYSTEM.md) for access beyond the
starting class. Compare matched seeds for boss downtime and resource starvation.

## Permanent progression

In Haven press N for permanent progression. See [talent rules and branch index](TALENT_SYSTEM.md). Class training
costs one point, adds the class bonus below and grants 20% additive damage to
the starting manual skill while both starting skills are equipped. Tab shows
progress in combat. Only equipped skills can satisfy the pair.

| Warrior | Mage | Rogue | Ranger | Necromancer | Paladin |
|---|---|---|---|---|---|
| +35 HP | +12% elemental | +6% crit | +12% attack speed | +15% area damage | +22 armor |

Choose a primary at level 20. At 40 a different path of the same class grants limited branch access. Only the primary supplies the following innate and mechanic.

| Class | Primary | Mechanic | Innate |
|---|---|---|---|
| Warrior | Berserker | At half Rage or more, attack 40% faster. | +10% attack speed |
| Warrior | Juggernaut | Taking damage restores 12 shield every 2s. Start with 30 shield. | +30 armor |
| Warrior | Blademaster | Every third weapon swing or shot is a guaranteed critical. | +30% crit multiplier |
| Mage | Elementalist | Chain Lightning chills. Status skills gain 60% status duration. | +15% elemental damage |
| Mage | Archmage | Above half Mana, damaging skills gain 45% damage. | +60 capacity |
| Mage | Battlemage | Weapon hits empower the next manual cast by 65%. | +18 armor |
| Rogue | Assassin | Weapon hits against full-health enemies always crit. | +45% crit multiplier |
| Rogue | Trickster | Every third weapon hit restores 20 Energy and trims 1s from cooldowns. | +10% speed |
| Rogue | Duelist | With a weapon in each hand, attack 40% faster. | +10% attack speed |
| Ranger | Marksman | Weapon projectiles pierce two additional enemies. | +7% crit chance |
| Ranger | Beastmaster | A hawk periodically strikes a nearby target (1.4s). | +12% physical damage |
| Ranger | Trapper | Every third weapon hit sets a chilling trap at the target for 4s. | +20% area |
| Necromancer | Lich | Paid casts add Shadow decay to manual hits. | +15% elemental damage |
| Necromancer | Soulbinder | Kills bind up to three attacking souls for 8s each. | +40 health |
| Necromancer | Death Knight | Weapon hits drain 5 health once per attack. | +28 armor |
| Paladin | Templar | Healing Aura restores 25 shield. Start with 60 shield. | +22 armor |
| Paladin | Crusader | Every third weapon attack releases a Holy nova. | +15% physical damage |
| Paladin | Inquisitor | Deal 35% more direct damage to afflicted enemies. | +15% elemental damage |

The hawk and bound souls are player-relative attackers. Each attacks one visible
target within 380 units every 1.4 seconds, with 36 physical or 17 Shadow base
power respectively. They have no navigation, health, equipment or commands.
Traps pulse every 0.75 seconds within 110 units. Holy and Shadow scale with
elemental damage and use mean fire, cold and lightning resistance. Decay
ticks for 8 base Shadow power every second for four seconds, alongside Burn.
Independent summon AI, individual Holy and Shadow resistances,
and cross-class paths remain deferred.
