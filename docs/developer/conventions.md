# Codebase conventions

**Standing rule: this doc holds only rules the code can't show.** How something is set up lives in the code, with a comment where it is surprising. Don't add setup steps, file contents or version numbers here.

Why we use Godot and C# is recorded in [ADR-0002](../adr/0002-godot-csharp-engine.md); this doc does not repeat it.

## Godot install

- The engine is the Godot .NET build, installed **outside the repo**. Its version is the one in the `Godot.NET.Sdk/…` attribute of [Noera.csproj](../../Noera.csproj).
- Scripts, tests and docs find it through the user-level **`GODOT_BIN`** environment variable, which points at the console executable (`…_mono_win64_console.exe`) so that command-line output shows up. The name is GdUnit4Net's: its test adapter reads `GODOT_BIN` and has no fallback, so we use one variable for everything.
- **Engine behaviour is read in the engine source**, a checkout of the matching `-stable` tag that the user-level **`GODOT_SRC`** variable points at. Run an in-engine probe only to confirm what the source says, and cite the source file when a doc or ADR relies on the behaviour.
- If `GODOT_BIN` or `GODOT_SRC` is empty in your shell, or GdUnit4 reports `GODOT_BIN` as unset, the shell started before the variable existed. Read it from the user environment (`[Environment]::GetEnvironmentVariable('GODOT_SRC','User')` in PowerShell) and pass it on, for example to `dotnet test`.
- Never hard-code an install path in the repo, and never commit the engine: sessions in git worktrees get a fresh checkout without untracked files.

## Upgrades

Upgrading .NET or Godot happens only as its own change, never as a drive-by bump in a feature PR. Triggers:

- Godot's project template moves to a newer framework;
- our framework approaches end of support;
- a library or language feature we need requires it.

Upgrading Godot means installing the new version, repointing `GODOT_BIN`, checking out the new tag's source for `GODOT_SRC`, and updating the version and checksum in the CI workflow along with the SDK attribute in both Godot project files.

## Never use "Create C# solution"

Never use the editor's **"Create C# solution"** action. Per Godot's source, it overwrites the game `.csproj` (after a confirmation dialog). The project and solution files are written by hand.

## Layout rules

### Features

- A feature is a folder in `features/` (scenes and Godot-side C#) and, when it has rules, one in `src/Noera.Core/`. The top level stays **coarse**: `inspection/`, `town/`, `story/`. Anything finer is a subfolder and can be rearranged freely. A folder appears with its first file; don't commit empty folders or `.gitkeep` stubs.
- **A feature's main scene is `features/<name>/<Name>.tscn`** (the folder name with its first letter capitalised), e.g. `features/inspection/Inspection.tscn`. The startup check loads it for every folder in `features/`, so adding a feature adds it to the check, and a feature folder without its main scene fails.
- **Features do not reach into each other's internals.** They hand data to each other only through small, explicit types in `Noera.Core`. The main one is accepted **Workers** passing from **Inspection** to the town.
- `shared/` is for infrastructure only (translation, save, input, pixel scaling, UI theme, boot). Game-specific code belongs to a feature, even when two features use it. Move it deliberately when sharing is real.

### Rules versus engine

- **Game rules live in `Noera.Core`**: judging an **Applicant** against rules, the reasons for rejecting them, assigning **Workers** to **Gigs**, town calculations, save data. That library does not reference Godot, and the compiler enforces it.
- **Godot-side code in `features/`** turns rules into scenes, input and display. It calls into `Noera.Core`, never the other way round.
- **Project references only point down**: tests → game → `Noera.Core`. Nothing references a test project, and `Noera.Core` references no project.
- **Godot node, resource and `[GlobalClass]` types live only in the game project.** Godot finds scripts only in the main game assembly.
- **Signals are connected in code**, never in the editor.
- **Scene files (`.tscn`) stay structural**: node tree, layout, art. Behaviour lives in C#.

## Content

- **Applicants**, documents, **Inspection** rules and **Gigs** are **Godot custom resources**: `.tres` files based on C# classes marked `[GlobalClass]` with `[Export]` properties.
- **Resource classes live on the Godot side**, in `features/<feature>/content/` (e.g. `ApplicantData : Resource`). Each class is `public partial`, marked `[GlobalClass]`, and its file name matches the class name exactly.
- **They are converted to plain Core types once, when content loads.**
  - Each resource class has a `ToCore()` method that returns its `Noera.Core` counterpart (e.g. `ApplicantData.ToCore()` → `Applicant`, a record).
  - A small loader in the feature calls it, for example when a shift starts.
  - From then on, scenes and UI work only with Core objects. Rules return plain Core results (e.g. a `Verdict`) for the UI to display.
  - Data flows into Core only through `ToCore()`. Core never sees a Godot type.
- **Adding a field means adding it in both places**: the resource class and the Core type, then wiring it in `ToCore()`.
- **No player-facing text inside content or code.** Resources and scenes hold translation keys; the text lives in translation files (see below).
- **Documents are built at runtime** from data plus templates, never drawn into images, so they can be translated.

## Translation

Translations are monolingual gettext PO files with Korean as the source ([ADR-0004](../adr/0004-monolingual-po-with-korean-source.md)).

- **File location**: each feature's `content/` folder holds its `ko.po`, `en.po` and so on. Text that belongs to no feature goes under `shared/` in the same way.
- **Keys** are lowercase ASCII, separated by dots, starting with the folder name: the feature name, or `shared` (e.g. `inspection.stamp.approve`). Each named thing in the story uses the romanized spelling the writer records (e.g. `story.harin.greeting`).
- **Korean is edited only in the repo**, never in Weblate.
- **The game's name is the key `shared.title`**: Godot translates the project name for the window title. Never put a literal name back in the project name. The custom user directory pins the save folder to the codename (`%APPDATA%\Noera`), because Godot names that folder after the raw project name.
- **The Windows exe's Product name and File description are the English title in every locale**, as the Windows Desktop export preset sets them. Programs in Korea commonly carry an English name outside the program, and the exe holds only one string per field.
- **A translated line goes in non-fuzzy only once the user has reviewed it** in chat, a PR or Weblate. This holds in any language, whoever wrote the line. Until then it is committed with `#, fuzzy` ([ADR-0004](../adr/0004-monolingual-po-with-korean-source.md)). English the user writes in chat counts as reviewed, and so does English a `ready-*` issue marks as the user's wording. Any other English an agent drafts is unreviewed until the user reviews it.
- **Translator notes are `#.` comments, and never contain the word "fuzzy"**: Godot skips the entry after any comment that contains it.
- **Every PO file is registered by hand** in the project's translation list (`internationalization/locale/translations` in `project.godot`). An unregistered file is silently ignored.
- **Each folder's first `ko.po` also gets a Weblate component**: see [weblate.md](weblate.md).

## Pixel rendering

- The game is drawn at a base resolution of **640×360**, scaled up by whole numbers, with nearest-neighbour filtering. Non-16:9 screens get black bars, never stretching.
- Fonts are **pixel fonts with CJK coverage**. All text sits on the same pixel layer as the art, which is why the stretch mode is `viewport` and not `canvas_items` (that one draws text at full resolution).

## Tests and checks

Run **`dotnet test`** at the repo root after every change. It builds every project and runs both test projects. The in-engine suite needs `GODOT_BIN` set. CI runs the same command on every pull request.

CI also runs **`dotnet format Noera.sln --verify-no-changes`**, which fails on C# whitespace that differs from `.editorconfig`. Run `dotnet format Noera.sln` to fix it. It doesn't check line length.

- **`Noera.Core.Tests`** (xUnit) covers the bulk of the logic. It is fast and does not need Godot. Tests build Core types directly in code and never load `.tres` files.
- **`Noera.Tests`** (GdUnit4Net) covers the Godot side and is kept deliberately small. Suites that need the engine are marked `[RequireGodotRuntime]`. It is a separate Godot project, so tests never reach the game export; GdUnit4Net mounts the game into its `res://`, so tests load game scenes by their usual paths.
  - The **startup check** loads the boot scene and every feature's main scene, and fails on any engine error.
  - A **content check** arrives with the first `.tres` file: load every `.tres` under `content/`, call `ToCore()` on each, and fail on missing, mistyped or dangling data, such as a rule naming a document field that no document has.
  - The **translation check**, a suite next to the startup check, fails when:
    - a PO file isn't registered, or a registered path doesn't exist;
    - a key that is in a file, in a non-fuzzy entry, is missing from what Godot actually loads (Godot skips fuzzy entries);
    - a key isn't valid or doesn't start with the name of its folder;
    - a key has no non-empty Korean entry in `ko.po` (empty and fuzzy English entries are allowed);
    - a fuzzy or empty `en.po` entry doesn't return its Korean text through Godot's fallback;
    - the fallback locale isn't `ko`;
    - the project name isn't a valid key with a non-empty Korean entry, or doesn't translate to the Korean title under `ko` and the English title under `en_US`;
    - the game has no Windows Desktop export preset, or the preset's Product name or File description differs from what `shared.title` translates to under `en_US`.

    It reads the game's `project.godot` and `export_presets.cfg` from disk: the test project runs under its own project settings, so the game's translation list and name aren't applied there. Godot reads the fallback locale only at startup, so the test project's `project.godot` sets it to the game's value, and the check fails when the two differ.
  - A few **key flows with simulated input** per feature, for example dragging and stamping a document, or assigning a **Worker** to a **Gig**.
  - Limits of the mounted game: a test file at the same `res://` path as a game file hides it; restart-only project settings come from the test project's `project.godot`; the game's GDExtensions are not loaded.

## Plugins

Plugins are allowed by category (ADR-0002):

| Category | Rule |
|---|---|
| Development-only tools (not shipped, cheap to remove) | Allowed case by case |
| Platform SDK bindings (e.g. Steam) | Allowed when needed |
| Runtime gameplay or architecture plugins | Needs its own ADR |

Every plugin is pinned to an exact version, committed under `addons/` (or pinned in [Directory.Packages.props](../../Directory.Packages.props) if it's a NuGet package), and listed below with a short note on how we use it. Agents use these notes rather than recalling a plugin's API from memory.

| Plugin | Category | Usage note |
|---|---|---|
| GdUnit4Net | Development-only | In-engine tests in `tests/Noera.Tests`. Write suites with `[TestSuite]` and `[TestCase]`, assert with `using static GdUnit4.Assertions;`, and drive scenes with `ISceneRunner`. |

## Still open

- **Scene (dialogue) format**: decided together with the writer. Adopting Dialogue Manager or another runtime plugin would need an ADR.
