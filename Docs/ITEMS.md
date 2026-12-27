# Item catalog

This catalog covers the hybrid expedition game. It lists base names once, since level, rarity and rolled modifiers can vary between copies. Press **I** for inventory and **K** for linked gems using the default controls.

## Starting inventory

Each character starts with two class weapons, two body armors (Ring mail and Scout cloak) and two amulets (Wolf tooth and Bone ward).

| Class | First weapon | Second weapon |
| --- | --- | --- |
| Warrior | Iron cleaver (axe) | Duelist blade (sword) |
| Ranger | Hunting dagger | Swift claw |
| Mage | Ash wand | Dawn sceptre |

## Equipment

Walk near monster drops to collect them and extract to keep them. In the Refuge, Mara sells gear at your level. Her previews hide the modifiers and rarity. Purchases roll 80% Magic and 20% Rare. Bram crafts equipment and recycles unwanted gear.

Mara and Bram unlock bases per character. A common drop unlocks its base when it appears. Extract unidentified drops and use a scroll or Bram’s **Identify All**. A base stays unlocked after selling or recycling the item. Weapon handedness, gear attribute, flask type and active trinkets have separate unlocks. Rarity and level do not affect discovery. Starter items do not count.

### Weapons and shields

One-handed weapons have **3 sockets** each and can be dual wielded. Two-handed weapons have **6 sockets** and occupy both hands. Weapons and shields require the listed attribute at item level plus 9 points.

| Requirement | One-handed | Two-handed |
| --- | --- | --- |
| Strength | Ember blade, Ember axe, Ember mace | Ember greatsword, Ember greataxe, Ember maul |
| Dexterity | Ember claw, Ember dagger | Ember bow |
| Intelligence | Ember sceptre, Ember wand | Ember staff |

The **Iron shield** requires Strength, occupies the offhand and has 3 sockets.

### Armor and accessories

Strength bases grant armor, Dexterity bases grant evasion and Intelligence bases grant energy shield. Several bases share a name across attributes. Check the item's type label.

| Slot | Base names | Sockets per item |
| --- | --- | --- |
| Body | Vault plate (STR), Vault leather (DEX), Vault cloth (INT) | 6 |
| Helmet | Ash helm | 4 |
| Gloves | Wolf grips | 4 |
| Boots | Wind boots | 4 |
| Amulet | Dawn seal | 0 |
| Belt | Hide belt | 0 |
| Ring (two slots) | Rune ring | 0 |

**Dawnforged set.** A successful extraction with bag space awards a rare set piece. The set uses the helmet, body and boots bases above with the Dawnforged prefix. Each discovered slot and attribute combination can be crafted at Bram for 20 iron and 10 dust. Two pieces grant +5 armor. Three also grant +10 physical and spell damage.

### Trinkets and flasks

Two trinket slots use **6** and **7**. Active effects last 6 seconds with a 30-second cooldown. Trinkets and flasks have no sockets.

| Base | Passive trinket | Active trinket | On use |
| --- | --- | --- | --- |
| STR | Bloodstone Idol | Granite Heart | 40% less damage taken |
| DEX | Falcon Feather | Hawkeye Fang | +18 physical damage |
| INT | Star Prism | Astral Lens | +18 spell damage |

Five flask slots use **1–5**. Life flask restores 35 life, Mana flask restores 25 mana and Hybrid flask restores 20 life and 15 mana.

## Gems

Buy gems at **Mara → Gems**. Socket them in equipped gear. Click a HUD slot to assign an active skill. Hold **Ctrl** for four more slots. Linked supports modify compatible skills in the same item. Auras start off. Open **K** and choose **Turn on**, or assign an aura to a HUD slot and press its key to toggle. Each enabled aura reserves 25% of maximum mana. Removing the gem or unequipping its item switches it off. Gems can reach level 20.

| Color | Active skills | Aura | Support gems |
| --- | --- | --- | --- |
| Red (STR) | Cleave | Iron Ward | Empower, Drain, Slayer, Melee Physical Damage, Iron Grip |
| Green (DEX) | Storm Lance, Rain of Arrows, Stab | Windstep | Haste, Cull, Ambush, Fork, Chain, Greater Multiple Projectiles, Faster Attacks, Vicious Projectiles |
| Blue (INT) | Frost Nova, Frostbolt, Inferno | Mindfire | Thrift, Rime, Focus, Shatter, Siphon, Faster Casting, Spell Power, Auto Cast |

**Auto Cast** costs 10 gold. Link it to an active skill assigned to either HUD bar. During expeditions it targets the nearest visible enemy in skill range, spending mana and respecting the shared cooldown. It increases cooldown by 20% at gem level 1, falling to 1% at level 20. Auras cannot trigger it.

## Currency and crafting

Gold pays for purchases and services. Bram uses iron and dust for crafting. An identification scroll costs 2 gold to buy or 2 iron to craft. Bram can also identify all backpack gear.

| Rarity | Crafting cost | Recycling yield |
| --- | --- | --- |
| Common | 2 iron | 1 iron |
| Magic | 3 iron, 1 dust | 2 Alteration shards |
| Rare | 5 iron, 3 dust | 1 Chaos shard |

At **Bram → Craft**, refine 2 iron into 1 dust. Every 20 matching shards in your backpack automatically form an Alteration or Chaos orb. Each shard type takes one backpack slot and can be stored in the chest or bank.

Portal currency is secured on extraction. Excess stacks go to your chest. The following are original tuning values for Normal difficulty.

| Enemy | Shard stack | Whole orb |
| --- | --- | --- |
| Shade | 8% (1–3) | 1% |
| Hexer | 16% (1–3) | 3% |
| Warden | 75% (4–8) | 25% |

Shard stacks are 90% Alteration and 10% Chaos. Whole orbs are 50% Transmutation, 30% Alteration, 12% Alchemy, 6% Chaos and 2% Regal. Each difficulty step and Eclipse add one percentage point to orb chance and two to non-boss shard chance. Wardens always drop currency. Regicide guarantees a whole orb from the Warden.

Right-click an orb in inventory, then left-click eligible unequipped gear.

| Orb | Effect |
| --- | --- |
| Transmutation | Common → Magic |
| Alteration | Reroll Magic modifiers |
| Alchemy | Common → Rare |
| Regal | Magic → Rare, adding resistance |
| Chaos | Reroll Rare modifiers |

## Source references

- [Starting gear, sockets and sets](../Scripts/Player/CharacterBuild.cs)
- [Base names, recipes and orbs](../Scripts/Player/Crafting.cs)
- [Mara's stock](../Scripts/Player/Trade.cs)
- [Skills, auras and supports](../Scripts/Combat/SkillBook.cs)
- [Monster drops](../Scripts/Expedition/Battle.cs) and [extraction](../Scripts/Expedition/Refuge.cs)
- [Portal currency and progression](../Scripts/Expedition/Progress.cs)

## Expedition upgrades from Vey

Characters start with 24 backpack slots. Two permanent expansions add six slots each for 100 and 350 gold respectively.

The **Field kit** costs 1,500 gold, 50 iron, 25 dust and 3 Chaos orbs. Reach level 20 and extract from The Vigil to buy it. It stays with the character through death and takes no backpack space.

Open inventory during The Vigil, Ash Vault or Eclipse to trade with Mara or withdraw from the bank. Click a gear icon under Portal loot to sell it immediately. The proceeds remain at risk until extraction. Pending gear reserves backpack space, including while buying or withdrawing items. The kit is disabled in the Gauntlet. Bank deposits still require a successful Gauntlet exit.
