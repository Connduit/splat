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

All eligible equipment can take any of six runes once per stat. Choose
physical damage, elemental damage, armor, recovery, speed or summon damage.
Runes are forged in place. Replacement requires removal. Enchants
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

## Additional costs in v0.6.1

The table lists base costs. For operations on existing gear, use the item's quality as the minimum reagent tier. Common needs no extra stock. In ascending order the others require Tempered Iron, Enchanted Alloy, Rune Steel, Ancient Core and Primordial Shard. Enchanting requires at least Alloy. Raising a tier 4, 3 or 2 affix requires at least Alloy, Steel or Core respectively. The second and third temper require at least Tempered Iron and Alloy. Pay one piece plus one each for item level 13+, two-handed bases and Preserve or Raise. The forge displays owned/required. Create stays a random Uncommon base.

Salvage grants one reagent of the item's tier alongside the original iron and dust. Below item level 9, the yield caps at Steel. Levels 9–12 cap at Core. Shards require Mythic items of level 13 or above. High-level contracts and deep floors help reach these thresholds. No upward conversion exists. Stock is part of each character's v11 pack. Old saves start with empty extra stock.

## Specialized recipes in v0.7.2

Use the recipe arrows, select unlocked pack gear, then choose a target and review the result. The preview shows the required stock and the effect of changing a rune pair. Accessory sockets remain limited to one. Other categories support two.

| New operation | Gold | Iron | Dust | Result |
|---|---:|---:|---:|---|
| Inscribe Runeword | 68 | 10 | 3 | Fills two empty sockets in the listed order on matching Rare+ level 9+ equipment |
| Reverse Rune Order | 8 | 2 | 0 | Swaps two installed runes |
| Replace Last Rune | 16 | 4 | 1 | Destroys the final rune and installs a different one |
| Maximize Selected Roll | 58 | 9 | 3 | Raises an existing roll to its current maximum on Rare+ level 9+ gear |
| Imprint Skill Damage | 42 | 8 | 2 | Replaces a roll with a selected skill suffix |
| Imprint Defense | 30 | 6 | 1 | Replaces a roll with a defensive affix |
| Imprint Damage Type | 36 | 7 | 2 | Replaces a roll with a compatible damage bonus |

Imprinting requires Rare+ gear, item level 5 or higher, and the selected affix's level, type, category and family checks. The tier stays fixed and the new value is random. Imprinting and maximizing require at least Alloy, Steel, Core or Shard for tiers 4, 3, 2 or 1 respectively. The usual quality floor and quantity surcharges still apply. Direct inscription and the second inlay on word-eligible gear require at least Rune Steel. Replacing a rune costs at least Tempered Iron.

Every [runeword](ITEM_CATALOG.md#runewords) requires a specific category, two distinct runes in the exact order, Rare+ quality and level 9+. Only one word can apply per item. Reversing, replacing or destroying a rune immediately changes eligibility. The runes retain their individual bonuses. There is no upward material exchange.

## v0.7.3 • Boss salvage

Salvaging exclusive equipment at Haven adds one [regional reagent](V073.md) or Star Ash for pinnacle exclusives. When upgrading matching exclusive equipment, one available reagent automatically replaces the normal tiered stock cost. Gold, iron, limits and equipment requirements still apply. The pack material switch shows the regional counts.
