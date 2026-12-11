using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using WoodRun.Data.Postgres.Dao;

namespace WoodRun.Data.Postgres.Tests.OAuth2;

internal static partial class OAuth2PostgresAssert
{
    public static async Task<JsonObject> TokenAsync(HttpResponseMessage response, double expiresIn = 5, bool refresh = true)
    {
        var json = await OAuth2PostgresFlows.JsonAsync(response, 200);
        Assert.Equal("bearer", json["token_type"]!.GetValue<string>());
        Assert.Equal(expiresIn, json["expires_in"]!.GetValue<double>());
        Assert.Matches(Alphanumeric32(), json["access_token"]!.GetValue<string>());
        if (refresh)
        {
            Assert.Matches(Alphanumeric32(), json["refresh_token"]!.GetValue<string>());
        }

        return json;
    }

    public static async Task<JsonObject?> SelectAsync(OAuth2PostgresGateway gateway, string entity, string field, string value)
    {
        var dao = gateway.Host.Node.Database!.Daos[entity];
        var found = await dao.SelectByFieldAsync(field, value, DaoOptions.Default, TestContext.Current.CancellationToken);
        Assert.Null(found.Error);
        return found.Value;
    }

    public static string Match(Regex pattern, string text)
    {
        var match = pattern.Match(text);
        Assert.True(match.Success, text);
        return match.Groups[1].Value;
    }

    [GeneratedRegex(@"^\w{32}$", RegexOptions.CultureInvariant)]
    private static partial Regex Alphanumeric32();
}
