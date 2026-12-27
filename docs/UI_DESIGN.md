# Splat interface design • The broken reliquary

## Intent

The interface follows the game's existing *Broken Halo* art direction: a quiet,
ink-dark frame around warm brass, slate and restrained turquoise. It uses the
same visual language as the Haven, gate seals and relic atlas without imitating
another game's proprietary layout. Combat remains information-dense only where
that information changes a decision; character building and item inspection can
use more room.

## Shared palette

| Role | Color | Use |
| --- | --- | --- |
| Deep ink | `#0c121d` | Overlay and window interiors |
| Slate | `#202a38` | Buttons and interactive surfaces |
| Raised slate | `#303c49` | Hover and focus feedback |
| Antique brass | `#66563f` | Quiet panel rules |
| Warm brass | `#c69a60` | Hover, focus and selected edges |
| Highlight gold | `#e5bd78` | Selected items and important accents |
| Primary text | `#e5e0d4` | Main labels |
| Muted text | `#9296a0` | Secondary information |
| Healing / friendly | `#9affed` | Recovery and friendly status |
| Hostile / health | `#982e43` | Health and hostile warnings |

Item rarity continues to use `ItemCatalog.Qualities`; rarity color is not
replaced by the interface palette.

## Shared controls

`Art.InterfaceTheme` is the shared Godot `Theme`. It owns button normal, hover,
pressed, focus and disabled states; panel surfaces; line edits; progress bars;
tooltips; default label and button type sizes; and common container spacing.
`Art.Dress` adds only the selected state and optional atlas icon. `Art.Frame`
provides a consistent thin, square-cornered surface for bespoke drawing and
rarity-colored item frames. Screens should inherit this theme rather than
creating unrelated button palettes.

Panels are grouped by task: equipment, pack and item inspection are distinct
surfaces; class choice is separated from the selected class's details; and the
two dungeon formats have independent selection areas. Detailed character
statistics remain in the character view rather than being duplicated in the
pack.

## Combat HUD

The bottom HUD uses three zones: character resources and weapon controls at the
left, manual skills in the center-left, automatic skills in the center-right,
and short-lived effects at the right. Health, the selected class resource and
energy shield are distinct; the shield row is omitted when the character has no
shield capacity. Manual bindings and automatic slot numbers are visually
different. Cooling skills show a time label and a dark progress overlay;
resource-starved, waiting and disabled states are not represented as ready.
Temporary run level and XP occupy a narrow lower track and do not imply
permanent character progression.

The encounter summary sits in the upper-left, the survival timer in the upper
center, the boss bar near the center, and the exploration map in the upper-right.
The map continues to draw only discovered rooms unless reveal mode is enabled.
Debug diagnostics remain on their own hidden canvas and are toggled separately.

## Character and inventory windows

The equipment window uses a two-column paper-doll slot layout with a centered
character portrait. All ten existing equipment slots remain represented,
including two rings, belt and amulet. The pack retains its fixed-size slot grid,
item identity, rarity border, sort and move behavior, equipment compatibility,
comparison tooltip, secure-item flow and dungeon-risk messaging. Item details
are shown in a separate inspection area. Character statistics remain a separate
view with attribute, offense, defense and resource groups.

## Motion, scaling and accessibility

The interface uses immediate hover and selected-state feedback. It avoids
lengthy window transitions and does not animate a gameplay state independently
of its owning system. Existing effect-opacity, hit-flash, particle, damage-number
and screen-shake preferences remain authoritative. The project keeps its
1280×720 logical canvas with `canvas_items` stretch and `keep` aspect behavior;
small and large desktop modes therefore share the same logical layout. Check
960×540 and 1920×1080 in addition to the 1600×900 default when a Godot runtime is
available.

## Asset provenance

This pass uses the repository's existing original `Art/procession.png`,
`Art/relics.png`, `Art/halo.png` and `Art/slate.png` atlases. No third-party art,
fonts, textures or commercial-game UI assets were added. The atlas remains
nearest-filtered for crisp pixel art; soft light retains its existing linear
filtering path.
