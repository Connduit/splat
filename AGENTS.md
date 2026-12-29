# Developing Splat

Use the existing checkout. Check Git status first, preserve unrelated edits
and keep history intact. Review relevant code on origin/main before migrating
features from DarkARPG. Work within the requested milestone.

Use conventional nullable C# with Godot 4.5.1 .NET and SDK 8. Keep script UID
sidecars, compatibility rendering and canvas scaling. Exclude generated caches.
Use portable paths and match filename case for Arch Linux and Windows.

Separate input, simulation and drawing. Prefer composition, immutable definitions,
specialized stores and direct calls. Keep gameplay single-threaded. Measure
before adding complexity. Avoid new dependencies and per-enemy callbacks.

Follow README.md for building and running the movement and crowd scenes.
Exercise changes interactively when possible. Record actual checks, limitations
and performance context. Keep design, architecture and progress documents
current. Distinguish suggestions from decisions.

After validating requested changes, automatically commit and push only the
changes for that task to the selected remote branch unless instructed otherwise.
