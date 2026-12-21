using GmlEdge.Core.Zfe;

namespace GmlEdge.Cli;

/// <summary>Writes the messages with their label, and holds the pauses of the demo (EN-07, FR-022, FR-024).</summary>
/// <param name="output">Standard output.</param>
/// <param name="error">Error output.</param>
/// <param name="isQuiet">Hides the details, never the alerts nor the errors.</param>
/// <param name="delayMs">Pause between two displayed points.</param>
/// <param name="pause">Waits for a number of milliseconds; a parameter, so that the tests do not wait.</param>
public sealed class ConsoleReporter(
    TextWriter output,
    TextWriter error,
    bool isQuiet = false,
    int delayMs = 0,
    Func<int, Task>? pause = null)
{
    /// <summary>False when the points and measures are hidden (EN-07, FR-022). O(1).</summary>
    public bool ShowsDetails => !isQuiet;

    /// <summary>Writes a point or a measure (EN-07, FR-022). O(1).</summary>
    public void Detail(string text)
    {
        if (ShowsDetails)
        {
            Info(text);
        }
    }

    /// <summary>Writes a total or a result (EN-09, FR-019). O(1).</summary>
    public void Info(string text) => output.WriteLine($"[INFO] {text}");

    /// <summary>Writes a zone event at once, if there is one (EN-02, EN-07, FR-003). O(1).</summary>
    public void ZoneEvent(ZoneEvent zoneEvent, string details)
    {
        var message = zoneEvent switch
        {
            Core.Zfe.ZoneEvent.Approach => $"[WARN ZFE] Zone à faibles émissions toute proche : {details}",
            Core.Zfe.ZoneEvent.Entry => $"[ALERT ZFE] Entrée dans la zone à faibles émissions : {details}",
            Core.Zfe.ZoneEvent.Exit => $"[EXIT ZFE] Sortie de la zone à faibles émissions : {details}",
            _ => null,
        };

        if (message is not null)
        {
            output.WriteLine(message);
        }
    }

    /// <summary>Writes the start of a harsh braking (EN-08, FR-023). O(1).</summary>
    public void Braking(string details) => output.WriteLine($"[BRAKING] Freinage violent : {details}");

    /// <summary>Writes a problem that does not stop the module (EN-09, FR-019). O(1).</summary>
    public void Warning(string text) => error.WriteLine($"[WARNING] {text}");

    /// <summary>Writes a problem that stops the module, with the file and the cause (EN-09, FR-017). O(1).</summary>
    public void Error(string file, string cause) => error.WriteLine($"[ERROR] {file} : {cause}");

    /// <summary>Waits before the next point, if points are displayed (EN-07, FR-024). O(1).</summary>
    public Task PauseBetweenPointsAsync() => isQuiet || delayMs == 0 || pause is null ? Task.CompletedTask : pause(delayMs);
}
