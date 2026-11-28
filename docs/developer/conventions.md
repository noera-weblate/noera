# Codebase conventions

How the codebase is laid out and checked. Why we use Godot and C# is recorded in [ADR-0002](../adr/0002-godot-csharp-engine.md); this doc does not repeat it.

## Godot install

- The engine is Godot **4.7.2, the .NET build**, installed **outside the repo**.
- Scripts and docs find it through the user-level **`GODOT`** environment variable, which points at the console executable (`Godot_v4.7.2-stable_mono_win64_console.exe`) so that command-line output shows up.
- Never hard-code an install path in the repo, and never commit the engine: sessions in git worktrees get a fresh checkout without untracked files.
- Upgrading Godot means installing the new version and repointing `GODOT`.

## Layout

`project.godot` sits at the repo root. Folders that are not part of the game (`docs/`, `src/`) contain a `.gdignore` file so the editor skips them.

```
/
├── project.godot
├── features/            # one folder per feature: scenes and Godot-side C#
│   ├── inspection/
│   ├── town/
│   └── story/
├── shared/              # infrastructure only: translation, save, input, pixel scaling, UI theme
├── content/             # game data: Applicants, documents, Inspection rules, Gigs, Scenes, translation files
├── assets/              # art, fonts, audio
├── addons/              # pinned third-party plugins (see Plugins)
├── src/
│   ├── Game3.Core/          # pure C# game rules, no Godot dependency
│   │   ├── Inspection/
│   │   ├── Town/
│   │   └── Story/
│   └── Game3.Core.Tests/    # xUnit
├── tests/               # GdUnit4Net tests (in-engine)
└── docs/
```

### Feature rules

- The top level stays **coarse**: only `inspection/`, `town/` and `story/`. Anything finer is a subfolder and can be rearranged freely.
- Adding a feature means adding a folder; removing one means deleting its folder in `features/` and in `src/Game3.Core/`.
- **Features do not reach into each other's internals.** They hand data to each other only through small, explicit types in `Game3.Core`. The main one is accepted **Workers** passing from **Inspection** to the town.
- `shared/` is for infrastructure only. Game-specific code belongs to a feature, even when two features use it. Move it deliberately when sharing is real.

### Rules versus engine

- **Game rules live in `Game3.Core`**: judging an **Applicant** against rules, the reasons for rejecting them, assigning **Workers** to **Gigs**, town calculations, save data. That library does not reference Godot.
- **Godot-side code in `features/`** turns rules into scenes, input and display. It calls into `Game3.Core`, never the other way round.
- **Signals are connected in code**, never in the editor.
- **Scene files (`.tscn`) stay structural**: node tree, layout, art. Behaviour lives in C#.

## Content

- **Applicants**, documents, **Inspection** rules and **Gigs** are **Godot custom resources**: `.tres` files based on C# classes marked `[GlobalClass]` with `[Export]` properties. They are text, checked by the engine when loaded, and editable in the inspector.
- **Resource classes live on the Godot side**, in `features/<feature>/content/` (e.g. `ApplicantData : Resource`). They inherit from Godot's `Resource`, so they can't go in `Game3.Core`. Each class is `public partial`, marked `[GlobalClass]`, and its file name matches the class name exactly.
- **They are converted to plain Core types once, when content loads.**
  - Each resource class has a `ToCore()` method that returns its `Game3.Core` counterpart (e.g. `ApplicantData.ToCore()` → `Applicant`, a record).
  - A small loader in the feature calls it, for example when a shift starts.
  - From then on, scenes and UI work only with Core objects. Rules return plain Core results (e.g. a `Verdict`) for the UI to display.
  - Data flows into Core only through `ToCore()`. Core never sees a Godot type.
- **Adding a field means adding it in both places**: the resource class and the Core type, then wiring it in `ToCore()`.
- **No player-facing text inside content or code.** Resources and scenes hold translation keys; the text lives in Godot translation files (CSV or PO) under `content/`.
- **Documents are built at runtime** from data plus templates, never drawn into images, so they can be translated.

## Pixel rendering

- Base resolution is **640×360**, scaled up by whole numbers, with nearest-neighbour filtering.
- Fonts are **pixel fonts with CJK coverage**. All text sits on the same pixel layer as the art.

## Tests and checks

Run both after every change:

- **`dotnet test`** for `Game3.Core.Tests` (xUnit). This covers the bulk of the logic. It is fast and does not need Godot. Tests build Core types directly in code and never load `.tres` files. The test project references only `Game3.Core`.
- **GdUnit4Net** for the Godot side, kept deliberately small:
  - a **startup check**: the project boots and every feature's main scene loads with no errors;
  - a **content check**: load every `.tres` under `content/`, call `ToCore()` on each, and fail on missing, mistyped or dangling data, such as a rule naming a document field that no document has;
  - a few **key flows with simulated input** per feature, for example dragging and stamping a document, or assigning a **Worker** to a **Gig**.

To confirm when the project is created: GdUnit4 v6 needs Godot 4.5 or newer (4.7.2 is fine), and its C# package lists support for .NET 8 and 9, so match it to the .NET version that Godot 4.7's C# projects target.

## Plugins

Plugins are allowed by category (ADR-0002):

| Category | Rule |
|---|---|
| Development-only tools (not shipped, cheap to remove) | Allowed case by case |
| Platform SDK bindings (e.g. Steam) | Allowed when needed |
| Runtime gameplay or architecture plugins | Needs its own ADR |

Every plugin is pinned to an exact version, committed under `addons/` (or pinned in the `.csproj` if it's a NuGet package), and listed below with a short note on how we use it. Agents use these notes rather than recalling a plugin's API from memory.

| Plugin | Version | Category | Usage note |
|---|---|---|---|
| GdUnit4Net | _pin when the project is created_ | Development-only | In-engine tests in `tests/` |

## Still open

- **Scene (dialogue) format**: decided together with the writer. Adopting Dialogue Manager or another runtime plugin would need an ADR.
- **Exact .NET target version**: decided when the Godot project is created.
- **How the C# projects connect**: by default, Godot's game `.csproj` at the root compiles every `*.cs` file below it, and `.gdignore` doesn't change that. When the project is created, exclude `src/**` from the game project and reference `Game3.Core` with a project reference instead. Also decide whether the GdUnit4Net tests in `tests/` build into the game project or a separate test project.
