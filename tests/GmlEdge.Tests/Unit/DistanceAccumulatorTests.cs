using GmlEdge.Core.Geo;
using GmlEdge.Core.Input;

namespace GmlEdge.Tests.Unit;

public class DistanceAccumulatorTests
{
    [Fact]
    public async Task MeasuresTheReferenceTrace()
    {
        using var stream = TestData.Open("truck_gps.json");
        var distance = new DistanceAccumulator();
        await foreach (var reading in GpsTraceReader.ReadAsync(stream))
        {
            distance.Add(reading.Point!.Position);
        }

        Assert.Equal(10.37, distance.Kilometers!.Value, 2);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void IsUnknownWithLessThanTwoPoints(int count)
    {
        Assert.Null(MeasureSamePoint(count).Kilometers);
    }

    [Fact]
    public void IsZeroWhenTheTruckDoesNotMove()
    {
        Assert.Equal(0, MeasureSamePoint(3).Kilometers);
    }

    [Fact]
    public void AQuarterOfTheEquatorIsAboutTenThousandKilometers()
    {
        Assert.Equal(10_007.5, Haversine.DistanceKm(new GeoPoint(0, 0), new GeoPoint(0, 90)), 1);
    }

    private static DistanceAccumulator MeasureSamePoint(int count)
    {
        var distance = new DistanceAccumulator();
        for (var index = 0; index < count; index++)
        {
            distance.Add(new GeoPoint(45, 4));
        }

        return distance;
    }
}
