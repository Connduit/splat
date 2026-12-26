# DarkARPG · earlier survival prototype

These notes describe the retained survival scene. On hybrid launch it with `godot-mono --path . res://Scenes/UI/Main.tscn`. F5 launches the courtyard. See the [current setup](../README.md).

A single-player, isometric dark fantasy action RPG prototype. Left-click the floor to walk to the gold marker, or hold the left mouse button to steer. Release to finish the current route. Override the route with **WASD** or the **arrow keys**. Combine adjacent directions to move diagonally. Release the keys to stop while retaining the last facing direction.

## Build and launch on Arch Linux

Use Git, the .NET 8 SDK and the Godot **4.5.1 .NET** Linux editor. VS Code OSS is optional. Verify that the editor version includes `mono` and that `dotnet --list-sdks` includes 8.x. If your executable has a different name, substitute its path for `godot-mono` below. Run from the directory containing project.godot.

```sh
godot-mono --version
dotnet --list-sdks
godot-mono --headless --editor --import
dotnet build DarkARPG.sln
godot-mono --path .
```

Alternatively open the project with `godot-mono --editor --path .` and press F5. In the prepared cloud shell, first run `source /workspace/tools/activate` to select the installed tools and bundled Godot package feed.

## Android test build

The Android preset produces a debug-signed ARM64 APK for landscape play. Godot 4.5.1 marks C# Android export experimental. Install the matching Godot .NET export templates and the .NET 9 SDK alongside .NET 8. The desktop target stays on .NET 8. Use a Java SDK, Android SDK Platform Tools and Build Tools 35.0.0. In Godot's Editor Settings under Export → Android, set the Java SDK path, Android SDK path and local debug keystore. Keep signing credentials outside Git.

With a USB debugging device connected, run these commands from the project root.

```sh
dotnet --list-sdks
dotnet build DarkARPG.csproj
godot-mono --headless --editor --import
mkdir -p build/android
DOTNET_NOLOGO=1 godot-mono --headless --export-debug Android build/android/DarkARPG.apk
adb install -r build/android/DarkARPG.apk
```

Tap the ground to walk or steer with the left stick. Hold Attack or a skill slot to repeat. The nearest unobstructed enemy is targeted automatically. Drag from a combat button to aim manually. Tap a numbered flask above the skill bar to use it. The top row opens menus and controls loot visibility. Android Back navigates like Escape. Leaving the game pauses the fight.

Use `godot-mono --path . -- --touch` to preview the layout on desktop. The touch HUD stays enabled so the player can always access the controls. To run the simulated multi-touch checks use `godot-mono --headless --fixed-fps 60 res://Tests/MenuTest.tscn -- --touch`. On a physical phone, check multi-touch, keyboard entry, resuming from background and performance during late waves.

## Crypt survival

Survive 15 waves on one life to unlock endless waves. Every enemy hunts you immediately. Clear a regular wave for a five-second break. Boss breaks wait for manual confirmation. Loot stays on the floor across waves. Visit Mara for trading and skills, Bram for forging, the chest for storage or Vey for wave options. The countdown continues while shopping or managing gear. Press **Enter** or **Num Enter** during gameplay to turn off automatic waves. If the arena is clear, the same press starts the next wave. Talk to Vey to re-enable automatic starts.

| Wave | Guardian | Dodge |
| --- | --- | --- |
| 5 | Orra the Sexton | Back away from the bell shockwave |
| 10 | Neris of the Deep | Sidestep the yellow surge |
| 15 | The Ash King | Leave the three fire circles |

Guardians give one second of warning. Pillars provide cover. Specials deal 150% melee damage before resistance and have a four-second recovery during which the boss can still attack normally.

Every fifth wave ends with a boss break. Clearing it opens bank deposits and permanently subtracts 20 percentage points from fire, cold, lightning and chaos resistance for this run. Resistances can go negative. Press **Enter** or talk to Vey when ready. After clearing wave 15 you enter **Endless**. Ask Vey to open the World Buff Portal north of Mara. Interact with the portal to buy blessings for 500 gold each. They last until death. Guardians repeat in order every five waves and enemies gain additional health and damage with every wave.

The bank holds 32 gear items, currency and gems on the current device. Unequip items or unsocket gems before depositing them. You can withdraw at any time via **Chest → View bank**. A withdrawal moves the item into the current run. Deposit it again at a later boss break to keep it. Gear rolls, identification, requirements, flask charges and gem XP are saved in `user://shared-chest.json`.

Death ends the run. **Retry** keeps your character selection and difficulty and starts a fresh build. Only bank deposits persist.

## Character stats, inventory and passive skills

Press **C** to see fire, lightning, cold and chaos resistance. Each caps at 75% and reduces matching damage before energy shield absorbs it. Armor protects against physical attacks. Regular melee hits are physical. Elite heavy strikes deal cold damage and rare heavy strikes deal chaos damage. The three guardian specials deal cold, lightning and fire respectively.

Press **C** to see attributes, combat stats and level progress. All heroes start with 80 base life, 40 base mana, 100 accuracy, 100 evasion and 20 energy shield before attributes.

| Class | STR | DEX | INT | Life | Mana | Shield |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Warrior | 15 | 5 | 5 | 87 | 42 | 20 |
| Ranger | 5 | 15 | 5 | 82 | 42 | 20 |
| Mage | 5 | 5 | 15 | 82 | 47 | 20.2 |

- Every 2 STR adds 1 life and every 5 STR adds 1% melee physical damage to Sweep, Cleave and Stab.
- Every 5 DEX adds 1% evasion rating. Every 10 DEX adds 2% attack and cast speed.
- Every 2 INT adds 1 mana and every 10 INT adds 1% maximum energy shield.

Sweep and Piercing Shot use accuracy. Arcane Bolt and active gems bypass accuracy. Normal enemy attacks can be evaded. Guardian and specialist spells require dodging or cover. Hit chance is accuracy / (accuracy + 10) and evade chance is evasion / (evasion + 1000). Fractional chances accumulate across hits. After armor, shield absorbs damage before life. Shield regenerates at 20% of maximum per second only while no enemy is pursuing or attacking you and at least two seconds have passed since you dealt or took damage.

Press **I** to equip a main hand, offhand, helmet, body armor, gloves, boots, belt, amulet, two rings and five flasks. Equip two **1H** weapons to dual wield, or pair one with a shield. Both weapons contribute their full bonuses and have independent gem links. A **2H** weapon uses both hands and doubles the base damage range. Equipping it returns displaced gear to the backpack with its gems intact. A full backpack blocks the swap if both hands hold gear. All weapon types can drop, appear in Mara’s refreshed stock or be crafted at Bram. Rings and flasks fill empty slots first. The **Swap** button switches both hands between two sets, keeping their gems socketed. Only the active set grants bonuses.

Weapons have no attribute base. Weapons and shields require 10 points at item level 1, plus one per additional required level. Any class can meet these requirements through passive points.

| Required attribute | Equipment |
| --- | --- |
| STR | Axes, maces, swords and shields |
| DEX | Bows, claws and daggers |
| INT | Wands, sceptres and staves |

Unequip dependent items before refunding the passives they require. A reserve set with unmet requirements stays stored until you meet them again.

Armor, shields and jewelry have implicit defensive bases. Plate uses STR, leather uses DEX and cloth uses INT. Each item allows three prefixes and three suffixes. Implicit modifiers are separate. Each defense point grants 1 armor on STR gear, 20 evasion on DEX gear or 5 energy shield on INT gear. Every 10 points of the matching attribute grant another defense point. Shields require STR regardless of defensive base.

The backpack holds 16 items and starts with six. Drops match monster level, calculated as wave number plus the difficulty and rank bonuses. Crafted and refreshed vendor items match your level. Red-tinted items require a higher level or more attribute points. Equipped gear frees its backpack slot. Swaps require space for all displaced items and loose gems. Removing gear without a replacement requires a free slot. Hover or focus an item to see its quality, type, requirements, sockets and rolled stats. Click an item to equip or unequip it. You can also drag identified gear onto a compatible slot, including a specific hand or ring slot. Drag worn gear back onto the backpack grid to unequip it.

### Flask belt

Press **1–5** or tap the corresponding HUD flask. Every run starts with five empty flask slots. A level-eligible flask pickup automatically identifies and fills an empty slot, even with a full backpack. Life flasks restore 35 health and Mana flasks restore 25 mana. Hybrid flasks restore 20 health and 15 mana. Each holds nine charges, spends three per use and regains one per kill while equipped. A flask spends nothing if it cannot restore anything. Find flasks as loot or craft them at the forge. Their resistance bonuses apply while equipped.

### Atlas Tree

Open **Skill Tree** (default **P**) and select **Atlas Tree**. Each of the first ten cleared waves grants one Atlas point for this run. Follow connections from the center to specialize in gold and orbs, equipment, larger packs, or experience and guardian rewards. Hover for tradeoffs. Click an allocated leaf to refund it for 1 gold.

Coin Collector gathers gold anywhere. Long Reach doubles pickup distance. True Sight identifies gear on pickup. Wellspring refills equipped flasks at wave start. Riskier choices display their costs directly on the tree. Broken Crown adds 15 percentage points to orb chance and makes monsters 15% faster. Sealed Vault adds 20 percentage points to rare chance and brings four extra reinforcements.

The tree previews the next wave. Changes also wait until the next wave when made during combat. Continuing a character preserves both the active effects and pending changes.

### Skill Tree and Class Tree

Press **P** to spend your three starting points. Each class starts at the gold marker on its own +3 attribute node. Three travel nodes separate each pair of class starts. Gain +3 to your class attribute, then +1 to all attributes, then +3 to the destination attribute. Reaching the other starting node costs four additional points. Each branch has nine nodes and two routes to its keystone. Combine keystones freely. Each benefit and drawback applies. If an older save contains nodes disconnected by a changed route, their points are refunded automatically.

Select **Class Tree** from the **Skill Tree** to see your class’s three exclusive paths. Each path splits into two branches. Choose one path. You earn a path point after clearing waves 5, 10, 15 and every fifth wave thereafter. Both branches within your chosen path are available. Refund all nodes in that path to switch. Older saves with multiple paths or excess allocations have their class paths reset for free. Each node costs one point. Click a learned leaf to refund it for one gold. **Refund All** resets both trees.

| Class | First path | Second path | Third path |
| --- | --- | --- | --- |
| Warrior | Juggernaut grants armor and life | Berserker restores life on melee hits | Warlord improves skills and boss damage |
| Ranger | Scout restores mana on evasion | Marksman improves basic attacks | Skirmisher improves skill damage and recovery |
| Mage | Arcanist grants mana and skill power | Frostbinder rewards chilling enemies | Wardsmith restores shield on kills |

Use the mouse wheel or **− / +** to zoom from 25% to 250%. Drag empty space to pan. **Overview** shows all 144 nodes. Hover or search for a distant node to preview a route and its remaining point cost. The preview avoids unallocated keystones so it never assumes a tradeoff. Click the percentage to reset the view. Press **Ctrl+F** or select the search box and type part of a passive name, effect or stat such as cast speed. **Enter** or **Next** cycles through matches, including locked nodes. Clear the field to remove highlights.

| Branch | Focus | Keystone | Tradeoff |
| --- | --- | --- | --- |
| Warrior (STR) | Damage, armor and health on kill | Bastion adds 5 armor and 10 STR | −25% movement speed |
| Mage (INT) | Mana, skill power and cooldowns | Conduit adds 40% skill power and reduces cooldowns by 20% | +5 mana per cast |
| Ranger (DEX) | Movement, basic attacks and guardian damage | Pursuit adds 60% guardian damage | −15% damage against other enemies |

The outer ring connects twelve clusters. Mage routes lead to Winter, Astral and Storm. Ranger routes lead to Hunter, Dervish and Wind. Warrior routes lead to Forge, Titan and Bulwark. Each has eight smaller passives and a central reward. Stars mark bonuses you can combine freely. Winter rewards damage against chilled targets, Storm reduces cooldowns, Hunter increases guardian damage, Wind improves movement, Forge adds armor and Bulwark adds health.

Diamonds mark keystones. The three inner keystones and six outer keystones are optional. The travel junctions provide direct routes to Bloodstone (life and sustain), Rime (chill), and Veil (resistances).

| Cluster | Keystone | Benefit | Tradeoff |
| --- | --- | --- | --- |
| Bloodstone | Red Pact | Heal 2 per basic hit | Half maximum energy shield |
| Astral | Starwell | Double maximum mana | Skills cost 25% more mana, rounded up |
| Rime | Whiteout | Basic hits chill | −20% basic attack rate |
| Dervish | Frenzy | +50% basic attack rate | −30% skill power |
| Veil | Nightfall | +30% to each resistance | Zero armor |
| Titan | Overrun | +60% damage against enemies below half health | −15% damage against other targets |

Click a learned node to refund it if every dependent node still has a path to your class marker. **Refund All** resets both trees for one gold per allocated node. Changing maximum HP or mana never refills a pool. Removing capacity caps the current value at the new maximum.

Each kill grants XP and flask charges. The gold bar below your skills tracks progress toward the next level. Each character level-up restores health and mana to full and grants one Skill Tree point. Level 2 takes 100 XP. With n levels gained, the next level costs 100 + 50n + n² XP. Excess XP carries forward until level 100. At the cap, socketed gems still earn XP and enemies still drop loot. Gear level requirements cap at 100. Armor reduces physical hits to a minimum of one damage. Move speed changes how fast you travel. Attack speed and cast speed shorten the cooldowns of physical attacks and spells respectively. Combat continues in all three panels. Esc closes them. Gear and gems stay with you across waves. Store valuables in the bank before ending the run. C, I and P are reserved for these panels.

## Difficulty and loot

Click Difficulty during character creation to cycle Normal, Hard and Nightmare. Ordinary common Hollows have no label. Specialists carry a name and a colored crest. Elite and Rare Hollows have blue and gold labels. Each step in difficulty or rank adds one tier. Each tier adds 12 health, 4 attack damage and 10 XP to the base 30 XP.

| Tier | Gold chance | Gold per drop | Gear chance | Magic or better given gear | Rare given gear |
| --- | --- | --- | --- | --- | --- |
| 0 | 60% | 4–9 | 35% | 30% | 5% |
| 1 | 69% | 8–18 | 48% | 45% | 13% |
| 2 | 78% | 12–27 | 61% | 60% | 21% |
| 3 | 87% | 16–36 | 74% | 75% | 29% |
| 4 | 96% | 20–45 | 87% | 90% | 37% |

Press **Z** to hide or restore ground loot without changing pickup rules. Press **L** or open **Esc → Settings → Loot Filter** to customize drops for this session. Toggle each rarity and gear slot combination (+ shown, − hidden). Gold labels have their own toggle.

**Pick up all gear** is the default. Switch to **Pick up matching gear** to leave excluded items on the floor. Change the filter or use **Reset Filter** to recover them. Gold always collects, even when it drops with excluded gear.

Walk within 54 pixels to pick up drops automatically. Gold rolls independently of gear and uses no backpack space. White, blue and gold gear names indicate Common, Magic and Rare quality. Higher quality grants larger bonuses. XP, gold and equipment last for the current run.

## Crypt residents

Click a resident or their nameplate, or press **Space** within 82 pixels. Only one nameplate is highlighted. Space selects the nearest resident or chest unless you point at another within reach. Close the current interaction before opening another. Conversations stop your movement. Enemies keep attacking. Press **Esc** or Leave to return.

| Resident | Service |
| --- | --- |
| Vey, far west corner | Toggle Auto waves or start the next wave manually after a clear. Opening groups grow from 3 to 25. Two packs arrive at 3.5 and 7 seconds of combat regardless of kills or survivors, even with Auto waves off. Clear all groups to earn the break. Each cleared wave adds 3 health to future Hollows and every two add 1 damage. Character progress and uncollected loot carry over. |
| Mara, west corner (upper) | Refill all equipped flasks for 3 gold or buy gear for 10–25. Choose a base at your current level. Purchase reveals rarity (80% Magic, 20% Rare) and all modifiers. Each base sells once until you level up or restock for 5 gold. Select Sell, choose spare gear, then confirm. Common, Magic and Rare gear sell for 2, 5 and 8 gold. Equipped items are protected. |
| Bram, west corner (lower) | In **Orbs**, click backpack gear to equip it or worn gear to unequip it. Select gear on the left to apply an existing orb. Bram also crafts, identifies, buys and recycles gear. |

Open the **Chest** between Mara and Bram. The 32-slot chest opens on the left and your inventory opens on the right. Click backpack items to deposit them or stored items to withdraw them. The supply buttons move iron, dust, scrolls and orbs together. Currency stacks sit below stored gear. Choose one unit or the full stack, then click a stack on either side. Gold, iron and dust deposit buttons appear below your backpack. Click loose gems to deposit them and open **Gems** to withdraw them. Stored items are safe from bulk sales and recycling. Purchases and crafting spend carried resources first, then chest resources. Enable **Use bank** at Mara or Bram to cover any remaining cost from the bank. The option starts off on each load and also applies to passive refunds. After clearing a boss wave, click **Chest → Bank** in either view to send all stored gold, materials, orbs, scrolls, gems and as much gear as fits directly to the bank. Excess gear stays in the chest. Only the chest resets. Switch to the bank to access deposits from prior runs.

### Active skills

Every class starts with four empty slots and its basic right-click attack. Visit **Mara → Gems** to buy skills, auras and supports. Search supports by name in the shop or the Gems panel. Hover a square icon for price, effect and compatible skills. Click to buy at Mara or select a stored copy in Gems. Each loose gem occupies a backpack slot. When loading older saves, excess loose gems and gems displaced by the smaller shield layout go to the chest if the backpack is full. Drag a loose gem onto equipped or backpack gear to fill its first empty socket, or aim at a specific empty socket. Gems become active when you equip the item. Active skills fill free hotbar slots. Use **K** to manage linked gems on equipped gear. Click a HUD slot (including an empty **+**) or use the key buttons in the shop to move or swap skills, or replace one when all four slots are filled. A replaced skill stays learned for this run. Reassignment keeps cooldowns intact.

Base attack and cast rates start at 80% before Dexterity, gear and passive bonuses. Tap or hold **Q, E, R, F** to cast. Aim with the mouse. The HUD shows cooldowns and insufficient mana. Mana regenerates at 5 per second during play. Physical damage scales Sweep, Piercing Shot, Storm Lance, Rain of Arrows, Cleave and Stab. Spell damage scales Arcane Bolt, Frost Nova, Frostbolt and Inferno. Wands, sceptres and staves roll spell damage and can roll cast speed. Other weapons roll physical damage and can roll attack speed. Existing move speed rolls keep their effect.

| Skill | Gold | Mana | Cooldown | Effect |
| --- | ---: | ---: | ---: | --- |
| Frost Nova | 5 | 12 | 2s | 150% damage around you and half movement speed for 2 seconds |
| Storm Lance | 6 | 9 | 0.8s | 200% damage in a piercing line |
| Frostbolt | 8 | 8 | 0.7s | 160% damage in a piercing line, chills for 2 seconds |
| Rain of Arrows | 10 | 15 | 1.6s | 240% damage once per enemy within 120 pixels of the target |
| Cleave | 5 | 7 | 0.65s | 220% damage in a 120° forward arc |
| Stab | 5 | 3 | 0.3s | 140% damage to the nearest enemy in a narrow thrust |
| Inferno | 12 | 20 | 2.5s | 300% damage around the cursor within 420 pixels |

The table shows base effects. Each point of the associated attribute adds 2% to the effect, rounded down after all modifiers. Intelligence boosts Frost Nova, Frostbolt and Inferno. Dexterity boosts Storm Lance, Rain of Arrows and Stab. Strength boosts Cleave. Cleave and Stab also receive the melee physical bonus.

### Linked sockets

Equip items with **I** and press **K** to manage gems. Body armor and two-handed weapons have 6 linked sockets. Each one-handed weapon has 3, including an offhand weapon. Shields have 3. Helmets, gloves and boots have 4 each. Rings, amulets, belts and flasks have no sockets or links. Rarity does not affect socket count. Use the Gear button to cycle through equipped items. All sockets on a single item form one group and accept any gem. Select a stored active or support gem and click an empty socket. Right-click a filled socket here or the colored gem on equipped or backpack gear in **I** to return it to a free backpack slot with its progress intact. Bind socketed abilities with the Q, E, R and F buttons.

Active and support gems are grouped by red (STR), green (DEX), then blue (INT). Any class can mix all three colors.

Every compatible active in a row benefits from all its supports. Each support can appear once per item. Each socket keeps its gem color. Hover a support to check compatibility. For example, Storm Lance and Inferno can share Rime and Drain on one two-handed weapon. Hover the hotbar to see the resulting links. Forging preserves gems. Unequipping keeps gems in their sockets and removes their abilities from the bar. They take no extra backpack slots. Re-equipping activates the links and fills open hotbar slots. Socketed gear keeps its gems in the chest and bank. Cooldowns keep running during gameplay.

Each equipped gem earns the full XP from each kill even if you never cast it. Stored gems earn none. Gems start at level 1 and need 100 × current level XP to advance, carrying excess XP up to level 20. **K** shows individual levels and progress. Each active level adds 8% of base power to damage. Each support copy levels independently. When more than one copy is stored, socketing selects the most experienced one first.

Thrift and Haste cost 4 and 6 gold respectively and improve by one percentage point per level. Empower and Focus cost 8 gold each and gain two percentage points per level. Rime costs 4 gold and adds 0.1 seconds per level. Drain and Cull cost 6 gold each. Drain gains one HP every three levels, while Cull gains three percentage points per level.

| Support | Level 1 effect |
| --- | --- |
| Melee Physical Damage (STR) | 25% more melee physical damage for 1 extra mana |
| Iron Grip (STR) | Add 30% of STR to attack damage before scaling for 2 extra mana |
| Faster Attacks (DEX) | Attack 20% more often for 1 extra mana |
| Vicious Projectiles (DEX) | Storm Lance and Rain of Arrows deal 35% more damage with 10% longer cooldowns for 2 extra mana |
| Faster Casting (INT) | Cast spells 20% more often for 1 extra mana |
| Spell Power (INT) | 25% more spell damage for 2 extra mana |
| Thrift | Halve base mana cost before other modifiers, rounded up |
| Haste | Reduce cooldown by 25% for 2 extra mana |
| Empower | Increase damage by 30% for 4 extra mana |
| Rime | Skills without built-in chill now chill for 2 seconds, +2 mana |
| Drain | Damaging skills heal 2 HP per enemy hit, +3 mana |
| Cull | Damaging skills deal 50% more damage to enemies below half health, +2 mana |
| Ambush | Deal 50% more damage to full-health enemies, +2 mana |
| Shatter | Deal 35% more damage to already chilled enemies, +2 mana |
| Slayer | Deal 25% more damage to guardians, +2 mana |
| Fork (8 gold) | Split at the first hit into two shots at ±30°, 20% less damage, +2 mana |
| Chain (10 gold) | Jump twice to the nearest visible unhit enemy within 200 pixels, 30% less damage, +3 mana |
| Greater Multiple Projectiles (12 gold) | Fire five shots in a fan, 35% less damage, +4 mana |
| Siphon | Restore 1 mana per enemy hit |
| Focus | Increase power by 40% and cooldown by 35% |

These three projectile supports work with **Frostbolt** and **Storm Lance**. Each gem level reduces its damage penalty by one percentage point. With all three linked, each shot forks on impact and each branch can chain twice. Pillars block every segment. Each enemy can be hit once per cast.

### Applying orbs

Kills award a random orb with a chance of 15% plus 7 percentage points per loot tier. Hover over a backpack orb to see its effect. Right-click the orb and left-click compatible, identified gear in the backpack. Equipped gear cannot be targeted this way. Esc or another right-click on the same stack cancels. At **Bram → Orbs**, select an orb, choose carried or equipped gear in the left panel and press **Apply** to spend one. Level requirements, the base item and existing gem links survive reforging.

| Orb | Target and effect |
| --- | --- |
| Transmutation | Common to Magic |
| Alteration | Reroll Magic properties |
| Alchemy | Common to Rare |
| Regal | Keep Magic properties and add a random resistance (15–21% at T4 up to 18–24% at T1), becoming Rare |
| Chaos | Reroll Rare properties |

### Identification and roll ranges

Unidentified Magic and Rare items show their base icon with a red **?** badge in the upper-right corner. Identification reveals their properties and removes the badge. Purchased and crafted gear is already identified. Choose **Identify All** at Bram to reveal every unidentified backpack item for free. To identify individual items away from the forge, buy identification scrolls from **Mara → Buy** for 2 gold each, or spend 2 iron per scroll at **Bram → Craft** or **Inventory → Make scroll**. Recycling two Common items supplies 2 iron. Identification scrolls and each type of orb occupy one backpack slot per stack. Gold, iron and dust use separate counters. Full bags accept additions to existing stacks. New orb types stay on the ground until a slot opens. Tap a marked item to reveal its stats. Each inventory identification consumes one scroll. Equip it with another tap once you meet the level requirement. Unidentified gear can be sold, stored or recycled, but cannot be equipped, upgraded or modified with orbs.

Hold **Shift** over gear to see the actual rolls, inclusive ranges and stat changes compared with equipped gear. On a touchscreen, enable **Ranges** in the bag and tap gear to inspect without changing equipment. Switch it off to resume normal actions. Each modifier rolls independently from the tiers unlocked by the item level. T4 is the weakest tier and starts at item level 1. T3 unlocks at 5, T2 at 9 and T1 (strongest) at 13. Higher levels can still roll weaker tiers. Repeated rolls of one resistance appear separately. Every numeric implicit and explicit modifier has a tier and a roll range, including starter gear. Older saves retain their original values.

### Selling and crafting

At Mara, open **Sell** and enable **Quick Sell** to immediately sell each clicked item for the displayed price. Switching tabs or leaving resets the toggle. **Sell All** always requires confirmation. Review the count and gold total, then confirm to sell every unequipped item, including rares. Equipped items and gear containing gems cannot be sold or recycled.

At **Bram → Craft**, refine 2 iron into 1 dust. Every 20 matching shards in your backpack automatically form an Alteration or Chaos orb. Each shard type takes one backpack slot and can be stored in the chest or bank.

At Bram, choose **Sell** or **Recycle**. Click or drag backpack gear into the offer, click offered items to remove them and confirm the displayed total. Leaving cancels the offer. Toggle **Quick Recycle** in that tab to dismantle each clicked item immediately. Either mode offers **Recycle All** with a material preview and confirmation. This includes rare backpack items and excludes equipped gear. **Craft** lets you choose a quality and click a recipe to spend materials immediately. Iron and dust stack outside the backpack and last for the run.

| Quality | Recycle yield | Craft cost | Random properties |
| --- | --- | --- | --- |
| Common | 1 iron | 2 iron | Base stat |
| Magic | 2 Alteration shards | 3 iron, 1 dust | Base plus one secondary stat |
| Rare | 1 Chaos shard | 5 iron, 3 dust | Base plus two bonus rolls |

Choose a weapon type at Bram before crafting. Claws, daggers, sceptres and wands are one-handed. Bows and staves are two-handed. Axes, maces and swords come in both sizes. Weapon type sets the requirement. Bram’s attribute buttons select defensive bases only. Your class still determines your basic attack.

Ember weapons favor damage, vault plates favor armor and dawn seals favor movement speed. Higher quality raises the base roll. Crafted items can be equipped, sold, recycled or upgraded using orbs.

When your backpack fills up, gear stays on the ground marked **Backpack full**. Gold still collects once. Sell or recycle gear and walk back to collect the item before the run ends.

## Crypt encounters

Specialists join the opening group and timed reinforcements. They take about one in four spawn slots from wave 2 and one in three from wave 7. A colored shape marks the attack area while a bar below the enemy health bar fills. Pillars block spell hits. Ranged attackers hold position when they have a clear shot and pursue around cover.

| First wave | Specialist | Counterplay |
| --- | --- | --- |
| 2 | Cinder lobber · fire | Leave the orange impact circle within one second. |
| 3 | Storm shot · lightning | Sidestep the yellow line within 0.8 seconds. |
| 4 | Frostbinder · cold | Move inside the hollow center of the blue ring or retreat beyond its edge. Watch for melee strikes up close. |
| 5 | Blightcaller · chaos | Leave the purple pool. After impact it pulses three more times, 0.6 seconds apart. Killing the caster ends the pool. |
| 6 | Boneweaver · healing | Hit the caster during its 1.4-second green channel to interrupt it. Otherwise up to three nearby injured allies recover 20% of maximum health. Guardians cannot receive this heal. |

Rare non-guardians enrage at half health. They gain 30% movement speed and strike every 0.85 seconds until healed above half. Heavy attack warnings use red for physical, blue for cold and purple for chaos.

The first wave opens with three skeletal Hollows. Within 36 pixels, enemies immediately strike for half their damage before armor, once per 1.25 seconds. A short gold slash marks the hit. A colored circle warns of a separate heavy strike. Leave the circle within 0.45 seconds to avoid taking 10 base damage. Common Hollows on Normal have 30 health. Tap or hold right-click to use your class attack. Each deals 10 base damage, costs no mana and respects pillar cover. Aim at enemies' feet for ranged attacks.

| Class | Default attack | Targeting | Cooldown |
| --- | --- | --- | --- |
| Warrior | Sweep (melee physical) | All enemies within 78 pixels | 0.4 s |
| Ranger | Piercing Shot (physical bow) | A line toward the cursor, up to 560 pixels | 0.45 s |
| Mage | Arcane Bolt (wand spell) | First enemy along the aim line, up to 420 pixels away | 0.65 s |

At zero health the run ends. Use your Life or Hybrid flask before health reaches zero.

## Design and status

The main scene is Scenes/UI/Main.tscn. Choose **New Character**, enter a name (1–18 characters), select Warrior, Ranger or Mage, and choose a difficulty. The preview and player share the Adventurer renderer. All classes share the same equipment options and Skill Tree.

**Enter Crypt** starts at the spawn point. The bottom HUD shows life and mana. The icy crescent over the right side of the mana orb shows energy shield (ES). Its fill and numbers update independently of mana. Hover over the four ability slots (Q, E, R, F) to check their assignment. Clicking a slot does not move your character.

**Esc** opens the game menu. Combat and timers continue until you select **Settings**. Returning to the game menu resumes combat. Press Esc again or choose Resume to close the menu. In submenus, Esc goes back.

- Open **Settings → Keybinds** or **Controls**. Cycle through the five groups with the arrows, click an action, then press a keyboard key or a mouse button (left, right, middle or either side button). Assigning an occupied input swaps the two bindings. Esc cancels capture and always works as a menu fallback. Menu clicks still use the left button.
- Bindings save to `user://keybinds.cfg` and carry across launches. **Reset bindings** restores all defaults. The shortcuts in this guide are the defaults.
- Settings toggles the HUD and cycles camera zoom through 100%, 125% and 150%. HUD and zoom settings last for the session.
- Exit to Main Menu and Quit Game both ask for confirmation before saving your living character.

Choose **Continue** on the title screen to resume a living character. Use the arrows to choose among multiple saved characters. Each save in `user://runs` keeps the current wave, living enemies, loot, gear, run chest, linked gems and passive choices. The bank stays separate.

Returning to the title, quitting through the menu or closing the window saves the run. Continuing consumes that save. Leave normally to save again. Death ends the run permanently. There is no crash recovery.

Scenes/Environment/Crypt.tscn remains playable on its own. Crypt projects grid coordinates onto 128 × 64 diamonds. Masonry creates static collision polygons matching each block's footprint. The scene sorts by foot position for depth. All graphics are drawn locally with Godot primitives.

MovementInput reads the Input Map and routes clicks through a navigation mesh baked from masonry footprints. Player drives a floating CharacterBody2D and exposes Speed in the inspector (240 pixels per second before build bonuses). Motion follows screen directions at constant speed, including diagonals. Adventurer draws the hooded placeholder from facing state. The child Camera2D follows the player. The Compatibility renderer scales a 1280 × 720 canvas to a 1600 × 900 initial window.

## Validation

After building, run the main scene briefly and exercise the real player and level at 60 physics ticks per second.

```sh
godot-mono --headless --quit-after 10
godot-mono --headless res://Tests/MenuTest.tscn
godot-mono --headless --fixed-fps 60 res://Tests/MovementTest.tscn
godot-mono --headless --fixed-fps 60 res://Tests/HollowTest.tscn
godot-mono --headless --fixed-fps 60 res://Tests/AttackTest.tscn
godot-mono --headless --fixed-fps 60 res://Tests/SkillTest.tscn
```

Expect a PASS line and exit code zero from each test. Manually check key responsiveness, camera tracking, visibility behind pillars and sliding along the perimeter. Check the warning circle and attack timing in a live encounter. Next, add directional idle and walk animations and tune movement through playtesting.
