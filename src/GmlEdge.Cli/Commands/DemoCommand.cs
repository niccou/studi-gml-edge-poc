namespace GmlEdge.Cli.Commands;

/// <summary>
/// Command « demo »: the normal case, then errors made on purpose, for the video (EN-07, EN-08, EN-09, FR-021).
/// </summary>
public static class DemoCommand
{
    private const string DataFolder = "data";
    private const string Polygon = "lyon_polygon.json";
    private const string Trace = "truck_gps.json";
    private const string Accelerometer = "accelerometer_data.csv";
    private const string MissingFile = "invalid/absent.json";

    private static readonly DemoCase NormalCase = new("données de l'énoncé", ExitCode.Success);

    private static readonly DemoCase[] ErrorCases =
    [
        new("polygone absent", ExitCode.ZoneFailure, Polygon: MissingFile),
        new("polygone au JSON invalide", ExitCode.ZoneFailure, Polygon: "invalid/polygon-bad-syntax.json"),
        new("polygone avec un sommet non numérique", ExitCode.ZoneFailure, Polygon: "invalid/polygon-bad-vertex.json"),
        new("polygone de deux sommets", ExitCode.ZoneFailure, Polygon: "invalid/polygon-two-vertices.json"),
        new("polygone non fermé, réparé", ExitCode.Success, Polygon: "invalid/polygon-not-closed.json"),
        new("trace GPS vide", ExitCode.ZoneFailure, Trace: "invalid/empty.json"),
        new("trace GPS corrompue au milieu", ExitCode.ZoneFailure, Trace: "invalid/gps-corrupted-middle.json"),
        new("points GPS invalides, ignorés", ExitCode.Success, Trace: "invalid/gps-bad-points.json"),
        new("lignes d'accéléromètre corrompues, ignorées", ExitCode.Success, Accelerometer: "invalid/accelerometer-bad-rows.csv"),
        new("en-tête d'accéléromètre différent", ExitCode.SafetyFailure, Accelerometer: "invalid/accelerometer-bad-header.csv"),
        new("accéléromètre sans ligne valide", ExitCode.SafetyFailure, Accelerometer: "invalid/accelerometer-no-valid-row.csv"),
        new("polygone et accéléromètre absents", ExitCode.BothFailures, Polygon: MissingFile, Accelerometer: "invalid/absent.csv"),
        new("seuil de freinage positif", ExitCode.InvalidUsageOrUnexpectedError, Threshold: "2.5"),
    ];

    /// <summary>
    /// Plays every case to the end, whatever happens, and compares each exit code with the expected one (EN-07,
    /// EN-09, FR-021). O(size of the demo files).
    /// </summary>
    /// <param name="arguments">Options of the command.</param>
    /// <param name="output">Standard output.</param>
    /// <param name="error">Error output.</param>
    /// <param name="pause">Waits for a number of milliseconds.</param>
    /// <param name="searchedFolders">Where to look for « data »; the current folder, then the one of the program.</param>
    public static async Task<ExitCode> RunAsync(
        string[] arguments,
        TextWriter output,
        TextWriter error,
        Func<int, Task> pause,
        IReadOnlyList<string>? searchedFolders = null)
    {
        var delayMs = CommandLineOptions.Parse(arguments, ["--delay-ms"]).DelayMs(defaultValue: 1000);
        var reporter = new ConsoleReporter(output, error);
        var data = (searchedFolders ?? [string.Empty, AppContext.BaseDirectory])
            .Select(folder => Path.Combine(folder, DataFolder))
            .FirstOrDefault(folder => File.Exists(Path.Combine(folder, Polygon)));
        if (data is null)
        {
            reporter.Error(DataFolder, "dossier introuvable, ni ici ni à côté du programme");
            return ExitCode.InvalidUsageOrUnexpectedError;
        }

        // The demo must never overwrite a real score.
        var scoreFolder = Directory.CreateTempSubdirectory("gmledge-demo-");
        try
        {
            var player = new Player(data, Path.Combine(scoreFolder.FullName, "daily_score.json"), output, error, reporter);
            return await PlayAllAsync(player, reporter, delayMs, pause);
        }
        finally
        {
            scoreFolder.Delete(recursive: true);
        }
    }

    private static async Task<ExitCode> PlayAllAsync(
        Player player,
        ConsoleReporter reporter,
        int delayMs,
        Func<int, Task> pause)
    {
        reporter.Info($"=== Cas normal : {NormalCase.Title} ===");
        var successes = await player.PlayAsync(NormalCase, isQuiet: false, delayMs, pause) ? 1 : 0;

        for (var index = 0; index < ErrorCases.Length; index++)
        {
            reporter.Info($"=== Erreur provoquée {index + 1}/{ErrorCases.Length} : {ErrorCases[index].Title} ===");
            successes += await player.PlayAsync(ErrorCases[index], isQuiet: true, delayMs: 0, pause) ? 1 : 0;
        }

        var total = ErrorCases.Length + 1;
        reporter.Info($"=== Démo terminée : {successes} cas conformes sur {total} ===");
        return successes == total ? ExitCode.Success : ExitCode.InvalidUsageOrUnexpectedError;
    }

    private sealed record DemoCase(
        string Title,
        ExitCode ExpectedCode,
        string Polygon = DemoCommand.Polygon,
        string Trace = DemoCommand.Trace,
        string Accelerometer = DemoCommand.Accelerometer,
        string Threshold = "-2.5");

    private sealed class Player(
        string dataFolder,
        string scorePath,
        TextWriter output,
        TextWriter error,
        ConsoleReporter reporter)
    {
        public async Task<bool> PlayAsync(DemoCase demoCase, bool isQuiet, int delayMs, Func<int, Task> pause)
        {
            string[] arguments =
            [
                "--polygon", PathOf(demoCase.Polygon),
                "--gps", PathOf(demoCase.Trace),
                "--input", PathOf(demoCase.Accelerometer),
                "--output", scorePath,
                "--threshold", demoCase.Threshold,
                .. isQuiet ? ["--quiet"] : Array.Empty<string>(),
            ];

            var code = await CliApplication.GuardAsync(
                () => RunCommand.RunAsync(arguments, output, error, delayMs, pause),
                error);

            if (code == demoCase.ExpectedCode)
            {
                reporter.Info($"Code de sortie {(int)code}, comme prévu");
                return true;
            }

            reporter.Error(demoCase.Title, $"code {(int)code} au lieu de {(int)demoCase.ExpectedCode}");
            return false;
        }

        private string PathOf(string file) => Path.Combine(dataFolder, file);
    }
}
