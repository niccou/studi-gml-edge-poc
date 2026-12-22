namespace GmlEdge.Cli.Commands;

/// <summary>Command « safety »: counts the harsh brakings and writes the score (EN-03, EN-04, EN-05).</summary>
public static class SafetyCommand
{
    private static readonly string[] AllowedOptions =
        ["--input", "--output", "--gps", "--threshold", "--window-ms", "--refractory-ms", "--quiet"];

    /// <summary>
    /// Deletes the previous score, measures the distance if a trace is given, then runs the Safety module (EN-05,
    /// FR-014, FR-018, FR-025). O(N).
    /// </summary>
    /// <param name="arguments">Options of the command.</param>
    /// <param name="output">Standard output.</param>
    /// <param name="error">Error output.</param>
    public static async Task<ExitCode> RunAsync(string[] arguments, TextWriter output, TextWriter error)
    {
        var options = CommandLineOptions.Parse(arguments, AllowedOptions);
        var gpsPath = options.Optional("--gps");
        var reporter = new ConsoleReporter(output, error, options.IsQuiet);
        var module = new SafetyModule(
            options.Required("--input"),
            options.RequiredOutput("--output", "--input", "--gps"),
            options.SafetyParameters,
            reporter);

        if (!module.DeletePreviousScore())
        {
            return ExitCode.SafetyFailure;
        }

        var gps = gpsPath is null
            ? new GpsPassResult(IsUsable: true, DistanceKm: null)
            : await GpsPass.RunAsync(gpsPath, monitor: null, reporter);

        var isScoreWritten = module.Run(gps.DistanceKm);
        return isScoreWritten && gps.IsUsable ? ExitCode.Success : ExitCode.SafetyFailure;
    }
}
