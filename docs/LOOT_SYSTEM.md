# Loot, extraction and filters

Use the stash's Loot filters button to cycle profiles, create a custom profile
or edit the current one. Changes save per character. Start with Show all,
Hide common, Rare and above or Caster. Twelve profiles fit per character.
Conditions combine with AND. Select a minimum rarity and level, category,
base ID, classification, open socket and an affix at or above a particular
tier. T4 by itself allows unrolled items. Select highlight mode for gold
matches, or hide nonmatches. Optional sounds play when a matching item is
placed. The pack's ground threshold is an additional run filter. Hold Alt
to reveal and pick up hidden items. Hiding leaves the drop in the world.

Normal rank and difficulty tables still roll equipment and currencies.
When a table permits all equipment, one third of elite and guardian rolls
target the regional focus. The Crypt favors accessories, Woods offhands
and Depths weapons. The remaining rolls keep the shared pool. Standalone
unbound loot retains accessory and weapon defaults. Hunts guarantee a
focused ruler equipment roll. Depths elites and rulers add two iron to
successful iron drops.

## Dungeon crafting orbs

Each kill rolls separately for one orb. Common enemies and runners have a
0.5% chance, elites 10%, and guardians 50%. This roll leaves equipment,
tomes, gold and iron unchanged.

| Orb | Share of orb drops | Crafting use |
| --- | ---: | --- |
| Scrying | 40% | Reroll a value within its tier |
| Flux | 25% | Replace all affixes at once |
| Severance | 18% | Remove one random affix |
| Growth | 12% | Fill an open affix slot |
| Alteration | 5% | Replace one affix and preserve the others |

Walk near an orb to collect it. Equipment filters never hide orbs. A new
stack needs a free slot, but existing stacks can grow in a full pack.
Guardians that award prizes directly include their orbs in those prizes.
Extract or complete the dungeon to keep new finds. Death or abandonment
loses only the orbs found on that run. The results screen lists them under
Retained or Lost. See [crafting](CRAFTING.md) for how to use them.

Claim automatic arena guardian equipment at the Haven Merchant after victory. The Merchant holds unclaimed gear across saves, even with space in your inventory. Delve
prizes, room drops and optional event rewards land on the ground and
must be picked up before leaving. Named gear can appear on eligible Uncommon or higher bases
from level 3. Rare and better drops have a 25% socket chance.

## Ownership

Begin copies permanent gear and its IDs into a disposable run. No selling,
smithing or stash deposit is available there. Death and abandonment keep
the secured item in its character’s secure slot. It stays there across runs and saves until you click it in Inventory to move it to a free bag slot. Success also commits extracted equipment and balances.
The original pack survives temporary swaps. Settlement checks the run ID
and item IDs and uses stash and pending overflow if the pack fills.

Auto-recycling is off by default. Enabling it explicitly marks fresh
extracted Common and Uncommon items outside the selected filter only if
they fit the permanent pack. No secured reward, named gear,
favorite, lock, temper, socket or enchantment is eligible. Equipping,
selling and transferring cancel eligibility. At the next smith visit,
the current filter and protections are checked again, and the queue is
consumed once. No item is salvaged in the dungeon. Manual bulk recycling
and selling skip locked and favorite gear, but can consume
high rarities on confirmation.

## Endgame sources

[Contracts](DUNGEON_MODIFIERS.md) modify the same WorldLoot and ItemGenerator rolls. Attunement can seek one existing unique, set piece, relic, curse, equipment category or item inlaid with one smithing rune. It changes a guardian roll with probability 20% plus tier percentage points. The ordinary category roll survives a miss. [Pinnacle](PINNACLE_ENCOUNTERS.md) relics can also roll on that miss. Delve and Abyssal drops stay on the ground until collected. Filters, secure slots and smith-only recycling still apply.

## Automatic pickup

Gold, iron and skill tomes default on. Gear defaults off. Select a quality floor, equipment group and radius in Auto-Loot. Hidden gear stays on the ground even during Alt reveal. In highlight mode the optional strict setting requires a match. Manually interact with remaining drops at normal range. Mixed gold and iron can be split. Gameplay → Fill empty slots works on manual and automatic pickup after a successful pack transfer. It cannot replace a worn item or bypass a full pack. Resource pickups show no text. Interface controls active effects. Settings live outside the profile.

## v0.7.2 targeting and discoveries

The shared pool includes 100 bases. Normal inscription rolls start at item level 3, with a 22% check on Uncommon and Rare and 55% on Epic and above. Only a matching root with an eligible inscription can produce one. Skill-linked inscriptions start at Rare. Variants compete through their implicit and affix rolls. The gate's attunement selector lists nonexclusive inscriptions, categories and named runes.

Attunement rolls first. An eligible pinnacle prize follows. If neither wins, a named ruler has a 25% chance to replace its equipment roll with one of its two exclusive rewards, equally weighted and at least Rare. This adds no extra drops. The [catalog](ITEM_CATALOG.md) lists the five bosses. Existing arena, ground pickup, secure storage and settlement rules still apply. Boss gear also yields its regional reagent on top of the usual rarity rewards.

Open Collections in the Haven Archive. Search names or sources, filter by category, recorded rarity and discovery status. Unseen effects stay hidden. A run item must reach permanent storage through successful settlement or protection. Haven purchases and crafts count on save. Selling, salvaging or deleting a character preserves recorded entries. Existing inventories are scanned when loading older saves. Lost historical copies cannot be inferred.

The filter classification field now includes Boss, Rune and Runeword. SkillDamage matches any individual skill suffix. Hold Tab while hovering for modifier types and roll ranges.

### Stash currency

In Haven, switch between Items and Currency at the top of the shared stash. Currency shows the shared balances on the left and the active character on the right. Select a stack on either side, enter a quantity and deposit or withdraw. The max buttons immediately transfer as much as the destination can hold. Each carried currency type uses one ordinary pack slot. Drag stacks to rearrange them. Matching pickups merge even in a full pack. Uncollected stacks remain on the ground. Deposit the entire stack to free a slot. The shared currency grid uses no equipment space. Transfers allow up to 100,000,000 units per stack. Unplaced balances from older saves or guaranteed rewards go to shared storage when possible. If that storage is capped, the balance stays on the character until space opens.

Gold, dust and all thirteen crafting materials use the same balances as the pack and Alchemist. Blacksmith recipes and tempering use the pack first and the shared stash second. Merchant purchases and Alchemist recipes still use the character pack. Existing saves default missing stash gold to zero. Transfers are unavailable during expeditions.

### Bulk actions in Haven

- On Items, Deposit All stores equipment and currency together. Withdraw All moves equipment. On Currency, both buttons move only currency stacks. Highlights do not restrict transfers. Items that do not fit stay in place.
- Stash Currency moves all eligible balances, including gold and dust. Alchemist moves crafting materials only. Excess stays at the source when a stack reaches its limit.
- Merchant Sell All requires confirmation. Blacksmith Recycle All applies immediately. Equipped, starter, locked and favorite gear is excluded. Other rare and upgraded gear is eligible.
- Only the Merchant shows claim buttons, and only while rewards are pending. Claim All fills available pack slots from pending rewards in order. Claim One takes only the next reward.
