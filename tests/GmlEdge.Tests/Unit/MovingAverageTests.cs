using GmlEdge.Core.Safety;

namespace GmlEdge.Tests.Unit;

public class MovingAverageTests
{
    private const long Millisecond = 1_000;

    [Fact]
    public void KeepsOnlyTheCurrentMeasureAtOneMeasurePerSecond()
    {
        var average = new MovingAverage(300 * Millisecond);

        Assert.Equal(-1m, average.Add(0, -1m));
        Assert.Equal(-5m, average.Add(1_000 * Millisecond, -5m));
    }

    [Fact]
    public void CoversThirtyMeasuresAtOneHundredMeasuresPerSecond()
    {
        var average = new MovingAverage(300 * Millisecond);
        for (var index = 0; index < 100; index++)
        {
            average.Add(index * 10 * Millisecond, 0m);
        }

        Assert.Equal(-0.1m, average.Add(1_000 * Millisecond, -3m));
        Assert.Equal(-0.1m, AddZeros(average, firstMs: 1_010, count: 29));
        Assert.Equal(0m, average.Add(1_300 * Millisecond, 0m));
    }

    [Fact]
    public void AZeroWindowReturnsTheRawValueEvenWithEqualTimestamps()
    {
        var average = new MovingAverage(0);

        Assert.Equal(-1m, average.Add(0, -1m));
        Assert.Equal(-7m, average.Add(0, -7m));
    }

    [Fact]
    public void AveragesTheMeasuresOfTheSameInstant()
    {
        var average = new MovingAverage(300 * Millisecond);
        average.Add(0, -1m);

        Assert.Equal(-2m, average.Add(0, -3m));
    }

    [Fact]
    public void StaysExactAfterManyMeasures()
    {
        var average = new MovingAverage(300 * Millisecond);
        var random = new Random(1);
        var lastValues = new Queue<decimal>();
        var result = 0m;
        for (var index = 0; index < 200_000; index++)
        {
            var value = random.Next(-20_000, 20_000) / 100m;
            lastValues.Enqueue(value);
            if (lastValues.Count > 30)
            {
                lastValues.Dequeue();
            }

            result = average.Add(index * 10 * Millisecond, value);
        }

        Assert.Equal(lastValues.Sum() / 30, result);
    }

    [Fact]
    public void ForgetsTheOldestMeasureWhenTheQueueIsFull()
    {
        var average = new MovingAverage(300 * Millisecond);
        average.Add(0, -10_000m);
        for (var index = 1; index < MovingAverage.Capacity; index++)
        {
            average.Add(0, 0m);
        }

        Assert.False(average.HasForgottenMeasures);
        Assert.Equal(0m, average.Add(0, 0m));
        Assert.True(average.HasForgottenMeasures);
    }

    private static decimal AddZeros(MovingAverage average, int firstMs, int count)
    {
        var result = 0m;
        for (var index = 0; index < count; index++)
        {
            result = average.Add((firstMs + index * 10) * Millisecond, 0m);
        }

        return result;
    }
}
