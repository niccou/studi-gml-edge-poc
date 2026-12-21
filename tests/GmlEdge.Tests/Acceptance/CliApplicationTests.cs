using GmlEdge.Cli;

namespace GmlEdge.Tests.Acceptance;

[Trait("Requirement", "EN-09")]
public class CliApplicationTests
{
    [Fact]
    public async Task GivenNoCommand_WhenStarted_ThenExplainsAndReturnsOne()
    {
        var result = await CliResult.RunAsync();

        Assert.Equal(1, result.Code);
        Assert.StartsWith("[ERROR]", result.Error);
    }

    [Fact]
    public async Task GivenAnUnknownCommand_WhenStarted_ThenNamesItAndReturnsOne()
    {
        var result = await CliResult.RunAsync("fly");

        Assert.Equal(1, result.Code);
        Assert.Contains("fly", result.Error);
    }

    [Fact]
    public async Task GivenAnInvalidParameter_WhenACommandRuns_ThenNamesItAndReturnsOne()
    {
        var error = new StringWriter();

        var code = await CliApplication.GuardAsync(
            () => Task.FromResult(CommandLineOptions.Parse(["--window-ms", "-1"], ["--window-ms"]).WindowMs is 0
                ? ExitCode.Success
                : ExitCode.SafetyFailure),
            error);

        Assert.Equal(ExitCode.InvalidUsageOrUnexpectedError, code);
        Assert.Contains("--window-ms", error.ToString());
    }

    [Fact]
    public async Task GivenAnUnexpectedError_WhenACommandRuns_ThenReturnsOneWithoutAStackTrace()
    {
        var error = new StringWriter();

        var code = await CliApplication.GuardAsync(() => throw new InvalidOperationException("boom"), error);

        Assert.Equal(ExitCode.InvalidUsageOrUnexpectedError, code);
        Assert.Contains("boom", error.ToString());
        Assert.DoesNotContain("   at ", error.ToString());
    }
}
