using GmlEdge.Core.Geo;
using GmlEdge.Core.Zfe;

namespace GmlEdge.Tests.Unit;

public class ZoneTests
{
    private const double WarnDistance = 500;
    private const double MetersPerLatitudeDegree = 6_371_000 * Math.PI / 180;

    private static readonly Zone Lyon = new(
    [
        new(45.78, 4.80), new(45.79, 4.86), new(45.75, 4.88), new(45.73, 4.82), new(45.745, 4.81), new(45.78, 4.80),
    ]);

    private static readonly Zone Square = new([new(45, 4), new(46, 4), new(46, 5), new(45, 5)]);

    private static readonly Zone UShape = new(
        [new(0, 0), new(3, 0), new(3, 1), new(1, 1), new(1, 2), new(3, 2), new(3, 3), new(0, 3)]);

    [Theory]
    [InlineData(45.81, 4.75, ZoneState.Far)]
    [InlineData(45.80, 4.78, ZoneState.Far)]
    [InlineData(45.785, 4.805, ZoneState.Approaching)]
    [InlineData(45.76, 4.8357, ZoneState.Inside)]
    [InlineData(45.75, 4.85, ZoneState.Inside)]
    public void LocatesTheReferencePoints(double latitude, double longitude, ZoneState expected)
    {
        Assert.Equal(expected, Lyon.Locate(new GeoPoint(latitude, longitude), WarnDistance));
    }

    [Fact]
    public void ReferencePointThreeIsInTheBoundingBoxButOutsideThePolygon()
    {
        var point = new GeoPoint(45.785, 4.805);

        Assert.True(Lyon.IsInBoundingBox(point));
        Assert.NotEqual(ZoneState.Inside, Lyon.Locate(point, WarnDistance));
        Assert.InRange(Lyon.DistanceToEdgeMeters(point), 450, 452);
    }

    [Theory]
    [InlineData(45.785, 4.83)]
    [InlineData(45.78, 4.80)]
    [InlineData(45.73, 4.82)]
    public void APointOnASideOrAVertexIsInside(double latitude, double longitude)
    {
        Assert.Equal(ZoneState.Inside, Lyon.Locate(new GeoPoint(latitude, longitude), WarnDistance));
    }

    [Theory]
    [InlineData(0.009, ZoneState.Inside)]
    [InlineData(0.011, ZoneState.Approaching)]
    [InlineData(-0.5, ZoneState.Inside)]
    [InlineData(499, ZoneState.Approaching)]
    [InlineData(501, ZoneState.Far)]
    public void UsesTheDistanceToTheClosestSide(double metersNorthOfTheZone, ZoneState expected)
    {
        var point = new GeoPoint(46 + metersNorthOfTheZone / MetersPerLatitudeDegree, 4.5);

        Assert.Equal(expected, Square.Locate(point, WarnDistance));
    }

    [Fact]
    public void AZeroWarnDistanceDisablesTheApproachButKeepsTheSides()
    {
        Assert.Equal(ZoneState.Far, Square.Locate(new GeoPoint(46.00001, 4.5), 0));
        Assert.Equal(ZoneState.Inside, Square.Locate(new GeoPoint(46, 4.5), 0));
    }

    [Theory]
    [InlineData(0.5, 1.5, ZoneState.Inside)]
    [InlineData(2, 0.5, ZoneState.Inside)]
    [InlineData(2, 1.5, ZoneState.Far)]
    [InlineData(2, 2.5, ZoneState.Inside)]
    public void HandlesAConcavePolygon(double latitude, double longitude, ZoneState expected)
    {
        Assert.Equal(expected, UShape.Locate(new GeoPoint(latitude, longitude), WarnDistance));
    }

    [Theory]
    [InlineData(1, 0.5, ZoneState.Inside)]
    [InlineData(1, -0.5, ZoneState.Far)]
    [InlineData(1, 3.5, ZoneState.Far)]
    public void CountsAVertexAtTheSameLatitudeOnlyOnce(double latitude, double longitude, ZoneState expected)
    {
        Assert.Equal(expected, UShape.Locate(new GeoPoint(latitude, longitude), WarnDistance));
    }

    [Fact]
    public void AnOpenPolygonBehavesLikeTheClosedOne()
    {
        var closed = new Zone([new(45, 4), new(46, 4), new(46, 5), new(45, 5), new(45, 4)]);
        var nearTheLastSide = new GeoPoint(44.999, 4.5);

        Assert.Equal(closed.DistanceToEdgeMeters(nearTheLastSide), Square.DistanceToEdgeMeters(nearTheLastSide), 6);
        Assert.Equal(ZoneState.Approaching, Square.Locate(nearTheLastSide, WarnDistance));
    }
}
