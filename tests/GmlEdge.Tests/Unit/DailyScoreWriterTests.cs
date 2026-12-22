using System.Globalization;
using System.Text;
using GmlEdge.Core.Safety;

namespace GmlEdge.Tests.Unit;

public class DailyScoreWriterTests
{
    private static readonly DailyScore Reference = new(
        1_678_880_000_000_000,
        10.366,
        [new BrakingEvent(1_678_880_005_000_000, -3.45m)],
        new SafetyParameters(-2.5m, 300, 2000),
        RowsRead: 10,
        RowsIgnored: 0);

    private const string ReferenceJson = """
        {
          "date": "2023-03-15",
          "distanceKm": 10.37,
          "harshBrakingCount": 1,
          "harshBrakingPer100Km": 9.65,
          "parameters": {
            "thresholdMps2": -2.5,
            "smoothingWindowMs": 300,
            "refractoryPeriodMs": 2000
          },
          "rowsRead": 10,
          "rowsIgnored": 0,
          "harshBrakingEvents": [
            {
              "timestamp": "2023-03-15T11:33:25Z",
              "accelerationYMps2": -3.45
            }
          ]
        }
        """;

    [Theory]
    [InlineData("")]
    [InlineData("fr-FR")]
    public void WritesTheDocumentedContentWhateverTheCulture(string culture)
    {
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo(culture);
        try
        {
            Assert.Equal(ReferenceJson.ReplaceLineEndings("\n"), Write(Reference));
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void KeepsUnknownValuesAsNullAndAnEmptyList()
    {
        var json = Write(Reference with { DistanceKm = null, Events = [] });

        Assert.Contains("\"distanceKm\": null", json);
        Assert.Contains("\"harshBrakingPer100Km\": null", json);
        Assert.Contains("\"harshBrakingEvents\": []", json);
    }

    [Theory]
    [InlineData(1.005, "1.01")]
    [InlineData(1.004, "1.00")]
    public void RoundsHalvesAwayFromZero(double distanceKm, string expected)
    {
        Assert.Contains($"\"distanceKm\": {expected},", Write(Reference with { DistanceKm = distanceKm }));
    }

    [Theory]
    [InlineData(1_678_880_005_010_000, "2023-03-15T11:33:25.01Z")]
    [InlineData(1_678_880_005_123_999, "2023-03-15T11:33:25.123Z")]
    [InlineData(-62_135_596_800_000_000, "0001-01-01T00:00:00Z")]
    [InlineData(253_402_300_799_999_999, "9999-12-31T23:59:59.999Z")]
    public void WritesInstantsInUniversalTime(long microseconds, string expected)
    {
        Assert.Contains($"\"{expected}\"", Write(Reference with { Events = [new BrakingEvent(microseconds, -3m)] }));
    }

    private static string Write(DailyScore score)
    {
        using var stream = new MemoryStream();
        DailyScoreWriter.Write(score, stream);
        return Encoding.UTF8.GetString(stream.ToArray());
    }
}
