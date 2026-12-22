using GmlEdge.Core.Geo;
using GmlEdge.Core.Zfe;

namespace GmlEdge.Tests.Unit;

public class ZoneMonitorTests
{
    private static readonly GeoPoint Far = new(44, 4.5);
    private static readonly GeoPoint Near = new(44.999, 4.5);
    private static readonly GeoPoint Inside = new(45.5, 4.5);

    [Fact]
    public void StartsFarFromTheZone()
    {
        Assert.Equal(ZoneState.Far, CreateMonitor().State);
    }

    [Theory]
    [InlineData("F", "F", ZoneEvent.None)]
    [InlineData("F", "N", ZoneEvent.Approach)]
    [InlineData("F", "I", ZoneEvent.Entry)]
    [InlineData("N", "F", ZoneEvent.None)]
    [InlineData("N", "N", ZoneEvent.None)]
    [InlineData("N", "I", ZoneEvent.Entry)]
    [InlineData("I", "F", ZoneEvent.Exit)]
    [InlineData("I", "N", ZoneEvent.Exit)]
    [InlineData("I", "I", ZoneEvent.None)]
    public void FollowsTheTransitionTable(string from, string to, ZoneEvent expected)
    {
        var monitor = CreateMonitor();
        monitor.Update(PointOf(from[0]));

        Assert.Equal(expected, monitor.Update(PointOf(to[0])));
    }

    [Theory]
    [InlineData("I", "Entry")]
    [InlineData("N", "Approach")]
    [InlineData("INNFN", "Entry,Exit,None,None,Approach")]
    [InlineData("INI", "Entry,Exit,Entry")]
    [InlineData("NFN", "Approach,None,Approach")]
    public void ReportsEachEventOnce(string path, string expected)
    {
        var monitor = CreateMonitor();

        Assert.Equal(expected, string.Join(',', path.Select(step => monitor.Update(PointOf(step)))));
    }

    private static ZoneMonitor CreateMonitor() =>
        new(new Zone([new(45, 4), new(46, 4), new(46, 5), new(45, 5)]), warnDistanceMeters: 500);

    private static GeoPoint PointOf(char step) => step switch { 'F' => Far, 'N' => Near, _ => Inside };
}
