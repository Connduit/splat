# Visual asset manifest

All new artwork is original to Splat, distributed under the repository
[GPL v3 license](../LICENSE). No external art packs, fonts or commercial
game images were imported. Pillow is used only to rasterize original drawing
instructions in [bake.py](../tools/art/bake.py) and [vestments.py](../tools/art/vestments.py).

| Runtime asset | Source and use |
| --- | --- |
| Art/procession.png | bake.py, 4 × 89 actor frames, also menu and defeat portraits |
| Art/relics.png | bake.py, 8 × 8 equipment, material, skill, upgrade and station glyphs |
| Art/slate.png | bake.py, two rows of four tile variants including wall relief |
| Art/halo.png | bake.py, radial alpha texture for light and particles |
| Art/ember.gdshader | Original canvas shader for architectural glow |
| icon.svg | Existing project application icon, unchanged |
| Art/vestments.png | vestments.py, four rows per class in Calling.All order |
| Art/wardrobe.png | vestments.py, four rows per layer for light, medium, heavy, helmet, gloves, boots, amulet, belt, six open-neck bodies, skin, three haircuts, three beards and three scars |
| Art/armory.png | armory.py, 8 × 3 held relics, grip at (16,26) |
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

Historical v0.8.3a status. Halo and ember, slate projections, current interface and procedural audio are reusable. Procession, vestments, wardrobe and cloister are functional shared art awaiting specific faction, face, garment and station sheets. The royal sheet is shared with pinnacle enemies. Slate is tinted for six regions. Sparks supplies shared shapes and relics supplies shared icons. Many later skills reuse an effect family. Variants inherit the base icon unless explicitly mapped. The previous ring lookup fell through to cell 8. The eight new icons override individual mappings without renumbering any existing relic cell. Do not count shared fallbacks as unique art.

### Folder and ID rules

Keep source files outside runtime folders, under tools/art with .gdignore. Add folders as content lands. Use Art/Characters/{Player,NPCs,Enemies,Bosses}, Art/Equipment/{Weapons,Armor,Accessories}, Art/Environments/<region>, Art/Effects/{Combat,Elemental,Status,Environment}, Art/Animations, Art/UI/{Icons,Frames,Fonts,Themes}, Art/Shaders and Art/Audio/{Music,Ambience,Combat,Enemies,UI}. Short shared sheets can live directly under a category. Use the exact region key (haven, crypt, woods, depths, ice, crown, abyss). Use ASCII lowercase snake_case filenames. Stable gameplay IDs stay unchanged, including hyphens and slash-separated variants. Keep row and cell assignments append-only. Never key a save by localized name, frame index or path.

For new media record the source filename, author, license, permitted distribution, changes, grid, pivot, usage and whether the work is temporary. Keep license text beside external sources. Reject unverified artwork and samples. Preserve the current Sound bus names and loop/cue routing when adding licensed or project-owned audio. Check loop seams, peak level and independent bus mute. No audio assets changed in this phase.

## v0.8.3b actor inventory

The following supersedes the actor status in the v0.8.3a audit. All art here uses original project drawing instructions. Regenerate from the repository root with Python and Pillow by running tools/art/vestments.py, tools/art/armory.py and tools/art/bake.py. Import in Godot 4.5.1 .NET and run tools/art/check.py. Keep image imports under version control.

| Asset or family | Status | Coverage |
| --- | --- | --- |
| vestments, original six class mantles | Final for masked starter portraits | Four facings and four shared stride columns |
| wardrobe groups 0–7 | Production-ready, refine occlusion | Ritual light coat, riveted medium, plate, helm, gloves, boots, jewel and sash |
| wardrobe 8–13 and 14–23 | Production-ready, refine profile shading | Six bare-neck variants, face, cropped/bob/long hair, three beards and three scars. Palette and body width remain parameterized |
| armory | Production-ready, refine long grips | 24 cells. Branches inherit the root. Oath shares sword. Bowstrings and ammunition are drawn at runtime |
| Rare finishes | Temporary | Shared metalwork, set green, curse violet and amber unique/relic finishes. Individual set motifs and unique relic silhouettes are missing |
| procession 0–10 | Existing shared art | Generic fallback and portraits |
| procession 11–82 | Production-ready families, shared animation keys | Six blocks of twelve in province order. Within each block use melee, runner, heavy, archer, mage, elite, ruler, guard, healer, caller, captain and pinnacle. These are composites of shared bodies and regional parts |
| Regional and pinnacle designs | Temporary variants | Skull, briar, kiln, ice, royal and eye crests. Pinnacle mantle, floating gems and mask variants. Rivals share rulers and lieutenants share captains. Dedicated boss skeletons and individual attack strips are missing |
| procession 83–88 | Production-ready, refine hand animation | Stylist shears, Archivist folio, Alchemist flask, Merchant purse, Smith hammer and Gate pennant. No independent salvager or enchanter station exists |
| Animation | Shared production poses with temporary action keys | Joint motion and sampled strides. Bespoke channel, reload, stagger, defeat and boss transition strips remain missing |

Review [the gallery and checklist](V083B.md) before final art sign-off. Count neither tint choices nor composites as independent base illustrations.

## v0.8.3c–f manifest

All additions below are original Splat project assets under the repository GPL v3 license. No external recordings, sampled instrument packs, reference-game assets or third-party compositions are included. Python sources are offline generators. Runtime uses imported resources and the existing Godot audio API.

| Asset | Source | Use and status |
| --- | --- | --- |
| Art/Environments/provinces.png | tools/art/regions.py | 512 × 448, seven 64 px rows in province order followed by Haven. Square tiles start at 0, diamonds at 96, landmark and mirror at 352 and 416, lamp at 480. Shared architectural pieces, first pass |
| Art/Shaders/veil.gdshader | project shader | Screen mist, drifting flecks and final chamber edge tint. Quality selectable |
| Art/sigils.png | tools/art/sigils.py | 192 × 96, 24 px damage masks, four frames per type. Shared by status and combat renderers |
| Art/UI/links.png | tools/art/links.py | 192 × 24. Eight support families at logical glyphs 68–75. Individual modifier art still shared |
| Audio/Music/*.ogg | tools/audio/score.py | 14 original scores. Menu, Haven, crypt, woods, depths, ice, crown, abyss, combat, pressure, boss, pinnacle, escape, defeat |
| Audio/Ambience/*.ogg | tools/audio/score.py | Seven regional beds. Pitched motion, glints, drips and percussive workshop textures. Shared variants, synthesized |
| Runtime PCM | Scripts/Hub/Sound.cs | Mono 44.1 kHz 16-bit synthesized cues, fades and voice routing. No external samples |

Rebuild each art source from the project root with Python and Pillow. For audio install NumPy and FFmpeg with libvorbis, then run `python3 tools/audio/score.py`. The generator reports decoded duration, peak magnitude and loop boundary difference, and rejects excessive peaks and steps. Godot imports mono 44.1 kHz Vorbis. Sound enables looping at playback. Keep the .import sidecars and verify source names on a case-sensitive filesystem. See [review and open checks](V083CF.md).
