namespace Noera.Tests;

using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

/// <summary>
/// Proves the game still starts: the boot scene and every feature's main scene load and
/// enter the tree with no engine errors. A feature's main scene is
/// <c>features/&lt;name&gt;/&lt;Name&gt;.tscn</c>, so adding a feature adds it here.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class StartupCheck
{
    private const string BootScene = "res://shared/boot/Boot.tscn";
    private const string FeaturesDir = "res://features";

    [TestCase]
    public async Task BootAndFeatureMainScenesLoadWithoutEngineErrors()
    {
        var log = new EngineErrorLog();
        OS.AddLogger(log);
        try
        {
            foreach (var path in MainScenes())
            {
                var scene = ResourceLoader.Load<PackedScene>(path);
                AssertThat(scene).OverrideFailureMessage($"Could not load {path}").IsNotNull();

                using var runner = ISceneRunner.Load(scene!.Instantiate(), autoFree: true);
                await runner.AwaitIdleFrame();
            }
        }
        finally
        {
            OS.RemoveLogger(log);
        }

        AssertThat(log.Errors)
            .OverrideFailureMessage("Engine errors during startup:\n" + string.Join("\n", log.Errors))
            .IsEmpty();
    }

    private static IEnumerable<string> MainScenes()
    {
        yield return BootScene;

        if (!DirAccess.DirExistsAbsolute(FeaturesDir))
        {
            yield break;
        }

        // Every feature folder must have its main scene: a misnamed one fails to load
        // here instead of silently dropping the feature from the check.
        foreach (var name in DirAccess.GetDirectoriesAt(FeaturesDir))
        {
            yield return $"{FeaturesDir}/{name}/{char.ToUpperInvariant(name[0])}{name[1..]}.tscn";
        }
    }
}
