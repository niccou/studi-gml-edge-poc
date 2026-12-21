using GmlEdge.Cli.Commands;

namespace GmlEdge.Cli;

/// <summary>Chooses the command and turns every error into a message and an exit code (EN-09, FR-016, FR-017).</summary>
public static class CliApplication
{
    private const string Commands = "zfe, safety, run, generate, demo";

    /// <summary>
    /// Runs the application (EN-09, FR-017). O(1), plus the cost of the command. The output streams are
    /// parameters so that the tests can read them.
    /// </summary>
    /// <param name="arguments">Command name, then its options.</param>
    /// <param name="output">Standard output.</param>
    /// <param name="error">Error output.</param>
    /// <param name="pause">Waits for a number of milliseconds; a real wait by default.</param>
    /// <returns>The exit code of the process.</returns>
    public static async Task<int> RunAsync(
        string[] arguments,
        TextWriter output,
        TextWriter error,
        Func<int, Task>? pause = null) =>
        (int)await GuardAsync(() => DispatchAsync(arguments, output, error, pause ?? Task.Delay), error);

    /// <summary>
    /// Runs a command; whatever happens, the user gets a clear message instead of a crash (EN-09, FR-016).
    /// O(1), plus the cost of the command.
    /// </summary>
    public static async Task<ExitCode> GuardAsync(Func<Task<ExitCode>> command, TextWriter error)
    {
        try
        {
            return await command();
        }
        catch (InvalidCommandLineException exception)
        {
            await error.WriteLineAsync($"[ERROR] {exception.Message}");
        }
        catch (Exception exception)
        {
            await error.WriteLineAsync($"[ERROR] Erreur imprévue : {exception.Message}");
        }

        return ExitCode.InvalidUsageOrUnexpectedError;
    }

    private static Task<ExitCode> DispatchAsync(
        string[] arguments,
        TextWriter output,
        TextWriter error,
        Func<int, Task> pause)
    {
        var command = arguments.FirstOrDefault()
            ?? throw new InvalidCommandLineException($"aucune commande donnée. Commandes : {Commands}");
        var options = arguments[1..];

        return command switch
        {
            "zfe" => ZfeCommand.RunAsync(options, output, error, pause),
            "safety" => SafetyCommand.RunAsync(options, output, error),
            "run" => RunCommand.RunAsync(options, output, error),
            "generate" => Task.FromResult(GenerateCommand.Run(options, output, error)),
            "demo" => DemoCommand.RunAsync(options, output, error, pause),
            _ => throw new InvalidCommandLineException($"commande inconnue : « {command} ». Commandes : {Commands}"),
        };
    }
}
