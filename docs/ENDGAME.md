# Endgame • v0.6 candidate

Haven → Dungeon gate → choose a region and format → Endgame. Standard, double-damage Veteran and both ordinary Survival lengths remain available.

## Access and progression

A character needs level 50 plus an account victory or extraction and a recorded ruler kill in that region. Those two records may come from separate runs. The gate shows unmet conditions. Adjust Endgame.EntryLevel and Hero.Rules in code. Levels still stop at 100.

| Tier | Band | Slots | Risk cap |
| --- | --- | ---: | ---: |
| 1–5 | Veteran | 2 | 5 |
| 6–10 | Nightmare | 3 | 8 |
| 11–15 | Infernal | 4 | 11 |
| 16–20 | Cataclysm | 5 | 14 |

The highest cleared tier per character and format unlocks the next, capped at 20. Regions share the format record. Lower tiers stay selectable. Endgame.Cleared defines each success rule.

- Survival requires the ten-minute arena and ruler kill.
- Exploration requires F completion. X returns carried rewards and earns mastery at cap but does not advance the tier.
- Delve requires banking at a checkpoint. Interact at blue to descend. Gold banks every two floors.
- Hunt requires the ward objectives, final clear and F channel. [Pinnacles](PINNACLE_ENCOUNTERS.md) replace two rulers from tier 5.
- Siege requires a surviving player and bell, elapsed time and the ruler kill.
- Expedition counts a seal extraction or full completion.

An optional Abyssal button at Survival T20 extends the first ten-minute round into two-minute rounds with new rulers. Bank after any round. Both endless routes retain the existing upgrade state and carried gear. Every two clears they try adding a compatible modifier within budget. Enemy density and boss scaling stop growing after twenty increments. Collect ground loot before continuing. Runs never resume from a checkpoint after quitting.

## Difficulty and rewards

Tier affects health, outgoing damage, wave caps, elite intervals and room density. No permanent-level matching occurs. Each tier adds two percentage points to relative equipment chance, combined additively with modifier rewards up to 90%. Hoard can add another 20 points. Equipment chance never exceeds one. A separate one-step rarity improvement rolls at one third of the bonus, rounded down, plus eight points with Refinement. Level bonus is 3 + tier + floor(risk / 3), capped at 25. Existing source and depth bonuses still apply.

[Contract crafting](DUNGEON_MODIFIERS.md) can attune one named inscription, equipment category or socketed rune. Each eligible guardian equipment roll checks the paid target at 20% plus one point per tier. A successful focus yields at least Rare. All ordinary filter and ownership checks apply. The foundry modifier improves iron, and rarer equipment can be salvaged for dust at the smith. Skill supports remain freely configurable through K. Spending gold to recover the same free support would add no acquisition value.

## Persistence and development

Version 10 adds Journey, Mastery and Builds to each character and Renown to the account world record. Missing fields on prior saves default to empty. The existing store validates, archives pre-upgrade data and writes via temporary file replacement. Entry spends a prepared contract. The existing run ID check must succeed before progression awards and the resulting snapshot are saved. Restoring a prior snapshot cannot replay a pending run. A crash before settlement can lose unsaved run rewards.

[Mastery](MASTERY_SYSTEM.md) and [build presets](BUILD_LOADOUTS.md) live in N. The standalone debug scene accepts `godot-mono --path . Scenes/Survival.tscn -- --route=Hunt --region=crypt --tier=5 --seed=7 --mods=rush,ward`. Incompatible lists keep the seeded roll. The main game with `-- --playtest` uses a separate save directory. Ctrl+P in Haven exposes the endgame setup button only in that debug sandbox. The existing room and wave shortcuts remain available there. Use the provided test scenes for deterministic checks. Tuning and natural completion times remain provisional.

See [v0.8.1](V081.md) for regional mastery, risk records, targeted ruler seals and blue trial materials.
