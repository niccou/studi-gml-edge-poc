using GmlEdge.Cli;

namespace GmlEdge.Tests.Acceptance;

internal sealed record CliResult(int Code, string Output, string Error, IReadOnlyList<int> Pauses)
{
    public IReadOnlyList<string> OutputLines => LinesOf(Output);

    public IReadOnlyList<string> ErrorLines => LinesOf(Error);

    public static async Task<CliResult> RunAsync(params string[] arguments)
    {
        var output = new StringWriter();
        var error = new StringWriter();
        var pauses = new List<int>();
        var code = await CliApplication.RunAsync(arguments, output, error, milliseconds =>
        {
            pauses.Add(milliseconds);
            return Task.CompletedTask;
        });
        return new CliResult(code, output.ToString(), error.ToString(), pauses);
    }

    /// <summary>Labels of the zone messages, in order, for instance « WARN,ALERT,EXIT ».</summary>
    public string ZoneEvents => string.Join(
        ',',
        OutputLines
            .Where(line => line.Contains(" ZFE]", StringComparison.Ordinal))
            .Select(line => line[1..line.IndexOf(' ')]));

    private static string[] LinesOf(string text) =>
        text.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
}
