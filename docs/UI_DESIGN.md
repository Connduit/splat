# Splat interface guide

## Audit and direction

The earlier HUD mixed diagnostics with combat decisions. Inventory and character details competed for space, upgrade text buried synergy requirements, and hub services used different layouts for the same items. Preserve the existing profile, ownership, skill, settlement and room models. Give each screen one immediate decision.

Use the stone arch, circular wards and warm metalwork of Haven as the visual reference. Reserve the centre of the arena for the player and enemy tells. Keep permanent progress in Haven and identify temporary choices by run level.

## Shared controls

- Scripts/Art/Ui.cs owns theme defaults, surfaces, slots and short reveals. Art.Frame and Art.Dress supply borders and interactive states. Use ink #0d121b behind text, slate #18212c on panels, brass #e7c181 for headings and selection, paper #ede5d5 for text and jade #88dac2 for positive changes. Pair rarity colours with names. Pair negative changes with signs or warnings.
- Use a 1280 × 720 canvas with aspect preserved. Start with 12 px gaps and 24/17/15 px heading, body and secondary type. Keep content inside the canvas. Check at 960 × 540 before adding lines. Reduced motion skips the 110 ms reveal.
- Keep objectives and time at the top, health and class resources low left, manual actions beside dodge, automatic actions to the right and run XP along the bottom. Keep diagnostics opt-in. Tab explains synergy requirements. Cards preview progress before selection and the HUD announces newly completed combinations.
- ItemSlot and InventoryView.Describe share item information across equipment and services. Use icon slots for worn gear, hover for comparison and selection to highlight valid destinations. Keep detailed statistics in U. Show prices and consequences before a transaction.
- GameShell owns profile and service navigation. J edits skills in Haven and inspects them on expedition. C opens training. Esc backs out or pauses. L opens the discovered Vault map. Settings groups window shortcuts under Controls. Use the configured action name in new prompts.
- Prefer the existing atlas and a text label to an ambiguous new symbol. The common character sprite and several reused gear and ability glyphs are placeholders. The paper doll shows slot contents, without individual wearable sprite layers.

## Follow-up

Test long names, full packs, many simultaneous upgrades and comparison tooltips near screen edges. Check keyboard focus, rebinding and reduced motion across every modal. Sample natural time between upgrades in both modes before changing the curve again.

## In-world dialogs

Ui.LayoutDialog centers the 1280 × 720 content panel at 92.5% scale over a full-size input blocker. Title screens keep their full size. Place controls inside the clipped panel and use the overlay for visibility and input checks. Inventory keeps five columns and a dedicated comparison panel. A four-column grid centers the pack and stash inside their respective service panels.

Escape from a map opened through Pause returns to Pause. A map opened directly returns to play. Confirming Return to title during an expedition discards all run rewards and leaves the last Haven save intact. Abandon run follows the separate settlement flow.
