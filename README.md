# Splat

## Build and run on Linux

Install the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) and [Godot 4.5.1 .NET](https://godotengine.org/download/archive/4.5.1-stable/). Splat uses C#, so it requires the .NET edition of Godot.

From the repository root, where `project.godot` and `Splat.csproj` live, build and launch the game.

```sh
dotnet build && godot-mono --path .
```

The first build restores dependencies automatically. To open the editor instead, run the following command and press **F5** to play.

```sh
godot-mono --editor --path .
```

These examples assume Godot is installed as `godot-mono` (for example, `/usr/bin/godot-mono`). If your executable has a different name, use its full path wherever this README uses `godot-mono`.

## Guides and changelogs

See the [v0.8.3c–f changelog, screenshots, audio review and manual checklist](docs/V083CF.md).

See the [v0.8.3a playable Crypt study, asset pipeline and validation guide](docs/V083A.md).

See the [v0.8.2 Haven guide, changelog and test plan](docs/V082.md) for Haven services, stash tabs, appearance and practice.

See the [v0.8.1 gameplay guide, changelog and playtest checklist](docs/V081.md).

See the [v0.7.3 world guide and playtest checklist](docs/V073.md) for six regions, encounters and targeted rewards.

See the [v0.7.2 equipment guide](docs/ITEMIZATION.md), [catalog](docs/ITEM_CATALOG.md) and [release checks](docs/V072.md). In Haven, open the stash to browse discoveries or visit the blacksmith to craft.

See the [132-skill library](docs/SKILL_LIBRARY.md) for class starters, mastery, resource costs and synergies.

## Run headless tests

After building, run these commands from the project root.

```sh
godot-mono --headless --fixed-fps 60 Tests/MovementTest.tscn
godot-mono --headless --fixed-fps 60 Tests/CombatTest.tscn
godot-mono --headless --fixed-fps 60 Tests/SurvivalTest.tscn
godot-mono --headless --fixed-fps 60 Tests/ItemTest.tscn
godot-mono --headless --fixed-fps 60 Tests/DungeonTest.tscn
godot-mono --headless --fixed-fps 60 Tests/ProfileTest.tscn
godot-mono --headless --fixed-fps 60 Tests/SkillTest.tscn
```

In this cloud workspace, first run `source /workspace/sdk/activate` and
substitute `"$GODOT"` for `godot-mono`. The local SDK uses the engine's bundled
NuGet packages. These tools live outside the checkout.

## Characters

Choose New character, enter a name and pick a class. Continue loads the active
hero. Characters lets you create up to eight heroes, switch between them and
delete them through a confirmation dialog. Deleting the last hero leaves New
character available. Packs, equipment, gold, iron and progression belong to
each hero. Shared stash items and pending rewards survive an empty roster.
Older Wayfarers keep access to Mage paths.

In Haven use N for [talents and specializations](docs/TALENT_SYSTEM.md), K for skill slots and a favorite, and C
for stats. See [classes, resource rules and all 18 paths](docs/CLASSES.md).
Settings stores controls, video,
sound, effects and hints in preferences.cfg separately from character data.
Click an option to cycle it. Choose a binding, then press an unused key
from the displayed list. Esc cancels and Reset controls restores defaults.
Movement, interaction, attack and four manual skills support keyboard reassignment.
UI shortcuts stay fixed. Mouse wheel zoom is temporary within each scene.

During combat, / or Ctrl+F toggles diagnostics. Leave marked circles before the
inner ring meets the edge. Step across aiming lines to evade square bolts.
A crown marks elites and bosses. Keep moving when the phase changes.
The King's prize joins the run automatically. The Keeper drops loot on the
Vault floor, so collect it before leaving.

Haven is safe. Move with WASD and use **Space** within 90 pixels of a station. The stash, merchant and blacksmith require a visit.

| Key | In Haven |
| --- | --- |
| I | Manage equipment and inventory |
| C | Inspect character stats and advanced bonuses |
| N | Open the Talent Atlas, including Training for attributes |
| K | Assign skills, clear a slot or restore the class starter pair |
| Space at stash | Double-click to transfer in either direction, or drag to swap |
| Space at merchant | Refresh six offers for 15 gold. Double-click stock to buy or pack items to sell. Buy back individual sales before leaving |
| Space at blacksmith | Preview and temper equipment or salvage it for iron |
| G | Choose Standard or Veteran and start Survival or Sunken Vault |
| Esc | Close a service or pause. Save and return to title from Haven pause |

In Settings → Controls, choose **Show window bindings** to rebind I, C, K, N, /, L and pause.
Hover a HUD skill for details. Click a skill or empty slot to assign, swap or clear
a compatible ability from the icons above the bar. Click another slot to switch, or × to clear. Manual and automatic slots are separate. Haven edits save
to your character. Run edits last until the run ends. Right-click or Esc cancels.

During a run K opens the skill loadout to socket skills and supports into equipped gear, N previews training and talents, and L opens the Vault map. Esc also backs out of menus.
Conflicting keys stay reserved. I and C pause gameplay and switch between
windows. Press the current shortcut or Esc to resume. Configure skills and
passives in Haven. See [run XP and synergies](docs/PROGRESSION.md).

Both formats use your saved equipment and skills. Use **I** to protect one
new item. Equipped finds are still at risk. **Shift+N** asks for confirmation before abandoning a profile run. Enter or Esc on results returns to Haven. Rewards fill your pack, then
stash, then a saved overflow queue. Free a pack slot and claim pending rewards
at the stash. In-run equipment swaps and temporary upgrades end with the run.

The game keeps the previously selected save location (default N = 1) at `user://slot-N/profile.json` under Godot's application
data directory. On Linux this is normally under
`~/.local/share/godot/app_userdata/Splat/`. The last distinct version is
`profile.json.bak`. Closing during a dungeon restores the last hub save on
Continue and forfeits the unfinished run, including secured finds. Wait for
Saved on results. Retry save failures via Esc in Haven before quitting.

In debug builds **Ctrl+P** in Haven opens profile tools for granting XP,
points, both path tiers, the roster, path resets, skills, money, materials and equipment, inspecting IDs, saving and
reloading. These edits affect the selected save. Use
`godot-mono --path . -- --playtest` for separate debug saves. **Ctrl+P** at the title opens the original transient menu with Enter for Survival,
D for exploration and Y for training. N restart and standalone menu controls
below apply to that sandbox. Gameplay debugging keys can affect debug saves.

## Play Survival

Choose **5 min / Easy** or **10 min / Classic** at the gate. Easy has lighter
waves, a weaker boss and fewer rare items. Survive the timer and kill the
Ash King, who arrives one minute before the end. If time runs out first, finish the
fight against the remaining enemies. Use WASD, Space to interact, the mouse
to aim, and hold left click to attack. New heroes start with one class weapon. Equip finds in inventory.
Standalone Survival starts with Fireball (Z) and automatic Chain Lightning. Profile runs use the character loadout.

Collect green and gold XP orbs. At each level, the game pauses until you
click a choice or press its number. Any additional levels are offered in
sequence. Run cards develop equipped skills only. Manual keys
are Z/X/V/B. Tab shows upgrades, synergy requirements and the seed when diagnostics are hidden. Enter on results
returns to Haven for profiles or restarts in standalone Survival.

### Survival development controls

In a debug profile run, show diagnostics with / before using developer shortcuts. Hide them again to restore normal skill inspection. See [UI design](docs/UI_DESIGN.md).

| Key | Action |
| --- | --- |
| N | Start a clean run from Survival, or open Survival from training |
| O / = | Grant 100 XP / grant exactly the XP needed for the next level |
| ] | Advance to the next phase, then advance to the time limit |
| Backslash | Deal a lethal debug hit to the active King |
| End | End the active run as a defeat |
| 1–5 | Inject training enemies up to the simulation cap outside selection |
| Shift+C / P | Clear enemies and attacks / freeze enemies and the director clock |
| H / M | Restore health / active resource |

Shift+F and Shift+K/L/Shift+U are training-only. The director handles waves during Survival.
P leaves player actions and XP collection enabled. Level-up pauses the entire
arena. Clearing the King with Shift+C does not count as defeating him.

## Milestone 0 — migration review

The starting fresh commit c542f5b was empty. DarkARPG on main (7eaa13f)
split scenes and scripts by feature and included combat, individual Hollow
nodes, builds, inventory, crafting, run saves, touch UI and engine tests.
Player combined movement with combat and progression. MovementInput also
handled navigation and scanned scene children for targets. Crypt combined
geometry with spawning and loot. Importing these entire scripts would tie
movement to unrelated systems and carry forward per-enemy processing.

Keep the compatibility renderer, canvas scaling, input bindings, player scene,
feet collision, hand-drawn warrior, icon, seeded floor and masonry. Extract
only the room and movement paths. Revisit the old skill, gear and save code
with its tests when those features are scheduled. Click routing, touch,
class selection and combat are outside this slice.

## Milestone 1 — playable crypt

MovementInput samples a world-space aim direction and movement into an
immutable MovementCommand. MovementState owns facing and movement speed.
Player applies velocity through Godot physics and owns the resolved position.
Adventurer draws the result. Camera2D smooths tracking and FollowCamera
handles wheel zoom independently. The scene runs on one gameplay thread.

Future work should keep definitions (Resources or structured data) separate
from runtime stores and reusable C# behaviors. Use direct calls for local
changes and typed events or queues at system boundaries. Centralize enemy
updates with scheduled decisions and a shared spatial index for targeting,
contacts and separation. Profile before threading. Reserve seeded room
assembly from handcrafted pieces and versioned JSON saves for later milestones.

### Manual play check

1. Walk with WASD and arrows. Compare straight and diagonal speed. Stop
   abruptly and watch the camera ease to rest.
2. Circle the mouse while strafing. The face and gold marker should track
   the cursor independently of travel, including after wheel zoom.
3. Scroll both ways to the 0.75× and 2× limits. Check framing and readability.
4. Walk into the central pillar and outer walls, then slide along their edges.
5. Press Space near a Haven station or loot drop. Movement speed stays unchanged.

## Milestone 2 — enemy stress arena

In training the crypt starts empty. Run the project and press a number to add Hollows.
Tune the Enemies node in Crypt.tscn before launch. Defaults are 90 speed,
30 health, 24 spacing, 18 separation strength and a 1,000 active limit.

| Key | Action |
| --- | --- |
| 1 / 2 / 3 / 4 / 5 | Add 50 / 100 / 200 / 500 / 1,000 up to the cap |
| Shift+C | Clear and turn continuous spawning off |
| P | Freeze or resume enemies and their timer while retaining player control |
| Shift+F | Toggle continuous spawning, initially 10 per second when enabled |
| G | Toggle grid lines |

Try 50, move around a pillar, pause and walk away, then resume. Clear and
press 5 from the center. Compare frame and tick times before and after
the crowd gathers. Spawn requests can partially fill in tight spaces.
The overlay samples frames every quarter second. Sim is the latest physics
update including AI. Heap measures managed memory only.

Run the additional engine check with the same .NET executable as above.

```sh
godot-mono --headless --fixed-fps 60 Tests/CrowdTest.tscn
```

See [design](GAME_DESIGN.md), [architecture](ARCHITECTURE.md),
[progress and measurements](ROADMAP.md) and [development notes](AGENTS.md).

## Milestone 3 — combat

Hold left mouse to repeat attacks toward the cursor. Weapon switching keeps
the current cooldown. The HUD shows weapon damage before the player's +4,
damage type, attacks per second, range, active shots, health and damage dealt.

| Key | Action |
| --- | --- |
| Q | Sword, a 120-degree physical cleave |
| E | Bow, a fast single-target arrow |
| R | Staff, a fire bolt with an 85-unit blast on enemy contact |
| H | Restore full health or revive |
| Shift+C | Also clear shots, damage total and attack cooldown |
| P | Freeze enemy movement, attacks and spawning. Player attacks still work |

Spawn a wave with 3, 4 or 5. Aim across a pillar and then move to one side
to check cover. Gold numbers mark critical hits, red numbers show incoming
damage and expanding orange rings mark kills. Clear before reviving to
avoid immediate contact damage. Simulation time now includes combat.

## Milestone 4 — skill arena

Press Z to fire toward the cursor and X to start Whirlwind. V and B are
initially empty. Manual skills fire once per press. They work alongside
held weapon attacks. Automatic skills start
enabled. Spawn a wave with 3, 4 or 5 and watch the right panel for cooldowns,
resource, active status count and last cast. Waiting means no eligible target
or no missing HP on the last check.

| Key | Development action |
| --- | --- |
| K | Select the next slot across both rows of skills |
| Shift+K | Cycle compatible skills and empty. Already equipped skills swap slots |
| L | Remove selected skill |
| Shift+U | Toggle compatible boosts on the selected skill, marked + |
| M | Restore the active resource |
| T | Toggle new automatic casts |
| Shift+I | Toggle Venom, poison on eligible player critical hits |
| Shift+C | Also clear timed skills, statuses and cooldowns. Use H and M to refill |

For example, press K twice, then Shift+K to move Fireball to V. Press Shift+U and V
to launch three shots. Use T before testing weapon damage in isolation.
P still freezes enemy decisions and movement. Skills continue to resolve.

Run the skill checks with the same Godot .NET binary as above.

```sh
godot-mono --headless --fixed-fps 60 Tests/SkillTest.tscn
```

## Equipment and loot

Press **Space** to pick up the nearest visible equipment within 96 world units.
Gold and iron collect automatically in that radius. A full pack leaves gear
on the ground. **I** pauses play and opens the inventory. I or Esc resumes.

- Hover for details. Click a pack item and then an equipment slot to equip,
  or a second pack slot to move or swap. Click the same item to cancel.
- Double-click a pack item to equip it. Drag items between pack, equipment and stash cells, or click worn gear to unequip. Q/E/R select protected swords, bows and staves when owned. Leave a spare slot when stowing an offhand.
- Sort by rarity and name. Cycle Show to set the minimum ground rarity.
  Only the blacksmith in Haven can salvage gear for iron, individually or in bulk.
- For development, press Y at the menu and I in training. Cycle category
  and rarity, then use Add or Drop. Equipment and Random allow any category
  and weighted rarity. Training uses level 20. Profiles use permanent level for gear.

## Explore the Sunken Vault

Choose Enter Sunken Vault at the gate. Each entry generates a random layout. Tab shows modifiers and the seed.
Follow the corridors. The gold ring on the minimap tracks you.

| Map | Action |
| --- | --- |
| A | Start at the Landing |
| C | Defeat one combat group including reinforcements to unlock early exit |
| X | Stand in the Waygate circle and interact and confirm to extract |
| S | Touch the center of the Reliquary for the seal and pick up the rare cache with Space |
| E | Defeat the Warden |
| F | Clear the Sanctum, collect the rewards and interact in the circle with all objectives met |

Both exits end the run after two seconds. Step outside to cancel. Collect
anything you want before leaving. The game keeps only carried items and stacks.

In **I**, select a fresh pack item and choose Protect. One item can be secured.
Release returns it to the pack at risk. Hover to distinguish owned gear from
fresh finds. In standalone development mode only, the next vault run brings up to eight retained items into the
pack. If more remain, select an owned pack item and use Swap with
next stored item to cycle through them. Quitting the game clears session storage.

### Vault controls for development

| Key | Effect |
| --- | --- |
| Comma | Toggle full minimap connections |
| [ / ] | Cycle room centers in generation order |
| Backslash | Mark all goals complete |
| Semicolon | Unlock the early gate |
| End | Inflict lethal damage |
| Shift+N | Abandon with the same loss rules as death |
| Shift+C | Clear injected enemies and attacks, preserving encounter enemies |
| N on results | Replay the same seed |
| Enter / Esc on results | Random new vault / dungeon selection |

Use I to inspect ownership and secure contents. Results list retained,
protected and lost items plus gold and iron. Existing spawn, grid, skill
and performance tools remain available. Debug actions can affect session
rewards. Avoid using shortcuts for balance measurements.


## Mixed combat and endurance checks

Run these from the repository root with the Godot .NET executable.

```sh
godot --resolution 960x540 Tests/CrowdTest.tscn -- --mixed
godot-mono --headless --fixed-fps 60 Tests/DungeonTest.tscn -- --endurance
```

Mixed combat uses 200, 500 and 1,000 durable targets in succession. It
samples 300 physics ticks after each 60-tick warmup. Use a rendered run
without fixed FPS for frame timing. Endurance advances the Keeper battle
for 36,000 ticks with restored player health and forced damage thresholds.
See ROADMAP.md for measured results and playtest limitations.

## Art and accessibility

See [art direction](docs/ART_DIRECTION.md) and the [asset manifest](docs/ASSETS.md).
The PNG sheets are checked in. Use Settings → Atmospheric light to disable
flicker and soft glow. Hostile attack markers remain visible. The original
atlas sources are optional and live under tools/art.

Development runs load the four art sheets directly from PNGs after dotnet build.
Exported games use Godot’s imported textures.

## v0.6.1 playtest

[Changes and checks](docs/V061.md) cover the new run cards, portal controls, forging and HUD. In Haven, K opens the searchable libraries. Settings → Auto-Loot controls pickup. Gold and iron pickups are silent on the HUD. Interaction prompts appear beside ground items. Gameplay → Fill empty slots controls equipment independently. Space is the default interaction at a portal. Stand near blue to descend or gold to extract.

See the [v0.8.3b character gallery, asset inventory and gameplay checks](docs/V083B.md).
