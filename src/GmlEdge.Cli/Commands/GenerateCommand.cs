using GmlEdge.Core.Generation;

namespace GmlEdge.Cli.Commands;

/// <summary>Command « generate »: large files whose expected results are known (EN-08, EN-10, FR-026).</summary>
public static class GenerateCommand
{
    private const int SecondsPerHour = 3600;

    private static readonly string[] AllowedOptions =
        ["--hours", "--hz", "--accel-out", "--gps-points", "--gps-out", "--seed", "--brakings"];

    /// <summary>Writes both files as streams (EN-08, EN-10, FR-026). O(N) in time, O(1) in memory.</summary>
    /// <param name="arguments">Options of the command.</param>
    /// <param name="output">Standard output.</param>
    /// <param name="error">Error output.</param>
    public static ExitCode Run(string[] arguments, TextWriter output, TextWriter error)
    {
        var options = CommandLineOptions.Parse(arguments, AllowedOptions);
        var accelerometerPath = options.RequiredOutput("--accel-out", "--gps-out");
        var gpsPath = options.Required("--gps-out");
        var pointCount = options.GpsPoints;
        var measureCount = (long)(options.Hours * SecondsPerHour * options.Hz);
        var generator = new AccelerometerGenerator(measureCount, options.Hz, options.Brakings, options.Seed);
        var reporter = new ConsoleReporter(output, error, isQuiet: false);

        var isWritten = TryWrite(accelerometerPath, generator.Write, reporter)
            && TryWrite(gpsPath, json => GpsTraceGenerator.Write(json, pointCount), reporter);
        if (!isWritten)
        {
            return ExitCode.InvalidUsageOrUnexpectedError;
        }

        reporter.Info($"{accelerometerPath} : {measureCount} mesures, {options.Brakings} freinages violents et autant de pointes isolées");
        reporter.Info($"{gpsPath} : {pointCount} points, 1 entrée dans la zone et 1 sortie");
        return ExitCode.Success;
    }

    private static bool TryWrite(string path, Action<TextWriter> write, ConsoleReporter reporter)
    {
        try
        {
            using var file = new StreamWriter(path);
            write(file);
            return true;
        }
        catch (Exception exception) when (InputFile.IsFileProblem(exception))
        {
            reporter.Error(path, $"écriture impossible ({exception.Message})");
            return false;
        }
    }
}
