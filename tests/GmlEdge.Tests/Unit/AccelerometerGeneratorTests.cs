using GmlEdge.Core.Generation;
using GmlEdge.Core.Input;

namespace GmlEdge.Tests.Unit;

public class AccelerometerGeneratorTests
{
    [Fact]
    public void GivesTheSameContentForTheSameSeedOnly()
    {
        Assert.Equal(Generate(seed: 42), Generate(seed: 42));
        Assert.NotEqual(Generate(seed: 42), Generate(seed: 43));
    }

    [Theory]
    [InlineData(1_000, 100, 1)]
    [InlineData(36_007, 100, 12)]
    [InlineData(200, 20, 0)]
    public void WritesTheExactNumberOfValidRows(int measureCount, int hz, int brakings)
    {
        var readings = Read(Generate(measureCount, hz, brakings));

        Assert.Equal(measureCount, readings.Count);
        Assert.All(readings, reading => Assert.Null(reading.Error));
    }

    [Theory]
    [InlineData(20, 1)]
    [InlineData(100, 2)]
    [InlineData(1000, 3)]
    public void HidesBrakingsOfOneToTwoSecondsAndOneSpikePerSlice(int hz, int seed)
    {
        const int brakings = 30;

        var runs = StrongRuns(Read(Generate(hz * 10 * brakings, hz, brakings, seed)));

        var spikes = runs.Where(run => run.Length == 1).ToList();
        var realBrakings = runs.Where(run => run.Length > 1).ToList();
        Assert.Equal(brakings, spikes.Count);
        Assert.Equal(brakings, realBrakings.Count);
        Assert.All(realBrakings, run => Assert.InRange(run.Length, hz, 2 * hz));
        Assert.All(
            runs.Zip(runs.Skip(1)),
            pair => Assert.True(pair.Second.Start - pair.First.Start > 2 * hz, "Two events are less than 2 s apart."));
    }

    [Fact]
    public void StaysCloseToZeroOutsideTheEvents()
    {
        var values = Read(Generate(6_000, 100, 0)).Select(reading => reading.Measure!.Value.Y);

        Assert.All(values, value => Assert.InRange(value, -0.3m, 0.3m));
    }

    private static string Generate(int measureCount = 6_000, int hz = 100, int brakings = 6, int seed = 42)
    {
        using var csv = new StringWriter();
        new AccelerometerGenerator(measureCount, hz, brakings, seed).Write(csv);
        return csv.ToString();
    }

    private static List<AccelerometerReading> Read(string csv) =>
        [.. AccelerometerReader.Read(new StringReader(csv))];

    private static List<(int Start, int Length)> StrongRuns(List<AccelerometerReading> readings)
    {
        var runs = new List<(int Start, int Length)>();
        for (var index = 0; index < readings.Count; index++)
        {
            if (readings[index].Measure!.Value.Y >= -2.5m)
            {
                continue;
            }

            if (runs.Count > 0 && runs[^1].Start + runs[^1].Length == index)
            {
                runs[^1] = (runs[^1].Start, runs[^1].Length + 1);
            }
            else
            {
                runs.Add((index, 1));
            }
        }

        return runs;
    }
}
