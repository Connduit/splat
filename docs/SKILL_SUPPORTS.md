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
