using System.Text.Json.Nodes;

namespace WoodRun.Pdk.Tests.Tracing;

public sealed record StrategyCase(string Extractor, string Injector, string Description, JsonObject Data)
{
    private static readonly string _folder = Path.Combine(AppContext.BaseDirectory, "Tracing", "Strategies");

    public bool Extract => Data["extract"]?.GetValue<bool>() == true;

    public bool Inject => Data["inject"]?.GetValue<bool>() == true;

    public JsonObject? Headers => Data["headers"] as JsonObject;

    public JsonObject? Context => Data["ctx"] as JsonObject;

    public string? Error => Data["err"]?.GetValue<string>();

    public string? TraceId => Data["trace_id"]?.GetValue<string>();

    public static IReadOnlyList<StrategyCase> All()
    {
        var cases = new List<StrategyCase>();
        foreach (var file in Directory.GetFiles(_folder, "*.json").Order(StringComparer.Ordinal))
        {
            var root = JsonNode.Parse(File.ReadAllText(file))!.AsObject();
            var extractor = root["extractor"]!.GetValue<string>();
            var injector = root["injector"]!.GetValue<string>();
            foreach (var item in root["cases"]!.AsArray())
            {
                var data = item!.AsObject();
                cases.Add(new StrategyCase(extractor, injector, data["description"]!.GetValue<string>(), data));
            }
        }

        return cases;
    }

    public override string ToString() => $"{Extractor}/{Injector}: {Description}";
}
