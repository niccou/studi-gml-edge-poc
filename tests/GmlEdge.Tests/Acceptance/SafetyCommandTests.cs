using System.Text.Json;
using GmlEdge.Cli;

namespace GmlEdge.Tests.Acceptance;

public sealed class SafetyCommandTests : IDisposable
{
    private const string Header = "timestamp,acc_x,acc_y,acc_z\n";

    private readonly TemporaryFolder _folder = new();

    private string ScorePath => _folder.PathOf("daily_score.json");

    public void Dispose() => _folder.Dispose();

    [Fact]
    [Trait("Requirement", "EN-03")]
    [Trait("Requirement", "EN-04")]
    [Trait("Requirement", "EN-05")]
    [Trait("Requirement", "EN-08")]
    [Trait("Requirement", "EN-12")]
    public async Task GivenTheReferenceData_WhenSafetyRuns_ThenOneBrakingAndTheScoreAreWritten()
    {
        var result = await RunSafetyAsync(
            TestData.PathOf("accelerometer_data.csv"), "--gps", TestData.PathOf("truck_gps.json"));

        Assert.Equal(0, result.Code);
        Assert.Empty(result.Error);
        Assert.Contains("2023-03-15T11:33:25Z", Assert.Single(BrakingLines(result)));
        var score = ReadScore();
        Assert.Equal("2023-03-15", score.GetProperty("date").GetString());
        Assert.Equal(10.37, score.GetProperty("distanceKm").GetDouble());
        Assert.Equal(1, score.GetProperty("harshBrakingCount").GetInt32());
        Assert.Equal(9.65, score.GetProperty("harshBrakingPer100Km").GetDouble());
        Assert.Equal(10, score.GetProperty("rowsRead").GetInt32());
        Assert.Equal(0, score.GetProperty("rowsIgnored").GetInt32());
        var braking = Assert.Single(score.GetProperty("harshBrakingEvents").EnumerateArray());
        Assert.Equal(-3.45, braking.GetProperty("accelerationYMps2").GetDouble());
    }

    [Theory]
    [Trait("Requirement", "EN-12")]
    [InlineData("-2.50", 0)]
    [InlineData("-2.51", 1)]
    public async Task GivenAMeasureAroundTheThreshold_WhenSafetyRuns_ThenOnlyALowerValueCounts(string y, int expected)
    {
        await RunSafetyAsync(_folder.Write("accel.csv", $"{Header}1,0,0,0\n2,0,{y},0\n3,0,0,0\n"));

        Assert.Equal(expected, ReadScore().GetProperty("harshBrakingCount").GetInt32());
    }

    [Fact]
    [Trait("Requirement", "EN-08")]
    public async Task GivenABraking_WhenSafetyRuns_ThenItIsDisplayedBeforeTheNextMeasure()
    {
        var result = await RunSafetyAsync(TestData.PathOf("accelerometer_data.csv"));

        var index = result.OutputLines.ToList().FindIndex(line => line.StartsWith("[BRAKING]", StringComparison.Ordinal));
        Assert.Contains("11:33:25Z", result.OutputLines[index - 1]);
        Assert.Contains("11:33:26Z", result.OutputLines[index + 1]);
    }

    [Fact]
    [Trait("Requirement", "EN-08")]
    public async Task GivenQuiet_WhenSafetyRuns_ThenTheMeasuresAreHiddenButNotTheBraking()
    {
        var result = await RunSafetyAsync(TestData.PathOf("accelerometer_data.csv"), "--quiet");

        Assert.Single(BrakingLines(result));
        Assert.DoesNotContain("11:33:26Z", result.Output);
        Assert.Contains("Mesures lues : 10, ignorées : 0, freinages violents : 1", result.Output);
    }

    [Fact]
    [Trait("Requirement", "EN-04")]
    public async Task GivenOtherParameters_WhenSafetyRuns_ThenTheyAreAppliedAndWritten()
    {
        await RunSafetyAsync(
            TestData.PathOf("accelerometer_data.csv"),
            "--threshold", "-4", "--window-ms", "0", "--refractory-ms", "500");

        var score = ReadScore();
        Assert.Equal(0, score.GetProperty("harshBrakingCount").GetInt32());
        Assert.Equal(-4, score.GetProperty("parameters").GetProperty("thresholdMps2").GetDouble());
        Assert.Equal(0, score.GetProperty("parameters").GetProperty("smoothingWindowMs").GetInt32());
        Assert.Equal(500, score.GetProperty("parameters").GetProperty("refractoryPeriodMs").GetInt32());
    }

    [Fact]
    [Trait("Requirement", "EN-05")]
    public async Task GivenNoTrace_WhenSafetyRuns_ThenTheScoreIsNullAndReturnsZero()
    {
        var result = await RunSafetyAsync(TestData.PathOf("accelerometer_data.csv"));

        Assert.Equal(0, result.Code);
        AssertUnknownDistance();
    }

    [Theory]
    [Trait("Requirement", "EN-09")]
    [InlineData("missing.json")]
    [InlineData("invalid/empty.json")]
    [InlineData("invalid/gps-corrupted-middle.json")]
    public async Task GivenAnUnusableTrace_WhenSafetyRuns_ThenTheScoreIsNullAndReturnsThree(string trace)
    {
        var result = await RunSafetyAsync(
            TestData.PathOf("accelerometer_data.csv"), "--gps", TestData.PathOf(trace));

        Assert.Equal(3, result.Code);
        Assert.Contains(TestData.PathOf(trace), Assert.Single(result.ErrorLines));
        Assert.DoesNotContain("ZFE", result.Output);
        AssertUnknownDistance();
    }

    [Theory]
    [Trait("Requirement", "EN-09")]
    [InlineData("[]")]
    [InlineData("""[{ "lat": 45, "lon": 4 }]""")]
    [InlineData("""[{ "lat": 45, "lon": 4 }, { "lat": 95, "lon": 4 }]""")]
    public async Task GivenLessThanTwoValidPoints_WhenSafetyRuns_ThenTheScoreIsNullAndReturnsZero(string trace)
    {
        var result = await RunSafetyAsync(
            TestData.PathOf("accelerometer_data.csv"), "--gps", _folder.Write("trace.json", trace));

        Assert.Equal(0, result.Code);
        AssertUnknownDistance();
    }

    [Theory]
    [Trait("Requirement", "EN-05")]
    [InlineData("45.0089", false)]
    [InlineData("45.0091", true)]
    public async Task GivenADistanceAroundOneKilometer_WhenSafetyRuns_ThenTheScoreNeedsAtLeastOne(
        string latitude,
        bool hasScore)
    {
        var trace = _folder.Write("trace.json", $$"""[{ "lat": 45, "lon": 4 }, { "lat": {{latitude}}, "lon": 4 }]""");

        var result = await RunSafetyAsync(TestData.PathOf("accelerometer_data.csv"), "--gps", trace);

        var score = ReadScore();
        Assert.Equal(0, result.Code);
        Assert.Equal(1, score.GetProperty("harshBrakingCount").GetInt32());
        Assert.Equal(JsonValueKind.Number, score.GetProperty("distanceKm").ValueKind);
        Assert.Equal(hasScore, score.GetProperty("harshBrakingPer100Km").ValueKind is JsonValueKind.Number);
        Assert.Equal(hasScore ? 0 : 1, result.ErrorLines.Count(line => line.StartsWith("[WARNING]", StringComparison.Ordinal)));
    }

    [Fact]
    [Trait("Requirement", "EN-09")]
    public async Task GivenCorruptedRows_WhenSafetyRuns_ThenTheyAreReportedCountedAndIgnored()
    {
        var result = await RunSafetyAsync(TestData.PathOf("invalid/accelerometer-bad-rows.csv"));

        var score = ReadScore();
        Assert.Equal(0, result.Code);
        Assert.Equal(5, result.ErrorLines.Count);
        Assert.Equal(8, score.GetProperty("rowsRead").GetInt32());
        Assert.Equal(5, score.GetProperty("rowsIgnored").GetInt32());
        Assert.Equal(1, score.GetProperty("harshBrakingCount").GetInt32());
    }

    [Theory]
    [Trait("Requirement", "EN-09")]
    [InlineData("missing.csv")]
    [InlineData("invalid/empty.json")]
    [InlineData("invalid/accelerometer-bad-header.csv")]
    [InlineData("invalid/accelerometer-no-valid-row.csv")]
    public async Task GivenAnUnusableAccelerometer_WhenSafetyRuns_ThenNoScoreRemainsAndReturnsThree(string file)
    {
        _folder.Write("daily_score.json", "old");

        var result = await RunSafetyAsync(TestData.PathOf(file));

        Assert.Equal(3, result.Code);
        Assert.Contains($"[ERROR] {TestData.PathOf(file)}", result.Error);
        Assert.False(File.Exists(ScorePath));
    }

    [Fact]
    [Trait("Requirement", "EN-05")]
    public async Task GivenAPreviousScore_WhenSafetyReadsTheTrace_ThenThePreviousScoreIsAlreadyGone()
    {
        _folder.Write("daily_score.json", "old");
        var error = new FileWatchingWriter(ScorePath);

        var code = await CliApplication.RunAsync(
            [
                "safety",
                "--input", TestData.PathOf("accelerometer_data.csv"),
                "--gps", TestData.PathOf("invalid/gps-bad-points.json"),
                "--output", ScorePath,
            ],
            new StringWriter(),
            error);

        // The four invalid points are reported one by one, while the trace is being read.
        Assert.Equal(0, code);
        Assert.Equal(4, error.Observations.Count(observation => observation.Message.Contains("point", StringComparison.Ordinal)));
        Assert.All(error.Observations, observation => Assert.False(observation.FileExists, observation.Message));
        Assert.True(File.Exists(ScorePath));
    }

    [Fact]
    [Trait("Requirement", "EN-09")]
    public async Task GivenAScoreThatCannotBeDeleted_WhenSafetyRuns_ThenNamesItAndReturnsThree()
    {
        Directory.CreateDirectory(ScorePath);

        var result = await RunSafetyAsync(TestData.PathOf("accelerometer_data.csv"));

        Assert.Equal(3, result.Code);
        Assert.Contains($"[ERROR] {ScorePath}", Assert.Single(result.ErrorLines));
    }

    [Fact]
    [Trait("Requirement", "EN-09")]
    public async Task GivenAScoreThatCannotBeWritten_WhenSafetyRuns_ThenNamesItAndReturnsThree()
    {
        Directory.CreateDirectory(ScorePath + ".tmp");

        var result = await RunSafetyAsync(TestData.PathOf("accelerometer_data.csv"));

        Assert.Equal(3, result.Code);
        Assert.Contains($"[ERROR] {ScorePath}", Assert.Single(result.ErrorLines));
        Assert.False(File.Exists(ScorePath));
    }

    [Fact]
    [Trait("Requirement", "EN-09")]
    public async Task GivenTooManyMeasuresAtTheSameInstant_WhenSafetyRuns_ThenWarnsOnce()
    {
        var rows = string.Concat(Enumerable.Repeat("1,0,0,0\n", 10_005));

        var result = await RunSafetyAsync(_folder.Write("accel.csv", Header + rows), "--quiet");

        Assert.Equal(0, result.Code);
        Assert.StartsWith("[WARNING]", Assert.Single(result.ErrorLines));
    }

    [Theory]
    [Trait("Requirement", "EN-09")]
    [InlineData("--threshold", "0")]
    [InlineData("--window-ms", "-1")]
    [InlineData("--refractory-ms", "abc")]
    [InlineData("--polygon", "zone.json")]
    public async Task GivenAnInvalidParameter_WhenSafetyRuns_ThenReturnsOneAndKeepsThePreviousScore(
        string name,
        string value)
    {
        _folder.Write("daily_score.json", "old");

        var result = await RunSafetyAsync(TestData.PathOf("accelerometer_data.csv"), name, value);

        Assert.Equal(1, result.Code);
        Assert.Contains(name, result.Error);
        Assert.Equal("old", await File.ReadAllTextAsync(ScorePath));
    }

    [Fact]
    [Trait("Requirement", "EN-09")]
    public async Task GivenAnOutputThatIsAlsoAnInput_WhenSafetyRuns_ThenReturnsOneAndKeepsTheInput()
    {
        _folder.Write("daily_score.json", Header + "1,0,0,0\n");

        var result = await RunSafetyAsync(_folder.PathOf("../" + Path.GetFileName(Path.GetDirectoryName(ScorePath)) + "/daily_score.json"));

        Assert.Equal(1, result.Code);
        Assert.StartsWith(Header, await File.ReadAllTextAsync(ScorePath));
    }

    private Task<CliResult> RunSafetyAsync(string input, params string[] options) =>
        CliResult.RunAsync(["safety", "--input", input, "--output", ScorePath, .. options]);

    private static IEnumerable<string> BrakingLines(CliResult result) =>
        result.OutputLines.Where(line => line.StartsWith("[BRAKING]", StringComparison.Ordinal));

    private JsonElement ReadScore() => JsonSerializer.Deserialize<JsonElement>(File.ReadAllText(ScorePath));

    private void AssertUnknownDistance()
    {
        var score = ReadScore();
        Assert.Equal(JsonValueKind.Null, score.GetProperty("distanceKm").ValueKind);
        Assert.Equal(JsonValueKind.Null, score.GetProperty("harshBrakingPer100Km").ValueKind);
        Assert.Equal(1, score.GetProperty("harshBrakingCount").GetInt32());
    }
}
