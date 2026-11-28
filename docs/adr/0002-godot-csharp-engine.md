# Godot 4.7 with C# as the engine

The game is a 2D pixel-art desktop game (mouse and keyboard, Windows/Mac/Linux) mixing a document-inspection puzzle, town management and visual-novel **Scenes**, and most of its code is written by Claude agent sessions. We build it in **Godot 4.7 (.NET build), in C#**. Godot is the only option that gives pixel-perfect 2D, a full UI system for drag-and-drop documents, built-in translation and font fallbacks, and desktop export out of the box, while keeping every project, scene and resource file as diffable text that agents can read, test and build from the command line. C# over GDScript because the **Inspection** rules are a rules engine that benefits from interfaces, records and pattern matching, because `dotnet build` catches type errors before anything runs, and because game rules can live in a plain .NET library tested without the engine.

## Rules this decision brings

- **Game rules live outside the scene tree.** They go in the pure C# library `Game3.Core`, which has no Godot dependency. Godot-side code turns those rules into scenes, input and display.
- **Signals are connected in code**, never in the editor, so no behaviour hides in editor state.
- **Scene files stay mostly structural**: layout, art and node setup. Logic belongs in code.
- **Every change is checked without the editor**: `dotnet test` plus a startup check in which every feature's main scene loads without errors.
- **Plugins are allowed by category.**
  - Development-only tools (not shipped, cheap to remove) are allowed case by case.
  - Platform SDK bindings, such as Steam, are allowed when needed.
  - Runtime gameplay or architecture plugins, which shape how code or content is written, each need their own ADR.
  - Every plugin is pinned to an exact version and committed, with a usage note in `docs/developer/`.
  - NuGet libraries for `Game3.Core` follow the same test: chosen case by case, and not allowed to shape the game's architecture without an ADR.
- **Pixel text with CJK in mind.** The base resolution is 640×360, scaled up by whole numbers. Fonts are pixel fonts with CJK coverage, and all text, including documents and dialogue, sits on the same pixel layer as the art. Text is never baked into images: documents are built at runtime from data and translation keys. 640×360 rather than a smaller base resolution is so CJK characters stay readable at about 10–12 pixels tall.

## Considered Options

- **TypeScript with Phaser or Pixi, packaged with Electron or Tauri.**
  - For it: agents write TypeScript best, and its logic is easy to test.
  - Rejected because we would build pixel scaling, UI layout, translation and desktop packaging ourselves, with no visual editor.
  - Electron adds size and slower startup, and the Steam overlay has historically been unreliable with it.
  - Tauri renders through WebKit on Linux, which risks poor WebGL performance on Steam Deck.
- **LÖVE (Lua).**
  - For it: everything is code, and the interface is stable.
  - Rejected because UI, text wrapping (lines break at spaces, which CJK text doesn't use), translation, dialogue and saving would all be in-house foundation work, thousands of lines before the first **Inspection** runs.
- **Unity.** Rejected: scene and prefab files are hard to diff, work is tied to the editor, running without the editor is clunky, and the licensing has changed more than once.
- **GameMaker, Defold, MonoGame/FNA, Bevy.** Rejected: weak UI tooling, translation that is all manual work, or an immature engine for a game that is mostly UI.
- **Ren'Py.** Rejected: ideal for **Scenes**, but **Inspection** and the town would fight the engine.
- **GDScript instead of C#.**
  - For it: native to Godot, instant reloading, and most plugins are written in it.
  - Rejected because a person editing scenes and content in the editor doesn't need code to reload instantly, while agent-written code gains more from compiler checks, a stronger type system and engine-free tests.

## Consequences

- We use the .NET build of Godot. Release builds are a few dozen MB larger, and there is no web export.
- GDScript plugins are called from C# through wrappers. This is one reason runtime plugins need an ADR.
- C# tests are debugged in an IDE, not in the Godot editor.
