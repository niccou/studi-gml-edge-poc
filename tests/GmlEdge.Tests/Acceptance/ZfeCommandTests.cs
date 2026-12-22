using System.Diagnostics;
using System.Text;
using GmlEdge.Cli;

namespace GmlEdge.Tests.Acceptance;

public sealed class ZfeCommandTests : IDisposable
{
    private const string Far = """{ "lat": 45.81, "lon": 4.75 }""";
    private const string Near = """{ "lat": 45.785, "lon": 4.805 }""";
    private const string Inside = """{ "lat": 45.76, "lon": 4.8357 }""";

    private readonly TemporaryFolder _folder = new();

    public void Dispose() => _folder.Dispose();

    [Theory]
    [Trait("Requirement", "EN-01")]
    [Trait("Requirement", "EN-02")]
    [InlineData("scenario 1: entry", "FI", "ALERT")]
    [InlineData("scenario 2: stays inside", "FIII", "ALERT")]
    [InlineData("scenario 3: exit", "FIF", "ALERT,EXIT")]
    [InlineData("scenario 4: second entry", "FIFI", "ALERT,EXIT,ALERT")]
    [InlineData("scenario 5: approach", "FN", "WARN")]
    [InlineData("scenario 6: stays near", "FNNN", "WARN")]
    [InlineData("scenario 7: near after an exit", "FINNFN", "ALERT,EXIT,WARN")]
    [InlineData("first point inside", "I", "ALERT")]
    public async Task GivenAPath_WhenZfeRuns_ThenEachEventIsReportedOnce(string scenario, string path, string expected)
    {
        var result = await RunZfeAsync(Trace(path));

        Assert.True(expected == result.ZoneEvents, $"{scenario}: {result.ZoneEvents}");
        Assert.Equal(0, result.Code);
    }

    [Fact]
    [Trait("Requirement", "EN-01")]
    [Trait("Requirement", "EN-02")]
    public async Task GivenTheReferenceTrace_WhenZfeRuns_ThenPointThreeWarnsAndPointFourAlerts()
    {
        var result = await RunZfeAsync(TestData.PathOf("truck_gps.json"));

        Assert.Equal(0, result.Code);
        Assert.Equal("WARN,ALERT", result.ZoneEvents);
        Assert.Contains("[INFO] Point 3", result.OutputLines[IndexOf(result, "[WARN ZFE]") - 1]);
        Assert.Contains("[INFO] Point 4", result.OutputLines[IndexOf(result, "[ALERT ZFE]") - 1]);
        Assert.Contains("451 m", result.Output);
        Assert.Contains("Points GPS lus : 5, ignorés : 0", result.OutputLines[^1]);
        Assert.Empty(result.Error);
    }

    [Fact]
    [Trait("Requirement", "EN-02")]
    public async Task GivenQuiet_WhenZfeRuns_ThenOnlyAlertsAndTotalsRemain()
    {
        var result = await RunZfeAsync(TestData.PathOf("truck_gps.json"), "--quiet");

        Assert.Equal("WARN,ALERT", result.ZoneEvents);
        Assert.Equal(3, result.OutputLines.Count);
    }

    [Fact]
    [Trait("Requirement", "EN-02")]
    public async Task GivenAWarnDistance_WhenZfeRuns_ThenItReplacesTheDefault()
    {
        var result = await RunZfeAsync(TestData.PathOf("truck_gps.json"), "--warn-distance-m", "400");

        Assert.Equal("ALERT", result.ZoneEvents);
    }

    [Fact]
    [Trait("Requirement", "EN-07")]
    public async Task GivenADelay_WhenZfeRuns_ThenItPausesBetweenPointsButNotAfterTheLast()
    {
        var withDelay = await RunZfeAsync(Trace("FNI"), "--delay-ms", "250");
        var byDefault = await RunZfeAsync(Trace("FNI"));

        Assert.Equal([250, 250], withDelay.Pauses);
        Assert.Empty(byDefault.Pauses);
        Assert.Equal(byDefault.Output, withDelay.Output);
    }

    [Fact]
    [Trait("Requirement", "EN-07")]
    public async Task GivenARealPause_WhenTheTruckEnters_ThenTheAlertAppearsInLessThanOneSecond()
    {
        var output = new TimestampedWriter();

        await CliApplication.RunAsync(
            ["zfe", "--polygon", TestData.PathOf("lyon_polygon.json"), "--gps", Trace("FIF"), "--delay-ms", "1100"],
            output,
            TextWriter.Null);

        var point = output.Lines.Single(line => line.Text.StartsWith("[INFO] Point 2", StringComparison.Ordinal));
        var alert = output.Lines.Single(line => line.Text.StartsWith("[ALERT ZFE]", StringComparison.Ordinal));
        Assert.InRange(alert.Time - point.Time, TimeSpan.Zero, TimeSpan.FromSeconds(1));
    }

    [Fact]
    [Trait("Requirement", "EN-09")]
    public async Task GivenInvalidPoints_WhenZfeRuns_ThenTheyAreReportedCountedAndIgnored()
    {
        var result = await RunZfeAsync(TestData.PathOf("invalid/gps-bad-points.json"));

        Assert.Equal(0, result.Code);
        Assert.Equal("ALERT", result.ZoneEvents);
        Assert.Equal(4, result.ErrorLines.Count(line => line.StartsWith("[WARNING]", StringComparison.Ordinal)));
        Assert.Contains("Points GPS lus : 6, ignorés : 4", result.Output);
    }

    [Fact]
    [Trait("Requirement", "EN-09")]
    public async Task GivenAnOpenPolygon_WhenZfeRuns_ThenItIsClosedWithAWarning()
    {
        var result = await CliResult.RunAsync(
            "zfe",
            "--polygon", TestData.PathOf("invalid/polygon-not-closed.json"),
            "--gps", TestData.PathOf("truck_gps.json"));

        Assert.Equal(0, result.Code);
        Assert.Equal("WARN,ALERT", result.ZoneEvents);
        Assert.StartsWith("[WARNING]", Assert.Single(result.ErrorLines));
    }

    [Theory]
    [Trait("Requirement", "EN-09")]
    [InlineData("missing.json")]
    [InlineData("invalid")]
    [InlineData("invalid/empty.json")]
    [InlineData("invalid/polygon-bad-syntax.json")]
    [InlineData("invalid/polygon-two-vertices.json")]
    [InlineData("invalid/polygon-bad-vertex.json")]
    public async Task GivenAnUnusablePolygon_WhenZfeRuns_ThenNamesTheFileAndReturnsTwo(string polygon)
    {
        var result = await CliResult.RunAsync(
            "zfe", "--polygon", TestData.PathOf(polygon), "--gps", TestData.PathOf("truck_gps.json"));

        Assert.Equal(2, result.Code);
        Assert.Contains(TestData.PathOf(polygon), Assert.Single(result.ErrorLines));
        Assert.StartsWith("[ERROR]", result.Error);
    }

    [Theory]
    [Trait("Requirement", "EN-09")]
    [InlineData("missing.json")]
    [InlineData("invalid")]
    [InlineData("invalid/empty.json")]
    public async Task GivenAnUnusableTrace_WhenZfeRuns_ThenNamesTheFileAndReturnsTwo(string trace)
    {
        var result = await RunZfeAsync(TestData.PathOf(trace));

        Assert.Equal(2, result.Code);
        Assert.Contains(TestData.PathOf(trace), Assert.Single(result.ErrorLines));
    }

    [Fact]
    [Trait("Requirement", "EN-09")]
    public async Task GivenATraceCorruptedInTheMiddle_WhenZfeRuns_ThenTheAlertRemainsAndReturnsTwo()
    {
        var result = await RunZfeAsync(TestData.PathOf("invalid/gps-corrupted-middle.json"));

        Assert.Equal(2, result.Code);
        Assert.Equal("ALERT", result.ZoneEvents);
        Assert.StartsWith("[ERROR]", Assert.Single(result.ErrorLines));
    }

    [Theory]
    [Trait("Requirement", "EN-09")]
    [InlineData("zfe")]
    [InlineData("zfe", "--polygon", "a.json")]
    [InlineData("zfe", "--polygon", "a.json", "--gps", "b.json", "--delay-ms", "-1")]
    [InlineData("zfe", "--polygon", "a.json", "--gps", "b.json", "--warn-distance-m", "-1")]
    [InlineData("zfe", "--polygon", "a.json", "--gps", "b.json", "--threshold", "-3")]
    public async Task GivenInvalidOptions_WhenZfeRuns_ThenReturnsOneBeforeReadingAnyFile(params string[] arguments)
    {
        var result = await CliResult.RunAsync(arguments);

        Assert.Equal(1, result.Code);
        Assert.DoesNotContain(".json", result.Error);
        Assert.Empty(result.Output);
    }

    private static Task<CliResult> RunZfeAsync(string trace, params string[] options) =>
        CliResult.RunAsync(
            ["zfe", "--polygon", TestData.PathOf("lyon_polygon.json"), "--gps", trace, .. options]);

    private static int IndexOf(CliResult result, string label) =>
        result.OutputLines.ToList().FindIndex(line => line.StartsWith(label, StringComparison.Ordinal));

    private string Trace(string path)
    {
        var points = path.Select(step => step switch { 'F' => Far, 'N' => Near, _ => Inside });
        return _folder.Write("trace.json", $"[{string.Join(',', points)}]");
    }

    private sealed class TimestampedWriter : TextWriter
    {
        private readonly Stopwatch _clock = Stopwatch.StartNew();

        public override Encoding Encoding => Encoding.UTF8;

        public List<(TimeSpan Time, string Text)> Lines { get; } = [];

        public override void WriteLine(string? value) => Lines.Add((_clock.Elapsed, value ?? string.Empty));
    }
}
