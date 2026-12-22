using GmlEdge.Core.Geo;
using GmlEdge.Core.Input;

namespace GmlEdge.Tests.Unit;

public class ZoneReaderTests
{
    [Fact]
    public async Task ReadsTheReferencePolygonWhichIsAlreadyClosed()
    {
        using var stream = TestData.Open("lyon_polygon.json");

        var reading = await ZoneReader.ReadAsync(stream);

        Assert.Equal(6, reading.Vertices.Count);
        Assert.Equal(5, reading.Vertices.Distinct().Count());
        Assert.Equal(new GeoPoint(45.78, 4.80), reading.Vertices[0]);
        Assert.False(reading.WasClosedAutomatically);
    }

    [Theory]
    [InlineData("invalid/empty.json")]
    [InlineData("invalid/polygon-bad-syntax.json")]
    [InlineData("invalid/polygon-two-vertices.json")]
    [InlineData("invalid/polygon-bad-vertex.json")]
    public async Task RejectsAnUnusablePolygon(string file)
    {
        using var stream = TestData.Open(file);

        await Assert.ThrowsAsync<UnusableInputException>(() => ZoneReader.ReadAsync(stream));
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("[1, 2, 3]")]
    public async Task RejectsJsonThatIsNotAListOfVertices(string json)
    {
        await Assert.ThrowsAsync<UnusableInputException>(() => ZoneReader.ReadAsync(TestData.Json(json)));
    }

    [Fact]
    public async Task NamesTheInvalidVertex()
    {
        using var stream = TestData.Open("invalid/polygon-bad-vertex.json");

        var exception = await Assert.ThrowsAsync<UnusableInputException>(() => ZoneReader.ReadAsync(stream));

        Assert.Contains("sommet 2", exception.Message);
    }

    [Fact]
    public async Task ClosesAnOpenPolygonAndReportsIt()
    {
        using var stream = TestData.Open("invalid/polygon-not-closed.json");

        var reading = await ZoneReader.ReadAsync(stream);

        Assert.Equal(5, reading.Vertices.Count);
        Assert.True(reading.WasClosedAutomatically);
    }
}
