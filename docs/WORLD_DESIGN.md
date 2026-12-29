# World routes • v0.5 candidate

Haven is the persistent safe hub. Its gate launches a disposable instance of one of six activities in the selected [region](REGIONS.md). All six are available when a province opens. Selection, current run and account history are separate. This is a hub with instances, with no overworld travel or active-run saves.

## Readiness review

The previous Crypt and Sunken Vault already shared a player, skill and equipment runtime, collision, enemy store, spatial grid, damage pipeline and settlement. Vault supplied weighted seeded rooms, fog, pressure, goal tracking and timed channel exits. Survival supplied phased spawning, level offers and a telegraphed ruler. The gate, HUD, reward assumptions and encounter pools were tied to two activities. Those were the points of extension.

## Authoring

1. Register a stable province ID and presentation, unlocks, encounter names, damage and loot preferences in WorldAtlas. Supply faction behavior in Factions and EnemyTactics, landmarks in Crypt and hazard tuning in RegionalHazards.
2. Give a format a DungeonType and RouteCard. Keep enum names stable because they form part of saved record keys. Define its [rules](DUNGEON_SYSTEM.md) in DungeonDefinition.Create. Supply either a room layout and encounters or timed phases. Wire its actual completion, failure, prompts and exit before exposing it.
3. Keep world definitions free of run counters. WorldRecord uses the province ID for aggregate ruler kills, province/format for records, and province/event for recovered texts. Keep province keys stable when adding rulers. The v9 reader gives older profiles an empty world and infers level unlocks from existing characters.
4. Exercise both success and failure in the existing Godot test scenes. Verify the live gate with a disposable profile. Values for waves, rewards, pressure, unlocks and timing remain provisional.

## Debug builds

Launch the standalone scene with `godot-mono --path . Scenes/Survival.tscn -- --region=woods --route=Expedition --seed=125`. This bypasses account loading. Use crypt, woods, depths, ice, crown or abyss and Survival, Exploration, Delve, Hunt, Siege or Expedition. Room runs accept brackets to visit rooms, comma to reveal, backslash for goals and semicolon for the early gate override where allowed. Go to the branch, clear it and press Enter to exercise the numbered seed's event. In timed arenas use ] to advance and backslash to strike the guardian. Number keys 1–5 spawn faction groups, Alt adds elite variants. Ctrl+F toggles diagnostics. Use --playtest for the separate debug profile in the main game. Never benchmark with the reveal or spawn tools accidentally active.

See [enemy catalog](ENEMY_CATALOG.md), [boss catalog](BOSS_CATALOG.md), [events](DUNGEON_EVENTS.md), [loot](LOOT_SYSTEM.md) and [lore](WORLD_LORE.md).

## Endgame routes

The [v0.6 extension](ENDGAME.md) layers character tier records, paid modifiers, targeted rewards, advanced hunts and endless rounds over the existing province selection. It uses the same region records to check access.
