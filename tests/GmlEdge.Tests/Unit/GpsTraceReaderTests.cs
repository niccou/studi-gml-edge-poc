using GmlEdge.Core.Geo;
using GmlEdge.Core.Input;

namespace GmlEdge.Tests.Unit;

public class GpsTraceReaderTests
{
    [Fact]
    public async Task ReadsTheReferenceTrace()
    {
        using var stream = TestData.Open("truck_gps.json");

        var readings = await TestData.ToListAsync(GpsTraceReader.ReadAsync(stream));

        Assert.Equal(5, readings.Count);
        Assert.All(readings, reading => Assert.Null(reading.Error));
        Assert.Equal(new GpsPoint(new GeoPoint(45.785, 4.805), "3", "08:00:20"), readings[2].Point);
    }

    [Fact]
    public async Task ReportsInvalidPointsAndKeepsReading()
    {
        using var stream = TestData.Open("invalid/gps-bad-points.json");

        var readings = await TestData.ToListAsync(GpsTraceReader.ReadAsync(stream));

        Assert.Equal([1, 6], readings.Where(reading => reading.Point is not null).Select(reading => reading.Rank));
        Assert.Equal([2, 3, 4, 5], readings.Where(reading => reading.Error is not null).Select(reading => reading.Rank));
    }

    [Theory]
    [InlineData("1e999", "4.8")]
    [InlineData("-90.01", "4.8")]
    [InlineData("45.7", "180.01")]
    [InlineData("45.7", "null")]
    [InlineData("\"45.7\"", "4.8")]
    public async Task RejectsCoordinatesThatAreNotUsableNumbers(string latitude, string longitude)
    {
        var json = $$"""[{ "lat": {{latitude}}, "lon": {{longitude}} }]""";

        var reading = Assert.Single(await TestData.ToListAsync(GpsTraceReader.ReadAsync(TestData.Json(json))));

        Assert.Null(reading.Point);
        Assert.NotNull(reading.Error);
    }

    [Fact]
    public async Task AcceptsAPointWithoutIdentifierOrTime()
    {
        const string json = """[{ "lat": 45.7, "lon": 4.8 }]""";

        var reading = Assert.Single(await TestData.ToListAsync(GpsTraceReader.ReadAsync(TestData.Json(json))));

        Assert.Equal(new GpsPoint(new GeoPoint(45.7, 4.8), null, null), reading.Point);
    }

    [Theory]
    [InlineData("""[{ "lat": 45.7, "lon": 4.8, "id": "\ud800" }]""")]
    [InlineData("""[{ "\ud800": 1, "lat": 45.7, "lon": 4.8 }]""")]
    public async Task IgnoresALabelThatIsNotValidText(string json)
    {
        var reading = Assert.Single(await TestData.ToListAsync(GpsTraceReader.ReadAsync(TestData.Json(json))));

        Assert.Equal(new GpsPoint(new GeoPoint(45.7, 4.8), null, null), reading.Point);
    }

    [Fact]
    public async Task ReturnsTheFirstPointsBeforeFailingOnACorruptedTrace()
    {
        using var stream = TestData.Open("invalid/gps-corrupted-middle.json");
        var ranks = new List<int>();

        await Assert.ThrowsAsync<UnusableInputException>(async () =>
        {
            await foreach (var reading in GpsTraceReader.ReadAsync(stream))
            {
                ranks.Add(reading.Rank);
            }
        });

        Assert.True(ranks.Count >= 2, $"Only {ranks.Count} point(s) read before the corruption.");
    }

    [Fact]
    public async Task AcceptsAnEmptyTrace()
    {
        Assert.Empty(await TestData.ToListAsync(GpsTraceReader.ReadAsync(TestData.Json("[]"))));
    }

    [Theory]
    [InlineData("invalid/empty.json", "fichier vide")]
    [InlineData("invalid/gps-corrupted-middle.json", "ligne 6")]
    [InlineData("invalid/polygon-bad-syntax.json", "ligne 3")]
    public async Task GivesTheExactCauseWhenTheFileIsUnusable(string file, string cause)
    {
        using var stream = TestData.Open(file);

        var exception = await Assert.ThrowsAsync<UnusableInputException>(
            () => TestData.ToListAsync(GpsTraceReader.ReadAsync(stream)));

        Assert.Contains(cause, exception.Message);
    }
}
