using GmlEdge.Core.Input;

namespace GmlEdge.Cli;

/// <summary>Opens the data files and names the cause when it is impossible (EN-09, FR-018).</summary>
public static class InputFile
{
    /// <summary>Opens a file for reading, as a stream (EN-09, EN-10, FR-020). O(1).</summary>
    /// <exception cref="UnusableInputException">The file is missing or cannot be read.</exception>
    public static FileStream Open(string path)
    {
        try
        {
            return File.OpenRead(path);
        }
        catch (Exception exception) when (exception is FileNotFoundException or DirectoryNotFoundException)
        {
            throw new UnusableInputException("fichier introuvable", exception);
        }
        catch (UnauthorizedAccessException exception)
        {
            throw new UnusableInputException("lecture interdite, ou dossier à la place d'un fichier", exception);
        }
    }

    /// <summary>
    /// Tells whether an error comes from the file, and so stops only the module that reads it; a disk may also
    /// fail in the middle of the reading (EN-09, FR-018). O(1).
    /// </summary>
    public static bool IsFileProblem(Exception exception) =>
        exception is UnusableInputException or IOException or UnauthorizedAccessException;
}
