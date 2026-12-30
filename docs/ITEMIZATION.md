# Equipment in v0.7.2

## Design

Rarity sets the roll budget. Item level opens possible tiers. An inscription
changes what a particular base can do. A Rare with two useful stats may suit
a build better than a Legendary with four unrelated stats.

| Rarity | Explicit slots | Strongest possible tier | Default weight | Iron |
| --- | ---: | ---: | ---: | ---: |
| Common | 0 | 4 | 550 | 1 |
| Uncommon | 1 | 4 | 270 | 2 |
| Rare | 2 | 3 | 120 | 4 |
| Epic | 3 | 2 | 45 | 7 |
| Legendary | 4 | 1 | 13 | 12 |
| Mythic | 5 | 1 | 2 | 20 |

T4 opens at level 1, T3 at 5, T2 at 9 and T1 at 13. Their relative weights
are 40, 30, 20 and 10 among eligible tiers. Multiply each affix range by
1, 2, 3 or 4 respectively and roll inclusively. All numbers here are tuning
values. Hold Tab while hovering to inspect modifier types, roll ranges and tier limits.

## Authoring

- Add a stable base ID in ItemCatalog. Supply its compatible slots, base,
  implicit, level, attack profile and glyph. Reuse arc and projectile behavior.
  Quivers require a bow profile, including a crossbow. All other two-handed
  profiles exclude offhands. Dual wield contributes 40% of offhand weapon
  rolls to the main attack. A wand uses a one-handed staff profile.
- Give each affix a stable GearStat and optional skill ID, family, kind, category mask,
  level, range and weight. Wire its actual effect before allowing generation.
  Attribute and power families are mutually exclusive within an item.
  Set tier weights and scales in Smithing. Keep save names stable.
- Add named items through Inscription.All with a compatible base and a
  unique ID. Count distinct pieces per collection. Pair and trio effects
  stack. Check stat removal on unequip. Curses apply their own penalty. The original three reduce movement by 15% each. Relics occupy ordinary gear slots.
- Equipment effects add to the same gear totals, skill modifiers, resource
  rules and gated reactions used by talents. Block caps at 40%, evasion at
  25%, equipment shots and pierce at +2 each and equipment chains at +3.
  Secondary spending bonuses only apply when the skill spends existing stacks.

## Persistence

Version 8 preserves item GUIDs, base and affix rolls, ranks and balances.
Older saves initialize absent sockets, filters, dust and supports with defaults.
An empty version 7 roster stays empty. Before first replacement the store archives
the old JSON alongside the save with its version and profile ID. It also keeps
the ordinary previous backup. Unknown content or duplicate IDs fail restoration.
Keep the original file, restore the matching definitions or add an explicit ID
migration, then retry. Never regenerate a missing item or award it again.

[Catalog](ITEM_CATALOG.md) · [Forge](CRAFTING.md) · [Loot](LOOT_SYSTEM.md) · [Skills](SKILL_SUPPORTS.md)

## Regional generation

v0.5 uses the same bases, affix eligibility, named rolls, sockets, filters and forge recipes. Region focus restricts eligible categories for selected sources. Hunts target one category with a five-level bonus on the ruler roll. Delve ruler level bonuses rise from one to eight. See [loot distribution](LOOT_SYSTEM.md).

## v0.6 attunement

The contract selector enumerates the existing inscriptions and smithing runes plus five equipment categories. Each target keeps its stable content ID or a category or rune key. The rolled base, eligible affixes and item ID still come from ItemGenerator. Rune targets occupy one valid socket. Named and category targets still use normal ownership, filtering and equipment validation. See [endgame rewards](ENDGAME.md).

## Equipment branches and skill effects in v0.7.2

See the [catalog](ITEM_CATALOG.md) for the full base and inscription tables. The 33 ordinary roots have two additional profiles. Level 5 gear requires four points in one attribute. Level 12 gear needs eight. These checks count starting and allocated points. Equipment cannot qualify itself. Remove pieces that rely on allocated points before refunding them. The same check applies to auto-equip.

The 150 affix families include 116 individual skill families. Each damaging skill has a suffix on weapons, offhands and accessories with weight 1, a base roll of 8–14% and an item-level gate of the greater of 5 and one third of its unlock level rounded down. Each applies additively to that skill through normal cast resolution. The other new families modify weapon reach, projectile speed, riposte after blocking, high-resource attack speed, or direct damage against fresh, weakened or afflicted targets or while wounded.

An item can supply one free support to a particular learned skill when its support slot is empty. Manual links take priority. Duplicate copies supply the same behavior once. Other gear bonuses still add normally. Check the skill tooltip for the actual support source. Rune bonuses and curses are rebuilt on equipment changes. Sets count distinct inscription IDs and retain both bonuses at three pieces.
