using GmlEdge.Cli;

namespace GmlEdge.Tests.Acceptance;

internal sealed record CliResult(int Code, string Output, string Error)
{
    public static async Task<CliResult> RunAsync(params string[] arguments)
    {
        var output = new StringWriter();
        var error = new StringWriter();
        var code = await CliApplication.RunAsync(arguments, output, error);
        return new CliResult(code, output.ToString(), error.ToString());
    }
}
