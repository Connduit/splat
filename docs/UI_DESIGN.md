# Splat interface guide

## Audit and direction

The earlier HUD mixed diagnostics with combat decisions. Inventory and character details competed for space, upgrade text buried synergy requirements, and hub services used different layouts for the same items. Preserve the existing profile, ownership, skill, settlement and room models. Give each screen one immediate decision.

Use the stone arch, circular wards and warm metalwork of Haven as the visual reference. Reserve the centre of the arena for the player and enemy tells. Keep permanent progress in Haven and identify temporary choices by run level.

## Shared controls

- Scripts/Art/Ui.cs owns theme defaults, surfaces, slots and short reveals. Art.Frame and Art.Dress supply borders and interactive states. Use ink #0d121b behind text, slate #18212c on panels, brass #e7c181 for headings and selection, paper #ede5d5 for text and jade #88dac2 for positive changes. Pair rarity colours with names. Pair negative changes with signs or warnings.
- Use a 1280 × 720 canvas with aspect preserved. Start with 12 px gaps and 24/17/15 px heading, body and secondary type. Keep content inside the canvas. Check at 960 × 540 before adding lines. Reduced motion skips the 110 ms reveal.
- Keep objectives and time at the top, health in the left orb and the class resource in the right orb, manual actions beside the weapon, automatic actions to the right and run XP along the bottom. Keep diagnostics opt-in. Tab explains synergy requirements. Cards preview progress before selection and the HUD announces newly completed combinations.
- ItemSlot and InventoryView.Describe share item information across equipment and services. Use icon slots for worn gear, hover for comparison and selection to highlight valid destinations. Use hover tooltips for item details and C for character statistics. Show prices and consequences before a transaction.
- GameShell owns profile and service navigation. K edits skills in Haven and inspects them on expedition. N opens the Talent Atlas. Esc backs out or pauses. L opens the discovered Vault map. Settings groups window shortcuts under Controls. Use the configured action name in new prompts.
- Prefer the existing atlas and a text label to an ambiguous new symbol. Classes use distinct portraits. The paper doll shows slot contents, without individual wearable sprite layers.

## Follow-up

Test long names, full packs, many simultaneous upgrades and comparison tooltips near screen edges. Check keyboard focus, rebinding and reduced motion across every modal. Sample natural time between upgrades in both modes before changing the curve again.

Haven resolves Space to the nearest station within 90 pixels. Service identifiers are independent of keys. Only the gate, Talent Atlas and skills have direct service shortcuts. The merchant and blacksmith reuse tinted actor sprites with coin and anvil symbols. The stash uses the chest glyph.

BattleHud draws brass rings around two globes and crops a cached liquid texture per resource color. Numeric labels remain visible at low levels. The resource globe shows Energy Shield in an ice-blue crescent on the right and temporary barriers in a gold crescent on the left. Each drains independently of the resource fill. The central deck shows permanent level and XP in Haven and run XP in dungeons. A compact strip keeps health, resources, weapon, skills and XP visible when menus pause the game.

## Haven training

Press N for the Talent Atlas. Shared talents earn one point per level after level 1. Class talents earn one point every three levels and one for each distinct guardian first defeated by that character in an unassisted run. Guardian credit starts with save version 20 because earlier kill records were account-wide. Skill mastery points come from each gem’s monster XP. Reset Tree refunds only the displayed tree.

Existing characters recover their previous class spending as shared points. If class spending already exceeds the level allowance, the character keeps that higher allowance until the level progression catches up. Guardian bonuses stack with either allowance.

Training is the attribute tab alongside Shared, class, Specializations and Skill mastery. Esc returns from a path preview to the cards. From the cards, Esc closes the atlas and resumes play. Preview paths from the selection cards before choosing.
The top label describes the tree or innate. The side panel keeps the budget,
selected rank, effect, requirements and available transactions together.
Click a node to inspect it. Allocation is a separate action. Hover for quick
details. Lines indicate possible routes and the bright ring marks selection.
Drag empty graph space to pan, use the wheel to zoom and Reset view to recenter.
Branch and tree resets operate on the selected scope. Check the gold quote
before confirming. K still opens skill assignment.

## Combat resource visibility

Mana uses blue, Rage red-orange and Energy gold. Only the native pool occupies
the right orb. Additional pools appear as small bars above the deck. Only Rogues, primary Archmages and Paladins with Prayer see diamonds. Gold marks the spending threshold. Barriers have
a separate value. Resource changes and casts request redraw alongside the timed
cooldown refresh. C explains generation and capacity. K shows native costs,
conversion, final amounts and automatic reserves. Missing access leaves the
skill selectable so the player can plan the build.

## In-game windows

Equipment and pack, NPC services, stash and skills use paired
edge panels with an open view of the world between them. The gate opens
on the left. The talent graph, character sheet and map use wider framed
windows. The game pauses while these menus are open. Esc returns through
the current view. K and N work anywhere in Haven and open inspection views
during runs. Permanent purchases and allocation stay in Haven.

Haven has four stations. Stash and NPC nameplates show the name alone.
The Haven header shows the hero, level and currencies. Optional hints add the nearby station name without keybinds. The gate keeps its G shortcut.

## Dragging and bulk actions

Drag a pack item to another cell or a compatible equipment slot. Drag worn
gear to an empty pack cell to unequip, or onto a compatible item to swap.
Drag between the two stash grids in either direction. A rejected or cancelled
drop leaves both items in place. The existing click controls still work.

Double-click pack items to equip them. Double-click in either stash grid to
transfer to the first open cell on the opposite side. At the merchant, double-click
stock to buy or a pack item to sell. Buy back individual sales in reverse order
at the sale price during that visit. Double-clicking eligible gear at the forge recycles it immediately.

The merchant offers Sell all, the forge offers Recycle all and the stash offers
Stash all. These actions cover the whole pack, excluding worn equipment. Highlight settings do not filter transfers. Unstash all draws from all pages and stops when the pack fills. A partial stash
transfer fills empty cells in order. Bulk sales and recycling preview the total
payout. Only bulk sales require confirmation. Recycling includes eligible rare and upgraded items.

## Hover information

Leave ordinary navigation buttons and unoccupied slots silent. Supply text
only for useful details. Use a larger brass heading, light description, jade
stats and muted tags. Keep costs and readiness explicit on the HUD. Pair coral
warnings with the actual reason. Equipment comparisons preserve rarity borders,
protected status, signed changes and requirements. Wrap long library lines.
Interface scale applies to the battle HUD and framed gameplay panels.

## v0.4 equipment and supports

Search in Haven's pack dims nonmatches. Select a pack item to lock or
favorite it. Both protect from selling and recycling. Lock also excludes
crafting. Hold Tab while hovering for tier ranges. The forge cycles
recipes and shows target, cost and restrictions before confirmation.
The stash opens a separate filter editor. Skills keeps compatible supports
in its right-hand panel. The active support and current candidate are
separate. The stats panel has scrollable breakdowns for large loadouts.

## World gate and run HUD

Select a province across the top of the left-side gate panel. The activity list stays visible alongside the selected objective, exit rule, boss, risk, loot and records. Locked regions explain alternative unlocks. The lore pager appears after recovering a side inscription. Seeds are automatic and visible in inspection and results.

The combat HUD retains its normal resource and skill row. The upper readout switches between wave, bell health, depth and banking, room pressure, target or caches. A question mark on a visited branch signals a remaining discovery. The expanded map uses the same fog and markers as the small map. Interact at room centers and the blue descent or gold banking portal. Exits require confirmation in profile play.

## Contract and atlas screens

The gate's Endgame page pairs a selectable modifier list with the gold and iron costs of editing one entry. Its tier selector never exceeds the format unlock. The HUD shows a compact modifier summary only on contract routes. N opens the atlas with Mastery and Builds tabs. Builds is Haven-only. The build name field takes keyboard priority while focused. Endgame results reuse the three inventory outcome columns.

The equipment summary shares live combat values with the detailed sheet. Tab groups card stacks, dungeon restrictions and synergies. Hover active icons above the action row for details. Totals live in inventory. The paused results panel leaves the world visible and separates retained, protected and lost finds.

The HUD slot popup is live in Haven and during combat. Level-up and result panels automatically dismiss it. Merchant stock costs 15 gold to refresh from Buy. The selected offer clears, while buyback remains available during the same visit.

## Equipment and Haven trade windows

Merchant, Blacksmith and Stash place the service on the left and the character pack on the right. The character pack, shared stash and inventory share a compact ten-column grid. Each page holds two rows of ten square slots. The currency vault uses three rows of five with transfer controls alongside. Large stack counts use abbreviated labels with exact totals in tooltips. Each cell keeps its original bag index for clicks and dragging. Item level sits at the upper left, status at the upper right, sockets along the right edge and rarity along the bottom. The inspection line restores the selected item after hover. Full comparison cards still use ItemSlot and InventoryView.Describe.

The merchant separates name, category and price. The blacksmith lists all recipes in one selector, previews the relevant sockets or affix and keeps tempering and salvage below the craft review. The equipment panel keeps the paper doll and pairs defensive and offensive values in aligned columns. Search persists through item actions until inventory closes.

## v0.8.3a components

Ui.Theme builds the shared Godot Theme. Ui.ButtonFrame supplies normal, focus, hover, pressed and disabled frames for theme defaults and Art.Dress overrides. Atlas icons and portraits request nearest sampling inside scaled panels. PackSlot encodes Common through Mythic as one through six bottom marks alongside tint and the explicit inspection label. See [glyph and typography standards](ART_DIRECTION.md) and [the inventory example](v083a/pack.png). Remaining local window styles are candidates for v0.8.3e.

## v0.8.3e • Current presentation

Use the compact region header, objective list, XP and passive point strip, and class-specific resource orb. Keep materials in inventory and services. Use the linked seal family for support rows and distinct necklace and ring profiles for empty paper-doll sockets. Run card tooltips carry full copy when a compact line ends with an ellipsis. See [review scenarios](V083CF.md).
