using GmlEdge.Core.Generation;
using GmlEdge.Core.Input;
using GmlEdge.Core.Zfe;

namespace GmlEdge.Tests.Unit;

public class GpsTraceGeneratorTests
{
    [Fact]
    public void GivesTheSameContentForTheSameNumberOfPoints()
    {
        Assert.Equal(Generate(50), Generate(50));
    }

    [Theory]
    [InlineData(10)]
    [InlineData(11)]
    [InlineData(10_000)]
    public async Task CrossesTheZoneOnce(int pointCount)
    {
        using var polygon = TestData.Open("lyon_polygon.json");
        var zone = new Zone((await ZoneReader.ReadAsync(polygon)).Vertices);
        var monitor = new ZoneMonitor(zone, warnDistanceMeters: 500);

        var readings = await TestData.ToListAsync(GpsTraceReader.ReadAsync(TestData.Json(Generate(pointCount))));
        var events = readings.Select(reading => monitor.Update(reading.Point!.Position)).ToList();

        Assert.Equal(pointCount, readings.Count);
        Assert.Equal(1, events.Count(zoneEvent => zoneEvent is ZoneEvent.Entry));
        Assert.Equal(1, events.Count(zoneEvent => zoneEvent is ZoneEvent.Exit));
        Assert.Equal(ZoneState.Far, zone.Locate(readings[0].Point!.Position, warnDistanceMeters: 500));
        Assert.Equal(ZoneState.Far, monitor.State);
    }

    private static string Generate(int pointCount)
    {
        using var json = new StringWriter();
        GpsTraceGenerator.Write(json, pointCount);
        return json.ToString();
    }
}
