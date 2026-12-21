using System.Text.Json;

namespace GmlEdge.Tests.Acceptance;

public sealed class GenerateCommandTests : IDisposable
{
    private readonly TemporaryFolder _folder = new();

    private string AccelerometerPath => _folder.PathOf("accel.csv");

    private string TracePath => _folder.PathOf("gps.json");

    public void Dispose() => _folder.Dispose();

    [Theory]
    [Trait("Requirement", "EN-04")]
    [Trait("Requirement", "EN-08")]
    [InlineData("100", "300", 12)]
    [InlineData("100", "0", 24)]
    [InlineData("20", "300", 12)]
    [InlineData("1000", "300", 12)]
    public async Task GivenANoisyFile_WhenSafetyRuns_ThenOnlyTheFilterFindsTheRealBrakings(
        string hz,
        string windowMs,
        int expected)
    {
        var generation = await GenerateAsync("--hours", "0.1", "--hz", hz);

        var safety = await CliResult.RunAsync(
            "safety", "--input", AccelerometerPath, "--gps", TracePath, "--output", _folder.PathOf("score.json"),
            "--window-ms", windowMs, "--quiet");

        var score = JsonSerializer.Deserialize<JsonElement>(await File.ReadAllTextAsync(_folder.PathOf("score.json")));
        Assert.Equal(0, generation.Code);
        Assert.Equal(0, safety.Code);
        Assert.Equal(expected, score.GetProperty("harshBrakingCount").GetInt32());
        Assert.Equal(0, score.GetProperty("rowsIgnored").GetInt32());
    }

    [Fact]
    [Trait("Requirement", "EN-02")]
    public async Task GivenAGeneratedTrace_WhenZfeRuns_ThenItEntersAndLeavesOnce()
    {
        await GenerateAsync("--hours", "0.1", "--hz", "20");

        var result = await CliResult.RunAsync("zfe", "--polygon", TestData.PathOf("lyon_polygon.json"), "--gps", TracePath);

        Assert.Equal(0, result.Code);
        Assert.Equal("WARN,ALERT,EXIT", result.ZoneEvents);
    }

    [Fact]
    [Trait("Requirement", "EN-08")]
    public async Task GivenTheSameParameters_WhenGenerateRunsTwice_ThenTheFilesAreIdentical()
    {
        await GenerateAsync("--hours", "0.1", "--hz", "20");
        var first = (await File.ReadAllBytesAsync(AccelerometerPath), await File.ReadAllBytesAsync(TracePath));

        await GenerateAsync("--hours", "0.1", "--hz", "20", "--seed", "42", "--brakings", "12");

        Assert.Equal(first.Item1, await File.ReadAllBytesAsync(AccelerometerPath));
        Assert.Equal(first.Item2, await File.ReadAllBytesAsync(TracePath));
    }

    [Theory]
    [Trait("Requirement", "EN-09")]
    [InlineData("0.1", "19", "20")]
    [InlineData("0.01", "100", "120 s")]
    public async Task GivenTooFewMeasures_WhenGenerateRuns_ThenGivesTheMinimumAndReturnsOne(
        string hours,
        string hz,
        string minimum)
    {
        var result = await GenerateAsync("--hours", hours, "--hz", hz);

        Assert.Equal(1, result.Code);
        Assert.Contains(minimum, result.Error);
        Assert.False(File.Exists(AccelerometerPath));
    }

    [Theory]
    [Trait("Requirement", "EN-09")]
    [InlineData("accel.csv")]
    [InlineData("gps.json")]
    public async Task GivenAFileThatCannotBeWritten_WhenGenerateRuns_ThenNamesItAndReturnsOne(string fileName)
    {
        Directory.CreateDirectory(_folder.PathOf(fileName));

        var result = await GenerateAsync("--hours", "0.1", "--hz", "20");

        Assert.Equal(1, result.Code);
        Assert.Contains($"[ERROR] {_folder.PathOf(fileName)}", result.Error);
    }

    [Fact]
    [Trait("Requirement", "EN-09")]
    public async Task GivenTheSameFileTwice_WhenGenerateRuns_ThenReturnsOne()
    {
        var result = await CliResult.RunAsync(
            "generate", "--hours", "0.1", "--hz", "20", "--gps-points", "10",
            "--accel-out", TracePath, "--gps-out", TracePath);

        Assert.Equal(1, result.Code);
    }

    private Task<CliResult> GenerateAsync(params string[] options) =>
        CliResult.RunAsync(
            ["generate", "--accel-out", AccelerometerPath, "--gps-out", TracePath, "--gps-points", "200", .. options]);
}
