namespace GmlEdge.Cli.Commands;

/// <summary>Command « run »: both modules, one going on when the other fails (EN-02, EN-05, EN-09, FR-018).</summary>
public static class RunCommand
{
    private static readonly string[] AllowedOptions =
    [
        "--polygon", "--gps", "--input", "--output", "--warn-distance-m", "--threshold", "--window-ms",
        "--refractory-ms", "--quiet",
    ];

    /// <summary>
    /// Deletes the previous score, follows the truck, then writes the new score. The trace is read only once, so
    /// that the distance is known even without a zone (EN-02, EN-05, FR-014, FR-018). O(N) far from the zone, O(N × V) at worst.
    /// </summary>
    /// <param name="arguments">Options of the command.</param>
    /// <param name="output">Standard output.</param>
    /// <param name="error">Error output.</param>
    /// <param name="delayMs">Pause between two points; only the demo uses it.</param>
    /// <param name="pause">Waits for a number of milliseconds.</param>
    public static async Task<ExitCode> RunAsync(
        string[] arguments,
        TextWriter output,
        TextWriter error,
        int delayMs = 0,
        Func<int, Task>? pause = null)
    {
        var options = CommandLineOptions.Parse(arguments, AllowedOptions);
        var polygonPath = options.Required("--polygon");
        var gpsPath = options.Required("--gps");
        var warnDistance = options.WarnDistanceMeters;
        var reporter = new ConsoleReporter(output, error, options.IsQuiet, delayMs, pause);
        var safety = new SafetyModule(
            options.Required("--input"),
            options.RequiredOutput("--output", "--input", "--gps", "--polygon"),
            options.SafetyParameters,
            reporter);

        // Without this deletion, no new score is possible, but the zone must still be watched.
        var isPreviousScoreDeleted = safety.DeletePreviousScore();
        var monitor = await ZfeCommand.LoadMonitorAsync(polygonPath, warnDistance, reporter);
        var gps = await GpsPass.RunAsync(gpsPath, monitor, reporter);
        var isScoreWritten = isPreviousScoreDeleted && safety.Run(gps.DistanceKm);

        return (IsZoneChecked: monitor is not null && gps.IsUsable, isScoreWritten) switch
        {
            (true, true) => ExitCode.Success,
            (false, true) => ExitCode.ZoneFailure,
            (true, false) => ExitCode.SafetyFailure,
            (false, false) => ExitCode.BothFailures,
        };
    }
}
