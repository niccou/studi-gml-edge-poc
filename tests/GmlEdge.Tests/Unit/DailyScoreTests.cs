using GmlEdge.Core.Safety;

namespace GmlEdge.Tests.Unit;

public class DailyScoreTests
{
    [Theory]
    [InlineData(3, 150.0, 2.0)]
    [InlineData(0, 150.0, 0.0)]
    [InlineData(1, 1.0, 100.0)]
    [InlineData(1, 0.99, null)]
    [InlineData(1, 0.9999, null)]
    [InlineData(1, 0.0, null)]
    [InlineData(1, null, null)]
    public void DividesTheBrakingsByTheDistance(int brakings, double? distanceKm, double? expected)
    {
        Assert.Equal(expected, CreateScore(brakings, distanceKm).HarshBrakingPer100Km);
    }

    [Fact]
    public void ComputesTheReferenceScore()
    {
        Assert.Equal(9.65, CreateScore(1, 10.366).HarshBrakingPer100Km!.Value, 2);
    }

    [Theory]
    [InlineData(0.99, true)]
    [InlineData(1.0, false)]
    [InlineData(null, false)]
    public void TellsWhenTheDistanceIsKnownButTooShort(double? distanceKm, bool expected)
    {
        Assert.Equal(expected, CreateScore(1, distanceKm).IsDistanceTooShort);
    }

    private static DailyScore CreateScore(int brakings, double? distanceKm) => new(
        FirstTimestampMicroseconds: 0,
        distanceKm,
        [.. Enumerable.Repeat(new BrakingEvent(0, -3m), brakings)],
        new SafetyParameters(-2.5m, 300, 2000),
        RowsRead: 10,
        RowsIgnored: 0);
}
