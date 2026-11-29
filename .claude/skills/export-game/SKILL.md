---
name: export-game
description: Export the game from an export preset and read the exported exe's version info (Product name, File description, versions). Use for an acceptance step that needs a real export, or to check the exe's Properties → Details.
---

Run, from the repo root:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .claude/skills/export-game/export-game.ps1
```

- `-Preset <name>` picks the preset in `export_presets.cfg` (default `Windows Desktop`).
- `-Debug` exports a debug build; the default is release.

The script checks the export templates for the installed engine version, exports headless to the preset's `export_path` (under `build/`, which git ignores), and prints the exe's version info. It ends by listing any tracked file the export changed: the editor rewrites `export_presets.cfg` and `project.godot` in its own order, so restore any listed file unless the change is intended.

Paste the version info into the PR as evidence. Nothing exports in CI.

If the templates are missing, ask the user to install them: an agent doesn't download them.
