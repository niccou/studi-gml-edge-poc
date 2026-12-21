using GmlEdge.Cli;
using GmlEdge.Core.Zfe;

namespace GmlEdge.Tests.Unit;

public class ConsoleReporterTests
{
    private readonly StringWriter _output = new();
    private readonly StringWriter _error = new();
    private readonly List<int> _pauses = [];

    [Fact]
    public void WritesEachKindOfMessageWithItsLabelOnTheRightStream()
    {
        WriteEverything(CreateReporter(isQuiet: false));

        Assert.Equal(["[INFO]", "[INFO]", "[WARN ZFE]", "[ALERT ZFE]", "[EXIT ZFE]"], LabelsOf(_output));
        Assert.Equal(["[WARNING]", "[ERROR]"], LabelsOf(_error));
    }

    [Fact]
    public void QuietHidesOnlyTheDetails()
    {
        WriteEverything(CreateReporter(isQuiet: true));

        Assert.Equal(["[INFO]", "[WARN ZFE]", "[ALERT ZFE]", "[EXIT ZFE]"], LabelsOf(_output));
        Assert.DoesNotContain("detail", _output.ToString());
        Assert.Equal(["[WARNING]", "[ERROR]"], LabelsOf(_error));
    }

    [Fact]
    public void WritesNothingWhenThereIsNoZoneEvent()
    {
        CreateReporter(isQuiet: false).ZoneEvent(ZoneEvent.None, "point");

        Assert.Empty(_output.ToString());
    }

    [Theory]
    [InlineData(1000, false, new[] { 1000 })]
    [InlineData(0, false, new int[0])]
    [InlineData(1000, true, new int[0])]
    public async Task PausesOnlyWhenPointsAreDisplayedWithADelay(int delayMs, bool isQuiet, int[] expected)
    {
        await CreateReporter(isQuiet, delayMs).PauseBetweenPointsAsync();

        Assert.Equal(expected, _pauses);
    }

    private ConsoleReporter CreateReporter(bool isQuiet, int delayMs = 0) =>
        new(_output, _error, isQuiet, delayMs, milliseconds =>
        {
            _pauses.Add(milliseconds);
            return Task.CompletedTask;
        });

    private static void WriteEverything(ConsoleReporter reporter)
    {
        reporter.Detail("detail");
        reporter.Info("total");
        reporter.ZoneEvent(ZoneEvent.Approach, "point");
        reporter.ZoneEvent(ZoneEvent.Entry, "point");
        reporter.ZoneEvent(ZoneEvent.Exit, "point");
        reporter.Warning("warning");
        reporter.Error("file.json", "cause");
    }

    private static IEnumerable<string> LabelsOf(StringWriter writer) =>
        writer.ToString()
            .Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line[..(line.IndexOf(']') + 1)]);
}
