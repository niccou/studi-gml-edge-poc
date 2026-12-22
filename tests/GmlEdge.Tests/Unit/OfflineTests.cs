using System.Reflection;
using GmlEdge.Cli;
using GmlEdge.Core.Geo;

namespace GmlEdge.Tests.Unit;

public class OfflineTests
{
    [Theory]
    [InlineData(typeof(GeoPoint))]
    [InlineData(typeof(CliApplication))]
    public void ReferencesNoNetworkLibrary(Type typeOfTheAssembly)
    {
        var references = typeOfTheAssembly.Assembly.GetReferencedAssemblies().Select(NameOf).ToList();

        Assert.Contains("System.Runtime", references);
        Assert.DoesNotContain(references, name => name.StartsWith("System.Net", StringComparison.Ordinal));
    }

    private static string NameOf(AssemblyName assembly) => assembly.Name!;
}
