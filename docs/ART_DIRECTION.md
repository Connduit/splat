# Splat art direction • The broken halo

## Visual references and palette

Use the geometry of medieval reliquaries, worn funerary brass, candlelit
vaults and the dark eye slots of closed helmets. The Wayfarer's tiny bright
clasp echoes the broken ring over the King, the gate seal and the segmented
floor circles. The working reference sheets are [Procession](../Art/procession.png)
and [Relics](../Art/relics.png). Keep a three-quarter view with more ground
visible below the face than above it.

| Swatch | Purpose |
| --- | --- |
| #100f1c, #29243b | Inky outlines, cloth folds, negative space |
| #30394b, #515470, #8895ab | Slate, masonry, iron |
| #be3543, #ff754c | Wayfarer hood and ember highlights |
| #c27b45, #ffd481, #ffeecd | Brass rims, crowns and candle cores |
| #195368, #319c9d, #9affed | Gate seals, player position and healing |
| #ff5348 | Hostile boundaries and squared bolts |

## Sheet contracts

Use transparent RGBA PNGs with hard pixel edges. The actor grid is 32 × 40,
anchored at (16,34). Heads are about 14 pixels wide and take roughly half
the height of a normal figure. The hero draws at 2×. A runner crouches,
a Breaker has wide shoulders and a hammer, a Slinger a curved bow and a
Hexer a staff and halo. The Knight wears a crest and the King adds a full
mantle and large broken halo. The Keeper shares the royal sheet.

Rows 0–3 face down, right, up and left. Rows 4–10 are melee, runner, heavy,
archer, mage, elite and boss. Columns contain rest, two stride poses and
a raised attack pose for enemies. Alternate rest and stride for breathing.
Use a faster stride for runners and stagger enemies by ID. The hero's four
columns share the same feet pivot. Animate the weapon, cast glyph and reaction separately. Walk and run share poses at different speeds.
Additional directions or skeletal rigs belong in the views. Never time a hit
or movement from a frame. The vestments and wardrobe sheets share the
same pivot and directional order. Use fixed attachments for held items.
Keep gear readable against the silhouette and preserve the face opening.

The arena and Haven use 64 × 32 source diamonds drawn at 128 × 64, stepping
64 horizontally and 32 vertically. Vault cells remain 48 × 48, using 24 × 24
regions from the bottom row of slate.png at 64-pixel intervals. Align reliefs
and burial crosses to wall cells. Door trim follows real connecting floor
cells. Lit tombs, cracks, rubble and candles never define collision. Mortar
circles indicate live hazards. Decorative fire is harmless.

## Light and motion

Use a dark footprint shadow and small additive halos on architectural lights.
Warm light belongs in Haven, cool stone in the crypt and turquoise at exits.
The ember shader modulates a soft texture. The Atmospheric light preference
disables these halos and projectile illumination. Keep the first twenty
projectile slots eligible for optional glow. No per-actor lights.

Draw hostile instructions above the player, then important enemies, nearby
threats, friendly abilities and secondary decoration in decreasing priority.
Use hard boundaries, filling circles, aim lines and outlined square bolts for
danger. Friendly projectiles are circular. Critical hits use gold text,
poison green, cold cyan and lightning pale blue. Never dim a telegraph with
the particle or opacity controls. Reuse the bounded CombatView effect list.

## Interface and export

Use Godot's default font at 15–19 logical pixels for body copy. Use a
1280 × 720 canvas, dark blue surfaces, thin brass rules, warm hover outlines
and brighter selected borders. Use 24 × 24 transparent glyphs. Preserve item
rarity tint and visible names. Manual keys and automatic A numbers distinguish
skill activation. Shade cooling icons and keep the exact remaining seconds.

Runtime files live in Art with lowercase descriptive stems. Keep .import
and .uid metadata. Actor, icon and tile atlases use nearest sampling,
lossless compression and no mipmaps. Only soft lighting requests linear
filtering. Fractional zoom and canvas scaling can cause uneven pixel widths.
Check the smallest window and the 0.75× and 2× zoom extremes on target hardware.

Run these commands from the repository root to regenerate the sheets.
Python and Pillow are optional authoring tools. The game uses checked-in
exports and requires neither tool.

```sh
python3 tools/art/bake.py
python3 tools/art/vestments.py
godot-mono --headless --import
dotnet build
```

The source directory has a .gdignore. Update [the manifest](ASSETS.md)
with origin, license and sheet layout when changing assets.

## v0.3 production contract

Keep 32 × 40 frames at the existing 2× player scale. A square 32 cuts the
crest or boots, 48 adds margin without improving density and 64 would
double the line detail relative to enemies. Large enemies use the same pivot
at 1.5×, 2× and 3×. Reserve the top six pixels for crests and casting.
Use four consecutive frames per direction (down, right, up, left), a fixed
ground contact at (16,34), and transparent registered wardrobe overlays.
Keep actions separate from looping locomotion. No pose drives a hit.
The atlas is the import unit. Group by draw use, not one file per actor.
Run the authoring scripts from the repository root, import in Godot and
commit the lossless PNG and import sidecar. Keep hard contours single pixel
at source resolution. Preserve the existing square vault cell and diamond
arena projections. No new collider is implied by painted detail.

## World routes

Reuse the atlas and the existing three-quarter camera. Cool slate, green branching forms and hot ore facets identify the Crypt, Woods and Depths. Regional silhouettes supplement tint with antlers and furnace slits on rulers. Keep hazards legible with a stationary damage boundary and contracting ring. The bell uses a gold objective circle. Ambient wind pitch varies by province and the existing score follows encounters.

These are provisional landmarks and shared actor frames. Dedicated biome tiles, animated faction sheets and bespoke audio remain art work.
