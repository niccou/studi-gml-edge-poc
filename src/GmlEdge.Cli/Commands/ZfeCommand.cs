using GmlEdge.Core.Input;
using GmlEdge.Core.Zfe;

namespace GmlEdge.Cli.Commands;

/// <summary>Command « zfe »: alerts when the truck enters the low-emission zone (EN-01, EN-02, EN-07).</summary>
public static class ZfeCommand
{
    private static readonly string[] AllowedOptions =
        ["--polygon", "--gps", "--warn-distance-m", "--delay-ms", "--quiet"];

    /// <summary>
    /// Reads the zone, then follows the truck (EN-02, FR-003, FR-018). O(N) far from the zone, O(N × V) at
    /// worst.
    /// </summary>
    /// <param name="arguments">Options of the command.</param>
    /// <param name="output">Standard output.</param>
    /// <param name="error">Error output.</param>
    /// <param name="pause">Waits for a number of milliseconds.</param>
    public static async Task<ExitCode> RunAsync(
        string[] arguments,
        TextWriter output,
        TextWriter error,
        Func<int, Task> pause)
    {
        var options = CommandLineOptions.Parse(arguments, AllowedOptions);
        var polygonPath = options.Required("--polygon");
        var gpsPath = options.Required("--gps");
        var warnDistance = options.WarnDistanceMeters;
        var reporter = new ConsoleReporter(output, error, options.IsQuiet, options.DelayMs(defaultValue: 0), pause);

        var monitor = await LoadMonitorAsync(polygonPath, warnDistance, reporter);
        return monitor is not null && (await GpsPass.RunAsync(gpsPath, monitor, reporter)).IsUsable
            ? ExitCode.Success
            : ExitCode.ZoneFailure;
    }

    /// <summary>
    /// Reads the polygon; when it is unusable, reports the cause and returns null (EN-02, EN-09, FR-018).
    /// O(V) in time and memory.
    /// </summary>
    public static async Task<ZoneMonitor?> LoadMonitorAsync(
        string path,
        double warnDistanceMeters,
        ConsoleReporter reporter)
    {
        try
        {
            await using var file = InputFile.Open(path);
            var reading = await ZoneReader.ReadAsync(file);
            if (reading.WasClosedAutomatically)
            {
                reporter.Warning($"{path} : polygone non fermé, fermé automatiquement");
            }

            return new ZoneMonitor(new Zone(reading.Vertices), warnDistanceMeters);
        }
        catch (Exception exception) when (InputFile.IsFileProblem(exception))
        {
            reporter.Error(path, exception.Message);
            return null;
        }
    }
}
