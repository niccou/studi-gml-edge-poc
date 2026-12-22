using System.Text;

namespace GmlEdge.Tests;

internal static class TestData
{
    public static string PathOf(string relativePath) =>
        Path.Combine(AppContext.BaseDirectory, "data", relativePath);

    public static Stream Open(string relativePath) => File.OpenRead(PathOf(relativePath));

    public static Stream Json(string content) => new MemoryStream(Encoding.UTF8.GetBytes(content));

    public static async Task<List<T>> ToListAsync<T>(IAsyncEnumerable<T> source)
    {
        var items = new List<T>();
        await foreach (var item in source)
        {
            items.Add(item);
        }

        return items;
    }
}
