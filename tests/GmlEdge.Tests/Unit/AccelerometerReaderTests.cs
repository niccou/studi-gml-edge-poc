using System.Globalization;
using GmlEdge.Core.Input;
using GmlEdge.Core.Safety;

namespace GmlEdge.Tests.Unit;

public class AccelerometerReaderTests
{
    private const string Header = "timestamp,acc_x,acc_y,acc_z\n";

    [Fact]
    public void ReadsTheReferenceFile()
    {
        using var file = new StreamReader(TestData.Open("accelerometer_data.csv"));

        var readings = AccelerometerReader.Read(file).ToList();

        Assert.Equal(10, readings.Count);
        Assert.Equal(new AccelerometerMeasure(1_678_880_005_000_000, 0.25m, -3.45m, 9.65m), readings[5].Measure);
    }

    [Theory]
    [InlineData("")]
    [InlineData("timestamp,acc_y,acc_x,acc_z\n1,0,0,0")]
    [InlineData("1678880000,0.12,0.05,9.81")]
    public void RejectsAMissingOrDifferentHeader(string content)
    {
        Assert.Throws<UnusableInputException>(() => Read(content));
    }

    [Theory]
    [InlineData("\uFEFFtimestamp,acc_x,acc_y,acc_z")]
    [InlineData(" Timestamp , ACC_X, acc_y ,acc_z ")]
    public void ToleratesByteOrderMarkSpacesAndCaseInTheHeader(string header)
    {
        Assert.NotNull(Assert.Single(Read(header + "\n1,0,0,0")).Measure);
    }

    [Fact]
    public void ToleratesAByteOrderMarkInTheFile()
    {
        var bytes = System.Text.Encoding.UTF8.GetPreamble().Concat(System.Text.Encoding.UTF8.GetBytes(Header + "1,0,0,0"));
        using var file = new StreamReader(new MemoryStream(bytes.ToArray()));

        Assert.NotNull(Assert.Single(AccelerometerReader.Read(file)).Measure);
    }

    [Fact]
    public void ReadsDecimalTimestamps()
    {
        var reading = Assert.Single(Read(Header + "1678880000.01,0,0,0"));

        Assert.Equal(1_678_880_000_010_000, reading.Measure!.Value.TimestampMicroseconds);
    }

    [Fact]
    public void AcceptsAnEqualTimestampButRejectsAnEarlierOne()
    {
        var readings = Read(Header + "5,0,0,0\n5,0,0,0\n4.99,0,0,0\n5,0,0,0").ToList();

        Assert.Equal([true, true, false, true], readings.Select(reading => reading.Measure is not null));
        Assert.Equal(4, readings[2].LineNumber);
    }

    [Fact]
    public void ComparesTimestampsWithTheLastValidMeasureOnly()
    {
        var readings = Read(Header + "5,0,0,0\n9,0,oops,0\n6,0,0,0").ToList();

        Assert.NotNull(readings[2].Measure);
    }

    [Theory]
    [InlineData("1,200,-200,200", true)]
    [InlineData("1,0,-200.01,0", false)]
    [InlineData("1,200.01,0,0", false)]
    [InlineData("1,0,0,79228162514264337593543950335", false)]
    [InlineData("1,0,0,1e999", false)]
    [InlineData("1,0,NaN,0", false)]
    [InlineData("253402300799,0,0,0", true)]
    [InlineData("253402300800,0,0,0", false)]
    [InlineData("-62135596801,0,0,0", false)]
    [InlineData("79228162514264337593543950335,0,0,0", false)]
    [InlineData("1,0,0", false)]
    [InlineData("1,0,0,0,0", false)]
    [InlineData("1,0,,0", false)]
    [InlineData(",,,", false)]
    public void ChecksEveryValue(string row, bool isValid)
    {
        var readings = Read(Header + "-62135596800,0,0,0\n" + row).ToList();

        Assert.Equal(isValid, readings[1].Measure is not null);
        Assert.Equal(isValid, readings[1].Error is null);
    }

    [Fact]
    public void SkipsBlankLinesWithoutCountingThem()
    {
        Assert.Equal(2, Read(Header + "1,0,0,0\n\n   \n2,0,0,0\n\n").Count());
    }

    [Theory]
    [InlineData("invalid/accelerometer-no-valid-row.csv")]
    [InlineData("invalid/accelerometer-bad-header.csv")]
    [InlineData("invalid/empty.json")]
    public void RejectsAFileWithoutAnyUsableMeasure(string path)
    {
        using var file = new StreamReader(TestData.Open(path));

        Assert.Throws<UnusableInputException>(() => AccelerometerReader.Read(file).ToList());
    }

    [Fact]
    public void ReportsEachCorruptedRowOfTheInvalidFile()
    {
        using var file = new StreamReader(TestData.Open("invalid/accelerometer-bad-rows.csv"));

        var readings = AccelerometerReader.Read(file).ToList();

        Assert.Equal(8, readings.Count);
        Assert.Equal([3L, 4L, 5L, 6L, 8L], readings.Where(reading => reading.Error is not null).Select(reading => reading.LineNumber));
    }

    [Fact]
    public void ReadsDecimalPointsWithAFrenchCulture()
    {
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("fr-FR");
        try
        {
            Assert.Equal(-3.45m, Assert.Single(Read(Header + "1.5,0,-3.45,0")).Measure!.Value.Y);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    private static IEnumerable<AccelerometerReading> Read(string content) =>
        AccelerometerReader.Read(new StringReader(content)).ToList();
}
