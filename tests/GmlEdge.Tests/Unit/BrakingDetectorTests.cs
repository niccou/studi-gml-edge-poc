using GmlEdge.Core.Input;
using GmlEdge.Core.Safety;

namespace GmlEdge.Tests.Unit;

public class BrakingDetectorTests
{
    private static readonly SafetyParameters Defaults = new(-2.5m, 300, 2000);
    private static readonly SafetyParameters WithoutSmoothing = Defaults with { SmoothingWindowMs = 0 };

    [Theory]
    [InlineData("-2.50", 0)]
    [InlineData("-2.51", 1)]
    public void UsesAStrictThreshold(string acceleration, int expected)
    {
        var events = Detect(Defaults, [(0, 0m), (1, decimal.Parse(acceleration, System.Globalization.CultureInfo.InvariantCulture)), (2, 0m)]);

        Assert.Equal(expected, events.Count);
    }

    [Fact]
    public void FindsTheBrakingOfTheReferenceFile()
    {
        using var file = new StreamReader(TestData.Open("accelerometer_data.csv"));
        var detector = new BrakingDetector(Defaults);
        foreach (var reading in AccelerometerReader.Read(file))
        {
            detector.Add(reading.Measure!.Value);
        }

        Assert.Equal([new BrakingEvent(1_678_880_005_000_000, -3.45m)], detector.Complete());
    }

    [Fact]
    public void CountsAContinuousBrakingOnce()
    {
        Assert.Single(Detect(Defaults, Signal(seconds: 10, (1, 5, -4m))));
    }

    [Fact]
    public void CountsTwoBrakingsThatStartFourSecondsApart()
    {
        Assert.Equal(2, Detect(Defaults, Signal(seconds: 10, (1, 1, -4m), (5, 1, -4m))).Count);
    }

    [Fact]
    public void GroupsTwoBrakingsThatStartLessThanTwoSecondsApart()
    {
        var events = Detect(WithoutSmoothing, Signal(seconds: 10, (1, 0.5, -4m), (2.5, 3, -6m)));

        Assert.Equal([new BrakingEvent(1_000_000, -6m)], events);
    }

    [Theory]
    [InlineData(2.99, 1)]
    [InlineData(3, 2)]
    public void AcceptsANewBrakingAsSoonAsTheRefractoryPeriodIsOver(double secondStart, int expected)
    {
        Assert.Equal(expected, Detect(WithoutSmoothing, Signal(seconds: 10, (1, 0.5, -4m), (secondStart, 0.5, -4m))).Count);
    }

    [Fact]
    public void RecordsABrakingThatIsNotOverAtTheEndOfTheFile()
    {
        Assert.Equal([new BrakingEvent(4_000_000, -4m)], Detect(WithoutSmoothing, Signal(seconds: 5, (4, 1, -4m))));
    }

    [Fact]
    public void CountsABrakingThatStartsWithTheFirstMeasure()
    {
        Assert.Single(Detect(Defaults, [(0, -4m), (1, 0m)]));
    }

    [Fact]
    public void IgnoresAnIsolatedSpikeUnlessTheFilterIsDisabled()
    {
        var spike = Signal(seconds: 5, (2, 0.01, -8m));

        Assert.Empty(Detect(Defaults, spike));
        Assert.Single(Detect(WithoutSmoothing, spike));
    }

    [Fact]
    public void AppliesTheGivenThresholdAndRefractoryPeriod()
    {
        var signal = Signal(seconds: 10, (1, 0.5, -4m), (2.5, 0.5, -4m));

        Assert.Empty(Detect(Defaults with { ThresholdMps2 = -5m }, signal));
        Assert.Equal(2, Detect(Defaults with { RefractoryPeriodMs = 1000 }, signal).Count);
    }

    [Fact]
    public void ReportsABrakingAsSoonAsItStarts()
    {
        var detector = new BrakingDetector(WithoutSmoothing);

        Assert.False(detector.Add(new AccelerometerMeasure(0, 0, 0, 0)));
        Assert.True(detector.Add(new AccelerometerMeasure(1_000_000, 0, -3m, 0)));
        Assert.False(detector.Add(new AccelerometerMeasure(2_000_000, 0, -4m, 0)));
    }

    private static IReadOnlyList<BrakingEvent> Detect(
        SafetyParameters parameters,
        IEnumerable<(double Seconds, decimal Y)> measures)
    {
        var detector = new BrakingDetector(parameters);
        foreach (var (seconds, y) in measures)
        {
            detector.Add(new AccelerometerMeasure((long)Math.Round(seconds * 1_000_000), 0, y, 0));
        }

        return detector.Complete();
    }

    // 100 measures per second, at 0 m/s² except during the given brakings.
    private static List<(double Seconds, decimal Y)> Signal(
        int seconds,
        params (double Start, double Duration, decimal Y)[] brakings) =>
        [.. Enumerable.Range(0, seconds * 100).Select(index =>
        {
            var braking = brakings.FirstOrDefault(candidate =>
                index >= Math.Round(candidate.Start * 100)
                && index < Math.Round((candidate.Start + candidate.Duration) * 100));
            return (index / 100d, braking.Y);
        })];
}
