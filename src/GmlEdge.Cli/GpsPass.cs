using System.Globalization;
using GmlEdge.Core.Geo;
using GmlEdge.Core.Input;
using GmlEdge.Core.Zfe;

namespace GmlEdge.Cli;

/// <summary>What the modules need to know about the trace (EN-05, FR-011, FR-018).</summary>
/// <param name="IsUsable">False when the trace is unusable, even if its first points were read.</param>
/// <param name="DistanceKm">Distance, or null when it is unknown; never a partial distance.</param>
public sealed record GpsPassResult(bool IsUsable, double? DistanceKm);

/// <summary>Single reading of the GPS trace, shared by the modules (EN-02, FR-001, FR-019).</summary>
public static class GpsPass
{
    /// <summary>
    /// Reads the trace once, reports the zone events as they happen, measures the distance, then writes the
    /// totals (EN-02, EN-05, EN-07, FR-003, FR-011, FR-019). O(N) far from the zone, O(N × V) at worst; O(1) in memory.
    /// </summary>
    /// <param name="path">GPS trace.</param>
    /// <param name="monitor">Zone to watch, or null when there is none.</param>
    /// <param name="reporter">Where to write the messages.</param>
    public static async Task<GpsPassResult> RunAsync(string path, ZoneMonitor? monitor, ConsoleReporter reporter)
    {
        var (pointsRead, pointsIgnored) = (0, 0);
        var isUsable = true;
        var distance = new DistanceAccumulator();
        try
        {
            await using var file = InputFile.Open(path);
            await foreach (var reading in GpsTraceReader.ReadAsync(file))
            {
                if (reading.Point is null)
                {
                    pointsIgnored++;
                    reporter.Warning($"{path}, point {reading.Rank} ignoré : {reading.Error}");
                }
                else
                {
                    if (monitor is not null)
                    {
                        // Pausing before a point, and not after, avoids a useless wait after the last one.
                        if (pointsRead > pointsIgnored)
                        {
                            await reporter.PauseBetweenPointsAsync();
                        }

                        ReportPoint(reading.Rank, reading.Point, monitor, reporter);
                    }

                    distance.Add(reading.Point.Position);
                }

                pointsRead++;
            }
        }
        catch (Exception exception) when (InputFile.IsFileProblem(exception))
        {
            reporter.Error(path, exception.Message);
            isUsable = false;
        }

        reporter.Info($"Points GPS lus : {pointsRead}, ignorés : {pointsIgnored}");
        return new GpsPassResult(isUsable, isUsable ? distance.Kilometers : null);
    }

    private static void ReportPoint(int rank, GpsPoint point, ZoneMonitor monitor, ConsoleReporter reporter)
    {
        var zoneEvent = monitor.Update(point.Position);
        var name = $"Point {point.Id ?? rank.ToString(CultureInfo.InvariantCulture)}";
        var time = point.Time is null ? string.Empty : $" à {point.Time}";
        reporter.Detail(string.Create(
            CultureInfo.InvariantCulture,
            $"{name}{time} : {point.Position.Latitude:F4}, {point.Position.Longitude:F4}"));

        if (zoneEvent is not ZoneEvent.None)
        {
            var distance = monitor.DistanceToEdgeMeters(point.Position);
            var details = string.Create(CultureInfo.InvariantCulture, $"{name}{time}, à {distance:F0} m du bord");
            reporter.ZoneEvent(zoneEvent, details);
        }
    }
}
