namespace Noera.Tests;

using System.Text.RegularExpressions;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

/// <summary>
/// Proves the game's PO files follow the translation conventions and that Godot turns them into
/// the text a player sees, including the window title and the Windows exe's program name.
/// </summary>
/// <remarks>
/// <para>
/// The game's <c>project.godot</c> and <c>export_presets.cfg</c> are read from disk: this test
/// project runs under its own project settings, so the game's translation list, fallback locale
/// and name aren't applied here. Runtime <c>ProjectSettings</c> can't stand in for them either.
/// </para>
/// <para>
/// Godot reads the fallback locale once, at startup, from this test project's
/// <c>project.godot</c>. That file therefore pins <c>internationalization/locale/fallback</c> to the
/// game's value, so translating here falls back the way the game does. The check fails when the
/// two disagree. The note lives here because the editor drops comments from <c>project.godot</c>.
/// </para>
/// </remarks>
[TestSuite]
[RequireGodotRuntime]
public class TranslationCheck
{
    private const string KoreanTitle = "노에라 인력 사무소";
    private const string EnglishTitle = "Noera: Labour Agency";
    private const string TitleKey = "shared.title";

    [TestCase]
    public void TranslationFilesFollowTheConventions()
    {
        var game = GameTranslations.Load();
        var problems = new List<string>(game.Problems);

        if (game.Fallback != "ko")
        {
            problems.Add($"The game's fallback locale is '{game.Fallback}', not 'ko'.");
        }

        if (game.TestProjectFallback != game.Fallback)
        {
            problems.Add(
                $"tests/Noera.Tests/project.godot sets the fallback locale to '{game.TestProjectFallback}', " +
                $"but the game sets '{game.Fallback}'. Keep them equal so the check falls back like the game.");
        }

        foreach (var path in game.Registered.Where(path => !game.ExistsOnDisk(path)))
        {
            problems.Add($"{path} is registered but doesn't exist.");
        }

        foreach (var file in game.Files.Where(file => !game.Registered.Contains(file.Path)))
        {
            problems.Add($"{file.Path} isn't registered in the game's translation list.");
        }

        foreach (var file in game.Files)
        {
            foreach (var entry in file.Entries)
            {
                if (!IsValidKey(entry.Key) || !entry.Key.StartsWith(file.Folder + ".", StringComparison.Ordinal))
                {
                    problems.Add(
                        $"{file.Path}:{entry.Line} key '{entry.Key}' isn't a valid key starting with '{file.Folder}.'.");
                }

                if (file.Loaded is not null && !entry.IsFuzzy && !file.Loaded.GetMessageList().Contains(entry.Key))
                {
                    problems.Add(
                        $"{file.Path}:{entry.Line} key '{entry.Key}' isn't fuzzy but Godot didn't load it " +
                        "(a comment containing \"fuzzy\" makes Godot skip it).");
                }

                if (!game.TryGetKoreanText(file.Folder, entry.Key, out _))
                {
                    problems.Add($"{file.Path}:{entry.Line} key '{entry.Key}' has no non-empty Korean entry in ko.po.");
                }
            }
        }

        using (var domain = new CheckDomain(game))
        {
            foreach (var file in game.Files.Where(file => file.Language == "en"))
            {
                foreach (var entry in file.Entries.Where(entry => entry.IsFuzzy || entry.Text.Length == 0))
                {
                    if (game.TryGetKoreanText(file.Folder, entry.Key, out var korean)
                        && domain.Translate(entry.Key, "en") != korean)
                    {
                        problems.Add(
                            $"{file.Path}:{entry.Line} key '{entry.Key}' is fuzzy or empty but doesn't fall back to its Korean text.");
                    }
                }
            }
        }

        AssertThat(problems)
            .OverrideFailureMessage("Translation problems:\n" + string.Join("\n", problems))
            .IsEmpty();
    }

    [TestCase]
    public void ProjectNameIsTheTranslatedTitle()
    {
        var game = GameTranslations.Load();
        var problems = new List<string>();

        var folder = game.ProjectName.Split('.')[0];
        if (!IsValidKey(game.ProjectName) || !game.TryGetKoreanText(folder, game.ProjectName, out _))
        {
            problems.Add($"The project name '{game.ProjectName}' isn't a valid key with a non-empty Korean entry.");
        }

        using (var domain = new CheckDomain(game))
        {
            var korean = domain.Translate(game.ProjectName, "ko");
            if (korean != KoreanTitle)
            {
                problems.Add($"Under 'ko' the project name reads '{korean}', not '{KoreanTitle}'.");
            }

            var english = domain.Translate(game.ProjectName, "en_US");
            if (english != EnglishTitle)
            {
                problems.Add($"Under 'en_US' the project name reads '{english}', not '{EnglishTitle}'.");
            }
        }

        AssertThat(problems)
            .OverrideFailureMessage("Title problems:\n" + string.Join("\n", problems))
            .IsEmpty();
    }

    [TestCase]
    public void WindowsExeIsNamedTheEnglishTitle()
    {
        var game = GameTranslations.Load();
        var problems = new List<string>();

        string expected;
        using (var domain = new CheckDomain(game))
        {
            expected = domain.Translate(TitleKey, "en_US");
        }

        var presets = game.WindowsPresets();
        if (presets.Count == 0)
        {
            problems.Add("export_presets.cfg has no Windows Desktop preset.");
        }

        foreach (var preset in presets)
        {
            var fields = new[] { ("Product name", preset.ProductName), ("File description", preset.FileDescription) };
            foreach (var (field, value) in fields)
            {
                if (value != expected)
                {
                    problems.Add(
                        $"The Windows Desktop preset '{preset.Name}' sets {field} to '{value}', " +
                        $"not '{expected}' ('{TitleKey}' under 'en_US').");
                }
            }
        }

        AssertThat(problems)
            .OverrideFailureMessage("Windows exe name problems:\n" + string.Join("\n", problems))
            .IsEmpty();
    }

    private static bool IsValidKey(string key) => Regex.IsMatch(key, @"^[a-z0-9_]+(\.[a-z0-9_]+)+$");

    /// <summary>A translation domain of its own holding the game's registered translations.</summary>
    private sealed class CheckDomain : IDisposable
    {
        private static readonly StringName Name = "noera_translation_check";
        private readonly TranslationDomain domain;

        public CheckDomain(GameTranslations game)
        {
            domain = TranslationServer.GetOrAddDomain(Name);
            foreach (var translation in game.RegisteredTranslations())
            {
                domain.AddTranslation(translation);
            }
        }

        public string Translate(string key, string locale)
        {
            domain.SetLocaleOverride(locale);
            return domain.Translate(key);
        }

        public void Dispose() => TranslationServer.RemoveDomain(Name);
    }

    private sealed record TranslationFile(
        string Path,
        string Folder,
        string Language,
        IReadOnlyList<PoEntry> Entries,
        Translation? Loaded);

    /// <summary>The strings Godot's Windows exporter writes into the exe's version resource.</summary>
    private sealed record WindowsPreset(string Name, string ProductName, string FileDescription);

    /// <summary>
    /// The game's translation settings and PO files, as on disk and as Godot loads them, and the
    /// export presets that carry its title.
    /// </summary>
    private sealed class GameTranslations
    {
        private const string ResPrefix = "res://";

        private GameTranslations(string root) => Root = root;

        public string Root { get; }

        /// <summary>The project name: a translation key, which Godot translates for the window title.</summary>
        public string ProjectName { get; private set; } = string.Empty;

        public string Fallback { get; private set; } = string.Empty;

        public string TestProjectFallback { get; private set; } = string.Empty;

        public HashSet<string> Registered { get; } = [];

        public List<TranslationFile> Files { get; } = [];

        public List<string> Problems { get; } = [];

        public static GameTranslations Load()
        {
            // This test project sits two levels below the game, as its solution_directory says.
            var testRoot = ProjectSettings.GlobalizePath(ResPrefix);
            var game = new GameTranslations(System.IO.Path.GetFullPath(System.IO.Path.Combine(testRoot, "..", "..")));

            var settings = ReadSettings(System.IO.Path.Combine(game.Root, "project.godot"));
            game.ProjectName = (string)settings.GetValue("application", "config/name", string.Empty);
            game.Fallback = (string)settings.GetValue("internationalization", "locale/fallback", string.Empty);
            game.Registered.UnionWith(
                (string[])settings.GetValue("internationalization", "locale/translations", Array.Empty<string>()));
            game.TestProjectFallback = (string)ReadSettings(System.IO.Path.Combine(testRoot, "project.godot"))
                .GetValue("internationalization", "locale/fallback", string.Empty);

            foreach (var file in PoFilesUnder(game.Root))
            {
                game.Files.Add(game.ReadFile(file));
            }

            return game;
        }

        /// <summary>What the game loads at runtime: the registered files Godot could load.</summary>
        public IEnumerable<Translation> RegisteredTranslations() =>
            Files.Where(file => Registered.Contains(file.Path)).Select(file => file.Loaded).OfType<Translation>();

        public bool ExistsOnDisk(string resPath) =>
            resPath.StartsWith(ResPrefix, StringComparison.Ordinal) && File.Exists(ToDisk(resPath));

        /// <summary>The non-empty, non-fuzzy text of <paramref name="key"/> in the folder's <c>ko.po</c>.</summary>
        public bool TryGetKoreanText(string folder, string key, out string text)
        {
            var entry = Files
                .Where(file => file.Folder == folder && file.Language == "ko")
                .SelectMany(file => file.Entries)
                .FirstOrDefault(entry => entry.Key == key && !entry.IsFuzzy && entry.Text.Length > 0);
            text = entry?.Text ?? string.Empty;
            return entry is not null;
        }

        /// <summary>Every preset in the game's <c>export_presets.cfg</c> that exports for Windows.</summary>
        public List<WindowsPreset> WindowsPresets()
        {
            var path = System.IO.Path.Combine(Root, "export_presets.cfg");
            if (!File.Exists(path))
            {
                return [];
            }

            var presets = ReadSettings(path);
            return presets.GetSections()
                .Where(section => Regex.IsMatch(section, @"^preset\.\d+$"))
                .Where(section => (string)presets.GetValue(section, "platform", string.Empty) == "Windows Desktop")
                .Select(section =>
                {
                    var options = section + ".options";
                    return new WindowsPreset(
                        (string)presets.GetValue(section, "name", string.Empty),
                        (string)presets.GetValue(options, "application/product_name", string.Empty),
                        (string)presets.GetValue(options, "application/file_description", string.Empty));
                })
                .ToList();
        }

        private static ConfigFile ReadSettings(string path)
        {
            var settings = new ConfigFile();
            var error = settings.Load(path);
            if (error != Error.Ok)
            {
                throw new InvalidOperationException($"Could not read {path}: {error}");
            }

            return settings;
        }

        // Only what Godot sees: dot-folders and folders with a .gdignore are invisible to it.
        private static IEnumerable<string> PoFilesUnder(string dir)
        {
            foreach (var file in Directory.EnumerateFiles(dir, "*.po"))
            {
                yield return file;
            }

            foreach (var sub in Directory.EnumerateDirectories(dir))
            {
                if (System.IO.Path.GetFileName(sub).StartsWith('.') || File.Exists(System.IO.Path.Combine(sub, ".gdignore")))
                {
                    continue;
                }

                foreach (var file in PoFilesUnder(sub))
                {
                    yield return file;
                }
            }
        }

        private TranslationFile ReadFile(string diskPath)
        {
            var path = ResPrefix + System.IO.Path.GetRelativePath(Root, diskPath).Replace('\\', '/');
            var language = System.IO.Path.GetFileNameWithoutExtension(diskPath);

            // A PO file lives in <folder>/content/, and its keys start with <folder>.
            var contentDir = System.IO.Path.GetDirectoryName(diskPath)!;
            var folder = System.IO.Path.GetFileName(System.IO.Path.GetDirectoryName(contentDir)) ?? string.Empty;
            if (System.IO.Path.GetFileName(contentDir) != "content")
            {
                Problems.Add($"{path} isn't in a content/ folder.");
            }

            IReadOnlyList<PoEntry> entries = [];
            try
            {
                entries = PoFile.Parse(File.ReadAllText(diskPath));
            }
            catch (FormatException e)
            {
                Problems.Add($"{path}: {e.Message}");
            }

            var log = new EngineErrorLog();
            OS.AddLogger(log);
            Translation? loaded;
            try
            {
                loaded = ResourceLoader.Load<Translation>(path, cacheMode: ResourceLoader.CacheMode.Ignore);
            }
            finally
            {
                OS.RemoveLogger(log);
            }

            Problems.AddRange(log.Errors.Select(error => $"{path}: {error}"));
            if (loaded is null)
            {
                Problems.Add($"Godot could not load {path}.");
            }
            else if (loaded.Locale != language)
            {
                Problems.Add($"{path} declares locale '{loaded.Locale}', but its file name says '{language}'.");
            }

            return new TranslationFile(path, folder, language, entries, loaded);
        }

        private string ToDisk(string resPath) => System.IO.Path.Combine(Root, resPath[ResPrefix.Length..]);
    }
}
