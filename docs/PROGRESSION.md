# Milestone 9.1 — Gameplay Refinement and UI Improvements

## Temporary experience

For current level L, let n = L − 1. The next level costs **60 + 24n + 2n²**.
Tune InitialXp, XpGrowth and XpAcceleration on SurvivalMode. Surplus XP
carries across levels and each level queues one choice while upgrades remain.
Permanent XP comes from settlement and keeps its own curve.

Awakening offers up to 6 enemies every 2 seconds. Last stand offers 18 every
0.85 seconds before the King phase slows to 10 every 1.4 seconds. The live
caps rise from 65 to 700 and then 760. At five XP per common enemy the first
choice needs 12 pickups instead of six. At full clearance of common enemies
the opening 90 seconds could supply about 1,350 XP, enough for seven choices
instead of twelve. Level 20 costs 1,238 XP, about 248 common enemies, or
roughly 12 seconds at peak spawn throughput. These are supply estimates.
Travel, kill speed, tougher enemies, full rooms and missed orbs change timing.
Runner, knight and King rewards stay at 8, 30 and 150 so priority kills still
matter. Compare time between choices across weak and strong builds before
adjusting rewards, especially in the Vault with limited room populations.

| Current level | XP to next | Total XP to reach current level |
|---:|---:|---:|
| 1 | 60 | 0 |
| 2 | 86 | 60 |
| 3 | 116 | 146 |
| 4 | 150 | 262 |
| 5 | 188 | 412 |
| 6 | 230 | 600 |
| 7 | 276 | 830 |
| 8 | 326 | 1106 |
| 9 | 380 | 1432 |
| 10 | 438 | 1812 |
| 11 | 500 | 2250 |
| 12 | 566 | 2750 |
| 13 | 636 | 3316 |
| 14 | 710 | 3952 |
| 15 | 788 | 4662 |
| 16 | 870 | 5450 |
| 17 | 956 | 6320 |
| 18 | 1046 | 7276 |
| 19 | 1140 | 8322 |
| 20 | 1238 | 9462 |
| 21 | 1340 | 10700 |
| 22 | 1446 | 12040 |
| 23 | 1556 | 13486 |
| 24 | 1670 | 15042 |
| 25 | 1788 | 16712 |
| 26 | 1910 | 18500 |
| 27 | 2036 | 20410 |
| 28 | 2166 | 22446 |
| 29 | 2300 | 24612 |
| 30 | 2438 | 26912 |

## Run effects

Tab shows progress and active bonuses. A card previews the resulting progress
without changing the build. Skills count while equipped, including skills
brought from Haven. All current rules require rank one.

| Synergy | Requirements | Effect on new casts |
|---|---|---|
| Elemental Convergence | Fireball and Frost Nova | +15% additive damage for both skills |
| Storm Engine | Chain Lightning and two Quick hands stacks | Up to two more distinct targets |
| Infernal Orbit | Fireball and Blade Orbit | Blades apply the existing Burn status |

Each bonus applies once. Extra Quick hands stacks still improve attack speed.
Run skills and upgrades expire with the run. Saved loadouts can qualify again.
Ember ward grants 45 current and maximum shield per pick, up to three picks.
Shield absorbs damage after mitigation before health and does not regenerate.
