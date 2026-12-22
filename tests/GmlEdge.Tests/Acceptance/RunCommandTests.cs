using System.Text.Json;
using GmlEdge.Cli;

namespace GmlEdge.Tests.Acceptance;

public sealed class RunCommandTests : IDisposable
{
    private const string Polygon = "lyon_polygon.json";
    private const string Trace = "truck_gps.json";
    private const string Accelerometer = "accelerometer_data.csv";

    private readonly TemporaryFolder _folder = new();

    private string ScorePath => _folder.PathOf("daily_score.json");

    public void Dispose() => _folder.Dispose();

    [Fact]
    [Trait("Requirement", "EN-02")]
    [Trait("Requirement", "EN-03")]
    [Trait("Requirement", "EN-05")]
    public async Task GivenTheReferenceData_WhenRunIsStarted_ThenBothModulesSucceed()
    {
        var result = await RunAsync(Polygon, Trace, Accelerometer);

        Assert.Equal(0, result.Code);
        Assert.Empty(result.Error);
        Assert.Empty(result.Pauses);
        Assert.Equal("WARN,ALERT", result.ZoneEvents);
        Assert.Equal(9.65, ReadScore().GetProperty("harshBrakingPer100Km").GetDouble());
    }

    [Theory]
    [Trait("Requirement", "EN-09")]
    [InlineData("missing.json")]
    [InlineData("invalid/polygon-bad-syntax.json")]
    [InlineData("invalid/polygon-bad-vertex.json")]
    [InlineData("invalid/polygon-two-vertices.json")]
    public async Task GivenAnUnusablePolygon_WhenRunIsStarted_ThenTheScoreIsStillComplete(string polygon)
    {
        var result = await RunAsync(polygon, Trace, Accelerometer);

        Assert.Equal(2, result.Code);
        Assert.Empty(result.ZoneEvents);
        Assert.Equal(10.37, ReadScore().GetProperty("distanceKm").GetDouble());
        Assert.Equal(9.65, ReadScore().GetProperty("harshBrakingPer100Km").GetDouble());
    }

    [Theory]
    [Trait("Requirement", "EN-09")]
    [InlineData("missing.json", "")]
    [InlineData("invalid/empty.json", "")]
    [InlineData("invalid/gps-corrupted-middle.json", "ALERT")]
    public async Task GivenAnUnusableTrace_WhenRunIsStarted_ThenTheAlertsRemainAndTheScoreIsNull(
        string trace,
        string zoneEvents)
    {
        var result = await RunAsync(Polygon, trace, Accelerometer);

        Assert.Equal(2, result.Code);
        Assert.Equal(zoneEvents, result.ZoneEvents);
        Assert.Equal(1, ReadScore().GetProperty("harshBrakingCount").GetInt32());
        Assert.Equal(JsonValueKind.Null, ReadScore().GetProperty("distanceKm").ValueKind);
        Assert.Equal(JsonValueKind.Null, ReadScore().GetProperty("harshBrakingPer100Km").ValueKind);
    }

    [Theory]
    [Trait("Requirement", "EN-09")]
    [InlineData("missing.csv")]
    [InlineData("invalid/accelerometer-bad-header.csv")]
    [InlineData("invalid/accelerometer-no-valid-row.csv")]
    public async Task GivenAnUnusableAccelerometer_WhenRunIsStarted_ThenTheAlertsRemainWithoutAnyScore(string input)
    {
        _folder.Write("daily_score.json", "old");

        var result = await RunAsync(Polygon, Trace, input);

        Assert.Equal(3, result.Code);
        Assert.Equal("WARN,ALERT", result.ZoneEvents);
        Assert.False(File.Exists(ScorePath));
    }

    [Fact]
    [Trait("Requirement", "EN-05")]
    public async Task GivenAPreviousScore_WhenRunReadsThePolygonAndTheTrace_ThenThePreviousScoreIsAlreadyGone()
    {
        _folder.Write("daily_score.json", "old");
        var error = new FileWatchingWriter(ScorePath);

        var code = await CliApplication.RunAsync(
            [
                "run",
                "--polygon", TestData.PathOf("invalid/polygon-not-closed.json"),
                "--gps", TestData.PathOf("invalid/gps-bad-points.json"),
                "--input", TestData.PathOf(Accelerometer),
                "--output", ScorePath,
            ],
            new StringWriter(),
            error);

        // One warning about the polygon, then one per invalid point, while the files are being read.
        Assert.Equal(0, code);
        Assert.Contains("polygon-not-closed.json", error.Observations[0].Message);
        Assert.Equal(4, error.Observations.Count(observation => observation.Message.Contains("point", StringComparison.Ordinal)));
        Assert.All(error.Observations, observation => Assert.False(observation.FileExists, observation.Message));
        Assert.True(File.Exists(ScorePath));
    }

    [Theory]
    [Trait("Requirement", "EN-09")]
    [InlineData("daily_score.json")]
    [InlineData("daily_score.json.tmp")]
    public async Task GivenAScoreThatCannotBeReplaced_WhenRunIsStarted_ThenTheAlertsRemainAndReturnsThree(string folder)
    {
        Directory.CreateDirectory(_folder.PathOf(folder));

        var result = await RunAsync(Polygon, Trace, Accelerometer);

        Assert.Equal(3, result.Code);
        Assert.Equal("WARN,ALERT", result.ZoneEvents);
        Assert.Contains($"[ERROR] {ScorePath}", Assert.Single(result.ErrorLines));
    }

    [Theory]
    [Trait("Requirement", "EN-09")]
    [InlineData("missing.json", Trace)]
    [InlineData(Polygon, "missing.json")]
    public async Task GivenBothModulesInError_WhenRunIsStarted_ThenEachErrorIsReportedAndReturnsFour(
        string polygon,
        string trace)
    {
        var result = await RunAsync(polygon, trace, "missing.csv");

        Assert.Equal(4, result.Code);
        Assert.Equal(2, result.ErrorLines.Count);
        Assert.False(File.Exists(ScorePath));
    }

    [Fact]
    [Trait("Requirement", "EN-09")]
    public async Task GivenInvalidPoints_WhenRunIsStarted_ThenEachOneIsReportedOnlyOnce()
    {
        var result = await RunAsync(Polygon, "invalid/gps-bad-points.json", Accelerometer);

        Assert.Equal(0, result.Code);
        Assert.Equal(4, result.ErrorLines.Count);
    }

    [Theory]
    [Trait("Requirement", "EN-09")]
    [InlineData("--delay-ms", "10")]
    [InlineData("--threshold", "3")]
    public async Task GivenAnInvalidOption_WhenRunIsStarted_ThenReturnsOneAndKeepsThePreviousScore(
        string name,
        string value)
    {
        _folder.Write("daily_score.json", "old");

        var result = await RunAsync(Polygon, Trace, Accelerometer, name, value);

        Assert.Equal(1, result.Code);
        Assert.Equal("old", await File.ReadAllTextAsync(ScorePath));
    }

    [Fact]
    [Trait("Requirement", "EN-09")]
    public async Task GivenNoTraceOption_WhenRunIsStarted_ThenNamesItAndReturnsOne()
    {
        var result = await CliResult.RunAsync("run", "--polygon", "a", "--input", "b", "--output", "c");

        Assert.Equal(1, result.Code);
        Assert.Contains("--gps", result.Error);
    }

    private Task<CliResult> RunAsync(string polygon, string trace, string input, params string[] options) =>
        CliResult.RunAsync(
        [
            "run",
            "--polygon", TestData.PathOf(polygon),
            "--gps", TestData.PathOf(trace),
            "--input", TestData.PathOf(input),
            "--output", ScorePath,
            .. options,
        ]);

    private JsonElement ReadScore() => JsonSerializer.Deserialize<JsonElement>(File.ReadAllText(ScorePath));
}
