# Hybrid roadmap

Each row is a separate milestone with an observable outcome. The [code audit](CODE_AUDIT.md) maps retained systems to these stages. Stage 2 implements the approved manual combat slice. Keep the survival scene and its saves independent throughout. The courtyard is the entry point for the current work.

| Stage | Scope | Exit check | Reuse and dependency |
| --- | --- | --- | --- |
| 1 · Complete | Foundation and movement | Walk in eight directions, aim independently, collide with pillars and walls, and pass the courtyard test. | Keep Walker and shared Courtyard geometry. |
| 2 · Current | Manual aiming and basic combat | Move while aiming one attack at a stationary target. Confirm hit, miss, range and recovery timing. | Share BasicAttack line geometry and wall checks. Keep Player and Hollow out of the target fixture. |
| 3 | Spawning and horde behavior | Replay a seeded group spawn and observe approach and separation around obstacles. | Adapt Crypt formations and timed packs. Capture the first seeded navigation and collision baseline. |
| 4 | Damage, health and death | Verify damage totals, death once at zero health and a clean restart. | Use ResourcePool and test mitigation rounding before adding kill effects. |
| 5 | XP pickups and run levels | Pick up XP, cross a level threshold, carry overflow and reset on restart. | Reuse pickup and overflow logic with separate run XP. |
| 6 | Random temporary upgrades | Reproduce choices with a seed and verify the chosen effect lasts only for that run. | Add a seeded draft over temporary modifiers only. |
| 7 | Weapons and ability synergies | Combine a manual attack with an automatic ability and trigger an evolution only when eligible. | Share SkillBook costs and targeting rules. Test travel through thin obstacles and automatic targeting alongside manual aim. |
| 8 | Performance benchmarking and optimization | Replay fixed workloads at increasing counts including 200, 500 and 1,000. Record hardware, frame percentiles, allocations and the first failing load. Compare a measured optimization. | Compare with stage 3. Gate spatial indexing, pooling and navigation changes on profiles and behavior parity. |
| 9 | Permanent equipment and itemization | Equip rolled gear and a unique item on a character fixture. Recalculate and remove their effects without duplication. | Use GearRoll and socket rules with separate definitions and item instances. |
| 10 | Persistent progression | Round-trip character XP, levels, attributes, mastery, passives and gear across launches. Verify run upgrades stay separate. | Reuse passive calculations. Isolate character saves from survival checkpoints and pending rewards. |
| 11 | Objectives and extraction | Compare successful extraction with death. Award pending loot once on success and preserve previously secured assets in both cases. | Test interrupted and repeated extraction with stable item identities before enabling transfers. |
| 12 | Dungeon generation and exploration | Generate repeatable layouts, verify reachable objectives and exits, and traverse a dungeon of variable length. | Reuse Masonry footprints and projection. Generate connectivity independently of enemy schedules. |
| 13 | Bosses and enemy variety | Play a mixed encounter with readable elite actions and a boss whose threats can be dodged. | Adapt Hollow specialists and guardian warnings to room and arena objectives. |
| 14 | Town, storage and crafting | Prepare a loadout, transfer secured gear and craft with validated currency costs. Reload and verify ownership. | Connect Trade, Crafting and storage to secured items only. |
| 15 | Campaign and endgame mapping | Finish a handcrafted encounter and unlock a replayable map with visible risk and reward modifiers. | Apply Atlas risk and reward rules independently of layout and wave count. |
| 16 | Visual polish, audio and optimization | Review animation, depth, feedback and audio under load. Repeat benchmarks and report results against agreed budgets. | Recheck depth and readability with effects enabled against the stage 8 replay. |
