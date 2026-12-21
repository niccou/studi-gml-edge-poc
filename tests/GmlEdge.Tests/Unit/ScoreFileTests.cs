using GmlEdge.Cli;
using GmlEdge.Core.Safety;

namespace GmlEdge.Tests.Unit;

public sealed class ScoreFileTests : IDisposable
{
    private static readonly DailyScore Score =
        new(0, null, [], new SafetyParameters(-2.5m, 300, 2000), RowsRead: 1, RowsIgnored: 0);

    private readonly TemporaryFolder _folder = new();

    private string ScorePath => _folder.PathOf("daily_score.json");

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void DeletesThePreviousScore()
    {
        _folder.Write("daily_score.json", "old");

        new ScoreFile(ScorePath).DeletePrevious();

        Assert.False(File.Exists(ScorePath));
    }

    [Fact]
    public void AcceptsAMissingPreviousScore()
    {
        new ScoreFile(ScorePath).DeletePrevious();
    }

    [Fact]
    public void WritesTheScoreWithoutLeavingATemporaryFile()
    {
        new ScoreFile(ScorePath).Write(Score);

        Assert.StartsWith("{", File.ReadAllText(ScorePath));
        Assert.Equal([ScorePath], Directory.GetFileSystemEntries(Path.GetDirectoryName(ScorePath)!));
    }

    [Fact]
    public void FailsWhenThePreviousScoreCannotBeDeleted()
    {
        Directory.CreateDirectory(ScorePath);

        var exception = Record.Exception(() => new ScoreFile(ScorePath).DeletePrevious());

        Assert.True(InputFile.IsFileProblem(exception!));
    }

    [Fact]
    public void FailsWhenTheOutputFolderIsMissing()
    {
        var score = new ScoreFile(_folder.PathOf("missing/daily_score.json"));

        Assert.True(InputFile.IsFileProblem(Record.Exception(() => score.Write(Score))!));
    }

    [Fact]
    public void AcceptsAFileNameWithoutFolder()
    {
        new ScoreFile($"missing-{Guid.NewGuid()}.json").DeletePrevious();
    }
}
