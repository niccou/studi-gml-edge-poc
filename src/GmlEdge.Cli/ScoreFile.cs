using GmlEdge.Core.Safety;

namespace GmlEdge.Cli;

/// <summary>File that receives the score: either complete and up to date, or missing (EN-05, EN-09, FR-014).</summary>
/// <param name="path">Path of the score.</param>
public sealed class ScoreFile(string path)
{
    private readonly string _temporaryPath = path + ".tmp";

    /// <summary>
    /// Deletes the score of a previous run, so that it cannot be mistaken for the current one (EN-05, FR-014).
    /// O(1).
    /// </summary>
    public void DeletePrevious() => File.Delete(path);

    /// <summary>
    /// Writes to a temporary file, then renames it: a power cut never leaves half a score (EN-05, EN-09,
    /// FR-014). O(number of brakings).
    /// </summary>
    public void Write(DailyScore score)
    {
        using (var file = File.Create(_temporaryPath))
        {
            DailyScoreWriter.Write(score, file);
        }

        File.Move(_temporaryPath, path, overwrite: true);
    }
}
