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

## v0.8.3a production standard

Use [the Crypt landing](v083a/crypt.png) and [the pack](v083a/pack.png) as working scale references. Work in logical canvas pixels. One source texel spans two world units on heroes and scenery (0.5 source pixels per unit) and one unit on ordinary enemies. A 24 px item glyph is never a collision proxy. Keep the existing 12-unit foot collider and align both hands to the projected chest. Single-pixel dark contours, grouped midtones and a narrow upper-left highlight keep the silhouette intact. Reserve near-white for metal edges, eyes, spell cores and text. Use 3–5 values per material. Keep masonry contrast below armor contrast.

The 1280 × 720 design canvas uses canvas_items and keep aspect. Larger displays render the canvas at output resolution, with bars when necessary. Use nearest for world sprites and glyphs, linear for soft halos and scaled panel surfaces. Author straight-alpha 8-bit RGBA, lossless, no mipmaps, no downscale, alpha border fix on. Keep transparent margins within cells, clip atlas filtering and never sample neighboring frames in a shader. Use integer frame rectangles and pivots. Keep camera smoothing and floating-point transforms through simulation and targeting. Test scroll increments of 0.125 from 0.75 to 2.0. At fractional scale a moving edge can change apparent width. Avoid independently rounding the body and weapon or snapping physics positions. Recheck at native 1× before changing art.

### Rig and timing

Use stable lowercase IDs and filenames such as `iron_guard_move_down_01.png` for sources. Pack directions down, right, up, left, in that order. Four directions plus continuous weapon rotation preserve analog aim. Eight directions would double registered body and gear rows. Reserve them for a later silhouette comparison. Enemies mirror horizontally and share pooled frame changes. Keep their four-column sheets separate from directional wardrobe sheets.

| Clip key | Timing and fallback |
| --- | --- |
| idle, move | 1.75 fps breathing, 7 or 11 fps stride |
| attack, cast | 16 and 9 fps with independently rotated grip and cast stamp |
| channel, dodge | 4 fps drain gesture and 12 fps evasion |
| block, hit, death | 10 and 15 fps reactions, then a held falling pose on death |
| special | 12 fps summon or cry |
| enemy | 85 ms clock, stagger by ID, 3 fps holding, 6 fps walk, 12 fps runner, frame 3 for windup |

Death and active evasion take priority over stagger, hit, guard and skill poses. Continue the stride through moving swings and casts. Sprint samples the walk cycle at 11 fps above 200 units/s. Heavy, interact and stagger borrow keys at 13, 10 and 10 fps. Recovery follows the current attack period or resolved skill cooldown. No animation event controls combat.

### v0.8.3b registration

Keep the four directions registered across torso, head, hair, scar and beard. Mask hair under equipped helms. Preserve the original class portrait for untouched styles. Use main and offhand anchors ±18 world units from center at regular build, 18 above the foot, plus bob. Place held grips at (16,26) in 32 × 40 cells, edge up, ranged weapons pointing right. Reverse draw order for the rear view and put the quiver on the back. Match gray values across dye masks. Reserve ink gaps around weapon edges. Inspect at 2× and at list portrait size.

Keep faction anatomy separate from role signs. Use bone spurs, thorn branches, furnace seams, ice shards, torn standards and moving tendrils in province order. Preserve the raised warning pose and unobscured ground warning. Pinnacle variants add suspended gems. See the [roster](v083b/roster.png).

### Location palettes

| Place | Ground and walls | Detail, light and hazard language |
| --- | --- | --- |
| Haven | #453937 weathered paving, timber and slate | Honey windows, brass signs and banners, safe amber light |
| Ancient Crypt | #30394b burial stone, deep mortar | Turquoise votives and broken brass inlays, cold grave pulses |
| Withering Woods | #253f38 damp earth, roots and moss | Thorn silhouettes, low fog, clustered spore blooms |
| Ashen Depths | #392b31 basalt, iron ribs | Kiln slits and red rivulets, orange steam vents |
| Frozen Citadel | #496881 pale blocks, ice spires | Silver edges and snowdrifts, straight rime walls |
| Fallen Kingdom | #514339 sandstone, fractured arches | Torn red pennants, warm dirt, ordered siege volleys |
| Abyss | #21162f void slabs, split geometry | Displaced violet facets, sparse stars, spiral warnings |

Keep doors at actual open cells. Reuse lit jambs and segmented, labeled portal seals. Closed exits are gray. Destructibles require an actual gameplay definition and distinct broken state. Keep clutter near the perimeter and reserve foreground overlap for nonessential silhouettes. Decorative light and motes never imply collision. Dense encounters use a single low-contrast mist and vignette pass below the actors, with no screen copy. Use the Off setting for the cheapest fallback. Reduce motion before reducing warning contrast.

### Combat shapes and priority

| School | Core hue | Read at small size |
| --- | --- | --- |
| Physical | #ffe0ac | Hard arrowhead and edged swing |
| Fire | #ff7537 | Large tapered flare |
| Cold | #8ff6ff | Ice diamond |
| Lightning | #a4cfff | Split sparks and bent links |
| Poison | #a8dc50 | Compact droplet, lingering impact |
| Shadow | #ad77db | Broad soft star |
| Holy | #ffdb71 | Tight gold star and judgment circle |
| Arcane | #9894ff | Large faceted diamond |

Keep the avatar visible above friendly effects. Elite and boss bodies outrank ordinary spell layers. Health and status marks sit above bodies. Dangerous ground boundaries and hostile attack instructions have the highest world priority. Never depend on hue alone. Several schools still share silhouettes pending v0.8.3d.

### Interface contract

Use Ui.Theme, Art.Dress, Ui.Tooltip, Ui.PanelTitle, Ui.PackSlot and Ui.Inspection. Standard copy is 17, small 15, heading 24 and panel spacing 12 logical pixels. Use 12–14 only for badges or compact HUD labels. Charcoal recesses support warm parchment copy. Use a thin bronze edge, gold focus, dark warm selected fill, pale hover and muted disabled labels. Use shared tab, scroll, search, popup, dialog and progress styles. A pack slot shows one through six brass or rarity-tinted marks from Common to Mythic, with exact quality in inspection text.

Author 24 × 24 glyphs inside a one-pixel safety margin on transparent backgrounds. Test at 18, 24 and 38 px. Keep UI frames separate. Use motion silhouettes for active skills, linked motifs for supports, crests for passives and attributes, isolated profiles for gear, clusters for materials, drops for resources, coins for currency, a single mark for statuses, seals for modifiers, medals for achievements and plain directional shapes for actions. Favor shape over miniature lettering. These are production targets. See [current coverage](ASSETS.md).

## Regional and effect language • v0.8.3c–f

Keep generated floor marks low contrast. Distinguish ribbed masonry, curling roots, basalt edges, frost fractures, broken courses and hovering diamonds by shape. Use amber hearth roofs and path seams in Haven. Frame doorways with raised lamps. Reserve bright cores for active interactions. Terrain, landmark and mist passes stay beneath actors. Match warning range and progress to the combat model. Solid rims and ticks mean landing danger, a dashed line means movement and dark-edged rays mark hostile trajectories. Keep all warnings visible at minimum particle density.

Use the 24 px masks for damage and status marks and a linked brass edge for supports. Preserve the charge stones, shield glass and compact objective header. Use regional tuning and sparse percussive answers in the score, letting a single warning stand above ordinary activity. See [polish notes](V083CF.md).
