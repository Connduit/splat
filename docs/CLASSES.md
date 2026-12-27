# Milestones 9.2–9.3 • Classes and specializations

## Starting balance

All classes have the same dodge, 240 base movement, 15% base crit chance,
2× critical damage, and access to all weapon types. These are initial tuning
values. The totals below include attributes, innate bonuses and equipped gear.
Attribute order is Strength, Dexterity, Intelligence, Vitality, Wisdom, Willpower.

| Class | Attributes | HP / armor | Innate | Main / off hand | Manual + automatic |
|---|---|---|---|---|---|
| Warrior | 6/2/1/5/1/0 | 355 / 35 | +12% physical | Sword | Whirlwind + Blade Orbit |
| Mage | 1/1/6/2/5/3 | 270 / 12 | +12% elemental resistance | Staff | Fireball + Frost Nova |
| Rogue | 2/6/1/2/1/2 | 275 / 18 | +12% speed | Fang | Whirlwind + Chain Lightning |
| Ranger | 3/6/2/2/2/1 | 290 / 19 | +8% crit | Bow | Fireball + Chain Lightning |
| Necromancer | 1/2/5/3/4/1 | 290 / 16 | +10% elemental | Staff | Fireball + Blade Orbit |
| Paladin | 4/1/2/5/3/1 | 350 / 48 | +8% elemental resistance | Sword / Buckler | Whirlwind + Healing Aura |

| Resource | Start / max | Recovery per second | Event gains |
|---|---|---|---|
| Rage | 30 / 93 | 0, loses 4 while idle | 10 per weapon hit, 8 when hurt |
| Mana | 130 / 130 | 13 | None |
| Energy | 53 / 53 | 21 | None |
| Focus | 40 / 81 | 2, plus 4 while idle | 12 per weapon hit |
| Essence | 48 / 107 | 1 | 7 per enemy killed |
| Faith | 35 / 94 | 2 | 4 per weapon hit, 9 when hurt, 12 per successful healing cast |

Idle begins after four seconds without dealing or receiving damage. Runs begin
idle. An attack can pay once across a cleave, blast or piercing shot. Weapon
payouts never come from spells, status ticks, companion strikes or retaliation.
Kills count once, including kills by skills. Healing at full health pays nothing.
Wisdom and Willpower supply capacity and recovery to every class, including
from older Mana equipment. Recovery offsets decay. Health and shield are separate.

Fireball costs 16 and Whirlwind costs 25 of the active pool. Automatic skills
use cooldowns alone. Every hero retains the three protected starter weapons
and unlocks Fireball and Chain Lightning. Class starters bypass their ordinary
unlock levels. In Haven, K lets one unlocked slotted skill become a favorite,
reducing its base cooldown by 10% while equipped. The choice follows skill ID.

Warrior can clear packs in melee but must reconnect after downtime. Mage trades
low armor for sustained spell access and crowd control. Rogue has short reach,
high attack speed and fast recovery. Ranger sustains casts by landing ranged hits.
Necromancer starts with three Fireballs but needs kills to sustain them and
can struggle against a lone boss. Paladin trades ranged clear for armor and healing.
Mage and Necromancer start with existing elemental and orbit synergies respectively.
Measure time to first level, boss time, resource starvation and damage taken on
matched seeds before treating these values as balanced.

## Permanent progression

In Haven open N → Specializations. Earn one path point per permanent level
after level one. Spending shared passive points is independent. Class training
costs one point, adds the class bonus below and grants 20% additive damage to
the starting manual skill while both starting skills are equipped. Tab shows
progress in combat. Temporary skills can satisfy the pair for that run only.

| Warrior | Mage | Rogue | Ranger | Necromancer | Paladin |
|---|---|---|---|---|---|
| +35 HP | +12% elemental | +6% crit | +12% attack speed | +15% area damage | +22 armor |

At level 3 select a primary path for its innate bonus and defining mechanic.
Foundation costs one point and unlocks a choice between Technique (one point)
and Mastery (two points). At level 8 a different path of the same class can
supply its Foundation only. Reset in Haven clears both paths and training
and returns exactly the spent points. Points beyond this small tree remain
unspent. Unlock levels are class settings in Scripts/Profile/Classes.cs.

| Class | Primary | Mechanic | Innate | Foundation | Technique | Mastery |
|---|---|---|---|---|---|---|
| Warrior | Berserker | At half Rage or more, attack 40% faster. | +10% attack speed | +4 strength | +8% speed | +25% physical damage |
| Warrior | Juggernaut | Taking damage restores 12 shield every 2s. Start with 30 shield. | +30 armor | +5 vitality | +8% resistance | +90 health |
| Warrior | Blademaster | Every third weapon swing or shot is a guaranteed critical. | +30% crit multiplier | +5 dexterity | +12% attack speed | +12% crit chance |
| Mage | Elementalist | Chain Lightning chills. Status skills gain 60% status duration. | +15% elemental damage | +5 intelligence | +12% area | +24% area damage |
| Mage | Archmage | Above half Mana, damaging skills gain 45% damage. | +60 capacity | +6 wisdom | +5 recovery/s | +14% cooldown reduction |
| Mage | Battlemage | Weapon hits empower the next manual cast by 65%. | +18 armor | +5 strength | +10% attack speed | +25% elemental damage |
| Rogue | Assassin | Weapon hits against full-health enemies always crit. | +45% crit multiplier | +4 dexterity | +10% speed | +14% crit chance |
| Rogue | Trickster | Dodges recover 20 resource and trim 1s from cooldowns. | +10% speed | +5 dexterity | +12% area | +14% cooldown reduction |
| Rogue | Duelist | With a weapon in each hand, attack 40% faster. | +10% attack speed | +5 strength | +20 armor | +25% physical damage |
| Ranger | Marksman | Weapon projectiles pierce two additional enemies. | +7% crit chance | +5 dexterity | +30% crit multiplier | +25% physical damage |
| Ranger | Beastmaster | A hawk periodically strikes a nearby target (1.4s). | +12% physical damage | +5 strength | +45 health | +20% attack speed |
| Ranger | Trapper | Dodging leaves a chilling trap for 4s. | +20% area | +6% speed | +15% area damage | +15% cooldown reduction |
| Necromancer | Lich | Spending Essence adds Shadow decay to manual hits. | +15% elemental damage | +5 intelligence | +25 capacity | +25% area damage |
| Necromancer | Soulbinder | Kills bind up to three attacking souls for 8s each. | +40 health | +5 vitality | +3 recovery/s | +25% elemental damage |
| Necromancer | Death Knight | Weapon hits drain 5 health once per attack. | +28 armor | +6 strength | +45 health | +20% attack speed |
| Paladin | Templar | Healing Aura restores 25 shield. Start with 60 shield. | +22 armor | +5 vitality | +9% resistance | +15% cooldown reduction |
| Paladin | Crusader | Every third weapon attack releases a Holy nova. | +15% physical damage | +6 strength | +15% area | +25% elemental damage |
| Paladin | Inquisitor | Deal 35% more direct damage to afflicted enemies. | +15% elemental damage | +5 intelligence | +7% crit chance | +25% area damage |

The hawk and bound souls are player-relative attackers. Each attacks one visible
target within 380 units every 1.4 seconds, with 36 physical or 17 Shadow base
power respectively. They have no navigation, health, equipment or commands.
Traps pulse every 0.75 seconds within 110 units. Holy and Shadow scale with
elemental damage and use mean fire, cold and lightning resistance. Decay
ticks for 8 base Shadow power every second for four seconds, alongside Burn.
Independent summon AI, individual Holy and Shadow resistances, larger trees,
cross-class paths and new ability libraries remain deferred.
