# Splat design

## Confirmed direction

A three-quarter top-down pixel-art action RPG with modern effects, large
survival arenas and exploration dungeons. Combine manual and automatic combat
with a universal dodge. Support hundreds of enemies and benchmark 1,000 or more.
Start single-player and leave room for future cooperation.

Long-term character building includes permanent progression, temporary run
upgrades, flexible classes and specializations, main-hand and offhand gear,
randomized items, skill customization and crafting. Extraction protects loot.
Death costs unprotected loot. These systems are future work.

## Current prototype

The crypt supports keyboard movement, independent mouse aim, zoom, dodge
and stress testing. Hollows pursue and strike the player on individual cooldowns. Players can pass through crowds.
The placeholder art, distances, speed and debug spawn schedule are tuning
defaults. No final balance, combat controls or encounter rules are implied.

## Combat prototype

Mouse-directed basic attacks repeat while held. The sword cleaves, the bow
fires single-target physical shots and the staff bursts on enemy contact.
Two-handed weapons reserve the offhand. No offhand attacks or inventory yet.
Health reaching zero disables movement and new attacks until debug revival.
No loot or persistent penalty applies. Dodge currently grants no immunity.

Strength, Dexterity, Intelligence, Vitality, Wisdom and Willpower are planned
primary attributes. No conversion to secondary stats is decided. The current
player has 300 HP, 25 armor, +4 flat damage, 15% crit chance and double crits.
Default Hollows have 30 HP and deal 5 physical damage once per second within
38 units. These values and the mitigation curve are prototype tuning.

## Skill prototype

Four manual and four automatic slots coexist with weapons and universal
dodge. The first two manual slots and all automatic slots start populated.
Current tuning lives in Scripts/Skills/SkillCatalog.cs. Mana starts at 100
and recovers 10 per second while alive. Automatic examples cost no Mana.

| Skill | Activation | Cooldown | Mana | Effect |
| --- | --- | ---: | ---: | --- |
| Fireball | Manual | 0.85 s | 16 | Fire blast on enemy impact, Burn on survivors |
| Whirlwind | Manual | 4 s | 25 | Moving physical pulse every 0.25 s for 1.5 s |
| Chain Lightning | Automatic | 2 s | 0 | Up to five distinct visible targets, 145-unit jumps |
| Blade Orbit | Automatic | 6 s | 0 | Three blades for 4 s, 0.4 s shared hit interval per target |
| Frost Nova | Automatic | 4 s | 0 | Cold pulse and Chill within 155 units |
| Healing Aura | Automatic | 3 s | 0 | Restore up to 22 missing HP |

Chill reduces movement speed by 40% for two seconds. Burn deals fire damage
each second for three seconds. Both refresh without stacking. Poison ticks
each second for four seconds and stacks up to five times. Reapplication
refreshes all stacks, preserves the next tick time and uses the latest
source snapshot. Ticks at the end of the duration count. The optional
Venom trigger ignores poison crits to avoid self-refresh.

The development boost adds 50% damage, 25% cooldown reduction, 25% radius,
two projectiles, two chain targets and 50% duration where tags permit.
These are examples for tuning. Permanent unlocks and skill tree rules remain open.
