using System.Globalization;
using GmlEdge.Core.Input;
using GmlEdge.Core.Safety;

namespace GmlEdge.Cli;

/// <summary>Reads the accelerometer and writes the score (EN-03, EN-04, EN-05, FR-006 to FR-014).</summary>
/// <param name="inputPath">Accelerometer file.</param>
/// <param name="outputPath">Score file.</param>
/// <param name="parameters">Settings of the detection.</param>
/// <param name="reporter">Where to write the messages.</param>
public sealed class SafetyModule(
    string inputPath,
    string outputPath,
    SafetyParameters parameters,
    ConsoleReporter reporter)
{
    private readonly ScoreFile _scoreFile = new(outputPath);
    private long _rowsRead;
    private long _rowsIgnored;
    private long? _firstTimestamp;

    /// <summary>Score written by the last run, or null when there is none (EN-05, EN-08, FR-014).</summary>
    public DailyScore? Score { get; private set; }

    /// <summary>
    /// Deletes the score of a previous run. To call before reading any file, so that a power cut during the
    /// reading cannot leave an old score that looks like the current one (EN-05, EN-09, FR-014). O(1).
    /// </summary>
    /// <returns>False when the deletion failed: the module must not run.</returns>
    public bool DeletePreviousScore() =>
        Try(outputPath, "ancien score impossible à supprimer", _scoreFile.DeletePrevious);

    /// <summary>
    /// Reads the measures, then writes the score; any problem with a file stops this module only (EN-05, EN-09, FR-018). O(N) in
    /// time; memory O(number of brakings).
    /// </summary>
    /// <param name="distanceKm">Distance of the day, or null when it is unknown.</param>
    /// <returns>False when no score could be written.</returns>
    public bool Run(double? distanceKm) =>
        DetectBrakings() is { } brakings && WriteScore(brakings, distanceKm);

    private IReadOnlyList<BrakingEvent>? DetectBrakings()
    {
        var detector = new BrakingDetector(parameters);
        var isUsable = Try(inputPath, "lecture impossible", () =>
        {
            using var file = new StreamReader(InputFile.Open(inputPath));
            foreach (var reading in AccelerometerReader.Read(file))
            {
                Handle(reading, detector);
            }
        });

        var brakings = detector.Complete();
        reporter.Info($"Mesures lues : {_rowsRead}, ignorées : {_rowsIgnored}, freinages violents : {brakings.Count}");
        return isUsable ? brakings : null;
    }

    private void Handle(AccelerometerReading reading, BrakingDetector detector)
    {
        _rowsRead++;
        if (reading.Measure is not { } measure)
        {
            _rowsIgnored++;
            reporter.Warning($"{inputPath}, ligne {reading.LineNumber} ignorée : {reading.Error}");
            return;
        }

        _firstTimestamp ??= measure.TimestampMicroseconds;
        var hadForgottenMeasures = detector.HasForgottenMeasures;
        var isNewBraking = detector.Add(measure);
        ReportMeasure(measure, detector.FilteredAcceleration, isNewBraking);

        if (detector.HasForgottenMeasures && !hadForgottenMeasures)
        {
            reporter.Warning(
                $"{inputPath}, ligne {reading.LineNumber} : plus de {MovingAverage.Capacity} mesures dans la fenêtre, "
                + "les plus anciennes sont oubliées");
        }
    }

    private void ReportMeasure(AccelerometerMeasure measure, decimal filteredAcceleration, bool isNewBraking)
    {
        // Building the text of millions of hidden measures would be a waste of time.
        if (reporter.ShowsDetails)
        {
            reporter.Detail(string.Create(
                CultureInfo.InvariantCulture,
                $"Mesure {UnixTime.Format(measure.TimestampMicroseconds)} : Y = {measure.Y:F2}, filtré = {filteredAcceleration:F2} m/s²"));
        }

        if (isNewBraking)
        {
            var kind = parameters.SmoothingWindowMs == 0 ? "brute" : "filtrée";
            reporter.Braking(string.Create(
                CultureInfo.InvariantCulture,
                $"{UnixTime.Format(measure.TimestampMicroseconds)}, accélération {kind} {filteredAcceleration:F2} m/s²"));
        }
    }

    private bool WriteScore(IReadOnlyList<BrakingEvent> brakings, double? distanceKm)
    {
        // A usable file has at least one valid row, so the first timestamp is known.
        var score = new DailyScore(_firstTimestamp!.Value, distanceKm, brakings, parameters, _rowsRead, _rowsIgnored);
        if (!Try(outputPath, "score impossible à écrire", () => _scoreFile.Write(score)))
        {
            return false;
        }

        Score = score;
        ReportScore(score);
        return true;
    }

    private void ReportScore(DailyScore score)
    {
        if (score.IsDistanceTooShort)
        {
            reporter.Warning(string.Create(
                CultureInfo.InvariantCulture,
                $"distance de {score.DistanceKm:F3} km, inférieure à {DailyScore.MinimumScoredDistanceKm} km : score non calculé"));
        }

        var result = score.HarshBrakingPer100Km is { } value
            ? string.Create(CultureInfo.InvariantCulture, $"{value:F2} freinage(s) violent(s) pour 100 km")
            : "non calculé, faute de distance suffisante";
        reporter.Info($"Score du jour : {result}. Fichier : {outputPath}");
    }

    private bool Try(string path, string failure, Action action)
    {
        try
        {
            action();
            return true;
        }
        catch (UnusableInputException exception)
        {
            reporter.Error(path, exception.Message);
        }
        catch (Exception exception) when (InputFile.IsFileProblem(exception))
        {
            reporter.Error(path, $"{failure} ({exception.Message})");
        }

        return false;
    }
}
