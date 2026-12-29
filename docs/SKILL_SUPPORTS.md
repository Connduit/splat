# Skill supports

In Haven open Skills with K and select a library entry. Select Browse Supports to search compatible
supports and attach, replace or remove one. This is a free persistent choice
per unlocked skill ID. Unassigning a skill does not erase the choice.
The preview shows the active result. Filtering candidates alone changes nothing.
Effects are independent of skill rank, mastery and temporary run cards.

| Family | Options |
| --- | --- |
| Projectiles | Multishot trades hit damage for two shots. Piercing adds two hits to non-explosive shots. Swift Flight raises speed. Toxic Infusion adds poison to untyped status slots. |
| Chain | Chain trades damage for two jumps. Long Arc increases jump distance. |
| Area | Focused Impact trades radius for damage. Expanded Reach does the reverse. Echo Casting adds one delayed pulse to instant pulses. Satellite adds orbit blades. |
| Time | Lingering extends active effects. Deep Wounds extends statuses. Rapid Recovery trades damage for cooldown reduction. |
| Element | Elemental Infusion converts physical skill hits into fire. |
| Cost | Efficiency discounts paid casts by two. Fury Infusion converts paid Mana projectiles to 85% Rage. |
| Summons | Summon Mastery increases damage. Retinue trades damage for another summon slot, capped at six. |
| Recovery | Reinforce strengthens Divine Shield. Mending raises direct healing. |

Add a stable Support enum member, rule, tags and any effect-specific
restrictions. Apply changes through SkillSystem.Resolve or ResourcePlan.
A support cannot unlock a missing pool. Only one conversion wins. Spellbreaker's
Oath outranks Scripture, then Fury support, talents and class defaults.
Discounts run before conversion. Paid casts cost at least one. Automatic
reserves still apply. Echo uses the ordinary field timer without a recursive
cast. A projectile talent adding another status shares one status slot with
Toxic Infusion, which takes precedence.

## v0.7.1 support reference

The following additions bring the total to 67. Browse Supports starts with compatible choices. Search by effect, resource or name. Removing the current attachment is always possible. A conversion requires the destination pool and never grants it. Explicit cost supports take priority 40, below Scripture (45) and Oath (50). A run infusion cannot displace an attached cost conversion. Economy applies after conversion. Refunds always leave at least one unit spent.

Skill patterns resolve before supports. Pacts change direct damage type while the attached status keeps its own damage type. Bindings replace a status. A synergy fills an empty status slot. Rail, Static Leap and Grounding lock the final shot or jump count, including against run bonuses. Lone Titan locks capacity to one. Echo, Quickstep and Quake use field timers. Duration modifiers can extend pulses. Contagion shares a 0.4s gate and affects up to three visible neighbors within 110 units, without replaying the hit. Executioner checks target life at impact. Guarded Strike checks protection at cast.

| Support | Base compatibility | Modification |
|---|---|---|
| Contagion | Damage + Status | Spread status to 3 nearby foes every 0.4s, −20% damage |
| Executioner | Damage | +50% vs foes under 35% life, −15% damage |
| Guarded Strike | Damage | Barrier or shield at cast grants +40% damage, −12% damage |
| Protective Casting | Damage | 9 barrier for 4s on cast, −20% damage |
| Quick Blood | Damage | Mana → 125% Energy, needs Energy |
| Spellsteel | Damage | Rage → 120% Mana, needs Mana |
| Spirit Arrows | Projectile | Energy → 130% Mana, needs Mana |
| Rime Binding | Melee, Sweep | Replace status with Chill, -15% damage |
| Venom Binding | Chain | Replace status with Poison, -15% damage |
| Ember Binding | Summon | Replace status with Burn, -15% damage |
| Terror Binding | Orbit | Replace status with Smoke, -15% damage |
| Winter Binding | Projectile | Replace status with Freeze, -15% damage |
| Blight Binding | Area, Pulse | Replace status with Rot, -15% damage |
| Daze Binding | Area, Ground | Replace status with Stagger, -15% damage |
| Ash Binding | Healing, Drain | Replace status with Burn, -15% damage |
| Plague Binding | Trap | Replace status with Poison, -15% damage |
| Hallowed Pact | Melee, Sweep | Deal Holy damage, +20% cooldown, +25% damage |
| Infernal Pact | Chain | Deal Fire damage, +20% cooldown, +25% damage |
| Spectral Pact | Summon | Deal Shadow damage, +20% cooldown, +25% damage |
| Serrated Pact | Orbit | Deal Physical damage, +20% cooldown, +25% damage |
| Virulent Pact | Projectile | Deal Poison damage, +20% cooldown, +25% damage |
| Storm Pact | Area, Pulse | Deal Lightning damage, +20% cooldown, +25% damage |
| Mystic Pact | Area, Ground | Deal Arcane damage, +20% cooldown, +25% damage |
| Glacial Pact | Healing, Drain | Deal Cold damage, +20% cooldown, +25% damage |
| Radiant Pact | Trap | Deal Holy damage, +20% cooldown, +25% damage |
| Lone Titan | Summon | One summon, double reach, +65% damage |
| Legion | Summon | +2 capacity (max 6), +25% speed, -32% damage |
| Feral | Summon | Twice as frequent strikes, half reach, -28% damage |
| Siege | Summon | +160 reach, half movement speed, -10% damage |
| Needle | Projectile | Remove blast, +4 pierces, +15% damage |
| Shrapnel | Projectile | Replace pierce with 75 blast, -22% damage |
| Scatter | Projectile | +4 shots at half speed, -40% damage |
| Rail | Projectile | One shot at double speed, +60% damage |
| Grounding | Chain | One target only, +85% damage |
| Dense Web | Chain | +5 targets, half jump reach, -25% damage |
| Static Leap | Chain | Double jump reach, two targets, +20% damage |
| Quickstep | Melee, Sweep | Cut every 0.2s for 0.5s, -44% damage |
| Broadside | Melee, Sweep | +60% sweep reach, -22% damage |
| Backdraft | Melee, Sweep | Turn sweep into full circle, -24% damage |
| Detonation | Area, Ground | One burst after 0.6s, +65% damage |
| Quake | Area, Ground | Pulse every 0.25s for 1s, -52% damage |
| Hair Trigger | Trap | Arm instantly, +35% radius, -18% damage |
| Siege Mine | Trap | Arm after 1.4s, +42% damage |
| Inner Ring | Orbit | Half radius, twice as frequent hits, -25% damage |
| Outer Ring | Orbit | +60% radius and double speed, -14% damage |
| Blood Draw | Healing, Drain | Double heal cap, -12% damage |
| Flash | Area, Pulse | One instant pulse, +80% damage |
