using GmlEdge.Cli;
using GmlEdge.Cli.Commands;

namespace GmlEdge.Tests.Acceptance;

public sealed class DemoCommandTests : IDisposable
{
    private readonly TemporaryFolder _folder = new();

    public void Dispose() => _folder.Dispose();

    [Fact]
    [Trait("Requirement", "EN-07")]
    [Trait("Requirement", "EN-08")]
    [Trait("Requirement", "EN-09")]
    public async Task GivenNoOption_WhenTheDemoRuns_ThenItShowsTheAlertTheBrakingAndEveryError()
    {
        var result = await CliResult.RunAsync("demo");

        var firstError = IndexOf(result, "Erreur provoquée 1/");
        Assert.Equal(0, result.Code);
        Assert.InRange(IndexOf(result, "[ALERT ZFE]"), 0, firstError);
        Assert.InRange(IndexOf(result, "[BRAKING]"), 0, firstError);
        Assert.Equal(13, result.OutputLines.Count(line => line.Contains("Erreur provoquée", StringComparison.Ordinal)));
        Assert.Contains("Démo terminée : 15 cas conformes sur 15", result.OutputLines[^1]);
        Assert.DoesNotContain("   at ", result.Error);
    }

    [Fact]
    [Trait("Requirement", "EN-07")]
    public async Task GivenNoOption_WhenTheDemoRuns_ThenOneSecondSeparatesTwoPointsAndPrecedesEachError()
    {
        const int pausesBetweenPoints = 4;
        const int pausesBeforeErrors = 13;

        var result = await CliResult.RunAsync("demo");

        Assert.Equal(Enumerable.Repeat(1000, pausesBetweenPoints + pausesBeforeErrors), result.Pauses);
    }

    [Fact]
    [Trait("Requirement", "EN-05")]
    public async Task GivenTheNormalCase_WhenTheDemoRuns_ThenItsScoreIsDisplayedAndStaysInTheCurrentFolder()
    {
        await File.WriteAllTextAsync("daily_score.json", "old");

        var result = await CliResult.RunAsync("demo", "--delay-ms", "0");

        var score = await File.ReadAllTextAsync("daily_score.json");
        Assert.Contains("\"harshBrakingPer100Km\": 9.65", score);
        Assert.Contains(score, result.Output);
        Assert.True(IndexOf(result, "\"harshBrakingPer100Km\"") < IndexOf(result, "=== Fichier bruité"));
    }

    [Fact]
    [Trait("Requirement", "EN-04")]
    [Trait("Requirement", "EN-08")]
    public async Task GivenANoisyFile_WhenTheDemoRuns_ThenBothCountsAreDisplayedSideBySide()
    {
        var result = await CliResult.RunAsync("demo", "--delay-ms", "0");

        var line = Assert.Single(result.OutputLines, line => line.Contains("Freinages comptés", StringComparison.Ordinal));
        Assert.Contains("sans filtre (0 ms) : 6 | avec filtre (300 ms) : 3 | réels : 3", line);
        Assert.Equal(6, result.OutputLines.Count(line => line.Contains("accélération brute", StringComparison.Ordinal)));
        Assert.InRange(IndexOf(result, "Freinages comptés"), IndexOf(result, "=== Fichier bruité"), IndexOf(result, "Erreur provoquée 1/"));
    }

    [Fact]
    [Trait("Requirement", "EN-07")]
    public async Task GivenNoDelay_WhenTheDemoRuns_ThenTheMessagesAreTheSameWithoutAnyPause()
    {
        var withPauses = await CliResult.RunAsync("demo");
        var withoutPause = await CliResult.RunAsync("demo", "--delay-ms", "0");

        Assert.Empty(withoutPause.Pauses);
        Assert.Equal(MaskTemporaryFolder(withPauses.OutputLines), MaskTemporaryFolder(withoutPause.OutputLines));
        Assert.Equal(withPauses.ErrorLines, withoutPause.ErrorLines);
    }

    [Fact]
    [Trait("Requirement", "EN-09")]
    public async Task GivenTheInvalidFiles_WhenTheDemoRuns_ThenEachOneIsUsedAndNamed()
    {
        var result = await CliResult.RunAsync("demo", "--delay-ms", "0");

        var files = Directory.GetFiles(TestData.PathOf("invalid")).Select(Path.GetFileName).ToList();
        Assert.Equal(10, files.Count);
        Assert.All(files, file => Assert.Contains(file!, result.Error));
    }

    [Fact]
    [Trait("Requirement", "EN-09")]
    public async Task GivenACaseWithAnotherResult_WhenTheDemoRuns_ThenItGoesOnToTheEndAndReturnsOne()
    {
        CopyData();
        File.Copy(TestData.PathOf("lyon_polygon.json"), _folder.PathOf("data/invalid/polygon-bad-syntax.json"), overwrite: true);

        var (code, output, error) = await RunDemoInFolderAsync();

        Assert.Equal(ExitCode.InvalidUsageOrUnexpectedError, code);
        Assert.Contains("code 0 au lieu de 2", error);
        Assert.Contains("Démo terminée", output);
    }

    [Fact]
    [Trait("Requirement", "EN-09")]
    public async Task GivenNoDataFolder_WhenTheDemoRuns_ThenExplainsAndReturnsOne()
    {
        var (code, _, error) = await RunDemoInFolderAsync();

        Assert.Equal(ExitCode.InvalidUsageOrUnexpectedError, code);
        Assert.StartsWith("[ERROR] data", error);
    }

    [Fact]
    [Trait("Requirement", "EN-09")]
    public async Task GivenAnInvalidOption_WhenTheDemoRuns_ThenReturnsOne()
    {
        var result = await CliResult.RunAsync("demo", "--quiet");

        Assert.Equal(1, result.Code);
        Assert.Empty(result.Output);
    }

    private async Task<(ExitCode Code, string Output, string Error)> RunDemoInFolderAsync()
    {
        var (output, error) = (new StringWriter(), new StringWriter());
        var code = await DemoCommand.RunAsync(
            ["--delay-ms", "0"], output, error, _ => Task.CompletedTask, [_folder.PathOf(".")]);
        return (code, output.ToString(), error.ToString());
    }

    private void CopyData()
    {
        foreach (var source in Directory.GetFiles(TestData.PathOf("."), "*", SearchOption.AllDirectories))
        {
            var destination = _folder.PathOf(Path.Combine("data", Path.GetRelativePath(TestData.PathOf("."), source)));
            Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
            File.Copy(source, destination);
        }
    }

    private static IEnumerable<string> MaskTemporaryFolder(IEnumerable<string> lines) =>
        lines.Select(line => line.Contains("Fichier : ", StringComparison.Ordinal)
            ? line[..line.IndexOf("Fichier : ", StringComparison.Ordinal)]
            : line);

    private static int IndexOf(CliResult result, string text) =>
        result.OutputLines.ToList().FindIndex(line => line.Contains(text, StringComparison.Ordinal));
}
