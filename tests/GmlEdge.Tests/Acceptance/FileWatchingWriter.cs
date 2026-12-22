namespace GmlEdge.Tests.Acceptance;

/// <summary>Notes, each time a message is written, whether a file exists at that very moment.</summary>
internal sealed class FileWatchingWriter(string watchedPath) : StringWriter
{
    private readonly List<(string Message, bool FileExists)> _observations = [];

    public IReadOnlyList<(string Message, bool FileExists)> Observations => _observations;

    public override void WriteLine(string? value)
    {
        _observations.Add((value ?? string.Empty, File.Exists(watchedPath)));
        base.WriteLine(value);
    }
}
