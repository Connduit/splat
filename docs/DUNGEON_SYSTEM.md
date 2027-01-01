# Dungeon rules

| Activity | Goal | Exit |
| --- | --- | --- |
| Survival | Endure 300 seconds on Easy or 600 on Classic and kill the ruler | Automatic after both conditions |
| Exploration | Eight rooms. Find X, clear combat, take the seal, kill the captain and clear F | X after a battle or F after all goals, 2 s |
| Delve | Survive 50 seconds per floor. Spawning stops at 50s. Surviving enemies and the ruler keep fighting until killed or left behind | Interact at blue to descend. Gold banks at even landings |
| Hunt | Six rooms. Kill the captain and take the seal, or clear combat instead of collecting the seal in Woods. Clear F | Only F, 1 s |
| Siege | Survive 180 seconds, keep the bell above zero and kill the ruler | Automatic on success. Destruction counts as defeat |
| Expedition | Eleven rooms. Take the seal and choose between safety and more treasure | X after the seal, F after captain and final clear, 3 s |

Stand at the center and interact and confirm to start a room exit. Stepping away cancels it. Every character has 30 bag slots and one additional secure slot in dungeons. Drag newly found equipment onto the shield in inventory or select it and click the shield. Click a protected item to release it. Death and abandonment preserve owned gear and the secured find. Success commits carried finds. Pick up ground drops before leaving. A delve is one run with one settlement. Floor transitions discard enemies, shots, skill effects, loose XP and ground loot while carrying the character, pack and upgrades forward. LandingInterval controls banking. Spawn density, ruler strength, hazard cadence and reward bonuses have caps. Floor scaling stops at 20 increments, with equipment level bonus capped at eight.

## Layout and pressure

DungeonLayout picks from 30 weighted templates, five for each room kind. It joins compatible doors on a grid, checks floor connectivity by flood fill and retries up to ten times before a straight fallback. Exploration and Expedition attach a side chamber to X. Layout and side selection use the run seed. Combat outcomes depend on player actions and live randomness. A seed is not a replay.

Exploration pressure is elapsed 45 s periods plus groups of three discovered rooms, capped at five. Expedition uses groups of four rooms plus two per raided cache, capped at seven. Interact at a cleared main combat room to raid it once. Pressure affects reinforcement numbers, delay and treasure level. Hunt disables pressure. An early visit to F cannot trigger the hunt boss remotely.

## Encounter ownership

The timed director schedules budgets, active caps, specialists, elites and the final assault. Siege uses four approach lanes. Two of every three melee IDs seek the bell, with attack cooldowns shared with combat. Other enemies threaten the player. Room battles queue anchors and track live IDs and summoned guards until the encounter resolves. One timed warning per arena goes through the shared damage pipeline. Room warnings require a live combat encounter. See [events](DUNGEON_EVENTS.md).

## Advanced routes

The [endgame layer](ENDGAME.md) keeps the six objective and extraction flows. Contracts can change encounter density and composition without changing room connectivity or disabling exits. The two [pinnacle hunts](PINNACLE_ENCOUNTERS.md) use dedicated final-room templates. T20 Survival has an optional bank-or-continue variant.
