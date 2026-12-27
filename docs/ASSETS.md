# Visual asset manifest

All new artwork is original to Splat, distributed under the repository
[GPL v3 license](../LICENSE). No external art packs, fonts or commercial
game images were imported. Pillow is used only to rasterize original drawing
instructions in [bake.py](../tools/art/bake.py).

| Runtime asset | Source and use |
| --- | --- |
| Art/procession.png | bake.py, 4 × 11 actor frames, also menu and defeat portraits |
| Art/relics.png | bake.py, 8 × 3 equipment, material, skill, upgrade and station glyphs |
| Art/slate.png | bake.py, two rows of four tile variants including wall relief |
| Art/halo.png | bake.py, radial alpha texture for light and particles |
| Art/ember.gdshader | Original canvas shader for architectural glow |
| icon.svg | Existing project application icon, unchanged |

Relics indices 0–9 cover sword, bow, staff, dagger, shield, chest, helmet,
boots, accessory and iron. Indices 10–15 follow the skill catalog. The last
eight are upgrade, coin, gloves, flame, book, chest, anvil and seal.
Variants are representative. Dagger and sword share a blade glyph and differ
in held scale. Ground and portrait artwork is still prototype resolution.

## Interface redesign

GameShell draws the title arch and steps in code with existing project sprites.
Equipment, class choices, actions and cards reuse the project's actor and relic art.
Ui and Art build frames and colours in Godot using the bundled fallback font.
No external art or fonts were added. Class portraits and some equipment glyphs still share placeholder art.
