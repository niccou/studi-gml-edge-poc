namespace GmlEdge.Tests;

internal sealed class TemporaryFolder : IDisposable
{
    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("gmledge-");

    public string PathOf(string fileName) => Path.Combine(_directory.FullName, fileName);

    public string Write(string fileName, string content)
    {
        File.WriteAllText(PathOf(fileName), content);
        return PathOf(fileName);
    }

    public void Dispose() => _directory.Delete(recursive: true);
}
