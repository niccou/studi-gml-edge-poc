using System.Text.Json;

namespace GmlEdge.Tests.Unit;

public class MemoryLimitTests
{
    [Fact]
    public void TheApplicationLimitsItsOwnHeapToOneHundredMegabytes()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "GmlEdge.Cli.runtimeconfig.json");
        using var configuration = JsonDocument.Parse(File.ReadAllText(path));

        var limit = configuration.RootElement
            .GetProperty("runtimeOptions")
            .GetProperty("configProperties")
            .GetProperty("System.GC.HeapHardLimit");

        Assert.Equal(100 * 1024 * 1024, limit.GetInt64());
    }
}
