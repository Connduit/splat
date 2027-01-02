# Milestone 9.1 — Gameplay Refinement and UI Improvements

## Temporary experience

For current level L, let n = L − 1. The next level costs **80 + 32n + 3n²**.
Tune InitialXp, XpGrowth and XpAcceleration on SurvivalMode. Surplus XP
carries across levels and each level queues one choice while upgrades remain.
Permanent XP comes from settlement and keeps its own curve.

Awakening offers up to 6 enemies every 2 seconds. Last stand offers 18 every
0.85 seconds before the King phase slows to 10 every 1.4 seconds. The live
caps rise from 65 to 700 and then 760. At five XP per common enemy the first
choice needs 16 pickups, previously 12. At full clearance of common enemies
the opening 90 seconds could supply about 1,350 XP, enough for six choices
under the new curve and seven under the previous 60 + 24n + 2n² curve. Level 20 costs 1,771 XP, about 355 common enemies, or
roughly 17 seconds at peak spawn throughput. These are supply estimates.
Travel, kill speed, tougher enemies, full rooms and missed orbs change timing.
Runner, knight and King rewards stay at 8, 30 and 150 so priority kills still
matter. Compare time between choices across weak and strong builds before
adjusting rewards, especially in the Vault with limited room populations.

| Current level | XP to next | Total XP to reach current level |
|---:|---:|---:|
| 1 | 80 | 0 |
| 2 | 115 | 80 |
| 3 | 156 | 195 |
| 4 | 203 | 351 |
| 5 | 256 | 554 |
| 6 | 315 | 810 |
| 7 | 380 | 1125 |
| 8 | 451 | 1505 |
| 9 | 528 | 1956 |
| 10 | 611 | 2484 |
| 11 | 700 | 3095 |
| 12 | 795 | 3795 |
| 13 | 896 | 4590 |
| 14 | 1003 | 5486 |
| 15 | 1116 | 6489 |
| 16 | 1235 | 7605 |
| 17 | 1360 | 8840 |
| 18 | 1491 | 10200 |
| 19 | 1628 | 11691 |
| 20 | 1771 | 13319 |
| 21 | 1920 | 15090 |
| 22 | 2075 | 17010 |
| 23 | 2236 | 19085 |
| 24 | 2403 | 21321 |
| 25 | 2576 | 23724 |
| 26 | 2755 | 26300 |
| 27 | 2940 | 29055 |
| 28 | 3131 | 31995 |
| 29 | 3328 | 35126 |
| 30 | 3531 | 38454 |

## Run effects

Tab shows progress and active bonuses. A card previews the resulting progress
without changing the build. Skills count while equipped, including skills
brought from Haven. All current rules require rank one.

| Synergy | Requirements | Effect on new casts |
|---|---|---|
| Elemental Convergence | Fireball and Frost Nova | +15% additive damage for both skills |
| Storm Engine | Chain Lightning and two Quick hands stacks | Up to two more distinct targets |
| Winter Gale | Frost Nova and Whirlwind | Whirlwind applies Chill |
| Class training | Class starter pair and matching training passive | +20% manual starter damage |
| Infernal Orbit | Fireball and Blade Orbit | Blades apply the existing Burn status |

Each bonus applies once. Extra Quick hands stacks still improve attack speed.
Run skills and upgrades expire with the run. Saved loadouts can qualify again.
Ember ward grants 45 current and maximum shield per pick, up to three picks.
Shield absorbs damage after mitigation before health and does not regenerate.

## Endgame

See [tier and access rules](ENDGAME.md) and [cap mastery](MASTERY_SYSTEM.md). The gate shows available tiers by activity. The Talent Atlas records personal bests separately from account renown. [Builds](BUILD_LOADOUTS.md) preserve item IDs and point allocations without banking currency or consumables.

## Permanent character XP

The results screen converts all run XP, including XP spent on temporary levels and orbs collected at victory. Expeditions count monster XP directly without granting temporary levels.

Completion converts 25% and extraction converts 20%. Hard and contract runs double the converted amount. A conquered trial adds 20%. Once the payout reaches the current character level’s full XP requirement, only 10% of the excess counts, up to a total of 150% of that requirement. Endless Delve raises both limits by 25% of the current level requirement per cleared floor after floor 2. At floor 6, gains slow at 200% and cap at 250%. Death converts 5% up to 25% of the level requirement. Abandoning grants zero. The existing overlevel penalty applies after these limits.

For example, a level 1 character needs 100 XP. Completing a normal run with 200, 800 or 2,400 run XP awards 50, 110 or 150 permanent XP respectively.
