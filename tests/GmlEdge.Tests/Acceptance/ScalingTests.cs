using System.Diagnostics;

namespace GmlEdge.Tests.Acceptance;

[CollectionDefinition(nameof(ScalingTests), DisableParallelization = true)]
public sealed class ScalingCollection;

[Collection(nameof(ScalingTests))]
[Trait("Requirement", "EN-11")]
public sealed class ScalingTests : IDisposable
{
    private const int Attempts = 7;

    private readonly TemporaryFolder _folder = new();

    public void Dispose() => _folder.Dispose();

    [Fact]
    public async Task GivenTwiceAsManyMeasures_WhenSafetyRuns_ThenTheTimeIsAtMostTwoAndAHalfTimesLonger()
    {
        var single = await GenerateAsync("single.csv", hours: "0.5");
        var twice = await GenerateAsync("twice.csv", hours: "1");
        await MeasureAsync(twice);

        var (singleTimes, twiceTimes) = (new List<double>(), new List<double>());
        for (var attempt = 0; attempt < Attempts; attempt++)
        {
            singleTimes.Add(await MeasureAsync(single));
            twiceTimes.Add(await MeasureAsync(twice));
        }

        var ratio = MedianOf(twiceTimes) / MedianOf(singleTimes);
        Assert.True(ratio <= 2.5, $"Twice as many measures took {ratio:F2} times longer.");
    }

    private async Task<string> GenerateAsync(string fileName, string hours)
    {
        var path = _folder.PathOf(fileName);
        var result = await CliResult.RunAsync(
            "generate", "--hours", hours, "--hz", "100", "--accel-out", path,
            "--gps-points", "10", "--gps-out", _folder.PathOf("gps.json"));
        Assert.Equal(0, result.Code);
        return path;
    }

    private async Task<double> MeasureAsync(string path)
    {
        var clock = Stopwatch.StartNew();
        var result = await CliResult.RunAsync(
            "safety", "--input", path, "--output", _folder.PathOf("score.json"), "--quiet");
        Assert.Equal(0, result.Code);
        return clock.Elapsed.TotalMilliseconds;
    }

    private static double MedianOf(List<double> values) => values.Order().ElementAt(values.Count / 2);
}
