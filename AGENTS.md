# DarkARPG development

Build an original isometric dark fantasy action RPG in Godot 4 .NET. Keep gameplay in C# exclusively. Use the existing checkout and the toolchain and checks in README.md. Preserve the Compatibility renderer and canvas scaling. Keep script UID sidecars with their scripts and generated caches out of Git.

## Boundaries

- Keep input mapping, character actions, rendering, animation and UI separate. Pass movement intent to the character. Keep the body origin at the feet for collision and Y sorting.
- Prefer small composed components, descriptive names and modern C# conventions. Avoid deep inheritance, global mutable state, speculative abstractions and unnecessary dependencies.
- Keep calculations independently testable. Exercise engine interactions in headless test scenes. Rebuild and run the relevant checks before reporting results. Identify any manual checks left.
- Add folders and systems only for the active milestone. Use data-driven definitions for future weapons, items, skills and enemies.
- Preserve single-player behavior first. Keep input sources replaceable for possible future co-op. Do not introduce networking in the movement prototype.

## Hybrid branch workflow

Read [the game design](Docs/GAME_DESIGN.md) and [roadmap](Docs/ROADMAP.md) before major architectural changes. Confirm the active milestone with the request. Ask before changing confirmed design decisions or introducing significant complexity.

- Inspect the checkout, Git status, Godot .NET version and SDKs before editing. Use Godot 4 .NET, desktop net8.0, C# and the existing solution. No system installs or global configuration changes without consent.
- Keep the default courtyard isolated from the retained survival scene. Share geometry where appropriate. Keep screen-relative locomotion and mouse aim independent. Use Godot primitives or local assets. Create folders only as needed.
- Keep permanent character state independent of run modifiers and unsecured rewards. Favor immutable definitions, editor-configurable Resources where useful and separate mutable instances. Keep dependencies explicit and use events for actual decoupling.
- Build with dotnet, import the project, smoke-test startup and run the README test scenes at 60 fixed ticks. Add focused tests for changes, inspect logs and report untested graphical behavior. Check the diff and include new script UIDs. Exclude generated artifacts.
- Design for hordes without assuming one navigation agent or heavyweight physics body per enemy. Measure frame times, allocations, draw calls, physics and targeting in reproducible encounters before introducing pooling, batching or spatial indexes. Avoid speculative engines and ECS rewrites. Report counts only with hardware and benchmark conditions.

The long-term goal is an original dark fantasy ARPG combining persistent builds and extraction with temporary upgrades, manual and automatic abilities, survival arenas and explorable dungeons.
