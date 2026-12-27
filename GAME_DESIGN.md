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
