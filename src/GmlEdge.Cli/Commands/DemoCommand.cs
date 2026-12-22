using GmlEdge.Core.Generation;
using GmlEdge.Core.Safety;

namespace GmlEdge.Cli.Commands;

/// <summary>
/// Command « demo »: the normal case, a noisy file, then errors made on purpose, for the video (EN-07, EN-08, EN-09, FR-021).
/// </summary>
public static class DemoCommand
{
    private const string DataFolder = "data";
    private const string Polygon = "lyon_polygon.json";
    private const string Trace = "truck_gps.json";
    private const string Accelerometer = "accelerometer_data.csv";
    private const string MissingFile = "invalid/absent.json";

    private const string ScoreFileName = "daily_score.json";
    private const int NoisyHz = 100;
    private const int NoisyBrakings = 3;
    private const int NoisyMeasures = 12 * NoisyHz * NoisyBrakings;
    private const int NoisySeed = 42;
    private const int FilterWindowMs = 300;

    private static readonly DemoCase NoisyCase = new("fichier bruité", ExitCode.Success);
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

        // Only the normal case leaves a score: the ones of the other cases would replace it.
        var temporaryFolder = Directory.CreateTempSubdirectory("gmledge-demo-");
        try
        {
            var player = new Player(data, temporaryFolder.FullName, output, error, reporter);
            return await PlayAllAsync(player, reporter, delayMs, pause);
        }
        finally
        {
            temporaryFolder.Delete(recursive: true);
        }
    }

    private static async Task<ExitCode> PlayAllAsync(
        Player player,
        ConsoleReporter reporter,
        int delayMs,
        Func<int, Task> pause)
    {
        reporter.Info($"=== Cas normal : {NormalCase.Title} ===");
        var successes = await player.PlayNormalCaseAsync(delayMs, pause) ? 1 : 0;

        reporter.Info(
            $"=== Fichier bruité : {NoisyMeasures} mesures à {NoisyHz} Hz, {NoisyBrakings} vrais freinages et "
            + $"{NoisyBrakings} pointes isolées ===");
        successes += await player.PlayNoisyCaseAsync() ? 1 : 0;

        for (var index = 0; index < ErrorCases.Length; index++)
        {
            if (delayMs > 0)
            {
                await pause(delayMs);
            }

            reporter.Info($"=== Erreur provoquée {index + 1}/{ErrorCases.Length} : {ErrorCases[index].Title} ===");
            successes += await player.PlayErrorCaseAsync(ErrorCases[index]) ? 1 : 0;
        }

        var total = ErrorCases.Length + 2;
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
        string temporaryFolder,
        TextWriter output,
        TextWriter error,
        ConsoleReporter reporter)
    {
        private readonly string _temporaryScore = Path.Combine(temporaryFolder, ScoreFileName);

        public Task<bool> PlayNormalCaseAsync(int delayMs, Func<int, Task> pause) =>
            PlayAsync(NormalCase, async () =>
            {
                var code = await RunCommand.RunAsync(ArgumentsOf(NormalCase, ScoreFileName), output, error, delayMs, pause);
                if (code is ExitCode.Success)
                {
                    reporter.Info($"Contenu de {ScoreFileName}, écrit dans le dossier courant :");
                    await output.WriteLineAsync(await File.ReadAllTextAsync(ScoreFileName));
                }

                return code;
            });

        public Task<bool> PlayErrorCaseAsync(DemoCase demoCase) =>
            PlayAsync(demoCase, () =>
                RunCommand.RunAsync([.. ArgumentsOf(demoCase, _temporaryScore), "--quiet"], output, error));

        // Same file, read twice: only the moving average tells the brakings from the isolated spikes.
        public Task<bool> PlayNoisyCaseAsync() =>
            PlayAsync(NoisyCase, () =>
            {
                var noisyFile = Path.Combine(temporaryFolder, "accelerometer_noisy.csv");
                using (var csv = new StreamWriter(noisyFile))
                {
                    new AccelerometerGenerator(NoisyMeasures, NoisyHz, NoisyBrakings, NoisySeed).Write(csv);
                }

                var raw = CountBrakings(noisyFile, windowMs: 0);
                var filtered = CountBrakings(noisyFile, FilterWindowMs);
                reporter.Info(
                    $"Freinages comptés | sans filtre (0 ms) : {raw} | avec filtre ({FilterWindowMs} ms) : {filtered} | "
                    + $"réels : {NoisyBrakings}");

                return Task.FromResult(filtered == NoisyBrakings && raw > NoisyBrakings
                    ? ExitCode.Success
                    : ExitCode.SafetyFailure);
            });

        private int? CountBrakings(string noisyFile, int windowMs)
        {
            reporter.Info(windowMs == 0 ? "Sans filtre :" : $"Avec le filtre de {windowMs} ms :");
            var parameters = new SafetyParameters(ThresholdMps2: -2.5m, windowMs, RefractoryPeriodMs: 2000);
            var module = new SafetyModule(
                noisyFile, _temporaryScore, parameters, new ConsoleReporter(output, error, isQuiet: true));
            return module.DeletePreviousScore() && module.Run(distanceKm: null) ? module.Score?.HarshBrakingCount : null;
        }

        private async Task<bool> PlayAsync(DemoCase demoCase, Func<Task<ExitCode>> play)
        {
            var code = await CliApplication.GuardAsync(play, error);
            if (code == demoCase.ExpectedCode)
            {
                reporter.Info($"Code de sortie {(int)code}, comme prévu");
                return true;
            }

            reporter.Error(demoCase.Title, $"code {(int)code} au lieu de {(int)demoCase.ExpectedCode}");
            return false;
        }

        private string[] ArgumentsOf(DemoCase demoCase, string scorePath) =>
        [
            "--polygon", PathOf(demoCase.Polygon),
            "--gps", PathOf(demoCase.Trace),
            "--input", PathOf(demoCase.Accelerometer),
            "--output", scorePath,
            "--threshold", demoCase.Threshold,
        ];

        private string PathOf(string file) => Path.Combine(dataFolder, file);
    }
}
