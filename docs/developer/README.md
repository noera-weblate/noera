# Developer brief

The developer owns **how the game is built**: architecture, technical conventions, tooling, and how each designed system and written piece is implemented.

Rules shared by all roles are in [docs/agents/roles.md](../agents/roles.md).

## Reads from other roles

- **designer**: the spec for any mechanic or system being implemented.
- **writer**: the shape of narrative content (how a conversation or a piece of lore is structured) when building what carries it.

## Index

- [conventions.md](conventions.md): read before writing or moving any code, or before relying on how the engine behaves. Holds only the rules the code can't show: the Godot install, upgrades, layout and feature rules, rules versus engine code, content format, translation files, pixel rendering, tests and plugins. How things are set up lives in the code itself.
- [weblate.md](weblate.md): read before using Weblate or adding a folder's first `ko.po`. Starting and stopping it, updating before review, committing and merging its PRs, adding a component, backups and Hosted Weblate.
