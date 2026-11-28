# Codebase conventions

How the codebase is laid out and checked. Why we use Godot and C# is recorded in [ADR-0002](../adr/0002-godot-csharp-engine.md); this doc does not repeat it.

## Godot install

- The engine is Godot **4.7.2, the .NET build**, installed **outside the repo**.
- Scripts, tests and docs find it through the user-level **`GODOT_BIN`** environment variable, which points at the console executable (`Godot_v4.7.2-stable_mono_win64_console.exe`) so that command-line output shows up. The name is GdUnit4Net's: its test adapter reads `GODOT_BIN` and has no fallback, so we use one variable for everything.
- Never hard-code an install path in the repo, and never commit the engine: sessions in git worktrees get a fresh checkout without untracked files.
- Upgrading Godot means installing the new version and repointing `GODOT_BIN`.

## .NET version

- Every C# project targets **`net10.0`** (the LTS release, supported until November 2028). The language version stays at the framework default (C# 14).
- **Set in the root `Directory.Build.props`**, shared by every project, and **repeated as a literal in each Godot `.csproj`** (the game and `Noera.Tests`). The Godot editor ignores `Directory.Build.props`: when a Godot `.csproj` has no literal `TargetFramework` (a missing one, or one like `$(SomeProperty)`), the editor writes `net8.0` into it, keeps a `.csproj.old`, and the build fails against `Noera.Core`. Checked with Godot 4.7.2 in November 2026. `Noera.Core` does not target lower. A mismatch shows up as build error NU1201.
- **SDK pinned in `global.json`**: version `10.0.100` with `rollForward: latestFeature`, so any 10.0 SDK builds the project and SDK 11 never does. CI installs the latest 10.0 SDK.
- **Why not the Godot default**: Godot 4.7's project template targets `net8.0`, which went out of support in November 2026. Godot treats that value as a minimum and leaves higher targets alone. GdUnit4Net and xUnit both support net10.0.
- **When the Godot project is created**:
  - Change the generated game `.csproj` to `net10.0`, and delete the template's `net9.0` line conditioned on Android: we ship desktop only (ADR-0002).
  - Do one Windows export from the editor (it needs export templates installed). Building, running, `dotnet test` and an `ExportRelease` publish were already checked on a throwaway scaffold; a real export was not. Fall back to `net8.0` only for a real blocker, and record the reason here.
- **Upgrading** happens only as its own change recorded here, never as a drive-by bump in a feature PR. Triggers:
  - Godot's template moves to a newer framework;
  - our framework approaches end of support;
  - a library or language feature we need requires it.

## Layout

`project.godot` sits at the repo root. Folders that are not part of the game (`docs/`, `src/`, `tests/`) contain a `.gdignore` file so the editor skips them.

```
/
├── project.godot
├── Noera.csproj         # the game project (Godot.NET.Sdk)
├── Noera.sln            # every C# project
├── Directory.Build.props
├── Directory.Packages.props
├── global.json
├── features/            # one folder per feature: scenes and Godot-side C#
│   ├── inspection/
│   ├── town/
│   └── story/
├── shared/              # infrastructure only: translation, save, input, pixel scaling, UI theme
├── content/             # game data: Applicants, documents, Inspection rules, Gigs, Scenes, translation files
├── assets/              # art, fonts, audio
├── addons/              # pinned third-party plugins (see Plugins)
├── src/
│   ├── Noera.Core/          # pure C# game rules, no Godot dependency
│   │   ├── Inspection/
│   │   ├── Town/
│   │   └── Story/
│   └── Noera.Core.Tests/    # xUnit
├── tests/
│   └── Noera.Tests/         # GdUnit4Net tests (in-engine): its own Godot project
└── docs/
```

### Feature rules

- The top level stays **coarse**: only `inspection/`, `town/` and `story/`. Anything finer is a subfolder and can be rearranged freely.
- Adding a feature means adding a folder; removing one means deleting its folder in `features/` and in `src/Noera.Core/`.
- **Features do not reach into each other's internals.** They hand data to each other only through small, explicit types in `Noera.Core`. The main one is accepted **Workers** passing from **Inspection** to the town.
- `shared/` is for infrastructure only. Game-specific code belongs to a feature, even when two features use it. Move it deliberately when sharing is real.

### Rules versus engine

- **Game rules live in `Noera.Core`**: judging an **Applicant** against rules, the reasons for rejecting them, assigning **Workers** to **Gigs**, town calculations, save data. That library does not reference Godot.
- **Godot-side code in `features/`** turns rules into scenes, input and display. It calls into `Noera.Core`, never the other way round.
- **Signals are connected in code**, never in the editor.
- **Scene files (`.tscn`) stay structural**: node tree, layout, art. Behaviour lives in C#.

## C# projects

Four projects, all listed in `Noera.sln`:

| Project | SDK | References | Purpose |
|---|---|---|---|
| `Noera.csproj` (root) | `Godot.NET.Sdk` | `Noera.Core` | The game: `features/`, `shared/`, resource classes |
| `src/Noera.Core` | `Microsoft.NET.Sdk` | nothing | Game rules |
| `src/Noera.Core.Tests` | `Microsoft.NET.Sdk` | `Noera.Core` | xUnit tests |
| `tests/Noera.Tests` | `Godot.NET.Sdk` | `Noera.csproj` | GdUnit4Net tests in the engine |

- **References only point down this table**: tests → game → Core. Nothing references a test project, and Core references no project.
- **The compiler enforces "Core never sees a Godot type"**: `Noera.Core` uses the plain .NET SDK with no GodotSharp package, so `using Godot;` there fails to build. No analyzer is needed.
- **The game project excludes the other projects' folders.** A `.csproj` compiles every `*.cs` file below it, and `.gdignore` doesn't change that. So `Noera.csproj` has `<Compile Remove="src/**" />` and `<Compile Remove="tests/**" />`, and gets `Noera.Core` through a `<ProjectReference>`. Without the exclusion, Core types are compiled twice. That raises warning CS0436, which our warnings-as-errors setting turns into a build failure.
- **Godot node, resource and `[GlobalClass]` types live only in `Noera.csproj`.** Godot finds scripts only in the main game assembly.
- **GdUnit4Net tests are a separate Godot project**, so tests and test packages never reach the game export.
  - `tests/Noera.Tests/` has its own `project.godot` (`project/assembly_name="Noera.Tests"`, `project/solution_directory="../../"`) and a `.runsettings` file (`MaxCpuCount` 1, `--headless --audio-driver Dummy`).
  - Its `.csproj` sets `<TestFramework>GdUnit4</TestFramework>`, `<CopyLocalLockFileAssemblies>true</CopyLocalLockFileAssemblies>` and `<RunSettingsFilePath>$(MSBuildProjectDirectory)/.runsettings</RunSettingsFilePath>`, and references `../../Noera.csproj`.
  - Before a run, GdUnit4Net mounts the game project into the test project's `res://`, so tests load game scenes by their usual paths (`res://features/...`).
  - This relies on `gdUnit4.api` 5.1.0-rc7, still a prerelease. Its guide is `Api/doc/multi-project.md` in the gdUnit4Net repository.
  - Limits: a test file at the same `res://` path as a game file hides it; restart-only project settings come from the test project's `project.godot`; the game's GDExtensions are not loaded.
- **One solution, `Noera.sln`**, holds every project, so a bare `dotnet build` or `dotnet test` at the root covers them all. Keep the `.sln` format that Godot writes; don't convert to `.slnx` (Godot errors when two solutions contain the game project).
- **Never use the editor's "Create C# solution" action** once these files exist: per Godot's source, it overwrites the game `.csproj` (after a confirmation dialog). Not checked on the scaffold.
- **Shared build settings live in `Directory.Build.props`**, for every project: `TargetFramework` (see .NET version), `<Nullable>enable</Nullable>`, `<ImplicitUsings>enable</ImplicitUsings>` and `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>`. If Godot's generated code ever raises a warning, suppress that warning ID alone, with a comment saying why.
- **Package versions live in `Directory.Packages.props`** (central package management). A `<PackageReference>` in a `.csproj` carries no version. Godot.NET.Sdk works with this unchanged.
- **`Noera.Core.Tests` uses xUnit v3**: packages `xunit.v3`, `xunit.runner.visualstudio` and `Microsoft.NET.Test.Sdk`, with `<OutputType>Exe</OutputType>`. On the scaffold, versions 3.1.0, 3.1.4 and 17.14.1 worked; pin the then-current releases when the project is created.
- **Git ignores** `.godot/`, `bin/`, `obj/` and `tests/Noera.Tests/gdunit4_testadapter_v5/` (GdUnit4Net writes its test runner there on each run).

## Content

- **Applicants**, documents, **Inspection** rules and **Gigs** are **Godot custom resources**: `.tres` files based on C# classes marked `[GlobalClass]` with `[Export]` properties. They are text, checked by the engine when loaded, and editable in the inspector.
- **Resource classes live on the Godot side**, in `features/<feature>/content/` (e.g. `ApplicantData : Resource`). They inherit from Godot's `Resource`, so they can't go in `Noera.Core`. Each class is `public partial`, marked `[GlobalClass]`, and its file name matches the class name exactly.
- **They are converted to plain Core types once, when content loads.**
  - Each resource class has a `ToCore()` method that returns its `Noera.Core` counterpart (e.g. `ApplicantData.ToCore()` → `Applicant`, a record).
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

Run **`dotnet test`** at the repo root after every change. It builds every project and runs both test projects. The in-engine suites need `GODOT_BIN` set.

- **`Noera.Core.Tests`** (xUnit) covers the bulk of the logic. It is fast and does not need Godot. Tests build Core types directly in code and never load `.tres` files. The test project references only `Noera.Core`.
- **`Noera.Tests`** (GdUnit4Net) covers the Godot side and is kept deliberately small. Suites that need the engine are marked `[RequireGodotRuntime]`.
  - a **startup check**: the project boots and every feature's main scene loads with no errors;
  - a **content check**: load every `.tres` under `content/`, call `ToCore()` on each, and fail on missing, mistyped or dangling data, such as a rule naming a document field that no document has;
  - a few **key flows with simulated input** per feature, for example dragging and stamping a document, or assigning a **Worker** to a **Gig**.

GdUnit4Net (as of November 2026): `gdUnit4.test.adapter` 3.2.0 ships net8.0 and net10.0 builds and requires Godot 4.7. We need `gdUnit4.api` 5.1.0-rc7 for the separate test project. Since adapter 3.1.0, `Microsoft.NET.Test.Sdk` is no longer pulled in for you, so add it to the test project.

## Plugins

Plugins are allowed by category (ADR-0002):

| Category | Rule |
|---|---|
| Development-only tools (not shipped, cheap to remove) | Allowed case by case |
| Platform SDK bindings (e.g. Steam) | Allowed when needed |
| Runtime gameplay or architecture plugins | Needs its own ADR |

Every plugin is pinned to an exact version, committed under `addons/` (or pinned in `Directory.Packages.props` if it's a NuGet package), and listed below with a short note on how we use it. Agents use these notes rather than recalling a plugin's API from memory.

| Plugin | Version | Category | Usage note |
|---|---|---|---|
| GdUnit4Net | `gdUnit4.api` 5.1.0-rc7, `gdUnit4.test.adapter` 3.2.0 | Development-only | In-engine tests in the separate `tests/Noera.Tests` project (see C# projects) |

## Still open

- **Scene (dialogue) format**: decided together with the writer. Adopting Dialogue Manager or another runtime plugin would need an ADR.
