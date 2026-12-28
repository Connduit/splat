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
