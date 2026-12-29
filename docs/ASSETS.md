# Visual asset manifest

All new artwork is original to Splat, distributed under the repository
[GPL v3 license](../LICENSE). No external art packs, fonts or commercial
game images were imported. Pillow is used only to rasterize original drawing
instructions in [bake.py](../tools/art/bake.py) and [vestments.py](../tools/art/vestments.py).

| Runtime asset | Source and use |
| --- | --- |
| Art/procession.png | bake.py, 4 × 11 actor frames, also menu and defeat portraits |
| Art/relics.png | bake.py, 8 × 8 equipment, material, skill, upgrade and station glyphs |
| Art/slate.png | bake.py, two rows of four tile variants including wall relief |
| Art/halo.png | bake.py, radial alpha texture for light and particles |
| Art/ember.gdshader | Original canvas shader for architectural glow |
| icon.svg | Existing project application icon, unchanged |
| Art/vestments.png | vestments.py, four rows per class in Calling.All order |
| Art/wardrobe.png | vestments.py, four rows per layer for light, medium, heavy, helmet, gloves, boots, amulet and belt |
| Art/cloister.png | bake.py, eight 64 px props for Haven and the crypt, foot at 50% across and 86% down |
| Art/sparks.png | bake.py, eight 24 px effect stamps |

Relics 0–9 cover early equipment and materials, 10–15 the first six skills,
16–23 rewards and stations, 24–53 the remaining skills and 54–59 gear.
Some talents share glyphs by theme. Class and path portraits use enlarged
sprite frames. The two royal encounters currently share artwork.

[Sound.cs](../Scripts/Hub/Sound.cs) generates the original cues, ambience,
bell bed and five short musical loops in memory under the same license.
No samples or third-party tracks are required.

## Interface redesign

GameShell draws the title arch and steps in code with existing project sprites.
Equipment, class choices, actions and cards reuse the project's actor and relic art.
Ui and Art build frames and colours in Godot using the bundled fallback font.
No external art or fonts were added. The title and portraits use the same class silhouettes as gameplay.

## v0.8.3a manifest additions and audit

All entries below are original project work under the same repository GPL v3 license. No downloaded textures, sample packs or fonts. Runtime art stays under Art. Keep existing flat atlases in place.

| Asset | Source | Status |
| --- | --- | --- |
| [UI/insignia.png](../Art/UI/insignia.png) | [insignia.py](../tools/art/insignia.py) | Integrated pilot, 8 cells at 24 px. Ring, staff, sword, shield, fireball, cleave, skeleton, nova |
| [Environments/threshold.png](../Art/Environments/threshold.png) | [threshold.py](../tools/art/threshold.py) | Integrated Crypt entrance inlay 192 × 144 and 32 × 48 sconce at x=192. Pilot decoration |
| [Shaders/veil.gdshader](../Art/Shaders/veil.gdshader) | Handwritten canvas shader | Optional screen-aligned fog and edge shading, one terrain pass |
| [Showcase captures](v083a/) | In-engine screenshots | Review only, excluded from asset import |

Production status of existing assets. Halo and ember, slate projections, current interface and procedural audio are reusable. Procession, vestments, wardrobe and cloister are functional shared art awaiting specific faction, face, garment and station sheets. The royal sheet is shared with pinnacle enemies. Slate is tinted for six regions. Sparks supplies shared shapes and relics supplies shared icons. Many later skills reuse an effect family. Variants inherit the base icon unless explicitly mapped. The previous ring lookup fell through to cell 8. The eight new icons override individual mappings without renumbering any existing relic cell. Do not count shared fallbacks as unique art.

### Folder and ID rules

Keep source files outside runtime folders, under tools/art with .gdignore. Add folders as content lands. Use Art/Characters/{Player,NPCs,Enemies,Bosses}, Art/Equipment/{Weapons,Armor,Accessories}, Art/Environments/<region>, Art/Effects/{Combat,Elemental,Status,Environment}, Art/Animations, Art/UI/{Icons,Frames,Fonts,Themes}, Art/Shaders and Art/Audio/{Music,Ambience,Combat,Enemies,UI}. Short shared sheets can live directly under a category. Use the exact region key (haven, crypt, woods, depths, ice, crown, abyss). Use ASCII lowercase snake_case filenames. Stable gameplay IDs stay unchanged, including hyphens and slash-separated variants. Keep row and cell assignments append-only. Never key a save by localized name, frame index or path.

For new media record the source filename, author, license, permitted distribution, changes, grid, pivot, usage and whether the work is temporary. Keep license text beside external sources. Reject unverified artwork and samples. Preserve the current Sound bus names and loop/cue routing when adding licensed or project-owned audio. Check loop seams, peak level and independent bus mute. No audio assets changed in this phase.
