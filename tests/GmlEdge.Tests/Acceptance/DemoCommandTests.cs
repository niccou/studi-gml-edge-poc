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
        Assert.Equal(
            result.OutputLines.Count(line => line.Contains("Erreur provoquée", StringComparison.Ordinal)),
            result.OutputLines.Count(line => line.Contains("comme prévu", StringComparison.Ordinal)) - 1);
        Assert.Contains("Démo terminée", result.OutputLines[^1]);
        Assert.DoesNotContain("   at ", result.Error);
    }

    [Fact]
    [Trait("Requirement", "EN-07")]
    public async Task GivenNoOption_WhenTheTraceScrolls_ThenOneSecondSeparatesTwoPoints()
    {
        var result = await CliResult.RunAsync("demo");

        Assert.Equal([1000, 1000, 1000, 1000], result.Pauses);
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
