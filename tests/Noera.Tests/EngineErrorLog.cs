namespace Noera.Tests;

using System.Collections.Concurrent;
using Godot;
using Godot.Collections;

/// <summary>Collects every engine error printed while it is registered.</summary>
public sealed partial class EngineErrorLog : Logger
{
    private readonly ConcurrentQueue<string> errors = new();

    public IReadOnlyCollection<string> Errors => errors.ToArray();

    // Godot may call loggers from any thread, hence the concurrent queue.
    public override void _LogError(
        string function,
        string file,
        int line,
        string code,
        string rationale,
        bool editorNotify,
        int errorType,
        Array<ScriptBacktrace> scriptBacktraces)
    {
        if ((ErrorType)errorType == ErrorType.Warning)
        {
            return;
        }

        var message = string.IsNullOrEmpty(rationale) ? code : rationale;
        errors.Enqueue($"{file}:{line} {message}");
    }
}
