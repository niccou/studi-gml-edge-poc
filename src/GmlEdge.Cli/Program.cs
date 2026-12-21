using System.Text;
using GmlEdge.Cli;

try
{
    // A Windows console does not use UTF-8 by default and would garble the accents.
    Console.OutputEncoding = Encoding.UTF8;
    return await CliApplication.RunAsync(args, Console.Out, Console.Error);
}
catch (Exception)
{
    // Last safety net: even the error message could not be written.
    return (int)ExitCode.InvalidUsageOrUnexpectedError;
}
