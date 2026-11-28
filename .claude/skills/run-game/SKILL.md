---
name: run-game
description: Run the game and see what the player sees: the window title and a screenshot, optionally in another locale. Use for a manual check in an acceptance list, or to confirm a visual or text change in the running game.
---

Run, from the repo root:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .claude/skills/run-game/run-game.ps1 -Language en
```

- `-Language <locale>` passes `--language`; leave it out for the OS locale. Use any non-English locale (`ja`) to see the Korean fallback.
- `-Seconds <n>` (default 3) is how long the game runs after its window appears.
- `-Screenshot <path>` names the PNG; the default is a temp file.
- `-GodotArgs` passes further Godot flags, such as `'--resolution','1920x1080'`.

The script builds `Noera.csproj`, starts the game, prints `title:` and `screenshot:`, and closes the game. Open the screenshot with Read to look at it. Debug runs add ` (DEBUG)` to the title; release exports don't.

The script captures the window itself, so it works while other windows cover the game. Godot's `--write-movie` is the wrong tool for title checks: it replaces the title with the raw project name.
