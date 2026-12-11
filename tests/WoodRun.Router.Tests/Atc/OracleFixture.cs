using System.Text.Json;

namespace WoodRun.Router.Tests.Atc;

internal static class OracleFixture
{
    public static Dictionary<string, JsonElement> Load(string fileName) =>
        File.ReadLines(Path.Combine(AppContext.BaseDirectory, "Atc", "Fixtures", fileName))
            .Select(static line => JsonDocument.Parse(line).RootElement)
            .ToDictionary(static row => row.GetProperty("id").GetString()!, StringComparer.Ordinal);
}
