using System.Net;
using System.Text.Json;
using WoodRun.Router.Atc;
using WoodRun.Router.Atc.Runtime;
using WoodRun.Router.Atc.Semantics;

namespace WoodRun.Router.Tests.Atc;

public sealed class RouteOracleTests
{
    private static readonly Dictionary<string, JsonElement> _cases = OracleFixture.Load("atc-route.jsonl");

    public static TheoryData<string> Cases() => [.. _cases.Keys.Order(StringComparer.Ordinal)];

    [Theory]
    [MemberData(nameof(Cases))]
    public void Matches_atc_router(string id)
    {
        var row = _cases[id];
        var router = new AtcRouter(AtcSchema.Http);
        foreach (var matcher in row.GetProperty("matchers").EnumerateArray())
        {
            Assert.Null(router.AddMatcher(matcher[0].GetUInt64(), matcher[1].GetString()!, matcher[2].GetString()!));
        }

        var context = new AtcContext();
        foreach (var value in row.GetProperty("values").EnumerateArray())
        {
            context.Add(value[0].GetString()!, ValueOf(value));
        }

        var match = router.Execute(context);

        var expected = row.GetProperty("expected");
        Assert.Equal(expected.GetProperty("matched").GetBoolean(), match is not null);
        if (match is null)
        {
            return;
        }

        Assert.Equal(expected.GetProperty("uuid").GetString(), match.Id);
        Assert.Equal(Map(expected.GetProperty("matches")), match.Matches.OrderBy(static pair => pair.Key, StringComparer.Ordinal));
        Assert.Equal(Map(expected.GetProperty("captures")), match.Captures.OrderBy(static pair => pair.Key, StringComparer.Ordinal));
    }

    private static AtcValue ValueOf(JsonElement value) => value[1].GetString() switch
    {
        "Int" => AtcValue.FromNumber(value[2].GetInt64()),
        "IpAddr" => AtcValue.FromAddress(IPAddress.Parse(value[2].GetString()!)),
        _ => AtcValue.FromText(value[2].GetString()!),
    };

    private static IEnumerable<KeyValuePair<string, string>> Map(JsonElement map) =>
        map.EnumerateObject().Select(static property => KeyValuePair.Create(property.Name, property.Value.GetString()!))
            .OrderBy(static pair => pair.Key, StringComparer.Ordinal);
}
