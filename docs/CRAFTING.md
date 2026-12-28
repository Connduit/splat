# The blacksmith

Visit the smith in Haven. Use the arrows to select a recipe, select pack gear,
cycle the target or material, review the cost and confirm. Equipped items must
be unequipped first. Ordinary right-panel tempering and recycling remain
available. Iron comes from drops and recycling. Rare or better salvage also
yields one dust. These numbers are provisional.

| Operation | Gold | Iron | Dust | Outcome |
| --- | ---: | ---: | ---: | --- |
| Temper | 15 | 3 | 0 | +2 base per rank, up to three |
| Erase / add | 8 / 12 | 1 / 3 | 0 | Vacate a slot / random prefix or suffix within budget |
| Replace | 16 | 3 | 0 | New eligible stat in selected group |
| Roll | 6 | 1 | 0 | Random value, same stat and tier |
| Reforge | 15 | 4 | 0 | Replace all rolls |
| Preserve | 24 | 5 | 1 | Reforge all except chosen roll |
| Improve | 30 | 6 | 2 | One tier stronger, random value in new range |
| Open socket | 15 | 3 | 0 | One on accessories, two elsewhere at most |
| Inlay / extract | 10 / 4 | 3 / 1 | 0 | Forge rune in place / destroy last rune |
| Enchant / cleanse | 20 / 5 | 4 / 1 | 1 / 0 | Replace single enchantment / erase |
| Create | 12 | 4 | 0 | Random Uncommon at character level in a free slot |

All non-starter equipment can take any of six runes once per stat. Choose
physical damage, elemental damage, armor, recovery, speed or summon damage.
Runes are made directly from iron. Replacement requires removal. Enchants
grant efficiency, status duration or life on kill. Dust pays for targeted
crafting. There is no separate rune bag or runeword system.

Smithing.Prepare previews eligibility without rolling. Craft checks the
recipe, owner, pack position, item reference, lock, resources and capacity.
A transformed item is restored and validated before replacing its previous
object with the same GUID. Stale item references cannot spend twice. Creation
requires a new GUID. Only then are materials deducted. The hub saves the
result. If disk access fails the unsaved session must be retried.

## Gate costs

Dungeon preparation uses existing gold and iron. See [modifier operations](DUNGEON_MODIFIERS.md). The gate edits the next contract only. Permanent equipment changes, rune crafting and salvage remain blacksmith services.
