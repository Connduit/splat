# DarkARPG development

Build an original isometric dark fantasy action RPG in Godot 4 .NET. Keep gameplay in C# exclusively. Use the existing checkout and the toolchain and checks in README.md. Preserve the Compatibility renderer and canvas scaling. Keep script UID sidecars with their scripts and generated caches out of Git.

## Boundaries

- Keep input mapping, character actions, rendering, animation and UI separate. Pass movement intent to the character. Keep the body origin at the feet for collision and Y sorting.
- Prefer small composed components, descriptive names and modern C# conventions. Avoid deep inheritance, global mutable state, speculative abstractions and unnecessary dependencies.
- Keep calculations independently testable. Exercise engine interactions in headless test scenes. Rebuild and run the relevant checks before reporting results. Identify any manual checks left.
- Add folders and systems only for the active milestone. Use data-driven definitions for future weapons, items, skills and enemies.
- Preserve single-player behavior first. Keep input sources replaceable for possible future co-op. Do not introduce networking in the movement prototype.

## Direction

The prototype includes exploration and basic melee encounters. Next refine directional animation and feel. Longer term, aim for weapon-specific combinations, dodging, blocking, heavy attacks and active abilities. Support flexible builds through attributes, skill trees, weapon mastery and randomized equipment with rarities and affixes. Plan for a handcrafted campaign and procedural endgame maps. These are future goals, not authorization to implement them now.
